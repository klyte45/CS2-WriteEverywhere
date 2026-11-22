using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Target = Game.Common.Target;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x10 + 0x11: transport <see cref="Target"/>+<see cref="Updated"/> filtered by
    /// <see cref="WEPreviousTarget"/> — enqueue <see cref="WEBuiltinUpdateGroups.VehicleTarget"/> and
    /// <see cref="WEBuiltinUpdateGroups.RouteDestination"/> with consist fan-out.
    /// </summary>
    public partial class WEVehicleTargetObserverSystem : GameSystemBase
    {
        private EntityQuery m_vehicleTargetUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_vehicleTargetUpdated = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Target>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<CurrentRoute>(),
                    ComponentType.ReadOnly<Controller>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            RequireForUpdate(m_vehicleTargetUpdated);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // FilterTargetChanged does sync Add/SetComponentData — sync jobs first.
            EntityManager.CompleteAllTrackedJobs();

            var entities = m_vehicleTargetUpdated.ToEntityArray(Allocator.Temp);
            var changed = WEVehicleConsistSubjects.FilterTargetChanged(EntityManager, entities);
            entities.Dispose();
            try
            {
                if (changed.Length == 0)
                    return;
                WEVehicleConsistSubjects.EnqueueExactForConsist(
                    ug,
                    changed.AsArray(),
                    GetComponentLookup<Controller>(true),
                    GetBufferLookup<LayoutElement>(true),
                    (uint)WEBuiltinUpdateGroups.VehicleTarget,
                    (uint)WEBuiltinUpdateGroups.RouteDestination);
            }
            finally
            {
                changed.Dispose();
            }
        }

        // SPECIAL CASE: Updated tag is one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
