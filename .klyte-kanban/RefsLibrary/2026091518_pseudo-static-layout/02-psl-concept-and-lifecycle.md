# PSL concept and lifecycle

*Design for later implementation. Not product code. Multi-group buffer revision.*

## Definition

A **Pseudo Static Layout (PSL)** branch is a WE text-tree node with a **non-empty** dedicated **update-group buffer** (one or more arbitrary `uint` ids). After one successful formulae evaluation, the branch receives an enabled **`WEFormulaeFrozen`** tag. While that tag is meaningful:

- Formulae dirty/eval is **skipped** for the branch.
- **By default**, that skip **propagates** to descendants as inherited walk state — but authors may **opt out** per node via a Transform flag ([Inheritance](#inheritance-state--opt-out-propagation)).
- **Drawing continues** every frame (last EffectiveValues / mesh / material).

**RefreshGroup** / **RefreshGroupByMask** enqueue `(b, f)` conditions (exact ids as `(id, 0xffffffff)`); a **single-pass** unfreeze job disables Frozen when any buffer `g` satisfies `(g & f) == b`. Re-eval happens later via the **natural** `CheckForUpdates` path (no immediate DirtyFormulae).

## Lifecycle

```mermaid
stateDiagram-v2
  [*] --> Idle: buffer empty or missing
  Idle --> ActiveUnfrozen: add one or more group ids
  ActiveUnfrozen --> ActiveFrozen: formulae job succeeds, enable WEFormulaeFrozen
  ActiveFrozen --> ActiveUnfrozen: RefreshGroup intersects buffer, disable tag
  ActiveFrozen --> ActiveFrozen: DrawTree skips CheckForUpdates
  ActiveUnfrozen --> Idle: clear buffer
  note right of Idle: Never enable Frozen; ignore stray enabled tag when empty
```

| Phase | Behaviour |
|-------|-----------|
| Buffer empty / missing | Not PSL. Never enable `WEFormulaeFrozen`. If enabled somehow, **ignore** (and may disable). |
| Non-empty, Frozen disabled / absent | Normal dirty/eval when due. After successful eval on **this branch**, add Frozen if missing and **enable**. |
| Non-empty + Frozen **enabled** | `DrawTree` sets `formulaeFrozen` true; skip `CheckForUpdates` (except editor selection bypass). Draw + recurse continue. Children get inherited freeze **only if** `propagateFormulaeFrozen` (default true). |
| Unfreeze | Pending ids ∩ buffer ⇒ **`SetComponentEnabled(false)`**. Next due `CheckForUpdates` re-dirties. |

Id **`0`** in the buffer is a normal membership — it does **not** mean idle.

## Multi-group

One branch may list several ids because different formulae depend on different domains (TOD vs vehicle destination, etc.). `RefreshGroup` with exact ids unfreezes a node if **any** listed id is in its buffer; `RefreshGroupByMask(b, f)` unfreezes if **any** buffer `g` has `(g & f) == b` ([06](06-refresh-group-command-and-bridge.md)).

WE builtins may annotate formulae so the UI can **auto-union** needed groups ([07](07-default-groups-and-formula-hooks.md)).

## Inheritance (state + opt-out propagation)

Frozen skip is still **state only** on the walk (`formulaeFrozen` bool) — **not** a copy of the update-group buffer. Whether that state is passed to children is an authored **Transform** flag.

| Rule | Behaviour |
|------|-----------|
| Flag host | **`WETextDataTransform`** (serializable) — illustrative name `propagateFormulaeFrozen` / `pslPropagateFrozenToChildren` |
| Default | **`true`** — inherit / propagate frozen skip to children (current automatic behaviour) |
| `false` | This node may be frozen, but recurse with **`inheritedFormulaeFrozen = false`** — children keep independent formulae dirty/eval (and may own their own update-group buffers) |
| What inherits when propagating | **`formulaeFrozen` bool** via `DrawTree` parameter only |
| Authored groups | Stay on the node that owns them; never copied onto children |
| Child buffer under **propagating** frozen ancestor | Still useless for override — ignore; UI inherited; XML warn |
| Child buffer when ancestor **does not** propagate | **Allowed** — child can be its own PSL branch |
| Unfreeze key | Only the node that owns the non-empty buffer + enabled Frozen (children never get the tag from inheritance) |
| UI | Transform: toggle “Propagate freeze to children” (default on). Update-groups window: “inherited from parent” only when an ancestor is frozen **and** propagation chain reaches this node |

### DrawTree parameter (settled)

```csharp
// Conceptual
private void DrawTree(..., bool inheritedFormulaeFrozen = false)
{
    bool formulaeFrozen = inheritedFormulaeFrozen;
    bool hasGroups = /* BufferLookup: HasBuffer && Length > 0 */;
    if (!formulaeFrozen
        && hasGroups
        && HasEnabledComponent<WEFormulaeFrozen>(nextEntity))
    {
        formulaeFrozen = true;
    }
    // Editor bypass: selected sub-entity / subtree → treat as not frozen for CheckForUpdates
    // Skip CheckForUpdates when formulaeFrozen

    bool propagate = /* WETextDataTransform.propagateFormulaeFrozen — default true */;
    bool toChildren = formulaeFrozen && propagate;
    // ALWAYS continue draw / Enqueue / child walk (subject to existing MustDraw / type rules)
    DrawTree(..., inheritedFormulaeFrozen: toChildren);
}
```

Tag placement: **`WEFormulaeFrozen` only on the branch** that owns the non-empty buffer (**enableable**). Descendants never get the tag from inheritance — only the walk bit, and only when ancestors opt to propagate.

### Why the flag

Automatic inheritance is the right default for “freeze this whole sign subtree,” but some layouts need a frozen parent (e.g. static chrome) with **live** children (e.g. countdown / line name). Opt-out propagation covers that without inventing child buffer overrides under a propagating ancestor.
## Interaction with layout kinds

| Type | Notes |
|------|-------|
| Text / Image / White* | Draw + optional dirty; Frozen skips dirty only |
| Archetype | Can host the update-group buffer for a whole subtree |
| MatrixTransform | Frozen freezes mesh TRS formulae; still uses last EffectiveValues |
| Placeholder | Walk continues; inherited frozen skips child formulae dirty **when propagate is on** |
| GameProp | `forceEditorRefresh` must respect `formulaeFrozen` / selection bypass ([05](05-skip-and-tree-shortcircuit-design.md)) |

## Editor behaviour (settled)

| Action | Effect on Frozen |
|--------|------------------|
| Picker selection bypass | Bypass `formulaeFrozen` for live preview |
| `ForceReload` / `MarkItemDirtyForRendering` / `EnqueueModification` | **Do not** disable Frozen |
| **Mod settings — force unfreeze all** | **Disable** all enabled `WEFormulaeFrozen` (global unfreeze); buffers unchanged |

### ModData button (settled)

In **`WEModData`**, same section as default asset layout reload buttons (`kSourcesTab` / `kLayoutDefaultSection` next to `PrefabLayoutsRefresh` / `ModulesSublayoutsRefresh`):

```csharp
[SettingsUIButton]
[SettingsUISection(kSourcesTab, kLayoutDefaultSection)]
public bool FormulaeUnfreezeAll // illustrative property name
{
    set => /* disable all enabled WEFormulaeFrozen — e.g. query + SetComponentEnabled(false) */;
}
```

| Rule | Behaviour |
|------|-----------|
| Scope | **Every** entity with enabled `WEFormulaeFrozen` |
| Action | **Disable** tag only — do **not** clear update-group buffers |
| After | Natural `CheckForUpdates` re-dirties when due; job may re-enable Frozen after next successful eval |
| i18n | Label/desc via `*_entries.txt` when implementing (never edit `i18n.csv`) |

Strict world PSL: only **RefreshGroup** / **RefreshGroupByMask**, emptying the buffer, or this **settings button** ends freeze for simulation (selection bypass is editor-only and does not clear the tag).

## Non-goals

- Skipping draw for frozen groups
- Copying the update-group buffer onto children
- Reverse-index unfreeze as a v1 requirement
- Prefix special modes in v1 ([08](08-id-prefix-special-cases.md))
