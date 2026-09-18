using Game;
using Game.Buildings;
using Game.Common;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x12: drains <see cref="RentersUpdated"/> → entity
    /// <see cref="WEBuiltinUpdateGroups.BuildingMainRenter"/> (<c>m_Property</c>).
    /// TouristFindTargetSystem empty→[0] without event is an accepted gap.
    /// </summary>
    public partial class WEBuildingMainRenterObserverSystem : GameSystemBase
    {
        private EntityQuery m_rentersUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_rentersUpdated = GetEntityQuery(
                ComponentType.ReadOnly<Event>(),
                ComponentType.ReadOnly<RentersUpdated>());
            RequireForUpdate(m_rentersUpdated);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            var events = m_rentersUpdated.ToComponentDataArray<RentersUpdated>(Allocator.Temp);
            try
            {
                for (int i = 0; i < events.Length; i++)
                {
                    var property = events[i].m_Property;
                    if (property == Entity.Null)
                        continue;
                    ug.EnqueueExact(property, (uint)WEBuiltinUpdateGroups.BuildingMainRenter);
                }
            }
            finally
            {
                events.Dispose();
            }
        }

        // SPECIAL CASE: Event entities live one frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
