using FractalForge.Core.Configuration;
using FractalForge.Core.Random;
using FractalForge.Core.Variations;

namespace FractalForge.Core.Generation;

public sealed class WeightedVariationSelector
{
    private readonly IFractalVariation[] _variations;
    private readonly double[] _cumulativeWeights;
    private readonly double _totalWeight;

    public WeightedVariationSelector(
        IReadOnlyList<WeightedVariation> variations,
        IVariationRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(variations);
        ArgumentNullException.ThrowIfNull(registry);

        if (variations.Count == 0)
            throw new ArgumentException("At least one variation must be specified.", nameof(variations));

        _variations = new IFractalVariation[variations.Count];
        _cumulativeWeights = new double[variations.Count];

        var registeredKinds = new HashSet<VariationKind>();
        var totalWeight = 0.0;

        for (var i = 0; i < variations.Count; i++)
        {
            var weightedVariation = variations[i];

            if (!Enum.IsDefined(weightedVariation.Kind))
                throw new ArgumentException($"Unknown variation: {weightedVariation.Kind}.", nameof(variations));

            if (!double.IsFinite(weightedVariation.Weight) || weightedVariation.Weight <= 0.0)
                throw new ArgumentException(
                    $"Weight for variation {weightedVariation.Kind} must be positive and finite.", nameof(variations));

            if (!registeredKinds.Add(weightedVariation.Kind))
                throw new ArgumentException(
                    $"Variation {weightedVariation.Kind} is specified more than once.", nameof(variations));

            var nextTotal = totalWeight + weightedVariation.Weight;

            if (!double.IsFinite(nextTotal))
                throw new ArgumentException("Total variation weight must be finite.", nameof(variations));

            if (nextTotal <= totalWeight)
                throw new ArgumentException(
                    "Variation weights cannot be represented accurately together.", nameof(variations));

            _variations[i] = registry.Get(weightedVariation.Kind);

            totalWeight = nextTotal;
            _cumulativeWeights[i] = totalWeight;
        }

        _totalWeight = totalWeight;
    }

    public IFractalVariation Select(IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var randomValue = random.NextDouble();

        if (!double.IsFinite(randomValue) || randomValue < 0.0 || randomValue >= 1.0)
            throw new InvalidOperationException("Random source must return a value in the range [0, 1).");

        var target = randomValue * _totalWeight;

        for (var i = 0; i < _cumulativeWeights.Length; i++)
            if (target < _cumulativeWeights[i])
                return _variations[i];
        
        return _variations[^1];
    }
}
