using System.Collections.Generic;
using System.Text;
using PB.Domain;
using UnityEngine;

namespace PB.Editor.CatGen
{
    public sealed class FootprintReport
    {
        public string ShapeId;
        public int Triangles, TriangleBudget;
        public float MaxBodyY, MaxHeadY, MaxHeadAllowed = 0.95f;
        public int OutsideFootprint;      // vertices outside the eroded footprint (rule F1)
        public float WorstOverhang;       // largest violation in cell units
        public int BadVertices;           // NaN / non-unit normals
        public bool Passed => OutsideFootprint == 0 && Triangles <= TriangleBudget && MaxBodyY <= 0.6f + 1e-3f && MaxHeadY <= MaxHeadAllowed + 1e-3f && BadVertices == 0;
        public override string ToString() =>
            $"{ShapeId}: tris {Triangles}/{TriangleBudget}, bodyY {MaxBodyY:F3}, headY {MaxHeadY:F3}, outside {OutsideFootprint} (worst {WorstOverhang:F3}), bad {BadVertices} => {(Passed ? "PASS" : "FAIL")}";
    }

    /// <summary>Automated check of footprint rules F1 (inside the eroded footprint), F4 (height limits) and the triangle budget.</summary>
    public static class FootprintValidator
    {
        /// <summary>
        /// Distance by which (x,z) violates the footprint eroded by 'margin' on its OUTER boundary only
        /// (shared edges between cells of the same cat are not eroded). 0 or less = inside.
        /// </summary>
        public static float Violation(CatShape s, float x, float z, float margin)
        {
            int c = Mathf.FloorToInt(x), r = Mathf.FloorToInt(-z);
            if (!s.Contains(r, c)) return 0.001f + DistanceToNearestCell(s, x, z);
            float fx = x - c, fz = (-z) - r; // position inside the cell, 0..1 (fz grows downwards = row direction)
            float worst = -1f;
            if (!s.Contains(r, c - 1)) worst = Mathf.Max(worst, margin - fx);
            if (!s.Contains(r, c + 1)) worst = Mathf.Max(worst, margin - (1f - fx));
            if (!s.Contains(r - 1, c)) worst = Mathf.Max(worst, margin - fz);
            if (!s.Contains(r + 1, c)) worst = Mathf.Max(worst, margin - (1f - fz));
            // Concave corners: diagonal neighbour missing while both side neighbours exist.
            if (s.Contains(r, c - 1) && s.Contains(r - 1, c) && !s.Contains(r - 1, c - 1)) worst = Mathf.Max(worst, margin - Mathf.Max(fx, fz));
            if (s.Contains(r, c + 1) && s.Contains(r - 1, c) && !s.Contains(r - 1, c + 1)) worst = Mathf.Max(worst, margin - Mathf.Max(1f - fx, fz));
            if (s.Contains(r, c - 1) && s.Contains(r + 1, c) && !s.Contains(r + 1, c - 1)) worst = Mathf.Max(worst, margin - Mathf.Max(fx, 1f - fz));
            if (s.Contains(r, c + 1) && s.Contains(r + 1, c) && !s.Contains(r + 1, c + 1)) worst = Mathf.Max(worst, margin - Mathf.Max(1f - fx, 1f - fz));
            return worst;
        }

        static float DistanceToNearestCell(CatShape s, float x, float z)
        {
            float best = float.MaxValue;
            foreach (var cell in s.Cells)
            {
                float dx = Mathf.Max(cell.Col - x, 0f, x - (cell.Col + 1));
                float dz = Mathf.Max(-(cell.Row + 1) - z, 0f, z - (-cell.Row));
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        public static int TriangleBudget(CatShape s, CatBuildParams p) =>
            s.Family == "BigChubby" ? p.BigChubbyTriBudget : p.SingleCellTriBudget + p.ExtraCellTriBudget * (s.CellCount - 1);

        public static FootprintReport Validate(CatBuildResult r, CatBuildParams p)
        {
            var rep = new FootprintReport { ShapeId = r.Shape.Id, TriangleBudget = TriangleBudget(r.Shape, p), MaxHeadAllowed = p.MaxHeadHeight };
            rep.Triangles = r.Body.TriangleCount + r.Head.TriangleCount + 2 * r.Ear.TriangleCount + r.Tail.TriangleCount + r.Face.TriangleCount;

            void Check(MeshData md, Vector3 pos, Quaternion rot, bool isBody, bool isHeadPart)
            {
                for (int i = 0; i < md.Positions.Count; i++)
                {
                    Vector3 w = pos + rot * md.Positions[i];
                    Vector3 n = md.Normals[i];
                    if (float.IsNaN(w.x) || float.IsNaN(w.y) || float.IsNaN(w.z) || Mathf.Abs(n.magnitude - 1f) > 0.01f) { rep.BadVertices++; continue; }
                    float v = Violation(r.Shape, w.x, w.z, p.FootprintMargin);
                    if (v > 1e-4f) { rep.OutsideFootprint++; rep.WorstOverhang = Mathf.Max(rep.WorstOverhang, v); }
                    if (isBody) rep.MaxBodyY = Mathf.Max(rep.MaxBodyY, w.y);
                    if (isHeadPart) rep.MaxHeadY = Mathf.Max(rep.MaxHeadY, w.y);
                }
            }
            Check(r.Body, Vector3.zero, Quaternion.identity, true, false);
            Check(r.Head, r.HeadPos, Quaternion.identity, false, true);
            Check(r.Ear, r.HeadPos + r.EarLPos, r.EarLRot, false, true);
            Check(r.Ear, r.HeadPos + r.EarRPos, r.EarRRot, false, true);
            Check(r.Tail, r.TailPos, r.TailRot, false, true);
            return rep;
        }
    }
}
