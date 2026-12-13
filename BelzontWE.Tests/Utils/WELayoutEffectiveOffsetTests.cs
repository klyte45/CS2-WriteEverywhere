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
        public void GameProp_AppliesPivotLikeText()
        {
            var gamePropMesh = new WETextDataMesh { TextType = WESimulationTextType.GameProp };
            var textMesh = new WETextDataMesh { TextType = WESimulationTextType.Text };
            var offset = new float3(1f, 2f, 3f);
            var pivot = new float3(1f, 0.5f, 0f);
            var scale = new float3(2f, 1f, 1f);
            var gameProp = WELayoutEffectiveOffset.Get(offset, pivot, scale, in gamePropMesh);
            var text = WELayoutEffectiveOffset.Get(offset, pivot, scale, in textMesh);
            Assert.AreEqual((float3)text, (float3)gameProp);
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