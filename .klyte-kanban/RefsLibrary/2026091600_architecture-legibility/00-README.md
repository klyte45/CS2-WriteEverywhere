# Architecture Legibility — audit + remediation spec pack

*Audited: 2026-09-16 · Repo state: mod version `2.0.0.15`, game target `1.6.*`, 3 submodules · Method: full-repo map built from in-repo reading only*

Reference pack for the **architecture legibility audit** of BelzontWE: how easy the project is to navigate (for humans and for agents), what makes it harder than it needs to be, and ready-to-execute specs for fixing the highest-leverage gaps.

This pack is **documentation only** for research/design. Do **not** create Kanban board items from this pack unless explicitly asked. No product code, tests, or repo-root files were changed while writing it.

## Why this pack exists

The codebase is better organized than its size suggests, but the artifacts that *describe* it have drifted badly. The single architecture map in the repo — [2026033023_CodeStructureAnalysis/04_OverallModStructure/01_DirectoryOrganization.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/01_DirectoryOrganization.md) — still describes a folder layout that no longer exists, and its own sibling document's recommendations were implemented without refreshing it. An agent that trusts that map looks in the wrong folder and re-proposes finished work.

## Scope

| In scope | Out of scope |
|----------|--------------|
| Full project map + per-dimension architecture ratings | Writing `AGENTS.md` / `BelzontWE/ARCHITECTURE.md` (spec only) |
| Findability measurements (cross-layer change cost) | Implementing the C#↔TS drift test |
| Spec for repo front door + living architecture map | Fixing the three known channel drifts |
| Spec for the C#↔TS channel contract drift test | Creating `_CIStubs/Managed/` |
| The "add a formula-capable field" layer recipe | Renaming types / fixing typos |
| Test-infra half-state (`GAME_DLLS_AVAILABLE`, `TestBase`, badge) | Restoring CI |
| Commons `AssetPipeline` boundary fix spec | Editing the `Commons` submodule |
| Doc-drift inventory + ready-to-apply correction text | Applying corrections to the March 2026 bundle |
| RefsLibrary root index | Creating Kanban board items via MCP |

## Confirmed decisions

Cleared with the user before this pack was written. Implementation work is **deferred**; these are the settled choices for when it happens.

| Subject | Decision |
|---------|----------|
| Living architecture map location | **`BelzontWE/ARCHITECTURE.md`** — next to the code it describes, *not* in RefsLibrary (RefsLibrary models dated snapshots) |
| March 2026 `CodeStructureAnalysis` bundle | **Annotate as historical and keep** — no deletion, no migration-then-delete |
| Repo front door | Single **`AGENTS.md`**; `README.md` points to it |
| C#↔TS contract enforcement | **Drift test** (parse both sides, assert set equality) — *not* codegen |
| Drift test runtime | **C# NUnit** inside `BelzontWE.Tests` |
| Three known drifts | **Fix** them as part of the future Tier 2 work (not allowlisted permanently) |
| Game-DLL test strategy | **Implement `_CIStubs/Managed/`** so the suite runs without a game install |
| CI restore | **Out of scope** — the Sprint 003 removal stands; fix docs/badges only |
| `TestBase.cs` + stale Actions badge | **Delete** both |
| Naming / layering outliers | **Document in place** — no renames, no folder moves |
| Search-breaking typos | **Skip fixes** — document known aliases instead |
| `WETextDataValue*` wrapper consolidation | Recipe documented now; **consolidation as a follow-up Kanban epic** |
| This phase | **RefsLibrary docs only** — no implementation, no board items |
| Commons `AssetPipeline` | **In scope for a future code fix** in the submodule; spec only here |

## Reading order

1. [01-audit-ratings-and-project-map.md](01-audit-ratings-and-project-map.md) — project map, per-dimension scores, findability evidence
2. [02-tier1-front-door-and-living-map.md](02-tier1-front-door-and-living-map.md) — `AGENTS.md` + `ARCHITECTURE.md` specs, doc-drift inventory
3. [03-tier2-contract-test-spec.md](03-tier2-contract-test-spec.md) — NUnit drift test design + the three known drifts
4. [04-formula-field-recipe.md](04-formula-field-recipe.md) — the 21-file "add a formula-capable field" checklist
5. [05-test-infra-stubs-spec.md](05-test-infra-stubs-spec.md) — `_CIStubs/Managed/`, `TestBase`, badge cleanup
6. [06-tier3-optional-cleanups.md](06-tier3-optional-cleanups.md) — folder READMEs, alias doc, outlier doc, `.editorconfig`
7. [07-commons-assetpipeline-boundary.md](07-commons-assetpipeline-boundary.md) — Commons submodule namespace fix
8. [08-doc-corrections-ready-to-apply.md](08-doc-corrections-ready-to-apply.md) — verbatim correction text for the March bundle + root INDEX

## Headline findings

| # | Finding | Where |
|---|---------|-------|
| 1 | The only architecture map is ~5.5 months stale and structurally wrong (`Templates/` shown as a `Systems/` subfolder) | [01](01-audit-ratings-and-project-map.md), [02](02-tier1-front-door-and-living-map.md) |
| 2 | Three of six March recommendations shipped but are still written as open to-dos | [08](08-doc-corrections-ready-to-apply.md) |
| 3 | ~100 C#↔TS channel names are duplicated string literals with zero verification; 3 live drifts found by hand | [03](03-tier2-contract-test-spec.md) |
| 4 | Adding one formula-capable field touches **21 files across 9 layers** (commit `43538b7`) | [04](04-formula-field-recipe.md) |
| 5 | `GAME_DLLS_AVAILABLE` guards zero test files and `_CIStubs/Managed/` does not exist — the documented game-free test path is fiction | [05](05-test-infra-stubs-spec.md) |
| 6 | No repo-root `README.md` / `AGENTS.md`; architecture knowledge lives only under `.klyte-kanban/` | [02](02-tier1-front-door-and-living-map.md) |
| 7 | `Commons` submodule carries a WE-branded namespace (`BelzontWE.Commons.Utils.AssetPipeline`) in 7 files | [07](07-commons-assetpipeline-boundary.md) |

**Overall rating: 6.5/10** — strong naming conventions, weak contracts, stale map. Per-dimension breakdown in [01](01-audit-ratings-and-project-map.md).

## Success criteria (this research pack)

- [x] Folder exists under `.klyte-kanban/RefsLibrary/2026091600_architecture-legibility/`
- [x] Full project map with measured file/LOC counts per area
- [x] Per-dimension ratings with justification traceable to evidence
- [x] Doc-drift inventory with exact wrong statements identified
- [x] Front door + living map specs written (not applied)
- [x] Channel drift test design with the known drift list
- [x] Formula-field recipe documented as an ordered per-layer checklist
- [x] Test-infra half-state documented with a single chosen resolution
- [x] Tier 3 decisions captured as document-only (no renames, no typo fixes)
- [x] Commons `AssetPipeline` boundary fix specified for the submodule
- [x] Ready-to-apply correction text staged without touching the March bundle
- [x] RefsLibrary root `INDEX.md` created covering all six bundles
- [x] No board items created; no product code touched

## Related packs

- [2026033023_CodeStructureAnalysis/INDEX.md](../2026033023_CodeStructureAnalysis/INDEX.md) — the March 2026 architecture snapshot this pack supersedes for current-state facts (still valid for pipeline deep-dives)
- [2026033023_CodeStructureAnalysis/04_OverallModStructure/02_ImprovementOpportunities.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/02_ImprovementOpportunities.md) — origin of Improvements 1–6, three of which have shipped
- [2026040123_testing-action-plan/INDEX.md](../2026040123_testing-action-plan/INDEX.md) — testing strategy this pack's test-infra section builds on
- [2026091518_pseudo-static-layout/00-README.md](../2026091518_pseudo-static-layout/00-README.md) — design of record for the `psl-layout` epic currently in the active sprint; unaffected by this pack
- [RefsLibrary/INDEX.md](../INDEX.md) — root index of all six packs, created by this pack
