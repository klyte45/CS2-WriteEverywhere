using Belzont.Interfaces;
using Belzont.Utils;
using Game.Vehicles;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace BelzontWE
{
    /// <summary>
    /// Drains pending RefreshGroup / RefreshGroupByMask conditions and disables matching <see cref="WEFormulaeFrozen"/>.
    /// Not phase-locked; uses a private <see cref="JobHandle"/> (not folded into <c>state.Dependency</c>).
    /// </summary>
    public partial class WEUpdateGroupSystem : BelzontBasicSystem
    {
        protected override AllowedPhase UpdatePhase => AllowedPhase.EndFrame;

        public static WEUpdateGroupSystem Instance { get; private set; }

        private EntityQuery m_frozenWithGroupsQuery;
        private EntityQuery m_enabledFrozenQuery;
        private NativeHashSet<WEUpdateGroupMaskCondition> m_pendingConditions;
        private JobHandle m_thawDependency;

        protected override void OnCreateWithBarrier()
        {
            Instance = this;
            WEUpdateGroupRegistry.EnsureSeeded();
            WEUpdateGroupRegistry.RegisterNamespace(GetType().Assembly, WEUpdateGroupRegistry.NamespaceWe);
            WEBuiltinUpdateGroupsUtil.RegisterBuiltins(GetType().Assembly);

            m_pendingConditions = new NativeHashSet<WEUpdateGroupMaskCondition>(16, Allocator.Persistent);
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
            m_thawDependency.Complete();
            if (m_pendingConditions.IsCreated)
                m_pendingConditions.Dispose();
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        public void EnqueueExact(params uint[] updateGroupIds)
            => EnqueueExact(Entity.Null, updateGroupIds);

        public void EnqueueExact(Entity subject, params uint[] updateGroupIds)
        {
            if (updateGroupIds == null || updateGroupIds.Length == 0) return;
            m_thawDependency.Complete();
            for (int i = 0; i < updateGroupIds.Length; i++)
            {
                if(updateGroupIds[i] == 0) continue;
                m_pendingConditions.Add(WEUpdateGroupMaskCondition.Exact(subject, updateGroupIds[i]));
            }
        }

        public void EnqueueMask(uint b, uint f)
            => EnqueueMask(Entity.Null, b, f);

        public void EnqueueMask(Entity subject, uint b, uint f)
        {
            if (f == 0)
                LogUtils.DoWarnLog("PSL: RefreshGroupByMask with f==0 (b=0x{0:X8}) can mass-match; enqueueing anyway", b);
            m_thawDependency.Complete();
            m_pendingConditions.Add(new WEUpdateGroupMaskCondition { Base = b, Flags = f, Subject = subject });
        }

        /// <summary>Disable all enabled <see cref="WEFormulaeFrozen"/>; buffers unchanged.</summary>
        public void UnfreezeAll()
        {
            m_thawDependency.Complete();
            EntityManager.SetComponentEnabled<WEFormulaeFrozen>(m_enabledFrozenQuery, false);
        }

        protected override void OnUpdate()
        {
            m_thawDependency.Complete();
            if (m_pendingConditions.IsEmpty || m_frozenWithGroupsQuery.IsEmptyIgnoreFilter)
                return;

            var conditions = m_pendingConditions.ToNativeArray(Allocator.TempJob);
            m_pendingConditions.Clear();

            m_thawDependency = new WEFormulaeUnfreezeJob
            {
                m_conditions = conditions,
                m_updateGroupHandle = GetBufferTypeHandle<WEUpdateGroup>(true),
                m_mainHandle = GetComponentTypeHandle<WETextDataMain>(true),
                m_controllerLookup = GetComponentLookup<Controller>(true),
                m_frozenHandle = GetComponentTypeHandle<WEFormulaeFrozen>(false),
            }.ScheduleParallel(m_frozenWithGroupsQuery, default);

            conditions.Dispose(m_thawDependency);
        }

#if BURST
        [BurstCompile]
#endif
        private struct WEFormulaeUnfreezeJob : IJobChunk
        {
            [ReadOnly] public NativeArray<WEUpdateGroupMaskCondition> m_conditions;
            [ReadOnly] public BufferTypeHandle<WEUpdateGroup> m_updateGroupHandle;
            [ReadOnly] public ComponentTypeHandle<WETextDataMain> m_mainHandle;
            [ReadOnly] public ComponentLookup<Controller> m_controllerLookup;
            public ComponentTypeHandle<WEFormulaeFrozen> m_frozenHandle;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var groups = chunk.GetBufferAccessor(ref m_updateGroupHandle);
                var mains = chunk.GetNativeArray(ref m_mainHandle);
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (!chunk.IsComponentEnabled(ref m_frozenHandle, i)) continue;
                    var buff = groups[i];
                    if (buff.Length == 0) continue;

                    var layoutOwner = PreferController(mains[i].TargetEntity);

                    bool match = false;
                    for (int g = 0; g < buff.Length && !match; g++)
                    {
                        var id = buff[g].Value;
                        for (int c = 0; c < m_conditions.Length; c++)
                        {
                            var cond = m_conditions[c];
                            if (!cond.Matches(id)) continue;

                            // Global condition (Subject Null): id match only.
                            if (cond.Subject == Entity.Null)
                            {
                                match = true;
                                break;
                            }

                            // Entity condition + global catalog id: ignore subject.
                            if (WEUpdateGroupDomainBinder.IsGlobalScoped(id))
                            {
                                match = true;
                                break;
                            }

                            // Entity-scoped: Subject must match layout owner (Controller-normalized).
                            if (layoutOwner != Entity.Null
                                && PreferController(cond.Subject) == layoutOwner)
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

            private Entity PreferController(Entity entity)
            {
                if (entity != Entity.Null
                    && m_controllerLookup.TryGetComponent(entity, out var controller)
                    && controller.m_Controller != Entity.Null)
                    return controller.m_Controller;
                return entity;
            }
        }
    }
}
