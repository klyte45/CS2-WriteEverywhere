# 07 — When to Refresh WE builtins

WE already observes many vanilla signals. From a **module**, you may Refresh **only externally overridable** builtins (feature **`0x10`+**: route / vehicle / building / company / road / name / mesh) when you mutate that data **without** going through a path WE already hooks.

Do **not** treat WE feature bands as “global vs entity.” The split is:

| Band | Features | Meaning |
|------|----------|---------|
| **Systemwide** | `0x0X` (`0x00`–`0x0F`) | WE-owned; observers only |
| **Externally overridable** | `0x1X`+ | Modules may Refresh when they bypass vanilla/WE writers |

Whether you use the city-wide or subject `RefreshGroup` overload is a **per-id API choice** (documented below), not the meaning of the band.

## Systemwide — features `0x00`–`0x0F` (blocked)

Ids in **`0x00000XXX`**. The bridge **ignores** exact `RefreshGroup` for those ids and **rejects** any `RefreshGroupByMask` whose base lies in that band.

| Feature | Examples | Module Refresh |
|---------|----------|----------------|
| `0x00` NeverUpdating | `0x00000000` only | **Blocked** — membership only |
| `0x01` Calendar | CalendarClockMinute / Date | **Blocked** |
| `0x02` Locale | GameLocale / WeFormatCulture | **Blocked** |
| `0x03` City | CityName, LHT, money, … | **Blocked** |
| `0x04` Module | LoadedMods | **Blocked** |
| `0x05` Simulation | SimulationFrame | **Blocked** |
| `0x06` Effects | DayNightEffect (`0x00000601`) | **Blocked** — WE observers only |
| `0x07`–`0x0F` | reserved | **Blocked** |

`NeverUpdating` (`0x00000000`) stays membership-only and is never an unfreeze target (also covered by the systemwide filter). Mixed with other memberships it is effectively a **no-op for keeping frozen** — other ids still unfreeze normally; it does not block them (see [01](01-concepts.md) §D).

If your mod changes city name / locale / etc., rely on vanilla + WE observers — do **not** call the bridge for those ids.

## Externally overridable — route / vehicle

| Id | Hex | Refresh overload | Subject (if used) | Refresh when… |
|----|-----|------------------|-------------------|---------------|
| RouteNumber | `0x00001001` | City-wide | — | You renumber a line without Creating a new route entity |
| RouteWaypoints | `0x00001002` | City-wide | — | You edit stop lists without vanilla topology tags |
| RouteDestination | `0x00001003` | Prefer subject; WE may also enqueue city-wide on topology | **Vehicle** (layout target) | You set target without `Target`+`Updated` WE observes |
| RouteColor | `0x00001004` | City-wide | — | You recolor without `ColorUpdated` |
| VehicleTarget | `0x00001101` | Subject | Vehicle | Same as destination / target writes WE missed |
| VehicleIdentity | `0x00001102` | City-wide | — | You change plate/serial (vanilla never does per vehicle) |
| VehicleConsist | `0x00001103` | Subject | Lead / controller as layout target | You rebuild `LayoutElement` outside WE’s observer |
| VehicleAssignedLine | `0x00001104` | Subject | Vehicle | You change `CurrentRoute` without Created/Updated WE sees |

## Externally overridable — building / company / road / name / mesh

| Id | Hex | Refresh overload | Subject (if used) | Refresh when… |
|----|-----|------------------|-------------------|---------------|
| BuildingAddress | `0x00001201` | City-wide | — | Curve-only / custom addressing without `RoadConnectionUpdated` / agg fan-out |
| BuildingMainRenter | `0x00001202` | Subject | Building | You mutate `Renter` without `RentersUpdated` (e.g. known tourist gap) |
| CompanyTradeCost | `0x00001301` | City-wide | — | Immediate price unfreeze outside WE’s interval band |
| RoadNodeExtraData | `0x00001401` | Subject | **Net node** | You rewrite node cache WE owns — prefer letting WE rebuild; Refresh if you bypass |
| RoadAggregation | `0x00001402` | Subject | **Edge** | You rewrite `Aggregated` without AggregateSystem Updated |
| AttachedParentNet | `0x00001403` | Subject | **Parent edge** | You change attach parent / curve / composition without Mod3/4 tags |
| EntityDisplayName | `0x00001501` | Subject | Named entity (Controller remapped) | You rename **without** `NameSystem.SetCustomName` |
| MeshColorChannels | `0x00001502` | Subject | Meshed entity | You write `MeshColor` without MeshColorSystem’s update path |

## Practical module policy

1. Prefer fixing your write path so vanilla/WE observers fire.  
2. If you must bypass, Refresh only an **overridable** builtin (`0x1X`+) with the overload listed above.  
3. For brand-new data only your mod owns, use **your namespace** groups ([04](04-registering-groups.md)) instead of overloading WE builtins.
