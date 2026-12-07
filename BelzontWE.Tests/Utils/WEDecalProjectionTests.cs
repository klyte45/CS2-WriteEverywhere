using BelzontWE.Utils;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Tests.Utils
{
    [TestFixture]
    public class WEDecalProjectionTests
    {
        [Test]
        public void ApplyVolumeMode_360_LeavesScaleUnchangedAndOffsetZero()
        {
            var input = new float3(2f, 4f, 3f);
            WEDecalProjection.ApplyVolumeMode(input, renderBackface: true, out var scale, out var offset);
            Assert.AreEqual(input.x, scale.x, 1e-5f);
            Assert.AreEqual(input.y, scale.y, 1e-5f);
            Assert.AreEqual(input.z, scale.z, 1e-5f);
            Assert.AreEqual(0f, offset.x, 1e-5f);
            Assert.AreEqual(0f, offset.y, 1e-5f);
            Assert.AreEqual(0f, offset.z, 1e-5f);
        }

        [Test]
        public void ApplyVolumeMode_180_HalvesDepth_DoublesContactArea_OffsetsDepthQuarter()
        {
            var input = new float3(2f, 4f, 3f);
            var lateral = WEDecalProjection.FrontOnlyContactLinearScale;
            WEDecalProjection.ApplyVolumeMode(input, renderBackface: false, out var scale, out var offset);
            Assert.AreEqual(2f * lateral, scale.x, 1e-5f); // contact edge × √2
            Assert.AreEqual(2f, scale.y, 1e-5f); // depth 4 → 2
            Assert.AreEqual(3f * lateral, scale.z, 1e-5f);
            Assert.AreEqual(0f, offset.x, 1e-5f);
            Assert.AreEqual(-1f, offset.y, 1e-5f); // depth * -0.25
            Assert.AreEqual(0f, offset.z, 1e-5f);
            Assert.AreEqual(2f * 3f * 2f, scale.x * scale.z, 1e-4f); // area exactly 2×
        }

        [Test]
        public void LocalScaleMatrix_360_MatchesBareScale()
        {
            var input = new float3(1.5f, 2.5f, 3.5f);
            var expected = Matrix4x4.Scale((Vector3)input);
            var actual = WEDecalProjection.LocalScaleMatrix(input, renderBackface: true);
            AssertMatrixNear(expected, actual);
        }

        [Test]
        public void LocalScaleMatrix_180_IsTranslateThenScale()
        {
            var input = new float3(1.5f, 2.5f, 3.5f);
            WEDecalProjection.ApplyVolumeMode(input, false, out var scale, out var offset);
            var expected = Matrix4x4.TRS((Vector3)offset, Quaternion.identity, (Vector3)scale);
            var actual = WEDecalProjection.LocalScaleMatrix(input, renderBackface: false);
            AssertMatrixNear(expected, actual);
        }

        [Test]
        public void DepthComponentIndex_IsYOfXzyScale()
        {
            Assert.AreEqual(1, WEDecalProjection.DepthComponentIndex);
        }

        private static void AssertMatrixNear(Matrix4x4 expected, Matrix4x4 actual)
        {
            for (int i = 0; i < 16; i++)
            {
                Assert.AreEqual(expected[i], actual[i], 1e-5f, $"matrix[{i}]");
            }
        }
    }
}
