# Render pipeline, Temp ghosts, and ModificationEnd desync

> **Purpose:** Capture investigation and fixes (Dec 2026) for text **flashing**, **never appearing**, and **pipeline desync** tied to `Game.Tools.Temp`, `WEWaitingRendering`, and `WETextDataDirtyFormulae`. Use this pack when **re-enabling preview/render on Temp entities** or changing cull/update/render ordering.

| Field | Value |
|-------|--------|
| **Status** | **Delivered** (fixes in repo); **Active** for Temp-reactivation design |
| **Date** | 2026-12-10 |
| **Related code** | `WEPreCullingSystem`, `WETemplateUpdateSystem`, `WERendererSystem`, `WEPostRendererSystem`, `WEEmissiveLightSystem`, `WEWorldPickerController` |
| **Supersedes** | Ad-hoc chat notes only; cross-check [03_RenderingPipelineEndToEnd.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md) for generic pipeline (may predate these fixes) |

## Documents

| File | Topic |
|------|--------|
| [01_frame-order-and-phases.md](01_frame-order-and-phases.md) | Tick order; why **ModificationEnd** is where desync *starts*, not where PreCull runs |
| [02_old-root-causes.md](02_old-root-causes.md) | Pre-fix failure modes (deadlock, stagger, Temp split, renderer throttle) |
| [03_fixes-dec-2026.md](03_fixes-dec-2026.md) | Shipped mitigations and file touchpoints |
| [04_temp-reactivation-checklist.md](04_temp-reactivation-checklist.md) | **Future:** safely showing/updating WE text on `Temp` again |
| [05-road-upgrade-placement-delete.md](05-road-upgrade-placement-delete.md) | **Delivered:** picker hardening; road upgrade risks; Temp preview prerequisites |

## One-line summary

**Never enable `WEWaitingRendering` and block `WETextDataDirtyFormulae` in the same tick without guaranteeing formulae still runs** (`WETemplateUpdateSystem` must not exclude waiting entities from the dirty query). **PostRenderer already skipped Temp;** if PreCull/update did not, ghosts accumulated dirty/waiting state that surfaced when `Temp` was removed at tool commit (often perceived at **ModificationEnd**).