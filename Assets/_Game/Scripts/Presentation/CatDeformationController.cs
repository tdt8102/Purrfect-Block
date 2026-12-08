using UnityEngine;

namespace PB.Presentation
{
    /// <summary>Pushes the CPU-driven jiggle spring into the cat material (vertex shader reads _JiggleVec). Visual only.</summary>
    public sealed class CatDeformationController
    {
        static readonly int JiggleId = Shader.PropertyToID("_JiggleVec");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        readonly Material material;
        Vector4 last = new Vector4(float.NaN, 0, 0, 0);
        float lastTint = -1f;

        public CatDeformationController(Material bodyMaterial) { material = bodyMaterial; }

        public void SetJiggle(Vector3 v)
        {
            if (!MotionSettings.Jiggle) v = Vector3.zero;
            v *= MotionSettings.Intensity;
            var v4 = new Vector4(v.x, v.y, v.z, 0f);
            if (v4 == last) return;
            last = v4;
            material.SetVector(JiggleId, v4);
        }

        public void SetTint(float t)
        {
            if (Mathf.Approximately(t, lastTint)) return;
            lastTint = t;
            material.SetFloat(TintId, t);
        }
    }
}
