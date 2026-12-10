using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Font;
using BelzontWE.Font.Utility;
using BelzontWE.Sprites;
using Game;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Tools;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;


#if BURST
#endif


namespace BelzontWE
{
    //System that will prepare the next frame meshes
    public partial class WEPostRendererSystem : BelzontBasicSystem
    {
        protected override AllowedPhase UpdatePhase => AllowedPhase.EndFrame;
        private EntityQuery m_pendingQueueEntities;
        private WETemplateManager m_templateManager;

        protected override void OnCreateWithBarrier()
        {
            m_pendingQueueEntities = GetEntityQuery(new EntityQueryDesc[]
            {
                new ()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadWrite<WETextDataMain>(),
                        ComponentType.ReadWrite<WETextDataMesh>(),
                        ComponentType.ReadOnly<WEWaitingRendering>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<Deleted>(),
                    }
                }
            });

            m_templateManager = World.GetOrCreateSystemManaged<WETemplateManager>();
            RequireAnyForUpdate(m_pendingQueueEntities);
        }
        protected override void OnUpdate()
        {
            if (GameManager.instance.isGameLoading) return;
            if (!m_pendingQueueEntities.IsEmpty)
            {
                var cmdBuff = Barrier.CreateCommandBuffer();
                var staleLayoutEntities = new NativeList<Entity>(System.Math.Max(4, m_pendingQueueEntities.CalculateEntityCount()), Allocator.TempJob);
                var layoutsAvailable = new NativeArray<FixedString128Bytes>(m_templateManager.GetTemplateAvailableKeys(), Allocator.TempJob);
                new WETextImageDataUpdateJob
                {
                    m_EntityType = GetEntityTypeHandle(),
                    m_entityLookup = GetEntityStorageInfoLookup(),
                    m_templateUpdaterLkp = GetBufferLookup<WETemplateUpdater>(true),
                    FontDictPtr = FontServer.Instance.DictPtr,
                    m_CommandBuffer = cmdBuff.AsParallelWriter(),
                    m_staleLayoutEntities = staleLayoutEntities.AsParallelWriter(),
                    m_dataMainHdl = GetComponentTypeHandle<WETextDataMain>(),
                    m_dataMeshHdl = GetComponentTypeHandle<WETextDataMesh>(),
                    m_WeMeshLkp = GetComponentLookup<WETextDataMesh>(true),
                    m_WeIsPlaceholderLkp = GetComponentLookup<WEIsPlaceholder>(true),
                    m_WeTemplateDirtyInstancingLkp = GetComponentLookup<WETemplateDirtyInstancing>(true),
                    m_WeWaitingRenderingLkp = GetComponentLookup<WEWaitingRendering>(true),
                    m_WeWaitingGamePropLkp = GetComponentLookup<WEWaitingGamePropRendering>(true),
                    m_DeletedLkp = GetComponentLookup<Deleted>(true),
                    m_templateManagerEntries = layoutsAvailable,
                    m_SubObjectLkp = GetBufferLookup<WESubObject>(true),
                }.Schedule(m_pendingQueueEntities, Dependency).Complete();

                for (int i = 0; i < staleLayoutEntities.Length; i++)
                    WELayoutUtility.TryMarkDeletedImmediate(staleLayoutEntities[i], EntityManager);

                staleLayoutEntities.Dispose();
                layoutsAvailable.Dispose();
            }
        }

        private static IBasicRenderInformation cachedEmpty;

        private unsafe struct WETextImageDataUpdateJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            public ComponentTypeHandle<WETextDataMain> m_dataMainHdl;
            public ComponentTypeHandle<WETextDataMesh> m_dataMeshHdl;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public ComponentLookup<WETextDataMesh> m_WeMeshLkp;
            public ComponentLookup<WEIsPlaceholder> m_WeIsPlaceholderLkp;
            public ComponentLookup<WETemplateDirtyInstancing> m_WeTemplateDirtyInstancingLkp;
            public ComponentLookup<WEWaitingRendering> m_WeWaitingRenderingLkp;
            public ComponentLookup<WEWaitingGamePropRendering> m_WeWaitingGamePropLkp;
            public ComponentLookup<Deleted> m_DeletedLkp;
            public NativeList<Entity>.ParallelWriter m_staleLayoutEntities;
            public GCHandle FontDictPtr;
            public EntityStorageInfoLookup m_entityLookup;
            public BufferLookup<WETemplateUpdater> m_templateUpdaterLkp;
            public NativeArray<FixedString128Bytes> m_templateManagerEntries;
            [ReadOnly] public BufferLookup<WESubObject> m_SubObjectLkp;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var weTextDatas = chunk.GetNativeArray(ref m_dataMainHdl);
                var weMeshDatas = chunk.GetNativeArray(ref m_dataMeshHdl);
                var fontDict = FontDictPtr.Target as Dictionary<FixedString64Bytes, FontSystemData>;

                for (var i = 0; i < entities.Length; i++)
                {
                    var entity = entities[i];
                    if (!m_entityLookup.Exists(entity) || m_DeletedLkp.HasComponent(entity)) continue;
                    var weCustomData = weTextDatas[i];
                    var weMeshData = weMeshDatas[i];
                    if (!m_entityLookup.Exists(weCustomData.TargetEntity) || weCustomData.TargetEntity == Entity.Null)
                    {
                        if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Destroy Entity! {entity} - Target doesntExists");
                        m_staleLayoutEntities.AddNoResize(entity);
                        continue;
                    }

                    if (!m_WeMeshLkp.HasComponent(entity))
                        continue;

                    weMeshData.ClearTemplateDirty();
                    switch (weMeshData.TextType)
                    {
                        case WESimulationTextType.Text:
                            if (UpdateTextMesh(entity, ref weMeshData, weMeshData.ValueData.EffectiveValue.ToString(), unfilteredChunkIndex, m_CommandBuffer, fontDict))
                            {
                                if (m_WeIsPlaceholderLkp.HasComponent(entity)) m_CommandBuffer.SetComponentEnabled<WEIsPlaceholder>(unfilteredChunkIndex, entity, false);
                                m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weMeshData);
                                if (m_WeWaitingRenderingLkp.HasComponent(entity))
                                    m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, false);
                            }
                            ClearGamePropSubObjects(entity, unfilteredChunkIndex, m_CommandBuffer);
                            break;
                        case WESimulationTextType.Image:
                            if (UpdateImageMesh(entity, ref weMeshData, weMeshData.ValueData.EffectiveValue.ToString(), unfilteredChunkIndex, m_CommandBuffer))
                            {
                                if (m_WeIsPlaceholderLkp.HasComponent(entity)) m_CommandBuffer.SetComponentEnabled<WEIsPlaceholder>(unfilteredChunkIndex, entity, false);
                                m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weMeshData);
                                if (m_WeWaitingRenderingLkp.HasComponent(entity))
                                    m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, false);
                            }
                            ClearGamePropSubObjects(entity, unfilteredChunkIndex, m_CommandBuffer);
                            break;
                        case WESimulationTextType.Placeholder:
                            if (UpdatePlaceholder(entity, ref weCustomData, weMeshData.ValueData.EffectiveValue.ToString(), unfilteredChunkIndex, m_CommandBuffer))
                            {
                                if (!m_WeIsPlaceholderLkp.HasComponent(entity))
                                {
                                    m_CommandBuffer.AddComponent<WEIsPlaceholder>(unfilteredChunkIndex, entity);
                                    m_CommandBuffer.SetComponentEnabled<WEIsPlaceholder>(unfilteredChunkIndex, entity, true);
                                }
                                if (!m_WeTemplateDirtyInstancingLkp.HasComponent(entity))
                                    m_CommandBuffer.AddComponent<WETemplateDirtyInstancing>(unfilteredChunkIndex, entity);
                                m_CommandBuffer.SetComponentEnabled<WETemplateDirtyInstancing>(unfilteredChunkIndex, entity, true);
                                m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weCustomData);
                                m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weMeshData);
                                if (m_WeWaitingRenderingLkp.HasComponent(entity))
                                    m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, false);
                            }
                            ClearGamePropSubObjects(entity, unfilteredChunkIndex, m_CommandBuffer);
                            break;
                        case WESimulationTextType.GameProp:
                            // Swap WEWaitingRendering → WEWaitingGamePropRendering so WEGamePropSpawnSystem
                            // can consume it at Modification2B without conflicting with text/image rendering.
                            if (!m_WeWaitingGamePropLkp.HasComponent(entity))
                                m_CommandBuffer.AddComponent<WEWaitingGamePropRendering>(unfilteredChunkIndex, entity);
                            m_CommandBuffer.SetComponentEnabled<WEWaitingGamePropRendering>(unfilteredChunkIndex, entity, true);
                            if (m_WeWaitingRenderingLkp.HasComponent(entity))
                                m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, false);
                            break;
                        default:
                            if (m_WeIsPlaceholderLkp.HasComponent(entity)) m_CommandBuffer.SetComponentEnabled<WEIsPlaceholder>(unfilteredChunkIndex, entity, false);
                            m_CommandBuffer.SetComponent(unfilteredChunkIndex, entity, weMeshData);
                            ClearGamePropSubObjects(entity, unfilteredChunkIndex, m_CommandBuffer);
                            if (m_WeWaitingRenderingLkp.HasComponent(entity))
                                m_CommandBuffer.SetComponentEnabled<WEWaitingRendering>(unfilteredChunkIndex, entity, false);
                            break;

                    }
                }
            }
            private void ClearGamePropSubObjects(Entity entity, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd)
            {
                if (!m_SubObjectLkp.HasBuffer(entity) || !m_SubObjectLkp.TryGetBuffer(entity, out var subBuf) || subBuf.Length == 0)
                    return;
                for (int j = 0; j < subBuf.Length; j++)
                {
                    var sub = subBuf[j].m_SubObject;
                    if (sub != Entity.Null && m_entityLookup.Exists(sub))
                        cmd.AddComponent<Game.Common.Deleted>(unfilteredChunkIndex, sub);
                }
                if (m_SubObjectLkp.HasBuffer(entity))
                    cmd.SetBuffer<WESubObject>(unfilteredChunkIndex, entity).Clear();
            }

            private bool UpdatePlaceholder(Entity e, ref WETextDataMain weCustomData, string templateName, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd)
            {
                if (!m_entityLookup.Exists(weCustomData.TargetEntity)
                      || (m_WeMeshLkp.TryGetComponent(weCustomData.ParentEntity, out var weDataParent) && weDataParent.TextType == WESimulationTextType.Placeholder)
                      || (m_WeMeshLkp.TryGetComponent(weCustomData.TargetEntity, out weDataParent) && weDataParent.TextType == WESimulationTextType.Placeholder)
                      || (weCustomData.TargetEntity == Entity.Null))
                {
#if !BURST
                    if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Destroy Entity! {e} - Target doesntExists");
#endif
                    m_staleLayoutEntities.AddNoResize(e);
                    return false;
                }
                else
                {
                    if (!m_templateUpdaterLkp.TryGetBuffer(e, out var templateUpdatedBuff))
                    {
                        templateUpdatedBuff = m_CommandBuffer.AddBuffer<WETemplateUpdater>(unfilteredChunkIndex, e);
                    }
                    var templateIsValid = m_templateManagerEntries.Contains(templateName);

                    if (templateIsValid)
                    {
                        m_CommandBuffer.AddComponent<WEPlaceholderToBeProcessedInMain>(unfilteredChunkIndex, e, new() { layoutName = templateName });
                    }
                    else
                    {
                        for (int i = 0; i < templateUpdatedBuff.Length; i++)
                        {
                            var templateUpdated = templateUpdatedBuff[i];
                            if (templateUpdated.childEntity != Entity.Null && m_entityLookup.Exists(templateUpdated.childEntity))
                            {
#if !BURST
                                if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Destroy Entity! {templateUpdated.childEntity} - Target outdated child");
#endif 
                                cmd.AddComponent<Game.Common.Deleted>(unfilteredChunkIndex, templateUpdated.childEntity);
                            }
                        }
                        templateUpdatedBuff.Clear();
                    }

                }

                return true;
            }
            private bool UpdateImageMesh(Entity e, ref WETextDataMesh weCustomData, string text, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd)
            {
                if (m_templateUpdaterLkp.HasBuffer(e)) cmd.RemoveComponent<WETemplateUpdater>(unfilteredChunkIndex, e);
                IBasicRenderInformation bri = null;
                if (!weCustomData.CustomMeshName.EffectiveValue.IsEmpty)
                {
                    bri = WECustomMeshLibrary.Instance.GetMesh(weCustomData.CustomMeshName.EffectiveValue.ToString(), weCustomData.Atlas.ToString(), text);
                }
                bri ??= WEAtlasesLibrary.Instance.GetFromAvailableAtlases(weCustomData.Atlas.ToString(), text, true);
                if (bri == null)
                {
                    if (BasicIMod.TraceMode) LogUtils.DoTraceLog("IMAGE BRI STILL NULL!!!");
                    return false;
                }
                if (BasicIMod.TraceMode) LogUtils.DoTraceLog($"Image returned: {bri} {text} (a={weCustomData.Atlas}, m={weCustomData.CustomMeshName.EffectiveValue})");
                weCustomData = weCustomData.UpdateBRI(bri, text);
                return true;
            }



            private bool UpdateTextMesh(Entity e, ref WETextDataMesh weCustomData, string text, int unfilteredChunkIndex, EntityCommandBuffer.ParallelWriter cmd, Dictionary<FixedString64Bytes, FontSystemData> fontDict)
            {
                if (m_templateUpdaterLkp.HasBuffer(e)) cmd.RemoveComponent<WETemplateUpdater>(unfilteredChunkIndex, e);
                if (text.Trim() == "")
                {
                    weCustomData = weCustomData.UpdateBRI(cachedEmpty ??= new PrimitiveRenderInformation("", [], [], [], default, null), "");
                    return true;
                }
                var font = fontDict.TryGetValue(weCustomData.FontName, out var fsd) ? fsd : FontServer.Instance.DefaultFont;
                if (font.Font == null)
                {
                    if (BasicIMod.DebugMode) LogUtils.DoDebugLog("Font not initialized!!!");
                    return false;
                }
                var bri = font.FontSystem.DrawText(text);
                if (bri == null || bri == PrimitiveRenderInformation.LOADING_PLACEHOLDER)
                {
                    if (BasicIMod.TraceMode) LogUtils.DoTraceLog($"BRI STILL NULL!!! ({text})");
                    return false;
                }
                weCustomData = weCustomData.UpdateBRI(bri, text);
                return true;

            }
        }
    }
}
