using System;

namespace PB.Editor.CatGen
{
    /// <summary>Tunable look + budget parameters of the cat generator. All lengths in cell units.</summary>
    [Serializable]
    public sealed class CatBuildParams
    {
        // Body: one chubby "pillow" per cell, blended into a continuous body with a soft waist between cells.
        public float CellHalfXZ = 0.45f;   // pillow half width (cell is 0.5; 0.04 is kept as the outer margin)
        public float BodyHalfY = 0.29f;    // body height = 2*BodyHalfY = 0.58 (<= 0.6, rule F4)
        public float BodyRound = 0.24f;
        public float NeckBlend = 0.20f;    // smooth-union width between 4-adjacent cells

        // Head (an ellipsoid with cheeks), seated on the head cell
        public float HeadCenterY = 0.48f;
        public float HeadFrontOffset = 0.04f; // towards the camera (-Z)
        public UnityEngine.Vector3 HeadRadii = new UnityEngine.Vector3(0.36f, 0.29f, 0.32f);

        // Voxel sizes control triangle counts (surface nets ~ 2 tris per h^2 of surface)
        public float BodyVoxel = 0.115f;
        public float HeadVoxel = 0.10f;
        public float EarVoxel = 0.05f;
        public float TailVoxel = 0.065f;

        // Rules (see CAT_DESIGN_GUIDE)
        public float FootprintMargin = 0.04f;
        public float MaxBodyHeight = 0.60f;
        public float MaxHeadHeight = 0.85f;
        public int SingleCellTriBudget = 1200;
        public int ExtraCellTriBudget = 600;
        public int BigChubbyTriBudget = 5000;
    }
}
