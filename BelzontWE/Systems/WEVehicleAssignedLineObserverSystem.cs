using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x11: <see cref="CurrentRoute"/> Created/Updated filtered by
    /// <see cref="WEPreviousCurrentRoute"/>, plus abandon when previous remains after removal.
    /// </summary>
    public partial class WEVehicleAssignedLineObserverSystem : GameSystemBase
    {
        private EntityQuery m_currentRoutePresent;
        private EntityQuery m_routeAbandoned;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_currentRoutePresent = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<CurrentRoute>(),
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
            // Updated vehicles that still hold a previous snapshot but lost CurrentRoute.
            m_routeAbandoned = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<WEPreviousCurrentRoute>(),
                    ComponentType.ReadOnly<Updated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<CurrentRoute>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            RequireAnyForUpdate(m_currentRoutePresent, m_routeAbandoned);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            var controllerLkp = GetComponentLookup<Controller>(true);
            var layoutLkp = GetBufferLookup<LayoutElement>(true);
            var subjects = new NativeHashSet<Entity>(16, Allocator.Temp);
            var changedQueue = new NativeQueue<Entity>(Allocator.TempJob);
            var abandonQueue = new NativeQueue<Entity>(Allocator.TempJob);
            var ecb = new EntityCommandBuffer(Allocator.TempJob);
            try
            {
                var handle = Dependency;
                var ecbWriter = ecb.AsParallelWriter();

                if (!m_currentRoutePresent.IsEmptyIgnoreFilter)
                {
                    var job = new WEVehicleObserverJobs.WEFilterCurrentRouteChangedJob
                    {
                        m_EntityType = GetEntityTypeHandle(),
                        m_CurrentRouteHandle = GetComponentTypeHandle<CurrentRoute>(true),
                        m_PreviousRouteHandle = GetComponentTypeHandle<WEPreviousCurrentRoute>(false),
                        m_CommandBuffer = ecbWriter,
                        m_Changed = changedQueue.AsParallelWriter(),
                    };
                    handle = JobHandle.CombineDependencies(
                        handle,
                        job.ScheduleParallel(m_currentRoutePresent, handle));
                }

                if (!m_routeAbandoned.IsEmptyIgnoreFilter)
                {
                    var abandonJob = new WEVehicleObserverJobs.WEFilterCurrentRouteAbandonedJob
                    {
                        m_EntityType = GetEntityTypeHandle(),
                        m_CommandBuffer = ecbWriter,
                        m_Changed = abandonQueue.AsParallelWriter(),
                    };
                    handle = JobHandle.CombineDependencies(
                        handle,
                        abandonJob.ScheduleParallel(m_routeAbandoned, handle));
                }

                WEVehicleObserverJobs.PlaybackCommandBuffer(ecb, EntityManager, handle);
                Dependency = handle;

                DrainChangedIntoSubjects(changedQueue, controllerLkp, layoutLkp, subjects);
                DrainChangedIntoSubjects(abandonQueue, controllerLkp, layoutLkp, subjects);

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.VehicleAssignedLine);
            }
            finally
            {
                ecb.Dispose();
                abandonQueue.Dispose();
                changedQueue.Dispose();
                subjects.Dispose();
            }
        }

        private static void DrainChangedIntoSubjects(
            NativeQueue<Entity> queue,
            ComponentLookup<Controller> controllerLkp,
            BufferLookup<LayoutElement> layoutLkp,
            NativeHashSet<Entity> subjects)
        {
            var changed = WEVehicleObserverJobs.DrainChangedQueue(queue, Allocator.Temp);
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

        // SPECIAL CASE: Created/Updated tags are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}