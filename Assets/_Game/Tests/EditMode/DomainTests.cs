using System.Collections.Generic;
using NUnit.Framework;
using PB.Domain;
using PB.Utils;

namespace PB.Tests
{
    public class ShapeLibraryTests
    {
        static readonly ShapeLibrary Lib = ShapeLibrary.CreateCore();

        [Test] public void Core_library_has_37_orientations() => Assert.AreEqual(37, Lib.Shapes.Count);

        [Test]
        public void Shapes_are_normalised_sorted_and_unique()
        {
            var keys = new HashSet<string>();
            foreach (var s in Lib.Shapes)
            {
                int minR = 99, minC = 99;
                foreach (var c in s.Cells) { minR = System.Math.Min(minR, c.Row); minC = System.Math.Min(minC, c.Col); }
                Assert.AreEqual(0, minR, s.Id); Assert.AreEqual(0, minC, s.Id);
                for (int i = 1; i < s.Cells.Length; i++)
                    Assert.IsTrue(s.Cells[i - 1].Row < s.Cells[i].Row || (s.Cells[i - 1].Row == s.Cells[i].Row && s.Cells[i - 1].Col < s.Cells[i].Col), s.Id + " not row-major");
                Assert.IsTrue(keys.Add(string.Join(",", s.Cells)), "duplicate " + s.Id);
            }
        }

        [Test]
        public void Family_counts_match_design()
        {
            var counts = new Dictionary<string, int>();
            foreach (var s in Lib.Shapes) { counts.TryGetValue(s.Family, out int n); counts[s.Family] = n + 1; }
            Assert.AreEqual(1, counts["Single"]); Assert.AreEqual(2, counts["Short"]); Assert.AreEqual(2, counts["Long"]);
            Assert.AreEqual(2, counts["Stretch"]); Assert.AreEqual(2, counts["ExtraLong"]); Assert.AreEqual(1, counts["Chubby"]);
            Assert.AreEqual(1, counts["BigChubby"]); Assert.AreEqual(2, counts["Sleeping"]); Assert.AreEqual(4, counts["CurledMini"]);
            Assert.AreEqual(4, counts["Curled"]); Assert.AreEqual(4, counts["CurledJ"]); Assert.AreEqual(4, counts["Relaxing"]);
            Assert.AreEqual(2, counts["Twisted"]); Assert.AreEqual(2, counts["Lazy"]); Assert.AreEqual(4, counts["BigCurled"]);
        }

        [Test]
        public void Lookup_by_cells_roundtrips()
        {
            foreach (var s in Lib.Shapes)
            {
                Assert.IsTrue(Lib.TryGetByCells(s.Cells, out var found), s.Id);
                Assert.AreSame(s, found);
            }
        }
    }

    public class BoardTests
    {
        static readonly ShapeLibrary Lib = ShapeLibrary.CreateCore();
        static CatShape S(string id) { Assert.IsTrue(Lib.TryGet(id, out var s)); return s; }

        [Test]
        public void New_board_is_empty()
        {
            var b = new BoardModel();
            Assert.AreEqual(0UL, b.Occupancy);
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++) Assert.IsFalse(b.IsOccupied(r, c));
        }

        [Test]
        public void Valid_placement_updates_cells_and_bitboard()
        {
            var e = new GameEngine();
            var r = e.Place(S("Curled_0"), new CellCoord(2, 3), 5);
            Assert.AreEqual(e.Board.Occupancy, e.Board.RebuildOccupancy());
            Assert.IsTrue(e.Board.IsOccupied(2, 3)); Assert.IsTrue(e.Board.IsOccupied(3, 3));
            Assert.IsTrue(e.Board.IsOccupied(4, 3)); Assert.IsTrue(e.Board.IsOccupied(4, 4));
            Assert.IsFalse(e.Board.IsOccupied(2, 4));
            Assert.AreEqual(r.InstanceId, e.Board.Get(4, 4).CatInstanceId);
            Assert.AreEqual(3, e.Board.Get(4, 4).LocalIndex);
            Assert.AreEqual(5, e.Board.Get(4, 4).ColorId);
        }

        [Test]
        public void Out_of_bounds_is_rejected_on_every_side()
        {
            var b = new BoardModel();
            var t = S("Relaxing_0"); // 3 wide, 2 tall
            Assert.IsTrue(b.CanPlace(t, new CellCoord(6, 5)));
            Assert.IsFalse(b.CanPlace(t, new CellCoord(6, 6)));
            Assert.IsFalse(b.CanPlace(t, new CellCoord(7, 0)));
            Assert.IsFalse(b.CanPlace(t, new CellCoord(8, 0)));
            Assert.IsFalse(b.CanPlace(t, new CellCoord(0, 8)));
        }

        [Test]
        public void Overlap_is_rejected_and_state_unchanged()
        {
            var e = new GameEngine();
            e.Place(S("Chubby_0"), new CellCoord(3, 3));
            ulong before = e.Board.Occupancy;
            Assert.IsFalse(e.CanPlace(S("Short_0"), new CellCoord(3, 2)));
            Assert.Throws<System.InvalidOperationException>(() => e.Place(S("Short_0"), new CellCoord(3, 2)));
            Assert.AreEqual(before, e.Board.Occupancy);
        }

        [Test]
        public void Concave_corner_cell_is_free_for_other_cats()
        {
            // L-tromino leaves its top-right cell free; a Single may use it.
            var e = new GameEngine();
            e.Place(S("CurledMini_0"), new CellCoord(0, 0)); // cells (0,0),(1,0),(1,1)
            Assert.IsTrue(e.CanPlace(S("Single_0"), new CellCoord(0, 1)));
        }

        [Test]
        public void Bitboard_matches_cells_after_many_random_placements()
        {
            var rng = new Pcg32(12345);
            var e = new GameEngine();
            for (int i = 0; i < 400; i++)
            {
                var s = Lib.Shapes[rng.NextInt(Lib.Shapes.Count)];
                var a = new CellCoord(rng.NextInt(8), rng.NextInt(8));
                if (e.CanPlace(s, a)) e.Place(s, a);
                Assert.AreEqual(e.Board.RebuildOccupancy(), e.Board.Occupancy);
            }
        }
    }

    public class UtilsTests
    {
        [Test]
        public void Pcg32_matches_reference_vector()
        {
            // Reference values from the PCG32 demo (seed 42, stream 54).
            var r = new Pcg32(42, 54);
            uint[] expected = { 0xa15c02b7, 0x7b47f409, 0xba1d3330, 0x83d2f293, 0xbfa4784b, 0xcbed606e };
            for (int i = 0; i < expected.Length; i++) Assert.AreEqual(expected[i], r.NextUInt(), "index " + i);
        }

        [Test]
        public void Pcg32_same_seed_same_sequence_and_restore_works()
        {
            var a = new Pcg32(7); var b = new Pcg32(7);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextUInt(), b.NextUInt());
            var c = new Pcg32(0); c.Restore(a.State, a.Increment);
            for (int i = 0; i < 100; i++) Assert.AreEqual(a.NextUInt(), c.NextUInt());
        }

        [Test]
        public void NextInt_stays_in_range()
        {
            var r = new Pcg32(1);
            for (int i = 0; i < 10000; i++) { int v = r.NextInt(37); Assert.IsTrue(v >= 0 && v < 37); }
        }

        [Test]
        public void Spring_converges_and_settles_exactly()
        {
            var s = new SpringFloat(0f, 8f, 0.5f) { Target = 1f };
            for (int i = 0; i < 600; i++) { s.Tick(1f / 60f); if (s.SettleIfClose(1e-3f)) break; }
            Assert.AreEqual(1f, s.Value);
            Assert.AreEqual(0f, s.Velocity);
        }

        [Test]
        public void Spring_is_stable_with_huge_frame_times()
        {
            var s = new SpringFloat(0f, 10f, 0.3f) { Target = 1f };
            for (int i = 0; i < 50; i++) s.Tick(0.5f);
            Assert.IsFalse(float.IsNaN(s.Value));
            Assert.Less(System.Math.Abs(s.Value), 10f);
        }
    }
}
