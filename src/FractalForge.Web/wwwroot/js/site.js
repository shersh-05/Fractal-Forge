
(() => {
    "use strict";

    const API_URL = "/api/generations";

    const INT32_MAX = 2147483647n;
    const INT64_MIN = -9223372036854775808n;
    const INT64_MAX = 9223372036854775807n;

    const ITERATIONS_TOKEN = "__FF_ITERATIONS_NUMBER__";
    const SEED_TOKEN = "__FF_SEED_NUMBER__";

    const elements = {
        form: document.getElementById("generation-form"),

        width: document.getElementById("width"),
        height: document.getElementById("height"),
        iterations: document.getElementById("iterations"),
        seed: document.getElementById("seed"),
        parallelism: document.getElementById("parallelism"),
        palette: document.getElementById("palette"),

        startButton: document.getElementById("start-button"),
        cancelButton: document.getElementById("cancel-button"),

        status: document.getElementById("generation-status"),
        progress: document.getElementById("generation-progress"),
        progressLabel: document.getElementById("progress-label"),
        statusMessage: document.getElementById("status-message"),

        previewPlaceholder: document.getElementById("preview-placeholder"),
        previewImage: document.getElementById("preview-image"),
        downloadLink: document.getElementById("download-link")
    };

    const missingElements = Object.entries(elements)
        .filter(([, element]) => element === null)
        .map(([name]) => name);

    if (missingElements.length > 0) {
        console.error(
            "FractalForge: required page elements are missing:",
            missingElements
        );

        return;
    }

    const state = {
        activeJobId: null,
        pollTimer: null,
        previewUrl: null
    };


    // =========================================
    // UI HELPERS
    // =========================================

    function setStatus(label, stateName) {
        elements.status.textContent = label;
        elements.status.dataset.state = stateName;
    }

    function setStatusMessage(message) {
        elements.statusMessage.textContent = message;
    }

    function setProgress(percentage) {
        const value = Number.isFinite(percentage)
            ? Math.min(100, Math.max(0, percentage))
            : 0;

        elements.progress.value = value;
        elements.progressLabel.textContent =
            `${Math.round(value)}%`;
    }

    function setBusy(isBusy) {
        elements.startButton.disabled = isBusy;
        elements.cancelButton.disabled = !isBusy;
    }

    function formatCount(value) {
        if (!Number.isFinite(value)) {
            return "—";
        }

        return new Intl.NumberFormat("ru-RU", {
            maximumFractionDigits: 0
        }).format(value);
    }

    function stopPolling() {
        if (state.pollTimer !== null) {
            clearTimeout(state.pollTimer);
            state.pollTimer = null;
        }
    }

    function schedulePolling(jobId, delay = 800) {
        stopPolling();

        if (state.activeJobId !== jobId) {
            return;
        }

        state.pollTimer = setTimeout(() => {
            void pollGeneration(jobId);
        }, delay);
    }

    function finishJob() {
        state.activeJobId = null;

        stopPolling();

        setBusy(false);
    }

    function clearPreviousResult() {
        if (state.previewUrl !== null) {
            URL.revokeObjectURL(state.previewUrl);
            state.previewUrl = null;
        }

        elements.previewImage.removeAttribute("src");
        elements.previewImage.hidden = true;

        elements.previewPlaceholder.hidden = false;

        elements.downloadLink.removeAttribute("href");
        elements.downloadLink.hidden = true;
    }


    // =========================================
    // INPUT VALIDATION
    // =========================================

    function readInt32(input, label, minValue = 1) {
        const rawValue = input.value.trim();

        if (!/^-?\d+$/.test(rawValue)) {
            throw new Error(
                `${label}: необходимо указать целое число.`
            );
        }

        const value = BigInt(rawValue);

        if (
            value < BigInt(minValue) ||
            value > INT32_MAX
        ) {
            throw new Error(
                `${label}: значение находится вне допустимого диапазона.`
            );
        }

        return Number(value);
    }

    function readInt64(input, label, minValue, maxValue) {
        const rawValue = input.value.trim();

        if (!/^-?\d+$/.test(rawValue)) {
            throw new Error(
                `${label}: необходимо указать целое число.`
            );
        }

        const value = BigInt(rawValue);

        if (value < minValue || value > maxValue) {
            throw new Error(
                `${label}: значение выходит за пределы типа C# long.`
            );
        }

        return value.toString();
    }

    function readFiniteNumber(id, label) {
        const input = document.getElementById(id);
        const rawValue = input.value.trim();

        if (rawValue === "") {
            throw new Error(
                `${label}: значение обязательно.`
            );
        }

        const value = Number(rawValue);

        if (!Number.isFinite(value)) {
            throw new Error(
                `${label}: необходимо указать конечное число.`
            );
        }

        return value;
    }


    // =========================================
    // REQUEST CREATION
    // =========================================

    function createGenerationRequest() {
        const width = readInt32(
            elements.width,
            "Ширина изображения"
        );

        const height = readInt32(
            elements.height,
            "Высота изображения"
        );

        const parallelism = readInt32(
            elements.parallelism,
            "Количество воркеров"
        );

        const iterations = readInt64(
            elements.iterations,
            "Количество итераций",
            1n,
            INT64_MAX
        );

        const seed = readInt64(
            elements.seed,
            "Seed",
            INT64_MIN,
            INT64_MAX
        );

        const affineTransform = {
            a: readFiniteNumber("affine-a", "Параметр a"),
            b: readFiniteNumber("affine-b", "Параметр b"),
            c: readFiniteNumber("affine-c", "Параметр c"),
            d: readFiniteNumber("affine-d", "Параметр d"),
            e: readFiniteNumber("affine-e", "Параметр e"),
            f: readFiniteNumber("affine-f", "Параметр f")
        };

        const variationToggles = Array.from(
            elements.form.querySelectorAll(
                "[data-variation-toggle]"
            )
        );

        const variations = variationToggles
            .filter(toggle => toggle.checked)
            .map(toggle => {
                const weightInput =
                    elements.form.querySelector(
                        `[data-variation-weight="${toggle.value}"]`
                    );

                if (!weightInput) {
                    throw new Error(
                        `Не удалось найти вес трансформации ${toggle.value}.`
                    );
                }

                const weight = Number(weightInput.value);

                if (!Number.isFinite(weight) || weight <= 0) {
                    throw new Error(
                        `Вес трансформации ${toggle.value} должен быть положительным числом.`
                    );
                }

                return {
                    kind: toggle.value,
                    weight: weight
                };
            });

        if (variations.length === 0) {
            throw new Error(
                "Необходимо выбрать хотя бы одну трансформацию."
            );
        }

        const palette = elements.palette.value;

        if (!palette) {
            throw new Error(
                "Необходимо выбрать цветовую палитру."
            );
        }

        const request = {
            width,
            height,
            iterations: ITERATIONS_TOKEN,
            parallelism,
            seed: SEED_TOKEN,
            palette,
            affineTransform,
            variations
        };

        // C# long поддерживает 64-битные целые числа.
        // JavaScript Number не обеспечивает точность для всех
        // таких значений. Поэтому вставляем их в JSON как
        // настоящие числовые литералы после сериализации.

        return JSON.stringify(request)
            .replace(
                `"${ITERATIONS_TOKEN}"`,
                iterations
            )
            .replace(
                `"${SEED_TOKEN}"`,
                seed
            );
    }


    // =========================================
    // API HELPERS
    // =========================================

    async function getApiError(response) {
        let responseBody = null;

        try {
            responseBody = await response.json();
        } catch {
            // Ответ может не содержать JSON.
        }

        if (
            response.status === 400 &&
            typeof responseBody?.error === "string"
        ) {
            return responseBody.error;
        }

        if (response.status === 409) {
            return "Очередь генерации заполнена или операция сейчас недоступна.";
        }

        if (response.status === 404) {
            return "Задача генерации не найдена.";
        }

        return "Не удалось выполнить запрос. Попробуйте ещё раз.";
    }


    // =========================================
    // START GENERATION
    // =========================================

    async function startGeneration() {
        if (state.activeJobId !== null) {
            return;
        }

        if (!elements.form.reportValidity()) {
            return;
        }

        let requestBody;

        try {
            requestBody = createGenerationRequest();
        } catch (error) {
            setStatus("Проверь настройки", "failed");
            setStatusMessage(error.message);
            return;
        }

        clearPreviousResult();

        stopPolling();

        setBusy(true);
        setProgress(0);

        setStatus("Запуск", "queued");
        setStatusMessage("Отправляем параметры на сервер...");

        try {
            const response = await fetch(`${API_URL}/`, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: requestBody
            });

            if (!response.ok) {
                throw new Error(await getApiError(response));
            }

            const result = await response.json();

            const jobId = result.id ?? result.Id;

            if (!jobId || typeof jobId !== "string") {
                throw new Error(
                    "Сервер не вернул идентификатор задачи."
                );
            }

            state.activeJobId = jobId;

            setStatus("В очереди", "queued");

            setStatusMessage(
                `Задача ${jobId} создана. Ожидаем начала генерации.`
            );

            await pollGeneration(jobId);

        } catch (error) {
            finishJob();

            setStatus("Ошибка", "failed");

            setStatusMessage(error.message);
        }
    }


    // =========================================
    // CHECK GENERATION STATUS
    // =========================================

    async function pollGeneration(jobId) {
        if (state.activeJobId !== jobId) {
            return;
        }

        try {
            const response = await fetch(
                `${API_URL}/${encodeURIComponent(jobId)}`,
                {
                    method: "GET",
                    cache: "no-store"
                }
            );

            if (response.status === 404) {
                finishJob();

                setStatus("Не найдена", "failed");

                setStatusMessage(
                    "Задача генерации больше не доступна на сервере."
                );

                return;
            }

            if (!response.ok) {
                throw new Error(
                    await getApiError(response)
                );
            }

            const snapshot = await response.json();

            if (state.activeJobId !== jobId) {
                return;
            }

            updateProgress(snapshot);

            const status = String(
                snapshot.status ?? ""
            ).toLowerCase();

            switch (status) {
                case "queued":

                    setStatus("В очереди", "queued");

                    setStatusMessage(
                        "Задача ожидает свободного воркера."
                    );

                    schedulePolling(jobId);
                    break;

                case "running":

                    setStatus("Выполняется", "running");

                    setStatusMessage(
                        `Обработано ${formatCount(
                            Number(snapshot.completedIterations)
                        )} из ${formatCount(
                            Number(snapshot.totalIterations)
                        )} итераций.`
                    );

                    schedulePolling(jobId);
                    break;

                case "completed":

                    setProgress(100);

                    setStatus("Завершено", "completed");

                    setStatusMessage(
                        "Генерация завершена. Загружаем изображение..."
                    );

                    stopPolling();

                    await loadGeneratedImage(jobId);

                    finishJob();
                    break;

                case "cancelled":

                    finishJob();

                    setStatus("Отменено", "cancelled");

                    setStatusMessage(
                        "Генерация была отменена."
                    );

                    break;

                case "failed":

                    finishJob();

                    setStatus("Ошибка", "failed");

                    setStatusMessage(
                        snapshot.errorMessage ||
                        "Во время генерации произошла ошибка. Попробуйте изменить параметры и повторить запуск."
                    );

                    break;

                default:

                    finishJob();

                    setStatus("Неизвестный статус", "failed");

                    setStatusMessage(
                        "Сервер вернул неизвестное состояние задачи."
                    );

                    break;
            }

        } catch (error) {
            if (state.activeJobId !== jobId) {
                return;
            }

            console.error(
                "FractalForge: failed to retrieve generation status.",
                error
            );

            setStatusMessage(
                "Не удалось получить состояние задачи. Повторяем запрос..."
            );

            schedulePolling(jobId, 1500);
        }
    }


    // =========================================
    // UPDATE PROGRESS
    // =========================================

    function updateProgress(snapshot) {
        const percentage = Number(
            snapshot.progressPercentage
        );

        if (Number.isFinite(percentage)) {
            setProgress(percentage);
            return;
        }

        const completed = Number(
            snapshot.completedIterations
        );

        const total = Number(
            snapshot.totalIterations
        );

        if (
            Number.isFinite(completed) &&
            Number.isFinite(total) &&
            total > 0
        ) {
            setProgress(100 * completed / total);
        }
    }


    // =========================================
    // LOAD GENERATED PNG
    // =========================================

    async function loadGeneratedImage(jobId) {
        const pngUrl =
            `${API_URL}/${encodeURIComponent(jobId)}/png`;

        try {
            const response = await fetch(pngUrl, {
                method: "GET",
                cache: "no-store"
            });

            if (!response.ok) {
                throw new Error(
                    "Не удалось загрузить PNG."
                );
            }

            const blob = await response.blob();

            if (blob.size === 0) {
                throw new Error(
                    "Получено пустое изображение."
                );
            }

            if (state.previewUrl !== null) {
                URL.revokeObjectURL(state.previewUrl);
            }

            const objectUrl = URL.createObjectURL(blob);

            state.previewUrl = objectUrl;

            elements.previewImage.src = objectUrl;
            elements.previewImage.hidden = false;

            elements.previewPlaceholder.hidden = true;

            elements.downloadLink.href = objectUrl;

            elements.downloadLink.download =
                `fractal-${jobId}.png`;

            elements.downloadLink.hidden = false;

            setStatusMessage(
                "Изображение готово. Можно просмотреть его или скачать PNG."
            );

        } catch (error) {
            console.error(
                "FractalForge: failed to load generated PNG.",
                error
            );

            // Предусматриваем возможность прямого скачивания,
            // даже если загрузка предпросмотра не удалась.

            elements.downloadLink.href = pngUrl;

            elements.downloadLink.download =
                `fractal-${jobId}.png`;

            elements.downloadLink.hidden = false;

            setStatusMessage(
                "Генерация завершена, но предпросмотр не загрузился. Попробуйте скачать PNG."
            );
        }
    }


    // =========================================
    // CANCEL GENERATION
    // =========================================

    async function cancelGeneration() {
        const jobId = state.activeJobId;

        if (jobId === null) {
            return;
        }

        elements.cancelButton.disabled = true;

        setStatusMessage(
            "Отправляем запрос на отмену..."
        );

        stopPolling();

        try {
            const response = await fetch(
                `${API_URL}/${encodeURIComponent(jobId)}/cancel`,
                {
                    method: "POST"
                }
            );

            if (response.status === 409) {
                // Задача могла завершиться непосредственно
                // перед отправкой запроса отмены.

                await pollGeneration(jobId);
                return;
            }

            if (!response.ok && response.status !== 204) {
                throw new Error(
                    await getApiError(response)
                );
            }

            setStatusMessage(
                "Запрос на отмену принят. Ожидаем остановки вычислений..."
            );

            schedulePolling(jobId, 250);

        } catch (error) {
            if (state.activeJobId !== jobId) {
                return;
            }

            elements.cancelButton.disabled = false;

            setStatusMessage(error.message);

            schedulePolling(jobId);
        }
    }


    // =========================================
    // VARIATION CONTROLS
    // =========================================

    function initializeVariationControls() {
        const toggles = elements.form.querySelectorAll(
            "[data-variation-toggle]"
        );

        toggles.forEach(toggle => {
            const weightInput =
                elements.form.querySelector(
                    `[data-variation-weight="${toggle.value}"]`
                );

            if (!weightInput) {
                return;
            }

            weightInput.disabled = !toggle.checked;

            toggle.addEventListener("change", () => {
                weightInput.disabled = !toggle.checked;
            });
        });
    }


    // =========================================
    // INITIALIZATION
    // =========================================

    function initialize() {
        initializeVariationControls();

        elements.form.addEventListener("submit", event => {
            event.preventDefault();

            void startGeneration();
        });

        elements.cancelButton.addEventListener("click", () => {
            void cancelGeneration();
        });

        setBusy(false);
        setProgress(0);

        setStatus("Ожидание", "idle");

        setStatusMessage(
            "Готово к запуску генерации."
        );

        window.addEventListener("beforeunload", () => {
            stopPolling();

            if (state.previewUrl !== null) {
                URL.revokeObjectURL(state.previewUrl);
            }
        });
    }

    initialize();

})();
