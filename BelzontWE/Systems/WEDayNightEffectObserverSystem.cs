using BelzontWE.Utils;
using Game;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Refreshes <see cref="WEBuiltinUpdateGroups.DayNightEffect"/> when planetary night-light intensity
    /// crosses the same threshold as <see cref="Builtin.WEEffectsFn.GetNightLight01"/>.
    /// </summary>
    public partial class WEDayNightEffectObserverSystem : GameSystemBase
    {
        private PlanetarySystem m_planetary;
        private bool m_hasPreviousSample;
        private bool m_previousNightLightOn;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_planetary = World.GetOrCreateSystemManaged<PlanetarySystem>();
        }

        protected override void OnUpdate()
        {
            var on = WENightLightSampling.IsNightLightOn(m_planetary);

            if (m_hasPreviousSample)
            {
                if (m_previousNightLightOn == on) return;
                WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.DayNightEffect);
            }

            m_previousNightLightOn = on;
            m_hasPreviousSample = true;
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 128;
        }
    }

}
