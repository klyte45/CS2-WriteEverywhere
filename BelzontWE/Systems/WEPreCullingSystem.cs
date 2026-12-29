using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Utils;
using Colossal.Entities;
using Colossal.Mathematics;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Game.SceneFlow;
using Game.Tools;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using SubObject = Game.Objects.SubObject;

namespace BelzontWE
{
    public partial class WEPreCullingSystem : SystemBase
    {
        private CameraUpdateSystem m_CameraUpdateSystem;
        private RenderingSystem m_RenderingSystem;
        internal NativeArray<WERenderData> m_availToDraw;
        private WEWorldPickerController m_pickerController;
        private PreCullingSystem m_preCullingSystem;
        private WEWorldPickerTool m_pickerTool;



        private bool ready;
        private bool m_cullingListsSynced;
        private EntityQuery m_weDrawingHostsQuery;

        internal struct WERenderData
        {
            public Entity textDataEntity;
            public Entity geometryEntity;
            public Matrix4x4 transformMatrix;
            public byte lastLod;
        }

        internal struct HostCullSnapshot
        {
            public float3 Position;
            public quaternion Rotation;

            public static HostCullSnapshot FromTransform(in Game.Objects.Transform transform)
            {
                return new HostCullSnapshot { Position = transform.m_Position, Rotation = transform.m_Rotation };
            }

            public bool ApproximatelyEquals(in HostCullSnapshot other)
            {
                if (math.distancesq(Position, other.Position) > 1e-8f) return false;
                return math.abs(math.dot(Rotation.value, other.Rotation.value)) > 0.99999f;
            }
        }

        private struct HostCullSnapshotEntry
        {
            public Entity Entity;
            public HostCullSnapshot Snapshot;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_CameraUpdateSystem = World.GetExistingSystemManaged<CameraUpdateSystem>();
            m_RenderingSystem = World.GetExistingSystemManaged<RenderingSystem>();
            m_pickerTool = World.GetOrCreateSystemManaged<WEWorldPickerTool>();
            m_pickerController = World.GetOrCreateSystemManaged<WEWorldPickerController>();
            m_preCullingSystem = World.GetOrCreateSystemManaged<PreCullingSystem>();
            m_hostCullSnapshots = new NativeParallelHashMap<Entity, HostCullSnapshot>(1024, Allocator.Persistent);
            m_weDrawingHostsQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[] { ComponentType.ReadWrite<WEDrawing>() },
                None = new[] { ComponentType.ReadOnly<Deleted>() },
            });
            ready = true;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (m_availToDraw.IsCreated)
            {
                m_availToDraw.Dispose();
            }

            if (m_hostCullSnapshots.IsCreated)
            {
                m_hostCullSnapshots.Dispose();
            }

            if (m_hostSnapshotUpdates.IsCreated)
            {
                m_hostSnapshotUpdates.Dispose();
            }

            m_newItemsRender.Dispose();
            m_keptFromPrevRender.Dispose();
        }

        private readonly NativeQueue<WERenderData> m_newItemsRender = new(Allocator.Persistent);
        private readonly NativeQueue<WERenderData> m_keptFromPrevRender = new(Allocator.Persistent);
        private readonly NativeQueue<HostCullSnapshotEntry> m_hostSnapshotUpdates = new(Allocator.Persistent);
        private NativeParallelHashSet<Entity> m_unmodifiedEntities = new(1024, Allocator.Persistent);
        private NativeParallelHashSet<Entity> m_geometriesCopyFromPrev = new(1024, Allocator.Persistent);
        private readonly NativeParallelHashSet<Entity> m_geomEntitiesLastFrame = new(1024, Allocator.Persistent);
        private NativeParallelHashMap<Entity, HostCullSnapshot> m_hostCullSnapshots;

        private void ClearAvailToDraw()
        {
            if (m_availToDraw.IsCreated)
                m_availToDraw.Dispose();
            m_availToDraw = default;
        }

        protected override void OnStartRunning()
        {
            base.OnStartRunning();
            m_cullingListsSynced = false;
            ClearAvailToDraw();
        }

        protected override void OnUpdate()
        {
            if (!ready || WriteEverywhereCS2Mod.WeData.TempDisableRendering || GameManager.instance.isGameLoading)
            {
                m_cullingListsSynced = false;
                ClearAvailToDraw();
                return;
            }

            float4 m_LodParameters = 1f;
            float3 m_CameraPosition = 0f;
            float3 m_CameraDirection = 0f;
            var unityFrameCount = UnityEngine.Time.frameCount;

            if (m_CameraUpdateSystem.TryGetLODParameters(out LODParameters LodParametersStr))
            {
                IGameCameraController activeCameraController = m_CameraUpdateSystem.activeCameraController;
                m_LodParameters = RenderingUtils.CalculateLodParameters(GetLevelOfDetail(m_RenderingSystem.frameLod, activeCameraController), LodParametersStr);
                m_CameraPosition = LodParametersStr.cameraPosition;
                m_CameraDirection = m_CameraUpdateSystem.activeViewer.forward;
            }

            NativeList<PreCullingData> cullingData;
            JobHandle cullingDeps;
            if (m_cullingListsSynced)
            {
                //to use update in the future
                cullingData = m_preCullingSystem.GetCullingData(true, out cullingDeps);
            }
            else
            {
                cullingData = m_preCullingSystem.GetCullingData(true, out cullingDeps);
                if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Forcing complete culling data: {cullingData.Length} Length");
            }

            var pickerSnapshot = new WERenderPickerSnapshot
            {
                pickerEnabled = m_pickerTool.Enabled,
                pickerSelected = m_pickerTool.IsSelected,
                currentSubEntity = m_pickerController.CurrentSubEntity.Value,
                currentEntity = m_pickerController.CurrentEntity.Value,
                cameraLocked = m_pickerController.CameraLocked.Value,
                validEditingItem = m_pickerController.IsValidEditingItem(),
                showProjectionCube = m_pickerController.ShowProjectionCube.Value,
            };
            var syncCommandBuffer = new EntityCommandBuffer(Allocator.Persistent);
            var drawCommandBuffer = new EntityCommandBuffer(Allocator.Persistent);
            m_newItemsRender.Clear();
            m_keptFromPrevRender.Clear();
            m_hostSnapshotUpdates.Clear();
            m_unmodifiedEntities.Clear();
            m_geometriesCopyFromPrev.Clear();

            m_geomEntitiesLastFrame.Clear();
            if (m_availToDraw.IsCreated)
            {
                for (var i = 0; i < m_availToDraw.Length; i++)
                {
                    m_geomEntitiesLastFrame.Add(m_availToDraw[i].geometryEntity);
                }
            }
            // Parallel writers can't grow the sets; both only receive hosts from m_geomEntitiesLastFrame.
            if (m_unmodifiedEntities.Capacity < m_geomEntitiesLastFrame.Capacity)
            {
                m_unmodifiedEntities.Capacity = m_geomEntitiesLastFrame.Capacity;
                m_geometriesCopyFromPrev.Capacity = m_geomEntitiesLastFrame.Capacity;
            }

            var jobDeps = JobHandle.CombineDependencies(cullingDeps, Dependency);

            if (!cullingData.IsEmpty)
            {
                var drawingLookupRw = GetComponentLookup<WEDrawing>(false);
                drawingLookupRw.Update(this);

                var drawingSyncJob = new WEWEDrawingSyncJob
                {
                    m_CullingActions = cullingData,
                    m_WEDrawingLookup = drawingLookupRw,
                    m_CommandBuffer = syncCommandBuffer.AsParallelWriter(),
                    m_meshesLkp = GetBufferLookup<MeshBatch>(true),
                    m_subObjectsLkp = GetBufferLookup<SubObject>(true),
                    m_dependentsLkp = GetBufferLookup<WEDependantRendering>(true),
                    m_weTemplateForPrefabLookup = GetComponentLookup<WETemplateForPrefab>(true),
                    m_weSubRefLookup = GetBufferLookup<WESubTextRef>(true),
                    m_CullInfoLkp = GetComponentLookup<CullingInfo>(true),
                    m_entityLookup = GetEntityStorageInfoLookup(),
                    m_DeletedLkp = GetComponentLookup<Deleted>(true),
                };
                drawingSyncJob.Schedule(cullingData.Length, 64, jobDeps).Complete();
                if (!m_cullingListsSynced)
                {
                    m_cullingListsSynced = true;
                }
            }

            syncCommandBuffer.Playback(EntityManager);
            syncCommandBuffer.Dispose();

            if (!m_weDrawingHostsQuery.IsEmpty)
            {
                var drawJob = new WEDrawTreeJob
                {
                    m_WEDrawingLookup = GetComponentLookup<WEDrawing>(true),
                    m_CommandBuffer = drawCommandBuffer.AsParallelWriter(),
                    m_EntityType = GetEntityTypeHandle(),
                    m_transform = GetComponentLookup<Game.Objects.Transform>(true),
                    m_weMainLookup = GetComponentLookup<WETextDataMain>(true),
                    m_weMeshLookup = GetComponentLookup<WETextDataMesh>(true),
                    m_weMaterialLookup = GetComponentLookup<WETextDataMaterial>(true),
                    m_weTemplateUpdaterLookup = GetBufferLookup<WETemplateUpdater>(true),
                    m_weTemplateForPrefabLookup = GetComponentLookup<WETemplateForPrefab>(true),
                    m_LodParameters = m_LodParameters,
                    m_CameraPosition = m_CameraPosition,
                    m_CameraDirection = m_CameraDirection,
                    m_newItemsRender = m_newItemsRender.AsParallelWriter(),
                    m_unmodifiedEntities = m_unmodifiedEntities.AsParallelWriter(),
                    m_geometriesCopyFromPrev = m_geometriesCopyFromPrev.AsParallelWriter(),
                    m_geomEntitiesLastFrame = m_geomEntitiesLastFrame.AsReadOnly(),
                    isAtWeEditor = m_pickerTool.IsSelected,
                    m_weSubRefLookup = GetBufferLookup<WESubTextRef>(true),
                    m_weVariablesLookup = GetBufferLookup<WETextDataVariable>(true),
                    m_weTransformLookup = GetComponentLookup<WETextDataTransform>(true),
                    m_weWaitingRenderingLookup = GetComponentLookup<WEWaitingRendering>(true),
                    m_weDirtyFormulae = GetComponentLookup<WETextDataDirtyFormulae>(false),
                    m_weFormulaeFrozen = GetComponentLookup<WEFormulaeFrozen>(true),
                    m_weUpdateGroupLookup = GetBufferLookup<WEUpdateGroup>(true),
                    m_ownerLkp = GetComponentLookup<Game.Common.Owner>(true),
                    m_weSubObjectsLkp = GetBufferLookup<WESubObject>(true),
                    m_weInheritedVarsCacheLkp = GetComponentLookup<WEInheritedVarsCache>(false),
                    unityFrameCount = unityFrameCount,
                    minLodUpdateSetting = Mathf.CeilToInt(WEModData.InstanceWE.RequiredLodForFormulaesUpdateClamped),
                    indexStartString = indexStartString,
                    counterStartString = counterStartString,
                    m_CullInfoLkp = GetComponentLookup<CullingInfo>(true),
                    m_objGeomLkp = GetComponentLookup<ObjectGeometryData>(true),
                    m_PrefabRefLkp = GetComponentLookup<PrefabRef>(true),
                    m_tempLookup = GetComponentLookup<Temp>(true),
                    m_entityLookup = GetEntityStorageInfoLookup(),
                    m_DeletedLkp = GetComponentLookup<Deleted>(true),
                    m_hostCullSnapshots = m_hostCullSnapshots.AsReadOnly(),
                    m_hostSnapshotUpdates = m_hostSnapshotUpdates.AsParallelWriter(),
                    isDebugEnabled = BasicIMod.DebugMode,
                    renderingDivider = WriteEverywhereCS2Mod.WeData.RenderingDividerValue,
                    lightiningMultiplier = WriteEverywhereCS2Mod.WeData.LightDistanceMultiplierValue,
                    m_drawingHandle = GetComponentTypeHandle<WEDrawing>(),
                    framesUntilUpdate = WriteEverywhereCS2Mod.WeData.FramesUntilUpdateValue,
                    m_picker = pickerSnapshot
                };
                drawJob.ScheduleParallel(m_weDrawingHostsQuery, jobDeps).Complete();
            }

            while (m_hostSnapshotUpdates.TryDequeue(out var snapshotEntry))
            {
                m_hostCullSnapshots[snapshotEntry.Entity] = snapshotEntry.Snapshot;
            }

            drawCommandBuffer.Playback(EntityManager);
            drawCommandBuffer.Dispose();

            // First job: Filter unmodified entities (only if there are items to filter)
            if (m_availToDraw.IsCreated && m_availToDraw.Length > 0)
            {
                var filterMeshLookup = GetComponentLookup<WETextDataMesh>(true);
                var filterMainLookup = GetComponentLookup<WETextDataMain>(true);
                var filterDeletedLookup = GetComponentLookup<Deleted>(true);
                var filterEntityLookup = GetEntityStorageInfoLookup();
                filterMeshLookup.Update(this);
                filterMainLookup.Update(this);
                filterDeletedLookup.Update(this);
                filterEntityLookup.Update(this);

                var filterJob = new WERenderFilterUnmodifiedEntitiesJob
                {
                    m_availToDraw = m_availToDraw,
                    m_unmodifiedEntities = m_unmodifiedEntities.AsReadOnly(),
                    m_geometriesCopyFromPrev = m_geometriesCopyFromPrev.AsReadOnly(),
                    m_keptFromPrevRender = m_keptFromPrevRender.AsParallelWriter(),
                    m_meshLookup = filterMeshLookup,
                    m_mainLookup = filterMainLookup,
                    m_deletedLookup = filterDeletedLookup,
                    m_entityLookup = filterEntityLookup,
                    m_picker = pickerSnapshot,
                };
                filterJob.Schedule(m_availToDraw.Length, 64, Dependency).Complete();
            }

            var previousAvailToDraw = m_availToDraw;
            m_availToDraw = default;

            var layoutsKeptFromPrev = m_keptFromPrevRender.Count;
            var newGeneratedLayouts = m_newItemsRender.Count;
            var framesUntilUpdate = WriteEverywhereCS2Mod.WeData.FramesUntilUpdateValue;
            NativeArray<WERenderData> newLayoutsArray = default;
            if (newGeneratedLayouts > 0)
            {
                newLayoutsArray = m_newItemsRender.ToArray(Allocator.TempJob);
                var divisor = math.max(1, framesUntilUpdate);
                var layoutTotal = layoutsKeptFromPrev + newGeneratedLayouts;
                var perFrameBudget = (layoutTotal + divisor - 1) / divisor;
                if (newGeneratedLayouts > perFrameBudget)
                {
                    var drawingLookupDefer = GetComponentLookup<WEDrawing>(false);
                    drawingLookupDefer.Update(this);
                    var deferJob = new WEDeferExcessNewLayoutsJob
                    {
                        m_newItems = newLayoutsArray,
                        m_firstDeferredIndex = perFrameBudget,
                        m_unityFrameCount = unityFrameCount,
                        m_WEDrawingLookup = drawingLookupDefer,
                    };
                    deferJob.Schedule(newGeneratedLayouts - perFrameBudget, 64, Dependency).Complete();
                }
            }

            var keptFromPrevArray = layoutsKeptFromPrev > 0
                ? m_keptFromPrevRender.ToArray(Allocator.TempJob)
                : default;
            BuildAvailToDrawFromLayoutArrays(
                in pickerSnapshot,
                in keptFromPrevArray,
                layoutsKeptFromPrev,
                in newLayoutsArray,
                newGeneratedLayouts);

            if (keptFromPrevArray.IsCreated)
                keptFromPrevArray.Dispose();
            if (newLayoutsArray.IsCreated)
                newLayoutsArray.Dispose();
            if (previousAvailToDraw.IsCreated)
                previousAvailToDraw.Dispose();

        }

        private void BuildAvailToDrawFromLayoutArrays(
            in WERenderPickerSnapshot pickerSnapshot,
            in NativeArray<WERenderData> keptFromPrevArray,
            int layoutsKeptFromPrev,
            in NativeArray<WERenderData> newLayoutsArray,
            int newLayoutsToMerge)
        {
            var renderQueueLength = layoutsKeptFromPrev + newLayoutsToMerge;
            if (renderQueueLength == 0)
            {
                m_availToDraw = new NativeArray<WERenderData>(0, Allocator.Persistent);
                return;
            }

            var renderQueue = new NativeArray<WERenderData>(renderQueueLength, Allocator.TempJob);
            if (layoutsKeptFromPrev > 0)
                NativeArray<WERenderData>.Copy(keptFromPrevArray, 0, renderQueue, 0, layoutsKeptFromPrev);
            if (newLayoutsToMerge > 0)
                NativeArray<WERenderData>.Copy(newLayoutsArray, 0, renderQueue, layoutsKeptFromPrev, newLayoutsToMerge);

            var keepFlags = new NativeArray<byte>(renderQueueLength, Allocator.TempJob);
            var exclusiveIndices = new NativeArray<int>(renderQueueLength, Allocator.TempJob);
            var aliveCountRef = new NativeReference<int>(Allocator.TempJob);

            var availMeshLookup = GetComponentLookup<WETextDataMesh>(true);
            var availMainLookup = GetComponentLookup<WETextDataMain>(true);
            var availDeletedLookup = GetComponentLookup<Deleted>(true);
            var availEntityLookup = GetEntityStorageInfoLookup();
            availMeshLookup.Update(this);
            availMainLookup.Update(this);
            availDeletedLookup.Update(this);
            availEntityLookup.Update(this);

            var markJob = new WERenderAvailMarkJob
            {
                m_renderQueue = renderQueue,
                m_keepFlags = keepFlags,
                m_meshLookup = availMeshLookup,
                m_mainLookup = availMainLookup,
                m_deletedLookup = availDeletedLookup,
                m_entityLookup = availEntityLookup,
                m_picker = pickerSnapshot,
            };
            var prefixJob = new WERenderAvailPrefixSumJob
            {
                m_keepFlags = keepFlags,
                m_exclusiveIndices = exclusiveIndices,
                m_aliveCount = aliveCountRef,
            };

            var markHandle = markJob.Schedule(renderQueueLength, 64, Dependency);
            var prefixHandle = prefixJob.Schedule(markHandle);
            prefixHandle.Complete();

            var aliveCount = aliveCountRef.Value;
            m_availToDraw = new NativeArray<WERenderData>(aliveCount, Allocator.Persistent);
            if (aliveCount > 0)
            {
                var scatterJob = new WERenderAvailScatterJob
                {
                    m_renderQueue = renderQueue,
                    m_keepFlags = keepFlags,
                    m_exclusiveIndices = exclusiveIndices,
                    m_output = m_availToDraw,
                };
                scatterJob.Schedule(renderQueueLength, 64, prefixHandle).Complete();
            }

            aliveCountRef.Dispose();
            exclusiveIndices.Dispose();
            keepFlags.Dispose();
            renderQueue.Dispose();
        }

        private float GetLevelOfDetail(float levelOfDetail, IGameCameraController cameraController)
        {
            if (cameraController != null)
            {
                levelOfDetail *= 1f - 1f / (2f + 0.01f * cameraController.zoom);
            }
            return levelOfDetail;
        }


        private readonly FixedString32Bytes indexStartString = new($"{WEConstants.INSTANCE_IDX_KEY}{WEConstants.VARIABLE_KV_SEPARATOR}");
        private readonly FixedString32Bytes counterStartString = new($"{WEConstants.INSTANCE_COUNT_TOTAL_KEY}{WEConstants.VARIABLE_KV_SEPARATOR}");
#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WEWEDrawingSyncJob : IJobParallelFor
        {
            public NativeList<PreCullingData> m_CullingActions;
            [NativeDisableParallelForRestriction] public ComponentLookup<WEDrawing> m_WEDrawingLookup;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            [ReadOnly] public BufferLookup<MeshBatch> m_meshesLkp;
            [ReadOnly] public BufferLookup<SubObject> m_subObjectsLkp;
            public BufferLookup<WEDependantRendering> m_dependentsLkp;
            [ReadOnly] public ComponentLookup<WETemplateForPrefab> m_weTemplateForPrefabLookup;
            [ReadOnly] public BufferLookup<WESubTextRef> m_weSubRefLookup;
            [ReadOnly] public ComponentLookup<CullingInfo> m_CullInfoLkp;
            [ReadOnly] public EntityStorageInfoLookup m_entityLookup;
            [ReadOnly] public ComponentLookup<Deleted> m_DeletedLkp;

            private bool IsAlive(Entity e)
                => e != Entity.Null && m_entityLookup.Exists(e) && !m_DeletedLkp.HasComponent(e);

            public void Execute(int index)
            {
                var cullingAction = m_CullingActions[index];
                var entity = cullingAction.m_Entity;
                if (!IsAlive(entity)) return;
                if (!m_CullInfoLkp.TryGetComponent(entity, out var cullInfo)) return;
                var isDependent = (cullInfo.m_Mask & Game.Common.BoundsMask.NormalLayers) == 0 && (!m_meshesLkp.TryGetBuffer(entity, out var buff) || buff.IsEmpty);
                if (isDependent)
                {
                    if (m_dependentsLkp.HasBuffer(entity))
                    {
                        m_CommandBuffer.RemoveComponent<WEDependantRendering>(index, entity);
                    }
                    return;
                }

                if (!m_dependentsLkp.HasBuffer(entity))
                {
                    CatalogSubObjects(index, entity);
                }

                var passed = (cullingAction.m_Flags & PreCullingFlags.PassedCulling) != 0;
                SyncDrawingState(index, passed, entity);

                if (m_dependentsLkp.TryGetBuffer(entity, out var deps))
                {
                    for (int i = 0; i < deps.Length; i++)
                    {
                        SyncDrawingState(index, passed, deps[i].dependentEntity);
                    }
                }
            }

            private void CatalogSubObjects(int index, Entity entity)
            {
                if (!IsAlive(entity)) return;
                if (m_subObjectsLkp.TryGetBuffer(entity, out var subObjects) && !subObjects.IsEmpty)
                {
                    DynamicBuffer<WEDependantRendering> dependentsBuff = m_CommandBuffer.AddBuffer<WEDependantRendering>(index, entity);
                    dependentsBuff.Clear();
                    for (int i = 0; i < subObjects.Length; i++)
                    {
                        var subObj = subObjects[i].m_SubObject;
                        if (!IsAlive(subObj)) continue;
                        var shallBeDep = m_CullInfoLkp.TryGetComponent(subObj, out var cullInfo) && (cullInfo.m_Mask & Game.Common.BoundsMask.NormalLayers) == 0 && (!m_meshesLkp.TryGetBuffer(subObj, out var buffSub) || buffSub.IsEmpty);
                        if (shallBeDep)
                        {
                            dependentsBuff.Add(new WEDependantRendering { dependentEntity = subObj });
                        }
                    }
                }
            }

            private void SyncDrawingState(int index, bool passed, Entity entity)
            {
                if (!IsAlive(entity)) return;
                if (passed)
                {
                    var hasPrefabLayout = m_weTemplateForPrefabLookup.TryGetComponent(entity, out var prefabWeLayout)
                                          && prefabWeLayout.childEntity != Entity.Null;
                    var hasSubLayout = m_weSubRefLookup.TryGetBuffer(entity, out var subLayout) && subLayout.Length > 0;
                    if (!hasPrefabLayout && !hasSubLayout)
                    {
                        return;
                    }

                    if (m_WEDrawingLookup.HasComponent(entity))
                    {
                        m_WEDrawingLookup.SetComponentEnabled(entity, true);
                    }
                    else
                    {
                        m_CommandBuffer.AddComponent<WEDrawing>(index, entity);
                    }
                }
                else if (m_WEDrawingLookup.HasComponent(entity) && m_WEDrawingLookup.IsComponentEnabled(entity))
                {
                    m_WEDrawingLookup.SetComponentEnabled(entity, false);
                }
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WEDrawTreeJob : IJobChunk
        {
            public ComponentLookup<WETextDataMain> m_weMainLookup;
            public BufferLookup<WESubTextRef> m_weSubRefLookup;
            public BufferLookup<WETextDataVariable> m_weVariablesLookup;
            public BufferLookup<WETemplateUpdater> m_weTemplateUpdaterLookup;
            public ComponentLookup<WETemplateForPrefab> m_weTemplateForPrefabLookup;
            public ComponentLookup<WEWaitingRendering> m_weWaitingRenderingLookup;
            public ComponentLookup<Game.Objects.Transform> m_transform;
            public float4 m_LodParameters;
            public float3 m_CameraPosition;
            public float3 m_CameraDirection;
            public EntityTypeHandle m_EntityType;
            public NativeQueue<WERenderData>.ParallelWriter m_newItemsRender;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public bool isAtWeEditor;
            public bool isDebugEnabled;
            public float renderingDivider;
            public float lightiningMultiplier;
            public ComponentLookup<WETextDataMaterial> m_weMaterialLookup;
            public ComponentLookup<WETextDataMesh> m_weMeshLookup;
            public ComponentLookup<WETextDataTransform> m_weTransformLookup;
            public ComponentLookup<WEDrawing> m_WEDrawingLookup;
            public ComponentLookup<WETextDataDirtyFormulae> m_weDirtyFormulae;
            public ComponentLookup<WEFormulaeFrozen> m_weFormulaeFrozen;
            public BufferLookup<WEUpdateGroup> m_weUpdateGroupLookup;
            public ComponentLookup<Game.Common.Owner> m_ownerLkp;
            [ReadOnly] public ComponentLookup<CullingInfo> m_CullInfoLkp;
            public ComponentLookup<PrefabRef> m_PrefabRefLkp;
            public ComponentLookup<ObjectGeometryData> m_objGeomLkp;
            [ReadOnly] public ComponentLookup<Temp> m_tempLookup;
            [ReadOnly] public BufferLookup<WESubObject> m_weSubObjectsLkp;
            public EntityStorageInfoLookup m_entityLookup;
            [ReadOnly] public ComponentLookup<Deleted> m_DeletedLkp;
            public NativeParallelHashMap<Entity, HostCullSnapshot>.ReadOnly m_hostCullSnapshots;
            public NativeQueue<HostCullSnapshotEntry>.ParallelWriter m_hostSnapshotUpdates;
            public ComponentLookup<WEInheritedVarsCache> m_weInheritedVarsCacheLkp;
            public int unityFrameCount;
            public int minLodUpdateSetting;
            public FixedString32Bytes indexStartString;
            public FixedString32Bytes counterStartString;
            internal NativeParallelHashSet<Entity>.ParallelWriter m_unmodifiedEntities;
            internal NativeParallelHashSet<Entity>.ParallelWriter m_geometriesCopyFromPrev;
            internal NativeParallelHashSet<Entity>.ReadOnly m_geomEntitiesLastFrame;
            internal ComponentTypeHandle<WEDrawing> m_drawingHandle;
            internal int framesUntilUpdate;
            public WERenderPickerSnapshot m_picker;

            private static readonly Bounds3 whiteTextureBounds = new(new(-.5f, -.5f, 0), new(.5f, .5f, 0));
            private static readonly Bounds3 whiteCubeBounds = new(new(-.5f, -.5f, -.5f), new(.5f, .5f, .5f));

            private bool IsAlive(Entity e)
                => e != Entity.Null && m_entityLookup.Exists(e) && !m_DeletedLkp.HasComponent(e);

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var weDrawingData = chunk.GetNativeArray(ref m_drawingHandle);
                for (int i = 0; i < entities.Length; i++)
                {
                    if (!chunk.IsComponentEnabled(ref m_drawingHandle, i))
                        continue;

                    var hostEntity = entities[i];
                    var inPrevAvail = m_geomEntitiesLastFrame.Contains(hostEntity);
                    var throttleExpired = unityFrameCount - weDrawingData[i].lastFrameUpdate > framesUntilUpdate;
                    var pickerHost = m_picker.currentEntity == hostEntity;
                    var staggerNewHost = !inPrevAvail;
                    var runDrawHost = pickerHost
                                      || (inPrevAvail && throttleExpired)
                                      || staggerNewHost;
                    if (runDrawHost)
                    {
                        ProcessDrawHost(unfilteredChunkIndex, hostEntity);
                        var data = weDrawingData[i];
                        data.lastFrameUpdate = unityFrameCount;
                        weDrawingData[i] = data;
                    }
                    else if (inPrevAvail)
                    {
                        m_geometriesCopyFromPrev.Add(hostEntity);
                    }
                }
            }

            private void ProcessDrawHost(int index, Entity entity)
            {
                if (!IsAlive(entity)) return;

                var hasPrefabLayout = m_weTemplateForPrefabLookup.TryGetComponent(entity, out var prefabWeLayout)
                                      && prefabWeLayout.childEntity != Entity.Null;
                var hasSubLayout = m_weSubRefLookup.TryGetBuffer(entity, out var subLayout) && subLayout.Length > 0;
                if (!hasPrefabLayout && !hasSubLayout)
                {
                    return;
                }

                // Layout tree stays host-local (identity base). Host Transform is only used as
                // geomMatrix for LOD distance (geomMatrix * localTree). Draw/light paths apply
                // InterpolatedTransform/Transform once when sending to the renderer.
                if (!m_transform.TryGetComponent(entity, out var transform2))
                {
                    return;
                }

                var geomMatrix = Matrix4x4.TRS(transform2.m_Position, transform2.m_Rotation, Vector3.one);
                var hostSnapshot = HostCullSnapshot.FromTransform(transform2);
                var hostTransformChanged = m_hostCullSnapshots.TryGetValue(entity, out var priorHostSnapshot)
                                           && !hostSnapshot.ApproximatelyEquals(priorHostSnapshot);

                if (m_geomEntitiesLastFrame.Contains(entity)
                 && (!isAtWeEditor || entity != m_picker.currentEntity)
                 && !ShouldForceDrawTreeRecalc(entity, geomMatrix)
                 && !hostTransformChanged)
                {
                    m_unmodifiedEntities.Add(entity);
                    return;
                }

                var itemBaseMatrix = Matrix4x4.identity;
                FixedString512Bytes variables = new();
                if (m_weInheritedVarsCacheLkp.HasComponent(entity))
                    variables = m_weInheritedVarsCacheLkp[entity].vars;
                PopulateVars(entity, ref variables, out _);
                if (hasPrefabLayout && IsAlive(prefabWeLayout.childEntity))
                {
                    DrawTree(entity, prefabWeLayout.childEntity, itemBaseMatrix, geomMatrix, index, variables, 0);
                }
                if (hasSubLayout)
                {
                    for (int j = 0; j < subLayout.Length; j++)
                    {
                        var child = subLayout[j].m_weTextData;
                        if (!IsAlive(child)) continue;
                        DrawTree(entity, child, itemBaseMatrix, geomMatrix, index, variables, 0);
                    }
                }

                m_hostSnapshotUpdates.Enqueue(new HostCullSnapshotEntry { Entity = entity, Snapshot = hostSnapshot });
            }

            private bool ShouldForceDrawTreeRecalc(Entity host, Matrix4x4 geomMatrix)
            {
                if (m_weTemplateForPrefabLookup.TryGetComponent(host, out var prefabWeLayout) && prefabWeLayout.childEntity != Entity.Null)
                {
                    if (LayoutSubtreeNeedsPipelineRecalc(prefabWeLayout.childEntity, 0)) return true;
                    if (LayoutSubtreeNeedsLodDrivenRecalc(host, prefabWeLayout.childEntity, Matrix4x4.identity, geomMatrix, 0))
                        return true;
                }

                if (m_weSubRefLookup.TryGetBuffer(host, out var subLayout))
                {
                    for (int j = 0; j < subLayout.Length; j++)
                    {
                        var root = subLayout[j].m_weTextData;
                        if (LayoutSubtreeNeedsPipelineRecalc(root, 0)) return true;
                        if (LayoutSubtreeNeedsLodDrivenRecalc(host, root, Matrix4x4.identity, geomMatrix, 0))
                            return true;
                    }
                }

                return false;
            }

            private bool LayoutSubtreeNeedsPipelineRecalc(Entity nextEntity, int depth)
            {
                if (depth >= 16) return false;
                if (m_weMeshLookup.TryGetComponent(nextEntity, out var meshData) && meshData.TextType == WESimulationTextType.GameProp)
                    return true;
                if (m_weWaitingRenderingLookup.HasEnabledComponent(nextEntity)) return true;
                if (m_weDirtyFormulae.HasEnabledComponent(nextEntity)) return true;
                if (m_weTemplateForPrefabLookup.TryGetComponent(nextEntity, out var prefab) && prefab.childEntity != Entity.Null)
                {
                    if (LayoutSubtreeNeedsPipelineRecalc(prefab.childEntity, depth + 1)) return true;
                }

                if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayout))
                {
                    for (int j = 0; j < subLayout.Length; j++)
                    {
                        if (LayoutSubtreeNeedsPipelineRecalc(subLayout[j].m_weTextData, depth + 1)) return true;
                    }
                }

                if (m_weTemplateUpdaterLookup.TryGetBuffer(nextEntity, out var updaterBuff))
                {
                    for (int i = 0; i < updaterBuff.Length; i++)
                    {
                        if (updaterBuff[i].childEntity.Index >= 0 && LayoutSubtreeNeedsPipelineRecalc(updaterBuff[i].childEntity, depth + 1))
                            return true;
                    }
                }

                return false;
            }

            /// <summary>
            /// When the host would copy prior-frame draw rows, detect camera/LOD threshold crossings and
            /// incomplete template/text pipeline work that only runs inside <see cref="DrawTree"/>.
            /// </summary>
            private bool LayoutSubtreeNeedsLodDrivenRecalc(Entity geometryEntity, Entity nextEntity, Matrix4x4 prevMatrix, Matrix4x4 geomMatrix, int depth)
            {
                if (depth >= 16 || !IsAlive(nextEntity)) return false;
                if (m_weTemplateForPrefabLookup.TryGetComponent(nextEntity, out var prefabLayout) && prefabLayout.childEntity != Entity.Null)
                {
                    if (LayoutSubtreeNeedsLodDrivenRecalc(geometryEntity, prefabLayout.childEntity, prevMatrix, geomMatrix, depth + 1))
                        return true;
                }

                if (!m_weMeshLookup.TryGetComponent(nextEntity, out var mesh)) return false;
                var transform = m_weTransformLookup[nextEntity];

                switch (mesh.TextType)
                {
                    case WESimulationTextType.MatrixTransform:
                        if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayoutMt))
                        {
                            var matrix = prevMatrix * Matrix4x4.TRS(mesh.OffsetPositionFormulae.EffectiveValue, Quaternion.Euler(mesh.OffsetRotationFormulae.EffectiveValue), mesh.ScaleFormulae.EffectiveValue);
                            for (int j = 0; j < subLayoutMt.Length; j++)
                            {
                                var child = subLayoutMt[j].m_weTextData;
                                if (!IsAlive(child)) continue;
                                if (LayoutSubtreeNeedsLodDrivenRecalc(geometryEntity, child, matrix, geomMatrix, depth + 1))
                                    return true;
                            }
                        }
                        return false;
                    case WESimulationTextType.Archetype:
                        if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayoutArc))
                        {
                            prevMatrix *= Matrix4x4.TRS(new Vector3(0, 0, .001f), default, Vector3.one);
                            for (int j = 0; j < subLayoutArc.Length; j++)
                            {
                                var child = subLayoutArc[j].m_weTextData;
                                if (!IsAlive(child)) continue;
                                if (LayoutSubtreeNeedsLodDrivenRecalc(geometryEntity, child, prevMatrix, geomMatrix, depth + 1))
                                    return true;
                            }
                        }
                        return false;
                    case WESimulationTextType.Placeholder:
                        {
                            if (ProbeNodeNeedsLodDrivenRecalc(nextEntity, geomMatrix, prevMatrix, ref mesh, ref transform, whiteTextureBounds, 1f))
                                return true;
                            if (!m_weTemplateUpdaterLookup.TryGetBuffer(nextEntity, out var updaterBuff))
                                return false;
                            if (!transform.MustDraw) return false;
                            var childBaseMatrix = prevMatrix * Matrix4x4.TRS(transform.offsetPosition, transform.offsetRotation, Vector3.one);
                            for (int i = 0; i < updaterBuff.Length; i++)
                            {
                                var child = updaterBuff[i].childEntity;
                                if (child.Index < 0 || !IsAlive(child)) continue;
                                if (LayoutSubtreeNeedsLodDrivenRecalc(geometryEntity, child, childBaseMatrix, geomMatrix, depth + 1))
                                    return true;
                            }
                            return false;
                        }
                    case WESimulationTextType.WhiteCube:
                        {
                            var cubeMaterial = m_weMaterialLookup[nextEntity];
                            return ProbeNodeNeedsLodDrivenRecalc(nextEntity, geomMatrix, prevMatrix, ref mesh, ref transform, whiteCubeBounds, GetEmissiveMultiplier(ref cubeMaterial));
                        }
                    case WESimulationTextType.WhiteTexture:
                        {
                            var wtMaterial = m_weMaterialLookup[nextEntity];
                            return ProbeNodeNeedsLodDrivenRecalc(nextEntity, geomMatrix, prevMatrix, ref mesh, ref transform, whiteTextureBounds, GetEmissiveMultiplier(ref wtMaterial));
                        }
                    case WESimulationTextType.GameProp:
                        return false;
                    default:
                        {
                            var material = m_weMaterialLookup[nextEntity];
                            var lum = GetEmissiveMultiplier(ref material);
                            if (ProbeNodeNeedsLodDrivenRecalc(nextEntity, geomMatrix, prevMatrix, ref mesh, ref transform, mesh.Bounds * lum, 1f))
                                return true;
                            if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayout))
                            {
                                var itemMatrix = prevMatrix * Matrix4x4.TRS(transform.offsetPosition, transform.offsetRotation, Vector3.one);
                                for (int j = 0; j < subLayout.Length; j++)
                                {
                                    var child = subLayout[j].m_weTextData;
                                    if (!IsAlive(child)) continue;
                                    if (LayoutSubtreeNeedsLodDrivenRecalc(geometryEntity, child, itemMatrix, geomMatrix, depth + 1))
                                        return true;
                                }
                            }
                            return false;
                        }
                }
            }

            private bool ProbeNodeNeedsLodDrivenRecalc(Entity entity, Matrix4x4 geomMatrix, Matrix4x4 prevMatrix, ref WETextDataMesh mesh, ref WETextDataTransform transform, Bounds3 meshBounds, float boundsMultiplier)
            {
                var scaledBounds = meshBounds * boundsMultiplier;
                int currentLod = ProbeLod(ref mesh, ref transform, geomMatrix * prevMatrix, scaledBounds);
                if (currentLod < minLodUpdateSetting)
                    return false;

                if (mesh.LastLod < minLodUpdateSetting)
                    return true;

                if (m_weWaitingRenderingLookup.HasEnabledComponent(entity))
                    return true;
                if (m_weDirtyFormulae.HasEnabledComponent(entity))
                    return true;
                if (mesh.IsTemplateDirty())
                    return true;
                if (mesh.TextType == WESimulationTextType.Placeholder && !m_weTemplateUpdaterLookup.HasBuffer(entity))
                    return true;
                if (m_weMainLookup.TryGetComponent(entity, out var main) && main.nextUpdateFrame == 0)
                    return true;
                if (!mesh.HasBRI && mesh.TextType is WESimulationTextType.Text or WESimulationTextType.Image or WESimulationTextType.NineSlice or WESimulationTextType.Placeholder)
                    return true;

                return false;
            }

            private int ProbeLod(ref WETextDataMesh meshData, ref WETextDataTransform transformData, Matrix4x4 matrix, Bounds3 meshBounds)
            {
                var drawScale = transformData.GetEffectiveScale(meshData.TextType);
                var refBounds = new Bounds3(matrix.MultiplyPoint(meshBounds.min * drawScale), matrix.MultiplyPoint(meshBounds.max * drawScale));
                var minDist = RenderingUtils.CalculateMinDistance(refBounds, m_CameraPosition, m_CameraDirection, m_LodParameters);
                return RenderingUtils.CalculateLod(minDist * renderingDivider, m_LodParameters);
            }

            private unsafe void PopulateVars(Entity entity, ref FixedString512Bytes inheritableVars, out FixedString512Bytes localVars)
            {
                localVars = new FixedString512Bytes();
                localVars.Append(inheritableVars);
                if (m_weVariablesLookup.TryGetBuffer(entity, out var variableBuffer) && !variableBuffer.IsEmpty)
                {
                    for (int i = 0; i < variableBuffer.Length; i++)
                    {
                        var targetKey = variableBuffer[i].Key;
                        var optional = false;
                        if (targetKey[0] == '?')
                        {
                            optional = true;
                            targetKey = targetKey.Substring(1);
                        }

                        if (optional && inheritableVars.Length > 0)
                        {
                            FixedString64Bytes keyToSearch;
                            FixedString64Bytes keyToSearch2;
                            keyToSearch = new FixedString64Bytes(targetKey);
                            keyToSearch.Append(WEConstants.VARIABLE_KV_SEPARATOR);
                            if (inheritableVars.StartsWith(keyToSearch)) continue;
                            keyToSearch2 = new FixedString64Bytes(WEConstants.VARIABLE_ITEM_SEPARATOR);
                            keyToSearch2.Append(keyToSearch);
                            if (inheritableVars.Contains(keyToSearch2)) continue;
                        }

                        if (targetKey[0] != '!')
                        {
                            inheritableVars.Append(targetKey);
                            inheritableVars.Append(WEConstants.VARIABLE_KV_SEPARATOR);
                            inheritableVars.Append(variableBuffer[i].Value);
                            inheritableVars.Append(WEConstants.VARIABLE_ITEM_SEPARATOR);
                        }
                        localVars.Append(targetKey);
                        localVars.Append(WEConstants.VARIABLE_KV_SEPARATOR);
                        localVars.Append(variableBuffer[i].Value);
                        localVars.Append(WEConstants.VARIABLE_ITEM_SEPARATOR);
                    }
                }
            }

            private void CheckMesh(ref WETextDataMesh mesh, Entity nextEntity, int index)
            {
                if (!IsAlive(nextEntity)) return;
                switch (mesh.TextType)
                {
                    case WESimulationTextType.Text:
                    case WESimulationTextType.Image:
                    case WESimulationTextType.NineSlice:
                        if (mesh.IsDirty() && !m_weWaitingRenderingLookup.HasEnabledComponent(nextEntity))
                        {
                            if (!m_weWaitingRenderingLookup.HasComponent(nextEntity))
                            {
                                m_CommandBuffer.AddComponent<WEWaitingRendering>(index, nextEntity);
                            }
                            else
                            {
                                m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(index, nextEntity, true);
                            }
                        }
                        break;
                    case WESimulationTextType.Placeholder:
                        if (mesh.IsTemplateDirty() && !m_weWaitingRenderingLookup.HasEnabledComponent(nextEntity))
                        {
                            if (!m_weWaitingRenderingLookup.HasComponent(nextEntity))
                            {
                                m_CommandBuffer.AddComponent<WEWaitingRendering>(index, nextEntity);
                            }
                            else
                            {
                                m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(index, nextEntity, true);
                            }
                        }
                        return;
                }
            }

            private void DrawTree(Entity geometryEntity, Entity nextEntity, Matrix4x4 prevMatrix, Matrix4x4 geomMatrix, int unfilteredChunkIndex, in FixedString512Bytes variables, int nthCall, bool parentIsPlaceholder = false, bool inheritedFormulaeFrozen = false)
            {
                if (nthCall >= 16) return;
                if (!IsAlive(nextEntity)) return;
                if (!m_weMainLookup.HasComponent(nextEntity)) return;
                if (!m_weMeshLookup.TryGetComponent(nextEntity, out var mesh))
                {
                    // Road/tool churn can briefly drop mesh before teardown — avoid ECB delete storms on valid layout rows.
                    if (m_weMainLookup.HasComponent(nextEntity))
                        return;
                    DestroyRecursive(ref this, nextEntity, unfilteredChunkIndex);
                    return;
                }
                var transform = m_weTransformLookup[nextEntity];

                // PSL: visit-local freeze — skip formulae dirty, continue draw/recurse (never early-return for Frozen).
                // Editor bypass locked to selected sub-entity only (same as GameProp forceEditorRefresh).
                bool formulaeFrozen = inheritedFormulaeFrozen;
                if (!formulaeFrozen
                    && m_weUpdateGroupLookup.TryGetBuffer(nextEntity, out var updateGroups)
                    && updateGroups.Length > 0
                    && m_weFormulaeFrozen.HasEnabledComponent(nextEntity))
                {
                    formulaeFrozen = true;
                }
                bool editorBypass = isAtWeEditor && nextEntity == m_picker.currentSubEntity;
                bool skipFormulaeDirty = formulaeFrozen && !editorBypass && m_weMainLookup[nextEntity].nextUpdateFrame != 0;
                bool formulaeFrozenForChildren = formulaeFrozen && transform.propagateFormulaeFrozen;

                // Bootstrap dirty: add component once, then continue the walk so nested nodes are marked in the same host pass.
                if (!m_weDirtyFormulae.HasComponent(nextEntity) && !skipFormulaeDirty)
                {
                    var mutableVars = variables;
                    PopulateVars(nextEntity, ref mutableVars, out FixedString512Bytes lclVars);
                    m_CommandBuffer.AddComponent(unfilteredChunkIndex, nextEntity, new WETextDataDirtyFormulae
                    {
                        geometry = geometryEntity,
                        vars = lclVars,
                    });
                    m_CommandBuffer.SetComponentEnabled<WETextDataDirtyFormulae>(unfilteredChunkIndex, nextEntity, true);
                }
                CheckMesh(ref mesh, nextEntity, unfilteredChunkIndex);

                if (transform.useFormulaeToCheckIfDraw && !transform.MustDraw)
                {
                    var mutableVars = variables;
                    PopulateVars(nextEntity, ref mutableVars, out var lclVars);
                    if (!skipFormulaeDirty)
                        CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in lclVars, 2000, editorBypass);
                    return;
                }

                // Optimize: Make single copy for this level, reuse for all children
                var inheritableVars = variables;
                PopulateVars(nextEntity, ref inheritableVars, out var currentVars);
                switch (mesh.TextType)
                {
                    case WESimulationTextType.MatrixTransform:
                        if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayoutSc))
                        {
                            var matrix = prevMatrix * Matrix4x4.TRS(mesh.OffsetPositionFormulae.EffectiveValue, Quaternion.Euler(mesh.OffsetRotationFormulae.EffectiveValue), mesh.ScaleFormulae.EffectiveValue);
                            if (!skipFormulaeDirty)
                                CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, 2000, editorBypass);
                            for (int j = 0; j < subLayoutSc.Length; j++)
                            {
                                var child = subLayoutSc[j].m_weTextData;
                                if (!IsAlive(child)) continue;
                                DrawTree(geometryEntity, child, matrix, geomMatrix, unfilteredChunkIndex, in inheritableVars, nthCall + 1, inheritedFormulaeFrozen: formulaeFrozenForChildren);
                            }
                        }
                        break;
                    case WESimulationTextType.Archetype:
                        if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayout2))
                        {
                            prevMatrix *= Matrix4x4.TRS(new Vector3(0, 0, .001f), default, Vector3.one);
                            for (int j = 0; j < subLayout2.Length; j++)
                            {
                                var child = subLayout2[j].m_weTextData;
                                if (!IsAlive(child)) continue;
                                DrawTree(geometryEntity, child, prevMatrix, geomMatrix, unfilteredChunkIndex, in inheritableVars, nthCall + 1, inheritedFormulaeFrozen: formulaeFrozenForChildren);
                            }
                        }
                        return;
                    case WESimulationTextType.Placeholder:
                        {
                            if (!m_weTemplateUpdaterLookup.TryGetBuffer(nextEntity, out var updaterBuff))
                            {
                                if (m_weWaitingRenderingLookup.HasComponent(nextEntity))
                                {

                                    m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, nextEntity, true);
                                }
                                else
                                {
                                    m_CommandBuffer.AddComponent<WEWaitingRendering>(unfilteredChunkIndex, nextEntity);
                                }
                                return;
                            }

                            int lod = CalculateLod(nextEntity, unfilteredChunkIndex, whiteTextureBounds, ref mesh, ref transform, geomMatrix * prevMatrix, out int minLod);
                            if (!skipFormulaeDirty)
                                CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, lod, editorBypass);
                            if (isAtWeEditor
                                && (!mesh.ValueData.InitializedEffectiveText || lod >= minLod || geometryEntity == m_picker.currentEntity))
                            {
                                var scale2 = transform.GetEffectiveScale(mesh.TextType);
                                // Apply absolute Z-scale for placeholder
                                if (scale2.z < 0) scale2.z = -scale2.z;

                                // Optimize: Use already loaded mesh instead of re-looking up
                                var effectiveOffsetPosition = GetEffectiveOffsetPosition(nextEntity, mesh, transform);

                                m_newItemsRender.Enqueue(new WERenderData
                                {
                                    textDataEntity = nextEntity,
                                    geometryEntity = geometryEntity,
                                    transformMatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition + (float3)Matrix4x4.Rotate(transform.offsetRotation).MultiplyPoint(new float3(0, 0, -.001f)), transform.offsetRotation, scale2),
                                    lastLod = (byte)lod
                                });
                            }
                            if (transform.MustDraw)
                            {
                                // Optimize: Pre-calculate transform matrix outside loop
                                var childBaseMatrix = prevMatrix * Matrix4x4.TRS(transform.offsetPosition, transform.offsetRotation, Vector3.one);
                                for (int i = 0; i < updaterBuff.Length; i++)
                                {
                                    var updater = updaterBuff[i];
                                    if (updater.childEntity.Index < 0 || !IsAlive(updater.childEntity)) continue;
                                    // Optimize: Build variable string - only copy once per child that needs it
                                    var layoutVars = new FixedString512Bytes(inheritableVars);
                                    layoutVars.Append(counterStartString);
                                    layoutVars.Append(updaterBuff.Length);
                                    layoutVars.Append(WEConstants.VARIABLE_ITEM_SEPARATOR);
                                    layoutVars.Append(indexStartString);
                                    layoutVars.Append(i);
                                    layoutVars.Append(WEConstants.VARIABLE_ITEM_SEPARATOR);
                                    DrawTree(geometryEntity, updater.childEntity, childBaseMatrix, geomMatrix, unfilteredChunkIndex, in layoutVars, nthCall + 1, true, formulaeFrozenForChildren);
                                }
                            }
                        }
                        break;
                    case WESimulationTextType.WhiteCube:
                        {
                            // Apply absolute Z-scale for white cube
                            var localScale = transform.GetEffectiveScale(mesh.TextType);
                            if (localScale.z < 0) localScale.z = -localScale.z;

                            // Optimize: Cache material and main lookups
                            var cubeMaterial = m_weMaterialLookup[nextEntity];
                            var effRot = (Quaternion)transform.offsetRotation;
                            // Optimize: Calculate effectiveOffsetPosition using already loaded mesh
                            var effectiveOffsetPosition = GetEffectiveOffsetPosition(nextEntity, mesh, transform);

                            var WTmatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition, effRot, Vector3.one) * Matrix4x4.Scale(localScale.xyz);
                            var lumMultiplier = GetEmissiveMultiplier(ref cubeMaterial);
                            int lod = CalculateLod(nextEntity, unfilteredChunkIndex, whiteCubeBounds * lumMultiplier, ref mesh, ref transform, geomMatrix * WTmatrix, out int minLod);
                            if (!skipFormulaeDirty)
                                CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, lod, editorBypass);
                            if (lod >= minLod || (isAtWeEditor && geometryEntity == m_picker.currentEntity))
                            {
                                // Optimize: Reuse mesh variable instead of re-looking up
                                m_newItemsRender.Enqueue(new WERenderData
                                {
                                    textDataEntity = nextEntity,
                                    geometryEntity = geometryEntity,
                                    transformMatrix = WTmatrix,
                                    lastLod = (byte)lod
                                });
                            }

                            if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayoutWt))
                            {
                                var itemMatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition + (float3)Matrix4x4.Rotate(transform.offsetRotation).MultiplyPoint(new float3(0, 0, mesh.childrenRefersToFrontFace ? (math.abs(localScale.z) * .5f) + .001f : .001f)), transform.offsetRotation, Vector3.one);
                                for (int j = 0; j < subLayoutWt.Length; j++)
                                {
                                    var child = subLayoutWt[j].m_weTextData;
                                    if (!IsAlive(child)) continue;
                                    DrawTree(geometryEntity, child, itemMatrix, geomMatrix, unfilteredChunkIndex, in inheritableVars, nthCall + 1, inheritedFormulaeFrozen: formulaeFrozenForChildren);
                                }
                            }
                        }
                        return;
                    case WESimulationTextType.WhiteTexture:
                        {
                            // Apply absolute Z-scale for white texture
                            var localScale = transform.GetEffectiveScale(mesh.TextType);
                            if (localScale.z < 0) localScale.z = -localScale.z;

                            // Optimize: Cache material lookup and calculations
                            var textureMaterial = m_weMaterialLookup[nextEntity];
                            var isDecal = textureMaterial.CheckIsDecal(mesh);
                            var effRot = isDecal ? ((Quaternion)transform.offsetRotation) * Quaternion.Euler(new Vector3(-90, 180, 0)) : (Quaternion)transform.offsetRotation;
                            // Optimize: Use already loaded mesh instead of re-looking up
                            var effectiveOffsetPosition = GetEffectiveOffsetPosition(nextEntity, mesh, transform);

                            var wtLocalScale = isDecal
                                ? WEDecalProjection.LocalScaleMatrix(localScale.xzy, textureMaterial.RenderBackface)
                                : Matrix4x4.Scale(new float3(localScale.xy, math.sign(localScale.z)));
                            var WTmatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition, effRot, Vector3.one) * wtLocalScale;
                            var lumMultiplier = GetEmissiveMultiplier(ref textureMaterial);
                            int lod = CalculateLod(nextEntity, unfilteredChunkIndex, whiteTextureBounds * lumMultiplier, ref mesh, ref transform, geomMatrix * WTmatrix, out int minLod);
                            if (!skipFormulaeDirty)
                                CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, lod, editorBypass);
                            if (lod >= minLod || (isAtWeEditor && geometryEntity == m_picker.currentEntity))
                            {
                                // Optimize: Reuse mesh variable
                                m_newItemsRender.Enqueue(new WERenderData
                                {
                                    textDataEntity = nextEntity,
                                    geometryEntity = geometryEntity,
                                    transformMatrix = WTmatrix,
                                    lastLod = (byte)lod
                                });
                            }

                            if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayoutWt))
                            {
                                // Optimize: Cache shader check result
                                var zOffset = textureMaterial.Shader == WEShader.Decal ? .002f : .001f;
                                var itemMatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition + (float3)Matrix4x4.Rotate(transform.offsetRotation).MultiplyPoint(new float3(0, 0, zOffset)), transform.offsetRotation, Vector3.one);
                                for (int j = 0; j < subLayoutWt.Length; j++)
                                {
                                    var child = subLayoutWt[j].m_weTextData;
                                    if (!IsAlive(child)) continue;
                                    DrawTree(geometryEntity, child, itemMatrix, geomMatrix, unfilteredChunkIndex, in inheritableVars, nthCall + 1, inheritedFormulaeFrozen: formulaeFrozenForChildren);
                                }
                            }
                        }
                        return;
                    case WESimulationTextType.GameProp:
                        {
                            // Selection bypasses interval/LOD; still refresh inherited vars + draw while selected.
                            var propFormulaeRefreshed = !skipFormulaeDirty
                                && CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, 2000, editorBypass);
                            if (!skipFormulaeDirty && (editorBypass || propFormulaeRefreshed))
                            {
                                var inheritedCache = new WEInheritedVarsCache { vars = inheritableVars };
                                if (m_weInheritedVarsCacheLkp.HasComponent(nextEntity))
                                {
                                    m_CommandBuffer.SetComponent(unfilteredChunkIndex, nextEntity, inheritedCache);
                                }
                                else
                                {
                                    m_CommandBuffer.AddComponent(unfilteredChunkIndex, nextEntity, inheritedCache);
                                }
                                if (m_weSubObjectsLkp.TryGetBuffer(nextEntity, out var subObjBuf))
                                {
                                    for (int si = 0; si < subObjBuf.Length; si++)
                                    {
                                        var subObjEntity = subObjBuf[si].m_SubObject;
                                        if (!IsAlive(subObjEntity)) continue;
                                        if (m_weInheritedVarsCacheLkp.HasComponent(subObjEntity))
                                        {
                                            m_CommandBuffer.SetComponent(unfilteredChunkIndex, subObjEntity, new WEInheritedVarsCache { vars = inheritableVars });
                                        }
                                        else
                                        {
                                            m_CommandBuffer.AddComponent(unfilteredChunkIndex, subObjEntity, new WEInheritedVarsCache { vars = inheritableVars });
                                        }
                                    }
                                }
                                if (editorBypass)
                                {
                                    var effectiveOffsetPosition = GetEffectiveOffsetPosition(nextEntity, mesh, transform);
                                    m_newItemsRender.Enqueue(new WERenderData
                                    {
                                        textDataEntity = nextEntity,
                                        geometryEntity = geometryEntity,
                                        transformMatrix = prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition, transform.offsetRotation, Vector3.one),
                                        lastLod = 0
                                    });
                                }
                            }
                        }
                        break;
                    default:
                        {
                            if (m_weTemplateUpdaterLookup.HasBuffer(nextEntity))
                            {
                                if (m_weWaitingRenderingLookup.HasComponent(nextEntity))
                                {

                                    m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, nextEntity, true);
                                }
                                else
                                {
                                    m_CommandBuffer.AddComponent<WEWaitingRendering>(unfilteredChunkIndex, nextEntity);
                                }
                                return;
                            }
                            var scale = transform.GetEffectiveScale(mesh.TextType);
                            // Apply absolute Z-scale for text/image
                            if (scale.z < 0) scale.z = -scale.z;

                            var defaultMaterial = m_weMaterialLookup[nextEntity];
                            var isDecal = defaultMaterial.CheckIsDecal(mesh);
                            // Optimize: Cache frequently accessed values
                            var meshTextType = mesh.TextType;
                            var hasBRI = mesh.HasBRI;
                            if (hasBRI)
                            {
                                if (meshTextType == WESimulationTextType.Image || meshTextType == WESimulationTextType.NineSlice)
                                {
                                    var briWidth = mesh.BriWidthMetersUnscaled;
                                    if (transform.useAbsoluteSizeEditing)
                                    {
                                        scale.x /= briWidth;
                                    }
                                    if (isDecal)
                                    {
                                        scale.x /= briWidth;
                                    }
                                }
                                if (meshTextType == WESimulationTextType.Text && mesh.MaxWidthMeters.EffectiveValue > 0 && mesh.BriWidthMetersUnscaled * scale.x > mesh.MaxWidthMeters.EffectiveValue)
                                {
                                    var ratio = mesh.MaxWidthMeters.EffectiveValue / mesh.BriWidthMetersUnscaled;
                                    scale.x = ratio;
                                    if (mesh.RescaleHeightOnTextOverflow)
                                    {
                                        scale.y = ratio;
                                    }
                                }
                            }
                            // Optimize: Use already loaded mesh instead of re-looking up
                            var refPos = GetEffectiveOffsetPosition(nextEntity, mesh, transform.offsetPosition, transform.PivotAsFloat3, scale);
                            var refRot = parentIsPlaceholder ? default : transform.offsetRotation;
                            var effRot = (parentIsPlaceholder ? quaternion.identity : (Quaternion)refRot) * (isDecal ? Quaternion.Euler(new Vector3(-90, 180, 0)) : (Quaternion)quaternion.identity);
                            var localScaleMatrix = isDecal
                                ? WEDecalProjection.LocalScaleMatrix(
                                    scale.xzy * new float3(meshTextType == WESimulationTextType.Image || meshTextType == WESimulationTextType.NineSlice ? mesh.BriWidthMetersUnscaled : 1, 1, 1),
                                    defaultMaterial.RenderBackface)
                                : Matrix4x4.Scale(new float3(scale.xy, math.sign(scale.z)));
                            var matrix = prevMatrix * Matrix4x4.TRS(refPos, effRot, Vector3.one) * localScaleMatrix;
                            var zeroedBounds = (Vector3)(mesh.Bounds.min - mesh.Bounds.max) == default;
                            var invalidBri = (mesh.EffectiveText.Length >= 0 && zeroedBounds);
                            if (hasBRI || invalidBri)
                            {
                                if (!float.IsNaN(matrix.m00) && !float.IsInfinity(matrix.m00))
                                {
                                    int minLod = -1;
                                    float lumMultiplier = GetEmissiveMultiplier(ref defaultMaterial);
                                    var lodMatrix = matrix;
                                    if (meshTextType == WESimulationTextType.Text && mesh.MaxWidthMeters.EffectiveValue > 0)
                                    {
                                        var ratio = mesh.MaxWidthMeters.EffectiveValue / mesh.BriWidthMetersUnscaled;
                                        var factor = new float3(ratio > 1 ? ratio : 1, mesh.RescaleHeightOnTextOverflow && ratio < 1 ? 1 / ratio : 1, 1);

                                        lodMatrix = prevMatrix * Matrix4x4.TRS(refPos, effRot, Vector3.one) * (isDecal
                                            ? WEDecalProjection.LocalScaleMatrix(scale.xzy * factor, defaultMaterial.RenderBackface)
                                            : Matrix4x4.Scale(new float3(scale.xy, math.sign(scale.z)) * factor));
                                    }
                                    int lod = invalidBri ? 0 : CalculateLod(nextEntity, unfilteredChunkIndex, mesh.Bounds * lumMultiplier, ref mesh, ref transform, geomMatrix * lodMatrix, out minLod);
                                    if (!skipFormulaeDirty)
                                        CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, lod, editorBypass);
                                    if (lod >= minLod || (isAtWeEditor && geometryEntity == m_picker.currentEntity))
                                    {
                                        // Optimize: Reuse material and mesh variables
                                        m_newItemsRender.Enqueue(new WERenderData
                                        {
                                            textDataEntity = nextEntity,
                                            geometryEntity = geometryEntity,
                                            transformMatrix = matrix,
                                            lastLod = (byte)lod
                                        });
                                    }
                                }
                                else if (!skipFormulaeDirty)
                                {
                                    CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, 2000, editorBypass);
                                }
                            }
                            else if (!skipFormulaeDirty)
                            {
                                CheckForUpdates(geometryEntity, nextEntity, unfilteredChunkIndex, in currentVars, 2000, editorBypass);
                            }
                            if (m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayout))
                            {
                                // Optimize: Cache shader check
                                var zOffset = defaultMaterial.Shader == WEShader.Decal ? .002f : .001f;
                                var itemMatrix = prevMatrix * Matrix4x4.TRS(refPos + (float3)Matrix4x4.Rotate(refRot).MultiplyPoint(new float3(0, 0, zOffset)), refRot, Vector3.one);
                                for (int j = 0; j < subLayout.Length; j++)
                                {
                                    var child = subLayout[j].m_weTextData;
                                    if (!IsAlive(child)) continue;
                                    DrawTree(geometryEntity, child, itemMatrix, geomMatrix, unfilteredChunkIndex, in inheritableVars, nthCall + 1, inheritedFormulaeFrozen: formulaeFrozenForChildren);
                                }
                            }
                        }
                        break;
                }
            }

            private bool CheckForUpdates(Entity geometryEntity, Entity nextEntity, int unfilteredChunkIndex, in FixedString512Bytes variables, int currentLod, bool forceEditorRefresh = false)
            {
                if (!IsAlive(nextEntity)) return false;
                // Selected item in the WE editor always refreshes — bypass LOD throttle and update-interval.
                if (!forceEditorRefresh && minLodUpdateSetting > currentLod) return false;
                if (m_weDirtyFormulae.HasEnabledComponent(nextEntity)) return false;
                if (forceEditorRefresh || m_weMainLookup[nextEntity].nextUpdateFrame < unityFrameCount)
                {
                    var dirty = new WETextDataDirtyFormulae
                    {
                        geometry = geometryEntity,
                        vars = variables
                    };
                    if (m_weDirtyFormulae.HasComponent(nextEntity))
                        m_CommandBuffer.SetComponent(unfilteredChunkIndex, nextEntity, dirty);
                    else
                        m_CommandBuffer.AddComponent(unfilteredChunkIndex, nextEntity, dirty);
                    m_CommandBuffer.SetComponentEnabled<WETextDataDirtyFormulae>(unfilteredChunkIndex, nextEntity, true);
                    return true;
                }
                return false;
            }

            private float GetEmissiveMultiplier(ref WETextDataMaterial material) => math.pow(2, math.clamp(material.EmissiveIntensityEffective, 0, 10) * .25f * lightiningMultiplier);

            private readonly float3 GetEffectiveOffsetPosition(Entity currentEntity, WETextDataMesh meshData, WETextDataTransform transform)
                => WELayoutEffectiveOffset.Get(currentEntity, in meshData, in transform, m_weSubObjectsLkp, m_PrefabRefLkp, m_objGeomLkp, m_entityLookup);

            private readonly float3 GetEffectiveOffsetPosition(Entity currentEntity, WETextDataMesh meshData, float3 offsetPosition, float3 pivot, float3 scale)
                => WELayoutEffectiveOffset.Get(offsetPosition, pivot, scale, in meshData);

            private int CalculateLod(Entity textEntity, int unfilteredChunkIndex, Bounds3 meshBounds, ref WETextDataMesh meshData, ref WETextDataTransform transformData, Matrix4x4 matrix, out int minLod)
            {
                var drawScale = transformData.GetEffectiveScale(meshData.TextType);
                var refBounds = new Bounds3(matrix.MultiplyPoint(meshBounds.min * drawScale), matrix.MultiplyPoint(meshBounds.max * drawScale));
                var isDirty = meshData.LodReferenceScale != drawScale;
                var minDist = RenderingUtils.CalculateMinDistance(refBounds, m_CameraPosition, m_CameraDirection, m_LodParameters);
                if (isDirty.x || isDirty.y || isDirty.z || meshData.MinLod <= 0)
                {
                    var maxDim = meshBounds * drawScale;
                    var extentMeters = math.csum(maxDim.max - maxDim.min) * (1f / 3f);
                    meshData.MinLod = RenderingUtils.CalculateLodLimit(extentMeters);
                    meshData.LodReferenceScale = drawScale;
                    if (isDebugEnabled) m_CommandBuffer.SetComponent(unfilteredChunkIndex, textEntity, meshData);
                }
                minLod = meshData.MinLod;
                meshData.LastLod = RenderingUtils.CalculateLod(minDist * renderingDivider, m_LodParameters);
                return meshData.LastLod;
            }

            private void DestroyRecursive(ref WEDrawTreeJob job, Entity nextEntity, int unfilteredChunkIndex, Entity initialDelete = default)
            {
                if (!job.IsAlive(nextEntity)) return;
                if (nextEntity != initialDelete)
                {
                    if (initialDelete == default) initialDelete = nextEntity;
                    if (job.m_weTemplateForPrefabLookup.TryGetComponent(nextEntity, out var data)
                        && data.childEntity != Entity.Null
                        && job.IsAlive(data.childEntity))
                    {
                        DestroyRecursive(ref job, data.childEntity, unfilteredChunkIndex, initialDelete);
                    }
                    if (job.m_weTemplateUpdaterLookup.TryGetBuffer(nextEntity, out var updater))
                    {
                        for (int j = 0; j < updater.Length; j++)
                        {
                            var child = updater[j].childEntity;
                            if (job.IsAlive(child))
                                DestroyRecursive(ref job, child, unfilteredChunkIndex, initialDelete);
                        }
                    }
                    if (job.m_weSubRefLookup.TryGetBuffer(nextEntity, out var subLayout))
                    {
                        for (int j = 0; j < subLayout.Length; j++)
                        {
                            var child = subLayout[j].m_weTextData;
                            if (job.IsAlive(child))
                                DestroyRecursive(ref job, child, unfilteredChunkIndex, initialDelete);
                        }
                    }
                }
                if (job.IsAlive(nextEntity))
                    job.m_CommandBuffer.AddComponent<Deleted>(unfilteredChunkIndex, nextEntity);
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WERenderAvailMarkJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<WERenderData> m_renderQueue;
            public NativeArray<byte> m_keepFlags;
            [ReadOnly] public ComponentLookup<WETextDataMesh> m_meshLookup;
            [ReadOnly] public ComponentLookup<WETextDataMain> m_mainLookup;
            [ReadOnly] public ComponentLookup<Deleted> m_deletedLookup;
            [ReadOnly] public EntityStorageInfoLookup m_entityLookup;
            public WERenderPickerSnapshot m_picker;

            private bool IsAlive(Entity e)
                => e != Entity.Null && m_entityLookup.Exists(e) && !m_deletedLookup.HasComponent(e);

            public void Execute(int index)
            {
                m_keepFlags[index] = 0;
                var item = m_renderQueue[index];
                var textEntity = item.textDataEntity;
                if (!IsAlive(textEntity)
                    || !m_meshLookup.HasComponent(textEntity)
                    || !m_mainLookup.HasComponent(textEntity))
                    return;

                var mesh = m_meshLookup[textEntity];
                var main = m_mainLookup[textEntity];
                if (!WERenderAvailEligibility.ShouldKeep(in item, in mesh, in main, in m_picker))
                    return;

                m_keepFlags[index] = 1;
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WERenderAvailPrefixSumJob : IJob
        {
            [ReadOnly] public NativeArray<byte> m_keepFlags;
            public NativeArray<int> m_exclusiveIndices;
            public NativeReference<int> m_aliveCount;

            public void Execute()
            {
                var sum = 0;
                for (var i = 0; i < m_keepFlags.Length; i++)
                {
                    m_exclusiveIndices[i] = sum;
                    if (m_keepFlags[i] != 0)
                        sum++;
                }

                m_aliveCount.Value = sum;
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WERenderAvailScatterJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<WERenderData> m_renderQueue;
            [ReadOnly] public NativeArray<byte> m_keepFlags;
            [ReadOnly] public NativeArray<int> m_exclusiveIndices;
            [NativeDisableParallelForRestriction] public NativeArray<WERenderData> m_output;

            public void Execute(int index)
            {
                if (m_keepFlags[index] == 0)
                    return;
                m_output[m_exclusiveIndices[index]] = m_renderQueue[index];
            }
        }

        private struct WEDeferExcessNewLayoutsJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<WERenderData> m_newItems;
            public int m_firstDeferredIndex;
            public int m_unityFrameCount;
            public ComponentLookup<WEDrawing> m_WEDrawingLookup;

            public void Execute(int index)
            {
                var item = m_newItems[m_firstDeferredIndex + index];
                var geometryEntity = item.geometryEntity;
                if (!m_WEDrawingLookup.HasComponent(geometryEntity))
                    return;
                var drawing = m_WEDrawingLookup[geometryEntity];
                drawing.lastFrameUpdate = m_unityFrameCount + 1;
                m_WEDrawingLookup[geometryEntity] = drawing;
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WERenderFilterUnmodifiedEntitiesJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<WERenderData> m_availToDraw;
            [ReadOnly] public NativeParallelHashSet<Entity>.ReadOnly m_unmodifiedEntities;
            [ReadOnly] public NativeParallelHashSet<Entity>.ReadOnly m_geometriesCopyFromPrev;
            public NativeQueue<WERenderData>.ParallelWriter m_keptFromPrevRender;
            [ReadOnly] public ComponentLookup<WETextDataMesh> m_meshLookup;
            [ReadOnly] public ComponentLookup<WETextDataMain> m_mainLookup;
            [ReadOnly] public ComponentLookup<Deleted> m_deletedLookup;
            [ReadOnly] public EntityStorageInfoLookup m_entityLookup;
            public WERenderPickerSnapshot m_picker;

            private bool IsAlive(Entity e)
                => e != Entity.Null && m_entityLookup.Exists(e) && !m_deletedLookup.HasComponent(e);

            public void Execute(int index)
            {
                var item = m_availToDraw[index];
                var geometryEntity = item.geometryEntity;
                if (!m_unmodifiedEntities.Contains(geometryEntity)
                    && !m_geometriesCopyFromPrev.Contains(geometryEntity))
                    return;
                var textEntity = item.textDataEntity;
                if (!IsAlive(textEntity)
                    || !m_meshLookup.HasComponent(textEntity)
                    || !m_mainLookup.HasComponent(textEntity))
                    return;

                var mesh = m_meshLookup[textEntity];
                var main = m_mainLookup[textEntity];
                if (!WERenderAvailEligibility.ShouldKeep(in item, in mesh, in main, in m_picker))
                    return;

                m_keptFromPrevRender.Enqueue(item);
            }
        }
    }

    public struct WEDrawing : IComponentData, IEnableableComponent
    {
        /// <summary>Unity render frame (<see cref="UnityEngine.Time.frameCount"/>) when the host last ran draw-tree; not simulation frame.</summary>
        public int lastFrameUpdate;
    }
    public struct WEDependantRendering : IBufferElementData
    {
        public Entity dependentEntity;
    }
}