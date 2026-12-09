using System.Collections;
using System.IO;
using NUnit.Framework;
using PB.Infrastructure;
using PB.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PB.Tests
{
    /// <summary>Loads the Phase 1 scene and renders it to a 1080x1920 target so tests see the real portrait layout.</summary>
    public abstract class PocSceneTestBase
    {
        protected RenderTexture Rt;
        protected Camera Cam;
        protected CameraController Ctl;
        protected PocBootstrap Boot;

        protected IEnumerator LoadScene(string sceneName = "Phase1_PoC")
        {
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            yield return null; yield return null;
            Boot = Object.FindFirstObjectByType<PocBootstrap>();
            Assert.IsNotNull(Boot, "PocBootstrap missing");
            Ctl = Boot.CameraCtl; Cam = Ctl.Cam;
            Rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 1 };
            Cam.targetTexture = Rt;
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = Cam; c.planeDistance = 5f; }
            Ctl.Apply();
            Boot.GameView.LayoutTray(true);
            yield return null;
        }

        protected Texture2D Render()
        {
            Cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = Rt;
            var tex = new Texture2D(Rt.width, Rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Rt.width, Rt.height), 0, 0); tex.Apply();
            RenderTexture.active = prev;
            return tex;
        }

        protected void Shot(string name)
        {
            Directory.CreateDirectory("qa-reports/screens");
            var tex = Render();
            File.WriteAllBytes("qa-reports/screens/" + name + ".png", tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        protected Vector2 ScreenOf(Vector3 world) { var p = Cam.WorldToScreenPoint(world); return new Vector2(p.x, p.y); }

        protected void Cleanup() { if (Cam != null) Cam.targetTexture = null; if (Rt != null) Rt.Release(); }
    }

    public sealed class ScriptedPointer : IPointerSource
    {
        public PointerState State;
        public PointerState Poll() { var s = State; State.WentDown = false; State.WentUp = false; return s; }
    }
}
