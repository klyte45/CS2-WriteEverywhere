# Group catalog (proposed WE builtins)

Ids under ns `0x0000`. Format: `0x00FFEE` = feature `FF`, event `EE`. Locale key = same hex string.

**Band:** Systemwide (`0x0X`) vs externally overridable (`0x1X+`) — [02](02-systemwide-vs-overridable.md).  
**Refresh:** City-wide vs subject overload (per id; not the band name).  
**Observer:** where an automatic check / hook may live (design only).

> Column legacy: older drafts used “Scope G/E” for both axes. Prefer **Band** + **Refresh** going forward.

---

## Feature `0x00` — NeverUpdating only

| Enum name (proposed) | Id | Scope | Domain entity | Description | Automatic check |
|----------------------|-----|-------|---------------|-------------|-----------------|
| `NeverUpdating` | `0x00000000` | G* | — | Membership that should not be unfrozen by domain observers; **suggested** for **constant-output** / pure-transform formulae ([policy](#policy-neverupdating-for-constant-output)) | **None** — never enqueue |

\*Special: not an unfreeze target. Feature `0x00` is reserved for this id alone.

---

## Feature `0x06` — Effects / lighting

| Enum name (proposed) | Id | Scope | Domain entity | Description | Automatic check |
|----------------------|-----|-------|---------------|-------------|-----------------|
| `DayNightEffect` | `0x00000601` | G | — | Planetary night-light on/off (`intensity > 0.5`) | **Exists:** `WEDayNightEffectObserverSystem` after `LightingSystem` / PreCulling; interval **128** |

`0x00000600` reserved (feature base). Further Effects events → `0x02`+.

---

## Feature `0x01` — Calendar

| Enum name | Id | Scope | Domain | Description | Automatic check |
|-----------|-----|-------|--------|-------------|-----------------|
| `CalendarClockMinute` | `0x00000101` | G | — | Displayed clock string changes (minute-resolution TOD) | Poll `TimeSystem.normalizedTime` minute bucket @ **`GetUpdateInterval` 64**; enqueue on change only. **Not** EffectFlagSystem day/night. |
| `CalendarDate` | `0x00000102` | G | — | Formatted date / calendar day changes | Same observer; poll `TimeSystem.GetCurrentDateTime()` date components |

`0x00000100` reserved (feature base; do not register as membership).

**Note:** Continuous clock is a poor PSL fit if updated every frame — prefer minute (or configurable) band; see [06](06-research-gaps.md).

---

## Feature `0x02` — Locale / culture

| Enum name | Id | Scope | Domain | Description | Automatic check |
|-----------|-----|-------|--------|-------------|-----------------|
| `GameLocale` | `0x00000201` | G | — | Game localization dictionary / active locale | Subscribe `LocalizationManager.onActiveDictionaryChanged` |
| `WeFormatCulture` | `0x00000202` | G | — | WE `FormatCulture` / number+date format settings | Hook WE settings / `WEModData` culture change |

---

## Feature `0x03` — City (config + live stats)

One id per setting / stat. **Do not** add catch-all “misc” events — add a new event when a new field is needed.

| Enum name | Id | Scope | Domain | Description | Automatic check |
|-----------|-----|-------|--------|-------------|-----------------|
| `CityLeftHandTraffic` | `0x00000301` | G | — | `CityConfigurationSystem.leftHandTraffic` (vanilla often fixed in-session; **still annotate** — mods may Refresh) | Optional low-rate poll; primarily **mod / settings Refresh** |
| `CityName` | `0x00000302` | G | — | `cityName` / `overrideCityName` | City rename UI / settings apply |
| `CityTheme` | `0x00000303` | G | — | `defaultTheme` / `overrideThemeName` / loaded theme | Theme override / map load |
| `CityNaturalDisasters` | `0x00000304` | G | — | `naturalDisasters` (+ override) | Settings apply |
| `CityUnlockAll` | `0x00000305` | G | — | `unlockAll` (+ override) | Settings / cheat apply |
| `CityUnlimitedMoney` | `0x00000306` | G | — | `unlimitedMoney` (+ override) | Settings / cheat apply |
| `CityUnlockMapTiles` | `0x00000307` | G | — | `unlockMapTiles` (+ override) | Settings / cheat apply |
| `CityPopulation` | `0x00000308` | G | — | `Population` on `CitySystem.City` entity | Poll population (or band with `SimulationFrame` if displayed live) |
| `CityMoney` | `0x00000309` | G | — | `CitySystem.moneyAmount` (`PlayerMoney`) | Poll / economy tick |
| `CityXP` | `0x0000030A` | G | — | `CitySystem.XP` | Poll / XP gain |

`0x00000300` reserved (feature base). Further city fields → next free event (`0x0B`…).

**Getters:** `WECityFn.GetCityConfSystem` / `GetCitySystem` stay **unannotated**; formulae that *read* a property (today via system return, or future helpers) take the matching id above.

---

## Feature `0x04` — Module

| Enum name | Id | Scope | Domain | Description | Automatic check |
|-----------|-----|-------|--------|-------------|-----------------|
| `LoadedMods` | `0x00000401` | G | — | Loaded executable mod set (`WEModuleFn` cache) | Playset / mod status changed (WE already hooks Paradox playset in `WriteEverywhereCS2Mod`); clear `moduleStates` cache + Refresh |

---

## Feature `0x05` — Simulation (global tick)

| Enum name | Id | Scope | Domain | Description | Automatic check |
|-----------|-----|-------|--------|-------------|-----------------|
| `SimulationFrame` | `0x00000501` | G | — | City-wide unfreeze driven by `SimulationSystem.frameIndex` (for values that evolve with sim, e.g. **dynamic destination** text) | Observer: `GetUpdateInterval` **32** (power-of-2; **forbid 1**). See [07 interval policy](07-observer-placement/00-README.md). |

`0x00000500` reserved (feature base; do not register as membership).

**Consumers:** `GetTargetDestinationDynamic` (and any future “live while simulating” destination / blinds helpers). Pair with subject-overload `VehicleTarget` / name groups — this flag covers sim-time progression when no discrete Target/Name event fired.

---

## Feature `0x10` — Route (mixed scope)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `RouteNumber` | `0x00001001` | City-wide |  — | `RouteNumber.m_Number` | Created after `Routes.InitializeSystem`; mid-life → mod city-wide Refresh |
| `RouteWaypoints` | `0x00001002` | City-wide |  — | Connected waypoints / stop list topology | Topology Created/Updated drain (global enqueue) |
| `RouteDestination` | `0x00001003` | Subject |  **Vehicle** (lead + cars) | Next-stop / blinds text driven by vehicle `Target` | Vehicle `Target` Updated → enqueue lead + `LayoutElement` cars (skip controller row); topology may also global-enqueue |
| `RouteColor` | `0x00001004` | City-wide |  — | Line color | `ColorUpdated` → city-wide Refresh |

**Why mixed:** number / waypoints / color are rare and graph-derivative (ConnectedRoute, stops, tools) — entity binders cost more than they save. Destination that tracks **this vehicle’s Target** is true E.

**Extensibility:** Mods that rewrite blinds without Target/topology still call `RefreshGroup(vehicle, RouteDestination)` or global `RouteWaypoints` as appropriate.

---

## Feature `0x11` — Vehicle (overridable)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `VehicleTarget` | `0x00001101` | E | Vehicle | `Target` / owner-based destination strings | `Target` component changes on vehicle |
| `VehicleIdentity` | `0x00001102` | City-wide |  — | Plate / serial / convoy id (vanilla never changes per vehicle) | **No first-party observer** — mod / rare Refresh via **global** `RefreshGroup(VehicleIdentity)` |
| `VehicleConsist` | `0x00001103` | E | Controller vehicle | `LayoutElement` / car number | Consist composition; domain = `Controller` lead when present |
| `VehicleAssignedLine` | `0x00001104` | E | **Vehicle** (Controller lead) | Vehicle’s transport line | **`CurrentRoute` mutation** on the vehicle (add/remove/change) |

Displayed line **number** string also depends on global `RouteNumber` when the route is renumbered.

---

## Feature `0x12` — Building (mixed scope)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `BuildingAddress` | `0x00001201` | City-wide |  — | Road link + house number (`BuildingUtils.GetAddress`) | Road / aggregate / numbering changes (derivative — not on building) |
| `BuildingMainRenter` | `0x00001202` | E | Building | `Renter` buffer `[0]` | Renter occupancy on **that** building |

---

## Feature `0x13` — Company / renter (global slow band)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `CompanyTradeCost` | `0x00001301` | City-wide |  — | Trade cost buffer slots | Global observer: `GetUpdateInterval` **1024** → `EnqueueExact(CompanyTradeCost)`. Keep the id (do not fold into `SimulationFrame`). Avoid city-wide E ChangeFilter. |

---

## Feature `0x14` — Road / net (overridable)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `RoadNodeExtraData` | `0x00001401` | E | Net node (Owner of prop) | `WENetNodeInformation` / prop side cache | `WENodeExtraDataUpdater` rebuild for that node |
| `RoadAggregation` | `0x00001402` | E | Edge / net entity | `Aggregated.m_Aggregate` | Aggregation membership on that entity |
| `AttachedParentNet` | `0x00001403` | E | Attached parent edge | Parent curve/composition for sidewalk offset | Net composition / attach curve on parent; also LHT via **global** `CityLeftHandTraffic` |

---

## Feature `0x15` — Named entity / mesh cosmetics (overridable)

| Enum name | Id | Scope | Domain entity | Description | Automatic check |
|-----------|-----|-------|---------------|-------------|-----------------|
| `EntityDisplayName` | `0x00001501` | E | Named entity | `NameSystem` + translate | Name change on **that** entity / locale (also suggest `GameLocale`) |
| `MeshColorChannels` | `0x00001502` | E | Meshed entity | `MeshColor` channels 0–2 | Mesh color updates on **that** entity |

---

## Policy: `NeverUpdating` for constant-output

Suggest **`NeverUpdating` (`0`)** on methods whose output is a **pure / constant transform of their inputs** (no independent world domain of their own):

| Pattern | Examples | Suggested group |
|---------|----------|-----------------|
| Pure color / vector / cast helpers | `GetContrastColor`, `CastColor*`, `ToFloat3`, … | `NeverUpdating` |
| Formula is **only** such helpers (+ literals) | Contrast of a fixed color literal | Membership is only `0` → value stays the same until author edits |

Union still applies: if the expression also calls a domain method (`RouteNumber`, LHT, …), those groups join the buffer; `NeverUpdating` never gets enqueued by observers.

Do **not** substitute `NeverUpdating` for domain groups that look “usually static” in vanilla (`CityLeftHandTraffic`, `VehicleIdentity`, route destination / blinds, etc.). Keep the domain id so **other mods** can Refresh when they make the value dynamic.

## Not registered as Refresh groups

| Concern | Guidance |
|---------|----------|
| Pure transforms (`WEColorsFn`, `WEVectorsFn`) | Suggest **`NeverUpdating`** (see policy above) — not “no group” |
| `WENumberFormattingFn` | Always **`WeFormatCulture`** |
| `WEParameterFn` / `WEVariablesFn` / `WEInstancingFn` | Layout-author / instance expand — editor dirty, **not** RefreshGroup |
| `WECityFn.GetCity*System` | Returns system singleton — **no** group on the getter; property consumers use specific `City*` events (`CityName`, `CityPopulation`, …) |

---

## Registration order (FNMAP-01)

1. Keep `NeverUpdating`, `DayNightEffect`.
2. Add remaining enum members with **exact** hex values above.
3. `RegisterBuiltins` already enumerates all enum values.
4. i18n `updateGroups_builtin_entries.txt` one row per id.
