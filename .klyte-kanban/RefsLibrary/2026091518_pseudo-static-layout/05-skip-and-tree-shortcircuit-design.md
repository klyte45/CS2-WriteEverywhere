# Skip placement — DrawTree vs CheckForUpdates

*Settled design. Rejects DrawTree early-return for Frozen.*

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
    if (!formulaeFrozen
        && m_weFormulaeFrozen.HasEnabledComponent(nextEntity)
        && transform.updateGroupId != 0)
    {
        formulaeFrozen = true;
    }

    bool editorBypass = isAtWeEditor && IsSelectedForPslBypass(nextEntity); // extend forceEditorRefresh
    bool skipFormulaeDirty = formulaeFrozen && !editorBypass;

    // All CheckForUpdates call sites: if (skipFormulaeDirty) { /* do not call / treat as false */ }
    // else CheckForUpdates(...);

    // ALWAYS continue matrix / Enqueue / child walk (subject to existing MustDraw / type rules)

    // Recurse:
    DrawTree(..., formulaeFrozen);
}
```

### CheckForUpdates multi-gate model

| Gate | Today / PSL |
|------|-------------|
| LOD too far | Today |
| Dirty already enabled | Today |
| `nextUpdateFrame` not due | Today |
| **`formulaeFrozen` (and not editor bypass)** | **PSL** — return false, do not enable dirty |

`updateGroupId == 0` on the branch: **ignore** stray `WEFormulaeFrozen` (do not set `formulaeFrozen` from local tag alone).

### Where `WEFormulaeFrozen` is set (prefer **enableable**)

**Recommendation:** `WEFormulaeFrozen : IComponentData, IEnableableComponent` — same family as `WETextDataDirtyFormulae` / `WEWaitingRendering`.

| Action | Where | Mechanism |
|--------|-------|-----------|
| First freeze on a branch | `WEUpdateFormulaesJob` after successful eval when `updateGroupId != 0` | `AddComponent` if missing, then **`SetComponentEnabled(true)`** |
| Later freeze (re-freeze after thaw) | Same job | **`SetComponentEnabled(true)`** only (no structural change) |
| Thaw | RefreshGroup exact `updateGroupId` match | **`SetComponentEnabled(false)`** — do **not** remove the component |
| Off / id cleared to `0` | Cleanup when leaving PSL | Disable; optional remove later |
| DrawTree check | Visit start | `HasEnabledComponent<WEFormulaeFrozen>` (not mere `HasComponent`) && `updateGroupId != 0` |

#### Why enableable is more efficient for state swapping

| Approach | Freeze / thaw cost |
|----------|-------------------|
| Add / Remove component | Structural archetype change — chunk moves, barrier/ECB sync, slower under batch RefreshGroup |
| **Enable / disable** | Bit flip in enableable mask — cheap; queries can filter enabled-only |

Hot path in DrawTree stays a lookup (`HasEnabledComponent`); RefreshGroup may thaw many entities at once — enableable wins there.

**Multi-phase thaw:** because disable is non-structural, unfreeze work can run as jobs/systems across **multiple update phases** (or spread a large RefreshGroup over frames) without forcing archetype moves or the sync cost of Add/Remove at each step. Later systems in the same frame (or next PreCulling) simply see `HasEnabledComponent == false` and resume normal `CheckForUpdates`. Still coordinate write access / ECB playback normally — enableable is not a free-for-all race — but it removes the structural barrier that would otherwise serialize thaw.

**Direct job writes (no ECB) when the component already exists:** Unity allows toggling enableable bits in-job via `ComponentLookup<T>.SetComponentEnabled` / `EnabledRefRW<T>` (write access) **without** an `EntityCommandBuffer`, because that is not a structural change. So a dedicated thaw job can disable `WEFormulaeFrozen` immediately for entities that already have the component.

| Operation | ECB required? |
|-----------|----------------|
| **Disable / enable** existing `WEFormulaeFrozen` | **No** — direct lookup / enabled-ref in the job |
| **First-time `AddComponent`** (never frozen before) | **Yes** (or main-thread EM) — structural |

**Race-freedom ≠ skipping ECB.** Avoiding ECB removes deferred command playback and structural sync points; it does **not** by itself satisfy the job safety system.

**Protocol-level mutual exclusion (intended PSL design):** if the only writers are freeze and unfreeze, the pipeline often makes simultaneous writes to the **same entity** unlikely:

| Writer | When it runs | Which entities it writes |
|--------|--------------|---------------------------|
| Freeze | Phase-locked in `WEUpdateFormulaesJob` after dirty eval | Branches that just evaluated → typically **not** already enabled-Frozen (dirty was allowed) |
| Unfreeze | RefreshGroup / thaw job | Query **enabled** Frozen + matching `updateGroupId` → skips already-disabled |
| DrawTree | Earlier / separate | **Read-only** `HasEnabledComponent` for the freeze check |

So: thaw does not enable; freeze does not disable; thaw’s predicate skips entities already unfrozen; freeze runs in a gap after DrawTree (RO check) and only on the dirty path. An entity that is still frozen usually never enters the freeze writer; an entity that is already thawed usually never enters the thaw writer. That **logical** non-overlap is real for the happy path.

**Practical stance for docs/impl:** prefer direct in-job disable for thaw and immediate enable on freeze. First `AddComponent` remains structural (ECB / EM), separate from the enable-bit story.

### Thaw scheduling (settled): chunked, **not** phase-locked

Freeze stays **phase-locked** (formulae job). Unfreeze must **not** be locked to that phase (or to PreCulling).

| Concern | Choice |
|---------|--------|
| Trigger | `RefreshGroup(ids)` **enqueues** work (pending id set / queue) — does not need to finish all disables inline |
| Worker | Dedicated thaw system/job drains the pending set whenever it updates — **any** convenient update group / frame; not tied to formulae phase |
| Parallelism | **`IJobChunk` / `ScheduleParallel`** (or equivalent) so large thaws split across chunks and run faster |
| Cross-frame | Optional budget: process up to N chunks / entities per system tick; leftover stays pending — still not phase-locked |
| ECB | **No** for disable (component already present); direct enableable write in the job |
| vs freeze | May overlap freeze in wall-clock time; correctness via predicates + idempotent bits. **Do not** hand-couple to the formulae job handle. **Do not** require putting thaw into `state.Dependency` just so “the phase completes” — see below |

```csharp
// conceptual
// Bridge: RefreshGroup → add ids to pending NativeHashSet/queue (main thread / sync point OK)
// Thaw system OnUpdate (not phase-locked to formulae):
m_thawDependency.Complete(); // finish prior thaw pass before recycling buffers / re-query
var job = new WEFormulaeUnfreezeJob
{
    pendingIds = m_pendingIds,
    // EnabledRefRW / ComponentLookup write for WEFormulaeFrozen — direct, no ECB
    transformHandle = GetComponentTypeHandle<WETextDataTransform>(true),
};
m_thawDependency = job.ScheduleParallel(m_frozenQuery, default);
// intentionally NOT: state.Dependency = JobHandle.CombineDependencies(state.Dependency, m_thawDependency);
// Phase / later systems proceed; thaw runs async. DrawTree RO + natural dirty gap tolerate lag.
```

| Approach | Use when |
|----------|----------|
| **ScheduleParallel + system-owned `JobHandle`** | Default — chunked, not phase-locked, **does not** stall the update phase via `state.Dependency` |
| `.Run()` on a small pending set | Tiny RefreshGroup / tests / debug |
| Multi-frame drip | Huge thaw — budgeted drain; still ScheduleParallel or Run on a subset; keep handle on the thaw system |

**Why not `state.Dependency = …`?** Assigning the thaw handle into `state.Dependency` pulls that work into the world’s combined dependency chain for subsequent systems / barriers in that update. Thaw does **not** need to finish for the phase to be valid: disables are idempotent, DrawTree only reads the bit, and re-dirty is intentionally deferred. Prefer a **thaw-system-private** `JobHandle`: `Complete()` before the next schedule (or when disposing), ScheduleParallel with `default`/prior thaw handle only — let the phase move on.

Unity may still complain if another scheduled writer to the same enableable type overlaps without a shared dependency — if that trips in practice, combine **only** with that writer’s handle, or Complete thaw before freeze’s system if they share a sync point. That is a local fix, not “thaw must be in every phase Dependency.”

**Not** “must `.Run()` and finish before formulae.” DrawTree remains RO on the bit; next eligible dirty/eval after disable is enough (already settled: no immediate DirtyFormulae on thaw).

Tradeoff: once added, the component stays on the entity (disabled when thawed). That is fine and matches other WE enableable tags. Do **not** serialize it ([09](09-serialization-and-xml.md)).

Optional: formulae job / cleanup path disables (or strips) when `updateGroupId == 0`.

### Job side

- Freeze path: enable after successful eval on branch (`updateGroupId != 0`).
- Thaw path: parallel chunk disable for pending ids; query enabled Frozen + matching id; **async** vs phase completion.
- Descendants under inherited freeze never get the tag; they simply never get dirtied while parent walk passes `formulaeFrozen == true`.

## Edge paths that must respect `formulaeFrozen`

Documented from current code — implementers must not leave holes:

| Path | Location (approx) | Risk |
|------|-------------------|------|
| First-visit DirtyFormulae add | `DrawTree` ~436–446 | Adds dirty then returns without children — must not enable dirty when `formulaeFrozen` (unless editor bypass / first-time component existence rules carefully designed) |
| GameProp inline dirty | `DrawTree` GameProp case ~621–633 | Forces dirty when `forceEditorRefresh \|\| CheckForUpdates` — frozen gate must apply unless editor bypass |
| `MustDraw` false path | Still calls `CheckForUpdates` then returns | Should respect `formulaeFrozen` the same way |

**First-visit nuance:** today, missing `WETextDataDirtyFormulae` component causes add + return before normal processing. PSL design should ensure that once the component exists, subsequent frames honour `formulaeFrozen`. Exact interaction with “component never added while frozen” is an implementation spike in [10](10-research-gaps-and-next.md).

## Editor selection bypass

Extend GameProp precedent:

- `forceEditorRefresh = isAtWeEditor && nextEntity == m_selectedSubEntity` (and/or selected subtree under CurrentEntity).
- When true: **do not** skip CheckForUpdates for Frozen — live preview while editing.
- Do **not** remove `WEFormulaeFrozen` on ForceReload / MarkItemDirtyForRendering / EnqueueModification.

## Layer summary

| Layer | Frozen behaviour |
|-------|------------------|
| `DrawTree` | Continue draw + recurse; pass `formulaeFrozen`; check `HasEnabledComponent` |
| `CheckForUpdates` | Skip when `formulaeFrozen` (no editor bypass) |
| `WEUpdateFormulaesJob` | Enable Frozen on branch after success; never when id `0` |
| RefreshGroup | **Disable** tag only |

“Skip local formulae but continue tree/draw” is the **default** Frozen mode — not a special prefix ([08](08-id-prefix-special-cases.md)).
