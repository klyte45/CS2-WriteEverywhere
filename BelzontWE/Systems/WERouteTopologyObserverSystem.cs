using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x10: after <see cref="WaypointConnectionSystem"/>, global Refresh
    /// <see cref="WEBuiltinUpdateGroups.RouteWaypoints"/> + <see cref="WEBuiltinUpdateGroups.RouteDestination"/>.
    /// Topology is rare enough that per-route entity thaw is not worth the overhead.
    /// Custom blinds without ECS change: <c>UpdateGroupBridge.RefreshGroup(vehicle, RouteDestination)</c>
    /// (vehicle domain) or global <c>RefreshGroup(RouteWaypoints)</c>.
    /// </summary>
    public partial class WERouteTopologyObserverSystem : GameSystemBase
    {
        private EntityQuery m_routesTopologyChanged;
        private EntityQuery m_waypointsUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_routesTopologyChanged = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Route>(),
                    ComponentType.ReadOnly<RouteWaypoint>(),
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
            m_waypointsUpdated = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Waypoint>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
        }

        protected override void OnUpdate()
        {
            if (m_routesTopologyChanged.IsEmptyIgnoreFilter && m_waypointsUpdated.IsEmptyIgnoreFilter)
                return;

            WEUpdateGroupSystem.Instance?.EnqueueExact(
                (uint)WEBuiltinUpdateGroups.RouteWaypoints,
                (uint)WEBuiltinUpdateGroups.RouteDestination);
        }

        // SPECIAL CASE: Created/Updated tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
