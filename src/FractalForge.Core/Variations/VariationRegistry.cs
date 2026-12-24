namespace FractalForge.Core.Variations;

public sealed class VariationRegistry : IVariationRegistry
{
    private readonly IFractalVariation[] _variations;

    public IReadOnlyList<VariationKind> SupportedKinds { get; }

    public VariationRegistry(IEnumerable<IFractalVariation> variations)
    {
        ArgumentNullException.ThrowIfNull(variations);

        _variations = [.. variations];

        var registeredKinds = new HashSet<VariationKind>();
        var supportedKinds = new VariationKind[_variations.Length];

        for (var i = 0; i < _variations.Length; i++)
        {
            var variation = _variations[i];

            if (!Enum.IsDefined(variation.Kind))
                throw new InvalidOperationException($"Variation '{variation.Kind}' has an invalid kind.");

            if (!registeredKinds.Add(variation.Kind))
                throw new InvalidOperationException($"Variation '{variation.Kind}' is already registered.");

            supportedKinds[i] = variation.Kind;
        }

        SupportedKinds = Array.AsReadOnly(supportedKinds);
    }

    public IFractalVariation Get(VariationKind kind)
    {
        if (!Enum.IsDefined(kind)) throw new ArgumentOutOfRangeException(nameof(kind));

        foreach (var variation in _variations)
            if (variation.Kind == kind)
                return variation;

        throw new NotSupportedException($"Variation '{kind}' is not registered.");
    }
}