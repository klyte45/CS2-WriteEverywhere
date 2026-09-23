using BelzontWE.Utils;
using System;
using System.Reflection;

namespace BelzontWE
{
    /// <summary>
    /// Locked WE-owned update-group ids under namespace <c>0x0000</c>.
    /// Numeric value is the group id. Mods must claim their own namespaces.
    /// <para>
    /// WE local layout (8+8): bits 15..8 = feature family, bits 7..0 = event.
    /// Full id = <c>(ns &lt;&lt; 16) | (feature &lt;&lt; 8) | event</c> (ns = 0 for WE).
    /// Feature <c>0x00</c> is reserved for <see cref="NeverUpdating"/> only (id <c>0</c>).
    /// Effects live under feature <c>0x06</c> (e.g. <see cref="DayNightEffect"/>).
    /// Family unfreeze mask constant: <see cref="WEBuiltinUpdateGroupsUtil.FamilyMask"/> (<c>0xFFFFFF00</c>) —
    /// use <c>RefreshGroupByMask(feature &lt;&lt; 8, FamilyMask)</c> for non-zero features.
    /// Never use family-mask unfreeze with base <c>0</c>: <c>ByMask(0, FamilyMask)</c> matches
    /// <see cref="NeverUpdating"/>; Effects observers must enqueue exact ids (e.g. <see cref="DayNightEffect"/>).
    /// </para>
    /// </summary>
    public enum WEBuiltinUpdateGroups : uint
    {
        // --- Feature 0x00 — NeverUpdating only (reserved; no Effects events here) ---

        /// <summary>Never-updating membership (valid id; empty buffer remains “off”). Not an unfreeze target. Feature <c>0x00</c> is reserved for this id alone.</summary>
        NeverUpdating = 0x00000000u,

        // --- Feature 0x01 — Calendar ---

        /// <summary>Displayed clock string changes (minute-resolution TOD).</summary>
        CalendarClockMinute = 0x00000101u,

        /// <summary>Formatted date / calendar day changes.</summary>
        CalendarDate = 0x00000102u,

        // --- Feature 0x02 — Locale / culture ---

        /// <summary>Game localization dictionary / active locale.</summary>
        GameLocale = 0x00000201u,

        /// <summary>WE FormatCulture / number+date format settings.</summary>
        WeFormatCulture = 0x00000202u,

        // --- Feature 0x03 — City (config + live stats) ---

        /// <summary><c>CityConfigurationSystem.leftHandTraffic</c>.</summary>
        CityLeftHandTraffic = 0x00000301u,

        /// <summary>City name / override city name.</summary>
        CityName = 0x00000302u,

        /// <summary>Default / override theme.</summary>
        CityTheme = 0x00000303u,

        /// <summary>Natural disasters setting (+ override).</summary>
        CityNaturalDisasters = 0x00000304u,

        /// <summary>Unlock-all setting (+ override).</summary>
        CityUnlockAll = 0x00000305u,

        /// <summary>Unlimited-money setting (+ override).</summary>
        CityUnlimitedMoney = 0x00000306u,

        /// <summary>Unlock map tiles setting (+ override).</summary>
        CityUnlockMapTiles = 0x00000307u,

        /// <summary>Population on city entity.</summary>
        CityPopulation = 0x00000308u,

        /// <summary>City money amount.</summary>
        CityMoney = 0x00000309u,

        /// <summary>City XP.</summary>
        CityXP = 0x0000030Au,

        // --- Feature 0x04 — Module ---

        /// <summary>Loaded executable mod set.</summary>
        LoadedMods = 0x00000401u,

        // --- Feature 0x05 — Simulation (global tick) ---

        /// <summary>City-wide unfreeze driven by simulation frame index.</summary>
        SimulationFrame = 0x00000501u,

        // --- Feature 0x06 — Effects / lighting ---

        /// <summary>Planetary night-light effect on/off (see <see cref="WENightLightSampling"/>).</summary>
        DayNightEffect = 0x00000601u,

        // --- Feature 0x10 — Route (mixed scope) ---

        /// <summary>Route number. Global — rare Created / mod renumber.</summary>
        RouteNumber = 0x00001001u,

        /// <summary>Connected waypoints / stop list topology. Global — rare line edits.</summary>
        RouteWaypoints = 0x00001002u,

        /// <summary>Next-stop destination. Entity-scoped to transport <b>vehicle</b> (Target changes); also global unfreeze on topology.</summary>
        RouteDestination = 0x00001003u,

        /// <summary>Line color. Global — ColorUpdated / mod recolor.</summary>
        RouteColor = 0x00001004u,

        // --- Feature 0x11 — Vehicle (entity-bounded) ---

        /// <summary>Vehicle Target / owner-based destination strings.</summary>
        VehicleTarget = 0x00001101u,

        /// <summary>Plate / serial / convoy id — global (never changes per-vehicle in vanilla; mod Refresh uses global API).</summary>
        VehicleIdentity = 0x00001102u,

        /// <summary>LayoutElement / car number (domain = Controller when present).</summary>
        VehicleConsist = 0x00001103u,

        /// <summary>Vehicle’s transport line; domain = vehicle (consist lead). Signal: <c>CurrentRoute</c> mutation.</summary>
        VehicleAssignedLine = 0x00001104u,

        // --- Feature 0x12 — Building (entity-bounded) ---

        /// <summary>Road link + house number.</summary>
        BuildingAddress = 0x00001201u,

        /// <summary>Main renter (Renter buffer [0]).</summary>
        BuildingMainRenter = 0x00001202u,

        // --- Feature 0x13 — Company / renter (global; slow band) ---

        /// <summary>Company TradeCost buffer slots — global unfreeze on a slow sim band (~1024).</summary>
        CompanyTradeCost = 0x00001301u,

        // --- Feature 0x14 — Road / net (entity-bounded) ---

        /// <summary>Net node extra data / prop side cache.</summary>
        RoadNodeExtraData = 0x00001401u,

        /// <summary>Aggregation membership.</summary>
        RoadAggregation = 0x00001402u,

        /// <summary>Attached parent edge for sidewalk offset.</summary>
        AttachedParentNet = 0x00001403u,

        // --- Feature 0x15 — Named entity / mesh cosmetics (entity-bounded) ---

        /// <summary>Entity display name via NameSystem.</summary>
        EntityDisplayName = 0x00001501u,

        /// <summary>MeshColor channels 0–2.</summary>
        MeshColorChannels = 0x00001502u,
    }

    public static class WEBuiltinUpdateGroupsUtil
    {
        /// <summary>
        /// Family unfreeze mask: match all events that share ns+feature (top 24 bits).
        /// Do not use with base <c>0</c> — that matches <see cref="WEBuiltinUpdateGroups.NeverUpdating"/> (feature <c>0x00</c>).
        /// Effects use feature <c>0x06</c> (e.g. <c>ByMask(0x00000600, FamilyMask)</c>).
        /// <see cref="WEUpdateGroupSystem.EnqueueMask"/> / bridge reject zero flags, NeverUpdating matches,
        /// and any mask whose base lies in WE system band <c>0x00000XXX</c> (features <c>0x00</c>–<c>0x0F</c>).
        /// Bridge exact Refresh also drops system-band ids; WE observers still use <c>EnqueueExact</c> internally.
        /// </summary>
        public const uint FamilyMask = 0xFFFFFF00u;

        /// <summary>Locale entry key is the id’s <c>0xXXXXXXXX</c> form.</summary>
        public static string ToLocaleKey(WEBuiltinUpdateGroups group)
            => WEUpdateGroupIdFormatting.ToXmlHex((uint)group);

        public static string ToLocaleKey(uint groupId)
            => WEUpdateGroupIdFormatting.ToXmlHex(groupId);

        /// <summary>
        /// Registers every enum member. Caller must already own ns <see cref="WEUpdateGroupRegistry.NamespaceWe"/>.
        /// <see cref="WEBuiltinUpdateGroups.DayNightEffect"/> is refreshed by <see cref="WEDayNightEffectObserverSystem"/>;
        /// <see cref="WEBuiltinUpdateGroups.CalendarClockMinute"/> / <see cref="WEBuiltinUpdateGroups.CalendarDate"/> by <see cref="WECalendarObserverSystem"/>;
        /// <see cref="WEBuiltinUpdateGroups.GameLocale"/> / <see cref="WEBuiltinUpdateGroups.WeFormatCulture"/> via dictionary / settings hooks (FNMAP-obs-0x02);
        /// City live stats by <see cref="WECityLiveStatsObserverSystem"/>; city config apply paths by <see cref="WECityConfigRefreshPatches"/> (FNMAP-obs-0x03);
        /// <see cref="WEBuiltinUpdateGroups.LoadedMods"/> via Paradox playset hook + <c>WEModuleFn.ClearModuleStates</c> (FNMAP-obs-0x04);
        /// <see cref="WEBuiltinUpdateGroups.SimulationFrame"/> by <see cref="WESimulationFrameObserverSystem"/> (FNMAP-obs-0x05);
        /// Route <see cref="WEBuiltinUpdateGroups.RouteNumber"/> / <see cref="WEBuiltinUpdateGroups.RouteWaypoints"/> /
        /// <see cref="WEBuiltinUpdateGroups.RouteColor"/> globally;
        /// <see cref="WEBuiltinUpdateGroups.RouteDestination"/> by vehicle Target + topology (FNMAP-obs-0x10);
        /// other ids rely on callers invoking <c>RefreshGroup</c> / future observers.
        /// </summary>
        public static void RegisterBuiltins(Assembly weAssembly)
        {
            if (weAssembly == null) return;
            foreach (WEBuiltinUpdateGroups group in Enum.GetValues(typeof(WEBuiltinUpdateGroups)))
            {
                var id = (uint)group;
                WEUpdateGroupRegistry.RegisterGroup(weAssembly, id, ToLocaleKey(id));
            }
        }
    }
}
