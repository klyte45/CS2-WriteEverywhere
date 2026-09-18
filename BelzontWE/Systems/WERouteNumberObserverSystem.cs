using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x10: after <see cref="InitializeSystem"/> assigns numbers on Created routes,
    /// global Refresh <see cref="WEBuiltinUpdateGroups.RouteNumber"/> (rare; not entity-scoped).
    /// Mid-life renumber is mod-only — <c>UpdateGroupBridge.RefreshGroup(RouteNumber)</c> (global).
    /// Line assignment is <see cref="WEBuiltinUpdateGroups.VehicleAssignedLine"/> via <c>CurrentRoute</c> on the vehicle (FNMAP-obs-0x11).
    /// </summary>
    public partial class WERouteNumberObserverSystem : GameSystemBase
    {
        private EntityQuery m_createdRoutes;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_createdRoutes = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Route>(),
                    ComponentType.ReadOnly<RouteNumber>(),
                    ComponentType.ReadOnly<Created>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
        }

        protected override void OnUpdate()
        {
            if (m_createdRoutes.IsEmptyIgnoreFilter)
                return;

            // RouteNumber is global — one enqueue covers all layouts (avoids per-route domain overhead).
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.RouteNumber);
        }

        // SPECIAL CASE: Created tag is one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
