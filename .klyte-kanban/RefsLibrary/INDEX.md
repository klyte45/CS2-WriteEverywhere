# RefsLibrary — index

Research packs, design docs, and reference notes for the Write Everywhere mod. Tasks reference these via relative paths.

Each pack is a **dated snapshot** named `YYYYMMDDHH_descriptive-title/` per the convention in [../README.md](../README.md). Snapshots are not retro-edited as the code evolves, so **always check the Status column before trusting a pack's current-state facts**.

| Status | Meaning |
|--------|---------|
| **Active** | Current working reference |
| **Current intent** | Design not yet built — read as a plan, not a description of the code |
| **Delivered** | Feature shipped; retained as design rationale |
| **Historical** | Accurate when written; superseded for current-state facts |

For the **current** architecture of the mod, prefer `BelzontWE/ARCHITECTURE.md` once it exists (specced in [2026091600_architecture-legibility/02](2026091600_architecture-legibility/02-tier1-front-door-and-living-map.md)). Until then, the most recent verified map is [2026091600_architecture-legibility/01](2026091600_architecture-legibility/01-audit-ratings-and-project-map.md).

---

## Packs

### [2026121000_render-pipeline-temp-desync/](2026121000_render-pipeline-temp-desync/00-README.md) — **Delivered / Active**

*2026-12-10 · 6 files · Index: `00-README.md`*

Text **latency**, **flashing**, **never-appear**, and **`Game.Tools.Temp`** split-brain vs permanent entities. Documents Dec 2026 fixes and a checklist for safely **re-enabling preview rendering on tool ghosts**.

| File | Topic |
|------|--------|
| `01_frame-order-and-phases.md` | Tick order; ModificationEnd vs Rendering/PreCull; picker dirty APIs |
| `02_old-root-causes.md` | Deadlock, font batching, stagger, renderer throttle, Temp split-brain |
| `03_fixes-dec-2026.md` | Shipped code touchpoints and acceptance scenarios |
| `04_temp-reactivation-checklist.md` | Future Temp preview rollout |
| `05-road-upgrade-placement-delete.md` | Picker hardening shipped; road upgrade + delete risks |

Cross-check [03_RenderingPipelineEndToEnd.md](2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md) for generic pipeline; this pack supersedes it for Temp/waiting/dirty-formulae behavior.

---

### [2026091600_architecture-legibility/](2026091600_architecture-legibility/00-README.md) — **Active**

*2026-09-16 · 9 files · Index: `00-README.md`*

Architecture legibility audit and remediation specs. Full project map with measured file/LOC counts, per-dimension ratings (overall 6.5/10), and implementation specs for a repo front door, a living architecture map, a C#↔TS channel drift test, and the formula-capable-field recipe.

| File | Topic |
|------|-------|
| `01-audit-ratings-and-project-map.md` | Project map, ratings, findability evidence |
| `02-tier1-front-door-and-living-map.md` | `AGENTS.md` + `ARCHITECTURE.md` specs, doc-drift inventory |
| `03-tier2-contract-test-spec.md` | NUnit channel drift test design |
| `04-formula-field-recipe.md` | The 21-file "add a formula-capable field" checklist |
| `05-test-infra-stubs-spec.md` | Test operability: `_CIStubs`, `TestBase`, badge |
| `06-tier3-optional-cleanups.md` | Folder READMEs, alias doc, outlier doc, `.editorconfig` |
| `07-commons-assetpipeline-boundary.md` | Commons submodule namespace fix |
| `08-doc-corrections-ready-to-apply.md` | Verbatim correction text for the March 2026 pack |

**Supersedes** `2026033023_CodeStructureAnalysis` for inventory and improvement status.

---

### [2026091518_pseudo-static-layout/](2026091518_pseudo-static-layout/00-README.md) — **Current intent / in implementation**

*2026-09-15 · 11 files · Index: `00-README.md`*

Pseudo Static Layout (PSL): layouts that stop recalculating formulae after one successful evaluation, then re-enter evaluation when a mod or tool unfreezes matching update groups — while continuing to draw every frame.

**Being built now.** The `psl-layout` epic is the current active sprint in [../ActiveSprint/](../ActiveSprint/) — tasks `0126`-`0128` complete, `0129` in progress, `0130`-`0133` pending. Read the pack as the design of record and cross-check against shipped code before relying on any specific detail.

Covers the current formulae pipeline, the multi-group buffer component, `uint` group ids with namespace ownership, freeze/unfreeze lifecycle and inheritance, the `RefreshGroup` / `RefreshGroupByMask` bridge API, and serialization.

---

### [2026042100_GamePropResearch/](2026042100_GamePropResearch/) — **Delivered**

*2026-04-21 · 5 files + `sprint1-init.json` · No index*

GameProp feature design: spawning real game prop entities as WE layout children. Shipped across Sprints ~013-015.

| File | Topic |
|------|-------|
| `01_GamePropFeatureRequirementsAndCriticalPoints.md` | Requirements, critical constraints |
| `02_GamePropDependenciesAndRequestPath.md` | Dependency graph, prefab request path |
| `03_GamePropUIDesign.md` | UI design (searchable prefab dropdown) |
| `04_GamePropVariableInheritance.md` | Variable inheritance rules for spawned children |
| `05_GamePropTaskBreakdown.md` | Task breakdown used to seed the sprint |

Related code: `Systems/WEGamePropSpawnSystem.cs`, `Components/WEChild.cs`, `Components/WESubObject.cs`, `Templates/WEGamePropIndex`.

---

### [2026041222_TextureSwapResearch/](2026041222_TextureSwapResearch/) — **Delivered**

*2026-04-12 · 7 files · No index*

Virtual texturing, atlas memory, and BC7 pipeline research. Shipped across Sprints ~010-014.

| File | Topic |
|------|-------|
| `01_VTArchitectureAndPipeline.md` | Virtual texturing architecture and upload pipeline |
| `02_AtlasMemoryOptimizations.md` | Atlas memory reduction strategies |
| `03_AtlasVTActionPlan.md` | Implementation action plan |
| `04_FontAtlasResearch.md` | Font atlas specifics |
| `05_SprintRoadmap.md` | Sprint sequencing |
| `06_DecisionLog.md` | Decision log — **the most reusable file here** |
| `07_GameBC7ImportPipelineResearch.md` | How the game imports BC7 textures |

Related code: `Utils/WEAtlasVTUtils.cs`, `Font/Sprites/WETextureAtlas.cs`, `Commons/Utils/AssetPipeline/KAtlasBC7Utils.cs`, `Systems/WEVTRequestSystem.cs`.

---

### [2026040123_testing-action-plan/](2026040123_testing-action-plan/INDEX.md) — **Historical**

*2026-04-01 · 14 files · Index: `INDEX.md`*

Testing strategy: per-file testability matrix, sprint attack plan, and 8 epics that drove the test suite from near-zero to ~1,036 NUnit methods.

Coverage reports are anchored at **Sprint 009** and do not reflect Sprints 010-015. For the current coverage picture see [2026091600_architecture-legibility/05](2026091600_architecture-legibility/05-test-infra-stubs-spec.md).

`INDEX.md` references a predecessor pack `2026040101_testing-suite-research/` which **is not present in this repo**.

Note: the `GAME_DLLS_AVAILABLE` / CI-stub strategy described in `03_RisksAndUnknowns.md` and the epic files was **never implemented** — see [2026091600_architecture-legibility/05](2026091600_architecture-legibility/05-test-infra-stubs-spec.md) for why it could not work as designed.

---

### [2026033023_CodeStructureAnalysis/](2026033023_CodeStructureAnalysis/INDEX.md) — **Historical**

*2026-03-30 · 12 files · Index: `INDEX.md`*

Deep analysis of the mod against the decompiled game (**v1.5.6**), at **~120 mod files / ~25K LOC**.

> **Inventory and recommendations are superseded.** `Templates/` is now top-level, file counts have grown, and five of six improvement recommendations have shipped. Corrections staged in [2026091600_architecture-legibility/08](2026091600_architecture-legibility/08-doc-corrections-ready-to-apply.md).

**Still accurate — the pipeline deep-dives:**

| File | Topic |
|------|-------|
| `02_Formulaes/01_ArchitectureAndDataFlow.md` | Formula string format, IL compilation, variable system |
| `02_Formulaes/02_BuiltinFunctionsReference.md` | Built-in function reference + how to add one (class count now 19) |
| `03_FontProcessing/01_ArchitectureAndPipeline.md` | Four-phase font pipeline, atlas packing, mesh output |
| `04_OverallModStructure/03_RenderingPipelineEndToEnd.md` | Template → `Graphics.DrawMesh`, cross-system dependencies |
| `01_ModSystems_vs_GameSystems/01_UpdatePhaseMapping.md` | WE systems mapped to update phases |
| `01_ModSystems_vs_GameSystems/03_JobSchedulingPatterns.md` | Job patterns vs. game patterns |

**Superseded:** `04_OverallModStructure/01_DirectoryOrganization.md` (8 map errors), `04_OverallModStructure/02_ImprovementOpportunities.md` (5 of 6 delivered). The `*_ImprovementAnalysis.md` files remain useful as rationale for choices *not* taken.

---

## Conventions

| Rule | Detail |
|------|--------|
| Folder naming | `YYYYMMDDHH_descriptive-title/` — chronological, referenced from tasks by relative path |
| Index file | `INDEX.md` or `00-README.md` at the pack root. Two older packs predate this and are summarised above instead. |
| Snapshot discipline | Packs are not retro-edited. Supersession is recorded by a newer pack plus a header note in the old one. |
| Living docs | Do **not** belong here. Current-state architecture goes in `BelzontWE/ARCHITECTURE.md`. |
| `_auxFiles/` | Documented in [../README.md](../README.md) for shared auxiliary material (decompiled sources etc.). Not present; cannot be referenced from tasks. |
| Board items | Research packs do **not** imply board work. Create tasks only when explicitly asked. |
