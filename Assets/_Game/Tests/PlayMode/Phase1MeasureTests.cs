using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using PB.Domain;
using PB.Presentation;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace PB.Tests
{
    /// <summary>Measured (not guessed) Phase 1 numbers: GC in the animation path, render stats, in-engine contrast.</summary>
    public class Phase1MeasureTests : PocSceneTestBase
    {
        [UnityTest]
        public IEnumerator Animation_and_ghost_paths_allocate_zero_bytes()
        {
            yield return LoadScene();
            var gv = Boot.GameView;
            var drag = Boot.GetComponent<DragDropController>();
            var view = gv.TrayView(0);
            var shape = gv.Session.Tray[0].Shape;
            view.Anim.BeginDrag(1f);
            // warm up (first calls JIT / create caches)
            for (int i = 0; i < 30; i++) { view.Anim.DragTo(new Vector3(i * 0.01f, 0, 0)); view.Anim.Tick(0.016f); gv.Board.ShowGhost(shape, 2, 2, true, 0UL); }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++)
            {
                view.Anim.DragTo(new Vector3(Mathf.Sin(i * 0.05f) * 3f, 0, Mathf.Cos(i * 0.05f) * 3f));
                view.Anim.Tick(0.016f);
                gv.Board.ShowGhost(shape, i % 6, (i / 6) % 6, (i & 1) == 0, 0xFFUL);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Debug.Log("[measure] managed bytes allocated by 600 frames of drag+ghost: " + allocated);
            // Idle animation of every live cat for 600 ticks
            var sys = UnityEngine.Object.FindFirstObjectByType<CatAnimationSystem>();
            var cats = new List<CatView>(gv.Board.AllPlacedViews());
            for (int i = 0; i < 30; i++) foreach (var c in cats) c.Anim.Tick(0.016f);
            long before2 = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 600; i++) foreach (var c in cats) c.Anim.Tick(0.016f);
            long idle = GC.GetAllocatedBytesForCurrentThread() - before2;
            Debug.Log("[measure] managed bytes allocated by idle animation of " + cats.Count + " cats x 600 ticks: " + idle);
            Cleanup();
            Assert.AreEqual(0, allocated, "drag + ghost path allocates");
            Assert.AreEqual(0, idle, "idle animation allocates");
        }

        [UnityTest]
        public IEnumerator Record_render_stats_per_quality_tier()
        {
            yield return LoadScene();
            var sb = new StringBuilder("{\n  \"note\": \"Desktop Editor numbers from UnityEditor.UnityStats on the dev machine GPU. NOT a device benchmark.\",\n  \"tiers\": [\n");
            string[] names = { "Low", "Medium", "High" };
            long[] tris = new long[3];
            for (int t = 0; t < 3; t++)
            {
                Boot.ApplyQuality((QualityTier)t);
                for (int f = 0; f < 6; f++) yield return null;
                var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
                Cam.Render();
                for (int f = 0; f < 3; f++) yield return null;
                tris[t] = UnityEditor.UnityStats.triangles;
                Debug.Log($"[measure] tier {names[t]} -> {(rp != null ? rp.name : "null")} shadows={(rp != null && rp.supportsMainLightShadows)} msaa={(rp != null ? rp.msaaSampleCount : 0)} fps={Application.targetFrameRate} | batches={UnityEditor.UnityStats.batches} drawCalls={UnityEditor.UnityStats.drawCalls} setPass={UnityEditor.UnityStats.setPassCalls} tris={UnityEditor.UnityStats.triangles} shadowCasters={UnityEditor.UnityStats.shadowCasters}");
                sb.Append($"    {{ \"tier\": \"{names[t]}\", \"batches\": {UnityEditor.UnityStats.batches}, \"setPassCalls\": {UnityEditor.UnityStats.setPassCalls}, \"drawCalls\": {UnityEditor.UnityStats.drawCalls}, \"triangles\": {UnityEditor.UnityStats.triangles}, \"shadowCasters\": {UnityEditor.UnityStats.shadowCasters}, \"msaa\": {(rp != null ? rp.msaaSampleCount : 0)}, \"shadows\": {(rp != null && rp.supportsMainLightShadows ? "true" : "false")}, \"liveCats\": {Boot.GameView.Board.PlacedCount + 3} }}{(t < 2 ? "," : "")}\n");
            }
            sb.Append("  ]\n}\n");
            Directory.CreateDirectory("qa-reports");
            File.WriteAllText("qa-reports/perf-phase1.json", sb.ToString());
            Debug.Log("[measure] " + sb);
            // Instrument sanity check: a tier that turns shadows off must not report MORE triangles than one that renders them.
            Assert.LessOrEqual(tris[0], tris[1], "Low (no shadows) reports more triangles than Medium: the measurement is not trustworthy");
            Boot.ApplyQuality(QualityTier.Medium);
            Cleanup();
        }

        [UnityTest]
        public IEnumerator Worst_case_full_board_of_64_single_cats()
        {
            yield return LoadScene();
            var gv = Boot.GameView;
            gv.ResetBoard();
            var lib = ShapeLibrary.CreateCore(); lib.TryGet("Single_0", out var single);
            var set = Boot.Catalog.VisualSet;
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
            {
                var a = new CellCoord(r, c);
                var res = gv.Session.Engine.Place(single, a, (byte)((r * 8 + c) % set.Palette.Length));
                gv.SpawnStatic(single, (r * 8 + c) % set.Palette.Length, a, res.InstanceId);
            }
            for (int f = 0; f < 10; f++) yield return null;
            Shot("10_full_board_64_cats");
            var cats = new List<CatView>(gv.Board.AllPlacedViews());
            foreach (var c in cats) for (int i = 0; i < 20; i++) c.Anim.Tick(0.016f);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int frames = 600;
            for (int i = 0; i < frames; i++) foreach (var c in cats) c.Anim.Tick(0.016f);
            sw.Stop();
            double msPerFrame = sw.Elapsed.TotalMilliseconds / frames;
            var sb = new StringBuilder();
            string[] names = { "Low", "Medium", "High" };
            sb.Append("{\n  \"note\": \"Worst case: 64 single cats on the board. Desktop Editor, UnityEditor.UnityStats. NOT a device benchmark.\",\n  \"animationTickMsPerFrame64Cats\": " + msPerFrame.ToString("F3", System.Globalization.CultureInfo.InvariantCulture) + ",\n  \"factoryRuntimeCreates\": " + Boot.Factory.RuntimeCreates + ",\n  \"tiers\": [\n");
            for (int t = 0; t < 3; t++)
            {
                Boot.ApplyQuality((QualityTier)t);
                for (int f = 0; f < 6; f++) yield return null;
                Cam.Render();
                for (int f = 0; f < 3; f++) yield return null;
                sb.Append($"    {{ \"tier\": \"{names[t]}\", \"batches\": {UnityEditor.UnityStats.batches}, \"setPassCalls\": {UnityEditor.UnityStats.setPassCalls}, \"triangles\": {UnityEditor.UnityStats.triangles}, \"shadowCasters\": {UnityEditor.UnityStats.shadowCasters} }}{(t < 2 ? "," : "")}\n");
            }
            sb.Append("  ]\n}\n");
            File.WriteAllText("qa-reports/perf-phase1-worstcase.json", sb.ToString());
            Debug.Log("[measure] worst case " + sb);
            Boot.ApplyQuality(QualityTier.Medium);
            Cleanup();
        }

        static ulong Dilate(ulong occ)
        {
            const ulong notA = 0xFEFEFEFEFEFEFEFEUL, notH = 0x7F7F7F7F7F7F7F7FUL;
            ulong r = occ | (occ << 8) | (occ >> 8) | ((occ << 1) & notA) | ((occ >> 1) & notH);
            r |= ((occ << 9) & notA) | ((occ << 7) & notH) | ((occ >> 7) & notA) | ((occ >> 9) & notH);
            return r;
        }

        /// <summary>All PoC shapes laid out with one empty cell between them, for the human silhouette / cell-count test.</summary>
        [UnityTest]
        public IEnumerator Render_shape_sheet_for_the_silhouette_test()
        {
            yield return LoadScene();
            var gv = Boot.GameView;
            gv.ResetBoard();
            var lib = ShapeLibrary.CreateCore();
            var shapes = new List<CatShape>();
            foreach (var sh in lib.Shapes) if (sh.Family == "Single" || sh.Family == "Short" || sh.Family == "Chubby" || sh.Family == "Curled" || sh.Family == "Relaxing") shapes.Add(sh);
            shapes.Sort((a, b) => b.CellCount.CompareTo(a.CellCount));
            int sheet = 0, idx = 0; var legend = new StringBuilder();
            ulong blocked = 0UL;
            var placed = new List<string>();
            foreach (var sh in shapes)
            {
                bool done = false;
                for (int attempt = 0; attempt < 2 && !done; attempt++)
                {
                    for (int r = 0; r < 8 && !done; r++) for (int c = 0; c < 8 && !done; c++)
                    {
                        var a = new CellCoord(r, c);
                        if (!gv.Session.Engine.CanPlace(sh, a)) continue;
                        if ((sh.PlacementMasks[a.Index] & blocked) != 0) continue;
                        var res = gv.Session.Engine.Place(sh, a, (byte)(idx % 10));
                        gv.SpawnStatic(sh, idx % 10, a, res.InstanceId);
                        blocked = Dilate(gv.Session.Engine.Board.Occupancy);
                        placed.Add($"{sh.Id}({sh.CellCount})");
                        idx++; done = true;
                    }
                    if (!done)
                    {   // board full: shoot it and start the next sheet
                        for (int f = 0; f < 8; f++) yield return null;
                        Shot("11_shape_sheet_" + sheet);
                        legend.AppendLine("sheet " + sheet + ": " + string.Join(", ", placed)); placed.Clear();
                        sheet++; gv.ResetBoard(); blocked = 0UL;
                    }
                }
            }
            for (int f = 0; f < 8; f++) yield return null;
            Shot("11_shape_sheet_" + sheet);
            legend.AppendLine("sheet " + sheet + ": " + string.Join(", ", placed));
            File.WriteAllText("qa-reports/shape-sheet-legend.txt", legend.ToString());
            Cleanup();
        }

        static float Lum(Color32 c)
        {
            float R(float v) { v /= 255f; return v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f); }
            return 0.2126f * R(c.r) + 0.7152f * R(c.g) + 0.0722f * R(c.b);
        }
        static float MedianLum(Texture2D tex, int cx, int cy, int half)
        {
            var list = new List<float>();
            for (int y = cy - half; y <= cy + half; y++)
            for (int x = cx - half; x <= cx + half; x++) list.Add(Lum(tex.GetPixel(Mathf.Clamp(x, 0, tex.width - 1), Mathf.Clamp(y, 0, tex.height - 1))));
            list.Sort(); return list[list.Count / 2];
        }
        static float Ratio(float a, float b) { float hi = Mathf.Max(a, b), lo = Mathf.Min(a, b); return (hi + 0.05f) / (lo + 0.05f); }

        [UnityTest]
        public IEnumerator Measure_cat_vs_board_contrast_in_engine()
        {
            yield return LoadScene();
            var gv = Boot.GameView;
            gv.ResetBoard();
            foreach (var v in new List<CatView>(gv.Board.AllPlacedViews())) { }
            var lib = ShapeLibrary.CreateCore(); lib.TryGet("Single_0", out var single);
            var set = Boot.Catalog.VisualSet;
            var cells = new List<(int r, int c, int style)>();
            int[][] layout = { new[] { 1, 0 }, new[] { 1, 2 }, new[] { 1, 4 }, new[] { 1, 6 }, new[] { 3, 0 }, new[] { 3, 2 }, new[] { 3, 4 }, new[] { 3, 6 }, new[] { 5, 0 }, new[] { 5, 2 } };
            for (int i = 0; i < layout.Length; i++)
            {
                var a = new CellCoord(layout[i][0], layout[i][1]);
                var res = gv.Session.Engine.Place(single, a, (byte)i);
                gv.SpawnStatic(single, i, a, res.InstanceId);
                cells.Add((a.Row, a.Col, i));
            }
            yield return new WaitForSeconds(0.8f);
            var tex = Render();
            Shot("09_contrast_chart");
            // Board tones from the empty bottom row (checker: two tones)
            Vector2 t0 = ScreenOf(BoardGeometry.CellCenter(7, 0)), t1 = ScreenOf(BoardGeometry.CellCenter(7, 1));
            float boardA = MedianLum(tex, (int)t0.x, (int)t0.y, 10), boardB = MedianLum(tex, (int)t1.x, (int)t1.y, 10);
            var sb = new StringBuilder("palette,catLuminance,boardToneA,boardToneB,ratioVsA,ratioVsB,minRatio,pass(>=2.2)\n");
            int fails = 0;
            foreach (var (r, c, style) in cells)
            {
                // forehead between the ears: head centre is HeadPos in cat space; use a fixed world offset above the cell centre
                Vector3 cc = BoardGeometry.CellCenter(r, c);
                Vector2 sp = ScreenOf(cc + new Vector3(0f, 0.80f, 0.0f));
                float cat = MedianLum(tex, (int)sp.x, (int)sp.y, 9);
                float ra = Ratio(cat, boardA), rb = Ratio(cat, boardB), min = Mathf.Min(ra, rb);
                bool ok = min >= 2.2f; if (!ok) fails++;
                sb.AppendLine($"{set.Palette[style].Name},{cat:F3},{boardA:F3},{boardB:F3},{ra:F2},{rb:F2},{min:F2},{(ok ? "PASS" : "FAIL")}");
            }
            File.WriteAllText("qa-reports/contrast-in-engine.csv", sb.ToString());
            Debug.Log("[measure] contrast (in engine, lit):\n" + sb);
            UnityEngine.Object.Destroy(tex);
            Cleanup();
            // Informational: the numbers are reported, the acceptance decision is documented in the Phase 1 report.
        }
    }
}
