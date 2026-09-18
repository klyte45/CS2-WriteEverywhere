using Game;
using Game.City;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Edge-detects <see cref="WEBuiltinUpdateGroups.CityPopulation"/> / <see cref="WEBuiltinUpdateGroups.CityMoney"/> /
    /// <see cref="WEBuiltinUpdateGroups.CityXP"/> from <see cref="CitySystem"/> caches + city <see cref="Population"/>.
    /// Config/cheat City* ids are Harmony-only (FNMAP-obs-0x03) — not polled here.
    /// </summary>
    public partial class WECityLiveStatsObserverSystem : GameSystemBase
    {
        private CitySystem m_city;
        private bool m_hasSample;
        private int m_prevPop;
        private int m_prevMoney;
        private int m_prevXp;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_city = World.GetOrCreateSystemManaged<CitySystem>();
        }

        protected override void OnUpdate()
        {
            var city = m_city.City;
            if (city == Entity.Null) return;

            int pop = EntityManager.HasComponent<Population>(city)
                ? EntityManager.GetComponentData<Population>(city).m_Population
                : 0;
            int money = m_city.moneyAmount;
            int xp = m_city.XP;

            if (m_hasSample)
            {
                if (pop != m_prevPop)
                    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CityPopulation);
                if (money != m_prevMoney)
                    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CityMoney);
                if (xp != m_prevXp)
                    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CityXP);
            }

            m_prevPop = pop;
            m_prevMoney = money;
            m_prevXp = xp;
            m_hasSample = true;
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => 64;
    }
}
