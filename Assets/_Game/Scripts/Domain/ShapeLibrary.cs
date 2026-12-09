using System;
using System.Collections.Generic;

namespace PB.Domain
{
    /// <summary>
    /// The core cat shape library: 37 orientations in 15 design families (J and Z are mirrors of L and S).
    /// Verified closed under partial clears by Tools/phase0/shape_library_check.py.
    /// </summary>
    public sealed class ShapeLibrary
    {
        readonly List<CatShape> shapes = new List<CatShape>();
        readonly Dictionary<string, CatShape> byId = new Dictionary<string, CatShape>();
        readonly Dictionary<string, CatShape> byKey = new Dictionary<string, CatShape>();
        readonly Dictionary<ulong, CatShape> byOriginMask = new Dictionary<ulong, CatShape>();

        public IReadOnlyList<CatShape> Shapes => shapes;

        public bool TryGet(string id, out CatShape shape) => byId.TryGetValue(id, out shape);

        /// <summary>Find a shape by its (already normalised, row-major sorted) cells. Used by partial-clear resolution.</summary>
        public bool TryGetByCells(CellCoord[] normalisedCells, out CatShape shape) =>
            byKey.TryGetValue(Key(normalisedCells), out shape);

        /// <summary>Allocation-free lookup: the footprint as a bitboard anchored at (0,0) (= PlacementMasks[0]).</summary>
        public bool TryGetByOriginMask(ulong originMask, out CatShape shape) => byOriginMask.TryGetValue(originMask, out shape);

        static string Key(CellCoord[] cells)
        {
            var sb = new System.Text.StringBuilder(cells.Length * 3);
            for (int i = 0; i < cells.Length; i++) sb.Append((char)('0' + cells[i].Row)).Append((char)('0' + cells[i].Col)).Append(',');
            return sb.ToString();
        }

        static (int r, int c)[] Rect(int h, int w)
        {
            var list = new List<(int, int)>();
            for (int r = 0; r < h; r++) for (int c = 0; c < w; c++) list.Add((r, c));
            return list.ToArray();
        }

        static readonly (string family, (int r, int c)[] cells)[] Families =
        {
            ("Single",     Rect(1, 1)),
            ("Short",      Rect(1, 2)),
            ("Long",       Rect(1, 3)),
            ("Stretch",    Rect(1, 4)),
            ("ExtraLong",  Rect(1, 5)),
            ("Chubby",     Rect(2, 2)),
            ("BigChubby",  Rect(3, 3)),
            ("Sleeping",   Rect(2, 3)),
            ("CurledMini", new[] { (0, 0), (1, 0), (1, 1) }),
            ("Curled",     new[] { (0, 0), (1, 0), (2, 0), (2, 1) }),   // L
            ("CurledJ",    new[] { (0, 1), (1, 1), (2, 1), (2, 0) }),   // J (mirror of L)
            ("Relaxing",   new[] { (0, 0), (0, 1), (0, 2), (1, 1) }),   // T
            ("Twisted",    new[] { (0, 1), (0, 2), (1, 0), (1, 1) }),   // S
            ("Lazy",       new[] { (0, 0), (0, 1), (1, 1), (1, 2) }),   // Z
            ("BigCurled",  new[] { (0, 0), (1, 0), (2, 0), (2, 1), (2, 2) }),
        };

        public static ShapeLibrary CreateCore()
        {
            var lib = new ShapeLibrary();
            foreach (var (family, baseCells) in Families)
            {
                var cur = baseCells;
                var seen = new HashSet<string>();
                int index = 0;
                for (int rot = 0; rot < 4; rot++)
                {
                    var norm = Normalise(cur);
                    string key = Key(norm);
                    if (seen.Add(key))
                    {
                        var shape = new CatShape(family + "_" + index, family, norm);
                        index++;
                        lib.shapes.Add(shape);
                        lib.byId[shape.Id] = shape;
                        lib.byKey[key] = shape;
                        lib.byOriginMask[shape.PlacementMasks[0]] = shape;
                    }
                    cur = Rotate90(cur);
                }
            }
            return lib;
        }

        static (int r, int c)[] Rotate90((int r, int c)[] cells)
        {
            var o = new (int, int)[cells.Length];
            for (int i = 0; i < cells.Length; i++) o[i] = (cells[i].c, -cells[i].r);
            return o;
        }

        static CellCoord[] Normalise((int r, int c)[] cells)
        {
            int minR = int.MaxValue, minC = int.MaxValue;
            foreach (var (r, c) in cells) { if (r < minR) minR = r; if (c < minC) minC = c; }
            var o = new CellCoord[cells.Length];
            for (int i = 0; i < cells.Length; i++) o[i] = new CellCoord(cells[i].r - minR, cells[i].c - minC);
            Array.Sort(o, (a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Col.CompareTo(b.Col));
            return o;
        }
    }
}
