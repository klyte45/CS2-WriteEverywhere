# Entity-scoped Refresh API

*Shipped (FNMAP-03). Bridge stays Obsolete + reverse-patch as today.*

## Rule for E vs G

See [02-global-vs-entity-bounded.md](02-global-vs-entity-bounded.md): **E** only when the **signal lives on the subject entity**. Derivative graphs (road→address, ConnectedRoute→line) are **G**. Trade costs use dedicated global **`CompanyTradeCost`** at interval **1024** (not `SimulationFrame`).

## APIs

```csharp
// UpdateGroupBridge / WEUpdateGroupSystem
void RefreshGroup(params uint[] updateGroupIds);      // → EnqueueExact (Subject Null)
void RefreshGroupByMask(uint b, uint f);              // → EnqueueMask
void RefreshGroup(Entity subject, params uint[] updateGroupIds);
void RefreshGroupByMask(Entity subject, uint b, uint f);
void UnfreezeAll();                                   // all enabled Frozen
```

Pending conditions carry `Entity Subject` (`Null` = global). Thaw scans Frozen WE nodes with `WEUpdateGroup` + `WETextDataMain`:

| Condition | Membership id scope | Match |
|-----------|---------------------|-------|
| `Subject == Null` | any | id / mask only |
| `Subject != Null` | **G** catalog | id / mask only (subject ignored) |
| `Subject != Null` | **E** catalog | `Subject == WETextDataMain.TargetEntity` (exact layout owner) |

`TargetEntity` is the **layout owner** on the WE node. There is **no** domain buffer and **no** Controller collapse at thaw — consist fan-out is the observer’s job (e.g. `RouteDestination` → lead + `LayoutElement` cars, skipping the controller row).

## No freeze-time domain bind

Freeze only enables `WEFormulaeFrozen` when `WEUpdateGroup` is non-empty. Observers enqueue the **signal-bearing** subject(s); thaw compares each to layout owner.

**E hook policy:** remaining E groups use **Harmony on setters** or **inline EnqueueExact** at the write site — not new ECS observer systems ([02](02-global-vs-entity-bounded.md)).

### Typical subjects for E ids (align with [02](02-global-vs-entity-bounded.md) / [04](04-group-catalog.md))

| Group / feature | Scope | Enqueue subject |
|-----------------|-------|-----------------|
| `RouteNumber` / `RouteWaypoints` / `RouteColor` | **G** | — (global) |
| `RouteDestination` | **E** | Consist **lead** + every other `LayoutElement.m_Vehicle` (skip lead in the buffer) |
| `VehicleTarget` | **E** | Vehicle |
| `VehicleIdentity` | **G** | — (global Refresh; never per-vehicle) |
| `VehicleConsist` / `VehicleAssignedLine` | **E** | **Controller** lead when present |
| `BuildingAddress` | **G** | — |
| `BuildingMainRenter` | **E** | Building |
| `CompanyTradeCost` | **G** | Global band **1024** (`EnqueueExact(CompanyTradeCost)`) — not `SimulationFrame` |
| `RoadNodeExtraData` | **E** | Net node |
| `RoadAggregation` | **E** | Edge / net with `Aggregated` |
| `AttachedParentNet` | **E** | Parent edge |
| `EntityDisplayName` / `MeshColorChannels` | **E** | Named / meshed entity |

## Interaction with propagate / UnfreezeAll

| Mechanism | Entity Refresh |
|-----------|----------------|
| `propagateFormulaeFrozen` | Unchanged. Thaw disables Frozen on the **matching node only** |
| `UnfreezeAll` | Still global; ignores subject |
| Editor bypass | Unchanged |

## Global groups and Entity overloads

If a mod calls `RefreshGroup(subject, DayNightEffect)` (catalog-G): thaw **ignores subject** for that id (global match). Prefer the global overload for G ids.

## Debug harness

- `debug.refreshUpdateGroupsForEntity(Entity subject, uint[] ids)`
- `debug.refreshUpdateGroupByMaskForEntity(Entity subject, uint b, uint f)`

## Compatibility

Old saves may still carry a leftover `WEUpdateGroupDomain` buffer from earlier FNMAP builds; it is unused. Entity thaw always uses layout owner.
