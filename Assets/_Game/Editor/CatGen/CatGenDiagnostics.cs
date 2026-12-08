using System.Text;
using PB.Domain;
using UnityEditor;
using UnityEngine;

namespace PB.Editor.CatGen
{
    public static class CatGenDiagnostics
    {
        /// <summary>Batchmode entry: prints triangle counts per part for a few voxel settings.</summary>
        public static void PrintTriangleBreakdown()
        {
            var lib = ShapeLibrary.CreateCore();
            var sb = new StringBuilder("\n=== CatGen triangle breakdown ===\n");
            float[][] settings = { new[] { 0.085f, 0.07f, 0.035f, 0.045f }, new[] { 0.10f, 0.085f, 0.04f, 0.055f }, new[] { 0.115f, 0.10f, 0.05f, 0.065f }, new[] { 0.13f, 0.11f, 0.05f, 0.07f } };
            foreach (var s in settings)
            {
                var p = new CatBuildParams { BodyVoxel = s[0], HeadVoxel = s[1], EarVoxel = s[2], TailVoxel = s[3] };
                sb.AppendLine($"-- voxels body {s[0]} head {s[1]} ear {s[2]} tail {s[3]}");
                foreach (var id in new[] { "Single_0", "Short_0", "Chubby_0", "BigChubby_0" })
                {
                    lib.TryGet(id, out var shape);
                    var r = CatMeshBuilder.Build(shape, p);
                    int total = r.Body.TriangleCount + r.Head.TriangleCount + 2 * r.Ear.TriangleCount + r.Tail.TriangleCount + r.Face.TriangleCount;
                    sb.AppendLine($"   {id,-12} body {r.Body.TriangleCount,5} head {r.Head.TriangleCount,5} ear {r.Ear.TriangleCount,4}x2 tail {r.Tail.TriangleCount,4} face {r.Face.TriangleCount,3} | total {total,5} budget {FootprintValidator.TriangleBudget(shape, p)}");
                }
            }
            Debug.Log(sb.ToString());
        }
    }
}
