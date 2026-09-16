# Global vs entity-bounded groups

## Definitions

| Kind | Meaning | Refresh API |
|------|---------|-------------|
| **Global (G)** | A domain change can affect **any** Frozen WE node that lists the group id, city-wide | Existing `RefreshGroup` / `RefreshGroupByMask` (no Entity) |
| **Entity-bounded (E)** | A domain change is about a **subject** game entity (route, vehicle, building, …). Only WE nodes whose formulae **read that subject** should thaw | Proposed `RefreshGroup(Entity subject, …)` / `RefreshGroupByMask(Entity subject, …)` — [03](03-entity-refresh-api.md) |

Membership stays on the WE text node’s `WEUpdateGroup` buffer (unchanged). Kind is a **property of the group id / catalog**, not a bit in the id (feature band encodes it for WE builtins: `0x00`–`0x0F` global, `0x10`–`0xEF` entity-bounded by convention).

## When to use which

| Situation | Use |
|-----------|-----|
| Night light toggles | Global `DayNightEffect` |
| Player changes UI locale / WE FormatCulture | Global LocaleCulture events |
| Transport line renumbered / recolored | Entity-bounded Route + **subject = route Entity** |
| Vehicle destination / consist changes | Entity-bounded Vehicle + **subject = vehicle Entity** (or controller — see [04](04-group-catalog.md)) |
| Dynamic destination while simulating | Entity-bounded VehicleTarget **plus** global `SimulationFrame` |
| Building address changes | Entity-bounded Building + **subject = building Entity** |
| Author edits layout vars / instance count | **No RefreshGroup** — editor dirty / ForceReload / natural re-eval |

## Subject vs layout node

Formula evaluation typically receives a **geometry / target** entity (`WETextDataMain.TargetEntity` / `GetTargetEntityEffective`), which is often already the domain entity (vehicle on a bus, building for a sign).

Entity-bounded Refresh passes the **domain entity the formula reads**, which may be:

| Formula class | Typical `Entity` arg | Domain subject for thaw |
|---------------|----------------------|-------------------------|
| `WEVehicleFn.*` | Vehicle (or car in consist) | That vehicle; plate/consist may also care about `Controller` |
| `WERouteFn.GetTransportLineNumber` | Route entity | Route entity |
| `WEVehicleFn.GetTransportLineNumber` | Vehicle | **Route** owned via `Target` → Owner (not the vehicle) |
| `WEBuildingFn.*` | Building | Building |
| `WERenterFn.*` | Company / renter entity | That company entity |
| `WERoadFn.*` | Prop / net-related | Node owner or aggregation entity — see [04](04-group-catalog.md) |
| `WEUtitlitiesFn.GetEntityName` | Named entity | That entity |
| Globals (`WECalendarFn`, `WEEffectsFn`, …) | Often ignored | N/A — use global Refresh |

**Many-to-many:** one formula can list both a G and an E group (e.g. destination string → route topology **and** locale/name). Callers fire the API that matches the change; over-thaw is acceptable, under-thaw is not.

## Calling the wrong overload

| Mistake | Result |
|---------|--------|
| Global Refresh for a Route group | Every layout listing that route group thaws city-wide (correct if intentional broadcast; usually too broad for line color) |
| Entity Refresh with wrong subject | No thaw (miss) or unrelated layouts if subject equals another layout’s domain by accident |
| Entity Refresh for a Global-only group id | Spec: still filter by subject binding; if formula has no domain entity, treat as **no match** unless catalog marks group Global-only (then Entity overload may ignore subject or refuse — prefer **document Global-only groups as bridge global API only**) |

**Rule:** Global catalog groups → global APIs. Entity-bounded catalog groups → entity APIs (mods that only have a line Entity use entity overloads).

## UnfreezeAll / editor

- `UnfreezeAll` remains **global** (every enabled Frozen).
- Editor selection bypass remains preview-only; does not replace entity Refresh.
- `propagateFormulaeFrozen` unchanged: inheritance is walk-bit, not membership.

## Summary matrix (families)

| Feature | Scope | Primary Refresh |
|---------|-------|-----------------|
| `0x00` Effects (+ NeverUpdating) | G | Global exact (never family-mask feature 0) |
| `0x01` Calendar | G | Global |
| `0x02` LocaleCulture | G | Global |
| `0x03` City | G | Global (per-field city config / stats) |
| `0x04` Module | G | Global |
| `0x05` Simulation | G | Global (`SimulationFrame`) |
| `0x10` Route | E | Entity (route) |
| `0x11` Vehicle | E | Entity (vehicle / controller) |
| `0x12` Building | E | Entity (building) |
| `0x13` Company | E | Entity (company) |
| `0x14` RoadNet | E | Entity (node / edge / aggregate) |
| `0x15` NamedMesh | E | Entity (named / meshed object) |
