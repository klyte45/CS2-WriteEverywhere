# Refresh group command and bridge

*v1 sketch. Multi-group buffer revision + **ushort namespace** ownership. Fuller API details deferred to [10](10-research-gaps-and-next.md).*

## Role split

| Actor | Owns |
|-------|------|
| **WE** | Update-group **buffer** + Frozen; DrawTree skip; namespace + group register APIs; picker; RefreshGroup unfreeze; **built-in** groups + formula annotations ([07](07-default-groups-and-formula-hooks.md)); may refresh WE-owned domains |
| **Other mods** | Claim **namespace(s)**; register ids under those namespaces; domain events; `RefreshGroup` when those domains change |

Pattern matches existing bridges (`TemplatesManagementBridge.RegisterCustomTemplates(Assembly, …)`, etc.).

## Group id layout

Each `uint` update-group id is a **namespace + local**:

| Bits | Field | Type |
|------|-------|------|
| 31..16 | **Namespace** | `ushort` = `(ushort)(id >> 16)` |
| 15..0 | Local id within namespace | `ushort` |

Example: WE namespace `0x0000` → ids `0x00000000`–`0x0000FFFF`. Mod namespace `0xA1B2` → ids `0xA1B20000`–`0xA1B2FFFF`.

## Namespace registration (required before groups)

Mods **must** register **at least one** namespace (`ushort`) before any `RegisterUpdateGroup` call for ids under that namespace. Same idea as WE’s reserved band: **`0x0000XXXX` is WE’s own namespace**.

**Cap:** each **`Assembly` instance** may own **at most 4** namespaces. A 5th distinct `ns` claim → **reject**. Idempotent re-register of an already-owned `ns` (same `Assembly` reference) does **not** count toward the cap.

```csharp
public static bool RegisterUpdateGroupNamespace(
    Assembly mainAssembly,
    ushort ns);
```

| Parameter | Role |
|-----------|------|
| `mainAssembly` | Claiming **owner object** — association is by **`Assembly` reference**, not by name |
| `ns` | High 16 bits used by later group ids |

### Ownership dictionary

Bridge keeps a map:

```text
Dictionary<ushort /* ns */, Assembly /* owner, or null if forbidden */>
```

Track per-`Assembly` claim counts (or derive by scanning values with reference equality) to enforce the **≤ 4** cap.

| Map state for `ns` | Meaning | `RegisterUpdateGroupNamespace` |
|--------------------|---------|--------------------------------|
| **Key absent** | Unclaimed | Allow if reserved-ns short-name checks pass **and** this `Assembly` owns **&lt; 4** namespaces → set value = **`mainAssembly`** |
| **Value = same `Assembly`** | Already owned by caller | Allow (idempotent; **no** extra cap cost) — compare by **reference** |
| **Value = other `Assembly`** | Owned by another assembly | **Reject** |
| **Value = `null`** | **Forbidden to anyone** | **Reject** always |

### Built-in / reserved namespaces

| Namespace (`ushort`) | Policy |
|----------------------|--------|
| `0x0000` | **WE only** — WE’s internal band `0x0000XXXX`. Other assemblies **reject**. |
| `0xF450` | Reserved for **`AddressesCS2`**. Other assemblies **reject**. |
| `0xF451` | Reserved for **`ExtendedTransportManager`**. Other assemblies **reject**. |
| `0xF452`–`0xF45F` (inclusive) | **Future / unused** — seed map with **`null`**; **no** assembly may claim. |

**Short assembly name** (`AssemblyName.Name`) is used **only** to validate these restricted namespaces before storing the `Assembly` object — it is **not** the ownership key.

Even for `0xF450` / `0xF451` / `0x0000`, the owning mod (or WE) **must still call** `RegisterUpdateGroupNamespace` before registering group ids. Flow:

1. If `ns` is forbidden (`null` in map / `0xF452`–`0xF45F`) → reject.
2. If `ns` is restricted (`0x0000` / `0xF450` / `0xF451`) → require short name matches WE / `"AddressesCS2"` / `"ExtendedTransportManager"` respectively; else reject.
3. Apply ownership map rule (absent → store **`mainAssembly`**; same reference → ok; other / null → reject) and the **≤ 4** cap.

Illustrative seed:

- Pre-insert `0xF452`…`0xF45F` → `null`.

## Group registration

```csharp
public static bool RegisterUpdateGroup(
    Assembly mainAssembly,
    uint updateGroupId,
    string localeEntryKey);
```

| Parameter | Role |
|-----------|------|
| `mainAssembly` | Must already own `ns = (ushort)(updateGroupId >> 16)` — map value **reference-equals** this `Assembly` |
| `updateGroupId` | Full `uint`; high ushort = namespace |
| `localeEntryKey` | Assembled locale id for picker / context menu via `translate` |

### Validation order (settled)

1. `ns = (ushort)(updateGroupId >> 16)`.
2. Look up ownership map for `ns`:
   - Missing, `null`, or value is not the same **`Assembly` reference** as `mainAssembly` → **reject** (mod must `RegisterUpdateGroupNamespace` first with that assembly object).
3. Duplicate id policy: **first register wins** for picker label; later same id from another (or same) source → **warn** (include sources).

`RefreshGroup` may still be called with any id (including WE / reserved namespaces) — ownership applies to **registration**, not unfreeze.

## RefreshGroup (unfreeze)

Two bridge entry points — exact ids (`RefreshGroup`) and mask (`RefreshGroupByMask`). Internally both enqueue the **same** pending **`NativeHashSet`** of `(b, f)` conditions; the unfreeze job is a **single pass** ([05](05-skip-and-tree-shortcircuit-design.md)).

### Exact ids

```csharp
public static void RefreshGroup(params uint[] updateGroupIds);
```

| Rule | Behaviour |
|------|-----------|
| Match | Entities with **enabled** `WEFormulaeFrozen` + **non-empty** update-group buffer where **any** buffer id matches a pending condition |
| Action | **`SetComponentEnabled<WEFormulaeFrozen>(false)`** |
| DirtyFormulae | **Do not** enable / add |
| `nextUpdateFrame` | **Do not** force to `0` |
| Empty pending / no matches | No-op |
| Id `0` | **Valid** — enqueued as `(0, 0xffffffff)` |
| Batch | `params` many ids in one call |
| Enqueue | Each id → **`NativeHashSet.Add((id, 0xffffffff))`** (full mask ⇒ exact equality; dupes ignored) |

### Mask — distinct method name

```csharp
public static void RefreshGroupByMask(uint b, uint f);
```

Named separately from `RefreshGroup` so a two-id exact unfreeze `RefreshGroup(id1, id2)` is never confused with mask semantics.

| Parameter | Role |
|-----------|------|
| `b` | **Base** value |
| `f` | **Bit flag / mask** |

Match rule for each buffer group id `g` (same for exact and mask conditions):

```text
(g & f) == b
```

Exact ids are the special case `f == 0xffffffff`: `(g & 0xffffffff) == id` ⇔ `g == id`.

| Rule | Behaviour |
|------|-----------|
| Enqueue | Add **`(b, f)`** to the **same** pending **`NativeHashSet`** as exact ids (duplicate pairs ignored) |
| Condition struct | Burst-friendly pair, e.g. `struct WEUpdateGroupMaskCondition { public uint Base; public uint Flags; }` with equality/hash — store in **`NativeHashSet<>`** |
| Multiple conditions | Unfreeze if **any** pending `(b, f)` matches **any** buffer `g` |
| Empty `f` | `(g & 0) == b` → only when `b == 0` matches every `g` — avoid accidental mass unfreeze; impl may warn on `f == 0` |

### Why single-pass + HashSet (settled)

| Concern | Notes |
|---------|--------|
| Correctness | `(id, 0xffffffff)` is exact equality; one predicate for all conditions |
| Dedup | `NativeHashSet<(b,f)>` (or hashed struct) drops repeated enqueues in the same drain window — same id / same mask called thrice → **one** check per entity |
| HashSet cost | **Low.** Insert/iterate over a handful of pairs is noise next to the Frozen chunk scan. Not “a lot.” |
| Job shape | Enumerate the set once per entity (or copy to a temp array after Complete if preferred); nested loop buffer × unique conditions |
| vs NativeList only | List is slightly more cache-friendly to iterate, but without dedupe you pay duplicate `(g & f) == b` tests when callers spam the same Refresh* — HashSet wins on net for messy call patterns |
| vs dual path (HashSet of ids + list of masks) | Rejected — unified pair set is simpler |

### Shared unfreeze behaviour

| Rule | Behaviour |
|------|-----------|
| DirtyFormulae / `nextUpdateFrame` | Unchanged — **do not** force dirty or frame 0 |
| Parallelism | Chunked **ScheduleParallel**; **not** phase-locked; system-owned JobHandle |
| After disable | Natural `DrawTree` → `CheckForUpdates` later re-dirties; job re-evals; re-enables Frozen if buffer still non-empty |

### Query / worker sketch (single pass)

- Query: enabled `WEFormulaeFrozen` + update-group buffer.
- Pending: **`NativeHashSet<WEUpdateGroupMaskCondition>`** — exact ids as `(id, 0xffffffff)`; duplicates coalesced on add.
- Per entity: for each buffer `g`, for each unique pending `(b, f)`, if `(g & f) == b` → disable Frozen (can early-out).
- Optional: after `Complete()`, snapshot set → dense array for the job if iteration ergonomics prefer it (still unique).
- **No reverse index in v1** — parallel full Frozen scan is acceptable.
- Descendants: no Frozen tag; unfreeze via walk state when branch disables.

## UI authorship

Membership editing uses a **dedicated floating window** (show / add / remove only) — same VUIO pattern as Variables / Instancing / Appearance panels; not a single inline field ([09](09-serialization-and-xml.md)).

On a branch (not under inherited PSL), that window supports:

1. Add/remove **arbitrary** hex ids (including `0x00000000`).
2. Pick **registered** groups (WE builtins + mods).
3. **Autosuggest / auto-union** from formula annotations ([07](07-default-groups-and-formula-hooks.md)).

Inherited children (when freeze **propagates** to them): floating-window controls disabled; inherited indicator ([09](09-serialization-and-xml.md)).

Strict world PSL: only **RefreshGroup** / **RefreshGroupByMask**, emptying the buffer, or the ModData **unfreeze-all** button ends freeze for simulation (selection bypass is editor-only and does not clear the tag).

## Non-goals for this bridge (v1)

- Unregister namespace / group API ([10](10-research-gaps-and-next.md))
- Prefix / **mode** unfreeze beyond the settled **`RefreshGroupByMask(b, f)`** API ([08](08-id-prefix-special-cases.md))
- Immediate force-dirty unfreeze (ModData unfreeze-all still only **disables** Frozen — natural dirty path)
- Reverse-index maintenance
- String→hash derivation of ids

## Related existing bridges

- `BelzontWE/Bridge/TemplatesManagementBridge.cs`
- `BelzontWE/Bridge/ImageManagementBridge.cs`
- `BelzontWE/Bridge/FontManagementBridge.cs` / `MeshManagementBridge.cs`
