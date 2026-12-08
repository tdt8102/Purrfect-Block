using System;

namespace PB.Domain
{
    /// <summary>8x8 board. Cell array is the truth; the bitboard is a derived index kept in sync on every write.</summary>
    public sealed class BoardModel
    {
        public const int Size = 8;
        readonly CellState[] cells = new CellState[Size * Size];
        ulong occupancy;

        public ulong Occupancy => occupancy;
        public CellState Get(int row, int col) => cells[row * Size + col];
        public bool IsOccupied(int row, int col) => (occupancy >> (row * Size + col) & 1UL) != 0;

        /// <summary>Whole footprint inside the board and on empty cells.</summary>
        public bool CanPlace(CatShape shape, CellCoord anchor)
        {
            if (anchor.Row >= Size || anchor.Col >= Size) return false;
            ulong mask = shape.PlacementMasks[anchor.Index];
            return mask != 0UL && (occupancy & mask) == 0UL;
        }

        public bool CanPlaceAnywhere(CatShape shape)
        {
            for (int i = 0; i < shape.PlacementMasks.Length; i++)
            {
                ulong m = shape.PlacementMasks[i];
                if (m != 0UL && (occupancy & m) == 0UL) return true;
            }
            return false;
        }

        // Write access is internal: only GameEngine (same assembly) may mutate the board.
        internal void Place(CatShape shape, CellCoord anchor, ushort instanceId, byte colorId)
        {
            if (!CanPlace(shape, anchor)) throw new InvalidOperationException("Invalid placement " + shape.Id + " at " + anchor);
            for (int i = 0; i < shape.Cells.Length; i++)
            {
                int idx = (anchor.Row + shape.Cells[i].Row) * Size + (anchor.Col + shape.Cells[i].Col);
                cells[idx] = new CellState { CatInstanceId = instanceId, LocalIndex = (byte)i, ColorId = colorId };
            }
            occupancy |= shape.PlacementMasks[anchor.Index];
        }

        internal void Clear()
        {
            Array.Clear(cells, 0, cells.Length);
            occupancy = 0UL;
        }

        /// <summary>Rebuild the bitboard from the cell array (used by invariant tests).</summary>
        public ulong RebuildOccupancy()
        {
            ulong o = 0;
            for (int i = 0; i < cells.Length; i++) if (cells[i].Occupied) o |= 1UL << i;
            return o;
        }
    }
}
