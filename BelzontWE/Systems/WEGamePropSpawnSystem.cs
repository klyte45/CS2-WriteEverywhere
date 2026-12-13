using Belzont.Interfaces;
using BelzontWE.Utils;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Rendering;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;


namespace BelzontWE
{
    /// <summary>
    /// Spawns and repositions GameProp instances at Modification2B (same phase as the game's SubObjectSystem).
    /// Running at this phase ensures entities created here are properly initialized by the game's
    /// Modification-phase initialization pipelines before rendering occurs.
    /// </summary>
    public partial class WEGamePropSpawnSystem : BelzontBasicSystem
    {
        protected override AllowedPhase UpdatePhase => AllowedPhase.Modification2B;

        private static WEGamePropSpawnSystem Instance { get; set; }

        private EntityQuery m_pendingGamePropEntities;
        private WETemplateManager m_templateManager;

        protected override void OnCreateWithBarrier()
        {
            Instance = this;
            m_pendingGamePropEntities = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadWrite<WETextDataMain>(),
                        ComponentType.ReadWrite<WETextDataMesh>(),
                        ComponentType.ReadOnly<WEWaitingGamePropRendering>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_templateManager = World.GetOrCreateSystemManaged<WETemplateManager>();
            RequireAnyForUpdate(m_pendingGamePropEntities);
        }

        protected override void OnUpdate()
        {
            var ensuredNativeOwnerBuffers = new NativeParallelHashSet<Entity>(math.max(16, m_pendingGamePropEntities.CalculateEntityCount()), Allocator.TempJob);
            var layoutLookups = WELayoutMatrixLookups.FromSystem(this);
            new WEGamePropSpawnJob
            {
                m_EntityType = GetEntityTypeHandle(),
                m_entityLookup = GetEntityStorageInfoLookup(),
                m_CommandBuffer = Barrier.CreateCommandBuffer().AsParallelWriter(),
                m_dataMainHdl = GetComponentTypeHandle<WETextDataMain>(true),
                m_dataMeshHdl = GetComponentTypeHandle<WETextDataMesh>(false),
                m_WeMainLkp = GetComponentLookup<WETextDataMain>(true),
                m_SubObjectLkp = GetBufferLookup<WESubObject>(false),
                m_GameSubObjectLkp = GetBufferLookup<Game.Objects.SubObject>(false),
                m_PrefabRefLkp = GetComponentLookup<PrefabRef>(true),
                m_PrefabObjectDataLkp = GetComponentLookup<ObjectData>(true),
                m_OwnerLkp = GetComponentLookup<Owner>(true),
                m_UpdatedLkp = GetComponentLookup<Updated>(true),
                m_DeletedLkp = GetComponentLookup<Deleted>(true),
                m_weChildLkp = GetComponentLookup<WEChild>(true),
                m_weOwnerLkp = GetComponentLookup<WEOwner>(true),
                m_WeTransformLkp = GetComponentLookup<WETextDataTransform>(true),
                m_GameTransformLkp = GetComponentLookup<Game.Objects.Transform>(true),
                m_InterpolatedTransformLkp = GetComponentLookup<InterpolatedTransform>(true),
                m_inheritedVarsCacheLkp = GetComponentLookup<WEInheritedVarsCache>(true),
                m_layoutLookups = layoutLookups,
                m_EnsuredNativeOwnerBuffers = ensuredNativeOwnerBuffers.AsParallelWriter(),
            }.Schedule(m_pendingGamePropEntities, Dependency).Complete();
            ensuredNativeOwnerBuffers.Dispose();
        }

        private struct WEGamePropSpawnJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            [ReadOnly] public ComponentTypeHandle<WETextDataMain> m_dataMainHdl;
            public ComponentTypeHandle<WETextDataMesh> m_dataMeshHdl;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            [ReadOnly] public ComponentLookup<WETextDataMain> m_WeMainLkp;
            public EntityStorageInfoLookup m_entityLookup;
            [ReadOnly] public BufferLookup<WESubObject> m_SubObjectLkp;
            public BufferLookup<Game.Objects.SubObject> m_GameSubObjectLkp;
            [ReadOnly] public ComponentLookup<PrefabRef> m_PrefabRefLkp;
            [ReadOnly] public ComponentLookup<ObjectData> m_PrefabObjectDataLkp;
            [ReadOnly] public ComponentLookup<Owner> m_OwnerLkp;
            [ReadOnly] public ComponentLookup<Updated> m_UpdatedLkp;
            [ReadOnly] public ComponentLookup<Deleted> m_DeletedLkp;
            [ReadOnly] public ComponentLookup<WEChild> m_weChildLkp;
            [ReadOnly] public ComponentLookup<WEOwner> m_weOwnerLkp;
            [ReadOnly] public ComponentLookup<WETextDataTransform> m_WeTransformLkp;
            [ReadOnly] public ComponentLookup<Game.Objects.Transform> m_GameTransformLkp;
            [ReadOnly] public ComponentLookup<InterpolatedTransform> m_InterpolatedTransformLkp;
            [ReadOnly] public ComponentLookup<WEInheritedVarsCache> m_inheritedVarsCacheLkp;
            public WELayoutMatrixLookups m_layoutLookups;
            public NativeParallelHashSet<Entity>.ParallelWriter m_EnsuredNativeOwnerBuffers;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var weTextDatas = chunk.GetNativeArray(ref m_dataMainHdl);
                var weMeshDatas = chunk.GetNativeArray(ref m_dataMeshHdl);

                for (var i = 0; i < entities.Length; i++)
                {
                    var entity = entities[i];
                    var weCustomData = weTextDatas[i];
                    var weMeshData = weMeshDatas[i];

                    m_CommandBuffer.SetComponentEnabled<WEWaitingGamePropRendering>(unfilteredChunkIndex, entity, false);
                    if (weMeshData.TextType != WESimulationTextType.GameProp) continue;

                    if (!m_entityLookup.Exists(weCustomData.TargetEntity) || weCustomData.TargetEntity == Entity.Null)
                    {
                        m_CommandBuffer.AddComponent<Deleted>(unfilteredChunkIndex, entity);
                        continue;
                    }
                    var inheritedVars = m_inheritedVarsCacheLkp.TryGetComponent(entity, out var cache) ? cache : default;
                    SpawnOrUpdateGameProp(entity, ref weMeshData, unfilteredChunkIndex, m_CommandBuffer, inheritedVars);
                    m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weMeshData);
                }
            }

            private void ClearGamePropSubObjects(Entity entity, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, out DynamicBuffer<WESubObject> newBuf)
            {

                if (!m_SubObjectLkp.TryGetBuffer(entity, out newBuf))
                {
                    newBuf = cmd.AddBuffer<WESubObject>(unfilteredChunkIndex, entity);
                    return;
                }
                if (newBuf.Length == 0) return;
                for (int j = 0; j < newBuf.Length; j++)
                {
                    var sub = newBuf[j].m_SubObject;
                    if (sub != Entity.Null) cmd.AddComponent<Deleted>(unfilteredChunkIndex, sub);
                }
                newBuf = cmd.SetBuffer<WESubObject>(unfilteredChunkIndex, entity);
                newBuf.Clear();
            }

            private void SanitizeSubObjectBuffer(Entity entity, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, ref DynamicBuffer<WESubObject> existingBuf)
            {
                if (!existingBuf.IsCreated || existingBuf.Length == 0)
                    return;

                int validCount = 0;
                for (int j = 0; j < existingBuf.Length; j++)
                {
                    var sub = existingBuf[j].m_SubObject;
                    if (IsValidGamePropSub(entity, sub))
                        validCount++;
                    else if (sub != Entity.Null && m_entityLookup.Exists(sub) && !m_DeletedLkp.HasComponent(sub))
                        cmd.AddComponent<Deleted>(unfilteredChunkIndex, sub);
                }

                if (validCount == existingBuf.Length)
                    return;

                var newBuf = cmd.SetBuffer<WESubObject>(unfilteredChunkIndex, entity);
                for (int j = 0; j < existingBuf.Length; j++)
                {
                    var sub = existingBuf[j].m_SubObject;
                    if (IsValidGamePropSub(entity, sub))
                        newBuf.Add(existingBuf[j]);
                }

                existingBuf = newBuf;
            }

            private Matrix4x4 GetHostLocalLayoutMatrix(Entity entity, in WETextDataMain main, in WETextDataMesh weMeshData, in WETextDataTransform weTransform)
            {
                if (WELayoutHostLocalMatrix.TryComputeHostLocalMatrix(in m_layoutLookups, main.TargetEntity, entity, out var hostLocal))
                    return hostLocal;

                var effectiveOffset = WELayoutEffectiveOffset.Get(
                    entity,
                    in weMeshData,
                    in weTransform,
                    m_layoutLookups.SubObject,
                    m_layoutLookups.PrefabRef,
                    m_layoutLookups.ObjGeom,
                    m_layoutLookups.EntityLookup);
                return Matrix4x4.TRS(effectiveOffset, weTransform.offsetRotation, Vector3.one);
            }

            private void LayoutLocalToWorld(Entity geometryEntity, Matrix4x4 hostLocalLayout, float3 extraLocal, out float3 worldPos, out quaternion worldRot)
            {
                var instanceHostLocal = WEGeometryTransformUtils.MultiplyAffine(
                    hostLocalLayout,
                    Matrix4x4.TRS(extraLocal, Quaternion.identity, Vector3.one));
                var worldMatrix = WEGeometryTransformUtils.ResolveDrawMatrix(
                    geometryEntity,
                    instanceHostLocal,
                    m_GameTransformLkp,
                    m_InterpolatedTransformLkp,
                    m_entityLookup);
                WEGeometryTransformUtils.DecomposePositionRotation(worldMatrix, out worldPos, out worldRot);
            }

            private bool IsValidGamePropSub(Entity textNode, Entity sub)
            {
                if (sub == Entity.Null || !m_entityLookup.Exists(sub) || m_DeletedLkp.HasComponent(sub))
                    return false;
                // Lookup-based validation (job has no EntityManager)
                return m_weChildLkp.HasComponent(sub)
                       && m_weOwnerLkp.HasComponent(sub)
                       && m_weOwnerLkp[sub].m_weOwnerEntity == textNode;
            }

            private void SpawnOrUpdateGameProp(Entity entity, ref WETextDataMesh weMeshData, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, WEInheritedVarsCache inheritedVars)
            {
                var gameIndex = Instance.m_templateManager.WEGamePropIndex;
                if (gameIndex == null) return;

                var currentPrefabName = weMeshData.ValueData.EffectiveValue.ToString();
                gameIndex.TryGetValue(currentPrefabName, out var prefabEntity);
                var hasValidPrefab = !string.IsNullOrEmpty(currentPrefabName) && prefabEntity != Entity.Null;

                // Get geometry/text-node transform
                m_WeMainLkp.TryGetComponent(entity, out var main);
                var nativeOwnerEntity = main.TargetEntity;
                var canUseNativeOwner = nativeOwnerEntity != Entity.Null && m_entityLookup.Exists(nativeOwnerEntity);
                var hasNativeOwnerBuffer = canUseNativeOwner && m_GameSubObjectLkp.HasBuffer(nativeOwnerEntity);
                var hasGeom = main.TargetEntity != Entity.Null && m_entityLookup.Exists(main.TargetEntity);
                m_WeTransformLkp.TryGetComponent(entity, out var weTransform);

                // Read existing sub-objects (prune stale entries before reposition)
                m_SubObjectLkp.TryGetBuffer(entity, out var existingBuf);
                SanitizeSubObjectBuffer(entity, unfilteredChunkIndex, cmd, ref existingBuf);
                int existingCount = existingBuf.IsCreated ? existingBuf.Length : 0;

                // Block GameProp on Moveable Objects (InterpolatedTransform geometry)
                if (m_InterpolatedTransformLkp.HasComponent(main.TargetEntity))
                {
                    ClearGamePropSubObjects(entity, unfilteredChunkIndex, cmd, out _);
                    return;
                }

                if (!hasValidPrefab)
                {
                    ClearGamePropSubObjects(entity, unfilteredChunkIndex, cmd, out _);
                    return;
                }

                if (!m_PrefabObjectDataLkp.TryGetComponent(prefabEntity, out var prefabObjectData) || !prefabObjectData.m_Archetype.Valid)
                {
                    ClearGamePropSubObjects(entity, unfilteredChunkIndex, cmd, out _);
                    return;
                }

                if (canUseNativeOwner && !hasNativeOwnerBuffer)
                {
                    if (m_EnsuredNativeOwnerBuffers.Add(nativeOwnerEntity))
                    {
                        cmd.AddBuffer<Game.Objects.SubObject>(unfilteredChunkIndex, nativeOwnerEntity);
                    }
                    hasNativeOwnerBuffer = true;
                }

                // Check if all existing sub-objects use the correct prefab
                bool allSamePrefab = existingCount > 0;
                for (int j = 0; allSamePrefab && j < existingCount; j++)
                {
                    var sub = existingBuf[j].m_SubObject;
                    if (!IsValidGamePropSub(entity, sub)
                        || !m_PrefabRefLkp.TryGetComponent(sub, out var subPrefabRef)
                        || subPrefabRef.m_Prefab != prefabEntity
                        || (hasNativeOwnerBuffer && (!m_OwnerLkp.TryGetComponent(sub, out var subOwner) || subOwner.m_Owner != nativeOwnerEntity)))
                    {
                        allSamePrefab = false;
                        break;
                    }
                }

                // Compute instancing layout
                var instCount = weTransform.InstanceCountFn.EffectiveValue;
                uint targetSize = instCount < 0
                    ? (uint)math.clamp(weTransform.ArrayInstancing.x * weTransform.ArrayInstancing.y * weTransform.ArrayInstancing.z, 1, 256)
                    : (uint)math.min(256, (uint)instCount);

                if (existingCount == (int)targetSize && targetSize == 0) return; // No instances before or after, skip

                var spacingOffsets = weTransform.SpacingByAxisOrder;
                var instancingCount = (uint3)math.min(weTransform.InstanceCountByAxisOrder,
                    math.ceil(targetSize / new float3(1,
                        weTransform.InstanceCountByAxisOrder[0],
                        weTransform.InstanceCountByAxisOrder[0] * weTransform.InstanceCountByAxisOrder[1])));
                var totalArea = (weTransform.ArrayInstancing - 1) * weTransform.arrayInstancingGapMeters.EffectiveValue;
                var effectivePivot = weTransform.PivotAsFloat3 - (math.sign(totalArea.xyz) / 2) - .5f;
                var pivotOffset = effectivePivot * math.abs(totalArea);
                var alignmentByAxisOrder = weTransform.AlignmentByAxisOrder;

                var hostLocalLayout = GetHostLocalLayoutMatrix(entity, main, weMeshData, weTransform);
                var geometryEntity = main.TargetEntity;

                if (!allSamePrefab)
                {
                    // Prefab changed — clear all, then spawn fresh
                    ClearGamePropSubObjects(entity, unfilteredChunkIndex, cmd, out _);
                    SpawnAllInstances(entity, nativeOwnerEntity, hasNativeOwnerBuffer, prefabEntity, prefabObjectData, (int)targetSize, instancingCount, weTransform.InstanceCountByAxisOrder, spacingOffsets, pivotOffset, alignmentByAxisOrder, geometryEntity, hostLocalLayout, hasGeom, unfilteredChunkIndex, cmd, inheritedVars);
                    return;
                }

                if (existingCount == (int)targetSize)
                {
                    // Count matches, prefab matches — reposition only
                    RepositionInstances(entity, existingBuf, existingCount, instancingCount, weTransform.InstanceCountByAxisOrder, spacingOffsets, pivotOffset, alignmentByAxisOrder, geometryEntity, hostLocalLayout, hasGeom, unfilteredChunkIndex, cmd);
                    return;
                }

                if (existingCount > (int)targetSize)
                {
                    // Too many — delete excess, shrink buffer, reposition remaining
                    for (int j = (int)targetSize; j < existingCount; j++)
                    {
                        var sub = existingBuf[j].m_SubObject;
                        if (sub != Entity.Null && m_entityLookup.Exists(sub) && !m_DeletedLkp.HasComponent(sub))
                            cmd.AddComponent<Deleted>(unfilteredChunkIndex, sub);
                    }
                    var newBuf = cmd.SetBuffer<WESubObject>(unfilteredChunkIndex, entity);
                    for (int j = 0; j < (int)targetSize; j++) newBuf.Add(existingBuf[j]);
                    RepositionInstances(entity, newBuf, (int)targetSize, instancingCount, weTransform.InstanceCountByAxisOrder, spacingOffsets, pivotOffset, alignmentByAxisOrder, geometryEntity, hostLocalLayout, hasGeom, unfilteredChunkIndex, cmd);
                    return;
                }

                // existingCount < targetSize — spawn delta at correct grid positions, reposition existing
                RepositionInstances(entity, existingBuf, existingCount, instancingCount, weTransform.InstanceCountByAxisOrder, spacingOffsets, pivotOffset, alignmentByAxisOrder, geometryEntity, hostLocalLayout, hasGeom, unfilteredChunkIndex, cmd);
                SpawnAllInstances(entity, nativeOwnerEntity, hasNativeOwnerBuffer, prefabEntity, prefabObjectData, (int)targetSize, instancingCount, weTransform.InstanceCountByAxisOrder, spacingOffsets, pivotOffset, alignmentByAxisOrder, geometryEntity, hostLocalLayout, hasGeom, unfilteredChunkIndex, cmd, inheritedVars, existingCount);
            }

            private void SpawnAllInstances(Entity entity, Entity nativeOwnerEntity, bool hasNativeOwnerBuffer, Entity prefabEntity, ObjectData prefabObjectData, int targetSize,
                uint3 instancingCount, int3 originalCount,
                float3[] spacingOffsets, float3 pivotOffset,
                (WEPlacementAlignment m, WEPlacementAlignment n, WEPlacementAlignment o) alignmentByAxisOrder,
                Entity geometryEntity, Matrix4x4 hostLocalLayout, bool hasGeom,
                int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, WEInheritedVarsCache inheritedVarsCache, int startIndex = 0)
            {
                if (!hasGeom) return;
                if (spacingOffsets != null)
                {
                    int spawned = 0;
                    for (int o = 0; o < instancingCount.z && spawned < targetSize; o++)
                    {
                        var spacingO = spacingOffsets[2];
                        WETemplateManager.GetSpacingAndOffset(instancingCount.z, originalCount.z, alignmentByAxisOrder.o, ref spacingO, out var offsetO);
                        for (int n = 0; n < instancingCount.y && spawned < targetSize; n++)
                        {
                            var spacingN = spacingOffsets[1];
                            WETemplateManager.GetSpacingAndOffset(instancingCount.y, originalCount.y, alignmentByAxisOrder.n, ref spacingN, out var offsetN);
                            for (int m2 = 0; m2 < instancingCount.x && spawned < targetSize; m2++, spawned++)
                            {
                                if (spawned < startIndex) continue;
                                var spacingM = spacingOffsets[0];
                                WETemplateManager.GetSpacingAndOffset(instancingCount.x, originalCount.x, alignmentByAxisOrder.m, ref spacingM, out var offsetM);
                                var extraLocal = pivotOffset + offsetM + offsetN + offsetO + (m2 * spacingM) + (n * spacingN) + (o * spacingO);
                                LayoutLocalToWorld(geometryEntity, hostLocalLayout, extraLocal, out var worldPos, out var worldRot);
                                SpawnPropInstance(entity, nativeOwnerEntity, hasNativeOwnerBuffer, prefabEntity, prefabObjectData, worldPos, worldRot, unfilteredChunkIndex, cmd, inheritedVarsCache);
                            }
                        }
                    }
                }
                else
                {
                    LayoutLocalToWorld(geometryEntity, hostLocalLayout, float3.zero, out var pos, out var rot);
                    for (int idx = startIndex; idx < targetSize; idx++)
                        SpawnPropInstance(entity, nativeOwnerEntity, hasNativeOwnerBuffer, prefabEntity, prefabObjectData, pos, rot, unfilteredChunkIndex, cmd, inheritedVarsCache);
                }
            }

            private void RepositionInstances(Entity textNode, DynamicBuffer<WESubObject> existingBuf, int count, uint3 instancingCount,
                int3 originalInstancingCount, float3[] spacingOffsets, float3 pivotOffset,
                (WEPlacementAlignment m, WEPlacementAlignment n, WEPlacementAlignment o) alignmentByAxisOrder,
                Entity geometryEntity, Matrix4x4 hostLocalLayout, bool hasGeom,
                int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd)
            {
                if (count == 0 || !hasGeom) return;
                if (spacingOffsets != null)
                {
                    int idx = 0;
                    for (int o = 0; o < instancingCount.z && idx < count; o++)
                    {
                        var spacingO = spacingOffsets[2];
                        WETemplateManager.GetSpacingAndOffset(instancingCount.z, originalInstancingCount.z, alignmentByAxisOrder.o, ref spacingO, out var offsetO);
                        for (int n = 0; n < instancingCount.y && idx < count; n++)
                        {
                            var spacingN = spacingOffsets[1];
                            WETemplateManager.GetSpacingAndOffset(instancingCount.y, originalInstancingCount.y, alignmentByAxisOrder.n, ref spacingN, out var offsetN);
                            for (int m2 = 0; m2 < instancingCount.x && idx < count; m2++, idx++)
                            {
                                var sub = existingBuf[idx].m_SubObject;
                                if (!IsValidGamePropSub(textNode, sub)) continue;
                                var spacingM = spacingOffsets[0];
                                WETemplateManager.GetSpacingAndOffset(instancingCount.x, originalInstancingCount.x, alignmentByAxisOrder.m, ref spacingM, out var offsetM);
                                var extraLocal = pivotOffset + offsetM + offsetN + offsetO + (m2 * spacingM) + (n * spacingN) + (o * spacingO);
                                LayoutLocalToWorld(geometryEntity, hostLocalLayout, extraLocal, out var worldPos, out var worldRot);
                                SetInstanceTransform(sub, worldPos, worldRot, unfilteredChunkIndex, cmd);
                            }
                        }
                    }
                }
                else
                {
                    LayoutLocalToWorld(geometryEntity, hostLocalLayout, float3.zero, out var worldPos, out var worldRot);
                    for (int j = 0; j < count; j++)
                    {
                        var sub = existingBuf[j].m_SubObject;
                        if (!IsValidGamePropSub(textNode, sub)) continue;
                        SetInstanceTransform(sub, worldPos, worldRot, unfilteredChunkIndex, cmd);
                    }
                }
            }

            private void SetInstanceTransform(Entity spawnedEntity, float3 worldPos, quaternion worldRot, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd)
            {
                cmd.SetComponent(unfilteredChunkIndex, spawnedEntity, new Game.Objects.Transform(worldPos, worldRot));
                if (!m_UpdatedLkp.HasComponent(spawnedEntity))
                {
                    cmd.AddComponent<Updated>(unfilteredChunkIndex, spawnedEntity);
                }
            }

            private void SpawnPropInstance(Entity textNode, Entity nativeOwnerEntity, bool hasNativeOwnerBuffer, Entity prefabEntity, ObjectData prefabObjectData, float3 worldPos, quaternion worldRot, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, WEInheritedVarsCache inheritedVarsCache)
            {
                var spawnedEntity = cmd.CreateEntity(unfilteredChunkIndex, prefabObjectData.m_Archetype);
                cmd.SetComponent(unfilteredChunkIndex, spawnedEntity, new PrefabRef(prefabEntity));
                cmd.SetComponent(unfilteredChunkIndex, spawnedEntity, new Game.Objects.Transform(worldPos, worldRot));
                if (hasNativeOwnerBuffer)
                {
                    cmd.AddComponent(unfilteredChunkIndex, spawnedEntity, new Owner(nativeOwnerEntity));
                }
                cmd.AddComponent<Secondary>(unfilteredChunkIndex, spawnedEntity);
                cmd.AddComponent(unfilteredChunkIndex, spawnedEntity, new WEOwner { m_weOwnerEntity = textNode });
                cmd.AddComponent<WEChild>(unfilteredChunkIndex, spawnedEntity);
                cmd.AddComponent(unfilteredChunkIndex, spawnedEntity, inheritedVarsCache);
                cmd.AppendToBuffer(unfilteredChunkIndex, textNode, new WESubObject { m_SubObject = spawnedEntity });
            }
        }
    }
}
