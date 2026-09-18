# Feature `0x12` — Building (overridable, mixed overloads) observer / Refresh placement

*Part of pack `2026091618_psl-builtin-update-groups` → [00-README](00-README.md). Docs only.*

| Field | Value |
|-------|--------|
| Feature | `0x12` Building |
| Band | **Overridable** (mixed overloads) — [02](../02-systemwide-vs-overridable.md), [04](../04-group-catalog.md) |
| Domain subject (subject overload) | **Building** for `BuildingMainRenter` only |
| Formulae | `WEBuildingFn` — [05](../05-formula-to-groups.md) |
| Future board task | `FNMAP-obs-0x12` (**depends** `FNMAP-03`) |
| Vanilla research | kcs2m `Game.dll` (buildGuid `d124bec16c0748da9ebf48366d9c1d68`) |

**Band/overload lock (2026-09-17):** `BuildingAddress` is **city-wide** (road / aggregate / numbering — not on the building). `BuildingMainRenter` remains **subject** (`Renter` on the building).

**Subject-hook lock (2026-09-18; flex):** `BuildingMainRenter` → EntityQuery `Event`+`RentersUpdated` (`EnqueueExact(m_Property, …)`). Harmony optional only if playtest proves event gaps. `BuildingAddress` stays city-wide enqueue on road / agg. See [02](../02-systemwide-vs-overridable.md).

**Update interval:** subject MainRenter → **N/A**. See [interval policy](00-README.md).

---

## Catalog events

| Enum | Id | Scope | Formulae | What changes |
|------|-----|-------|----------|--------------|
| `BuildingAddress` | `0x00001201` | City-wide |  `GetBuildingRoad`, `GetBuildingRoadNumber` | Aggregate road + house number (derivative) |
| `BuildingMainRenter` | `0x00001202` | Subject |  `GetBuildingMainRenter` | `Renter` buffer slot `[0]` on **building** |

---

## WE surface (in-repo)

```11:30:BelzontWE/BuiltinFn/WEBuildingFn.cs
        public static Func<Entity, Entity> GetBuildingRoad_binding = (entity)
            => BuildingUtils.GetAddress(World.DefaultGameObjectInjectionWorld.EntityManager, entity, out var road, out _)
                ? road
                : Entity.Null;
        // ...
        public static Func<Entity, string> GetBuildingRoadNumber_binding = (entity)
            => BuildingUtils.GetAddress(..., out _, out var number)
                ? number.ToString()
                : "N/A";
        public static Func<Entity, Entity> GetBuildingMainRenter_binding = (entity)
            => EntityManager.TryGetBuffer<Renter>(entity, true, out var renters) && renters.Length > 0
                ? renters[0].m_Renter
                : Entity.Null;
```

Domain at freeze: the **building** `Entity` passed into these formulae (usually `TargetEntityEffective` when the layout is on/for that building).

---

## Vanilla: address pipeline (`BuildingAddress`)

### `BuildingUtils.GetAddress` (read model)

kcs2m: `Game/Buildings/BuildingUtils.cs` ~381–535.

1. Prefer `Building.m_RoadEdge` + `Building.m_CurvePosition`; else `Attached.m_Parent` + curve.
2. On the edge: `Aggregated.m_Aggregate` + `AggregateElement` buffer.
3. Walk aggregate edges (`Curve` length, `Composition` / width, roundabouts, building `Transform` side) to compute house number.
4. **Outputs:** `road = Aggregated.m_Aggregate` (not the edge); `number` = rounded distance-derived even/odd house number.

`Building` component fields (kcs2m `Game/Buildings/Building.cs`): `m_RoadEdge`, `m_CurvePosition`, …

### Writers / signals

| Change | Vanilla path | Discrete signal? |
|--------|--------------|------------------|
| Building ↔ road edge | `RoadConnectionSystem.ReplaceRoadConnectionJob` writes `Building.m_RoadEdge` / `m_CurvePosition`, maintains edge buffer `ConnectedBuilding` | **Yes:** `Event` + `RoadConnectionUpdated` (`m_Building`, `m_Old`, `m_New`) — archetype created in `RoadConnectionSystem` (~2212) |
| Curve-only (same edge) | Same job `else if (replaceRoad.m_CurvePos != value.m_CurvePosition)` updates curve **without** creating `RoadConnectionUpdated` (~632–635) | **No event** |
| Aggregate membership / order | `Game.Net.AggregateSystem` on `Aggregated` + `Created`/`Updated`/`Deleted` (ModificationBarrier2B); rewrites `Aggregated.m_Aggregate` + `AggregateElement` | No building event; edges/aggs get `Updated` / recombine |
| Edge geometry length | Net curve/composition updates (feeds GetAddress math) | Indirect; often coincides with aggregate `Updated` or later road reconnect |

`ConnectedBuilding` (buffer on **road edge**, `m_Building`) is the reverse index from edge → buildings after reconnect (~622–629).

### Harmony vs poll vs event (address)

| Approach | Verdict |
|----------|---------|
| **Event query** `Event` + `RoadConnectionUpdated` | **Preferred** for edge swaps / connect/disconnect. Subject = `m_Building`. |
| **System after `AggregateSystem`** (or query `Aggregated`/`Aggregate` with `Updated`/`Deleted`) → fan-out `AggregateElement` → `ConnectedBuilding` → Refresh each building | **Preferred** for agg road / renumber without building reconnect. |
| **Poll** fingerprint `(roadAgg, number)` or `(m_RoadEdge, m_CurvePosition)` for known domain subjects | **Optional gap-fill** for curve-only (no event) and rare geometry renumber without Updated fan-out. Prefer low rate / only subjects present in `WEUpdateGroupDomain`. |
| **Harmony** postfix on `RoadConnectionSystem` / aggregate jobs | **Avoid** while events + agg fan-out cover the common cases. Use only if curve-only misses prove painful in playtest. |

Cross-feature: agg membership also drives catalog `RoadAggregation` (`0x14`) — share fan-out helpers if both observers ship; **subject for `0x12` remains the building**, not the aggregate.

---

## Vanilla: main renter (`BuildingMainRenter`)

### Read model

`DynamicBuffer<Renter>` on the **property/building** (`Game.Buildings.Renter.m_Renter`). WE uses index `0` only.

### Writers / signals

Vanilla emits **`Event` + `RentersUpdated`** (`m_Property` = building) from multiple systems after buffer mutate, including:

- `PropertyProcessingSystem` — `Renter.Add` then `RentersUpdated(value)` (~429–486)
- `PropertyRenterSystem` — stale / over-capacity removes (~104–126)
- `PropertyRenterRemoveSystem`, `CompanyMoveAwaySystem`, `HouseholdMoveAwaySystem`, `HouseholdAndCitizenRemoveSystem`
- Debug paths in `DebugSystem`

Consumers of the event (for pattern reference): `MeshColorSystem`, `PreCullingSystem`, `SubObjectSystem`, `RemovedSystem` (`m_NeedUpdateRenterQuery` = `Event` + `RentersUpdated`).

| Approach | Verdict |
|----------|---------|
| **Event query** `Event` + `RentersUpdated` | **Preferred.** Subject = `m_Property`. Covers move-in / move-out / cleanup that fire the event. |
| **Poll** `Renter[0]` for domain subjects | Fallback only; occupancy is event-rich. |
| **Harmony** | **Avoid** for the main path. |

**Known gap:** `TouristFindTargetSystem` hotel reserve **`Renter.Add` without `RentersUpdated`** (~186–189). Matters for WE only when the buffer was empty (new `[0]`). Accept rare miss, or optional `UpdateAfter` / Harmony on that system if hotel signs need it.

---

## Recommended observers (design)

One or two WE systems (names illustrative), registered like `WEDayNightEffectObserverSystem` via `UpdateSystem.UpdateAfter` in `WriteEverywhereCS2Mod`.

### A. `WEBuildingAddressObserverSystem`

1. **Road connection events** — after `RoadConnectionSystem` (or any phase that sees the event entities before they despawn):

```csharp
// Sketch — requires FNMAP-03 Entity overloads
var q = GetEntityQuery(ComponentType.ReadOnly<Event>(), ComponentType.ReadOnly<RoadConnectionUpdated>());
// OnUpdate: foreach RoadConnectionUpdated e
WEUpdateGroupSystem.Instance?.EnqueueExact(
    e.m_Building,
    (uint)WEBuiltinUpdateGroups.BuildingAddress);
// Bridge: UpdateGroupBridge.RefreshGroup(e.m_Building, BuildingAddress);
```

2. **Aggregate fan-out** — `UpdateAfter<…, AggregateSystem>(…)` (confirm phase with WE’s update registration; Aggregate uses ModificationBarrier2B):

```csharp
// For each modified edge with Aggregated + ConnectedBuilding:
//   foreach ConnectedBuilding cb → EnqueueExact(cb.m_Building, BuildingAddress)
// Also walk Updated Aggregate entities: AggregateElement → edge → ConnectedBuilding.
```

3. **Optional curve/geometry gap** — banded poll of domain subjects: recompute `BuildingUtils.GetAddress`; if `(road, number)` ≠ last sample → Refresh. Skip if (1)+(2) suffice in testing.

### B. `WEBuildingMainRenterObserverSystem`

```csharp
var q = GetEntityQuery(ComponentType.ReadOnly<Event>(), ComponentType.ReadOnly<RentersUpdated>());
// OnUpdate: foreach RentersUpdated e
WEUpdateGroupSystem.Instance?.EnqueueExact(
    e.m_Property,
    (uint)WEBuiltinUpdateGroups.BuildingMainRenter);
```

Phase: same pattern as vanilla consumers (simulation / post-event). Do **not** require Harmony.

### Combined sketch (single system OK)

```csharp
public partial class WEBuildingUpdateObserverSystem : GameSystemBase
{
    EntityQuery m_roadConnEvents;   // Event + RoadConnectionUpdated
    EntityQuery m_renterEvents;     // Event + RentersUpdated
    EntityQuery m_aggTouched;       // Aggregated + (Updated|Created|Deleted) — fan-out

    protected override void OnUpdate()
    {
        var ug = WEUpdateGroupSystem.Instance;
        if (ug == null) return;

        foreach (var ev in m_roadConnEvents /* RoadConnectionUpdated */)
            ug.EnqueueExact(ev.m_Building, (uint)WEBuiltinUpdateGroups.BuildingAddress);

        FanOutAggregateToBuildings(ug); // ConnectedBuilding → BuildingAddress

        foreach (var ev in m_renterEvents /* RentersUpdated */)
            ug.EnqueueExact(ev.m_Property, (uint)WEBuiltinUpdateGroups.BuildingMainRenter);
    }

    // SPECIAL CASE: Event / Updated tags are one-frame.
    public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
}
```

Unfreeze drain remains `WEUpdateGroupSystem` (EndFrame) — observers only enqueue.

---

## Domain binder (FNMAP-03)

| Step | Rule |
|------|------|
| Resolve | Building entity used as `WEBuildingFn` argument |
| Store | `WEUpdateGroupDomain` row: `{ GroupId = 0x1201 or 0x1202, Domain = building }` |
| Unfreeze | Condition `Subject == Domain` for matching group |

Do **not** store the aggregate road or the renter entity as subject for these ids — catalogue domain is the building. Company/trade formulae use feature `0x13` with company subject.

---

## Mods / manual Refresh

Other mods that rewrite `Building` road fields, spoof addresses, or mutate `Renter` without vanilla events should call:

```csharp
UpdateGroupBridge.RefreshGroup(buildingEntity, /* BuildingAddress and/or BuildingMainRenter */);
```

Document once bridge Entity overloads exist.

---

## Implementation checklist (`FNMAP-obs-0x12`)

- [x] Land **FNMAP-03** (`EnqueueExact(Entity, …)` + layout-owner unfreeze).
- [x] Register builtin ids `0x1201` / `0x1202` (FNMAP-01) if not already.
- [x] Ship event observers for `RoadConnectionUpdated` + `RentersUpdated`.
- [x] Ship aggregate → `ConnectedBuilding` fan-out for address renumber / agg road change (**G** global enqueue).
- [ ] Playtest: reconnect building, merge/split road aggregate, household/company move-in/out; note tourist lodging gap.
- [x] Optional: curve-only fingerprint poll or Harmony only if misses show up — **deferred** (mod Refresh).
- [x] No product code in this RefsLibrary doc; board task created separately when requested.

---

## Open questions

**Settled (review — 2026-09-17 band/overload lock):**

| Topic | Decision |
|-------|----------|
| E rule | Signal on subject — [02](../02-systemwide-vs-overridable.md) |
| BuildingAddress | **Global** — road/agg/numbering are derivative, not building self-update |
| BuildingMainRenter | **Subject** on building (`RentersUpdated` / buffer) |
| Curve-only without RoadConnectionUpdated | Mods must Refresh **global** `BuildingAddress` |
| Aggregate fan-out for address | Prefer **global** enqueue of `BuildingAddress` (not per-building E) |

---
