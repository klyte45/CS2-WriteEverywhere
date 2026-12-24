using Belzont.Interfaces;
using Belzont.Utils;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace BelzontWE
{
    /// <summary>
    /// Drains pending RefreshGroup / RefreshGroupByMask conditions and disables matching <see cref="WEFormulaeFrozen"/>.
    /// Enqueue is phase-agnostic (UI Harmony / Mod observers) and must not <see cref="JobHandle.Complete"/> —
    /// conditions wait <see cref="DeferFrames"/> EndFrame ticks so writers (e.g. <c>EndFrameBarrier</c> CustomName)
    /// land before unfreeze; then unfreeze runs folded into <c>Dependency</c> and Completes before return.
    /// </summary>
    public partial class WEUpdateGroupSystem : BelzontBasicSystem
    {
        /// <summary>
        /// EndFrame ticks to wait after Enqueue before unfreeze.
        /// Covers same-frame UI writers whose ECB plays on the next MainLoop <c>EndFrameBarrier</c>.
        /// </summary>
        public const int DeferFrames = 2;

        protected override AllowedPhase UpdatePhase => AllowedPhase.EndFrame;

        public static WEUpdateGroupSystem Instance { get; private set; }

        private EntityQuery m_frozenWithGroupsQuery;
        private EntityQuery m_enabledFrozenQuery;
        private NativeHashSet<WEUpdateGroupMaskCondition> m_pendingConditions;
        private NativeList<DeferredCondition> m_deferred;

        private struct DeferredCondition
        {
            public WEUpdateGroupMaskCondition Condition;
            public int FramesRemaining;
        }

        protected override void OnCreateWithBarrier()
        {
            Instance = this;
            WEUpdateGroupRegistry.EnsureSeeded();
            WEUpdateGroupRegistry.RegisterNamespace(GetType().Assembly, WEUpdateGroupRegistry.NamespaceWe);
            WEBuiltinUpdateGroupsUtil.RegisterBuiltins(GetType().Assembly);

            m_pendingConditions = new NativeHashSet<WEUpdateGroupMaskCondition>(16, Allocator.Persistent);
            m_deferred = new NativeList<DeferredCondition>(16, Allocator.Persistent);
            m_frozenWithGroupsQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadWrite<WEFormulaeFrozen>(),
                    ComponentType.ReadOnly<WEUpdateGroup>(),
                    ComponentType.ReadOnly<WETextDataMain>(),
                }
            });
            m_enabledFrozenQuery = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadWrite<WEFormulaeFrozen>(),
                }
            });
        }

        protected override void OnDestroy()
        {
            if (m_pendingConditions.IsCreated)
                m_pendingConditions.Dispose();
            if (m_deferred.IsCreated)
                m_deferred.Dispose();
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        public void EnqueueExact(params uint[] updateGroupIds)
            => EnqueueExact(Entity.Null, updateGroupIds);

        public void EnqueueExact(Entity subject, params uint[] updateGroupIds)
        {
            if (updateGroupIds == null || updateGroupIds.Length == 0) return;
            // Do not Complete jobs here — callers include NameSystem.SetCustomName (UI) and Mod2B observers.
            for (int i = 0; i < updateGroupIds.Length; i++)
            {
                if (updateGroupIds[i] == 0) continue;
                m_deferred.Add(new DeferredCondition
                {
                    Condition = WEUpdateGroupMaskCondition.Exact(subject, updateGroupIds[i]),
                    FramesRemaining = DeferFrames,
                });
            }
        }

        public void EnqueueMask(uint b, uint f)
            => EnqueueMask(Entity.Null, b, f);

        public void EnqueueMask(Entity subject, uint b, uint f)
        {
            // Never enqueue masks that match NeverUpdating (0), use a zero flag, or hit WE system band 0x00000XXX.
            if (WEUpdateGroupMaskCondition.IsUnsafeMask(b, f))
            {
                LogUtils.DoWarnLog(
                    "PSL: RefreshGroupByMask rejected (b=0x{0:X8}, f=0x{1:X8}) — zero flag, NeverUpdating, and/or WE system band 0x00000XXX (features 0x00–0x0F)",
                    b, f);
                return;
            }
            m_deferred.Add(new DeferredCondition
            {
                Condition = new WEUpdateGroupMaskCondition { Base = b, Flags = f, Subject = subject },
                FramesRemaining = DeferFrames,
            });
        }

        /// <summary>Disable all enabled <see cref="WEFormulaeFrozen"/>; buffers unchanged.</summary>
        public void UnfreezeAll()
        {
            // May be called from UI (DebugController / ModData) — sync before enable-bit writes.
            EntityManager.CompleteAllTrackedJobs();
            if (m_deferred.IsCreated)
                m_deferred.Clear();
            m_pendingConditions.Clear();
            EntityManager.SetComponentEnabled<WEFormulaeFrozen>(m_enabledFrozenQuery, false);
        }

        protected override void OnUpdate()
        {
            PromoteDeferred();

            if (m_pendingConditions.IsEmpty || m_frozenWithGroupsQuery.IsEmptyIgnoreFilter)
                return;

            var conditions = m_pendingConditions.ToNativeArray(Allocator.TempJob);
            m_pendingConditions.Clear();

            var grouped = WEUpdateGroupUnfreezeGrouping.Build(conditions, Allocator.TempJob);
            conditions.Dispose();

            var mainLookup = GetComponentLookup<WETextDataMain>(true);
            mainLookup.Update(this);
            var prefabRefLookup = GetComponentLookup<PrefabRef>(true);
            prefabRefLookup.Update(this);
            var affiliationLookups = new WEEntitySubjectAffiliation.Lookups
            {
                Owner = GetComponentLookup<Owner>(true),
                Attached = GetComponentLookup<Attached>(true),
            };
            affiliationLookups.Owner.Update(this);
            affiliationLookups.Attached.Update(this);

            var unfreeze = new WEFormulaeUnfreezeJob
            {
                m_batches = grouped.Batches.AsDeferredJobArray(),
                m_subjectsByBatch = grouped.SubjectsByBatchIndex.AsReadOnly(),
                m_entityType = GetEntityTypeHandle(),
                m_updateGroupHandle = GetBufferTypeHandle<WEUpdateGroup>(true),
                m_mainHandle = GetComponentTypeHandle<WETextDataMain>(true),
                m_mainLookup = mainLookup,
                m_prefabRefLookup = prefabRefLookup,
                m_affiliationLookups = affiliationLookups,
                m_frozenHandle = GetComponentTypeHandle<WEFormulaeFrozen>(false)
            }.ScheduleParallel(m_frozenWithGroupsQuery, Dependency);

            // Sync before leaving MainLoop — avoids Frozen enable writes racing PreCulling / next EndFrameBarrier.
            unfreeze.Complete();
            grouped.Dispose();
            Dependency = unfreeze;
        }

        /// <summary>Count down deferred refreshes; promote ready conditions into the pending set.</summary>
        private void PromoteDeferred()
        {
            List<WEUpdateGroupMaskCondition> promotedThisFrame = null;

            for (int i = m_deferred.Length - 1; i >= 0; i--)
            {
                var item = m_deferred[i];
                item.FramesRemaining--;
                if (item.FramesRemaining <= 0)
                {
                    m_pendingConditions.Add(item.Condition);
                    promotedThisFrame ??= new List<WEUpdateGroupMaskCondition>(4);
                    promotedThisFrame.Add(item.Condition);
                    m_deferred.RemoveAtSwapBack(i);
                }
                else
                {
                    m_deferred[i] = item;
                }
            }

            if (promotedThisFrame != null && promotedThisFrame.Count > 0)
                WEUpdateGroupSubscriptions.NotifyPromoted(promotedThisFrame);
        }

#if BURST
        [BurstCompile]
#endif
        private struct WEFormulaeUnfreezeJob : IJobChunk
        {
            [ReadOnly] public NativeArray<WEUpdateGroupUnfreezeGrouping.Batch> m_batches;
            [ReadOnly] public NativeParallelMultiHashMap<int, Entity>.ReadOnly m_subjectsByBatch;
            [ReadOnly] public EntityTypeHandle m_entityType;
            [ReadOnly] public BufferTypeHandle<WEUpdateGroup> m_updateGroupHandle;
            [ReadOnly] public ComponentTypeHandle<WETextDataMain> m_mainHandle;
            [ReadOnly] public ComponentLookup<WETextDataMain> m_mainLookup;
            [ReadOnly] public ComponentLookup<PrefabRef> m_prefabRefLookup;
            [ReadOnly] public WEEntitySubjectAffiliation.Lookups m_affiliationLookups;
            public ComponentTypeHandle<WEFormulaeFrozen> m_frozenHandle;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_entityType);
                var groups = chunk.GetBufferAccessor(ref m_updateGroupHandle);
                var mains = chunk.GetNativeArray(ref m_mainHandle);
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (!chunk.IsComponentEnabled(ref m_frozenHandle, i)) continue;
                    var buff = groups[i];
                    if (buff.Length == 0) continue;

                    var textEntity = entities[i];
                    bool match = false;
                    for (int g = 0; g < buff.Length && !match; g++)
                    {
                        var id = buff[g].Value;
                        for (int b = 0; b < m_batches.Length; b++)
                        {
                            var batch = m_batches[b];
                            if ((id & batch.Flags) != batch.Base)
                                continue;
                            if (batch.AnyGlobalSubject || WEUpdateGroupDomainBinder.IsGlobalScoped(id))
                            {
                                match = true;
                                break;
                            }
                            var main = mains[i];
                            var domainEntity = WEFormulaeGeometryResolve.ResolveEntityScopedSubject(
                                textEntity, in main, m_mainLookup, m_prefabRefLookup);
                            if (WEUpdateGroupUnfreezeGrouping.SubjectMatches(
                                    b,
                                    in batch,
                                    domainEntity,
                                    main.TargetEntity,
                                    textEntity,
                                    m_subjectsByBatch,
                                    in m_affiliationLookups))
                            {
                                match = true;
                                break;
                            }
                        }
                    }
                    if (match)
                        chunk.SetComponentEnabled(ref m_frozenHandle, i, false);
                }
            }
        }
    }
}
