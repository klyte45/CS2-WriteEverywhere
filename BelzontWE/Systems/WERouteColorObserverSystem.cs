using Game;
using Game.Common;
using Game.Routes;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x10: drains <see cref="ColorUpdated"/> → global Refresh <see cref="WEBuiltinUpdateGroups.RouteColor"/>.
    /// Rare event; entity-scoped thaw not worth the binder cost. Color writes without the event:
    /// <c>UpdateGroupBridge.RefreshGroup(RouteColor)</c>.
    /// </summary>
    public partial class WERouteColorObserverSystem : GameSystemBase
    {
        private EntityQuery m_colorUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_colorUpdated = GetEntityQuery(
                ComponentType.ReadOnly<Game.Common.Event>(),
                ComponentType.ReadOnly<ColorUpdated>());
        }

        protected override void OnUpdate()
        {
            if (m_colorUpdated.IsEmptyIgnoreFilter)
                return;

            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.RouteColor);
        }

        // SPECIAL CASE: Event entities live one frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
