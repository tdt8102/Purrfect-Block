namespace PB.Domain
{
    /// <summary>Which rows/columns are full, computed from one snapshot so a cell shared by a row and a column counts once.</summary>
    public static class LineClearSystem
    {
        public static void Compute(ulong occupancy, out byte rows, out byte cols, out ulong cellMask)
        {
            int r = 0, c = 0;
            ulong mask = 0;
            for (int i = 0; i < BoardModel.Size; i++)
            {
                if ((occupancy & Bits.RowMasks[i]) == Bits.RowMasks[i]) { r |= 1 << i; mask |= Bits.RowMasks[i]; }
                if ((occupancy & Bits.ColMasks[i]) == Bits.ColMasks[i]) { c |= 1 << i; mask |= Bits.ColMasks[i]; }
            }
            rows = (byte)r; cols = (byte)c; cellMask = mask;
        }
    }
}
