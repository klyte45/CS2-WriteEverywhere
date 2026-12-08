using BelzontWE.Utils;
using NUnit.Framework;
using UnityEngine;

namespace BelzontWE.Tests.Utils
{
    [TestFixture]
    public class WEGeometryTransformUtilsTests
    {
        [Test]
        public void MultiplyAffine_LargeWorldTranslation_PreservesSmallLocalOffsetBetterThanFloatMul()
        {
            const float worldX = 20000f;
            const float localX = 0.05f;
            var world = Matrix4x4.TRS(new Vector3(worldX, 0f, 0f), Quaternion.identity, Vector3.one);
            var local = Matrix4x4.TRS(new Vector3(localX, 0f, 0f), Quaternion.identity, Vector3.one);

            var floatProduct = world * local;
            var preciseProduct = WEGeometryTransformUtils.MultiplyAffine(world, local);

            // Exact sum in double, then one float cast — reference for host-relative placement.
            var expectedX = (float)((double)worldX + localX);
            Assert.AreEqual(expectedX, preciseProduct.m03, 0f);

            // Document that naive float mul can land on a different float than the double path
            // (or match by chance); the double path must always hit the correctly rounded sum.
            var floatError = Mathf.Abs(floatProduct.m03 - expectedX);
            var preciseError = Mathf.Abs(preciseProduct.m03 - expectedX);
            Assert.LessOrEqual(preciseError, floatError);
        }

        [Test]
        public void HasLargeTranslation_ThresholdMatches16384()
        {
            Assert.IsFalse(WEGeometryTransformUtils.HasLargeTranslation(
                Matrix4x4.TRS(new Vector3(16383f, 0f, 0f), Quaternion.identity, Vector3.one)));
            Assert.IsTrue(WEGeometryTransformUtils.HasLargeTranslation(
                Matrix4x4.TRS(new Vector3(16384f, 0f, 0f), Quaternion.identity, Vector3.one)));
        }
    }
}
