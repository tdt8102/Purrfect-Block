namespace PB.Utils
{
    /// <summary>Seeded random source. All gameplay randomness goes through this (never UnityEngine.Random).</summary>
    public interface IRandom
    {
        uint NextUInt();
        /// <summary>Uniform integer in [0, maxExclusive).</summary>
        int NextInt(int maxExclusive);
    }
}
