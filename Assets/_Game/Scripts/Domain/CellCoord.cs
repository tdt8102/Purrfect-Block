using System;

namespace PB.Domain
{
    /// <summary>
    /// Board cell. Row 0 is the top row, Col 0 the left column. Holds plain ints so an out-of-range coordinate is
    /// rejected by the validator instead of silently wrapping into a legal cell.
    /// </summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public readonly int Row;
        public readonly int Col;
        public CellCoord(int row, int col) { Row = row; Col = col; }
        public bool InBoard => (uint)Row < BoardModel.Size && (uint)Col < BoardModel.Size;
        public int Index => Row * BoardModel.Size + Col;
        public bool Equals(CellCoord o) => Row == o.Row && Col == o.Col;
        public override bool Equals(object obj) => obj is CellCoord o && Equals(o);
        public override int GetHashCode() => Row * 31 + Col;
        public override string ToString() => "(" + Row + "," + Col + ")";
    }
}
