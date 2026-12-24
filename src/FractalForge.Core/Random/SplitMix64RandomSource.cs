namespace FractalForge.Core.Random;

public sealed class SplitMix64RandomSource(long seed) : IRandomSource
{
    private const ulong Gamma = 0x9E3779B97F4A7C15UL;
    private const ulong MixMultiplier1 = 0xBF58476D1CE4E5B9UL;
    private const ulong MixMultiplier2 = 0x94D049BB133111EBUL;
    private const double DoubleScale = 1.0 / 9007199254740992.0;

    private ulong _state = unchecked((ulong)seed);

    public ulong NextUInt64()
    {
        _state = unchecked(_state + Gamma);
        return Mix(_state);
    }

    public int NextInt32(int exclusiveMax)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(exclusiveMax);

        var bound = (ulong)exclusiveMax;

        var threshold = unchecked(0UL - bound) % bound;

        while (true)
        {
            var value = NextUInt64();

            if (value >= threshold) return (int)(value % bound);
        }
    }

    public double NextDouble() => (NextUInt64() >> 11) * DoubleScale;

    public static long DeriveWorkerSeed(long masterSeed, int workerIndex)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(workerIndex);

        var workerOffset = unchecked((ulong)workerIndex * Gamma);
        var workerState = unchecked((ulong)masterSeed + workerOffset);

        return unchecked((long)Mix(workerState));
    }

    private static ulong Mix(ulong value)
    {
        unchecked
        {
            value = (value ^ (value >> 30)) * MixMultiplier1;
            value = (value ^ (value >> 27)) * MixMultiplier2;

            return value ^ (value >> 31);
        }
    }
}