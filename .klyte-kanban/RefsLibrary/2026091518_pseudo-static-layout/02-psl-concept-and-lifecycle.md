# PSL concept and lifecycle

*Design for later implementation. Not product code.*

## Definition

A **Pseudo Static Layout (PSL)** branch is a WE text-tree node with a non-zero **`updateGroupId`** (arbitrary `uint`). After one successful formulae evaluation, the branch receives a non-serializable **`WEFormulaeFrozen`** tag. While that tag is meaningful:

- Formulae dirty/eval is **skipped** for the branch and its descendants (inherited **state**).
- **Drawing continues** every frame (last EffectiveValues / mesh / material).

External **RefreshGroup** **disables** the tag for matching group ids; re-eval happens later via the **natural** `CheckForUpdates` path (no immediate DirtyFormulae on thaw).

## Lifecycle

```mermaid
stateDiagram-v2
  [*] --> Idle: updateGroupId is 0
  Idle --> ActiveUnfrozen: set non-zero updateGroupId
  ActiveUnfrozen --> ActiveFrozen: formulae job succeeds, add WEFormulaeFrozen
  ActiveFrozen --> ActiveUnfrozen: RefreshGroup disables tag
  ActiveFrozen --> ActiveFrozen: DrawTree skips CheckForUpdates
  ActiveUnfrozen --> Idle: clear updateGroupId to 0
  note right of Idle: Never enable Frozen; ignore stray enabled tag when id is 0
```

| Phase | Behaviour |
|-------|-----------|
| `updateGroupId == 0` | Not PSL. Never enable `WEFormulaeFrozen`. If enabled somehow, **ignore** (and may disable). |
| Non-zero, Frozen disabled / absent | Normal dirty/eval when due. After successful eval on **this branch**, add if missing and **enable** `WEFormulaeFrozen`. |
| Non-zero + Frozen **enabled** | `DrawTree` sets `formulaeFrozen` true; skip `CheckForUpdates` (except editor selection bypass). Draw + recurse continue. |
| Thaw | RefreshGroup **`SetComponentEnabled(false)`** on matching branches. Next due `CheckForUpdates` re-dirties. |

## Inheritance (state only)

If a **branch** has non-zero `updateGroupId`, **all descendants** act under that PSL regime for freeze/skip.

| Rule | Behaviour |
|------|-----------|
| What inherits | **`formulaeFrozen` bool** via `DrawTree` parameter — not a copy of `updateGroupId` |
| Authored id | Stays **only on the branch**; children keep `0` (or ignored if set) |
| Child field | Useless under an ancestor group — no override |
| Thaw key | Branch’s authored `updateGroupId`; children are not keyed by a copied id |
| UI | Show “inherited from parent”; disable local id editing |
| XML | Warn if child has non-zero id under ancestor with non-zero id; prefer ignore child id |

### DrawTree parameter (settled)

```csharp
// Conceptual
private void DrawTree(..., bool inheritedFormulaeFrozen = false)
{
    bool formulaeFrozen = inheritedFormulaeFrozen;
    if (!formulaeFrozen
        && HasEnabledComponent<WEFormulaeFrozen>(nextEntity)
        && transform.updateGroupId != 0)
    {
        formulaeFrozen = true;
    }
    // Editor: if selected sub-entity / selected subtree → treat as not frozen for CheckForUpdates
    // Skip CheckForUpdates when formulaeFrozen
    // Recurse children with formulaeFrozen
}
```

Tag placement: **`WEFormulaeFrozen` only on the branch** that owns the non-zero id (**enableable**). Descendants never get the tag; they inherit via the walk parameter. Thaw disables rather than removes.

## Interaction with layout kinds

| Type | Notes |
|------|-------|
| Text / Image / White* | Normal: draw + optional dirty; Frozen skips dirty only |
| Archetype | Structural root; can host `updateGroupId` for whole subtree |
| MatrixTransform | Formulae-driven TRS; Frozen freezes those formulae but still multiplies last EffectiveValues into matrices |
| Placeholder | Instance multiply / template children still walk; inherited frozen skips child formulae dirty |
| GameProp | Existing `forceEditorRefresh` path must respect `formulaeFrozen` / selection bypass ([05](05-skip-and-tree-shortcircuit-design.md)) |

## Editor behaviour (settled)

| Action | Effect on Frozen |
|--------|------------------|
| Picker selection (`m_selectedSubEntity` / selected subtree) | **Bypass** `formulaeFrozen` for live preview (extend GameProp `forceEditorRefresh` idea) |
| `ForceReload` | Rebinds UI only — **does not** remove Frozen |
| `MarkItemDirtyForRendering` / `EnqueueModification` | Rendering dirty path — **does not** remove Frozen |

Strict PSL: only **RefreshGroup** (and clearing `updateGroupId` to `0`) ends freeze for world simulation.

## Non-goals

- Skipping draw for frozen groups
- Copying `updateGroupId` onto children at runtime
- WE-owned default update-group catalog ([07](07-default-groups-and-formula-hooks.md))
- Prefix special modes in v1 ([08](08-id-prefix-special-cases.md))
