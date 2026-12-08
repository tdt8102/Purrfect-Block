using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using PB.Domain;
using PB.Gameplay;
using PB.Presentation;
using UnityEngine;
using UnityEngine.TestTools;

namespace PB.Tests
{
    /// <summary>Drives the real DragDropController through a scripted pointer (touch/mouse stand-in).</summary>
    public class Phase1InteractionTests : PocSceneTestBase
    {
        ScriptedPointer pointer;
        DragDropController drag;

        IEnumerator Setup()
        {
            yield return LoadScene();
            drag = Boot.GetComponent<DragDropController>();
            pointer = new ScriptedPointer();
            drag.Init(Boot.GameView, Ctl, pointer);
            Boot.GameView.ResetBoard();           // empty board, fresh tray
            yield return null;
        }

        Vector2 SlotScreen(int slot) => ScreenOf(Boot.GameView.SlotCentre(slot));

        /// <summary>Finger position whose lifted piece centre lands exactly on the footprint centre of the anchor.</summary>
        Vector2 FingerFor(CatShape s, int row, int col)
        {
            Vector3 centre = BoardGeometry.CellOrigin(row, col) + new Vector3(s.Width * 0.5f, 0f, -s.Height * 0.5f);
            return ScreenOf(centre - new Vector3(0f, 0f, drag.LiftOffsetCells));
        }

        IEnumerator DragSlotTo(int slot, Vector2 finger, int steps = 8)
        {
            Vector2 start = SlotScreen(slot);
            pointer.State = new PointerState { Available = true, Position = start, Pressed = true, WentDown = true };
            yield return null;
            for (int i = 1; i <= steps; i++)
            {
                pointer.State = new PointerState { Available = true, Position = Vector2.Lerp(start, finger, i / (float)steps), Pressed = true };
                yield return null;
            }
        }

        void Release(Vector2 at)
        {
            pointer.State = new PointerState { Available = true, Position = at, Pressed = false, WentUp = true };
        }

        [UnityTest]
        public IEnumerator Pointer_drag_places_the_cat_exactly_on_the_snapped_anchor()
        {
            yield return Setup();
            var gv = Boot.GameView;
            var shape = gv.Session.Tray[1].Shape;
            Vector2 finger = FingerFor(shape, 3, 2);
            yield return DragSlotTo(1, finger);
            Assert.IsTrue(drag.Dragging, "drag did not start from the tray slot");
            Release(finger);
            yield return null;
            Assert.IsFalse(drag.Dragging);
            Assert.AreEqual(1, gv.Session.Placements, "placement not committed to the model");
            Assert.IsTrue(gv.Session.Engine.Board.IsOccupied(3 + shape.Cells[0].Row, 2 + shape.Cells[0].Col));
            yield return new WaitForSeconds(2.0f);
            Assert.IsTrue(gv.Board.AssertMatchesModel(gv.Session.Engine.Board, true, out string err), err);
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Dropping_off_the_board_returns_the_cat_and_leaves_the_board_unchanged()
        {
            yield return Setup();
            var gv = Boot.GameView;
            var view = gv.TrayView(0);
            Vector3 home = view.transform.position;
            ulong before = gv.Session.Engine.Board.Occupancy;
            Vector2 offBoard = ScreenOf(new Vector3(0f, 0f, -12f)); // far below the board and tray
            yield return DragSlotTo(0, offBoard);
            Release(offBoard);
            yield return null;
            Assert.AreEqual(0, gv.Session.Placements);
            Assert.AreEqual(before, gv.Session.Engine.Board.Occupancy);
            yield return new WaitForSeconds(2.0f);
            Assert.AreEqual(CatMode.Tray, view.Anim.Mode, "cat did not return to the tray");
            Assert.Less(Vector3.Distance(view.transform.position, home), 0.01f, "cat did not return to its exact tray home");
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Overlapping_drop_is_rejected()
        {
            yield return Setup();
            var gv = Boot.GameView;
            // Occupy the centre, then try to drop another piece right on top of it.
            var lib = ShapeLibrary.CreateCore(); lib.TryGet("Chubby_0", out var chubby);
            var res = gv.Session.Engine.Place(chubby, new CellCoord(3, 3), 0);
            gv.SpawnStatic(chubby, 0, new CellCoord(3, 3), res.InstanceId);
            var shape = gv.Session.Tray[0].Shape;
            Vector2 finger = FingerFor(shape, 3, 3);
            ulong before = gv.Session.Engine.Board.Occupancy;
            yield return DragSlotTo(0, finger);
            Release(finger);
            yield return null;
            Assert.AreEqual(0, gv.Session.Placements);
            Assert.AreEqual(before, gv.Session.Engine.Board.Occupancy);
            yield return new WaitForSeconds(1.5f);
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Fuzz_random_drags_never_leave_a_cat_off_grid_or_desync_the_model()
        {
            yield return Setup();
            var gv = Boot.GameView;
            var rng = new System.Random(1234);
            int attempts = 0;
            for (int i = 0; i < 40 && !gv.Session.IsStuck(); i++)
            {
                int slot = -1;
                for (int k = 0; k < 3; k++) if (gv.Session.Tray[k].HasPiece) { slot = k; break; }
                if (slot < 0) { yield return null; continue; }
                var shape = gv.Session.Tray[slot].Shape;
                int r = rng.Next(-1, 9), c = rng.Next(-1, 9);             // sometimes off the board on purpose
                Vector2 finger = FingerFor(shape, r, c);
                yield return DragSlotTo(slot, finger, rng.Next(1, 5));
                Release(finger);
                yield return null;
                attempts++;
                if (rng.Next(3) == 0) yield return new WaitForSeconds(0.05f * rng.Next(0, 4)); // drop the next piece mid-animation
            }
            yield return new WaitForSeconds(2.5f);
            Assert.GreaterOrEqual(attempts, 5);
            Assert.AreEqual(gv.Session.Engine.Board.RebuildOccupancy(), gv.Session.Engine.Board.Occupancy);
            Assert.IsTrue(gv.Board.AssertMatchesModel(gv.Session.Engine.Board, true, out string err), err + " (placements=" + gv.Session.Placements + ")");
            Debug.Log("[fuzz] attempts=" + attempts + " placements=" + gv.Session.Placements);
            Cleanup();
        }
    }
}
