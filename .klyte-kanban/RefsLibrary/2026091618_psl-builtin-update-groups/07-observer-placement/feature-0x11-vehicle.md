# Feature `0x11` — Vehicle (overridable, mixed overloads) Refresh placement

*Part of pack `2026091618_psl-builtin-update-groups` → [07-observer-placement](00-README.md). Docs only.*

**Future board:** `FNMAP-obs-0x11` (depends **FNMAP-03**). **E hook lock (flex):** EntityQuery-bounded observers OK when writes are Burst; else Harmony / inline ([02](../02-systemwide-vs-overridable.md)).

---

## Catalog reminder

| Enum | Id | Scope | Domain subject at unfreeze | Builtins ([05](../05-formula-to-groups.md)) |
|------|-----|-------|------------------------|-----------------------------------------------|
| `VehicleTarget` | `0x00001101` | E | **Vehicle** | `GetTargetDestinationStatic`, `GetTargetDestinationDynamic` (+ often `EntityDisplayName` / `GameLocale`) |
| `VehicleIdentity` | `0x00001102` | City-wide |  — | `GetVehiclePlate*`, `GetSerialNumber`, `GetConvoyId` |
| `VehicleConsist` | `0x00001103` | E | **Controller** vehicle | `GetRawCarNumber`, `GetConvoyId` |
| `VehicleAssignedLine` | `0x00001104` | E | **Vehicle** (Controller lead) | `CurrentRoute` add/remove/change on that vehicle |

Dynamic destination also unions global **`SimulationFrame` (`0x00000501`)** — observer lives in [feature-0x05-simulation.md](feature-0x05-simulation.md), not here.

**Update interval:** EntityQuery E hooks → **`1`** (one-frame tags). Identity → mod city-wide Refresh. See [interval policy](00-README.md).

**Shipped observers:** `WEVehicleTargetObserverSystem`, `WEVehicleAssignedLineObserverSystem`, `WEVehicleConsistObserverSystem` (+ shared `WEVehicleConsistSubjects` fan-out).

---

## Vanilla components (kcs2m)

| Type | File | Role for WE |
|------|------|-------------|
| `Game.Common.Target` | `Game/Common/Target.cs` | `m_Target` = next destination entity (waypoint / depot / …). Destination strings and assigned-line walk start here. |
| `Game.Common.Owner` | (common Owner) | On waypoint/target: `Owner.m_Owner` → route for line number. On vehicle: depot / spawn owner (plate outside-connection seed). |
| `Game.Vehicles.Controller` | `Game/Vehicles/Controller.cs` | `m_Controller` = lead vehicle of consist; cars point at lead. |
| `Game.Vehicles.LayoutElement` | `Game/Vehicles/LayoutElement.cs` | Buffer on **controller**: ordered `m_Vehicle` list → car number. |
| `Game.Routes.CurrentRoute` | `Game/Routes/CurrentRoute.cs` | `m_Route` while en-route; **not** read by `WEVehicleFn` today (Target→Owner is). Useful complementary signal for line assignment. |

### Builtin resolution (in-repo)

```csharp
// Destination (static/dynamic binding default)
Target? → name(target) / name(owner of vehicle) / "Cities Skylines II"

// Assigned line
Target → Owner(target) → WERouteFn.GetTransportLineNumber(route)  // RouteNumber.m_Number

// Plate / convoy
controller = Controller.m_Controller ?? self
idx from vehicle.Index + (OutsideConnection owner of controller ? … : City.Index << 4)

// Car number
LayoutElement buffer on Controller.m_Controller; index of this vehicle in buffer
```

### Domain binder (freeze-time, FNMAP-03)

Align with [03](../03-entity-refresh-api.md) hybrid B-lite:

| Group | Resolve `Domain` from geometry / eval entity `e` |
|-------|--------------------------------------------------|
| `VehicleTarget` | `e` (vehicle / car); optional Owner hop to vehicle |
| `VehicleIdentity` | City-wide — no entity subject |
| `VehicleConsist`, `VehicleAssignedLine` | `Controller.m_Controller` if present, else `e` (**CurrentRoute** / `LayoutElement` on lead) |

---

## How Target / consist change in vanilla

### Target mutations (high volume)

- Common helper: `VehicleUtils.SetTarget(ref PathOwner, ref Target, Entity)` (`Game/Vehicles/VehicleUtils.cs`) — sets `targetData.m_Target`, marks path Obsolete.
- Transport AI also writes `target.m_Target = …` directly (e.g. `TransportCarAISystem` ~1148) then falls through to `SetTarget`.
- Same pattern in `TransportTrainAISystem`, `TransportAircraftAISystem`, `TransportWatercraftAISystem`, plus many non-transit AI systems (ambulance, taxi, …).

**Implication:** Harmony on every AI job is impractical. Prefer **one** choke point + optional ECS change query.

### Consist / LayoutElement

- **Built at spawn:** `TransportVehicleSelectData` (and other `*SelectData`) fills `LayoutElement` + `Controller(entity)` on trailers/cars.
- **Torn down:** `ReferencesSystem` removes layout entries / nulls `Controller` on delete; `ImpactSystem` can remove layout members.

Consist composition is mostly **spawn/despawn**, not every sim tick — cheaper to observe than Target.

### CurrentRoute (line assignment signal)

- **Add:** transport AI / depot when vehicle takes a route (`AddComponent(…, new CurrentRoute(route))`).
- **Remove:** return-to-depot / abandon (`RemoveComponent<CurrentRoute>`).

Builtin line number **reads** Target→Owner → `RouteNumber` (display). **Assignment signal for E unfreeze** is **`CurrentRoute` on the vehicle** (consist lead) — subject = **vehicle**, not Route.

---

## Recommended hooks (per event)

### `VehicleTarget` (`0x1101`) — primary automatic

| Option | Placement | Pros | Cons |
|--------|-----------|------|------|
| **A (prefer)** | Harmony **postfix** on `VehicleUtils.SetTarget` | One call site for most retargets | Misses direct `target.m_Target =` writes that never call `SetTarget` |
| **B (supplement)** | WE system: entities with `Target` + change filter / last-seen hash of `m_Target` (band interval) | Catches direct writes | Poll cost; needs entity Refresh API |
| **C** | Harmony on each `Transport*AISystem` SetTarget path | Transport-focused | Fragile; duplicates A for transit only |

**Recommend A + light B:** postfix `SetTarget` for the common path; optional low-rate poll (or `Created`/`Deleted` adjacent) only if playtest shows missed destination unfreezes. Subject = **vehicle entity** that owns the `Target` component (the AI job’s `vehicleEntity` — postfix must receive it).

`SetTarget` today only takes `ref Target` — **no entity arg**. Practical options:

1. Harmony postfix on **transport AI methods** that call `SetTarget` / assign Target (have `vehicleEntity`) — narrower but has subject.
2. ~~WE observer system~~ (**forbidden** for remaining E — [02](../02-systemwide-vs-overridable.md)).
3. Transpiler injecting vehicle entity into a WE helper at `SetTarget` call sites — heavy; avoid for v1.

**Locked preference for FNMAP-obs-0x11:** **EntityQuery-bounded observers** (`Target`+`Updated`, `CurrentRoute` Created/Updated, `LayoutElement` Created / `Controller`+`Deleted`) with consist fan-out. Harmony on Burst AI/`SetTarget` is not viable.

When Target changes, also consider enqueuing `VehicleAssignedLine` if resolved route domain changed (see below).

### `VehicleIdentity` (`0x1102`) — **G**; mod Refresh only

Vanilla plate/serial/convoy id never changes individually. Keep the group id for membership; **no first-party observer**. Mods that rewrite identity call **global** `RefreshGroup(VehicleIdentity)` (subject ignored for G).

| Hook | Notes |
|------|--------|
| Automatic | **None** |
| Mods | Plate/serial override mods **must** call `RefreshGroup((uint)WEBuiltinUpdateGroups.VehicleIdentity)` (global) |

Do **not** omit the group id — see [04](../04-group-catalog.md) policy / [06](../06-research-gaps.md) spike 3.

### `VehicleConsist` (`0x1103`) — controller domain

| Option | Placement | When |
|--------|-----------|------|
| **Prefer** | Harmony postfix / WE system after `ReferencesSystem` layout cleanup; and after transport spawn (`TransportVehicleSelectData` path is burst/job — hard to Harmony; prefer **Created** query on entities gaining `LayoutElement` buffer or `Controller`) | Consist build / car remove |
| **Alt** | Poll controllers with `LayoutElement` length/hash change (rare) | Safety net |

Subject = **controller** entity (`Controller.m_Controller` or self if buffer owner).

When consist changes, Refresh `VehicleConsist` with **controller** subject (and fan-out cars if layouts target cars). Convoy id also lists `VehicleIdentity` (city-wide) — optional city-wide Refresh if mods need it.

### `VehicleAssignedLine` (`0x1104`) — vehicle domain (`CurrentRoute`)

| Driver | Hook | Subject |
|--------|------|---------|
| Route taken / abandoned / changed | Harmony / write-path where `CurrentRoute` is added/set/removed | **Vehicle** (Controller lead; fan-out cars if needed) |
| Displayed number string after line renumber | Global `RouteNumber` ([feature-0x10-route.md](feature-0x10-route.md)) — not this id’s entity subject | — |

**True E:** signal is **`CurrentRoute` on the vehicle**. Domain = consist lead. Do **not** use Route as unfreeze subject for this id — [02](../02-systemwide-vs-overridable.md).

---

## Interaction with `SimulationFrame`

| Formula | Groups |
|---------|--------|
| `GetTargetDestinationStatic` | `VehicleTarget` (+ name/locale) — **no** SimulationFrame |
| `GetTargetDestinationDynamic` | `VehicleTarget` + **global** `SimulationFrame` (+ name/locale) |

Discrete Target change → entity Refresh `VehicleTarget`. Continuous / binding-driven live text while sim runs → global `SimulationFrame` band ([feature-0x05](feature-0x05-simulation.md)). Do not try to encode sim tick into Feature `0x11`.

---

## Code sketches (design only — not shipped)

### Entity Refresh calls (after FNMAP-03)

```csharp
// Internal
WEUpdateGroupSystem.Instance.EnqueueExact(vehicle, (uint)WEBuiltinUpdateGroups.VehicleTarget);

// Bridge (mods / observers)
UpdateGroupBridge.RefreshGroup(vehicle, (uint)WEBuiltinUpdateGroups.VehicleTarget);
UpdateGroupBridge.RefreshGroup(controller, (uint)WEBuiltinUpdateGroups.VehicleConsist);
UpdateGroupBridge.RefreshGroup(route, (uint)WEBuiltinUpdateGroups.VehicleAssignedLine);
// Identity — mods that override plates (global — never per-vehicle):
UpdateGroupBridge.RefreshGroup((uint)WEBuiltinUpdateGroups.VehicleIdentity);
```

Family unfreeze (all vehicle events for one subject — rare):

```csharp
UpdateGroupBridge.RefreshGroupByMask(subject, 0x00001100, 0xFFFFFF00);
// Note: VehicleAssignedLine domain is Route — do not family-mask with a vehicle subject expecting line unfreeze.
```

### Sketch: WE Target observer system

```csharp
/// <summary>
/// Compares Target.m_Target to a side cache; entity-Refresh VehicleTarget (and AssignedLine if route changes).
/// UpdateAfter transport AI systems; SimulationSystem-adjacent phase. Interval >> 1.
/// Requires FNMAP-03 EnqueueExact(Entity, …).
/// </summary>
public partial class WEVehicleTargetObserverSystem : GameSystemBase
{
    // NativeHashMap<Entity, Entity> m_lastTarget; // vehicle → previous Target.m_Target
    // NativeHashMap<Entity, Entity> m_lastRoute;  // vehicle → previous resolved route (optional)

    protected override void OnUpdate()
    {
        // foreach vehicle with Target (optionally PublicTransport / CargoTransport):
        //   if m_Target != cached:
        //     UpdateGroupBridge.RefreshGroup(vehicle, VehicleTarget);
        //     if TryResolveRoute(vehicle, out route) && route != cachedRoute:
        //       UpdateGroupBridge.RefreshGroup(route, VehicleAssignedLine);
        //     update caches
    }

    public override int GetUpdateInterval(SystemUpdatePhase phase) => 64; // locked — Target hops infrequent vs sim
}
```

Register like DayNight (`WriteEverywhereCS2Mod`): `UpdateAfter` relevant transport AI / navigation phase (confirm phase via playtest; DayNight uses `PreCulling` after `LightingSystem` — vehicle Target is **simulation**, not PreCulling).

### Sketch: Consist observer (Created / Deleted)

```csharp
// Query: Created on LayoutElement buffer owners / Controller
// subject = entity that owns LayoutElement buffer (controller)
// SPECIAL CASE interval 1 — Created/Deleted tags are one-frame; early-out if empty.
public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
UpdateGroupBridge.RefreshGroup(controller, VehicleConsist);
```

### Sketch: Harmony supplement (transport only)

```csharp
// Postfix a TransportCarAISystem method that has (Entity vehicleEntity, …, ref Target target)
// when target.m_Target actually changed vs a locals snapshot — RefreshGroup(vehicleEntity, VehicleTarget).
// Prefer shared helper used by Car/Train/Aircraft/Watercraft patches.
```

Avoid Burst-job Harmony inside `IJobChunk.Execute` — patch managed outer `OnUpdate` or non-Burst helpers only if present. Do **not** fall back to an ECS Updated observer for E ids.

### Mod Refresh (Identity)

```csharp
// After replacing GetVehiclePlate_binding or writing custom plate components:
UpdateGroupBridge.RefreshGroup((uint)WEBuiltinUpdateGroups.VehicleIdentity);
```

---

## Phase / ordering notes

| Piece | Suggested phase |
|-------|-----------------|
| Target / CurrentRoute observer | After transport AI simulation updates; before WE mesh/text eval that consumes unfrozen formulae |
| Consist Created/Deleted | Structural — anytime before EndFrame unfreeze drain |
| `WEUpdateGroupSystem` unfreeze | Existing EndFrame drain — observers only **enqueue** |

Mirror pattern: `WEDayNightEffectObserverSystem` + `UpdateAfter<…>(phase)` in `WriteEverywhereCS2Mod` — but **Simulation**-phase sibling, not PreCulling.

---

## Out of scope / defer

- Implementing FNMAP-03 APIs (blocker).
- Global `SimulationFrame` observer (Feature `0x05` doc).
- Route renumber / waypoint observers (Feature `0x10` doc) — share `RouteNumber` with `VehicleAssignedLine` consumers.
- Harmony inside Burst transport jobs.
- Polling every vehicle Target every frame.

---

## Dependencies

| Item | Role |
|------|------|
| **FNMAP-03** | Entity `EnqueueExact` / domain buffer — **hard dependency** |
| FNMAP-01 | Enum members `VehicleTarget` … `VehicleAssignedLine` |
| FNMAP-02 | Annotations on `WEVehicleFn` |
| FNMAP-obs-0x05 | Dynamic destination live tick |
| FNMAP-obs-0x10 | RouteNumber / destination; overlaps AssignedLine renumber |

---

## Open questions

**Settled (review — 2026-09-17 band/overload lock):**

| Topic | Decision |
|-------|----------|
| E rule | Signal on the **vehicle** itself — [02](../02-systemwide-vs-overridable.md) |
| VehicleTarget | Target change detection with **vehicle** subject |
| VehicleIdentity | City-wide — mod **city-wide** `RefreshGroup(VehicleIdentity)` only; never changes individually |
| VehicleConsist | Controller-lead domain; Created/teardown of layout |
| VehicleAssignedLine | **E** via **`CurrentRoute`** on vehicle (Controller lead) — not Route subject |
| Line renumber display | Global `RouteNumber` (0x10) |

---

## Sources

- Catalog: [04-group-catalog.md](../04-group-catalog.md) Feature `0x11`
- API: [03-entity-refresh-api.md](../03-entity-refresh-api.md)
- Formulae: `BelzontWE/BuiltinFn/WEVehicleFn.cs`, `WERouteFn.cs`
- Existing observer pattern: `WEDayNightEffectObserverSystem`, `WriteEverywhereCS2Mod` `UpdateAfter`
- kcs2m (`Game.dll`): `Game/Common/Target.cs`, `Game/Vehicles/Controller.cs`, `LayoutElement.cs`, `VehicleUtils.SetTarget`, `Game/Routes/CurrentRoute.cs`, `TransportCarAISystem` Target/`CurrentRoute` paths, `TransportVehicleSelectData` layout build, `ReferencesSystem` layout teardown
