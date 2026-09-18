# Entity-scoped Refresh API

*Shipped (FNMAP-03). Bridge stays Obsolete + reverse-patch as today.*

## Rule for E vs G

See [02-global-vs-entity-bounded.md](02-global-vs-entity-bounded.md): **E** only when the **signal lives on the subject entity**. Derivative graphs (road→address, ConnectedRoute→line, city-scale trade costs) are **G** (or `SimulationFrame`).

## APIs

```csharp
// UpdateGroupBridge / WEUpdateGroupSystem
void RefreshGroup(params uint[] updateGroupIds);      // → EnqueueExact (Subject Null)
void RefreshGroupByMask(uint b, uint f);              // → EnqueueMask
void RefreshGroup(Entity subject, params uint[] updateGroupIds);
void RefreshGroupByMask(Entity subject, uint b, uint f);
void UnfreezeAll();                                   // all enabled Frozen
```

Pending conditions carry `Entity Subject` (`Null` = global). Thaw scans Frozen WE nodes with `WEUpdateGroup`; for E ids with `Subject != Null`, require `WEUpdateGroupDomain` row `Domain == Subject` (missing row → global-like match for that id).

## Domain buffer at freeze

On successful formulae eval that enables Frozen, for each membership id whose catalog scope is **E**, resolve domain via binder and store `WEUpdateGroupDomain` `{ GroupId, Domain }`.

### Per-id binders (summary — align with [02](02-global-vs-entity-bounded.md) / [04](04-group-catalog.md))

| Group / feature | Scope | Resolve domain from geometry |
|-----------------|-------|------------------------------|
| `RouteNumber` / `RouteWaypoints` / `RouteColor` | **G** | No domain row |
| `RouteDestination` | **E** | Transport **vehicle** (`Controller` lead when present) |
| `VehicleTarget` / `VehicleIdentity` | **E** | Vehicle (geometry / Owner hop to vehicle) |
| `VehicleConsist` / `VehicleAssignedLine` | **E** | **Controller** lead when present (`CurrentRoute` / `LayoutElement` on lead) |
| `BuildingAddress` | **G** | No domain row |
| `BuildingMainRenter` | **E** | Building |
| `CompanyTradeCost` | **G*** | No E observer; prefer `SimulationFrame` |
| `RoadNodeExtraData` | **E** | Net node (`Owner` of prop) |
| `RoadAggregation` | **E** | Edge / net with `Aggregated` |
| `AttachedParentNet` | **E** | `Attached.m_Parent` edge |
| `EntityDisplayName` / `MeshColorChannels` | **E** | Named / meshed entity (Controller remap for names when needed) |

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

Old saves without `WEUpdateGroupDomain`: entity conditions match E memberships **like global** until next freeze rebuilds rows.
