# Frame order and ModificationEnd

## WE-relevant phase order (single simulation tick)

Authoritative registration comments: `BelzontWE/WriteEverywhereCS2Mod.cs` (system dependency graph).

Rough sequence:

1. **ModificationEnd** — `WEWorldPickerController` drains UI queue; `WENodeExtraDataUpdater` (roads)
2. **Rendering** — `FontServer` → atlases → `WETemplateManager` → **`WETemplateUpdateSystem`** (formulae) → prefab layout
3. **PreCulling** — **`WEPreCullingSystem`** builds `m_availToDraw`
4. **MainLoop / EndFrame** — **`WEPostRendererSystem`** (BRI from `WEWaitingRendering`), **`WERendererSystem`** (`beginContextRendering`), **`WEEmissiveLightSystem`**

```mermaid
sequenceDiagram
    participant ME as ModificationEnd
    participant R as Rendering
    participant PC as PreCulling
    participant EF as EndFrame

    ME->>ME: Picker queue MarkItemDirtyForRendering
    R->>R: WEUpdateFormulaesJob dirty formulae
    PC->>PC: DrawTree enqueue WERenderData
    EF->>EF: PostRenderer DrawText UpdateBRI
    EF->>EF: WERenderer DrawMesh
```

## Why users blame ModificationEnd

- **`WEWorldPickerController`** only runs structural/dirty writes in **`ModificationEnd`** (`Update()` dequeues `m_executionQueue`).
- **`MarkItemDirtyForRendering`** enables **`WETextDataDirtyFormulae`** + **`WEWaitingRendering`** there — the inconsistent flag combination appears **before** Rendering in the **same** tick.
- Vanilla **tool commit** (dropping **`Game.Tools.Temp`**) often aligns with the modification/tool window; permanent entities inherited stuck flags set while still ghosts.

## What ModificationEnd does *not* do

- No font jobs, no `m_availToDraw`, no `Graphics.DrawMesh`.
- Hard **crashes** in ModificationEnd are more likely from picker structural ECB (`DoWithBuffer` / destroyed parent) or road `WENodeExtraDataUpdater` — not from PreCull stagger directly.

## Picker paths that seed render pipeline state

| API | Effect |
|-----|--------|
| `MarkItemDirtyForRendering` | `nextUpdateFrame = 0`, enable `DirtyFormulae`, enable `WEWaitingRendering` (or GameProp waiting) |
| `EnqueueModification` | UI edits → often calls `MarkItemDirtyForRendering` |
| `AddItem` | Creates text entity **with `WEWaitingRendering` already present** |

See `BelzontWE/Controllers/WEWorldPickerController.cs`.

## Two different “Temp” concepts

| Meaning | Component / flag | Today (Dec 2026) |
|---------|------------------|------------------|
| **Tool ghost** | `Game.Tools.Temp` on host or layout entity | **Excluded** from PreCull pass, DrawTree, dirty formulae query, renderer, emissive lights; PostRenderer query already had `Temp` in `None` |
| **FPS toggle** | `WEModData.TempDisableRendering` | Early-outs PreCull + main renderer only — unrelated to `Game.Tools.Temp` |

Do not conflate them when re-enabling preview on tool ghosts.