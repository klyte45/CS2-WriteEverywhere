using BelzontWE;
using BelzontWE.Commons.Utils.AssetPipeline;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Tests.Mesh
{
    [TestFixture]
    public class WENineSliceMeshBuilderTests
    {
        [Test]
        public void Build_ProducesSixteenVerticesAndNineQuads()
        {
            var result = WENineSliceMeshBuilder.Build(
                new float2(256, 256),
                float2.zero,
                new float2(1, 1),
                new ushort4(16, 16, 16, 16),
                256f,
                new float2(1f, 1f));
            Assert.AreEqual(16, result.Vertices.Length);
            Assert.AreEqual(16, result.Uv.Length);
            Assert.AreEqual(54, result.Triangles.Length);
        }

        [Test]
        public void Build_CornerWorldSpan_MatchesBorderOverPpm()
        {
            const float ppm = 256f;
            const ushort border = 32;
            var result = WENineSliceMeshBuilder.Build(
                new float2(128, 128),
                float2.zero,
                new float2(1, 1),
                new ushort4(border, border, border, border),
                ppm,
                new float2(1f, 1f));
            var leftSpan = result.Vertices[1].x - result.Vertices[0].x;
            Assert.AreEqual(border / ppm, leftSpan, 1e-4f);
            var bottomSpan = result.Vertices[4].y - result.Vertices[0].y;
            Assert.AreEqual(border / ppm, bottomSpan, 1e-4f);
        }

        [Test]
        public void Build_WhenBordersExceedSprite_HalvesForMeshOnly()
        {
            var result = WENineSliceMeshBuilder.Build(
                new float2(100, 100),
                float2.zero,
                new float2(1, 1),
                new ushort4(80, 80, 10, 10),
                100f,
                new float2(1f, 1f));
            var leftSpan = result.Vertices[1].x - result.Vertices[0].x;
            Assert.AreEqual(40f / 100f, leftSpan, 1e-4f);
        }

        [Test]
        public void Build_UvIsMonotonicOnInteriorGrid()
        {
            var result = WENineSliceMeshBuilder.Build(
                new float2(64, 64),
                new float2(0.1f, 0.2f),
                new float2(0.5f, 0.8f),
                new ushort4(8, 8, 8, 8),
                256f,
                new float2(1f, 1f));
            Assert.Greater(result.Uv[0].x, result.Uv[3].x);
            Assert.Less(result.Uv[0].y, result.Uv[12].y);
        }

        [Test]
        public void Build_LargerScale_MovesInteriorCutCloserToCenter()
        {
            const float ppm = 256f;
            const ushort border = 32;
            var unit = WENineSliceMeshBuilder.Build(
                new float2(128, 128),
                float2.zero,
                new float2(1, 1),
                new ushort4(border, border, border, border),
                ppm,
                new float2(1f, 1f));
            var wide = WENineSliceMeshBuilder.Build(
                new float2(128, 128),
                float2.zero,
                new float2(1, 1),
                new ushort4(border, border, border, border),
                ppm,
                new float2(2f, 1f));
            Assert.Less(Mathf.Abs(wide.Vertices[1].x), Mathf.Abs(unit.Vertices[1].x));
        }

        [Test]
        public void Build_FrontWinding_FacesPositiveZLikeImage()
        {
            var result = WENineSliceMeshBuilder.Build(
                new float2(64, 64),
                float2.zero,
                new float2(1, 1),
                new ushort4(8, 8, 8, 8),
                256f,
                new float2(1f, 1f));
            var a = result.Vertices[result.Triangles[0]];
            var b = result.Vertices[result.Triangles[1]];
            var c = result.Vertices[result.Triangles[2]];
            var normal = Vector3.Cross(b - a, c - a);
            Assert.Greater(normal.z, 0f);
        }
    }

    [TestFixture]
    public class DecalBoxFromPlaneMeshTests
    {
        [Test]
        public void Extrude_NineSliceGrid_HasBoundarySidesOnly()
        {
            var plane = WENineSliceMeshBuilder.Build(
                new float2(64, 64),
                float2.zero,
                new float2(1, 1),
                new ushort4(4, 4, 4, 4),
                256f,
                new float2(1f, 1f));
            KGeometryHelper.DecalBoxFromPlaneMesh(plane.Vertices, plane.Triangles, plane.Uv,
                out var verts, out var tris, out var uv);
            Assert.AreEqual(verts.Length, uv.Length);
            // front 16 + back 16 + 12 boundary edges * 4 side verts
            Assert.AreEqual(16 + 16 + 12 * 4, verts.Length);
            // front 18 tris + back 18 + 12 edges * 2 side tris
            Assert.AreEqual((18 + 18 + 24) * 3, tris.Length);
            foreach (var v in verts)
            {
                Assert.That(Mathf.Abs(v.z), Is.EqualTo(0.5f).Within(1e-5f));
            }
        }
    }
}
