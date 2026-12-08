using System.Collections.Generic;
using UnityEngine;

namespace PB.Editor.CatGen
{
    /// <summary>Plain mesh buffers so generation and validation are testable without creating Mesh assets.</summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<Vector2> UV0 = new List<Vector2>();
        public readonly List<Vector2> UV1 = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public int TriangleCount => Triangles.Count / 3;

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (Positions.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(Positions);
            m.SetNormals(Normals);
            if (Colors.Count == Positions.Count) m.SetColors(Colors);
            if (UV0.Count == Positions.Count) m.SetUVs(0, UV0);
            if (UV1.Count == Positions.Count) m.SetUVs(1, UV1);
            m.SetTriangles(Triangles, 0);
            m.RecalculateBounds();
            return m;
        }
    }
}
