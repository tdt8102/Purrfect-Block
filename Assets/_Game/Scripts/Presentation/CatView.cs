using PB.Utils;
using UnityEngine;

namespace PB.Presentation
{
    public enum CatMode { Tray, Dragging, Placed, Returning, Leaving }

    /// <summary>
    /// One cat on screen. Root origin = top-left corner of its footprint cell (0,0), so root.position is exactly the
    /// board anchor when placed. Hierarchy: Root > Pivot (squash/tilt about the footprint centre) > Visual > parts.
    /// No Update() here: CatAnimationSystem ticks every cat.
    /// </summary>
    public sealed class CatView : MonoBehaviour
    {
        [Header("Footprint")]
        public string ShapeId;
        public int Width = 1, Height = 1;

        [Header("Parts")]
        public Transform Pivot;
        public Transform HeadPivot;
        public Transform EarL, EarR;
        public Transform TailPivot;
        public Transform ShadowRoot;
        public Renderer[] BodyRenderers;
        public Renderer FaceRenderer;
        public Renderer[] ShadowRenderers;

        [HideInInspector] public Vector3 PivotRest;

        // runtime
        public CatAnimationController Anim { get; private set; }
        public CatExpressionController Expression { get; private set; }
        public CatDeformationController Deform { get; private set; }
        public Material BodyMaterial { get; private set; }
        public Material ShadowMaterial { get; private set; }
        public int StyleIndex { get; private set; }
        public int InstanceId { get; set; }
        public bool Initialised { get; private set; }

        public Vector3 FootprintCentre => new Vector3(Width * 0.5f, 0f, -Height * 0.5f);

        public void Init(CatVisualSet set, int styleIndex, ulong seed)
        {
            if (!Initialised)
            {
                BodyMaterial = new Material(set.BodyTemplate) { name = "CatBody(inst)" };
                foreach (var r in BodyRenderers) r.sharedMaterial = BodyMaterial;
                if (set.ShadowMaterial != null)
                {
                    ShadowMaterial = new Material(set.ShadowMaterial) { name = "CatShadow(inst)" };
                    foreach (var r in ShadowRenderers) r.sharedMaterial = ShadowMaterial;
                }
                Initialised = true;
            }
            var rng = new Pcg32(seed, 77);
            Expression = new CatExpressionController(FaceRenderer, set.FaceMaterials, rng);
            Deform = new CatDeformationController(BodyMaterial);
            Anim = new CatAnimationController(this, Expression, Deform, rng);
            ApplyStyle(set, styleIndex);
        }

        public void ApplyStyle(CatVisualSet set, int styleIndex)
        {
            StyleIndex = styleIndex;
            if (set.Palette.Length == 0) return;
            var e = set.Palette[styleIndex % set.Palette.Length];
            BodyMaterial.SetColor("_BaseColor", e.Base);
            BodyMaterial.SetColor("_SecondColor", e.Second);
            BodyMaterial.SetColor("_AccentColor", e.Accent);
        }
    }
}
