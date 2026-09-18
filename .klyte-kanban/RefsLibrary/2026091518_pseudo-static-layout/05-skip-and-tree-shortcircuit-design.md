# Skip placement — DrawTree vs CheckForUpdates

*Settled design. Rejects DrawTree early-return for Frozen. Multi-group buffer revision.*

## Problem: DrawTree couples draw and dirty

In `WEPreCullingSystem.DrawTree`, one visit:

1. Builds matrices / LOD / MustDraw handling
2. Calls `CheckForUpdates` (enables `WETextDataDirtyFormulae`)
3. Enqueues `WERenderData` for draw
4. Recurses children

An early `return` for Frozen (like `MustDraw == false`) would skip **drawing and children**. Filtering Frozen entities out of the walk would hide PSL texts.

**Rejected:** short-circuit / early-return `DrawTree` for `WEFormulaeFrozen`.

## Settled: visit-local `formulaeFrozen` + skip CheckForUpdates

```csharp
// Conceptual — add param alongside parentIsPlaceholder
private void DrawTree(..., bool inheritedFormulaeFrozen = false)
{
    // ... existing mesh/transform load ...

    bool formulaeFrozen = inheritedFormulaeFrozen;
    bool hasUpdateGroups = m_updateGroupBuffer.HasBuffer(nextEntity)
        && m_updateGroupBuffer[nextEntity].Length > 0;
    if (!formulaeFrozen
        && hasUpdateGroups
        && m_weFormulaeFrozen.HasEnabledComponent(nextEntity))
    {
        formulaeFrozen = true;
    }

    bool editorBypass = isAtWeEditor && IsSelectedForPslBypass(nextEntity);
    bool skipFormulaeDirty = formulaeFrozen && !editorBypass;

    // All CheckForUpdates call sites: if (skipFormulaeDirty) skip; else CheckForUpdates(...)
    // ALWAYS continue matrix / Enqueue / child walk (subject to existing MustDraw / type rules)

    bool propagate = transform.propagateFormulaeFrozen; // WETextDataTransform; default true
    DrawTree(..., inheritedFormulaeFrozen: formulaeFrozen && propagate);
}
```

When `propagateFormulaeFrozen` is **false**, this node can still skip its own formulae while children receive `inheritedFormulaeFrozen: false` and update normally ([02](02-psl-concept-and-lifecycle.md)).

### CheckForUpdates multi-gate model

| Gate | Today / PSL |
|------|-------------|
| LOD too far | Today |
| Dirty already enabled | Today |
| `nextUpdateFrame` not due | Today |
| **`formulaeFrozen` (and not editor bypass)** | **PSL** — return false, do not enable dirty |

Empty/missing update-group buffer: **ignore** stray `WEFormulaeFrozen`.

### Where `WEFormulaeFrozen` is set (enableable)

`WEFormulaeFrozen : IComponentData, IEnableableComponent` — same family as `WETextDataDirtyFormulae` / `WEWaitingRendering`.

| Action | Where | Mechanism |
|--------|-------|-----------|
| First freeze | `WEUpdateFormulaesJob` after success when buffer **non-empty** | `AddComponent` if missing, then **enable** |
| Later freeze | Same job | **Enable** only |
| Unfreeze | `RefreshGroup` / `RefreshGroupByMask`: pending `(b, f)` with `(g & f) == b` (exact = `(id, 0xffffffff)`) | **Disable** — do not remove |
| Buffer cleared | Leaving PSL | Disable; optional remove Frozen + buffer |
| DrawTree check | Visit start | `HasEnabledComponent` && buffer Length > 0 |

#### Why enableable

| Approach | Freeze / unfreeze cost |
|----------|-------------------|
| Add / Remove Frozen | Structural — slower under batch unfreeze |
| **Enable / disable** | Bit flip — cheap; query enabled-only |

**Direct job writes (no ECB)** when Frozen already exists: `ComponentLookup` / `EnabledRefRW`. First `AddComponent` still needs ECB/EM.

**Protocol:** freeze enables (phase-locked formulae job); unfreeze disables (async chunked job); DrawTree RO on the bit; overlapping writes are idempotent (`true→true` / `false→false`).

### Unfreeze scheduling (settled): chunked, **not** phase-locked

| Concern | Choice |
|---------|--------|
| Trigger | `RefreshGroup` / **`RefreshGroupByMask`** enqueue `(b, f)` pairs ([06](06-refresh-group-command-and-bridge.md)) |
| Worker | Unfreeze system drains whenever it updates — **not** tied to formulae/PreCulling |
| Parallelism | **`IJobChunk` / `ScheduleParallel`** over **enabled Frozen + update-group buffer** |
| Match | **Single pass:** any buffer `g` with `(g & f) == b` for any pending condition |
| Exact encoding | `RefreshGroup(id)` → enqueue **`(id, 0xffffffff)`** |
| Condition data | One **`NativeHashSet`** of **`(uint Base, uint Flags)`** — dedupes duplicate enqueues; exact = `(id, 0xffffffff)` |
| Index | **No reverse index in v1** — full Frozen scan + small condition list is enough |
| JobHandle | **System-owned**; `Complete()` before next schedule; **do not** assign into `state.Dependency` just to “finish the phase” |
| Cross-frame | Optional budget / drip of pending work |

```csharp
// conceptual — single predicate; unique (b, f) via HashSet
m_unfreezeDependency.Complete();
var job = new WEFormulaeUnfreezeJob
{
    pendingConditions = m_pendingConditions, // NativeHashSet<(b, f)>; exact = (id, ~0u)
    // buffer handle + EnabledRefRW<WEFormulaeFrozen>
};
m_unfreezeDependency = job.ScheduleParallel(m_frozenWithGroupsQuery, default);
// intentionally NOT combined into state.Dependency
```

`.Run()` remains fine for tiny pending sets / tests.

### Job side

- Freeze: enable after successful eval when buffer non-empty.
- Unfreeze: parallel chunk disable when any buffer `g` matches any pending `(g & f) == b`; async vs phase completion.
- Descendants: never get Frozen tag; inherit walk bit **only if** each ancestor’s Transform `propagateFormulaeFrozen` is true (default).


## Edge paths that must respect `formulaeFrozen`

| Path | Location (approx) | Risk |
|------|-------------------|------|
| First-visit DirtyFormulae add | `DrawTree` ~436–446 | Must honour `formulaeFrozen` / editor bypass |
| GameProp inline dirty | GameProp case ~621–633 | Same |
| `MustDraw` false path | Calls `CheckForUpdates` then returns | Same |

**First-visit nuance:** ensure once `WETextDataDirtyFormulae` exists, later frames honour `formulaeFrozen` ([10](10-research-gaps-and-next.md)).

## Editor selection bypass

- **Locked (PSL-02 / gap #5):** bypass is **selected sub-entity only** — `isAtWeEditor && nextEntity == m_selectedSubEntity` (same as GameProp `forceEditorRefresh`). Not full selected subtree under `CurrentEntity`.
- Do **not** disable `WEFormulaeFrozen` on ForceReload / MarkItemDirty / EnqueueModification.
- **Do** expose a ModData **SettingsUIButton** in `kLayoutDefaultSection` (with `PrefabLayoutsRefresh` / `ModulesSublayoutsRefresh`) that **disables all** enabled `WEFormulaeFrozen` — global force unfreeze ([02](02-psl-concept-and-lifecycle.md)).

## Layer summary

| Layer | Behaviour |
|-------|-----------|
| `DrawTree` | Continue draw + recurse; pass `formulaeFrozen && propagateFormulaeFrozen`; buffer Length + `HasEnabledComponent` |
| `CheckForUpdates` | Skip when `formulaeFrozen` (no editor bypass) |
| `WEUpdateFormulaesJob` | Enable Frozen on branch after success if buffer non-empty |
| RefreshGroup unfreeze | Single pass `(g & f) == b`; exact via `(id, 0xffffffff)`; chunked parallel; not phase-locked |

“Skip local formulae but continue tree/draw” is the **default** Frozen mode ([08](08-id-prefix-special-cases.md) deferred).
