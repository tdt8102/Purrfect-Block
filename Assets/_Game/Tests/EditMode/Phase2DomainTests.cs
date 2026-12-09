using System.Collections.Generic;
using NUnit.Framework;
using PB.Domain;
using PB.Gameplay;
using PB.Utils;

namespace PB.Tests
{
    /// <summary>Phase 2 gate: TEST_PLAN U01-U06 plus scoring, ids and fuzz invariants.</summary>
    public class Phase2DomainTests
    {
        static readonly ShapeLibrary Lib = ShapeLibrary.CreateCore();
        static CatShape S(string id) { Assert.IsTrue(Lib.TryGet(id, out var s), id); return s; }

        // fill row r (0-based) except the given columns with Singles, no clearing
        static void FillRowRaw(GameEngine e, int row, params int[] skipCols)
        {
            var single = S("Single_0");
            for (int c = 0; c < 8; c++)
            {
                bool skip = false; foreach (var k in skipCols) skip |= k == c;
                if (!skip) e.PlaceRaw(single, new CellCoord(row, c));
            }
        }
        static void FillColRaw(GameEngine e, int col, params int[] skipRows)
        {
            var single = S("Single_0");
            for (int r = 0; r < 8; r++)
            {
                bool skip = false; foreach (var k in skipRows) skip |= k == r;
                if (!skip && !e.Board.IsOccupied(r, col)) e.PlaceRaw(single, new CellCoord(r, col));
            }
        }

        [Test]
        public void U01_new_engine_board_is_empty_with_empty_instance_table()
        {
            var e = new GameEngine(Lib);
            Assert.AreEqual(0UL, e.Board.Occupancy);
            Assert.AreEqual(0, e.Board.InstanceCount);
            for (int id = 1; id <= BoardModel.MaxInstanceId; id++) Assert.IsFalse(e.Board.GetInstance((ushort)id).Alive);
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) Assert.AreEqual(0, e.Board.Get(r, c).CatInstanceId);
        }

        [Test]
        public void U02_placement_at_edges_records_instance_and_cells()
        {
            var e = new GameEngine(Lib);
            var shape = S("BigCurled_0");
            var r = e.Place(shape, new CellCoord(5, 5), 7);   // flush to bottom-right corner
            var inst = e.Board.GetInstance(r.InstanceId);
            Assert.IsTrue(inst.Alive); Assert.AreSame(shape, inst.Shape); Assert.AreEqual(7, inst.ColorId);
            Assert.AreEqual(shape.PlacementMasks[5 * 8 + 5], e.Board.Occupancy);
            Assert.IsTrue(e.Board.InstancesConsistent());
            Assert.IsFalse(e.CanPlace(shape, new CellCoord(5, 6)), "right edge");
            Assert.IsFalse(e.CanPlace(shape, new CellCoord(6, 5)), "bottom edge");
            Assert.IsFalse(e.CanPlace(shape, new CellCoord(-1, 0)), "top edge");
            Assert.IsFalse(e.CanPlace(shape, new CellCoord(0, -1)), "left edge");
        }

        [Test]
        public void U02_rejected_placement_changes_nothing()
        {
            var s = new GameSession(Lib, new[] { "Single" }, 3, 1);
            s.Engine.PlaceRaw(S("Single_0"), new CellCoord(0, 0));
            ulong occ = s.Engine.Board.Occupancy; int score = s.Score; var tray0 = s.Tray[0];
            Assert.Throws<System.InvalidOperationException>(() => s.Place(0, new CellCoord(0, 0), out _));   // overlap
            Assert.Throws<System.InvalidOperationException>(() => s.Place(0, new CellCoord(8, 0), out _));   // off board
            Assert.AreEqual(occ, s.Engine.Board.Occupancy); Assert.AreEqual(score, s.Score);
            Assert.AreEqual(tray0.Shape, s.Tray[0].Shape); Assert.IsFalse(s.Tray[0].Used);
        }

        [Test]
        public void U03_full_row_clears_exactly_eight_cells()
        {
            for (int row = 0; row < 8; row++)
            {
                var e = new GameEngine(Lib);
                FillRowRaw(e, row, 3);
                var r = e.Place(S("Single_0"), new CellCoord(row, 3));
                Assert.AreEqual(1, r.LinesCleared); Assert.AreEqual(1 << row, r.ClearedRows); Assert.AreEqual(0, r.ClearedCols);
                Assert.AreEqual(8, r.ClearedCellCount);
                Assert.AreEqual(0UL, e.Board.Occupancy);
                Assert.IsTrue(r.PerfectClear);
            }
        }

        [Test]
        public void U03_full_column_clears_exactly_eight_cells()
        {
            for (int col = 0; col < 8; col++)
            {
                var e = new GameEngine(Lib);
                FillColRaw(e, col, 2);
                var r = e.Place(S("Single_0"), new CellCoord(2, col));
                Assert.AreEqual(1, r.LinesCleared); Assert.AreEqual(1 << col, r.ClearedCols); Assert.AreEqual(8, r.ClearedCellCount);
            }
        }

        [Test]
        public void U03_seven_of_eight_does_not_clear_and_keeps_cells()
        {
            var e = new GameEngine(Lib);
            FillRowRaw(e, 4, 6, 7);
            var r = e.Place(S("Single_0"), new CellCoord(4, 6));   // 7/8
            Assert.AreEqual(0, r.LinesCleared); Assert.AreEqual(0, r.FragmentCount);
            for (int c = 0; c < 7; c++) Assert.IsTrue(e.Board.IsOccupied(4, c));
            Assert.IsFalse(e.Board.IsOccupied(4, 7));
        }

        [Test]
        public void U04_two_rows_clear_sixteen_cells_in_one_move()
        {
            var e = new GameEngine(Lib);
            FillRowRaw(e, 2, 0, 1); FillRowRaw(e, 3, 0, 1);
            var r = e.Place(S("Chubby_0"), new CellCoord(2, 0));
            Assert.AreEqual(2, r.LinesCleared); Assert.AreEqual(16, r.ClearedCellCount);
            Assert.AreEqual(0UL, e.Board.Occupancy);
        }

        [Test]
        public void U04_row_and_column_crossing_count_two_lines_and_fifteen_cells()
        {
            var e = new GameEngine(Lib);
            FillRowRaw(e, 3, 3); FillColRaw(e, 3, 3);
            e.PlaceRaw(S("Single_0"), new CellCoord(0, 0));   // bystander survives
            var r = e.Place(S("Single_0"), new CellCoord(3, 3));
            Assert.AreEqual(2, r.LinesCleared); Assert.AreEqual(15, r.ClearedCellCount);
            Assert.AreEqual(1UL, e.Board.Occupancy, "only the bystander is left");
            Assert.IsFalse(r.PerfectClear);
        }

        [Test]
        public void U04_scoring_uses_unique_lines_and_combo_rules()
        {
            var e = new GameEngine(Lib);
            FillRowRaw(e, 3, 3); FillColRaw(e, 3, 3);
            e.PlaceRaw(S("Single_0"), new CellCoord(0, 0));
            var r = e.Place(S("Single_0"), new CellCoord(3, 3));
            Assert.AreEqual(1, r.Score.Placement); Assert.AreEqual(30, r.Score.Clear); Assert.AreEqual(0, r.Score.ComboBonus);   // combo 1 -> x1.0
            Assert.AreEqual(1, r.ComboCount);
            Assert.AreEqual(31, e.Score);
        }

        [Test]
        public void Combo_multiplier_grace_and_reset()
        {
            var single = S("Single_0");
            var e = new GameEngine(Lib);
            for (int i = 0; i < 3; i++)
            {
                FillRowRaw(e, 0, 0);
                var r = e.Place(single, new CellCoord(0, 0));
                Assert.AreEqual(i + 1, r.ComboCount);
                float mult = e.Rules.Multiplier(i + 1);
                Assert.AreEqual((int)System.Math.Floor(10 * mult) - 10, r.Score.ComboBonus, "clear " + i);
            }
            // two misses are tolerated, the third drops the combo
            var m1 = e.Place(single, new CellCoord(0, 0)); Assert.AreEqual(3, m1.ComboCount);
            var m2 = e.Place(single, new CellCoord(0, 1)); Assert.AreEqual(3, m2.ComboCount);
            var m3 = e.Place(single, new CellCoord(0, 2)); Assert.AreEqual(0, m3.ComboCount); Assert.IsTrue(m3.ComboBroken);
        }

        [Test]
        public void Perfect_clear_adds_the_configured_bonus()
        {
            var e = new GameEngine(Lib);
            FillRowRaw(e, 5, 2);
            var r = e.Place(S("Single_0"), new CellCoord(5, 2));
            Assert.IsTrue(r.PerfectClear); Assert.AreEqual(500, r.Score.PerfectBonus); Assert.AreEqual(1 + 10 + 500, r.Score.Total);
        }

        [Test]
        public void Scoring_numbers_come_from_the_rules_not_hardcoded()
        {
            var rules = new ScoringRules(3, new[] { 100 }, 0, new[] { 1f }, 0);
            var e = new GameEngine(Lib, rules);
            FillRowRaw(e, 0, 7);
            e.PlaceRaw(S("Single_0"), new CellCoord(1, 0));
            var r = e.Place(S("Single_0"), new CellCoord(0, 7));
            Assert.AreEqual(3, r.Score.Placement); Assert.AreEqual(100, r.Score.Clear); Assert.AreEqual(0, r.Score.PerfectBonus);
        }

        // ---- U05: all 513 partial-clear scenarios from the Phase 0 script --------------------------------------------

        [Test]
        public void U05_partial_clear_513_scenarios_resolve_inside_the_library()
        {
            int scenarios = 0;
            var plans = new FragmentPlan[PartialClearResolver.MaxFragments];
            foreach (var shape in Lib.Shapes)
            {
                var rows = new SortedSet<int>(); var cols = new SortedSet<int>();
                foreach (var c in shape.Cells) { rows.Add(c.Row); cols.Add(c.Col); }
                var rowList = new List<int>(rows); var colList = new List<int>(cols);
                var seen = new HashSet<ulong>();
                for (int rm = 0; rm < 1 << rowList.Count; rm++)
                for (int cm = 0; cm < 1 << colList.Count; cm++)
                {
                    if (rm == 0 && cm == 0) continue;
                    ulong shapeCells = shape.PlacementMasks[0];
                    ulong cleared = 0;   // absolute cells of the shape that fall in the chosen local rows/cols
                    foreach (var c in shape.Cells)
                    {
                        int ri = rowList.IndexOf(c.Row), ci = colList.IndexOf(c.Col);
                        if ((rm >> ri & 1) != 0 || (cm >> ci & 1) != 0) cleared |= 1UL << (c.Row * 8 + c.Col);
                    }
                    if (!seen.Add(cleared)) continue;   // same cell set reached by different row/col choices counts once
                    scenarios++;
                    AssertScenario(shape, shapeCells, cleared, plans);
                }
            }
            Assert.AreEqual(513, scenarios);
        }

        static void AssertScenario(CatShape shape, ulong shapeCells, ulong cleared, FragmentPlan[] plans)
        {
            var e = new GameEngine(Lib);
            ushort id = e.PlaceRaw(shape, new CellCoord(0, 0), 4);
            int n = PartialClearResolver.Resolve(e.Board, Lib, cleared, plans);
            ulong clearedUnion = 0, survivingUnion = 0;
            for (int i = 0; i < n; i++)
            {
                var f = plans[i];
                Assert.AreEqual(id, f.ParentId); Assert.AreEqual(4, f.ColorId);
                Assert.AreEqual(f.Shape.PlacementMasks[f.Anchor.Index], f.CellMask, shape.Id + ": fragment mask must equal its library shape at its anchor");
                if (f.Cleared) { Assert.AreEqual(0UL, clearedUnion & f.CellMask, "overlap"); clearedUnion |= f.CellMask; }
                else { Assert.AreEqual(0UL, survivingUnion & f.CellMask, "overlap"); survivingUnion |= f.CellMask; }
            }
            Assert.AreEqual(cleared, clearedUnion, shape.Id);
            Assert.AreEqual(shapeCells & ~cleared, survivingUnion, shape.Id);
            // deterministic: same input, same plan
            var again = new FragmentPlan[PartialClearResolver.MaxFragments];
            int n2 = PartialClearResolver.Resolve(e.Board, Lib, cleared, again);
            Assert.AreEqual(n, n2);
            for (int i = 0; i < n; i++) Assert.AreEqual(plans[i].CellMask, again[i].CellMask);
        }

        [Test]
        public void Partial_clear_through_the_engine_keeps_survivors_and_recycles_ids()
        {
            // 2x2 Chubby on rows 0-1, cols 0-1; row 0 is completed, so its top half clears and the bottom half survives as a Short.
            var e = new GameEngine(Lib);
            FillRowRaw(e, 0, 0, 1);
            var chubby = S("Chubby_0");
            var r = e.Place(chubby, new CellCoord(0, 0), 6);
            Assert.AreEqual(1, r.LinesCleared);
            Assert.IsTrue(e.Board.InstancesConsistent());
            Assert.IsFalse(e.Board.IsOccupied(0, 0)); Assert.IsFalse(e.Board.IsOccupied(0, 1));
            Assert.IsTrue(e.Board.IsOccupied(1, 0)); Assert.IsTrue(e.Board.IsOccupied(1, 1));
            Assert.AreEqual(8, r.FragmentCount, "6 cleared Singles + the Chubby's cleared half + its surviving half");
            Assert.IsTrue(r.Fragments[6].Cleared); Assert.AreEqual(0, r.Fragments[6].NewInstanceId);
            Assert.IsFalse(r.Fragments[7].Cleared); Assert.AreEqual("Short_0", r.Fragments[7].Shape.Id);
            var survivor = e.Board.GetInstance(r.Fragments[7].NewInstanceId);
            Assert.AreEqual(r.InstanceId, survivor.ParentId); Assert.AreEqual(6, survivor.ColorId);
            Assert.AreEqual(e.Board.Get(1, 0).CatInstanceId, e.Board.Get(1, 1).CatInstanceId);
            Assert.AreEqual(0, e.Board.Get(1, 0).LocalIndex); Assert.AreEqual(1, e.Board.Get(1, 1).LocalIndex);
            Assert.IsFalse(e.Board.GetInstance(r.InstanceId).Alive, "parent id released");
        }

        // ---- U06 -------------------------------------------------------------------------------------------------

        static TrayPiece P(string id, bool used = false) => new TrayPiece { Shape = S(id), Used = used };

        [Test]
        public void U06_game_over_ignores_used_pieces_and_checks_every_anchor()
        {
            var board = new BoardModel();
            var e = new GameEngine(Lib);
            // leave exactly one free cell (7,7)
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) if (r != 7 || c != 7) e.PlaceRaw(S("Single_0"), new CellCoord(r, c));
            // (the raw fill leaves full rows on the board; they only clear on a normal Place)
            var onlyBig = new[] { P("Chubby_0"), P("Long_0", true), P("Single_0", true) };
            Assert.IsTrue(GameOverValidator.IsGameOver(e.Board, onlyBig), "Chubby does not fit");
            var singleLeft = new[] { P("Chubby_0"), P("Long_0", true), P("Single_0") };
            Assert.IsFalse(GameOverValidator.IsGameOver(e.Board, singleLeft), "Single still fits");
            var usedOnlyFits = new[] { P("Chubby_0"), P("Chubby_0"), P("Single_0", true) };
            Assert.IsTrue(GameOverValidator.IsGameOver(e.Board, usedOnlyFits), "a used piece that would fit must not count");
            Assert.IsFalse(GameOverValidator.IsGameOver(board, singleLeft), "empty board is never game over");
        }

        sealed class FixedHands : IHandGenerator
        {
            public readonly Queue<string[]> Hands = new Queue<string[]>();
            public void Generate(BoardModel board, TrayPiece[] tray)
            {
                var h = Hands.Dequeue();
                for (int i = 0; i < tray.Length; i++) tray[i] = new TrayPiece { Shape = S(h[i]) };
            }
        }

        [Test]
        public void U06_new_hand_after_the_tray_empties_is_checked_for_game_over()
        {
            var gen = new FixedHands();
            gen.Hands.Enqueue(new[] { "Single_0", "Single_0", "Single_0" });
            gen.Hands.Enqueue(new[] { "BigChubby_0", "BigChubby_0", "BigChubby_0" });   // nothing 3x3 fits afterwards
            var s = new GameSession(Lib, gen);
            // block the board so that no 3x3 fits: a checkerboard-ish spread of raw cats
            for (int r = 1; r < 8; r += 3) for (int c = 1; c < 8; c += 3) s.Engine.PlaceRaw(S("Single_0"), new CellCoord(r, c));
            Assert.IsFalse(s.IsGameOver);
            s.Place(0, new CellCoord(0, 0), out bool refilled0); Assert.IsFalse(refilled0); Assert.IsFalse(s.IsGameOver);
            s.Place(1, new CellCoord(0, 2), out _);
            s.Place(2, new CellCoord(2, 0), out bool refilled);
            Assert.IsTrue(refilled);
            Assert.IsTrue(s.IsGameOver, "the fresh hand cannot be placed anywhere");
            Assert.Throws<System.InvalidOperationException>(() => s.Place(0, new CellCoord(0, 0), out _));
        }

        // ---- fuzz / property -------------------------------------------------------------------------------------

        [Test]
        public void Fuzz_invariants_hold_over_many_random_games()
        {
            var rng = new Pcg32(2024);
            long moves = 0, clears = 0, partials = 0;
            for (int game = 0; game < 300; game++)
            {
                var e = new GameEngine(Lib);
                int lastScore = 0;
                for (int step = 0; step < 400; step++)
                {
                    var shape = Lib.Shapes[rng.NextInt(Lib.Shapes.Count)];
                    var a = new CellCoord(rng.NextInt(8), rng.NextInt(8));
                    if (!e.CanPlace(shape, a)) { if (!AnyFits(e)) break; continue; }
                    ulong before = e.Board.Occupancy;
                    var r = e.Place(shape, a);
                    moves++;
                    Assert.AreEqual(e.Board.RebuildOccupancy(), e.Board.Occupancy);
                    Assert.IsTrue(e.Board.InstancesConsistent(), "game " + game + " step " + step);
                    LineClearSystem.Compute(e.Board.Occupancy, out byte rr, out byte cc, out _);
                    Assert.AreEqual(0, rr | cc, "a full line survived the move");
                    ulong placed = shape.PlacementMasks[a.Index];
                    Assert.AreEqual((before | placed) & ~r.ClearedCellMask, e.Board.Occupancy);
                    Assert.GreaterOrEqual(e.Score, lastScore); lastScore = e.Score;
                    if (r.LinesCleared > 0) clears++;
                    for (int i = 0; i < r.FragmentCount; i++) if (!r.Fragments[i].Cleared && r.Fragments[i].Shape.CellCount < 4) partials++;
                    Assert.LessOrEqual(e.Board.InstanceCount, 64);
                }
            }
            Assert.Greater(clears, 100, "fuzz never exercised clears"); Assert.Greater(partials, 20, "fuzz never exercised partial clears");
            TestContext.Out.WriteLine("fuzz moves=" + moves + " clears=" + clears + " survivors=" + partials);
        }

        static bool AnyFits(GameEngine e) { foreach (var s in Lib.Shapes) if (e.Board.CanPlaceAnywhere(s)) return true; return false; }

        [Test]
        public void Same_seed_gives_the_same_game_and_style_does_not_change_the_board()
        {
            string Play(int styles)
            {
                var s = new GameSession(Lib, new[] { "Single", "Short", "Chubby", "Curled", "Relaxing", "Long" }, styles, 99);
                var rng = new Pcg32(5);
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < 300 && !s.IsGameOver; i++)
                {
                    int slot = -1; for (int k = 0; k < 3; k++) if (s.Tray[k].HasPiece) { slot = k; break; }
                    CellCoord? at = null;
                    for (int t = 0; t < 200 && at == null; t++) { var c = new CellCoord(rng.NextInt(8), rng.NextInt(8)); if (s.CanPlace(slot, c)) at = c; }
                    if (at == null) for (int rr = 0; rr < 8 && at == null; rr++) for (int cc = 0; cc < 8 && at == null; cc++) if (s.CanPlace(slot, new CellCoord(rr, cc))) at = new CellCoord(rr, cc);
                    if (at == null) break;
                    s.Place(slot, at.Value, out _);
                    sb.Append(s.Engine.Board.Occupancy).Append(':').Append(s.Score).Append(';');
                }
                return sb.ToString();
            }
            Assert.AreEqual(Play(1), Play(1));
            Assert.AreEqual(Play(1), Play(9), "cosmetic style count must not change gameplay");
        }
    }
}
