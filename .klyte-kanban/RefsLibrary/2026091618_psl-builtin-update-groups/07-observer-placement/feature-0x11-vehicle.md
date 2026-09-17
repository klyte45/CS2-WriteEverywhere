# Feature `0x11` — Vehicle (entity-bounded) observer placement

*Part of pack `2026091618_psl-builtin-update-groups` → [07-observer-placement](00-README.md). Docs only.*

**Future board:** `FNMAP-obs-0x11` (depends **FNMAP-03** entity Refresh). Do not implement until entity-scoped enqueue + domain filter exist ([03-entity-refresh-api.md](../03-entity-refresh-api.md)).

---

## Catalog reminder

| Enum | Id | Scope | Domain subject at thaw | Builtins ([05](../05-formula-to-groups.md)) |
|------|-----|-------|------------------------|-----------------------------------------------|
| `VehicleTarget` | `0x00001101` | E | **Vehicle** | `GetTargetDestinationStatic`, `GetTargetDestinationDynamic` (+ often `EntityDisplayName` / `GameLocale`) |
| `VehicleIdentity` | `0x00001102` | E | **Vehicle** (convoy plate uses controller for seed) | `GetVehiclePlate*`, `GetSerialNumber`, `GetConvoyId` |
| `VehicleConsist` | `0x00001103` | E | **Controller** vehicle | `GetRawCarNumber`, `GetConvoyId` |
| `VehicleAssignedLine` | `0x00001104` | E | **Route** (via Target→Owner) | `WEVehicleFn.GetTransportLineNumber` (+ `RouteNumber`) |

Dynamic destination also unions global **`SimulationFrame` (`0x00000501`)** — observer lives in [feature-0x05-simulation.md](feature-0x05-simulation.md), not here.

**Update interval:** VehicleTarget → **Harmony on transport AI / SetTarget** (no WE poll in v1). Consist/Created tag drains → **`1`** (special case). Identity → mod Refresh only. See [interval policy](00-README.md).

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
| `VehicleTarget`, `VehicleIdentity` | `e` (vehicle / car entity passed to formula) |
| `VehicleConsist` | `Controller.m_Controller` if present, else `e` |
| `VehicleAssignedLine` | If `Target` on `e`: `Owner(Target.m_Target).m_Owner` when that entity has `RouteNumber`; else miss / no row |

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

Builtin line number does **not** read `CurrentRoute`; it reads Target→Owner. Still: CurrentRoute add/remove often coincides with Target retarget and is a cleaner “assigned line changed” event for Refresh of **route** domain.

---

## Recommended hooks (per event)

### `VehicleTarget` (`0x1101`) — primary automatic

| Option | Placement | Pros | Cons |
|--------|-----------|------|------|
| **A (prefer)** | Harmony **postfix** on `VehicleUtils.SetTarget` | One call site for most retargets | Misses direct `target.m_Target =` writes that never call `SetTarget` |
| **B (supplement)** | WE system: entities with `Target` + change filter / last-seen hash of `m_Target` (band interval) | Catches direct writes | Poll cost; needs entity Refresh API |
| **C** | Harmony on each `Transport*AISystem` SetTarget path | Transport-focused | Fragile; duplicates A for transit only |

**Recommend A + light B:** postfix `SetTarget` for the common path; optional low-rate poll (or `Created`/`Deleted` adjacent) only if playtest shows missed destination thaws. Subject = **vehicle entity** that owns the `Target` component (the AI job’s `vehicleEntity` — postfix must receive it).

`SetTarget` today only takes `ref Target` — **no entity arg**. Practical options:

1. Harmony postfix on **transport AI methods** that call `SetTarget` / assign Target (have `vehicleEntity`) — narrower but has subject.
2. WE observer system after transport AI: query vehicles whose `Target.m_Target` differs from a WE side-cache (NativeHashMap) — has subject, more code.
3. Transpiler injecting vehicle entity into a WE helper at `SetTarget` call sites — heavy; avoid for v1.

**Locked preference for FNMAP-obs-0x11:** **option 2-style WE observer** (Target change detection with subject) as primary; Harmony on `VehicleUtils.SetTarget` alone is insufficient without entity. Optional Harmony postfix on `TransportCarAISystem` / Train / Aircraft / Watercraft methods that retarget, as a cheap supplement for public-transport signs.

When Target changes, also consider enqueuing `VehicleAssignedLine` if resolved route domain changed (see below).

### `VehicleIdentity` (`0x1102`) — primarily mod Refresh

Vanilla plate/serial/convoy are **index-derived** (`entity.Index`, city/outside seed). They do not change mid-life in stock game.

| Hook | Notes |
|------|--------|
| Automatic | **None required** for vanilla correctness |
| Optional | On vehicle `Created` (spawn): entity Refresh Identity for that vehicle — only if layouts freeze before first paint and miss initial eval (usually not needed) |
| Mods | Plate/serial override mods **must** call `RefreshGroup(vehicle, VehicleIdentity)` (bridge Entity overload) |

Do **not** omit the group id — see [04](../04-group-catalog.md) policy / [06](../06-research-gaps.md) spike 3.

### `VehicleConsist` (`0x1103`) — controller domain

| Option | Placement | When |
|--------|-----------|------|
| **Prefer** | Harmony postfix / WE system after `ReferencesSystem` layout cleanup; and after transport spawn (`TransportVehicleSelectData` path is burst/job — hard to Harmony; prefer **Created** query on entities gaining `LayoutElement` buffer or `Controller`) | Consist build / car remove |
| **Alt** | Poll controllers with `LayoutElement` length/hash change (rare) | Safety net |

Subject = **controller** entity (`Controller.m_Controller` or self if buffer owner).

When consist changes, Refresh `VehicleConsist` (and optionally `VehicleIdentity` for convoy id) with **controller** subject so all cars’ WE nodes bound to that controller thaw.

### `VehicleAssignedLine` (`0x1104`) — route domain

| Driver | Hook | Subject |
|--------|------|---------|
| Vehicle retarget to different route’s waypoint | Same Target observer as `0x1101`; if `Owner(newTarget)` route ≠ previous, also enqueue `VehicleAssignedLine` | **Route** entity |
| Line renumber | Shared with Route feature `RouteNumber` observer ([feature-0x10-route.md](feature-0x10-route.md)) | **Route** |
| Route taken / abandoned | Optional: Harmony / system on `CurrentRoute` add/remove → resolve `m_Route`, Refresh `VehicleAssignedLine` | **Route** |

Do **not** use vehicle as thaw subject for this id — catalog domain is **Route** ([02](../02-global-vs-entity-bounded.md)).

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
// Identity — mods that override plates:
UpdateGroupBridge.RefreshGroup(vehicle, (uint)WEBuiltinUpdateGroups.VehicleIdentity);
```

Family thaw (all vehicle events for one subject — rare):

```csharp
UpdateGroupBridge.RefreshGroupByMask(subject, 0x00001100, 0xFFFFFF00);
// Note: VehicleAssignedLine domain is Route — do not family-mask with a vehicle subject expecting line thaw.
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

Avoid Burst-job Harmony inside `IJobChunk.Execute` — patch managed outer `OnUpdate` or non-Burst helpers only if present; otherwise prefer the WE observer system.

### Mod Refresh (Identity)

```csharp
// After replacing GetVehiclePlate_binding or writing custom plate components:
UpdateGroupBridge.RefreshGroup(vehicleEntity, (uint)WEBuiltinUpdateGroups.VehicleIdentity);
```

---

## Phase / ordering notes

| Piece | Suggested phase |
|-------|-----------------|
| Target / CurrentRoute observer | After transport AI simulation updates; before WE mesh/text eval that consumes thawed formulae |
| Consist Created/Deleted | Structural — anytime before EndFrame thaw drain |
| `WEUpdateGroupSystem` thaw | Existing EndFrame drain — observers only **enqueue** |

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

**Settled (review):**

| Topic | Decision |
|-------|----------|
| VehicleTarget | **Harmony on transport AI / SetTarget path** as primary (side-cache poll deferred unless playtest misses) |
| VehicleIdentity | **Mod RefreshGroup only** — no first-party observer |
| VehicleAssignedLine | **With Target observer** — Refresh **route** domain when Target→route resolves |
| Extra Harmony supplement | **Defer** — no duplicate Harmony layer beyond primary SetTarget hook |

---

## Sources

- Catalog: [04-group-catalog.md](../04-group-catalog.md) Feature `0x11`
- API: [03-entity-refresh-api.md](../03-entity-refresh-api.md)
- Formulae: `BelzontWE/BuiltinFn/WEVehicleFn.cs`, `WERouteFn.cs`
- Existing observer pattern: `WEDayNightEffectObserverSystem`, `WriteEverywhereCS2Mod` `UpdateAfter`
- kcs2m (`Game.dll`): `Game/Common/Target.cs`, `Game/Vehicles/Controller.cs`, `LayoutElement.cs`, `VehicleUtils.SetTarget`, `Game/Routes/CurrentRoute.cs`, `TransportCarAISystem` Target/`CurrentRoute` paths, `TransportVehicleSelectData` layout build, `ReferencesSystem` layout teardown
