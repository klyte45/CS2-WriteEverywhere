# 08 — Appendix: Builtin formulae → suggested update groups

Source of truth for suggestions: `[WEFormula(..., RequiredUpdateGroups = [...])]` on methods under `BelzontWE/BuiltinFn/`. The Update Groups UI **union suggestions** button collects these; they are **not** auto-applied to layouts (see [01](01-concepts.md), [06](06-registering-formulae.md)).

Empty **Suggested groups** means the attribute has no `RequiredUpdateGroups` — that method alone does not contribute freeze membership via annotation.

Group ids live in `WEBuiltinUpdateGroups` (ns `0x0000`). Band rules: [02](02-update-group-ids.md), [07](07-when-to-refresh-builtins.md).

## Group id quick reference (used below)

| Enum                  | Id (hex)     | Band                                                                                   |
| --------------------- | ------------ | -------------------------------------------------------------------------------------- |
| `NeverUpdating`       | `0x00000000` | systemwide (`0x00`) — membership only; **no-op as freezer if mixed with other groups** |
| `CalendarClockMinute` | `0x00000101` | systemwide                                                                             |
| `CalendarDate`        | `0x00000102` | systemwide                                                                             |
| `GameLocale`          | `0x00000201` | systemwide                                                                             |
| `WeFormatCulture`     | `0x00000202` | systemwide                                                                             |
| `CityLeftHandTraffic` | `0x00000301` | systemwide                                                                             |
| `LoadedMods`          | `0x00000401` | systemwide                                                                             |
| `SimulationFrame`     | `0x00000501` | systemwide                                                                             |
| `DayNightEffect`      | `0x00000601` | systemwide                                                                             |
| `RouteNumber`         | `0x00001001` | overridable                                                                            |
| `RouteWaypoints`      | `0x00001002` | overridable                                                                            |
| `RouteDestination`    | `0x00001003` | overridable                                                                            |
| `VehicleTarget`       | `0x00001101` | overridable                                                                            |
| `VehicleIdentity`     | `0x00001102` | overridable                                                                            |
| `VehicleConsist`      | `0x00001103` | overridable                                                                            |
| `VehicleAssignedLine` | `0x00001104` | overridable                                                                            |
| `BuildingAddress`     | `0x00001201` | overridable                                                                            |
| `BuildingMainRenter`  | `0x00001202` | overridable                                                                            |
| `CompanyTradeCost`    | `0x00001301` | overridable                                                                            |
| `RoadNodeExtraData`   | `0x00001401` | overridable                                                                            |
| `RoadAggregation`     | `0x00001402` | overridable                                                                            |
| `AttachedParentNet`   | `0x00001403` | overridable                                                                            |
| `EntityDisplayName`   | `0x00001501` | overridable                                                                            |
| `MeshColorChannels`   | `0x00001502` | overridable                                                                            |

*(Catalog members not referenced by any builtin attribute today — e.g. most `City`* live-stats ids, `RouteColor` — are omitted from this table.)*

---

## `WEAttachedFn.cs`

Sidewalk offset for attached net objects. LHT is global city config; parent edge is entity-scoped.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetOffsetForNearestSidewalk` | `float3` | `AttachedParentNet`, `CityLeftHandTraffic` |

---

## `WEBuildingFn.cs`

Address / renter helpers. Prefer subject Refresh on the building when bypassing WE observers.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetBuildingRoad` | `Entity` | `BuildingAddress` |
| `GetBuildingRoadNumber` | `string` | `BuildingAddress` |
| `GetBuildingMainRenter` | `Entity` | `BuildingMainRenter` |

---

## `WECalendarFn.cs`

Clock string is minute-band; date uses calendar-day observer. Both also depend on WE format culture.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetTimeStringWeLocale` | `string` | `CalendarClockMinute`, `WeFormatCulture` |
| `GetFormattedDateWeLocale` | `string` | `CalendarDate`, `WeFormatCulture` |

---

## `WECityFn.cs`

Expose vanilla city systems for further field access in formulae. **No** `RequiredUpdateGroups` on these entry points — if you display live city fields, add membership for the matching `City`* group yourself (see catalog / observers).

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetCityConfSystem` | `CityConfigurationSystem` | *(none)* |
| `GetCitySystem` | `CitySystem` | *(none)* |

---

## `WEColorsFn.cs`

Pure color math — freeze-safe as `NeverUpdating`.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetContrastColor` | `Color` | `NeverUpdating` |
| `CastColor` | `Color` | `NeverUpdating` |
| `CastColor32` | `Color32` | `NeverUpdating` |

---

## `WEEffectsFn.cs`

Night-light sampling. Effects live under feature `0x06` (not `NeverUpdating` / `0x00`).

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetNightLight01` | `float` | `DayNightEffect` |

---

## `WEInstancingFn.cs`

Per-instance index/count from layout variables. No annotation — typically re-eval with host layout / instancing pipeline rather than PSL groups.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetCurrentIdx` | `int` | *(none)* |
| `GetCurrentCount` | `int` | *(none)* |

---

## `WELocalizationFn.cs`

Game localization dictionary. Systemwide — WE owns Refresh on locale change.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `Translate` | `string` | `GameLocale` |
| `TranslateWithArgs` | `string` | `GameLocale` |

---

## `WEModuleFn.cs`

Playset / loaded-mod enable checks (`!module` var). Cleared + refreshed when the mod set changes.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `IsModuleEnabled` | `int` | `LoadedMods` |

---

## `WENumberFormattingFn.cs`

All overloads use WE FormatCulture only (not `NeverUpdating`).

| Method | Params | Return | Suggested groups |
|--------|--------|--------|------------------|
| `To4DigitsValue` | `float` | `string` | `WeFormatCulture` |
| `To3DigitsValue` | `float` | `string` | `WeFormatCulture` |
| `To4DigitsValue` | `int` | `string` | `WeFormatCulture` |
| `To3DigitsValue` | `int` | `string` | `WeFormatCulture` |
| `To4DigitsValue` | `long` | `string` | `WeFormatCulture` |
| `To3DigitsValue` | `long` | `string` | `WeFormatCulture` |
| `To4DigitsValue` | `short` | `string` | `WeFormatCulture` |
| `To3DigitsValue` | `short` | `string` | `WeFormatCulture` |

---

## `WEParameterFn.cs`

Relative / debug variable accessors. No update-group suggestions (variable bag is layout-authored).

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `PrintVariables` | `string` | *(none)* |
| `RelVarStr1` … `RelVarStr8` | `string` | *(none)* |
| `RelVarInt1` … `RelVarInt8` | `int` | *(none)* |

---

## `WERenterFn.cs`

Company `TradeCost` buffer slots. Global slow-band observer.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetTradeCost` | `TradeCost` | `CompanyTradeCost` |
| `GetTradeCost0` | `TradeCost` | `CompanyTradeCost` |
| `GetTradeCost1` | `TradeCost` | `CompanyTradeCost` |
| `GetTradeCost2` | `TradeCost` | `CompanyTradeCost` |
| `GetTradeCost3` | `TradeCost` | `CompanyTradeCost` |
| `GetTradeCost4` | `TradeCost` | `CompanyTradeCost` |

---

## `WERoadFn.cs`

Node prop cache / aggregation. Rebuild + Refresh for node extra data is owned by WE node updater systems.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetNodePropData` | `WENodeElementCache` | `RoadNodeExtraData` |
| `GetRoadSideSegmentForProp` | `WENetNodeInformation` | `RoadNodeExtraData` |
| `GetRoadOwnSegmentForProp` | `WENetNodeInformation` | `RoadNodeExtraData` |
| `GetFromPropByTargetVar` | `WENetNodeInformation` | `RoadNodeExtraData` |
| `GetRoadAggregation` | `Entity` | `RoadAggregation` |
| `GetRoadNamingAggregate` | `Entity` | `RoadAggregation`, `EntityDisplayName` |

---

## `WERouteFn.cs`

Line / waypoint helpers. Destination name also follows display-name + locale.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetTransportLineNumber` | `string` | `RouteNumber` |
| `GetWaypointStaticDestinationName` | `string` | `RouteDestination`, `EntityDisplayName`, `GameLocale` |
| `GetWaypointStaticDestinationEntity` | `Entity` | `RouteDestination` |
| `GetNthWaypoint` | `Entity` | `RouteWaypoints` |

---

## `WEUtitlitiesFn.cs`

*(Filename spelling is historical.)* Named entity + mesh cosmetics.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetEntityName` | `string` | `EntityDisplayName`, `GameLocale` |
| `GetMainMeshColor1` | `Color` | `MeshColorChannels` |
| `GetMainMeshColor2` | `Color` | `MeshColorChannels` |
| `GetMainMeshColor3` | `Color` | `MeshColorChannels` |

---

## `WEVariablesFn.cs`

Named layout variables. No update-group suggestions.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetVariable` | `string` | *(none)* |
| `GetVariableAsInt` | `int` | *(none)* |
| `GetVariableAsFloat` | `float` | *(none)* |

---

## `WEVectorsFn.cs`

Pure vector casts — `NeverUpdating`.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `ToX00` | `float3` | `NeverUpdating` |
| `ToX11` | `float3` | `NeverUpdating` |
| `ToInt3` | `int3` | `NeverUpdating` |
| `ToFloat3` | `float3` | `NeverUpdating` |

---

## `WEVehicleFn.cs`

Vehicle-facing strings. Dynamic destination also lists `SimulationFrame` for sim-time drift; plate/serial identity is catalog-global in vanilla.

| Method | Return | Suggested groups |
|--------|--------|------------------|
| `GetTargetDestinationStatic` | `string` | `VehicleTarget`, `EntityDisplayName`, `GameLocale` |
| `GetTargetDestinationDynamic` | `string` | `VehicleTarget`, `EntityDisplayName`, `GameLocale`, `SimulationFrame` |
| `GetVehiclePlate` | `string` | `VehicleIdentity` |
| `GetVehiclePlateLine1` | `string` | `VehicleIdentity` |
| `GetVehiclePlateLine2` | `string` | `VehicleIdentity` |
| `GetTransportLineNumber` | `string` | `VehicleAssignedLine`, `RouteNumber` |
| `GetSerialNumber` | `string` | `VehicleIdentity` |
| `GetConvoyId` | `string` | `VehicleIdentity`, `VehicleConsist` |
| `GetRawCarNumber` | `int` | `VehicleConsist` |

---

## Maintenance

When adding or changing `[WEFormula]` / `RequiredUpdateGroups` on builtins, update this appendix and keep enum hex in sync with `WEBuiltinUpdateGroups.cs`.
