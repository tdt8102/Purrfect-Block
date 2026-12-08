using System;
using UnityEngine;

namespace PB.Presentation
{
    public enum CatExpression { Happy = 0, Sleeping = 1, Surprised = 2, Confused = 3, Excited = 4, SlightlyAngry = 5, Relaxed = 6, Blink = 7 }

    [Serializable]
    public struct CatPaletteEntry
    {
        public string Name;
        public Color Base;
        public Color Second;   // stripes / patches (same as Base for solid cats)
        public Color Accent;
    }

    /// <summary>Shared visual resources for all cats: palette, face materials, shadow material.</summary>
    [CreateAssetMenu(menuName = "PB/Cat Visual Set")]
    public sealed class CatVisualSet : ScriptableObject
    {
        public Material BodyTemplate;
        public Material[] FaceMaterials = new Material[8]; // indexed by CatExpression, shared by every cat
        public Material ShadowMaterial;
        public CatPaletteEntry[] Palette = new CatPaletteEntry[0];
    }
}
