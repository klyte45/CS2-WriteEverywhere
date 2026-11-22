using Game;
using Game.Common;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x11: <see cref="LayoutElement"/> Created/Updated filtered by
    /// <see cref="WEPreviousLayoutHash"/>, plus <see cref="Controller"/>+<see cref="Deleted"/> teardown.
    /// </summary>
    public partial class WEVehicleConsistObserverSystem : GameSystemBase
    {
        private EntityQuery m_layoutTouched;
        private EntityQuery m_controllerDeleted;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_layoutTouched = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<LayoutElement>(),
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
            m_controllerDeleted = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Controller>(),
                    ComponentType.ReadOnly<Deleted>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            RequireAnyForUpdate(m_layoutTouched, m_controllerDeleted);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // Layout hash filter mutates WEPreviousLayoutHash; fan-out reads LayoutElement.
            EntityManager.CompleteAllTrackedJobs();

            var controllerLkp = GetComponentLookup<Controller>(true);
            var layoutLkp = GetBufferLookup<LayoutElement>(true);
            var subjects = new NativeHashSet<Entity>(16, Allocator.Temp);
            try
            {
                if (!m_layoutTouched.IsEmptyIgnoreFilter)
                {
                    var entities = m_layoutTouched.ToEntityArray(Allocator.Temp);
                    var changed = WEVehicleConsistSubjects.FilterLayoutHashChanged(EntityManager, entities);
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

                if (!m_controllerDeleted.IsEmptyIgnoreFilter)
                {
                    var deleted = m_controllerDeleted.ToEntityArray(Allocator.Temp);
                    try
                    {
                        for (int i = 0; i < deleted.Length; i++)
                            WEVehicleConsistSubjects.AddSubjects(deleted[i], controllerLkp, layoutLkp, subjects);
                    }
                    finally
                    {
                        deleted.Dispose();
                    }
                }

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.VehicleConsist);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        // SPECIAL CASE: Created/Updated/Deleted tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
