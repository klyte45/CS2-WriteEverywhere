using Game.Simulation;

namespace BelzontWE.Utils
{
    public static class WENightLightSampling
    {
        public const float NightLightOnThreshold = 0.5f;

        public static bool IsNightLightOn(PlanetarySystem planetarySystem)
        {
            if (planetarySystem == null) return false;
            var nightLight = planetarySystem.NightLight;
            return nightLight.isValid && (nightLight.additionalData?.intensity ?? 0f) > NightLightOnThreshold;
        }
    }
}
