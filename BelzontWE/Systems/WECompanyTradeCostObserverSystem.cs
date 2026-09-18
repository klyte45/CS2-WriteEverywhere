using Game;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x13: global unfreeze for <see cref="WEBuiltinUpdateGroups.CompanyTradeCost"/> on a locked
    /// GameSimulation band (1024). Dedicated id — do not fold into <see cref="WEBuiltinUpdateGroups.SimulationFrame"/>.
    /// Pause early-out mirrors <see cref="WESimulationFrameObserverSystem"/>.
    /// </summary>
    public partial class WECompanyTradeCostObserverSystem : GameSystemBase
    {
        /// <summary>Locked power-of-2 band for display-tolerant trade prices.</summary>
        public const int kTradeCostBand = 1024;

        private SimulationSystem m_simulation;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_simulation = World.GetOrCreateSystemManaged<SimulationSystem>();
        }

        protected override void OnUpdate()
        {
            if (m_simulation.selectedSpeed == 0f)
                return;

            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CompanyTradeCost);
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => kTradeCostBand;
    }
}
