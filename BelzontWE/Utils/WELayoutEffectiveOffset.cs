using Game.Prefabs;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    /// <summary>
    /// Shared pivot / GameProp prefab-center offset logic (mirrors WEPreCullingSystem).
    /// </summary>
    public static class WELayoutEffectiveOffset
    {
        public static float3 Get(
            float3 offsetPosition,
            float3 pivot,
            float3 scale,
            in WETextDataMesh meshData,
            float3? gamePropPrefabCenter = null)
        {
            if (meshData.TextType == WESimulationTextType.GameProp)
            {
                if (gamePropPrefabCenter.HasValue)
                    return offsetPosition + gamePropPrefabCenter.Value;
                return offsetPosition;
            }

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
            float3? center = null;
            if (meshData.TextType == WESimulationTextType.GameProp
                && subObjects.TryGetBuffer(currentEntity, out var subObjectsBuf)
                && subObjectsBuf.Length > 0)
            {
                var sub = subObjectsBuf[0].m_SubObject;
                if (entityLookup.Exists(sub)
                    && prefabRef.TryGetComponent(sub, out var pr)
                    && objGeom.TryGetComponent(pr.m_Prefab, out var geom))
                {
                    center = (geom.m_Bounds.min + geom.m_Bounds.max) * 0.5f;
                }
            }

            return Get(transform.offsetPosition, transform.PivotAsFloat3, transform.scale, in meshData, center);
        }

    }
}