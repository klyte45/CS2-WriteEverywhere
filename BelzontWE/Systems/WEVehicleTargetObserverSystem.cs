using Game;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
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

            var changedQueue = new NativeQueue<Entity>(Allocator.TempJob);
            var ecb = new EntityCommandBuffer(Allocator.TempJob);
            try
            {
                var job = new WEVehicleObserverJobs.WEFilterTargetChangedJob
                {
                    m_EntityType = GetEntityTypeHandle(),
                    m_TargetHandle = GetComponentTypeHandle<Target>(true),
                    m_PreviousTargetHandle = GetComponentTypeHandle<WEPreviousTarget>(false),
                    m_CommandBuffer = ecb.AsParallelWriter(),
                    m_Changed = changedQueue.AsParallelWriter(),
                };

                var handle = job.ScheduleParallel(m_vehicleWithTarget, Dependency);
                WEVehicleObserverJobs.PlaybackCommandBuffer(ecb, EntityManager, handle);
                Dependency = handle;

                if (changedQueue.Count == 0)
                    return;

                var changed = WEVehicleObserverJobs.DrainChangedQueue(changedQueue, Allocator.Temp);
                try
                {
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
            finally
            {
                ecb.Dispose();
                changedQueue.Dispose();
            }
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => kTargetPollBand;
    }
}