using System;

namespace PB.Domain
{
    /// <summary>
    /// 8x8 board. The cell array is the truth; the bitboard is a derived index kept in sync on every write.
    /// Also owns the instance table (who is on the board) and recycles instance ids: a live board never needs more
    /// than 64 + 64 ids, so ids stay small and are reused once an instance has left the board.
    /// </summary>
    public sealed class BoardModel
    {
        public const int Size = 8;
        public const int MaxInstanceId = 255;
        readonly CellState[] cells = new CellState[Size * Size];
        readonly CatInstance[] instances = new CatInstance[MaxInstanceId + 1];
        readonly ushort[] freeIds = new ushort[MaxInstanceId];
        int freeCount;
        ulong occupancy;

        public BoardModel() { ResetIds(); }

        public ulong Occupancy => occupancy;
        public CellState Get(int row, int col) => cells[row * Size + col];
        public bool IsOccupied(int row, int col) => (occupancy >> (row * Size + col) & 1UL) != 0;
        public CatInstance GetInstance(ushort id) => instances[id];

        /// <summary>Number of instances currently on the board.</summary>
        public int InstanceCount => MaxInstanceId - freeCount;

        /// <summary>Whole footprint inside the board and on empty cells.</summary>
        public bool CanPlace(CatShape shape, CellCoord anchor)
        {
            if (!anchor.InBoard) return false;
            ulong mask = shape.PlacementMasks[anchor.Index];
            return mask != 0UL && (occupancy & mask) == 0UL;
        }

        public bool CanPlaceAnywhere(CatShape shape)
        {
            var masks = shape.PlacementMasks;
            for (int i = 0; i < masks.Length; i++)
            {
                ulong m = masks[i];
                if (m != 0UL && (occupancy & m) == 0UL) return true;
            }
            return false;
        }

        // Write access is internal: only GameEngine (same assembly) may mutate the board.
        internal ushort Place(CatShape shape, CellCoord anchor, ushort parentId, byte colorId)
        {
            if (!CanPlace(shape, anchor)) throw new InvalidOperationException("Invalid placement " + shape.Id + " at " + anchor);
            ushort id = AllocId();
            ulong mask = shape.PlacementMasks[anchor.Index];
            Write(shape, anchor, id, colorId);
            instances[id] = new CatInstance(id, parentId, shape, colorId, anchor, mask);
            return id;
        }

        /// <summary>Turn the given cells of a (surviving) fragment into a new instance. Cells must already belong to its parent.</summary>
        internal ushort Adopt(CatShape shape, CellCoord anchor, ushort parentId, byte colorId)
        {
            ushort id = AllocId();
            ulong mask = shape.PlacementMasks[anchor.Index];
            Write(shape, anchor, id, colorId);
            instances[id] = new CatInstance(id, parentId, shape, colorId, anchor, mask);
            return id;
        }

        void Write(CatShape shape, CellCoord anchor, ushort id, byte colorId)
        {
            for (int i = 0; i < shape.Cells.Length; i++)
            {
                int idx = (anchor.Row + shape.Cells[i].Row) * Size + (anchor.Col + shape.Cells[i].Col);
                cells[idx] = new CellState { CatInstanceId = id, LocalIndex = (byte)i, ColorId = colorId };
            }
            occupancy |= shape.PlacementMasks[anchor.Index];
        }

        internal void ClearCells(ulong mask)
        {
            for (ulong m = mask; m != 0; m &= m - 1) cells[Bits.LowestBit(m)] = default;
            occupancy &= ~mask;
        }

        /// <summary>Drop an instance from the table; its id becomes reusable. Its cells must already be cleared or re-adopted.</summary>
        internal void Release(ushort id)
        {
            if (!instances[id].Alive) return;
            instances[id] = default;
            freeIds[freeCount++] = id;
        }

        internal void Clear()
        {
            Array.Clear(cells, 0, cells.Length);
            Array.Clear(instances, 0, instances.Length);
            occupancy = 0UL;
            ResetIds();
        }

        ushort AllocId()
        {
            if (freeCount == 0) throw new InvalidOperationException("Instance ids exhausted");
            return freeIds[--freeCount];
        }

        void ResetIds()
        {
            // lowest id is handed out first
            freeCount = 0;
            for (int id = MaxInstanceId; id >= 1; id--) freeIds[freeCount++] = (ushort)id;
        }

        /// <summary>Rebuild the bitboard from the cell array (used by invariant tests).</summary>
        public ulong RebuildOccupancy()
        {
            ulong o = 0;
            for (int i = 0; i < cells.Length; i++) if (cells[i].Occupied) o |= 1UL << i;
            return o;
        }

        /// <summary>Invariant check for tests: every cell points to a live instance that claims it, with the right local index.</summary>
        public bool InstancesConsistent()
        {
            ulong claimed = 0;
            for (int id = 1; id <= MaxInstanceId; id++)
            {
                var inst = instances[id];
                if (!inst.Alive) continue;
                if ((claimed & inst.CellMask) != 0) return false;
                claimed |= inst.CellMask;
            }
            if (claimed != occupancy) return false;
            for (int i = 0; i < cells.Length; i++)
            {
                if (!cells[i].Occupied) continue;
                var inst = instances[cells[i].CatInstanceId];
                if (!inst.Alive || (inst.CellMask >> i & 1UL) == 0) return false;
                int local = Bits.PopCount(inst.CellMask & ((1UL << i) - 1));
                if (cells[i].LocalIndex != local) return false;
            }
            return true;
        }
    }
}
