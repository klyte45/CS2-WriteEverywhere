using Game;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Target = Game.Common.Target;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x10 + 0x11: poll transport <see cref="Target"/> vs <see cref="WEPreviousTarget"/> — enqueue
    /// <see cref="WEBuiltinUpdateGroups.VehicleTarget"/> and <see cref="WEBuiltinUpdateGroups.RouteDestination"/>
    /// with consist fan-out. Catches retargets from sim AI, ECB dispatch, and other writers without relying on
    /// one-frame <see cref="Updated"/>.
    /// </summary>
    public partial class WEVehicleTargetObserverSystem : GameSystemBase
    {
        /// <summary>Power-of-2 poll band; vanilla target hops are infrequent vs sim.</summary>
        public const int kTargetPollBand = 256;

        private EntityQuery m_vehicleWithTarget;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_vehicleWithTarget = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Target>(),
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
            RequireForUpdate(m_vehicleWithTarget);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // FilterTargetChanged does sync Add/SetComponentData — sync jobs first.
            EntityManager.CompleteAllTrackedJobs();

            var entities = m_vehicleWithTarget.ToEntityArray(Allocator.Temp);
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

        public override int GetUpdateInterval(SystemUpdatePhase phase) => kTargetPollBand;
    }
}
