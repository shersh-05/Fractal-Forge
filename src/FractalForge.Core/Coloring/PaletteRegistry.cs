using FractalForge.Core.Configuration;

namespace FractalForge.Core.Coloring;

public sealed class PaletteRegistry : IPaletteRegistry
{
    private readonly IPalette[] _palettes;

    public IReadOnlyList<PaletteKind> SupportedKinds { get; }

    public PaletteRegistry(IEnumerable<IPalette> palettes)
    {
        ArgumentNullException.ThrowIfNull(palettes);

        _palettes = [.. palettes];

        var registeredKinds = new HashSet<PaletteKind>();
        var supportedKinds = new PaletteKind[_palettes.Length];

        for (var i = 0; i < _palettes.Length; i++)
        {
            var palette = _palettes[i];

            if (!Enum.IsDefined(palette.Kind))
                throw new InvalidOperationException($"Palette '{palette.Kind}' has an invalid kind.");

            if (!registeredKinds.Add(palette.Kind))
                throw new InvalidOperationException($"Palette '{palette.Kind}' is already registered.");

            supportedKinds[i] = palette.Kind;
        }

        SupportedKinds = Array.AsReadOnly(supportedKinds);
    }

    public IPalette Get(PaletteKind kind)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));

        foreach (var palette in _palettes)
            if (palette.Kind == kind)
                return palette;

        throw new NotSupportedException($"Palette '{kind}' is not registered.");
    }
}