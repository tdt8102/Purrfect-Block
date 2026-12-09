using System;

namespace PB.Domain
{
    /// <summary>
    /// The only entry point that mutates the board. One Place = validate, write cells, clear full lines, split cats
    /// left across a clear into fragments, score. Atomic: an invalid placement throws and changes nothing.
    /// Tray handling and hand generation live one layer up (GameSession).
    /// </summary>
    public sealed class GameEngine
    {
        public BoardModel Board { get; } = new BoardModel();
        public ScoringRules Rules { get; }
        public int Score { get; private set; }
        public int ComboCount { get; private set; }
        public int MissCount { get; private set; }

        readonly ShapeLibrary library;
        readonly MoveResult result = new MoveResult();

        public GameEngine(ShapeLibrary library, ScoringRules rules = null)
        {
            this.library = library ?? throw new ArgumentNullException(nameof(library));
            Rules = rules ?? ScoringRules.Default();
        }

        public bool CanPlace(CatShape shape, CellCoord anchor) => Board.CanPlace(shape, anchor);

        /// <summary>The returned object is reused by the next call.</summary>
        public MoveResult Place(CatShape shape, CellCoord anchor, byte colorId = 0)
        {
            if (!Board.CanPlace(shape, anchor)) throw new InvalidOperationException("Invalid placement " + shape.Id + " at " + anchor);
            var r = result;
            r.FragmentCount = 0;
            r.ClearedRows = 0; r.ClearedCols = 0; r.ClearedCellMask = 0; r.LinesCleared = 0;
            r.PerfectClear = false; r.ComboBroken = false;

            r.InstanceId = Board.Place(shape, anchor, 0, colorId);
            r.Shape = shape; r.Anchor = anchor;

            LineClearSystem.Compute(Board.Occupancy, out r.ClearedRows, out r.ClearedCols, out r.ClearedCellMask);
            r.LinesCleared = Bits.PopCount(r.ClearedRows) + Bits.PopCount(r.ClearedCols);
            if (r.ClearedCellMask != 0) ApplyClear(r);

            r.PerfectClear = r.ClearedCellMask != 0 && Board.Occupancy == 0;
            ScoreMove(r, shape.CellCount);
            return r;
        }

        /// <summary>
        /// Setup placement for level start states, debug tools and tests: writes the cat without clearing lines or
        /// scoring (a full row stays on the board until a normal Place triggers the clear check).
        /// </summary>
        public ushort PlaceRaw(CatShape shape, CellCoord anchor, byte colorId = 0)
        {
            if (!Board.CanPlace(shape, anchor)) throw new InvalidOperationException("Invalid placement " + shape.Id + " at " + anchor);
            return Board.Place(shape, anchor, 0, colorId);
        }

        void ApplyClear(MoveResult r)
        {
            r.FragmentCount = PartialClearResolver.Resolve(Board, library, r.ClearedCellMask, r.Fragments);
            Board.ClearCells(r.ClearedCellMask);
            for (int i = 0; i < r.FragmentCount; i++)
            {
                ref var f = ref r.Fragments[i];
                if (!f.Cleared) f.NewInstanceId = Board.Adopt(f.Shape, f.Anchor, f.ParentId, f.ColorId);
                // plans are grouped by parent, so a parent is released after its last fragment (ids stay unique inside one move)
                bool lastOfParent = i + 1 == r.FragmentCount || r.Fragments[i + 1].ParentId != f.ParentId;
                if (lastOfParent) Board.Release(f.ParentId);
            }
        }

        void ScoreMove(MoveResult r, int cells)
        {
            var d = new ScoreDelta { Placement = Rules.PointsPerCell * cells };
            int before = ComboCount;
            if (r.LinesCleared > 0)
            {
                ComboCount++; MissCount = 0;
                d.Clear = Rules.LineScore(r.LinesCleared);
                d.ComboBonus = (int)Math.Floor(d.Clear * Rules.Multiplier(ComboCount)) - d.Clear;
                if (r.PerfectClear) d.PerfectBonus = Rules.PerfectClearBonus;
            }
            else
            {
                MissCount++;
                if (MissCount > Rules.ComboGraceMoves) { ComboCount = 0; MissCount = 0; }
            }
            r.ComboBroken = before > 0 && ComboCount == 0;
            r.ComboCount = ComboCount;
            r.Score = d;
            Score += d.Total;
        }

        public void Reset()
        {
            Board.Clear();
            Score = 0; ComboCount = 0; MissCount = 0;
        }
    }
}
