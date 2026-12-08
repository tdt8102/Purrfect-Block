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
            Vector3 hc = CellCenter(r.HeadCell);
            r.HeadPos = new Vector3(hc.x, p.HeadCenterY, hc.z - p.HeadFrontOffset);
            var headField = HeadField(p);
            var bodyField = BodyField(shape, p);
            Vector3 headPos = r.HeadPos;
            r.Body = BuildBody(shape, p, pt => headField(pt - headPos));   // head darkens the neck area of the body
            r.Head = BuildHead(p, pt => bodyField(pt + headPos));          // body darkens the underside of the head
            r.Ear = BuildEar(p);
            float earX = 0.21f;
            r.EarLPos = new Vector3(-earX, p.HeadRadii.y * 0.66f, 0.05f);
            r.EarRPos = new Vector3(earX, p.HeadRadii.y * 0.66f, 0.05f);
            r.EarLRot = Quaternion.Euler(-8f, 0f, 20f);   // tilt outwards
            r.EarRRot = Quaternion.Euler(-8f, 0f, -20f);
            r.Face = BuildFace(p, out r.FacePos);

            Vector3 tc = CellCenter(r.TailCell);
            // Tail rises at the back of its cell and curls over the back (kept well inside the cell prism).
            r.TailPos = new Vector3(tc.x - 0.24f, 0.57f, tc.z + 0.24f);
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

        public static MeshData BuildBody(CatShape shape, CatBuildParams p, Func<Vector3, float> extraOccluder = null)
        {
            var f = BodyField(shape, p);
            Vector3 min = new Vector3(-0.1f, -0.08f, -shape.Height - 0.1f);
            Vector3 max = new Vector3(shape.Width + 0.1f, 0.75f, 0.1f);
            // Ground plane as occluder for AO only.
            Func<Vector3, float> withGround = pt => { float d = Mathf.Min(f(pt), pt.y); return extraOccluder != null ? Mathf.Min(d, extraOccluder(pt)) : d; };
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
                float socks = Mathf.Clamp01((0.17f - v.y) / 0.12f) * 0.85f; // lighter paws/belly band
                md.Colors.Add(new Color(jiggle, ao, thick, socks));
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
        public static Func<Vector3, float> HeadField(CatBuildParams p)
        {
            Vector3 r = p.HeadRadii;
            return pt =>
            {
                float d = Sdf.Ellipsoid(pt, Vector3.zero, r);
                float cheekR = 0.17f;
                float cl = Sdf.Sphere(pt, new Vector3(-0.21f, -0.09f, -0.10f), cheekR);
                float cr = Sdf.Sphere(pt, new Vector3(0.21f, -0.09f, -0.10f), cheekR);
                d = Sdf.SmoothMin(d, cl, 0.12f);
                d = Sdf.SmoothMin(d, cr, 0.12f);
                return d;
            };
        }

        public static MeshData BuildHead(CatBuildParams p, Func<Vector3, float> bodyOccluder = null)
        {
            Vector3 r = p.HeadRadii;
            var f = HeadField(p);
            Func<Vector3, float> aoField = bodyOccluder == null ? f : (pt => Mathf.Min(f(pt), bodyOccluder(pt)));
            Vector3 ext = new Vector3(r.x + 0.12f, r.y + 0.12f, r.z + 0.12f);
            var md = SurfaceNets.Extract(f, -ext, ext, p.HeadVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i], n = md.Normals[i];
                // alpha = lighter muzzle/chin on the lower front of the head
                float front = Mathf.Clamp01((-v.z - 0.10f) / 0.18f), low = Mathf.Clamp01((0.04f - v.y) / 0.20f);
                md.Colors.Add(new Color(0.8f, SdfAo(aoField, v, n), Mathf.Clamp01(-f(v - n * 0.15f) / 0.15f), front * low * 0.9f));
                md.UV0.Add(new Vector2(0.5f + v.x / (2f * r.x), 0.5f + v.y / (2f * r.y)));
                md.UV1.Add(new Vector2(v.x * 2f, v.y * 2f + 3.1f));
            }
            return md;
        }

        /// <summary>Ear mesh with its origin at the base; points along +Y.</summary>
        public static MeshData BuildEar(CatBuildParams p)
        {
            Func<Vector3, float> f = pt => Sdf.RoundCone(pt, 0.125f, 0.03f, 0.17f);
            var md = SurfaceNets.Extract(f, new Vector3(-0.2f, -0.18f, -0.2f), new Vector3(0.2f, 0.34f, 0.2f), p.EarVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i], n = md.Normals[i];
                md.Colors.Add(new Color(Mathf.Clamp01(v.y / 0.2f), 1f, 0.3f, 0f));
                md.UV0.Add(new Vector2(0.5f, 0.5f));
                md.UV1.Add(new Vector2(v.x * 2f + 7f, v.y * 2f));
            }
            return md;
        }

        /// <summary>Tail: chain of blended spheres along a curve, origin at the base. Curls up the back and over.</summary>
        public static MeshData BuildTail(CatBuildParams p)
        {
            Vector3[] ctrl = { new Vector3(0f, 0f, 0f), new Vector3(0.20f, 0.03f, 0.10f), new Vector3(0.44f, 0.05f, 0.02f), new Vector3(0.50f, 0.03f, -0.22f) };
            const int N = 7;
            var centers = new Vector3[N]; var radii = new float[N];
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float u = 1f - t;
                centers[i] = u * u * u * ctrl[0] + 3f * u * u * t * ctrl[1] + 3f * u * t * t * ctrl[2] + t * t * t * ctrl[3];
                radii[i] = Mathf.Lerp(0.085f, 0.058f, t);
            }
            Func<Vector3, float> f = pt =>
            {
                float d = float.MaxValue;
                for (int i = 0; i < N; i++)
                {
                    float s = Sdf.Sphere(pt, centers[i], radii[i]);
                    d = i == 0 ? s : Sdf.SmoothMin(d, s, 0.09f);
                }
                return d;
            };
            var md = SurfaceNets.Extract(f, new Vector3(-0.2f, -0.2f, -0.4f), new Vector3(0.75f, 0.25f, 0.3f), p.TailVoxel);
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 v = md.Positions[i];
                md.Colors.Add(new Color(Mathf.Clamp01(v.x / 0.5f), 1f, 0.3f, 0f));
                md.UV0.Add(new Vector2(0.5f, 0.5f));
                md.UV1.Add(new Vector2(v.x * 3f + 11f, v.z * 3f));
            }
            return md;
        }

        /// <summary>
        /// Face patch hugging the actual front surface of the head (found by bisection on the head SDF) so it can
        /// never be buried by the smooth-union bulge. UV covers 0..1 (atlas offset is set per expression material).
        /// </summary>
        public static MeshData BuildFace(CatBuildParams p, out Vector3 facePos)
        {
            facePos = Vector3.zero;
            const int NX = 7, NY = 4;
            float w = 0.58f, hgt = 0.31f;
            var f = HeadField(p);
            // The camera looks down at ~65 deg, so a face on the vertical front of the head is foreshortened to ~42%.
            // The face is centred where the head surface points towards the camera (elevated FaceElevationDeg).
            float e = p.FaceElevationDeg * Mathf.Deg2Rad;
            Vector3 n0 = new Vector3(0f, Mathf.Sin(e), -Mathf.Cos(e));
            Vector3 right = Vector3.right, up = new Vector3(0f, Mathf.Cos(e), Mathf.Sin(e));
            float R = 0.33f;
            var md = new MeshData();
            for (int j = 0; j < NY; j++)
            for (int i = 0; i < NX; i++)
            {
                float u = i / (float)(NX - 1), v = j / (float)(NY - 1);
                float x = (u - 0.5f) * w, y = (v - 0.5f) * hgt;
                Vector3 dir = (n0 + right * (x / R) + up * (y / R)).normalized;
                float tin = 0f, tout = 0.9f;                 // inside at the centre, outside along the ray
                for (int it = 0; it < 24; it++) { float tm = 0.5f * (tin + tout); if (f(dir * tm) < 0f) tin = tm; else tout = tm; }
                Vector3 surf = dir * (0.5f * (tin + tout));
                Vector3 n = Sdf.Gradient(f, surf).normalized;
                md.Positions.Add(surf + n * 0.012f); md.Normals.Add(n);
                md.UV0.Add(new Vector2(u, v)); md.UV1.Add(Vector2.zero); md.Colors.Add(Color.white);
            }
            for (int j = 0; j < NY - 1; j++)
            for (int i = 0; i < NX - 1; i++)
            {
                int a2 = j * NX + i, b2 = a2 + 1, c2 = a2 + NX, d2 = c2 + 1;
                md.Triangles.Add(a2); md.Triangles.Add(c2); md.Triangles.Add(b2);
                md.Triangles.Add(b2); md.Triangles.Add(c2); md.Triangles.Add(d2);
            }
            return md;
        }
    }
}
