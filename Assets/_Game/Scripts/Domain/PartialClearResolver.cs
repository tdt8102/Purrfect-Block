namespace PB.Domain
{
    /// <summary>
    /// Splits every instance touched by a clear into 4-connected fragments (cleared part and surviving part).
    /// Deterministic: instances in ascending id, fragments by their row-major first cell. No RNG, no allocation.
    /// A fragment missing from the library (only possible for future non-core shapes) falls back to Single cells.
    /// </summary>
    public static class PartialClearResolver
    {
        public const int MaxFragments = BoardModel.Size * BoardModel.Size;

        /// <summary>Read-only: fills 'plans' (capacity MaxFragments) and returns how many were written. Surviving plans have NewInstanceId 0 until the engine assigns ids.</summary>
        public static int Resolve(BoardModel board, ShapeLibrary lib, ulong clearedMask, FragmentPlan[] plans)
        {
            int n = 0;
            for (int id = 1; id <= BoardModel.MaxInstanceId; id++)
            {
                var inst = board.GetInstance((ushort)id);
                if (!inst.Alive || (inst.CellMask & clearedMask) == 0) continue;
                n = Split(inst, inst.CellMask & clearedMask, true, lib, plans, n);
                n = Split(inst, inst.CellMask & ~clearedMask, false, lib, plans, n);
            }
            return n;
        }

        static int Split(in CatInstance inst, ulong cells, bool cleared, ShapeLibrary lib, FragmentPlan[] plans, int n)
        {
            while (cells != 0)
            {
                ulong comp = Bits.Flood(1UL << Bits.LowestBit(cells), cells);
                cells &= ~comp;
                if (!TryShape(comp, lib, out var shape, out var anchor))
                {
                    // fallback: each cell becomes a Single
                    lib.TryGet("Single_0", out var single);
                    while (comp != 0)
                    {
                        int bit = Bits.LowestBit(comp);
                        ulong one = 1UL << bit;
                        comp &= ~one;
                        plans[n++] = Make(inst, single, new CellCoord(bit / BoardModel.Size, bit % BoardModel.Size), one, cleared);
                    }
                    continue;
                }
                plans[n++] = Make(inst, shape, anchor, comp, cleared);
            }
            return n;
        }

        static FragmentPlan Make(in CatInstance inst, CatShape shape, CellCoord anchor, ulong mask, bool cleared) => new FragmentPlan
        { ParentId = inst.Id, Shape = shape, Anchor = anchor, CellMask = mask, ColorId = inst.ColorId, Cleared = cleared };

        static bool TryShape(ulong mask, ShapeLibrary lib, out CatShape shape, out CellCoord anchor)
        {
            int row = Bits.LowestBit(mask) / BoardModel.Size;
            int col = 0;
            while ((mask & Bits.ColMasks[col]) == 0) col++;
            anchor = new CellCoord(row, col);
            return lib.TryGetByOriginMask(mask >> (row * BoardModel.Size + col), out shape);
        }
    }
}
