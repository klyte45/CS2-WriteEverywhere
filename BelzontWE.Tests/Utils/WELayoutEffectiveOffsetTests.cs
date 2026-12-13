using BelzontWE;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Tests.Utils
{
    [TestFixture]
    public class WELayoutEffectiveOffsetTests
    {
        [Test]
        public void GameProp_AddsPrefabCenterWhenProvided()
        {
            var mesh = new WETextDataMesh { TextType = WESimulationTextType.GameProp };
            var result = WELayoutEffectiveOffset.Get(
                new float3(1f, 2f, 3f),
                float3.zero,
                new float3(1f),
                in mesh,
                new float3(0.5f, 0f, 0f));
            Assert.AreEqual(new float3(1.5f, 2f, 3f), (float3)result);
        }

        [Test]
        public void NonGameProp_AppliesPivotAgainstDefaultMeshBounds()
        {
            var mesh = new WETextDataMesh { TextType = WESimulationTextType.Text };
            var result = WELayoutEffectiveOffset.Get(
                new float3(0f),
                new float3(1f, 0.5f, 0f),
                new float3(2f, 1f, 1f),
                in mesh);
            Assert.AreEqual(new float3(1f, 0f, 0f), (float3)result);
        }
    }
}