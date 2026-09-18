using Belzont.Interfaces;
using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using static BelzontWE.WENodeExtraDataUpdater;

#if BURST
using Unity.Burst;
#endif
namespace BelzontWE
{
    public partial class WENodeExtraDataUpdater2B : BelzontBasicSystem
    {
        protected override AllowedPhase UpdatePhase => AllowedPhase.Modification2B;
        private EntityQuery m_ModifiedQuery;


        protected override void OnCreateWithBarrier()
        {
            this.m_ModifiedQuery = base.GetEntityQuery(new EntityQueryDesc[]
           {
                new() {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Edge>(),
                    },
                    Any = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Created>(),
                        ComponentType.ReadOnly<Updated>(),
                        ComponentType.ReadOnly<Deleted>()
                    },
                    None =  new ComponentType[]
                    {
                        ComponentType.ReadOnly<Temp>()
                    },
                }
           });

            RequireForUpdate(m_ModifiedQuery);
        }

        protected override void OnUpdate()
        {
            if (!m_ModifiedQuery.IsEmpty)
            {
                var erasedNodes = new NativeParallelHashSet<Entity>(128, Allocator.TempJob);
                try
                {
                    new NodeCacheEraserFromDeletedAggregated
                    {
                        m_CommandBuffer = Barrier.CreateCommandBuffer().AsParallelWriter(),
                        m_EntityTypeHandle = GetEntityTypeHandle(),
                        m_aggregateElementLkp = GetBufferLookup<AggregateElement>(true),
                        m_EdgeLookup = GetComponentLookup<Edge>(true),
                        m_DeletedLookup = GetComponentLookup<Deleted>(true),
                        m_aggregatedLkp = GetComponentLookup<Aggregated>(true),
                        m_erasedNodes = erasedNodes.AsParallelWriter(),
                    }.ScheduleParallel(m_ModifiedQuery, Dependency).Complete();

                    var ug = WEUpdateGroupSystem.Instance;
                    if (ug != null && !erasedNodes.IsEmpty)
                    {
                        var nodes = erasedNodes.ToNativeArray(Allocator.Temp);
                        try
                        {
                            for (int i = 0; i < nodes.Length; i++)
                                ug.EnqueueExact(nodes[i], (uint)WEBuiltinUpdateGroups.RoadNodeExtraData);
                        }
                        finally
                        {
                            nodes.Dispose();
                        }
                    }
                }
                finally
                {
                    erasedNodes.Dispose();
                }
            }
        }

#if BURST
        [Unity.Burst.BurstCompile]
#endif
        private struct NodeCacheEraserFromDeletedAggregated : IJobChunk
        {
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;
            public EntityTypeHandle m_EntityTypeHandle;
            public BufferLookup<AggregateElement> m_aggregateElementLkp;
            public ComponentLookup<Aggregated> m_aggregatedLkp;
            public ComponentLookup<Edge> m_EdgeLookup;
            public ComponentLookup<Deleted> m_DeletedLookup;
            public NativeParallelHashSet<Entity>.ParallelWriter m_erasedNodes;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {

                var entities = chunk.GetNativeArray(m_EntityTypeHandle);
                for (int i = 0; i < entities.Length; i++)
                {
                    var initEdge = entities[i];

                    if (m_aggregatedLkp.TryGetComponent(initEdge, out var agg) && m_aggregateElementLkp.TryGetBuffer(agg.m_Aggregate, out var elements))
                    {
                        for (int j = 0; j < elements.Length; j++)
                        {
                            var element = elements[j];
                            if (initEdge == element.m_Edge) continue;
                            var edge = m_EdgeLookup[element.m_Edge];
                            if (edge.m_End != Entity.Null && !m_DeletedLookup.HasComponent(edge.m_End))
                            {
                                m_CommandBuffer.RemoveComponent<WENetNodeInformation>(unfilteredChunkIndex, edge.m_End);
                                m_erasedNodes.Add(edge.m_End);
                            }
                            if (edge.m_Start != Entity.Null && !m_DeletedLookup.HasComponent(edge.m_Start))
                            {
                                m_CommandBuffer.RemoveComponent<WENetNodeInformation>(unfilteredChunkIndex, edge.m_Start);
                                m_erasedNodes.Add(edge.m_Start);
                            }
                        }

                    }
                }
            }
        }
    }
}
