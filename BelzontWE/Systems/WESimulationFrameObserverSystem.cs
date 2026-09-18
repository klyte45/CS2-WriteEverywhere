using Game;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Global unfreeze for <see cref="WEBuiltinUpdateGroups.SimulationFrame"/> on a locked GameSimulation band.
    /// Driven by <see cref="SimulationSystem.frameIndex"/> via UpdateSystem interval mask — not render FPS.
    /// Explicit pause guard: early-out when <see cref="SimulationSystem.selectedSpeed"/> is 0.
    /// </summary>
    public partial class WESimulationFrameObserverSystem : GameSystemBase
    {
        /// <summary>Locked power-of-2 band. Never use 1 — that defeats PSL for every SimulationFrame member.</summary>
        public const int kFrameBand = 32;

        private SimulationSystem m_simulation;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_simulation = World.GetOrCreateSystemManaged<SimulationSystem>();
        }

        protected override void OnUpdate()
        {
            // Required pause guard — do not rely on GameSimulation phase skip alone.
            if (m_simulation.selectedSpeed == 0f)
                return;

            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.SimulationFrame);
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => kFrameBand;
    }
}
