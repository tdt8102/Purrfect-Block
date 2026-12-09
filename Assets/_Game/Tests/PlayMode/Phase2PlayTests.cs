using System.Collections;
using NUnit.Framework;
using PB.Domain;
using PB.Presentation;
using UnityEngine;
using UnityEngine.TestTools;

namespace PB.Tests
{
    /// <summary>Phase 2 gate: a whole game through the real view layer, with clears, fragments and Game Over.</summary>
    public class Phase2PlayTests : PocSceneTestBase
    {
        int clearMoves, fragmentMoves, survivorFragments;

        /// <summary>Choose a legal (slot, anchor), preferring moves that complete a line. Returns false when nothing fits.</summary>
        static bool PickMove(PocGameView gv, System.Random rng, out int slot, out CellCoord anchor)
        {
            slot = -1; anchor = default;
            int bestScore = -1, ties = 0;
            for (int s = 0; s < 3; s++)
            {
                if (!gv.Session.Tray[s].HasPiece) continue;
                var shape = gv.Session.Tray[s].Shape;
                for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
                {
                    var a = new CellCoord(r, c);
                    if (!gv.Session.CanPlace(s, a)) continue;
                    ulong occ = gv.Session.Engine.Board.Occupancy | shape.PlacementMasks[a.Index];
                    LineClearSystem.Compute(occ, out byte rows, out byte cols, out _);
                    int score = Bits.PopCount(rows) + Bits.PopCount(cols);
                    if (score > bestScore) { bestScore = score; ties = 1; slot = s; anchor = a; }
                    else if (score == bestScore && rng.Next(++ties) == 0) { slot = s; anchor = a; }
                }
            }
            return slot >= 0;
        }

        [UnityTest]
        public IEnumerator Game_scene_starts_with_an_empty_board_and_a_full_tray()
        {
            yield return LoadScene("Phase2_Game");
            var gv = Boot.GameView;
            Assert.AreEqual(0UL, gv.Session.Engine.Board.Occupancy, "the game scene must not pre-place cats");
            Assert.AreEqual(0, gv.Session.Score);
            for (int i = 0; i < 3; i++) { Assert.IsTrue(gv.Session.Tray[i].HasPiece); Assert.IsNotNull(gv.TrayView(i)); }
            Assert.IsFalse(Boot.Hud.GameOverVisible);
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Tray_follows_the_camera_when_the_screen_size_changes()
        {
            // Regression: resizing the Game view re-fitted the camera but left the tray where the old projection put it,
            // so it covered the board.
            yield return LoadScene("Phase2_Game");
            var gv = Boot.GameView;
            foreach (var size in new[] { new Vector2Int(389, 668), new Vector2Int(1080, 1920), new Vector2Int(800, 1000) })
            {
                Cam.targetTexture = null; Rt.Release();
                Rt = new RenderTexture(size.x, size.y, 24) { antiAliasing = 1 };
                Cam.targetTexture = Rt;
                Ctl.Apply();                      // what the controller does itself when the screen size changes
                yield return null;
                for (int i = 0; i < 3; i++)
                {
                    var v = gv.TrayView(i);
                    Bounds b = default; bool first = true;
                    foreach (var r in v.BodyRenderers) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
                    Vector3 slot = gv.SlotCentre(i);
                    Assert.Less(Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(slot.x, slot.z)), 1.2f, size + " slot " + i + " not under its cushion");
                    Vector2 vp = Cam.WorldToViewportPoint(slot);
                    Assert.Greater(vp.y, 0.05f); Assert.Less(vp.y, 0.30f, size + ": tray should sit in the bottom of the screen");
                }
            }
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Full_game_through_the_views_stays_in_sync_and_ends_in_game_over()
        {
            yield return LoadScene();
            var gv = Boot.GameView;
            gv.ResetBoard();
            gv.OnMove += m => { if (m.LinesCleared > 0) clearMoves++; if (m.FragmentCount > 0) fragmentMoves++; for (int i = 0; i < m.FragmentCount; i++) if (!m.Fragments[i].Cleared) survivorFragments++; };
            var rng = new System.Random(77);
            int moves = 0;
            while (!gv.Session.IsGameOver && moves < 800)
            {
                Assert.IsTrue(PickMove(gv, rng, out int slot, out var anchor), "game not over yet but no legal move");
                gv.PlaceFromTray(slot, anchor);
                moves++;
                // the view must mirror the model right away (positions may still be animating)
                Assert.IsTrue(gv.Board.AssertMatchesModel(gv.Session.Engine.Board, false, out string err), "move " + moves + ": " + err);
                yield return new WaitForSeconds(0.08f);   // a fast player: the next piece lands while the previous clear effects still play
            }
            Assert.IsTrue(gv.Session.IsGameOver, "bot should run out of room within 800 moves");
            Assert.Greater(clearMoves, 0, "no line was ever cleared"); Assert.Greater(survivorFragments, 0, "no surviving fragment was ever produced");
            Assert.IsTrue(Boot.Hud.GameOverVisible, "Game Over panel not shown");
            yield return new WaitForSeconds(2.5f);
            Assert.IsTrue(gv.Board.AssertMatchesModel(gv.Session.Engine.Board, true, out string settled), settled);
            Assert.IsTrue(gv.Session.Engine.Board.InstancesConsistent());
            Assert.AreEqual(0, Boot.Factory.RuntimeCreates, "gameplay created views at runtime: prewarm too small");
            Debug.Log($"[phase2] moves={moves} clears={clearMoves} withFragments={fragmentMoves} survivors={survivorFragments} score={gv.Session.Score}");

            gv.ResetBoard();
            Assert.IsFalse(Boot.Hud.GameOverVisible, "Game Over panel must hide on new game");
            Assert.IsFalse(gv.Session.IsGameOver); Assert.AreEqual(0, gv.Session.Score); Assert.AreEqual(0UL, gv.Session.Engine.Board.Occupancy);
            Assert.AreEqual(0, gv.Board.PlacedCount);
            Cleanup();
        }
    }
}
