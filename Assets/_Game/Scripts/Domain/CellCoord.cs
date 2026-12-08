using System;

namespace PB.Domain
{
    /// <summary>Board cell. Row 0 is the top row, Col 0 the left column.</summary>
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public readonly byte Row;
        public readonly byte Col;
        public CellCoord(int row, int col) { Row = (byte)row; Col = (byte)col; }
        public int Index => Row * BoardModel.Size + Col;
        public bool Equals(CellCoord o) => Row == o.Row && Col == o.Col;
        public override bool Equals(object obj) => obj is CellCoord o && Equals(o);
        public override int GetHashCode() => Row * 31 + Col;
        public override string ToString() => "(" + Row + "," + Col + ")";
    }
}
