namespace Questfall.Core;

/// <summary>
/// Stateless hashing: the same seed and coordinates always give the same
/// numbers. The whole world is computed from these, so nothing about an
/// unvisited room has to be stored.
/// </summary>
public static class Hash
{
    /// <summary>SplitMix64 finalizer: scrambles 64 bits.</summary>
    public static ulong Mix(ulong z)
    {
        z += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public static ulong Of(int seed, int x, int y, int salt)
    {
        ulong h = Mix((ulong)(uint)seed);
        h = Mix(h ^ (ulong)(uint)x);
        h = Mix(h ^ ((ulong)(uint)y << 1));
        return Mix(h ^ ((ulong)(uint)salt << 2));
    }

    /// <summary>A number in [0, 1) for this seed, place and purpose.</summary>
    public static double Unit(int seed, int x, int y, int salt) => (Of(seed, x, y, salt) >> 11) * (1.0 / (1UL << 53));

    /// <summary>A whole number from min to max, inclusive.</summary>
    public static int Range(int seed, int x, int y, int salt, int min, int max) =>
        min + (int)(Unit(seed, x, y, salt) * (max - min + 1));
}

/// <summary>A small, seedable random stream (xorshift64*), used for combat and loot rolls.</summary>
public sealed class Rng
{
    private ulong _state;

    public Rng(ulong seed)
    {
        _state = Hash.Mix(seed) | 1;
    }

    public ulong State => _state;

    public Rng Clone() => new(0) { _state = _state };

    public ulong NextBits()
    {
        _state ^= _state >> 12;
        _state ^= _state << 25;
        _state ^= _state >> 27;
        return _state * 0x2545F4914F6CDD1DUL;
    }

    public double NextDouble() => (NextBits() >> 11) * (1.0 / (1UL << 53));

    /// <summary>A whole number from min to max, inclusive.</summary>
    public int Range(int min, int max) => min + (int)(NextDouble() * (max - min + 1));

    public bool Chance(double p) => NextDouble() < p;
}
