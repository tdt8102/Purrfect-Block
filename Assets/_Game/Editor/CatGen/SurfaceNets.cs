using System;
using UnityEngine;

namespace PB.Editor.CatGen
{
    /// <summary>
    /// Naive Surface Nets: smooth, mostly-quad isosurface extraction from a signed distance function.
    /// Vertices are projected back onto the true surface and normals come from the SDF gradient,
    /// so a coarse grid still shades as a smooth plush surface.
    /// </summary>
    public static class SurfaceNets
    {
        static readonly int[,] Corner = { {0,0,0},{1,0,0},{0,1,0},{1,1,0},{0,0,1},{1,0,1},{0,1,1},{1,1,1} };
        static readonly int[,] Edge = { {0,1},{2,3},{4,5},{6,7},{0,2},{1,3},{4,6},{5,7},{0,4},{1,5},{2,6},{3,7} };

        public static MeshData Extract(Func<Vector3, float> f, Vector3 min, Vector3 max, float h)
        {
            int nx = Mathf.CeilToInt((max.x - min.x) / h) + 1;
            int ny = Mathf.CeilToInt((max.y - min.y) / h) + 1;
            int nz = Mathf.CeilToInt((max.z - min.z) / h) + 1;
            var val = new float[nx * ny * nz];
            int G(int i, int j, int k) => i + nx * (j + ny * k);
            Vector3 P(int i, int j, int k) => new Vector3(min.x + i * h, min.y + j * h, min.z + k * h);
            for (int k = 0; k < nz; k++)
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++) val[G(i, j, k)] = f(P(i, j, k));

            int cx = nx - 1, cy = ny - 1, cz = nz - 1;
            var cellVert = new int[cx * cy * cz];
            for (int i = 0; i < cellVert.Length; i++) cellVert[i] = -1;
            int C(int i, int j, int k) => i + cx * (j + cy * k);

            var md = new MeshData();
            var cv = new float[8];
            for (int k = 0; k < cz; k++)
            for (int j = 0; j < cy; j++)
            for (int i = 0; i < cx; i++)
            {
                int mask = 0;
                for (int c = 0; c < 8; c++)
                {
                    cv[c] = val[G(i + Corner[c, 0], j + Corner[c, 1], k + Corner[c, 2])];
                    if (cv[c] < 0f) mask |= 1 << c;
                }
                if (mask == 0 || mask == 255) continue;
                Vector3 sum = Vector3.zero; int cnt = 0;
                for (int e = 0; e < 12; e++)
                {
                    int a = Edge[e, 0], b = Edge[e, 1];
                    if ((cv[a] < 0f) == (cv[b] < 0f)) continue;
                    float t = cv[a] / (cv[a] - cv[b]);
                    Vector3 pa = P(i + Corner[a, 0], j + Corner[a, 1], k + Corner[a, 2]);
                    Vector3 pb = P(i + Corner[b, 0], j + Corner[b, 1], k + Corner[b, 2]);
                    sum += Vector3.Lerp(pa, pb, t); cnt++;
                }
                Vector3 v = sum / cnt;
                // Project onto the true surface (2 Newton steps), bounded to stay inside the voxel neighbourhood.
                for (int it = 0; it < 2; it++)
                {
                    float d = f(v);
                    Vector3 g = Sdf.Gradient(f, v, h * 0.25f);
                    float gm = g.sqrMagnitude;
                    if (gm < 1e-10f) break;
                    Vector3 step = -g * (d / gm * 2f * h * 0.25f); // gradient above is un-normalised central diff (2e)
                    if (step.magnitude > h * 0.5f) step = step.normalized * (h * 0.5f);
                    v += step;
                }
                cellVert[C(i, j, k)] = md.Positions.Count;
                md.Positions.Add(v);
            }

            void Quad(int a, int b, int c, int d)
            {
                // Choose the shorter diagonal for nicer triangles.
                if ((md.Positions[a] - md.Positions[c]).sqrMagnitude <= (md.Positions[b] - md.Positions[d]).sqrMagnitude)
                { md.Triangles.Add(a); md.Triangles.Add(b); md.Triangles.Add(c); md.Triangles.Add(a); md.Triangles.Add(c); md.Triangles.Add(d); }
                else
                { md.Triangles.Add(a); md.Triangles.Add(b); md.Triangles.Add(d); md.Triangles.Add(b); md.Triangles.Add(c); md.Triangles.Add(d); }
            }

            for (int k = 1; k < nz - 1; k++)
            for (int j = 1; j < ny - 1; j++)
            for (int i = 0; i < nx - 1; i++)
                if ((val[G(i, j, k)] < 0f) != (val[G(i + 1, j, k)] < 0f)) TryQuad(i, j - 1, k - 1, i, j, k - 1, i, j, k, i, j - 1, k);
            for (int k = 1; k < nz - 1; k++)
            for (int j = 0; j < ny - 1; j++)
            for (int i = 1; i < nx - 1; i++)
                if ((val[G(i, j, k)] < 0f) != (val[G(i, j + 1, k)] < 0f)) TryQuad(i - 1, j, k - 1, i, j, k - 1, i, j, k, i - 1, j, k);
            for (int k = 0; k < nz - 1; k++)
            for (int j = 1; j < ny - 1; j++)
            for (int i = 1; i < nx - 1; i++)
                if ((val[G(i, j, k)] < 0f) != (val[G(i, j, k + 1)] < 0f)) TryQuad(i - 1, j - 1, k, i, j - 1, k, i, j, k, i - 1, j, k);

            void TryQuad(int i0, int j0, int k0, int i1, int j1, int k1, int i2, int j2, int k2, int i3, int j3, int k3)
            {
                int a = cellVert[C(i0, j0, k0)], b = cellVert[C(i1, j1, k1)], c = cellVert[C(i2, j2, k2)], d = cellVert[C(i3, j3, k3)];
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                Quad(a, b, c, d);
            }

            // Smooth SDF normals, then fix triangle winding so faces point outward.
            for (int i = 0; i < md.Positions.Count; i++)
            {
                Vector3 g = Sdf.Gradient(f, md.Positions[i]);
                md.Normals.Add(g.sqrMagnitude > 1e-12f ? g.normalized : Vector3.up);
            }
            var tris = md.Triangles;
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 a = md.Positions[tris[t]], b = md.Positions[tris[t + 1]], c = md.Positions[tris[t + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                Vector3 avg = md.Normals[tris[t]] + md.Normals[tris[t + 1]] + md.Normals[tris[t + 2]];
                if (Vector3.Dot(n, avg) < 0f) { int tmp = tris[t + 1]; tris[t + 1] = tris[t + 2]; tris[t + 2] = tmp; }
            }
            return md;
        }
    }
}
