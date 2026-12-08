namespace PB.Domain
{
    /// <summary>Per-cell occupancy. The source of truth for the board; models and animation never decide this.</summary>
    public struct CellState
    {
        public ushort CatInstanceId; // 0 = empty
        public byte LocalIndex;      // index of this cell within the owning shape
        public byte ColorId;         // display colour id (gameplay config)
        public bool Occupied => CatInstanceId != 0;
    }
}
