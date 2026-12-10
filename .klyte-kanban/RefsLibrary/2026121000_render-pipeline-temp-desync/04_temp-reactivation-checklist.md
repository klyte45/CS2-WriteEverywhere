# Future: re-enable WE rendering on `Game.Tools.Temp`

**Current policy (Dec 2026):** Tool ghosts are **ignored** everywhere except the data paths that create them. Live preview while placing/editing **does not** draw WE text on `Temp` hosts.

Use this checklist when product asks for **preview-on-ghost** again.

## Prerequisites (do not skip)

0. **Picker placement/delete hardening** — [05-road-upgrade-placement-delete.md](05-road-upgrade-placement-delete.md) (recursive delete, queue `Exists` guards, stale selection). Required before Temp preview to avoid split-brain on commit/upgrade.
1. **Dirty formulae invariant** — `m_textDataDirtyQuery` must **not** exclude entities that still need formulae because `WEWaitingRendering` is enabled. If you gate waiting separately, document the alternate clearing path.
2. **First-visit DrawTree** — If first visit adds `DirtyFormulae` and returns, Rendering must run formulae **before** expecting enqueue in the same tick; if you draw on Temp in PreCull without return, you must not enable waiting until formulae can run on that entity.
3. **PostRenderer alignment** — Today PostRenderer **skips** `Temp`. Any re-enable must either:
   - Remove `Temp` from PostRenderer `None` **and** complete BRI on ghosts, or
   - Keep PostRenderer skip but **never** set `WEWaitingRendering` on ghosts (draw only from placeholder/white paths), or
   - On `Temp` removal / commit, **scrub** waiting/dirty flags and force `MarkItemDirtyForRendering` on permanent entity.

## Suggested rollout order

| Step | Action | Risk |
|------|--------|------|
| 1 | Add dev-only flag (e.g. `WeData.PreviewTempRendering`) default **off** | Scope |
| 2 | Re-enable **PreCull DrawTree only** for Temp — still exclude cull `PassedCulling` hosts if vanilla does not pass ghosts | Wrong matrices |
| 3 | Add **formulae** for Temp entities (remove `Temp` from update query `None` selectively) | CPU |
| 4 | Add **PostRenderer** for Temp OR explicit commit scrub | Split-brain |
| 5 | Re-enable **renderer + emissive** skips removal | Leftover queue rows |
| 6 | Tool **commit** hook: `MarkItemDirtyForRendering` on permanent host + clear stale flags on converted entities | ModificationEnd desync |

## Files to touch (expected)

- `BelzontWE/Systems/WEPreCullingSystem.cs` — remove early `Temp` returns behind flag
- `BelzontWE/Templates/WETemplateUpdateSystem.cs` — narrow `Temp` in `None` to queries that should run on ghosts
- `BelzontWE/Systems/WEPostRendererSystem.cs` — query `None` for `Temp`
- `BelzontWE/Systems/WERendererSystem.cs`, `WEEmissiveLightSystem.cs` — draw guards
- `BelzontWE/Controllers/WEWorldPickerController.cs` — commit / `Temp` lifecycle
- Tests: NUnit around flag combinations (`DirtyFormulae` + `WEWaitingRendering`) if infra allows ECB queries

## Regression tests (manual)

- Place new sign → move ghost → confirm → text appears **within 1–2 frames** after commit.
- Cancel tool → no `WEWaitingRendering` left on abandoned entities.
- Edit formulae on ghost → commit → permanent instance matches preview string.
- Rapid spam place/cancel → no steady-state flash on unrelated props (stagger bypass still works for waiting children on **non-Temp** hosts).

## Related docs

- Generic end-to-end pipeline (may predate these fixes): [03_RenderingPipelineEndToEnd.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md)
- Font pipeline: [03_FontProcessing/01_ArchitectureAndPipeline.md](../2026033023_CodeStructureAnalysis/03_FontProcessing/01_ArchitectureAndPipeline.md)