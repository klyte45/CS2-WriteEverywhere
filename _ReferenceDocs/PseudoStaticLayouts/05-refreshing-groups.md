# 05 — Refreshing groups

Call Refresh **after** the data your formulae read is updated. Unfreeze is drained at EndFrame; same-frame enqueue is correct.

## City-wide Refresh (no subject)

Use when any layout listing the id should unfreeze (settings, shared tables, rare renumbers).

```csharp
WEUpdateGroupBridge.RefreshGroup(MyUpdateGroups.FuelPriceTable);

// Several ids in one enqueue:
WEUpdateGroupBridge.RefreshGroup(
    MyUpdateGroups.FuelPriceTable,
    MyUpdateGroups.StationBoardClock);
```

## Subject Refresh

Use when only layouts whose **`WETextDataMain.TargetEntity`** equals the mutated entity should unfreeze.

```csharp
Entity building = /* the property / vehicle / edge / … */;
WEUpdateGroupBridge.RefreshGroup(building, MyUpdateGroups.MyBuildingSignal);
```

### Subject rules of thumb

| Formula reads… | Subject to pass |
|----------------|-----------------|
| Component on the layout target | That same entity |
| Data on a related entity (e.g. company on a building) | The entity stored as layout target **if** authors bind the layout to that company; otherwise document the expected TargetEntity |
| Consist / multi-car vehicle | Often the **controller / lead** — match whatever authors set as TargetEntity (some overridable WE vehicle ids fan-out; your groups do not unless you enqueue each car) |

Wrong subject → layouts stay frozen (silent miss). Prefer city-wide Refresh only when entity attribution is impossible.

## Mask Refresh

Unfreeze every registered event under the same ns+feature:

```csharp
const uint FamilyMask = 0xFFFFFF00u;
uint featureBase = ((uint)UpdateGroupNamespace << 16) | (0x02u << 8); // feature 0x02, event 0
WEUpdateGroupBridge.RefreshGroupByMask(featureBase, FamilyMask);
WEUpdateGroupBridge.RefreshGroupByMask(building, featureBase, FamilyMask);
```

Prefer exact ids unless you intentionally version many events under one feature.

WE rejects mask unfreeze when:

- `f == 0`, or  
- `(0 & f) == b` (would match `NeverUpdating`), or  
- `b` lies in the **systemwide** band **`0x00000XXX`** (features `0x00`–`0x0F`).

Exact `RefreshGroup` via the bridge also **drops** systemwide ids (WE observers still enqueue them internally). See [07](07-when-to-refresh-builtins.md).

## Refreshing WE builtins from a module

Only **externally overridable** builtins (feature **`0x10`+**) may be Refreshed from modules — see [07](07-when-to-refresh-builtins.md).

Examples:

```csharp
// City-wide overload — line color / identity-style signals
WEUpdateGroupBridge.RefreshGroup(0x00001004u); // RouteColor
WEUpdateGroupBridge.RefreshGroup(0x00001102u); // VehicleIdentity

// Subject overload — subject must equal layout TargetEntity
WEUpdateGroupBridge.RefreshGroup(vehicleEntity, 0x00001101u); // VehicleTarget
WEUpdateGroupBridge.RefreshGroup(buildingEntity, 0x00001202u); // BuildingMainRenter

// BLOCKED at bridge (systemwide 0x0X — ignored / no-op + warning):
// WEUpdateGroupBridge.RefreshGroup(0x00000302u); // CityName
// WEUpdateGroupBridge.RefreshGroupByMask(0x00000100u, 0xFFFFFF00u); // Calendar family
```

You do **not** register WE builtins; only Refresh overridable ones.

## Timing tips

| Situation | Advice |
|-----------|--------|
| UI button / Harmony postfix after a setter | Refresh in the postfix (`bool __runOriginal` if you patch; run **last** if you need to observe other mods) |
| Burst / job write | Refresh on the main thread after the job completes (or use an ECS observer in your mod) |
| ECB deferred write | Refresh after the barrier that applies the ECB, or next frame |

## What not to do

- Do not Refresh every frame “to be safe” — that defeats PSL.
- Do not use subject Refresh as a substitute for fixing TargetEntity on the layout.
- Do not Refresh systemwide (`0x0X`) WE ids — the bridge blocks them.
- Do not assume WE will notice your private `Dictionary` / file cache — only Refresh calls (and WE’s own observers) unfreeze.
