using Unity.Jobs;
using Game;
using System.Diagnostics;
using System.Runtime.CompilerServices;

#if BURST
using UnityEngine.Scripting;
#endif

namespace BelzontWE
{
    public partial class WERenderingBarrier : SafeCommandBufferSystem
    {
        public JobHandle producerHandle { get; private set; }

        public float lastElapsedTime { get; private set; }

        public float currentElapsedTime
        {
            get
            {
                return (float)this.m_Stopwatch.ElapsedTicks / (float)Stopwatch.Frequency;
            }
        }

        [Preserve]
        protected override void OnCreate()
        {
            base.OnCreate();
            this.m_Stopwatch = new Stopwatch();
        }

        [Preserve]
        protected override void OnDestroy()
        {
            this.m_Stopwatch.Stop();
            base.OnDestroy();
        }

        [Preserve]
        [MethodImpl(MethodImplOptions.NoInlining)]
        protected override void OnUpdate()
        {
            this.m_Stopwatch.Stop();
            this.lastElapsedTime = (float)this.m_Stopwatch.ElapsedTicks / (float)Stopwatch.Frequency;
            this.m_Stopwatch.Reset();
            this.producerHandle.Complete();
            this.producerHandle = default(JobHandle);
            this.m_Stopwatch.Start();
            base.OnUpdate();
        }

        public new void AddJobHandleForProducer(JobHandle producerJob)
        {
            this.producerHandle = JobHandle.CombineDependencies(this.producerHandle, producerJob);
        }

        private Stopwatch m_Stopwatch;
    }
}