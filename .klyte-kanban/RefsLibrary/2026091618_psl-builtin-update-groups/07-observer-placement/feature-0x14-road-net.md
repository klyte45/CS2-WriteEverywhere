# Feature `0x14` — Road / net (overridable, subject Refresh)

*Part of pack `2026091618_psl-builtin-update-groups` → [07-observer-placement](00-README.md). Docs only — no product code.*

**Future board:** `FNMAP-obs-0x14` (depends **FNMAP-03**).

**E hook lock (2026-09-18; flex):** Inline for `RoadNodeExtraData`; EntityQuery observers OK for `RoadAggregation` / `AttachedParentNet` ([02](../02-systemwide-vs-overridable.md)).

| Id | Hook |
|----|------|
| `RoadNodeExtraData` | **Inline** in `WENodeExtraDataUpdater` rebuild + `WENodeExtraDataUpdater2B` erase |
| `RoadAggregation` | EntityQuery after `AggregateSystem` (Mod2B); expand aggregate → member edges |
| `AttachedParentNet` | EntityQuery after `CompositionSelectSystem` (Mod3) + `GeometrySystem` (Mod4) |

**Update interval:** **1** for EntityQuery observers (one-frame tags). Inline N/A. See [interval policy](00-README.md).

**Scope:** All three events are **E** — `EnqueueExact(Entity subject, …)` / bridge `RefreshGroup(Entity subject, …)` from [03-entity-refresh-api.md](../03-entity-refresh-api.md). Do not city-wide Refresh these ids.

---

## Catalog (from [04](../04-group-catalog.md))

| Enum name | Id | Scope | Domain entity | Description |
|-----------|-----|-------|---------------|-------------|
| `RoadNodeExtraData` | `0x00001401` | E | Net node (`Owner` of prop) | `WENetNodeInformation` / prop side cache |
| `RoadAggregation` | `0x00001402` | E | Edge / net entity | `Aggregated.m_Aggregate` |
| `AttachedParentNet` | `0x00001403` | E | Attached parent edge | Parent `Curve` / `Composition` for sidewalk offset; also pairs with global `CityLeftHandTraffic` (`0x00000301`) |

`0x00001400` reserved (feature base).

---

## Formula consumers ([05](../05-formula-to-groups.md))

### `WERoadFn` (`BelzontWE/BuiltinFn/WERoadFn.cs`)

| Method | Groups | Domain at freeze |
|--------|--------|------------------|
| `GetNodePropData` | `RoadNodeExtraData` | `Owner.m_Owner` (node holding `WENetNodeInformation`) |
| `GetRoadSideSegmentForProp` | `RoadNodeExtraData` | same |
| `GetRoadOwnSegmentForProp` | `RoadNodeExtraData` | same |
| `GetFromPropByTargetVar` | `RoadNodeExtraData` | same (`target=side` vs own) |
| `GetRoadAggregation` | `RoadAggregation` | formula arg (edge/net with `Aggregated`) |

Prop helpers: resolve `Owner` on the geometry/prop entity → read `DynamicBuffer<WENetNodeInformation>` on the **node**; cache belonging indices on `WENodeElementCache` (versioned by `m_versionIdentifier`). Aggregation: `TryGetComponent<Aggregated>(reference)` → `m_Aggregate`.

### `WEAttachedFn` (`BelzontWE/BuiltinFn/WEAttachedFn.cs`)

| Method | Groups | Domain at freeze |
|--------|--------|------------------|
| `GetOffsetForNearestSidewalk` | `AttachedParentNet` + `CityLeftHandTraffic` | `Attached.m_Parent` (parent edge) |

Reads: `Attached`, object `Transform`, parent `Curve`, parent `Composition` → `NetCompositionData` / `NetCompositionLane` on `composition.m_Edge`, and `CityConfigurationSystem.leftHandTraffic` (RHW fallback when no pedestrian lanes).

---

## Domain binders (freeze-time)

| Group | Resolve from eval geometry entity `g` |
|-------|----------------------------------------|
| `RoadNodeExtraData` | If `g` has `Owner` → `Owner.m_Owner` (must be net `Node` that will carry / carries `WENetNodeInformation`). Else if `g` has `Node` → `g`. |
| `RoadAggregation` | Prefer `g` itself when it has `Aggregated`; else walk to edge/net the formula was given. Store the **edge/net**, not the aggregate entity. |
| `AttachedParentNet` | `Attached.m_Parent` on `g` (or on target effective). Subject for Refresh = that parent **edge**. |

Unfreeze: entity condition matches only when stored domain == `Subject` ([03](../03-entity-refresh-api.md) B-lite).

---

## Existing WE plumbing — `WENodeExtraDataUpdater`

| Piece | Path / phase | Role |
|-------|--------------|------|
| `WENodeExtraDataUpdater` | `BelzontWE/Systems/WENodeExtraDataUpdater.cs` · **`ModificationEnd`** | Rebuilds `WENetNodeInformation` buffer on nodes that have `Node`+`ConnectedEdge` and **lack** the buffer (and are not Created/Updated/Deleted/Temp). Sorts spokes by azimuth; each entry gets a new `Guid` version hash. Also drains `EnqueueToRun` ECB actions (prop `WENodeElementCache` writes). |
| `WENetNodeInformation` | buffer on **node** | `m_refEdge`, azimuth, center/ref points, `m_versionIdentifier` |
| `WENodeExtraDataUpdater2B` | `…/WENodeExtraDataUpdater2B.cs` · **`Modification2B`** | On edge Created/Updated/Deleted (non-Temp): walks `Aggregated` → `AggregateElement` peers and **removes** `WENetNodeInformation` from related nodes so ModEnd rebuild can run. |

**Prefer for `0x1401`:** fire entity Refresh **when the rebuild succeeds** inside `WENodeExtraDataUpdater` (subject = that node), not a separate poll of vanilla edges. Invalidation alone (2B) does not change formula output until ModEnd rebuild + next eval; unfreezing on rebuild is the correct “data now different” moment (`m_versionIdentifier` always changes on rebuild).

Older timing docs that say Mod1 for the updater are stale — current code is ModEnd; 2B invalidation still aligns with vanilla `AggregateSystem` at Modification2B.

---

## Vanilla sources (kcs2m)

| Type / system | Location | Notes |
|---------------|----------|-------|
| `Aggregated` | `Game/Net/Aggregated.cs` | `Entity m_Aggregate` on edge/net |
| `AggregateElement` | `Game/Net/AggregateElement.cs` | Buffer on aggregate entity: `m_Edge` |
| `AggregateSystem` | `Game/Net/AggregateSystem.cs` · **`SystemUpdatePhase.Modification2B`** (`SystemOrder`) | Query: `Aggregated` + Created\|Updated\|Deleted. Rewrites `Aggregated.m_Aggregate` and `AggregateElement` membership. |
| `Composition` | `Game/Net/Composition.cs` | `m_Edge`, `m_StartNode`, `m_EndNode` (prefab composition entities) |
| `CompositionSelectSystem` | `Game/Net/CompositionSelectSystem.cs` · **Modification3** | Updates `Composition` / `Orphan` on `Updated` nets |
| `NetCompositionData` | `Game/Prefabs/NetCompositionData.cs` | `m_Width`, `m_State` (`HasPedestrianLanes = 0x20`), etc. |
| `Attached` | `Game/Objects/Attached.cs` | `m_Parent`, `m_CurvePosition` (+ `m_OldParent`) |
| `AttachSystem` | `Game/Objects/AttachSystem.cs` · **Modification3** | Maintains attach parent links |
| `AttachPositionSystem` | (SystemOrder) · **Modification4** | Positions after composition/geometry |
| `Game.Net.GeometrySystem` | · **Modification4** | Curve / edge geometry updates |

LHT is **global** city config (`CityLeftHandTraffic`) — not an `0x14` observer; document dual membership only.

---

## Recommended placements

### `RoadNodeExtraData` (`0x1401`) — prefer WE rebuild hook

**Placement:** Inside `WENodeExtraDataUpdater.OnUpdate` / `NodeCacheCalculation` completion path, after the ECB has scheduled (or immediately after parallel job Complete) for each node that received a new `WENetNodeInformation` buffer.

**Subject:** the **node** entity just rebuilt.

**Why rebuild is primary:** Rebuild is authoritative (`m_versionIdentifier` always changes). **Also enqueue on 2B erase** (settled) — accept possible extra unfreeze vs one stale frame before ModEnd rebuild.

```csharp
// ModEnd rebuild path — after NodeCacheCalculation.Complete()
foreach (var node in rebuiltNodes)
{
    WEUpdateGroupSystem.Instance?.EnqueueExact(
        node,
        (uint)WEBuiltinUpdateGroups.RoadNodeExtraData); // 0x00001401
}

// WENodeExtraDataUpdater2B erase path — same subject = node
foreach (var node in erasedNodes)
{
    WEUpdateGroupSystem.Instance?.EnqueueExact(
        node,
        (uint)WEBuiltinUpdateGroups.RoadNodeExtraData);
}
```

---

### `RoadAggregation` (`0x1402`) — after `AggregateSystem`

**Placement:** New thin observer system, **`UpdateAfter<AggregateSystem>`** at **Modification2B** (same phase as WE’s `WENodeExtraDataUpdater2B`).

**Detect:** edges with `Aggregated` + (`Created` \| `Updated`) (mirror AggregateSystem’s modified set; exclude Temp if WE usually skips temps).

**Subject:** the **edge** entity (matches `GetRoadAggregation` domain = formula arg). When only the aggregate entity is marked Updated, expand via `AggregateElement` and Refresh each member edge (or Refresh edges whose `m_Aggregate` was rewritten — AggregateSystem already touches those components).

```csharp
// Sketch — WERoadAggregationObserverSystem (Modification2B, after AggregateSystem)
protected override void OnUpdate()
{
    // Query: Aggregated + Updated|Created, Exclude Temp/Deleted as appropriate
    // early-out if empty
    var edges = m_modifiedAggregatedEdges.ToEntityArray(Allocator.Temp);
    for (int i = 0; i < edges.Length; i++)
    {
        WEUpdateGroupSystem.Instance?.EnqueueExact(
            edges[i],
            (uint)WEBuiltinUpdateGroups.RoadAggregation); // 0x00001402
    }
    edges.Dispose();
}

// SPECIAL CASE: Updated/Created one-frame.
public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
```

Mods that rewrite `Aggregated.m_Aggregate` without going through vanilla should call `RefreshGroup(edge, RoadAggregation)` via bridge.

---

### `AttachedParentNet` (`0x1403`) — parent curve / composition

**Placement (preferred):** Observer **`UpdateAfter<CompositionSelectSystem>`** (Modification3) and/or **`UpdateAfter<AttachPositionSystem>`** / after **`Game.Net.GeometrySystem`** (Modification4) — whichever is closest to “parent edge shape + composition used by sidewalk math are stable.”

Practical split:

1. **Composition / upgrade / orphan changes:** query `Updated` + `Composition` (same spirit as `CompositionSelectSystem.m_UpdatedQuery`) → Refresh `AttachedParentNet` with **subject = edge**.
2. **Curve / attach-position changes without Composition dirty:** query `Updated` + `Curve` + `Edge`, or rely on GeometrySystem’s updated edges → same Refresh.
3. **Attach parent retarget:** when `Attached.m_Parent` changes, domain binding at next freeze updates; still Refresh **old and new** parent edges if detectable (AttachSystem RemovedAttached / Updated attached objects) so layouts bound to either parent unfreeze.

```csharp
// Sketch — WEAttachedParentNetObserverSystem
// Register: UpdateAfter<CompositionSelectSystem>(Modification3)
//        + UpdateAfter<Game.Net.GeometrySystem>(Modification4) if curve-only misses
protected override void OnUpdate()
{
    // early-out if empty
    var parents = m_updatedEdgesWithComposition.ToEntityArray(Allocator.Temp);
    for (int i = 0; i < parents.Length; i++)
    {
        WEUpdateGroupSystem.Instance?.EnqueueExact(
            parents[i],
            (uint)WEBuiltinUpdateGroups.AttachedParentNet); // 0x00001403
    }
    parents.Dispose();
}

// SPECIAL CASE: Updated one-frame tags.
public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;

// Dual: LHT change remains global — elsewhere:
// WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CityLeftHandTraffic);
```

Do **not** fold LHT into this entity observer.

---

## Phase ordering (relevant slice)

```text
Modification2B: AggregateSystem → (WE) WENodeExtraDataUpdater2B erase
                → (WE) RoadAggregation observer (after AggregateSystem)
Modification3:  AttachSystem → CompositionSelectSystem
                → (WE) AttachedParentNet observer (composition path)
Modification4:  NetCompositionSystem → GeometrySystem → AttachPositionSystem
                → (WE) optional AttachedParentNet curve/position follow-up
ModificationEnd: WENodeExtraDataUpdater rebuild → RoadNodeExtraData Refresh
EndFrame:       WEUpdateGroupSystem unfreeze drain
```

---

## Non-goals / pitfalls

| Pitfall | Guidance |
|---------|----------|
| City-wide Refresh of `0x14*` | Too broad — always pass domain subject after FNMAP-03 |
| Subject = aggregate entity for `RoadAggregation` | Formula domain is the **edge**; mismatch → silent miss |
| Subject = prop for `RoadNodeExtraData` | Domain is **node** (`Owner.m_Owner`) |
| Relying only on LHT for sidewalk | Missing composition/curve changes; keep both groups |
| Harmony on AggregateSystem | Prefer ECS observer UpdateAfter; Harmony only if query misses edge cases |
| Temp edges | Match WENodeExtraDataUpdater2B / node updater: exclude Temp |

---

## Implementation checklist (`FNMAP-obs-0x14`)

1. **Blocked on FNMAP-03** — entity `EnqueueExact(Entity, …)` + domain buffer at freeze.
2. Annotate builtins (FNMAP-02) per [05](../05-formula-to-groups.md).
3. Hook `RoadNodeExtraData` in `WENodeExtraDataUpdater` rebuild path.
4. Add Modification2B observer after `AggregateSystem` for `RoadAggregation`.
5. Add Modification3/4 observer(s) for `AttachedParentNet`; keep `CityLeftHandTraffic` on existing city/global path.
6. DEBUG: `debug.refreshUpdateGroupsForEntity(nodeOrEdge, [0x1401|0x1402|0x1403])`.

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| `RoadNodeExtraData` enqueue timing | **ModEnd rebuild + 2B erase** — enqueue on both paths |
| `AttachedParentNet` phases | **Mod3** after `CompositionSelectSystem` **+ Mod4** follow-up after `GeometrySystem` if curve-only misses |
| `RoadAggregation` Harmony | **ECS only** (`UpdateAfter AggregateSystem`) — Harmony only if playtest misses |
| Aggregate entity Updated | **Expand** via `AggregateElement` and Refresh member **edges** |

---

## Sources

- In-repo: `WERoadFn.cs`, `WEAttachedFn.cs`, `WENodeExtraDataUpdater.cs`, `WENodeExtraDataUpdater2B.cs`, `WEDayNightEffectObserverSystem.cs` (observer pattern), pack docs 02–05.
- kcs2m: `Aggregated`, `AggregateElement`, `AggregateSystem` (+ SystemOrder Mod2B), `Composition`, `CompositionSelectSystem` (Mod3), `Attached`, `AttachSystem` (Mod3), `NetCompositionData` / `CompositionState.HasPedestrianLanes`, SystemOrder Mod4 geometry/attach position.
