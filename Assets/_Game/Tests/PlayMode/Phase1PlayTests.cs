using System.Collections;
using System.IO;
using NUnit.Framework;
using PB.Domain;
using PB.Infrastructure;
using PB.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace PB.Tests
{
    /// <summary>
    /// Phase 1 smoke + visual capture. Renders the real scene to 1080x1920 PNGs (qa-reports/screens) and checks that
    /// animation never leaves a cat off its grid anchor.
    /// </summary>
    public class Phase1PlayTests : PocSceneTestBase
    {
        [UnityTest]
        public IEnumerator Capture_gameplay_states()
        {
            yield return LoadScene();
            yield return new WaitForSeconds(0.6f);
            Shot("01_initial");

            // Drag the first tray piece over a valid empty spot.
            var gv = Boot.GameView;
            var shape = gv.Session.Tray[0].Shape;
            var view = gv.TrayView(0);
            Assert.IsNotNull(view);
            view.Anim.BeginDrag(1f);
            // find a valid anchor
            CellCoord target = default; bool found = false;
            for (int r = 0; r < 8 && !found; r++) for (int c = 0; c < 8 && !found; c++) if (gv.Session.CanPlace(0, new CellCoord(r, c))) { target = new CellCoord(r, c); found = true; }
            Assert.IsTrue(found);
            Vector3 origin = BoardGeometry.CellOrigin(target.Row, target.Col);
            view.Anim.DragTo(origin + new Vector3(0.3f, 0, 0.9f));
            gv.Board.ShowGhost(shape, target.Row, target.Col, true, 0UL);
            yield return new WaitForSeconds(0.5f);
            Shot("02_dragging_valid");

            gv.Board.ShowGhost(shape, 7, 7, false, 0UL);
            yield return null;
            Shot("03_ghost_invalid");

            gv.Board.HideGhost();
            gv.PlaceFromTray(0, target);
            yield return new WaitForSeconds(0.07f);
            Shot("04_place_squash");
            yield return new WaitForSeconds(1.6f);
            Shot("05_settled");

            Assert.IsTrue(gv.Board.AssertMatchesModel(gv.Session.Engine.Board, true, out string err), err);

            // Quality tiers
            Boot.ApplyQuality(QualityTier.Low); yield return new WaitForSeconds(0.3f); Shot("06_low");
            Boot.ApplyQuality(QualityTier.High); yield return new WaitForSeconds(0.3f); Shot("07_high");
            Boot.ApplyQuality(QualityTier.Medium);
            foreach (var p in new[] { 60f, 75f }) { Ctl.SetPitch(p); gv.LayoutTray(true); yield return new WaitForSeconds(0.3f); Shot("08_pitch" + (int)p); }
            Ctl.SetPitch(65f); gv.LayoutTray(true);
            Cleanup();
        }
    }
}
