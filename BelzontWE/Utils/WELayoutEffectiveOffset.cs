using Game.Prefabs;
using Unity.Entities;
using Unity.Mathematics;

namespace BelzontWE
{
    /// <summary>
    /// Shared pivot offset logic for layout nodes (text, images, GameProp spawn, etc.).
    /// </summary>
    public static class WELayoutEffectiveOffset
    {
        public static float3 Get(
            float3 offsetPosition,
            float3 pivot,
            float3 scale,
            in WETextDataMesh meshData)
        {
            float3 meshSize = meshData.Bounds.max - meshData.Bounds.min;
            return offsetPosition + (pivot - new float3(.5f, .5f, .5f)) * meshSize * scale;
        }

        public static float3 Get(
            Entity currentEntity,
            in WETextDataMesh meshData,
            in WETextDataTransform transform,
            BufferLookup<WESubObject> subObjects,
            ComponentLookup<PrefabRef> prefabRef,
            ComponentLookup<ObjectGeometryData> objGeom,
            EntityStorageInfoLookup entityLookup)
        {
            return Get(transform.offsetPosition, transform.PivotAsFloat3, transform.GetEffectiveScale(meshData.TextType), in meshData);
        }

    }
}