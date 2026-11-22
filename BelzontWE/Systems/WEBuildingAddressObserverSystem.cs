using Game;
using Game.Buildings;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x12: <see cref="RoadConnectionUpdated"/> and aggregate → <see cref="ConnectedBuilding"/>
    /// fan-out → global <see cref="WEBuiltinUpdateGroups.BuildingAddress"/> (catalog G).
    /// Curve-only / non-vanilla writers: <c>UpdateGroupBridge.RefreshGroup(BuildingAddress)</c>.
    /// </summary>
    public partial class WEBuildingAddressObserverSystem : GameSystemBase
    {
        private EntityQuery m_roadConnectionEvents;
        private EntityQuery m_aggEdgesTouched;
        private EntityQuery m_aggregatesTouched;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_roadConnectionEvents = GetEntityQuery(
                ComponentType.ReadOnly<Event>(),
                ComponentType.ReadOnly<RoadConnectionUpdated>());
            m_aggEdgesTouched = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Aggregated>(),
                    ComponentType.ReadOnly<ConnectedBuilding>(),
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

            RequireAnyForUpdate(m_roadConnectionEvents, m_aggEdgesTouched, m_aggregatesTouched);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            if (!m_roadConnectionEvents.IsEmptyIgnoreFilter)
            {
                ug.EnqueueExact((uint)WEBuiltinUpdateGroups.BuildingAddress);
                return;
            }

            if (!m_aggEdgesTouched.IsEmptyIgnoreFilter || AggregateFanOutHasBuildings())
                ug.EnqueueExact((uint)WEBuiltinUpdateGroups.BuildingAddress);
        }

        /// <summary>
        /// Walk touched aggregates → edges → <see cref="ConnectedBuilding"/>. Catalog G: presence is enough for one global enqueue.
        /// </summary>
        private bool AggregateFanOutHasBuildings()
        {
            if (m_aggregatesTouched.IsEmptyIgnoreFilter)
                return false;

            // AggregateElement may still have outstanding RW jobs from earlier Mod phases.
            EntityManager.CompleteAllTrackedJobs();

            var aggregates = m_aggregatesTouched.ToEntityArray(Allocator.Temp);
            var elementsLkp = GetBufferLookup<AggregateElement>(true);
            var connectedLkp = GetBufferLookup<ConnectedBuilding>(true);
            try
            {
                for (int i = 0; i < aggregates.Length; i++)
                {
                    if (!elementsLkp.TryGetBuffer(aggregates[i], out var elements))
                        continue;
                    for (int e = 0; e < elements.Length; e++)
                    {
                        var edge = elements[e].m_Edge;
                        if (!connectedLkp.TryGetBuffer(edge, out var buildings) || buildings.Length == 0)
                            continue;
                        return true;
                    }
                }
                return false;
            }
            finally
            {
                aggregates.Dispose();
            }
        }

        // SPECIAL CASE: Event / Created / Updated / Deleted tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
