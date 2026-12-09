using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PB.Presentation
{
    /// <summary>Phase 1 HUD: settings, score, high score, combo/feedback text, and a small debug panel for the visual tests.</summary>
    public sealed class PocHud : MonoBehaviour
    {
        public event Action OnReset, OnQualityCycle, OnReduceMotionToggle, OnPitchCycle, OnGrayscaleToggle;

        static readonly Color Cream = new Color(0.961f, 0.922f, 0.867f, 1f);
        static readonly Color Ink = new Color(0.290f, 0.227f, 0.180f, 1f);
        static readonly Color Wood = new Color(0.725f, 0.569f, 0.451f, 1f);
        static readonly Color Honey = new Color(0.953f, 0.827f, 0.545f, 1f);
        static readonly string[] Praise = { "Lovely!", "Paw-some!", "Purrfect!", "Cozy!", "Meowmazing!" };

        Font font;
        Text scoreText, highText, feedbackText;
        RectTransform panel, gameOverPanel;
        Text gameOverScore;
        Text qualityLabel, motionLabel, pitchLabel, grayLabel;
        int score, high;
        float feedbackT = 1f;
        int praiseIndex;

        public void Build(Font f)
        {
            font = f;
            high = PlayerPrefs.GetInt("pb_high", 0);
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0.5f;

            var safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(canvasGo.transform, false);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Settings (gear) button
            var gear = MakeImage(safe, UiSprites.Gear(), Ink, new Vector2(100, -190), new Vector2(86, 86), anchor: new Vector2(0, 1));
            var gearBg = MakeImage(safe, UiSprites.RoundedRect(), Cream, new Vector2(100, -190), new Vector2(130, 130), anchor: new Vector2(0, 1), sliced: true);
            gearBg.transform.SetSiblingIndex(0);
            var gearBtn = gearBg.gameObject.AddComponent<Button>(); gearBtn.targetGraphic = gearBg;
            gearBtn.onClick.AddListener(() => panel.gameObject.SetActive(!panel.gameObject.activeSelf));
            gear.raycastTarget = false;

            scoreText = MakeText(safe, "0", 132, Ink, new Vector2(0, -190), new Vector2(620, 160), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 1));
            AddOutline(scoreText, Ink, 2.5f); // same colour as the text: thickens the thin default weight of the variable font
            var crown = MakeImage(safe, UiSprites.Crown(), Honey, new Vector2(-95, -300), new Vector2(54, 54), anchor: new Vector2(0.5f, 1));
            highText = MakeText(safe, FormatHigh(), 52, Ink, new Vector2(-55 + 210, -300), new Vector2(420, 70), TextAnchor.MiddleLeft, anchor: new Vector2(0.5f, 1));
            AddOutline(highText, Ink, 1.2f);
            feedbackText = MakeText(safe, "", 84, Honey, new Vector2(0, -400), new Vector2(900, 120), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 1));
            AddOutline(feedbackText, Ink, 4f);

            BuildPanel(safe);
            BuildGameOver(safe);
        }

        void BuildPanel(RectTransform parent)
        {
            panel = MakeImage(parent, UiSprites.RoundedRect(), new Color(Cream.r, Cream.g, Cream.b, 0.96f), new Vector2(-30, -330), new Vector2(520, 520), anchor: new Vector2(1, 1), sliced: true).rectTransform;
            panel.pivot = new Vector2(1, 1);
            panel.gameObject.SetActive(false);
            float y = -30f;
            MakeButton(panel, "Reset board", ref y, () => OnReset?.Invoke());
            qualityLabel = MakeButton(panel, "Quality: Medium", ref y, () => OnQualityCycle?.Invoke());
            motionLabel = MakeButton(panel, "Reduce motion: Off", ref y, () => OnReduceMotionToggle?.Invoke());
            pitchLabel = MakeButton(panel, "Camera: 65°", ref y, () => OnPitchCycle?.Invoke());
            grayLabel = MakeButton(panel, "Grayscale: Off", ref y, () => OnGrayscaleToggle?.Invoke());
        }

        void BuildGameOver(RectTransform parent)
        {
            gameOverPanel = MakeImage(parent, UiSprites.RoundedRect(), new Color(Cream.r, Cream.g, Cream.b, 0.97f), new Vector2(0, 100), new Vector2(760, 560), anchor: new Vector2(0.5f, 0.5f), sliced: true).rectTransform;
            MakeText(gameOverPanel, "No more room!", 76, Ink, new Vector2(0, 170), new Vector2(700, 110), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 0.5f));
            gameOverScore = MakeText(gameOverPanel, "0", 120, Ink, new Vector2(0, 40), new Vector2(700, 150), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 0.5f));
            var btnBg = MakeImage(gameOverPanel, UiSprites.RoundedRect(), Honey, new Vector2(0, -170), new Vector2(460, 110), anchor: new Vector2(0.5f, 0.5f), sliced: true);
            var btn = btnBg.gameObject.AddComponent<Button>(); btn.targetGraphic = btnBg;
            btn.onClick.AddListener(() => OnReset?.Invoke());
            var t = MakeText(btnBg.rectTransform, "Play again", 52, Ink, Vector2.zero, new Vector2(440, 90), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 0.5f));
            t.raycastTarget = false;
            gameOverPanel.gameObject.SetActive(false);
        }

        Text MakeButton(RectTransform parent, string label, ref float y, Action onClick)
        {
            var bg = MakeImage(parent, UiSprites.RoundedRect(), Wood, new Vector2(0, y), new Vector2(460, 78), anchor: new Vector2(0.5f, 1), sliced: true);
            bg.rectTransform.anchoredPosition = new Vector2(0, y - 39);
            var btn = bg.gameObject.AddComponent<Button>(); btn.targetGraphic = bg;
            btn.onClick.AddListener(() => onClick());
            var t = MakeText(bg.rectTransform, label, 38, Cream, Vector2.zero, new Vector2(440, 70), TextAnchor.MiddleCenter, anchor: new Vector2(0.5f, 0.5f));
            t.raycastTarget = false;
            y -= 92f;
            return t;
        }

        // ------------------------------------------------------------------ public API
        public void SetScore(int s)
        {
            score = s; scoreText.text = s.ToString("N0");
            if (s > high) { high = s; PlayerPrefs.SetInt("pb_high", high); highText.text = FormatHigh(); }
        }
        string FormatHigh() => high.ToString("N0");
        public void ShowFeedback()
        {
            feedbackText.text = Praise[praiseIndex++ % Praise.Length];
            feedbackT = 0f;
        }
        public void ShowText(string text) { feedbackText.text = text; feedbackT = 0f; }
        public void ShowGameOver(int finalScore) { gameOverScore.text = finalScore.ToString("N0"); gameOverPanel.gameObject.SetActive(true); }
        public void HideGameOver() { if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false); }
        public bool GameOverVisible => gameOverPanel != null && gameOverPanel.gameObject.activeSelf;

        public void SetQualityLabel(string s) { if (qualityLabel) qualityLabel.text = s; }
        public void SetMotionLabel(string s) { if (motionLabel) motionLabel.text = s; }
        public void SetPitchLabel(string s) { if (pitchLabel) pitchLabel.text = s; }
        public void SetGrayLabel(string s) { if (grayLabel) grayLabel.text = s; }

        void Update()
        {
            if (feedbackText == null || feedbackT >= 1f) return;
            feedbackT += Time.deltaTime / 1.1f;
            float t = Mathf.Clamp01(feedbackT);
            float pop = t < 0.15f ? Mathf.Lerp(0.6f, 1.12f, t / 0.15f) : Mathf.Lerp(1.12f, 1f, Mathf.Clamp01((t - 0.15f) / 0.15f));
            feedbackText.rectTransform.localScale = Vector3.one * pop;
            var c = feedbackText.color; c.a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f; feedbackText.color = c;
            if (t >= 1f) feedbackText.text = "";
        }

        // ------------------------------------------------------------------ helpers
        static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }

        Image MakeImage(RectTransform parent, Sprite sprite, Color color, Vector2 pos, Vector2 size, Vector2 anchor, bool sliced = false)
        {
            var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = sprite; img.color = color;
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple; img.raycastTarget = true;
            return img;
        }

        Text MakeText(RectTransform parent, string text, int size, Color color, Vector2 pos, Vector2 box, TextAnchor align, Vector2 anchor)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            return t;
        }

        static void AddOutline(Text t, Color c, float d)
        {
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = c; o.effectDistance = new Vector2(d, -d);
        }
    }

    /// <summary>Keeps HUD content inside Screen.safeArea (notches, gesture bars).</summary>
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        Rect last;
        void Update()
        {
            var sa = Screen.safeArea;
            if (sa == last) return;
            last = sa;
            var rt = (RectTransform)transform;
            Vector2 min = sa.position, max = sa.position + sa.size;
            min.x /= Screen.width; min.y /= Screen.height; max.x /= Screen.width; max.y /= Screen.height;
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
