using UnityEngine;

namespace PB.Presentation
{
    /// <summary>Procedural, resolution-independent UI sprites (rounded panels, gear, crown) so the PoC HUD needs no imported art.</summary>
    public static class UiSprites
    {
        public static Sprite RoundedRect(int size = 96, int radius = 32)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - 0.5f - x, 0f, x - (size - radius - 0.5f));
                float dy = Mathf.Max(radius - 0.5f - y, 0f, y - (size - radius - 0.5f));
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static Sprite Gear(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                float tooth = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 4f)), 0.6f); // 8 teeth
                float outer = size * (0.33f + 0.12f * tooth);
                float d = Mathf.Max(r - outer, size * 0.13f - r);
                byte a = (byte)(Mathf.Clamp01(0.5f - d) * 255f);
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        public static Sprite Crown(int size = 64)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[size * size];
            Vector2[] poly = { new Vector2(0.10f, 0.22f), new Vector2(0.10f, 0.72f), new Vector2(0.30f, 0.50f), new Vector2(0.50f, 0.82f), new Vector2(0.70f, 0.50f), new Vector2(0.90f, 0.72f), new Vector2(0.90f, 0.22f) };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                bool inside = false;
                for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                    if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(inside ? 255 : 0));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
