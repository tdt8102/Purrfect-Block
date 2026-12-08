namespace PB.Utils
{
    /// <summary>PCG32 (XSH-RR). Deterministic across platforms; state is serialisable for save/replay.</summary>
    public sealed class Pcg32 : IRandom
    {
        const ulong Multiplier = 6364136223846793005UL;
        ulong state;
        ulong inc;

        public Pcg32(ulong seed, ulong sequence = 54UL)
        {
            Reseed(seed, sequence);
        }

        public ulong State => state;
        public ulong Increment => inc;

        public void Reseed(ulong seed, ulong sequence)
        {
            state = 0;
            inc = (sequence << 1) | 1UL;
            NextUInt();
            state += seed;
            NextUInt();
        }

        public void Restore(ulong savedState, ulong savedInc)
        {
            state = savedState;
            inc = savedInc | 1UL;
        }

        public uint NextUInt()
        {
            ulong old = state;
            state = unchecked(old * Multiplier + inc);
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            // Unbiased bounded generation (Lemire-style rejection on 32-bit threshold).
            uint bound = (uint)maxExclusive;
            uint threshold = unchecked((uint)(-(int)bound)) % bound;
            while (true)
            {
                uint r = NextUInt();
                if (r >= threshold) return (int)(r % bound);
            }
        }
    }
}
