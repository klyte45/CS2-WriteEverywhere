using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x11: <see cref="CurrentRoute"/> Created/Updated filtered by
    /// <see cref="WEPreviousCurrentRoute"/>, plus abandon when previous remains after removal.
    /// </summary>
    public partial class WEVehicleAssignedLineObserverSystem : GameSystemBase
    {
        private EntityQuery m_currentRoutePresent;
        private EntityQuery m_routeAbandoned;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_currentRoutePresent = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<CurrentRoute>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<Created>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            // Updated vehicles that still hold a previous snapshot but lost CurrentRoute.
            m_routeAbandoned = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<WEPreviousCurrentRoute>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<CurrentRoute>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            RequireAnyForUpdate(m_currentRoutePresent, m_routeAbandoned);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // Previous-route filters mutate components; consist fan-out reads LayoutElement.
            EntityManager.CompleteAllTrackedJobs();

            var controllerLkp = GetComponentLookup<Controller>(true);
            var layoutLkp = GetBufferLookup<LayoutElement>(true);
            var subjects = new NativeHashSet<Entity>(16, Allocator.Temp);
            try
            {
                if (!m_currentRoutePresent.IsEmptyIgnoreFilter)
                {
                    var entities = m_currentRoutePresent.ToEntityArray(Allocator.Temp);
                    var changed = WEVehicleConsistSubjects.FilterCurrentRouteChanged(EntityManager, entities);
                    entities.Dispose();
                    try
                    {
                        for (int i = 0; i < changed.Length; i++)
                            WEVehicleConsistSubjects.AddSubjects(changed[i], controllerLkp, layoutLkp, subjects);
                    }
                    finally
                    {
                        changed.Dispose();
                    }
                }

                if (!m_routeAbandoned.IsEmptyIgnoreFilter)
                {
                    var abandoned = m_routeAbandoned.ToEntityArray(Allocator.Temp);
                    var changed = WEVehicleConsistSubjects.FilterCurrentRouteAbandoned(EntityManager, abandoned);
                    abandoned.Dispose();
                    try
                    {
                        for (int i = 0; i < changed.Length; i++)
                            WEVehicleConsistSubjects.AddSubjects(changed[i], controllerLkp, layoutLkp, subjects);
                    }
                    finally
                    {
                        changed.Dispose();
                    }
                }

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.VehicleAssignedLine);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        // SPECIAL CASE: Created/Updated tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
