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
    /// FNMAP-obs-0x10: when a transport vehicle’s <see cref="Target"/> updates, entity-Refresh
    /// <see cref="WEBuiltinUpdateGroups.RouteDestination"/> with subject = consist lead (Controller when present).
    /// Topology-driven destination changes are covered globally by <see cref="WERouteTopologyObserverSystem"/>.
    /// </summary>
    public partial class WERouteDestinationVehicleObserverSystem : GameSystemBase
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
        }

        protected override void OnUpdate()
        {
            if (m_vehicleTargetUpdated.IsEmptyIgnoreFilter)
                return;

            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            var entities = m_vehicleTargetUpdated.ToEntityArray(Allocator.Temp);
            var controllerLkp = GetComponentLookup<Controller>(true);
            try
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    var vehicle = entities[i];
                    if (controllerLkp.TryGetComponent(vehicle, out var c) && c.m_Controller != Entity.Null)
                        vehicle = c.m_Controller;
                    ug.EnqueueExact(vehicle, (uint)WEBuiltinUpdateGroups.RouteDestination);
                }
            }
            finally
            {
                entities.Dispose();
            }
        }

        // SPECIAL CASE: Updated tag is one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
