using System;
using System.Collections.Generic;
using PB.Domain;
using UnityEngine;

namespace PB.Editor.CatGen
{
    /// <summary>Everything needed to assemble one cat: meshes plus where each part sits (footprint space).</summary>
    public sealed class CatBuildResult
    {
        public CatShape Shape;
        public MeshData Body, Head, Ear, Tail, Face;
        public Vector3 HeadPos;          // head centre
        public Vector3 EarLPos, EarRPos; // relative to head centre
        public Quaternion EarLRot, EarRRot;
        public Vector3 TailPos;          // tail base
        public Quaternion TailRot;
        public Vector3 FacePos;          // relative to head centre
        public Vector3 Pivot;            // footprint centre at ground level (squash pivot)
        public CellCoord HeadCell, TailCell;
    }

    /// <summary>
    /// Footprint space: cell (r,c) spans x in [c,c+1], z in [-(r+1), -r], y up. The camera sits on the -Z side,
    /// so "front" (the way a cat faces) is -Z.
    /// </summary>
    public static class CatMeshBuilder
    {
        public static Vector3 CellCenter(CellCoord c) => new Vector3(c.Col + 0.5f, 0f, -(c.Row + 0.5f));

        /// <summary>Head sits on the bottom-most row (nearest the camera), left-most cell.</summary>
        public static CellCoord HeadCellOf(CatShape s)
        {
            CellCoord best = s.Cells[0];
            foreach (var c in s.Cells)
                if (c.Row > best.Row || (c.Row == best.Row && c.Col < best.Col)) best = c;
            return best;
        }

        /// <summary>Tail is on the cell farthest from the head (the single cell cat keeps it on its own cell).</summary>
        public static CellCoord TailCellOf(CatShape s, CellCoord head)
        {
            CellCoord best = head; float bd = -1f;
            Vector3 hc = CellCenter(head);
            foreach (var c in s.Cells)
            {
                float d = (CellCenter(c) - hc).sqrMagnitude;
                if (d > bd + 1e-5f) { bd = d; best = c; }
            }
            return best;
        }

        public static CatBuildResult Build(CatShape shape, CatBuildParams p)
        {
            var r = new CatBuildResult { Shape = shape };
            r.HeadCell = HeadCellOf(shape);
            r.TailCell = TailCellOf(shape, r.HeadCell);
            r.Pivot = new Vector3(shape.Width * 0.5f, 0f, -shape.Height * 0.5f);
            r.Body = BuildBody(shape, p);

            Vector3 hc = CellCenter(r.HeadCell);
            r.HeadPos = new Vector3(hc.x, p.HeadCenterY, hc.z - p.HeadFrontOffset);
            r.Head = BuildHead(p);
            r.Ear = BuildEar(p);
            float earX = 0.19f;
            r.EarLPos = new Vector3(-earX, p.HeadRadii.y * 0.70f, 0.02f);
            r.EarRPos = new Vector3(earX, p.HeadRadii.y * 0.70f, 0.02f);
            r.EarLRot = Quaternion.Euler(0f, 0f, 16f);   // tilt outwards
            r.EarRRot = Quaternion.Euler(0f, 0f, -16f);
            r.Face = BuildFace(p, out r.FacePos);

            Vector3 tc = CellCenter(r.TailCell);
            // Tail rises at the back of its cell and curls over the back (kept well inside the cell prism).
            r.TailPos = new Vector3(tc.x + 0.13f, 0.40f, tc.z + 0.30f);
            r.TailRot = Quaternion.identity;
            r.Tail = BuildTail(p);
            return r;
        }

        // ---------------------------------------------------------------- body
        public static Func<Vector3, float> BodyField(CatShape shape, CatBuildParams p)
        {
            var centers = new Vector3[shape.CellCount];
            for (int i = 0; i < centers.Length; i++) centers[i] = CellCenter(shape.Cells[i]) + new Vector3(0f, p.BodyHalfY, 0f);
            var half = new Vector3(p.CellHalfXZ, p.BodyHalfY, p.CellHalfXZ);
            // 4-adjacent pairs only: diagonal cells must not bridge across a missing cell's corner.
            var pairs = new List<(int, int)>();
            for (int i = 0; i < shape.CellCount; i++)
            for (int j = i + 1; j < shape.CellCount; j++)
            {
                int dr = Math.Abs(shape.Cells[i].Row - shape.Cells[j].Row), dc = Math.Abs(shape.Cells[i].Col - shape.Cells[j].Col);
                if (dr + dc == 1) pairs.Add((i, j));
            }
            var cell = new float[centers.Length];
            return pt =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < centers.Length; i++)
                {
                    cell[i] = Sdf.RoundedBox(pt, centers[i], half, p.BodyRound);
                    if (cell[i] < d) d = cell[i];
                }
                for (int k = 0; k < pairs.Count; k++)
                {
                    float s = Sdf.SmoothMin(cell[pairs[k].Item1], cell[pairs[k].Item2], p.NeckBlend);
                    if (s < d) d = s;
                }
                return d;
            };
        }

        public static MeshData BuildBody(CatShape shape, CatBuildParams p)
        {
            var f = BodyField(shape, p);
            Vector3 min = new Vector3(-0.1f, -0.08f, -shape.Height - 0.1f);
            Vector3 max = new Vector3(shape.Width + 0.1f, 0.75f, 0.1f);
            // Ground plane as occluder for AO only.
            Func<Vector3, float> withGround = pt => Mathf.Min(f(pt), pt.y);
            var md = SurfaceNets.Extract(f, min, max, p.BodyVoxel);
            CullHiddenUnderside(md);

            bool spineAlongX = shape.Width >= shape.Height;
            var centers = new Vector3[shape.CellCount];
            for (int i = 0; i < centers.Length; i++) centers[i] = CellCenter(shape.Cells[i]);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i], n = md.Normals[i];
                // R = jiggle weight (more at the top and at the rim of each pillow), G = AO, B = thickness (SSS), A = 1
                float dc = float.MaxValue;
                for (int c = 0; c < centers.Length; c++)
                    dc = Mathf.Min(dc, new Vector2(v.x - centers[c].x, v.z - centers[c].z).magnitude);
                float jiggle = Mathf.Clamp01(v.y / (2f * p.BodyHalfY)) * (0.5f + 0.5f * Mathf.Clamp01(dc / 0.5f));
                float ao = SdfAo(withGround, v, n);
                float thick = Mathf.Clamp01(-f(v - n * 0.18f) / 0.18f);
                md.Colors.Add(new Color(jiggle, ao, thick, 1f));
                md.UV0.Add(new Vector2(v.x / shape.Width, -v.z / shape.Height));
                // UV1: continuous cell-space coordinates (u along the spine) so patterns survive fragmenting.
                md.UV1.Add(spineAlongX ? new Vector2(v.x, -v.z) : new Vector2(-v.z, v.x));
            }
            return md;
        }

        static void CullHiddenUnderside(MeshData md)
        {
            var keep = new List<int>(md.Triangles.Count);
            for (int t = 0; t < md.Triangles.Count; t += 3)
            {
                int a = md.Triangles[t], b = md.Triangles[t + 1], c = md.Triangles[t + 2];
                float y = (md.Positions[a].y + md.Positions[b].y + md.Positions[c].y) / 3f;
                float ny = (md.Normals[a].y + md.Normals[b].y + md.Normals[c].y) / 3f;
                if (y < 0.12f && ny < -0.35f) continue;
                keep.Add(a); keep.Add(b); keep.Add(c);
            }
            md.Triangles.Clear(); md.Triangles.AddRange(keep);
        }

        static float SdfAo(Func<Vector3, float> f, Vector3 p, Vector3 n)
        {
            float occ = 0f, sca = 1f;
            for (int i = 1; i <= 5; i++)
            {
                float h = 0.035f * i;
                float d = f(p + n * h);
                occ += (h - d) * sca;
                sca *= 0.7f;
            }
            return Mathf.Clamp01(1f - 1.6f * occ);
        }

        // ---------------------------------------------------------------- head, ears, tail, face
        public static MeshData BuildHead(CatBuildParams p)
        {
            Vector3 r = p.HeadRadii;
            Func<Vector3, float> f = pt =>
            {
                float d = Sdf.Ellipsoid(pt, Vector3.zero, r);
                float cheekR = 0.17f;
                float cl = Sdf.Sphere(pt, new Vector3(-0.21f, -0.09f, -0.10f), cheekR);
                float cr = Sdf.Sphere(pt, new Vector3(0.21f, -0.09f, -0.10f), cheekR);
                d = Sdf.SmoothMin(d, cl, 0.12f);
                d = Sdf.SmoothMin(d, cr, 0.12f);
                return d;
            };
            Vector3 ext = new Vector3(r.x + 0.12f, r.y + 0.12f, r.z + 0.12f);
            var md = SurfaceNets.Extract(f, -ext, ext, p.HeadVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i], n = md.Normals[i];
                md.Colors.Add(new Color(0.8f, SdfAo(f, v, n), Mathf.Clamp01(-f(v - n * 0.15f) / 0.15f), 1f));
                md.UV0.Add(new Vector2(0.5f + v.x / (2f * r.x), 0.5f + v.y / (2f * r.y)));
                md.UV1.Add(new Vector2(v.x * 2f, v.y * 2f + 3.1f)); // head pattern lives on its own region
            }
            return md;
        }

        /// <summary>Ear mesh with its origin at the base; points along +Y.</summary>
        public static MeshData BuildEar(CatBuildParams p)
        {
            Func<Vector3, float> f = pt => Sdf.RoundCone(pt, 0.085f, 0.03f, 0.115f);
            var md = SurfaceNets.Extract(f, new Vector3(-0.15f, -0.15f, -0.15f), new Vector3(0.15f, 0.25f, 0.15f), p.EarVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i], n = md.Normals[i];
                md.Colors.Add(new Color(Mathf.Clamp01(v.y / 0.2f), 1f, 0.3f, 1f));
                md.UV0.Add(new Vector2(0.5f, 0.5f));
                md.UV1.Add(new Vector2(v.x * 2f + 7f, v.y * 2f));
            }
            return md;
        }

        /// <summary>Tail: chain of blended spheres along a curve, origin at the base. Curls up the back and over.</summary>
        public static MeshData BuildTail(CatBuildParams p)
        {
            Vector3[] ctrl = { new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.06f, 0.02f), new Vector3(0.18f, 0.24f, -0.05f), new Vector3(0.02f, 0.36f, -0.12f) };
            const int N = 7;
            var centers = new Vector3[N]; var radii = new float[N];
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float u = 1f - t;
                centers[i] = u * u * u * ctrl[0] + 3f * u * u * t * ctrl[1] + 3f * u * t * t * ctrl[2] + t * t * t * ctrl[3];
                radii[i] = Mathf.Lerp(0.075f, 0.052f, t);
            }
            Func<Vector3, float> f = pt =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < N; i++)
                {
                    float s = Sdf.Sphere(pt, centers[i], radii[i]);
                    d = i == 0 ? s : Sdf.SmoothMin(d, s, 0.07f);
                }
                return d;
            };
            var md = SurfaceNets.Extract(f, new Vector3(-0.14f, -0.14f, -0.30f), new Vector3(0.35f, 0.50f, 0.20f), p.TailVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i];
                md.Colors.Add(new Color(Mathf.Clamp01(v.y / 0.4f), 1f, 0.3f, 1f));
                md.UV0.Add(new Vector2(0.5f, 0.5f));
                md.UV1.Add(new Vector2(v.y * 3f + 11f, v.x * 3f));
            }
            return md;
        }

        /// <summary>Curved face patch hugging the front of the head ellipsoid. UV covers the full 0..1 range (atlas offset set per material).</summary>
        public static MeshData BuildFace(CatBuildParams p, out Vector3 facePos)
        {
            facePos = Vector3.zero;
            const int NX = 5, NY = 3;
            float w = 0.50f, hgt = 0.27f;
            Vector3 r = p.HeadRadii;
            var md = new MeshData();
            for (int j = 0; j < NY; j++)
            for (int i = 0; i < NX; i++)
            {
                float u = i / (float)(NX - 1), v = j / (float)(NY - 1);
                float x = (u - 0.5f) * w;
                float y = -0.03f + (v - 0.5f) * hgt;
                // z on the ellipsoid front surface at (x,y), pushed out a hair to avoid z-fighting
                float inner = 1f - (x * x) / (r.x * r.x) - (y * y) / (r.y * r.y);
                float z = -r.z * Mathf.Sqrt(Mathf.Max(inner, 0.02f)) - 0.006f;
                Vector3 pos = new Vector3(x, y, z);
                Vector3 n = new Vector3(x / (r.x * r.x), y / (r.y * r.y), z / (r.z * r.z)).normalized;
                md.Positions.Add(pos); md.Normals.Add(n);
                md.UV0.Add(new Vector2(u, v)); md.UV1.Add(Vector2.zero); md.Colors.Add(Color.white);
            }
            for (int j = 0; j < NY - 1; j++)
            for (int i = 0; i < NX - 1; i++)
            {
                int a = j * NX + i, b = a + 1, c = a + NX, d = c + 1;
                // facing -Z (towards the camera)
                md.Triangles.Add(a); md.Triangles.Add(c); md.Triangles.Add(b);
                md.Triangles.Add(b); md.Triangles.Add(c); md.Triangles.Add(d);
            }
            return md;
        }
    }
}
