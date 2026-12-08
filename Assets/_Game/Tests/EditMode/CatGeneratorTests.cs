using System.Collections.Generic;
using NUnit.Framework;
using PB.Domain;
using PB.Editor.CatGen;
using UnityEngine;

namespace PB.Tests
{
    public class CatGeneratorTests
    {
        static readonly ShapeLibrary Lib = ShapeLibrary.CreateCore();
        static readonly CatBuildParams P = new CatBuildParams();

        [Test]
        public void Violation_detects_points_outside_footprint_and_in_the_concave_corner()
        {
            Lib.TryGet("CurledMini_0", out var s); // cells (0,0),(1,0),(1,1); (0,1) is missing
            Assert.LessOrEqual(CatMeshBuilder_Violation(s, 0.5f, -0.5f), 0f);          // middle of cell (0,0)
            Assert.Greater(CatMeshBuilder_Violation(s, 1.5f, -0.5f), 0f);              // inside the missing cell (0,1)
            Assert.Greater(CatMeshBuilder_Violation(s, 0.99f, -0.5f), 0f);             // too close to the outer edge next to the gap
            Assert.LessOrEqual(CatMeshBuilder_Violation(s, 0.99f, -1.5f), 0f);         // shared edge between (1,0) and (1,1) is not eroded
        }
        static float CatMeshBuilder_Violation(CatShape s, float x, float z) => FootprintValidator.Violation(s, x, z, 0.04f);

        [Test]
        public void Head_cell_is_bottom_row_left_and_tail_is_farthest()
        {
            Lib.TryGet("Long_0", out var longH); // 1x3 horizontal
            var head = CatMeshBuilder.HeadCellOf(longH);
            Assert.AreEqual(0, head.Col);
            Assert.AreEqual(2, CatMeshBuilder.TailCellOf(longH, head).Col);
            Lib.TryGet("Single_0", out var single);
            var h1 = CatMeshBuilder.HeadCellOf(single);
            Assert.AreEqual(h1, CatMeshBuilder.TailCellOf(single, h1));
        }

        [Test]
        public void Single_cat_has_a_valid_closed_surface_and_stays_in_budget()
        {
            Lib.TryGet("Single_0", out var s);
            var r = CatMeshBuilder.Build(s, P);
            var rep = FootprintValidator.Validate(r, P);
            Debug.Log(rep);
            Assert.Greater(r.Body.TriangleCount, 100);
            Assert.AreEqual(0, rep.BadVertices);
            foreach (var t in r.Body.Triangles) Assert.IsTrue(t >= 0 && t < r.Body.Positions.Count);
        }

        [Test]
        public void All_37_shapes_pass_footprint_rules_and_triangle_budget()
        {
            var failures = new List<string>();
            foreach (var s in Lib.Shapes)
            {
                var rep = FootprintValidator.Validate(CatMeshBuilder.Build(s, P), P);
                Debug.Log(rep);
                if (!rep.Passed) failures.Add(rep.ToString());
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
