using Colossal.Entities;
using Game.Routes;
using Game.Vehicles;
using System;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Target = Game.Common.Target;

#if BURST
using Unity.Burst;
#endif

namespace BelzontWE
{
    /// <summary>Burst filter jobs for vehicle observer systems (WEPrevious* diff + ECB for structural adds/removes).</summary>
    public static class WEVehicleObserverJobs
    {
        public static NativeList<Entity> DrainChangedQueue(NativeQueue<Entity> queue, Allocator allocator)
        {
            var changed = new NativeList<Entity>(Math.Max(8, queue.Count), allocator);
            while (queue.TryDequeue(out var e))
                changed.Add(e);
            return changed;
        }

        /// <summary>GameSimulation has no <see cref="Game.SafeCommandBufferSystem"/> allow window — use TempJob ECB + immediate playback.</summary>
        public static void PlaybackCommandBuffer(EntityCommandBuffer ecb, EntityManager entityManager, JobHandle handle)
        {
            handle.Complete();
            ecb.Playback(entityManager);
        }

#if BURST
        [BurstCompile]
#endif
        public static ulong HashLayout(in DynamicBuffer<LayoutElement> layout)
        {
            unchecked
            {
                ulong h = (ulong)layout.Length + 1uL;
                for (int i = 0; i < layout.Length; i++)
                {
                    var v = layout[i].m_Vehicle;
                    h = h * 397uL ^ (((ulong)(uint)v.Index << 32) | (uint)v.Version);
                }
                return h;
            }
        }

#if BURST
        [BurstCompile]
#endif
        public struct WEFilterTargetChangedJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            [ReadOnly] public ComponentTypeHandle<Target> m_TargetHandle;
            public ComponentTypeHandle<WEPreviousTarget> m_PreviousTargetHandle;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public NativeQueue<Entity>.ParallelWriter m_Changed;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var targets = chunk.GetNativeArray(ref m_TargetHandle);
                var hasPrevious = chunk.Has(ref m_PreviousTargetHandle);
                var previous = hasPrevious ? chunk.GetNativeArray(ref m_PreviousTargetHandle) : default;

                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entities[i];
                    var cur = targets[i].m_Target;
                    if (!hasPrevious)
                    {
                        m_CommandBuffer.AddComponent(unfilteredChunkIndex, entity,
                            new WEPreviousTarget { Value = cur });
                        continue;
                    }

                    if (previous[i].Value == cur)
                        continue;

                    previous[i] = new WEPreviousTarget { Value = cur };
                    m_Changed.Enqueue(entity);
                }
            }
        }

#if BURST
        [BurstCompile]
#endif
        public struct WEFilterCurrentRouteChangedJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            [ReadOnly] public ComponentTypeHandle<CurrentRoute> m_CurrentRouteHandle;
            public ComponentTypeHandle<WEPreviousCurrentRoute> m_PreviousRouteHandle;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public NativeQueue<Entity>.ParallelWriter m_Changed;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var routes = chunk.GetNativeArray(ref m_CurrentRouteHandle);
                var hasPrevious = chunk.Has(ref m_PreviousRouteHandle);
                var previous = hasPrevious ? chunk.GetNativeArray(ref m_PreviousRouteHandle) : default;

                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entities[i];
                    var cur = routes[i].m_Route;
                    if (!hasPrevious)
                    {
                        m_CommandBuffer.AddComponent(unfilteredChunkIndex, entity,
                            new WEPreviousCurrentRoute { Value = cur });
                        continue;
                    }

                    if (previous[i].Value == cur)
                        continue;

                    previous[i] = new WEPreviousCurrentRoute { Value = cur };
                    m_Changed.Enqueue(entity);
                }
            }
        }

#if BURST
        [BurstCompile]
#endif
        public struct WEFilterCurrentRouteAbandonedJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public NativeQueue<Entity>.ParallelWriter m_Changed;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entities[i];
                    m_CommandBuffer.RemoveComponent<WEPreviousCurrentRoute>(unfilteredChunkIndex, entity);
                    m_Changed.Enqueue(entity);
                }
            }
        }

#if BURST
        [BurstCompile]
#endif
        public struct WEFilterLayoutHashChangedJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;
            [ReadOnly] public BufferTypeHandle<LayoutElement> m_LayoutHandle;
            public ComponentTypeHandle<WEPreviousLayoutHash> m_PreviousHashHandle;
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public NativeQueue<Entity>.ParallelWriter m_Changed;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entities = chunk.GetNativeArray(m_EntityType);
                var layouts = chunk.GetBufferAccessor(ref m_LayoutHandle);
                var hasPrevious = chunk.Has(ref m_PreviousHashHandle);
                var previous = hasPrevious ? chunk.GetNativeArray(ref m_PreviousHashHandle) : default;

                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entities[i];
                    var layout = layouts[i];
                    var hash = HashLayout(in layout);
                    if (!hasPrevious)
                    {
                        m_CommandBuffer.AddComponent(unfilteredChunkIndex, entity,
                            new WEPreviousLayoutHash { Value = hash });
                        m_Changed.Enqueue(entity);
                        continue;
                    }

                    if (previous[i].Value == hash)
                        continue;

                    previous[i] = new WEPreviousLayoutHash { Value = hash };
                    m_Changed.Enqueue(entity);
                }
            }
        }
    }
}