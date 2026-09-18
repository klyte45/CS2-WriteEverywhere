# Entity-scoped Refresh API (design)

*Not implemented. For FNMAP-03. Bridge stays Obsolete + reverse-patch as today.*

## Today (global only)

```csharp
// UpdateGroupBridge / WEUpdateGroupSystem
void RefreshGroup(params uint[] updateGroupIds);      // → EnqueueExact
void RefreshGroupByMask(uint b, uint f);              // → EnqueueMask
void UnfreezeAll();                                   // all enabled Frozen
```

Job scans **all** entities with enabled `WEFormulaeFrozen` + `WEUpdateGroup` buffer; match `(g & f) == b`; disable Frozen.

## Proposed additions

### Internal (`WEUpdateGroupSystem`)

```csharp
public void EnqueueExact(Entity subject, params uint[] updateGroupIds);
public void EnqueueMask(Entity subject, uint b, uint f);
```

Semantics:

1. Same pending `NativeHashSet` of `(Base, Flags)` **or** a parallel set of `(Subject, Base, Flags)` — prefer **tagged conditions**:

```csharp
struct WEUpdateGroupMaskCondition {
    public uint Base;
    public uint Flags;
    public Entity Subject; // Entity.Null = global (today’s behaviour)
}
```

2. Exact helper: `Subject = subject`, `Base = id`, `Flags = 0xffffffff`.
3. Global overloads set `Subject = Entity.Null` (backward compatible).

### Bridge (`UpdateGroupBridge`)

```csharp
public static void RefreshGroup(params uint[] updateGroupIds);
public static void RefreshGroupByMask(uint b, uint f);

public static void RefreshGroup(Entity subject, params uint[] updateGroupIds);
public static void RefreshGroupByMask(Entity subject, uint b, uint f);
```

Mods reverse-patch the overloads they need. Document that **entity-bounded WE builtin groups** should use the Entity overloads.

## Filter: domain entity (locked)

A Frozen WE node matches an entity-bounded condition iff:

1. Buffer has some `g` with `(g & Flags) == Base` (unchanged), **and**
2. The node’s **resolved domain entity for that group** equals `Subject`.

### Resolving domain entity at thaw time

`Subject` is the game entity the **caller** knows changed (e.g. route Entity after recolor). The WE node must be associated with that subject.

**Recommended v1 approach (document for implementers):**

| Strategy | Pros | Cons |
|----------|------|------|
| **A. Re-resolve from `TargetEntityEffective`** | No extra ECS storage | Ambiguous for groups whose domain ≠ target (e.g. vehicle formula that needs route subject) |
| **B. Store `DynamicBuffer` of (groupId → domain Entity) at freeze** | Precise many-to-many | Memory; write on successful eval |
| **C. Heuristic by feature family** | Simple | Wrong for cross-domain formulae |

**Locked preference for docs:** **hybrid B-lite**:

1. On successful formulae eval that enables Frozen, for each membership id whose catalog scope is **E**, resolve domain entity via a **per-feature binder** (table in [04](04-group-catalog.md) / [05](05-formula-to-groups.md)) using the eval-time geometry entity + component graph, and store pairs in a new buffer e.g. `WEUpdateGroupDomain` `{ uint GroupId; Entity Domain; }` (design name illustrative).
2. Thaw job: for conditions with `Subject != Null`, require some buffer row with `GroupId` matching the condition **and** `Domain == Subject` (or match any membership `g` that equals the condition’s id family **and** domain row for that `g`).
3. If no domain row for that membership id (old saves / binder miss / buffer absent): entity condition **matches like a global** (all such WE nodes thaw for that id). When domain rows exist for the id, require `Domain == Subject`.

Alternative spike if buffer cost is high: reverse index `NativeParallelMultiHashMap<Entity, Entity>` subject → WE nodes maintained on freeze/thaw — see [06](06-research-gaps.md).

### Per-feature binders (summary)

| Feature | Resolve domain from geometry / eval entity |
|---------|-----------------------------------------------|
| Route `0x10` | Always a **`Route`** entity. `RouteNumber` is data on the route, never on vehicles. From geometry: `Route` self; else `Controller.m_Controller` when present; then `CurrentRoute.m_Route` / `Target→Owner` if owner is `Route`; else one `Owner` hop and repeat |
| Vehicle `0x11` | Vehicle entity; for consist-wide events use `Controller.m_Controller` when present |
| Building `0x12` | Building entity (address target) |
| Company `0x13` | Entity holding `TradeCost` buffer (renter/company) |
| RoadNet `0x14` | `Owner` node for props; else self if net; aggregation via `Aggregated` |
| NamedMesh `0x15` | Entity passed to `GetEntityName` / mesh color (usually TargetEntityEffective) |

Exact binder algorithms: implementation task; catalog lists **Domain entity type** per group.

## Interaction with propagate / UnfreezeAll

| Mechanism | Entity Refresh |
|-----------|----------------|
| `propagateFormulaeFrozen` | Unchanged. Thaw disables Frozen on the **matching node only**; children inherit live formulae on next walk if parent thawed and propagate was the only freeze source — same as global thaw today |
| `UnfreezeAll` | Still global; ignores subject |
| Editor bypass | Unchanged |

## Global groups and Entity overloads

If a mod calls `RefreshGroup(subject, DayNightEffect)`:

- **Recommended:** treat as global match for Global-scoped ids (ignore subject) **or** no-op with warn.
- Prefer: **ignore subject for catalog-G ids** so a mistaken Entity overload still works; entity filter applies only when the matched `g` is catalog-E.

## Burst / job notes

- `Entity` in pending conditions is blittable.
- Domain buffer must be readable in the thaw job (`BufferTypeHandle`).
- Do not complete main-thread heavy resolves inside the parallel job — domain entities are precomputed at freeze.

## Debug harness

Extend DEBUG binders (PSL-08) with:

- `debug.refreshUpdateGroupsForEntity(Entity subject, uint[] ids)`
- `debug.refreshUpdateGroupByMaskForEntity(Entity subject, uint b, uint f)`

## Compatibility

- Existing global callers unchanged.
- Layouts without domain buffer: entity Refresh no-ops for E groups until next successful freeze after FNMAP-03 lands (acceptable migration).
