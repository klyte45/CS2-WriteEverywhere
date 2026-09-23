# Formula → groups matrix

Source: `BelzontWE/BuiltinFn/*.cs` (`[WEFormula]` only).  
Group ids: [04-group-catalog.md](04-group-catalog.md).  
**Domain entity:** entity stored for subject-overload unfreeze at freeze (see [03](03-entity-refresh-api.md)).

Legend for **Suggested groups:** empty = none / do not autosuggest Refresh membership. Pure / constant-output helpers suggest **`NeverUpdating`** ([04](04-group-catalog.md) policy). Domain groups stay even when vanilla looks usually-static (mods may Refresh).

---

## Forward: method → groups

### WEAttachedFn

| Method | Returns | Suggested groups | Domain entity | Change drivers |
|--------|---------|------------------|---------------|----------------|
| `GetOffsetForNearestSidewalk` | `float3` | `AttachedParentNet`, `CityLeftHandTraffic` | Parent net edge (`Attached.m_Parent`) | Parent curve/composition/lanes; LHT (mods may Refresh) |

### WEBuildingFn

| Method | Returns | Suggested groups | Domain entity | Change drivers |
|--------|---------|------------------|---------------|----------------|
| `GetBuildingRoad` | `Entity` | `BuildingAddress` | Building (arg) | Address road link |
| `GetBuildingRoadNumber` | `string` | `BuildingAddress` | Building | House number |
| `GetBuildingMainRenter` | `Entity` | `BuildingMainRenter` | Building | Renter[0] |

### WECalendarFn

| Method | Returns | Suggested groups | Domain | Change drivers |
|--------|---------|------------------|--------|----------------|
| `GetTimeStringWeLocale` | `string` | `CalendarClockMinute`, `WeFormatCulture` | — | TOD minute; culture AM/PM |
| `GetFormattedDateWeLocale` | `string` | `CalendarDate`, `WeFormatCulture` | — | Calendar day; date format / culture |

### WECityFn

| Method | Returns | Suggested groups | Notes |
|--------|---------|------------------|-------|
| `GetCityConfSystem` | `CityConfigurationSystem` | *(none)* | Returns system; consumers of a **specific** field use that field’s id (`CityLeftHandTraffic`, `CityName`, …) — never a misc bucket |
| `GetCitySystem` | `CitySystem` | *(none)* | Same (`CityPopulation`, `CityMoney`, `CityXP`, …) |

### WEColorsFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `GetContrastColor` | `Color` | `NeverUpdating` |
| `CastColor` | `Color` | `NeverUpdating` |
| `CastColor32` | `Color32` | `NeverUpdating` |

### WEEffectsFn

| Method | Returns | Suggested groups | Notes |
|--------|---------|------------------|-------|
| `GetNightLight01` | `float` | **`DayNightEffect`** (already annotated) | Observer exists |

### WEInstancingFn

| Method | Returns | Suggested groups | Notes |
|--------|---------|------------------|-------|
| `GetCurrentIdx` | `int` | *(none)* | Vars `$idx` — layout expand |
| `GetCurrentCount` | `int` | *(none)* | Vars `$ct` |

### WELocalizationFn

| Method | Returns | Suggested groups | Domain |
|--------|---------|------------------|--------|
| `Translate` | `string` | `GameLocale` | — |
| `TranslateWithArgs` | `string` | `GameLocale` | — (+ vars not via Refresh) |

### WEModuleFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `IsModuleEnabled` | `int` | `LoadedMods` |

### WENumberFormattingFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `To4DigitsValue` / `To3DigitsValue` (`float`/`int`/`long`/`short`) ×8 | `string` | `WeFormatCulture` |

### WEParameterFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `PrintVariables` | `string` | *(none)* |
| `RelVarStr1`…`RelVarStr8` | `string` | *(none)* |
| `RelVarInt1`…`RelVarInt8` | `int` | *(none)* |

### WERenterFn

| Method | Returns | Suggested groups | Domain entity |
|--------|---------|------------------|---------------|
| `GetTradeCost` | `TradeCost` | `CompanyTradeCost` | Entity with `TradeCost` (arg) |
| `GetTradeCost0`…`GetTradeCost4` | `TradeCost` | `CompanyTradeCost` | Same |

### WERoadFn

| Method | Returns | Suggested groups | Domain entity |
|--------|---------|------------------|---------------|
| `GetNodePropData` | `WENodeElementCache` | `RoadNodeExtraData` | Owner net node |
| `GetRoadSideSegmentForProp` | `WENetNodeInformation` | `RoadNodeExtraData` | Owner net node |
| `GetRoadOwnSegmentForProp` | `WENetNodeInformation` | `RoadNodeExtraData` | Owner net node |
| `GetFromPropByTargetVar` | `WENetNodeInformation` | `RoadNodeExtraData` | Owner net node |
| `GetRoadAggregation` | `Entity` | `RoadAggregation` | Net/edge arg |

### WERouteFn

| Method | Returns | Suggested groups | Domain entity |
|--------|---------|------------------|---------------|
| `GetTransportLineNumber` | `string` | `RouteNumber` | Route (arg) |
| `GetWaypointStaticDestinationName` | `string` | `RouteDestination`, `EntityDisplayName`, `GameLocale` | Destination root (and/or route); name/blinds may be mod-dynamic → Refresh `RouteDestination` / name |
| `GetWaypointStaticDestinationEntity` | `Entity` | `RouteDestination` | Resolved destination entity |
| `GetNthWaypoint` | `Entity` | `RouteWaypoints` | Entity holding `ConnectedRoute` (arg) |

### WEUtitlitiesFn

| Method | Returns | Suggested groups | Domain entity |
|--------|---------|------------------|---------------|
| `GetEntityName` | `string` | `EntityDisplayName`, `GameLocale` | Named entity (arg) |
| `GetMainMeshColor1` | `Color` | `MeshColorChannels` | Meshed entity |
| `GetMainMeshColor2` | `Color` | `MeshColorChannels` | Meshed entity |
| `GetMainMeshColor3` | `Color` | `MeshColorChannels` | Meshed entity |

### WEVehicleFn

| Method | Returns | Suggested groups | Domain entity |
|--------|---------|------------------|---------------|
| `GetTargetDestinationStatic` | `string` | `VehicleTarget`, `EntityDisplayName`, `GameLocale` | Vehicle; name subject may be Target/Owner |
| `GetTargetDestinationDynamic` | `string` | `VehicleTarget`, `EntityDisplayName`, `GameLocale`, **`SimulationFrame`** | Same + **global** sim-frame tick (live destination while simulating; binding may swap) |
| `GetVehiclePlate` | `string` | `VehicleIdentity` | Vehicle |
| `GetVehiclePlateLine1` | `string` | `VehicleIdentity` | Vehicle |
| `GetVehiclePlateLine2` | `string` | `VehicleIdentity` | Vehicle |
| `GetTransportLineNumber` | `string` | `VehicleAssignedLine`, `RouteNumber` | **Route** (via Target→Owner) |
| `GetSerialNumber` | `string` | `VehicleIdentity` | Vehicle |
| `GetConvoyId` | `string` | `VehicleIdentity`, `VehicleConsist` | Controller vehicle |
| `GetRawCarNumber` | `int` | `VehicleConsist` | Controller vehicle |

### WEVariablesFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `GetVariable` / `GetVariableAsInt` / `GetVariableAsFloat` | * | *(none)* |

### WEVectorsFn

| Method | Returns | Suggested groups |
|--------|---------|------------------|
| `ToX00` / `ToX11` / `ToInt3` / `ToFloat3` | * | `NeverUpdating` |

---

## Counts

| Metric | Count |
|--------|-------|
| `[WEFormula]` methods | **77** (Parameter RelVar 16 + PrintVariables; NumberFormatting 8; rest as above) |
| Methods with ≥1 suggested Refresh group | ~55 (includes pure → `NeverUpdating`) |
| Methods with none | ~22 (vars / instancing / city getters / Parameter) |
| Already annotated in code | **1** (`GetNightLight01` → `DayNightEffect`) |

---

## Reverse: group → methods

| Group id | Name | Methods |
|----------|------|---------|
| `0x00000000` | NeverUpdating | `WEColorsFn.*`, `WEVectorsFn.*`; alone-in-formula → constant output |
| `0x00000601` | DayNightEffect | `WEEffectsFn.GetNightLight01` |
| `0x00000101` | CalendarClockMinute | `WECalendarFn.GetTimeStringWeLocale` |
| `0x00000102` | CalendarDate | `WECalendarFn.GetFormattedDateWeLocale` |
| `0x00000201` | GameLocale | `Translate*`, `GetEntityName`, destination name formulae, … |
| `0x00000202` | WeFormatCulture | Calendar formatters; **`WENumberFormattingFn`** (all 8) |
| `0x00000301` | CityLeftHandTraffic | `GetOffsetForNearestSidewalk` |
| `0x00000302` | CityName | *(no dedicated builtin yet — for `cityName` / override readers)* |
| `0x00000303` | CityTheme | *(reserved for theme readers)* |
| `0x00000304` | CityNaturalDisasters | *(reserved)* |
| `0x00000305` | CityUnlockAll | *(reserved)* |
| `0x00000306` | CityUnlimitedMoney | *(reserved)* |
| `0x00000307` | CityUnlockMapTiles | *(reserved)* |
| `0x00000308` | CityPopulation | *(reserved for Population on City entity)* |
| `0x00000309` | CityMoney | *(reserved for `moneyAmount`)* |
| `0x0000030A` | CityXP | *(reserved for `XP`)* |
| `0x00000401` | LoadedMods | `WEModuleFn.IsModuleEnabled` |
| `0x00000501` | SimulationFrame | `GetTargetDestinationDynamic` |
| `0x00001001` | RouteNumber | `WERouteFn.GetTransportLineNumber`; `WEVehicleFn.GetTransportLineNumber` |
| `0x00001002` | RouteWaypoints | `GetNthWaypoint` |
| `0x00001003` | RouteDestination | `GetWaypointStaticDestination*` (incl. dynamic blinds / mod text) |
| `0x00001004` | RouteColor | *(no builtin yet — reserved for masks / future)* |
| `0x00001101` | VehicleTarget | `GetTargetDestinationStatic`; `GetTargetDestinationDynamic` |
| `0x00001102` | VehicleIdentity | Plate / serial / convoy id |
| `0x00001103` | VehicleConsist | `GetRawCarNumber`, `GetConvoyId` |
| `0x00001104` | VehicleAssignedLine | `WEVehicleFn.GetTransportLineNumber` |
| `0x00001201` | BuildingAddress | `GetBuildingRoad`, `GetBuildingRoadNumber` |
| `0x00001202` | BuildingMainRenter | `GetBuildingMainRenter` |
| `0x00001301` | CompanyTradeCost | `GetTradeCost*` |
| `0x00001401` | RoadNodeExtraData | RoadFn prop/node helpers |
| `0x00001402` | RoadAggregation | `GetRoadAggregation` |
| `0x00001403` | AttachedParentNet | `GetOffsetForNearestSidewalk` |
| `0x00001501` | EntityDisplayName | `GetEntityName`, destination names |
| `0x00001502` | MeshColorChannels | `GetMainMeshColor1/2/3` |

---

## Autosuggest notes (FNMAP-02)

- Union all groups from every formula token on the item (existing `WEUpdateGroupFormulaAnnotations`).
- **Do** autosuggest `NeverUpdating` for pure / constant-output helpers (`WEColorsFn`, `WEVectorsFn`). If that is the **only** membership after union, the displayed value stays constant until author edit.
- **Do** autosuggest domain groups even when vanilla is usually static (`CityLeftHandTraffic`, `VehicleIdentity`, `RouteDestination`, …) so mods can Refresh.
- `WENumberFormattingFn` → always **`WeFormatCulture`**.
- Dual: `GetOffsetForNearestSidewalk` → `AttachedParentNet` + `CityLeftHandTraffic`.
- Dynamic destination: always union **`SimulationFrame`** (global) with `VehicleTarget` / name / locale — Static destination does **not** get `SimulationFrame`.
- Never suggest a city “misc” group — only concrete `City*` events from [04](04-group-catalog.md).
