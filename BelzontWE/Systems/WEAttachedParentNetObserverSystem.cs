using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x14: parent edge <see cref="Composition"/> / <see cref="Curve"/> Updated →
    /// entity <see cref="WEBuiltinUpdateGroups.AttachedParentNet"/>. LHT stays global city group.
    /// Registered after CompositionSelectSystem (Mod3) and GeometrySystem (Mod4).
    /// </summary>
    public partial class WEAttachedParentNetObserverSystem : GameSystemBase
    {
        private EntityQuery m_compositionUpdated;
        private EntityQuery m_curveUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_compositionUpdated = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Edge>(),
                    ComponentType.ReadOnly<Composition>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<Deleted>(),
                },
            });
            m_curveUpdated = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<Edge>(),
                    ComponentType.ReadOnly<Curve>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Temp>(),
                    ComponentType.ReadOnly<Deleted>(),
                },
            });
            RequireAnyForUpdate(m_compositionUpdated, m_curveUpdated);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // CompositionSelectSystem / GeometrySystem may leave jobs unfinished; UpdateAfter does not chain them.
            EntityManager.CompleteAllTrackedJobs();

            var subjects = new NativeHashSet<Entity>(16, Allocator.Temp);
            try
            {
                AddQuery(m_compositionUpdated, subjects);
                AddQuery(m_curveUpdated, subjects);
                foreach (var edge in subjects)
                    ug.EnqueueExact(edge, (uint)WEBuiltinUpdateGroups.AttachedParentNet);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        private static void AddQuery(EntityQuery query, NativeHashSet<Entity> subjects)
        {
            if (query.IsEmptyIgnoreFilter)
                return;
            var entities = query.ToEntityArray(Allocator.Temp);
            try
            {
                for (int i = 0; i < entities.Length; i++)
                    subjects.Add(entities[i]);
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
