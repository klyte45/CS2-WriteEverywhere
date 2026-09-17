using BelzontWE.Utils;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE.Builtin
{
    [WEBuiltinFunction(WEFormulaCategoryI18n.Effects)]
    public static class WEEffectsFn
    {
        private static PlanetarySystem planetarySystem;

        [WEFormula(typeof(float), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.DayNightEffect])]
        public static float GetNightLight01(Entity _)
        {
            planetarySystem ??= World.DefaultGameObjectInjectionWorld.GetExistingSystemManaged<PlanetarySystem>();
            return WENightLightSampling.IsNightLightOn(planetarySystem) ? 1 : 0;
        }
    }
}
