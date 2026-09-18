# Current formulae update pipeline

*Source: in-repo BelzontWE · `WEPreCullingSystem`, `WETemplateUpdateSystem`, `WETextData*` · Related: [CodeStructureAnalysis Formulaes](../2026033023_CodeStructureAnalysis/02_Formulaes/01_ArchitectureAndDataFlow.md)*

## Purpose

Fact base for Pseudo Static Layout design. There is **no** existing Frozen / static / skip-update tag today. Throttling uses `nextUpdateFrame`, LOD, `MustDraw`, and enableable dirty/waiting components.

## Two-phase flow

Formulae recalculation is **not** recursive evaluation inside one method. It is:

1. **`WEPreCullingSystem`** — recursive `DrawTree` while building render matrices; **marks** nodes dirty via enableable `WETextDataDirtyFormulae`.
2. **`WETemplateUpdateSystem`** — later runs **`WEUpdateFormulaesJob`** on dirty entities (flat query, not a tree walk).

```mermaid
flowchart TD
  cull[WEPreCulling PassedCulling]
  walk[DrawTree recursive depth le 16]
  check[CheckForUpdates]
  dirty[Enable WETextDataDirtyFormulae]
  enqueue[Enqueue WERenderData]
  job[WEUpdateFormulaesJob]
  disable[Disable DirtyFormulae]
  next[Bump nextUpdateFrame]

  cull --> walk
  walk --> check
  walk --> enqueue
  check -->|due| dirty
  dirty --> job
  job --> disable
  job --> next
```

## Tree walk (`WEPreCullingSystem.DrawTree`)

**File:** `BelzontWE/Systems/WEPreCullingSystem.cs`

Essential signature (today):

```csharp
private void DrawTree(Entity geometryEntity, Entity nextEntity, Matrix4x4 prevMatrix,
    Matrix4x4 geomMatrix, int unfilteredChunkIndex, in FixedString512Bytes variables,
    int nthCall, bool parentIsPlaceholder = false)
```

### Short-circuits (existing)

| Condition | Effect |
|-----------|--------|
| `nthCall >= 16` | Return (depth cap) |
| Missing `WETextDataMesh` | Destroy recursive, return |
| No `WETextDataDirtyFormulae` component yet | Add component with geometry+vars, **return** (first visit only marks; no children this frame) |
| `useFormulaeToCheckIfDraw && !MustDraw` | `CheckForUpdates` then **return** — **skips draw and subtree** |
| Type-specific | Archetype / Placeholder / WhiteCube / etc. early returns after their work |

### Coupled draw + dirty

Inside the same visit, after matrix / LOD work, the walk typically:

1. Calls **`CheckForUpdates`** (may enable `WETextDataDirtyFormulae`)
2. **`m_newItemsRender.Enqueue(WERenderData…)`** for draw
3. Recurses `WESubTextRef` / `WETemplateUpdater` children

**Implication for PSL:** an early `return` for “frozen” (like `MustDraw == false`) would hide texts. See [05](05-skip-and-tree-shortcircuit-design.md).

### `CheckForUpdates` (today)

```csharp
private bool CheckForUpdates(Entity geometryEntity, Entity nextEntity, int unfilteredChunkIndex,
    in FixedString512Bytes variables, int currentLod)
{
    if (minLodUpdateSetting > currentLod) return false;
    if (m_weDirtyFormulae.HasEnabledComponent(nextEntity)) return false;
    if (m_weMainLookup[nextEntity].nextUpdateFrame < frameCount)
    {
        // Set DirtyFormulae payload + enable
        return true;
    }
    return false;
}
```

Gates today:

1. LOD vs `RequiredLodForFormulaesUpdate` (`WEModData`)
2. Dirty already enabled → skip
3. `nextUpdateFrame < frameCount` → enable dirty

PSL adds gate 4 — see [05](05-skip-and-tree-shortcircuit-design.md).

### Editor selection precedent

- Geometry frame-mask skip is relaxed when `isAtWeEditor && entity == m_selectedEntity`.
- GameProp path: `forceEditorRefresh = isAtWeEditor && nextEntity == m_selectedSubEntity` can force dirty + render enqueue bypassing normal `CheckForUpdates` gating.

PSL editor behaviour reuses this idea as **selection bypass** of the frozen gate — without removing the freeze tag ([02](02-psl-concept-and-lifecycle.md)).

## Formulae evaluation (`WETemplateUpdateSystem`)

**File:** `BelzontWE/Templates/WETemplateUpdateSystem.cs`

Query: `WETextDataMain|Material|Transform|Mesh` + enabled `WETextDataDirtyFormulae` + `WETextComponentValid`, excluding `WEWaitingRendering` / Deleted (and priority early returns for loading / template dirty / etc.).

Per dirty entity in `WEUpdateFormulaesJob`:

1. `material.UpdateFormulaes` / `transform.UpdateFormulae` / `mesh.UpdateFormulaes`
2. Maybe `WEWaitingRendering` / `WETemplateDirtyInstancing`
3. Disable `WETextDataDirtyFormulae`
4. Schedule `main.nextUpdateFrame = frameCount + interval + (i % interval)`

## Components involved (today)

| Type | Role |
|------|------|
| `WETextDataDirtyFormulae` | Enableable dirty flag + vars + geometry |
| `WETextDataMain.nextUpdateFrame` | Throttle re-dirty |
| `WETextDataTransform.MustDraw` / formulae | Skip draw + subtree when false |
| `WEWaitingRendering` | Mesh rebuild path; excludes from dirty query |
| `WESimulationTextType` | Archetype / Placeholder / MatrixTransform / GameProp behaviour in walk |

## Closest existing “skip” concepts (not PSL)

| Concept | Behaviour |
|---------|-------------|
| Archetype / MatrixTransform | Structural layout nodes — still walk children |
| `MustDraw` false | Skips **draw and subtree** |
| `nextUpdateFrame` | Periodic re-eval throttle |
| LOD gate | Skip dirty when too far |

**None** of these are a freeze-until-external-unfreeze group.

## UI / bridge refresh today (not PSL)

| API | Effect |
|-----|--------|
| `WEWorldPickerController.ForceReload` | Rebinds UI controllers for current item |
| `MarkItemDirtyForRendering` | Enables `WEWaitingRendering` (or GameProp waiting path) |
| `EnqueueModification` | Writes component then marks for rendering |
| `TemplatesManagementBridge.ForceReloadLayouts` | Prefab templates dirty |
| `WEModData.PrefabLayoutsRefresh` / `ModulesSublayoutsRefresh` | Settings buttons in `kLayoutDefaultSection` — reload default / module layouts |

There is **no** “refresh update group” / “unfreeze all” API yet — sketched in [06](06-refresh-group-command-and-bridge.md) and [02](02-psl-concept-and-lifecycle.md) (ModData unfreeze-all beside those layout buttons).

## Key absolute paths

- `BelzontWE/Systems/WEPreCullingSystem.cs`
- `BelzontWE/Templates/WETemplateUpdateSystem.cs`
- `BelzontWE/Components/WETextData/WETextDataDirtyFormulae.cs`
- `BelzontWE/Components/WETextData/WETextData{Main,Transform,Mesh,Material}.cs`
- `BelzontWE/Controllers/WEWorldPickerController.cs`
- `BelzontWE/Bridge/TemplatesManagementBridge.cs`
