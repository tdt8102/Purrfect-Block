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
        public readonly CellCoord[] Cells;
        public readonly int Width;
        public readonly int Height;
        /// <summary>Bitboard of the footprint placed at each anchor (index = row*8+col); 0 when it would leave the board.</summary>
        public readonly ulong[] PlacementMasks;

        public int CellCount => Cells.Length;

        public CatShape(string id, string family, CellCoord[] cells)
        {
            Id = id; Family = family; Cells = cells;
            int maxR = 0, maxC = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                if (cells[i].Row > maxR) maxR = cells[i].Row;
                if (cells[i].Col > maxC) maxC = cells[i].Col;
            }
            Height = maxR + 1; Width = maxC + 1;
            PlacementMasks = new ulong[BoardModel.Size * BoardModel.Size];
            for (int r = 0; r < BoardModel.Size; r++)
            for (int c = 0; c < BoardModel.Size; c++)
            {
                if (r + Height > BoardModel.Size || c + Width > BoardModel.Size) continue;
                ulong mask = 0;
                for (int i = 0; i < cells.Length; i++)
                    mask |= 1UL << ((r + cells[i].Row) * BoardModel.Size + (c + cells[i].Col));
                PlacementMasks[r * BoardModel.Size + c] = mask;
            }
        }

        public bool Contains(int row, int col)
        {
            for (int i = 0; i < Cells.Length; i++)
                if (Cells[i].Row == row && Cells[i].Col == col) return true;
            return false;
        }

        public override string ToString() => Id;
    }
}
