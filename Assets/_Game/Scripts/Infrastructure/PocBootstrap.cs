using PB.Domain;
using PB.Gameplay;
using PB.Presentation;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PB.Infrastructure
{
    /// <summary>Phase 1 composition root: wires session, views, input, HUD. Contains no game logic.</summary>
    public sealed class PocBootstrap : MonoBehaviour
    {
        public CatCatalog Catalog;
        public ScoringConfig Scoring;
        public BoardView Board;
        public CameraController CameraCtl;
        public Font HudFont;
        public Volume PostVolume;
        public Transform[] TrayCushions;
        public UniversalRenderPipelineAsset[] RenderAssets = new UniversalRenderPipelineAsset[3];
        static readonly string[] PoolFamilies = { "Single", "Short", "Chubby", "Curled", "Relaxing" };
        public ulong Seed = 20261208;
        public bool PrefillBoard = true;

        public PocGameView GameView { get; private set; }
        public CatVisualFactory Factory { get; private set; }
        public PocHud Hud { get; private set; }

        static readonly float[] Pitches = { 60f, 65f, 70f, 75f };
        int pitchIndex = 1;
        bool grayscale;

        void Start()
        {
            Application.targetFrameRate = 60;
            var library = ShapeLibrary.CreateCore();
            if (Scoring == null) throw new System.InvalidOperationException("PocBootstrap.Scoring is not assigned (rebuild the scene with Tools/Purrfect/Phase 1/Build everything)");
            var session = new GameSession(library, PoolFamilies, Catalog.VisualSet.Palette.Length, Seed, Scoring.ToRules());

            var animGo = new GameObject("CatAnimationSystem");
            var anim = animGo.AddComponent<CatAnimationSystem>();
            var catRoot = new GameObject("Cats").transform;
            var factory = new CatVisualFactory(Catalog, catRoot, anim);

            // Any shape can appear as a fragment after a partial clear, so every library shape gets pooled views.
            // Sizing (measured by Phase2PlayTests, which asserts 0 runtime creates): Singles dominate (up to 64 on the
            // board plus the cleared actors of one move), pieces the generator deals get 6, fragment-only shapes get 3.
            foreach (var shape in library.Shapes)
                factory.Prewarm(shape.Id, shape.Family == "Single" ? 40 : System.Array.IndexOf(PoolFamilies, shape.Family) >= 0 ? 6 : 3);
            factory.MarkWarmedUp();
            Factory = factory;

            GameView = gameObject.AddComponent<PocGameView>();
            GameView.TrayCushions = TrayCushions;
            GameView.Init(session, Board, factory, CameraCtl);

            var drag = gameObject.AddComponent<DragDropController>();
            drag.Init(GameView, CameraCtl, new InputSystemPointerSource());

            Hud = gameObject.AddComponent<PocHud>();
            Hud.Build(HudFont);
            Hud.OnReset += () => { GameView.ResetBoard(); if (PrefillBoard) Prefill(); };
            Hud.OnQualityCycle += CycleQuality;
            Hud.OnReduceMotionToggle += () => { MotionSettings.ReduceMotion = !MotionSettings.ReduceMotion; Hud.SetMotionLabel("Reduce motion: " + (MotionSettings.ReduceMotion ? "On" : "Off")); };
            Hud.OnPitchCycle += () => { pitchIndex = (pitchIndex + 1) % Pitches.Length; CameraCtl.SetPitch(Pitches[pitchIndex]); GameView.LayoutTray(true); Hud.SetPitchLabel("Camera: " + Pitches[pitchIndex] + "°"); };
            Hud.OnGrayscaleToggle += ToggleGrayscale;
            GameView.OnMove += m => { Hud.SetScore(session.Score); var text = FeedbackText(m); if (text != null) Hud.ShowText(text); };
            GameView.OnGameOver += () => Hud.ShowGameOver(session.Score);
            GameView.OnReset += () => Hud.HideGameOver();
            ApplyQuality(QualityTier.Medium);
            if (PrefillBoard) Prefill();
        }

        /// <summary>GDD §4 feedback table, highest priority first.</summary>
        static string FeedbackText(MoveResult m)
        {
            if (m.PerfectClear) return "Sweet Dreams!";
            if (m.LinesCleared == 0) return null;
            if (m.ComboCount >= 3) return "Cozy Combo! x" + m.ComboCount;
            if (m.LinesCleared >= 4) return "Meowmazing!";
            if (m.LinesCleared == 3) return "Purrfect!";
            return m.LinesCleared == 2 ? "Paw-some!" : "Lovely!";
        }

        /// <summary>A few cats already sitting on the board so readability can be judged straight away.</summary>
        void Prefill()
        {
            var s = GameView.Session;
            var lib = ShapeLibrary.CreateCore();
            (string id, int r, int c, int style)[] layout =
            {
                ("Chubby_0", 0, 0, 0), ("Short_0", 0, 2, 3), ("Curled_1", 0, 5, 5), ("Single_0", 3, 0, 2), ("Relaxing_0", 2, 3, 4),
                ("Short_1", 3, 7, 1), ("Single_0", 5, 1, 6), ("Chubby_0", 5, 4, 7), ("Short_0", 7, 0, 8), ("Single_0", 6, 7, 0),
            };
            foreach (var (id, r, c, style) in layout)
            {
                if (!lib.TryGet(id, out var shape)) continue;
                var anchor = new CellCoord(r, c);
                if (!s.Engine.CanPlace(shape, anchor)) continue;
                var res = s.Engine.PlaceRaw(shape, anchor, (byte)style);
                var view = GameView.SpawnStatic(shape, style, anchor, res);
            }
        }

        void CycleQuality()
        {
            var next = (QualityTier)(((int)MotionSettings.Tier + 1) % 3);
            ApplyQuality(next);
        }

        public void ApplyQuality(QualityTier tier)
        {
            MotionSettings.Tier = tier;
            if (RenderAssets != null && RenderAssets.Length > (int)tier && RenderAssets[(int)tier] != null)
                QualitySettings.renderPipeline = RenderAssets[(int)tier];
            Application.targetFrameRate = tier == QualityTier.Low ? 30 : 60;
            if (PostVolume != null) PostVolume.enabled = tier != QualityTier.Low;
            Hud?.SetQualityLabel("Quality: " + tier);
        }

        void ToggleGrayscale()
        {
            grayscale = !grayscale;
            if (PostVolume != null && PostVolume.profile.TryGet(out ColorAdjustments ca)) { ca.saturation.overrideState = true; ca.saturation.value = grayscale ? -100f : 0f; }
            if (PostVolume != null) PostVolume.enabled = grayscale || MotionSettings.Tier != QualityTier.Low;
            Hud.SetGrayLabel("Grayscale: " + (grayscale ? "On" : "Off"));
        }
    }
}
