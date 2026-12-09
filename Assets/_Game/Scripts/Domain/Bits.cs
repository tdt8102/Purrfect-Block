namespace PB.Domain
{
    /// <summary>Bit tricks on the 8x8 bitboard (bit index = row*8+col). No allocation.</summary>
    public static class Bits
    {
        public static readonly ulong[] RowMasks = BuildLines(true);
        public static readonly ulong[] ColMasks = BuildLines(false);
        public const ulong Col0 = 0x0101010101010101UL;
        public const ulong Col7 = 0x8080808080808080UL;

        static ulong[] BuildLines(bool rows)
        {
            var m = new ulong[BoardModel.Size];
            for (int a = 0; a < BoardModel.Size; a++)
                for (int b = 0; b < BoardModel.Size; b++)
                    m[a] |= 1UL << (rows ? a * BoardModel.Size + b : b * BoardModel.Size + a);
            return m;
        }

        public static int PopCount(ulong v)
        {
            v -= (v >> 1) & 0x5555555555555555UL;
            v = (v & 0x3333333333333333UL) + ((v >> 2) & 0x3333333333333333UL);
            v = (v + (v >> 4)) & 0x0F0F0F0F0F0F0F0FUL;
            return (int)((v * 0x0101010101010101UL) >> 56);
        }

        /// <summary>Index of the lowest set bit (row-major first cell); 64 when v == 0.</summary>
        public static int LowestBit(ulong v) => v == 0 ? 64 : PopCount((v & (~v + 1)) - 1);

        /// <summary>4-connected flood fill of seed inside 'within'.</summary>
        public static ulong Flood(ulong seed, ulong within)
        {
            ulong f = seed & within;
            while (true)
            {
                ulong n = (f | ((f << 1) & ~Col0) | ((f >> 1) & ~Col7) | (f << 8) | (f >> 8)) & within;
                if (n == f) return f;
                f = n;
            }
        }
    }
}
