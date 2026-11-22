using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x14: after <see cref="AggregateSystem"/>, entity Refresh
    /// <see cref="WEBuiltinUpdateGroups.RoadAggregation"/> for modified edges (and aggregate → member edges).
    /// </summary>
    public partial class WERoadAggregationObserverSystem : GameSystemBase
    {
        private EntityQuery m_aggregatedEdgesTouched;
        private EntityQuery m_aggregatesTouched;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_aggregatedEdgesTouched = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Aggregated>(),
                    ComponentType.ReadOnly<Edge>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<Created>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<Deleted>(),
                },
            });
            m_aggregatesTouched = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<AggregateElement>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<Created>(),
                    ComponentType.ReadOnly<Updated>(),
                    ComponentType.ReadOnly<Deleted>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            RequireAnyForUpdate(m_aggregatedEdgesTouched, m_aggregatesTouched);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // AggregateSystem schedules RW jobs on Aggregated/AggregateElement and does not Complete.
            // UpdateSystem.UpdateAfter only orders OnUpdate — it does not chain JobHandles.
            EntityManager.CompleteAllTrackedJobs();

            var subjects = new NativeHashSet<Entity>(32, Allocator.Temp);
            try
            {
                if (!m_aggregatedEdgesTouched.IsEmptyIgnoreFilter)
                {
                    var edges = m_aggregatedEdgesTouched.ToEntityArray(Allocator.Temp);
                    try
                    {
                        for (int i = 0; i < edges.Length; i++)
                            subjects.Add(edges[i]);
                    }
                    finally
                    {
                        edges.Dispose();
                    }
                }

                if (!m_aggregatesTouched.IsEmptyIgnoreFilter)
                {
                    var aggregates = m_aggregatesTouched.ToEntityArray(Allocator.Temp);
                    var elementsLkp = GetBufferLookup<AggregateElement>(true);
                    try
                    {
                        for (int i = 0; i < aggregates.Length; i++)
                        {
                            if (!elementsLkp.TryGetBuffer(aggregates[i], out var elements))
                                continue;
                            for (int e = 0; e < elements.Length; e++)
                            {
                                var edge = elements[e].m_Edge;
                                if (edge != Entity.Null)
                                    subjects.Add(edge);
                            }
                        }
                    }
                    finally
                    {
                        aggregates.Dispose();
                    }
                }

                foreach (var edge in subjects)
                    ug.EnqueueExact(edge, (uint)WEBuiltinUpdateGroups.RoadAggregation);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        // SPECIAL CASE: Created/Updated/Deleted tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
