# Subject Refresh API

*Shipped (FNMAP-03). Bridge stays Obsolete + reverse-patch as today.*

## Rule for overloads

See [02-systemwide-vs-overridable.md](02-systemwide-vs-overridable.md):

- **Bands:** `0x0X` = **systemwide** (modules blocked); `0x1X`+ = **externally overridable**.
- **Subject overload** only when the **signal lives on the subject entity**. Derivative graphs (road→address, ConnectedRoute→line) use **city-wide** Refresh. Trade costs use dedicated city-wide **`CompanyTradeCost`** at interval **1024** (not `SimulationFrame`).

## APIs

```csharp
// UpdateGroupBridge / WEUpdateGroupSystem
void RefreshGroup(params uint[] updateGroupIds);      // → EnqueueExact (Subject Null)
void RefreshGroupByMask(uint b, uint f);              // → EnqueueMask
void RefreshGroup(Entity subject, params uint[] updateGroupIds);
void RefreshGroupByMask(Entity subject, uint b, uint f);
void UnfreezeAll();                                   // all enabled Frozen
```

Pending conditions carry `Entity Subject` (`Null` = city-wide). Unfreeze scans Frozen WE nodes with `WEUpdateGroup` + `WETextDataMain`:

| Condition | Membership id | Match |
|-----------|---------------|-------|
| `Subject == Null` | any | id / mask only |
| `Subject != Null` | city-wide catalog id | id / mask only (subject ignored) |
| `Subject != Null` | subject catalog id | `Subject == WETextDataMain.TargetEntity` (exact layout owner) |

`TargetEntity` is the **layout owner** on the WE node. There is **no** domain buffer and **no** Controller collapse at unfreeze — consist fan-out is the observer’s job (e.g. `RouteDestination` → lead + `LayoutElement` cars, skipping the controller row).

Bridge also **drops systemwide** (`0x00000XXX`) exact ids and **rejects** masks whose base is in that band.

## No freeze-time domain bind

Freeze only enables `WEFormulaeFrozen` when `WEUpdateGroup` is non-empty. Observers enqueue the **signal-bearing** subject(s); unfreeze compares each to layout owner.

**Subject-hook policy:** remaining subject-overload groups use **Harmony on setters**, **inline EnqueueExact**, or **EntityQuery-bounded observers** — not city-wide ChangeFilter ([02](02-systemwide-vs-overridable.md)).

### Typical subjects for subject-overload ids (align with [02](02-systemwide-vs-overridable.md) / [04](04-group-catalog.md))

| Group / feature | Refresh | Enqueue subject |
|-----------------|---------|-----------------|
| `RouteNumber` / `RouteWaypoints` / `RouteColor` | City-wide | — |
| `RouteDestination` | Subject | Consist **lead** + every other `LayoutElement.m_Vehicle` (skip lead in the buffer) |
| `VehicleTarget` | Subject | Vehicle |
| `VehicleIdentity` | City-wide | — (never per-vehicle) |
| `VehicleConsist` / `VehicleAssignedLine` | Subject | **Controller** lead when present |
| `BuildingAddress` | City-wide | — |
| `BuildingMainRenter` | Subject | Building |
| `CompanyTradeCost` | City-wide | Band **1024** (`EnqueueExact(CompanyTradeCost)`) — not `SimulationFrame` |
| `RoadNodeExtraData` | Subject | Net node |
| `RoadAggregation` | Subject | Edge / net with `Aggregated` |
| `AttachedParentNet` | Subject | Parent edge |
| `EntityDisplayName` / `MeshColorChannels` | Subject | Named / meshed entity |

## Interaction with propagate / UnfreezeAll

| Mechanism | Subject Refresh |
|-----------|-----------------|
| `propagateFormulaeFrozen` | Unchanged. Unfreeze disables Frozen on the **matching node only** |
| `UnfreezeAll` | Still city-wide; ignores subject |
| Editor bypass | Unchanged |

## Systemwide ids and subject overloads

If a mod calls `RefreshGroup(subject, DayNightEffect)`: the **bridge drops** systemwide ids. Prefer never calling them from modules. Internally, WE observers use city-wide `EnqueueExact`.

## Debug harness

- `debug.refreshUpdateGroupsForEntity(Entity subject, uint[] ids)`
- `debug.refreshUpdateGroupByMaskForEntity(Entity subject, uint b, uint f)`

## Compatibility

Existing global (no-subject) APIs remain. Subject overloads are additive.
