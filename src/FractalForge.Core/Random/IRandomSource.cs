namespace FractalForge.Core.Random;

public interface IRandomSource
{
    ulong NextUInt64();
    double NextDouble();
    int NextInt32(int exclusiveMax);
}