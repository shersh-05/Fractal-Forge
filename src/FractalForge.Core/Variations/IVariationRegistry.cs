namespace FractalForge.Core.Variations;

public interface IVariationRegistry
{
    IReadOnlyList<VariationKind> SupportedKinds { get; }
    IFractalVariation Get(VariationKind kind);
}