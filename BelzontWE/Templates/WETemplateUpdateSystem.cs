using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Utils;
using Colossal.Entities;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using System;
using System.Collections.Generic;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    /// <summary>
    /// Handles entity updates, template application, and formula recalculation.
    /// This system processes entities that need template updates and schedules
    /// parallel jobs for efficient entity processing.
    /// </summary>
    [UpdateAfter(typeof(WETemplateManager))]
    public partial class WETemplateUpdateSystem : GameSystemBase
    {
        private WETemplateManager m_manager;
        private PrefabSystem m_prefabSystem;
        private ModificationBarrier4B m_endFrameBarrier;

        // Entity queries moved from WETemplateManager
        private EntityQuery m_templateBasedEntities;
        private EntityQuery m_entitiesWaitingRendering;
        private EntityQuery m_uncheckedWePrefabLayoutQuery;
        private EntityQuery m_dirtyWePrefabLayoutQuery;
        private EntityQuery m_dirtyInstancingWeQuery;
        private EntityQuery m_entitiesToBeUpdatedInMain;
        private EntityQuery m_prefabArchetypesToBeUpdatedInMain;
        private EntityQuery m_textDataDirtyQuery;
        private readonly List<IBasicRenderInformation> m_pendingBriDispose = new();
        private readonly HashSet<IBasicRenderInformation> m_pendingBriDisposeSeen = new();
        // Job structs cannot hold managed references; set only for the duration of job.Run.
        private static List<IBasicRenderInformation> s_pendingBriDisposeForJob;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_manager = World.GetExistingSystemManaged<WETemplateManager>();
            m_prefabSystem = World.GetExistingSystemManaged<PrefabSystem>();
            m_endFrameBarrier = World.GetOrCreateSystemManaged<ModificationBarrier4B>();

            // Initialize entity queries
            m_templateBasedEntities = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WEIsPlaceholder>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WEWaitingRendering>(),
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });
            m_entitiesWaitingRendering = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WEWaitingRendering>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_uncheckedWePrefabLayoutQuery = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new[]
                    {
                        ComponentType.ReadOnly<PrefabRef>()
                    },
                    Any = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Game.Objects.Transform>(),
                        ComponentType.ReadOnly<InterpolatedTransform>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<WETemplateForPrefabEmpty>(),
                        ComponentType.ReadOnly<WETemplateForPrefabDirty>(),
                        ComponentType.ReadOnly<WETemplateForPrefab>(),
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_dirtyWePrefabLayoutQuery = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    Any = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Game.Objects.Transform>(),
                        ComponentType.ReadOnly<InterpolatedTransform>(),
                    },
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<PrefabRef>(),
                        ComponentType.ReadOnly<WETemplateForPrefabDirty>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_dirtyInstancingWeQuery = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WEIsPlaceholder>(),
                        ComponentType.ReadOnly<WETemplateDirtyInstancing>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<WEWaitingRendering>(),
                    }
                }
            });

            m_entitiesToBeUpdatedInMain = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WETextComponentValid>(),
                        ComponentType.ReadOnly<WETextDataMain>(),
                        ComponentType.ReadOnly<WETextDataMaterial>(),
                        ComponentType.ReadOnly<WETextDataMesh>(),
                        ComponentType.ReadOnly<WETextDataTransform>(),
                        ComponentType.ReadOnly<WEPlaceholderToBeProcessedInMain>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_prefabArchetypesToBeUpdatedInMain = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<PrefabRef>(),
                        ComponentType.ReadOnly<WETemplateForPrefabToRunOnMain>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<WETemplateForPrefab>(),
                    }
                }
            });

            m_textDataDirtyQuery = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadWrite<WETextDataMain>(),
                        ComponentType.ReadWrite<WETextDataMaterial>(),
                        ComponentType.ReadWrite<WETextDataTransform>(),
                        ComponentType.ReadWrite<WETextDataMesh>(),
                        ComponentType.ReadOnly<WETextDataDirtyFormulae>(),
                        ComponentType.ReadOnly<WETextComponentValid>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct WEReadFirstEntities : IJobChunk
        {
            public NativeArray<Entity> output;
            public EntityTypeHandle m_EntityType;
            public int entitiesEachChunk;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var baseIndex = entitiesEachChunk * unfilteredChunkIndex;
                for (int i = 0; i < entitiesEachChunk && i < entities.Length; i++)
                {
                    output[baseIndex + i] = entities[i];
                }
            }
        }

        protected override void OnUpdate()
        {
            if (m_manager.IsGameLoadingOrInitializing || m_manager.IsLoadingLayouts || !WriteEverywhereCS2Mod.IsInitializationComplete)
            {
                if (BasicIMod.TraceMode)
                {
                    LogUtils.DoTraceLog($"Not running WETemplateUpdateSystem: IsGameLoadingOrInitializing = {m_manager.IsGameLoadingOrInitializing}, IsLoadingLayouts = {m_manager.IsLoadingLayouts}, !IsInitializationComplete = {!WriteEverywhereCS2Mod.IsInitializationComplete}");
                }
                return;
            }

            try
            {
                if (m_manager.TemplatesDirty && m_entitiesWaitingRendering.IsEmpty)
                {
                    EntityManager.AddComponent<WEWaitingRendering>(m_templateBasedEntities);
                    EntityManager.SetComponentEnabled<WEWaitingRendering>(m_templateBasedEntities, true);
                    m_manager.ClearTemplatesDirty();
                    return;
                }

                if (m_dirtyWePrefabLayoutQuery.CalculateChunkCount() > 0)
                {
                    var keysWithTemplate = new NativeHashMap<long, Colossal.Hash128>(0, Allocator.TempJob);
                    foreach (var i in m_manager.GetPrefabTemplatesReadOnly())
                    {
                        keysWithTemplate[i.Key] = i.Value.Guid;
                    }
                    Dependency = new WEPrefabTemplateDirtyJob
                    {
                        m_EntityType = GetEntityTypeHandle(),
                        m_prefabEmptyLkp = GetComponentLookup<WETemplateForPrefabEmpty>(true),
                        m_prefabDirtyLkp = GetComponentLookup<WETemplateForPrefabDirty>(true),
                        m_prefabLayoutLkp = GetComponentLookup<WETemplateForPrefab>(true),
                        m_subRefLkp = GetBufferLookup<WESubTextRef>(true),
                        m_CommandBuffer = m_endFrameBarrier.CreateCommandBuffer().AsParallelWriter(),
                        m_indexesWithLayout = keysWithTemplate,
                        m_templateUpdaterLkp = GetBufferLookup<WETemplateUpdater>(true),
                    }.ScheduleParallel(m_dirtyWePrefabLayoutQuery, Dependency);
                    keysWithTemplate.Dispose(Dependency);
                    Dependency.Complete();
                    if (BasicIMod.TraceMode)
                    {
                        LogUtils.DoTraceLog($"Returning: dirty WE prefab layout query > 0");
                    }
                    return;
                }

                if (m_prefabArchetypesToBeUpdatedInMain.CalculateChunkCount() > 0)
                {
                    NativeArray<Entity> outputArray;
                    if (m_prefabArchetypesToBeUpdatedInMain.CalculateEntityCount() > 10_000)
                    {
                        var chunkCount = m_prefabArchetypesToBeUpdatedInMain.CalculateChunkCountWithoutFiltering();
                        var sizeEachIterationPerChunk = Math.Max(1, 10_000 / chunkCount);
                        outputArray = new NativeArray<Entity>(sizeEachIterationPerChunk * chunkCount, Allocator.Temp);
                        if (BasicIMod.TraceMode)
                        {
                            LogUtils.DoTraceLog($"Calculation: chunkCount = {chunkCount}; sizeEachIteration = {sizeEachIterationPerChunk}");
                        }
                        new WEReadFirstEntities
                        {
                            entitiesEachChunk = sizeEachIterationPerChunk,
                            m_EntityType = GetEntityTypeHandle(),
                            output = outputArray
                        }.ScheduleParallel(m_prefabArchetypesToBeUpdatedInMain, Dependency).Complete();
                    }
                    else
                    {
                        outputArray = m_prefabArchetypesToBeUpdatedInMain.ToEntityArray(Allocator.Temp);
                    }
                    UpdatePrefabArchetypes(outputArray);
                    outputArray.Dispose();
                    if (BasicIMod.TraceMode)
                    {
                        LogUtils.DoTraceLog($"Returning: prefabs to be updated > 0 ({m_prefabArchetypesToBeUpdatedInMain.CalculateChunkCount()} / {m_prefabArchetypesToBeUpdatedInMain.CalculateEntityCount()})");
                    }
                    return;
                }
                if (!m_entitiesToBeUpdatedInMain.IsEmpty)
                {
                    NativeArray<Entity> outputArray;
                    if (m_entitiesToBeUpdatedInMain.CalculateEntityCount() > 10_000)
                    {
                        var chunkCount = m_entitiesToBeUpdatedInMain.CalculateChunkCountWithoutFiltering();
                        var sizeEachIterationPerChunk = Math.Max(1, 10_000 / chunkCount);
                        outputArray = new NativeArray<Entity>(sizeEachIterationPerChunk * chunkCount, Allocator.Temp);
                        new WEReadFirstEntities
                        {
                            entitiesEachChunk = sizeEachIterationPerChunk,
                            m_EntityType = GetEntityTypeHandle(),
                            output = outputArray
                        }.ScheduleParallel(m_entitiesToBeUpdatedInMain, Dependency).Complete();
                    }
                    else
                    {
                        outputArray = m_entitiesToBeUpdatedInMain.ToEntityArray(Allocator.Temp);
                    }

                    UpdateLayouts(outputArray);
                    outputArray.Dispose();
                    if (BasicIMod.TraceMode)
                    {
                        LogUtils.DoTraceLog($"Returning: m_entitiesToBeUpdatedInMain > 0");
                    }
                    return;
                }
                if (m_uncheckedWePrefabLayoutQuery.CalculateChunkCount() > 0)
                {
                    var keysWithTemplate = new NativeHashMap<long, Colossal.Hash128>(0, Allocator.TempJob);
                    foreach (var i in m_manager.GetPrefabTemplatesReadOnly())
                    {
                        keysWithTemplate[i.Key] = i.Value.Guid;
                    }
                    Dependency = new WEPrefabTemplateFilterJob
                    {
                        m_tempLkp = GetComponentLookup<Temp>(true),
                        m_EntityType = GetEntityTypeHandle(),
                        m_prefabRefHdl = GetComponentTypeHandle<PrefabRef>(true),
                        m_prefabDataLkp = GetComponentLookup<PrefabData>(true),
                        m_CommandBuffer = m_endFrameBarrier.CreateCommandBuffer().AsParallelWriter(),
                        m_indexesWithLayout = keysWithTemplate,
                    }.ScheduleParallel(m_uncheckedWePrefabLayoutQuery, Dependency);
                    keysWithTemplate.Dispose(Dependency);
                }

                if (m_dirtyInstancingWeQuery.CalculateChunkCount() > 0)
                {
                    var chunks = m_dirtyInstancingWeQuery.ToArchetypeChunkArray(Allocator.Persistent);
                    EntityCommandBuffer cmd = m_endFrameBarrier.CreateCommandBuffer();
                    for (int h = 0; h < chunks.Length; h++)
                    {
                        var chunk = chunks[h];
                        var entities = chunk.GetNativeArray(GetEntityTypeHandle());
                        for (int i = 0; i < entities.Length; i++)
                        {
                            var e = entities[i];
                            if (!EntityManager.Exists(e) || EntityManager.HasComponent<Deleted>(e))
                                continue;

                            if (EntityManager.HasBuffer<WETemplateUpdater>(e))
                            {
                                var buff = cmd.SetBuffer<WETemplateUpdater>(e);
                                for (int j = 0; j < buff.Length; j++)
                                {
                                    var child = buff[j].childEntity;
                                    if (child != Entity.Null && EntityManager.Exists(child))
                                        cmd.DestroyEntity(child);
                                }
                                buff.Clear();
                            }

                            if (EntityManager.HasComponent<WETemplateDirtyInstancing>(e))
                                cmd.SetComponentEnabled<WETemplateDirtyInstancing>(e, false);
                            if (!EntityManager.HasComponent<WEWaitingRendering>(e))
                                cmd.AddComponent<WEWaitingRendering>(e);
                            cmd.SetComponentEnabled<WEWaitingRendering>(e, true);
                        }
                    }
                    chunks.Dispose();
                }
                // Prefer IsEmpty over IsEmptyIgnoreFilter: DirtyFormulae is enableable.
                if (!m_textDataDirtyQuery.IsEmpty)
                {
                    m_pendingBriDispose.Clear();
                    s_pendingBriDisposeForJob = m_pendingBriDispose;
                    try
                    {
                        Dependency.Complete();
                        var job = new WEUpdateFormulaesJob
                        {
                            m_MainDataHdl = GetComponentTypeHandle<WETextDataMain>(false),
                            m_MaterialDataHdl = GetComponentTypeHandle<WETextDataMaterial>(false),
                            m_TransformDataHdl = GetComponentTypeHandle<WETextDataTransform>(false),
                            m_MeshDataHdl = GetComponentTypeHandle<WETextDataMesh>(false),
                            m_DirtyFormulaeHdl = GetComponentTypeHandle<WETextDataDirtyFormulae>(true),
                            m_EntityType = GetEntityTypeHandle(),
                            m_CommandBuffer = m_endFrameBarrier.CreateCommandBuffer().AsParallelWriter(),
                            em = EntityManager,
                            nextUpdateFrame = UnityEngine.Time.frameCount + WEModData.InstanceWE.FramesCheckUpdateVal,
                            intervalUpdate = WEModData.InstanceWE.FramesCheckUpdateVal
                        };
                        job.Run(m_textDataDirtyQuery);
                    }
                    finally
                    {
                        s_pendingBriDisposeForJob = null;
                    }
                    FlushPendingBriDispose();
                }

            }
            finally
            {
                Dependency.Complete();
            }
        }

        private void FlushPendingBriDispose()
        {
            if (m_pendingBriDispose.Count == 0) return;
            m_pendingBriDisposeSeen.Clear();
            for (int i = 0; i < m_pendingBriDispose.Count; i++)
            {
                var bri = m_pendingBriDispose[i];
                if (bri is null || !m_pendingBriDisposeSeen.Add(bri)) continue;
                bri.Dispose();
            }
            m_pendingBriDispose.Clear();
            m_pendingBriDisposeSeen.Clear();
        }


        /// <summary>
        /// Updates prefab archetypes by applying templates to prefab entities.
        /// Processes up to 10,000 entities per call to avoid frame drops.
        /// </summary>
        internal void UpdatePrefabArchetypes(NativeArray<Entity> entities)
        {
            var m_TextDataLkp = GetComponentLookup<WETextDataMain>();
            var m_prefabDataLkp = GetComponentLookup<PrefabData>();
            var m_subRefLkp = GetBufferLookup<WESubTextRef>();
            var m_prefabEmptyLkp = GetComponentLookup<WETemplateForPrefabEmpty>();
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                if (e == Entity.Null) continue;
                var prefabRef = EntityManager.GetComponentData<PrefabRef>(e);

                EntityCommandBuffer cmd = m_endFrameBarrier.CreateCommandBuffer();
                cmd.SetComponentEnabled<WETemplateForPrefabToRunOnMain>(e, false);
                if (m_prefabDataLkp.TryGetComponent(prefabRef.m_Prefab, out var prefabData))
                {
                    if (m_manager.GetPrefabLayoutTree(prefabData, out var newTemplate))
                    {
                        var guid = newTemplate.Guid;
                        var childEntity = WELayoutUtility.DoCreateLayoutItemCmdBuffer(true, newTemplate.ModSource, newTemplate, e, Entity.Null, ref m_TextDataLkp, ref m_subRefLkp, cmd, WELayoutUtility.ParentEntityMode.TARGET_IS_SELF_FOR_PARENT);
                        if (m_prefabEmptyLkp.HasComponent(e)) cmd.RemoveComponent<WETemplateForPrefabEmpty>(e);
                        cmd.AddComponent<WETemplateForPrefab>(entities[i], new()
                        {
                            templateRef = guid,
                            childEntity = childEntity
                        });

                        continue;
                    }
                }

                cmd.AddComponent<WETemplateForPrefab>(entities[i], new()
                {
                    templateRef = default,
                    childEntity = Entity.Null
                });
                if (!m_prefabEmptyLkp.HasComponent(e)) cmd.AddComponent<WETemplateForPrefabEmpty>(e);

            }
        }

        /// <summary>
        /// Updates placeholder layouts by instantiating template children
        /// Handles array instancing with proper spacing and alignment.
        /// </summary>
        internal void UpdateLayouts(NativeArray<Entity> entities)
        {
            var m_MainDataLkp = GetComponentLookup<WETextDataMain>();
            var m_DataTransformLkp = GetComponentLookup<WETextDataTransform>();
            var m_subRefLkp = GetBufferLookup<WESubTextRef>();
            EntityCommandBuffer cmd = m_endFrameBarrier.CreateCommandBuffer();
            var totalInstances = 0;
            for (int i = 0; i < entities.Length; i++)
            {
                var e = entities[i];
                if (e == Entity.Null || !EntityManager.Exists(e) || EntityManager.HasComponent<Deleted>(e))
                    continue;
                if (!EntityManager.HasComponent<WEPlaceholderToBeProcessedInMain>(e))
                    continue;

                var buff = EntityManager.HasBuffer<WETemplateUpdater>(e)
                    ? cmd.SetBuffer<WETemplateUpdater>(e)
                    : cmd.AddBuffer<WETemplateUpdater>(e);
                var dataToBeProcessed = EntityManager.GetComponentData<WEPlaceholderToBeProcessedInMain>(e);
                m_DataTransformLkp.TryGetComponent(e, out var transformData);
                bool hasTemplate = m_manager.TryGetTargetTemplate(dataToBeProcessed.layoutName, out WETextDataXmlTree targetTemplate);

                for (int j = 0; j < buff.Length; j++)
                {
                    var child = buff[j].childEntity;
                    if (child != Entity.Null && EntityManager.Exists(child))
                        cmd.DestroyEntity(child);
                }
                buff.Clear();
                if (hasTemplate)
                {
                    var registeredGuid = targetTemplate.Guid;
                    targetTemplate = targetTemplate.Clone();

                    var targetSize = transformData.InstanceCountFn.EffectiveValue < 0 ? math.clamp(transformData.ArrayInstancing.x * transformData.ArrayInstancing.y * transformData.ArrayInstancing.z, 1, 256) : math.min(256, transformData.InstanceCountFn.EffectiveValue);
                    if (targetSize == 0) goto end;
                    var instancingCount = (uint3)math.min(transformData.InstanceCountByAxisOrder, math.ceil(targetSize / new float3(1, transformData.InstanceCountByAxisOrder[0], transformData.InstanceCountByAxisOrder[0] * transformData.InstanceCountByAxisOrder[1])));
                    var spacingOffsets = transformData.SpacingByAxisOrder;
                    var totalArea = (transformData.ArrayInstancing - 1) * transformData.arrayInstancingGapMeters.EffectiveValue;

                    var effectivePivot = transformData.PivotAsFloat3 - (math.sign(totalArea.xyz) / 2) - .5f;

                    var pivotOffset = effectivePivot * math.abs(totalArea);
                    var alignmentByAxisOrder = transformData.AlignmentByAxisOrder;

                    var spacingO = spacingOffsets[2];
                    WETemplateManager.GetSpacingAndOffset(instancingCount.z, transformData.InstanceCountByAxisOrder.z, alignmentByAxisOrder.o, ref spacingO, out float3 offsetO);
                    for (int o = 0; o < instancingCount.z; o++)
                    {
                        var spacingN = spacingOffsets[1];
                        var effectiveCountN = (uint)math.min(math.ceil((targetSize - buff.Length) / (float)instancingCount.x), instancingCount.y);
                        WETemplateManager.GetSpacingAndOffset(effectiveCountN, transformData.InstanceCountByAxisOrder.y, alignmentByAxisOrder.n, ref spacingN, out float3 offsetN);
                        for (int n = 0; n < effectiveCountN; n++)
                        {
                            var spacingM = spacingOffsets[0];
                            var effectiveCountM = (uint)math.min(targetSize - buff.Length, instancingCount.x);
                            WETemplateManager.GetSpacingAndOffset(effectiveCountM, transformData.InstanceCountByAxisOrder.x, alignmentByAxisOrder.m, ref spacingM, out float3 offsetM);
                            var totalOffset = pivotOffset + offsetM + offsetN + offsetO;
                            for (int m = 0; m < effectiveCountM; m++)
                            {
                                targetTemplate.self.transform.offsetPosition = (Vector3Xml)(Vector3)(totalOffset + (m * spacingM) + (n * spacingN) + (o * spacingO));
                                targetTemplate.self.transform.pivot = transformData.pivot;

                                var updater = new WETemplateUpdater()
                                {
                                    templateEntity = registeredGuid,
                                    childEntity = WELayoutUtility.DoCreateLayoutItemCmdBuffer(true, targetTemplate.ModSource, targetTemplate, e, Entity.Null, ref m_MainDataLkp, ref m_subRefLkp, cmd, WELayoutUtility.ParentEntityMode.TARGET_IS_SELF_PARENT_HAS_TARGET)
                                };

                                buff.Add(updater);
                                totalInstances++;
                                if (buff.Length >= targetSize) goto end;
                            }
                        }
                    }
                }
            end:
                cmd.RemoveComponent<WEPlaceholderToBeProcessedInMain>(e);
                if (totalInstances > WETemplateManager.ItemsPerFrame) break;
            }
        }

        /// <summary>
        /// Job for updating formulae on text data entities
        /// </summary>
        private struct WEUpdateFormulaesJob : IJobChunk
        {
            public ComponentTypeHandle<WETextDataMain> m_MainDataHdl;
            public ComponentTypeHandle<WETextDataMaterial> m_MaterialDataHdl;
            public ComponentTypeHandle<WETextDataTransform> m_TransformDataHdl;
            public ComponentTypeHandle<WETextDataMesh> m_MeshDataHdl;
            public ComponentTypeHandle<WETextDataDirtyFormulae> m_DirtyFormulaeHdl;
            public EntityTypeHandle m_EntityType;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public EntityManager em;
            public int nextUpdateFrame;
            internal int intervalUpdate;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var pendingBriDispose = s_pendingBriDisposeForJob;
                var reader = new EntityManagerECSReader(em);
                var entities = chunk.GetNativeArray(m_EntityType);
                var mainData = chunk.GetNativeArray(ref m_MainDataHdl);
                var materialData = chunk.GetNativeArray(ref m_MaterialDataHdl);
                var transformData = chunk.GetNativeArray(ref m_TransformDataHdl);
                var meshData = chunk.GetNativeArray(ref m_MeshDataHdl);
                var dirtyFormulae = chunk.GetNativeArray(ref m_DirtyFormulaeHdl);
                for (int i = 0; i < entities.Length; i++)
                {
                    var entity = entities[i];
                    if (!em.Exists(entity) || em.HasComponent<Deleted>(entity))
                        continue;

                    var main = mainData[i];
                    var material = materialData[i];
                    var transform = transformData[i];
                    var mesh = meshData[i];
                    var dirtyData = dirtyFormulae[i];

                    var vars = WEVarsCacheBank.Instance[WEVarsCacheBank.Instance[dirtyData.vars]];
                    var materialChanged = material.UpdateFormulaes(reader, dirtyData.geometry, vars);
                    var canMultiply = mesh.TextType == WESimulationTextType.Placeholder || mesh.TextType == WESimulationTextType.GameProp;
                    var transformChanged = transform.UpdateFormulae(reader, dirtyData.geometry, vars, canMultiply, mesh.TextType);
                    var meshChanged = mesh.UpdateFormulaes(reader, dirtyData.geometry, vars, pendingBriDispose);
                    if (materialChanged | transformChanged | meshChanged)
                    {
                        main.lastChangeFrame = main.nextUpdateFrame;
                        var needsGamePropSpawn = mesh.TextType == WESimulationTextType.GameProp;
                        var needsWaitingRendering = mesh.TextType switch
                        {
                            WESimulationTextType.Text or WESimulationTextType.Image or WESimulationTextType.NineSlice => meshChanged || transformChanged,
                            WESimulationTextType.WhiteTexture or WESimulationTextType.WhiteCube or WESimulationTextType.Placeholder => transformChanged,
                            _ => false,
                        };
                        if (needsGamePropSpawn)
                        {
                            if (!em.HasComponent<WEWaitingGamePropRendering>(entity))
                                m_CommandBuffer.AddComponent<WEWaitingGamePropRendering>(unfilteredChunkIndex, entity);
                            m_CommandBuffer.SetComponentEnabled<WEWaitingGamePropRendering>(unfilteredChunkIndex, entity, true);
                        }
                        if (needsWaitingRendering)
                        {
                            if (!em.HasComponent<WEWaitingRendering>(entity))
                                m_CommandBuffer.AddComponent<WEWaitingRendering>(unfilteredChunkIndex, entity);
                            m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, true);
                        }
                    }
                    main.nextUpdateFrame = nextUpdateFrame + intervalUpdate + (i % intervalUpdate);
                    mainData[i] = main;
                    materialData[i] = material;
                    transformData[i] = transform;
                    meshData[i] = mesh;
                    if (canMultiply && transformChanged)
                    {
                        if (!em.HasComponent<WETemplateDirtyInstancing>(entity))
                            m_CommandBuffer.AddComponent<WETemplateDirtyInstancing>(unfilteredChunkIndex, entity);
                        m_CommandBuffer.SetComponentEnabled<WETemplateDirtyInstancing>(unfilteredChunkIndex, entity, true);
                    }
                    if (em.HasComponent<WETextDataDirtyFormulae>(entity))
                        m_CommandBuffer.SetComponentEnabled<WETextDataDirtyFormulae>(unfilteredChunkIndex, entity, false);

                    // PSL: after successful eval, freeze branch when update-group buffer is non-empty.
                    if (em.TryGetBuffer<WEUpdateGroup>(entity, true, out var updateGroups) && updateGroups.Length > 0)
                    {
                        if (!em.HasComponent<WEFormulaeFrozen>(entity))
                            m_CommandBuffer.AddComponent<WEFormulaeFrozen>(unfilteredChunkIndex, entity);
                        m_CommandBuffer.SetComponentEnabled<WEFormulaeFrozen>(unfilteredChunkIndex, entity, true);
                    }
                }
            }

        }


    }
}
