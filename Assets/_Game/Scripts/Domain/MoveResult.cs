namespace PB.Domain
{
    public struct ScoreDelta
    {
        public int Placement;     // PointsPerCell x cells
        public int Clear;         // LineScores[n], before combo
        public int ComboBonus;    // extra from the combo multiplier (floor(Clear x mult) - Clear)
        public int PerfectBonus;
        public int Total => Placement + Clear + ComboBonus + PerfectBonus;
    }

    /// <summary>
    /// Everything that happened in one placement, enough for Presentation to build all effects without reading the
    /// Domain again. The engine owns and reuses one instance (and its fragment buffer): copy what you need before the
    /// next Place call.
    /// </summary>
    public sealed class MoveResult
    {
        public ushort InstanceId;
        public CatShape Shape;
        public CellCoord Anchor;
        public byte ClearedRows, ClearedCols;       // bit i = row/col i
        public ulong ClearedCellMask;               // unique cells (a crossing row+col counts its cell once)
        public int LinesCleared;
        public readonly FragmentPlan[] Fragments = new FragmentPlan[PartialClearResolver.MaxFragments];
        public int FragmentCount;
        public ScoreDelta Score;
        public int ComboCount;                      // after this move
        public bool ComboBroken;                    // combo was > 0 and dropped to 0 on this move
        public bool PerfectClear;
        public int ClearedCellCount => Bits.PopCount(ClearedCellMask);
    }
}
