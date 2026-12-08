using System;

namespace PB.Domain
{
    /// <summary>
    /// Immutable polyomino footprint. Cells are normalised (min row = min col = 0) and sorted row-major.
    /// Each orientation is a separate shape: pieces cannot be rotated by the player.
    /// </summary>
    public sealed class CatShape
    {
        public readonly string Id;      // e.g. "Curled_2"
        public readonly string Family;  // e.g. "Curled"
        public readonly int Width;
        public readonly int Height;
        readonly CellCoord[] cells;
        readonly ulong[] masks;

        /// <summary>Normalised footprint cells (row-major). Read-only: a shape must never change after its masks are built.</summary>
        public ReadOnlySpan<CellCoord> Cells => cells;
        /// <summary>Bitboard of the footprint placed at each anchor (index = row*8+col); 0 when it would leave the board.</summary>
        public ReadOnlySpan<ulong> PlacementMasks => masks;

        public int CellCount => cells.Length;

        public CatShape(string id, string family, CellCoord[] cellsIn)
        {
            Id = id; Family = family;
            var cells = (CellCoord[])cellsIn.Clone();   // own copy: later changes to the caller's array cannot desync the masks
            this.cells = cells;
            int maxR = 0, maxC = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Row > maxR) maxR = cells[i].Row;
                if (cells[i].Col > maxC) maxC = cells[i].Col;
            }
            Height = maxR + 1; Width = maxC + 1;
            masks = new ulong[BoardModel.Size * BoardModel.Size];
            for (int r = 0; r < BoardModel.Size; r++)
            for (int c = 0; c < BoardModel.Size; c++)
            {
                if (r + Height > BoardModel.Size || c + Width > BoardModel.Size) continue;
                ulong mask = 0;
                for (int i = 0; i < cells.Length; i++)
                    mask |= 1UL << ((r + cells[i].Row) * BoardModel.Size + (c + cells[i].Col));
                masks[r * BoardModel.Size + c] = mask;
            }
        }

        public bool Contains(int row, int col)
        {
            for (int i = 0; i < cells.Length; i++)
                if (cells[i].Row == row && cells[i].Col == col) return true;
            return false;
        }

        public override string ToString() => Id;
    }
}
