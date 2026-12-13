using BelzontWE.Utils;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Tests.Utils
{
    [TestFixture]
    public class WELayoutHostLocalMatrixTests
    {
        /// <summary>
        /// Mirrors WhiteCube child hop + GameProp node (DrawTree itemMatrix chain without cube scale on children).
        /// </summary>
        [Test]
        public void ManualChain_WhiteCubeOffsetAndRotation_MatchesLayoutLocalToWorld()
        {
            var parentOffset = new Vector3(10f, 0f, 0f);
            var parentRot = Quaternion.Euler(0f, 90f, 0f);
            var zChildFace = 0.001f;
            var faceOffset = Matrix4x4.Rotate(parentRot).MultiplyPoint(new Vector3(0f, 0f, zChildFace));
            var itemMatrix = Matrix4x4.TRS(parentOffset + faceOffset, parentRot, Vector3.one);

            var gamePropOffset = new Vector3(0f, 0f, 2f);
            var gamePropRot = Quaternion.Euler(0f, 15f, 0f);
            var hostLocalLayout = itemMatrix * Matrix4x4.TRS(gamePropOffset, gamePropRot, Vector3.one);

            var hostWorld = Matrix4x4.TRS(new Vector3(100f, 0f, 0f), Quaternion.Euler(0f, 45f, 0f), Vector3.one);
            var worldMatrix = WEGeometryTransformUtils.MultiplyAffine(hostWorld, hostLocalLayout);

            var expectedLocalPoint = hostLocalLayout.MultiplyPoint(Vector3.zero);
            var expectedWorldPoint = hostWorld.MultiplyPoint(expectedLocalPoint);

            Assert.AreEqual(expectedWorldPoint.x, worldMatrix.MultiplyPoint(Vector3.zero).x, 1e-3f);
            Assert.AreEqual(expectedWorldPoint.z, worldMatrix.MultiplyPoint(Vector3.zero).z, 1e-3f);
        }
    }
}