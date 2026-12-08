using PB.Utils;
using UnityEngine;

namespace PB.Presentation
{
    /// <summary>Face = shared expression materials swapped on one renderer (keeps SRP Batcher). Handles blinking and minimum hold times.</summary>
    public sealed class CatExpressionController
    {
        readonly Renderer face;
        readonly Material[] mats;
        readonly Pcg32 rng;
        CatExpression current = CatExpression.Happy;
        CatExpression baseExpression = CatExpression.Happy;
        float holdUntil;
        float nextBlink;
        float blinkEnd;
        float now;

        public CatExpression Current => current;

        public CatExpressionController(Renderer faceRenderer, Material[] faceMaterials, Pcg32 cosmeticRng)
        {
            face = faceRenderer; mats = faceMaterials; rng = cosmeticRng;
            nextBlink = 1f + rng.NextInt(4000) / 1000f;
            Apply(CatExpression.Happy);
        }

        /// <summary>Set the resting expression; 'react' expressions hold at least minHold seconds then fall back.</summary>
        public void SetBase(CatExpression e) { baseExpression = e; if (now >= holdUntil) Apply(e); }

        public void React(CatExpression e, float minHold)
        {
            holdUntil = now + Mathf.Max(0.3f, minHold);
            Apply(e);
        }

        void Apply(CatExpression e)
        {
            if (e == current) return;
            current = e;
            if (face != null && mats != null && mats[(int)e] != null) face.sharedMaterial = mats[(int)e];
        }

        public void Tick(float dt, bool allowBlink)
        {
            now += dt;
            if (now >= holdUntil && current != baseExpression && current != CatExpression.Blink) Apply(baseExpression);
            if (!allowBlink || baseExpression == CatExpression.Sleeping) return;
            if (current == CatExpression.Blink)
            {
                if (now >= blinkEnd) Apply(now >= holdUntil ? baseExpression : current);
                if (now >= blinkEnd && current == CatExpression.Blink) Apply(baseExpression);
            }
            else if (now >= nextBlink && now >= holdUntil)
            {
                Apply(CatExpression.Blink);
                blinkEnd = now + 0.12f;
                nextBlink = now + 2f + rng.NextInt(4000) / 1000f;
            }
        }
    }
}
