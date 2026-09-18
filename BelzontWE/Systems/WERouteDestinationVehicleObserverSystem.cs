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
    /// <see cref="WEBuiltinUpdateGroups.RouteDestination"/> for the consist lead and every other
    /// vehicle in <see cref="LayoutElement"/> (skip the controller row to avoid double enqueue).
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
            var layoutLkp = GetBufferLookup<LayoutElement>(true);
            var subjects = new NativeHashSet<Entity>(entities.Length * 2, Allocator.Temp);
            try
            {
                for (int i = 0; i < entities.Length; i++)
                {
                    var vehicle = entities[i];
                    var lead = vehicle;
                    if (controllerLkp.TryGetComponent(vehicle, out var c) && c.m_Controller != Entity.Null)
                        lead = c.m_Controller;

                    subjects.Add(lead);

                    // Composition list lives on the controller; skip the lead itself (already enqueued).
                    if (!layoutLkp.TryGetBuffer(lead, out var layout))
                        continue;
                    for (int j = 0; j < layout.Length; j++)
                    {
                        var car = layout[j].m_Vehicle;
                        if (car == Entity.Null || car == lead)
                            continue;
                        subjects.Add(car);
                    }
                }

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.RouteDestination);
            }
            finally
            {
                subjects.Dispose();
                entities.Dispose();
            }
        }

        // SPECIAL CASE: Updated tag is one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
