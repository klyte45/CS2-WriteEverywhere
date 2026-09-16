# Tier 1 — repo front door and living architecture map

*Spec written: 2026-09-16 · Status: **not applied** — no repo-root files or `BelzontWE/` docs were created*

Tier 1 is the cheapest and highest-leverage work in this pack: it fixes the misleading-documentation problem that currently costs the most agent time and gives a human a place to start.

## Why this is first

Three facts compound into one problem:

1. A person or agent opening this repo finds no `README.md` at the root.
2. The only architecture map lives at `.klyte-kanban/RefsLibrary/2026033023_CodeStructureAnalysis/04_OverallModStructure/01_DirectoryOrganization.md` — a path nobody guesses.
3. That map is wrong in eight specific ways, including one structural error that sends readers to a folder that does not exist.

Fixing 1 and 2 without fixing 3 would make the wrong map *more* discoverable, which is worse than the status quo. All three must land together.

---

## Deliverable 1 — `AGENTS.md` at repo root

**Decision:** single `AGENTS.md`; `README.md` is a short pointer to it. One source of truth, shared by humans and agents.

The repo already has 10 Cursor rules in `.cursor/rules/`, seven of which are always-applied. They cover **process** thoroughly (Kanban via MCP, i18n never-edit-CSV, backend/frontend research via kcs2m, Harmony IL logging, build workflow) and say **nothing about what the code is**. `AGENTS.md` fills exactly that gap, and must not duplicate the rules.

### Required sections

| Section | Content | Source of truth |
|---------|---------|-----------------|
| What this is | Write Everywhere for Cities: Skylines II — in-world text/image layouts driven by runtime formulae. Mod version, target game version, PDX mod id. | `BelzontWE/BelzontWE.csproj` |
| Repo layout | The four code areas with file/LOC counts and a one-line purpose each | [01-audit-ratings-and-project-map.md](01-audit-ratings-and-project-map.md) |
| Submodules | Three, with remotes and what each provides | `.gitmodules` |
| Build prerequisites | `CSII_TOOLPATH`, `CSII_MANAGEDPATH` (user-level env vars, ~30 game DLL references); `CSII_USERDATAPATH` for frontend dev webpack | `BelzontWE.csproj:14-16`, `_Build/Frontend.targets` |
| How to build | Backend: MSBuild on `BelzontWE.sln` — **agents must ask the user to compile**, per `.cursor/rules/build-workflow.mdc`. Frontend: agents may run `npm run build` in the owning package. | `.cursor/rules/build-workflow.mdc` |
| How to test | NUnit, `BelzontWE.Tests`, ~1,036 methods, requires a local game install today | [05-test-infra-stubs-spec.md](05-test-infra-stubs-spec.md) |
| Where docs live | Pointer table: architecture → `BelzontWE/ARCHITECTURE.md`; research → `.klyte-kanban/RefsLibrary/INDEX.md`; process → `.klyte-kanban/README.md`; product → `BelzontWE/README.md`; rules → `.cursor/rules/` | this pack |
| Naming conventions | The `WE` prefix + the seven suffix conventions, plus the known aliases/typos so search doesn't silently fail | [06-tier3-optional-cleanups.md](06-tier3-optional-cleanups.md) |
| Pointer to the field recipe | "Adding a formula-capable field touches ~21 files — follow the checklist in `ARCHITECTURE.md`" | [04-formula-field-recipe.md](04-formula-field-recipe.md) |

### Constraints

- **Length target: under 120 lines.** A front door that needs skimming is not a front door. Depth belongs in `ARCHITECTURE.md`.
- Do **not** restate the `.cursor/rules/` content. Link to it.
- Every count stated must be checkable, and the doc must carry a "verified as of" date so future drift is visible.
- No PDX/Steam marketing copy — that is `BelzontWE/README.md`'s job.

### `README.md` at root

Ten lines maximum: one-paragraph description, a link to `AGENTS.md` for developers, a link to `BelzontWE/README.md` for players/mod authors, and the license/attribution line if one applies.

---

## Deliverable 2 — `BelzontWE/ARCHITECTURE.md` (living map)

**Decision:** lives at `BelzontWE/ARCHITECTURE.md`, next to the code it describes — deliberately **not** in `RefsLibrary/`.

Rationale: the `YYYYMMDDHH_descriptive-title/` convention mandated by [.klyte-kanban/README.md:34](../../README.md) correctly models RefsLibrary as a set of **dated, immutable research snapshots**. A document that must stay current contradicts that convention. Putting it beside the source also means a code change and its doc update land in the same diff.

### Required sections

1. **Verified-as-of header** — date, mod version, game target. Non-negotiable; this is the field whose absence caused the current drift.
2. **Backend folder map** — the corrected tree from [01-audit-ratings-and-project-map.md](01-audit-ratings-and-project-map.md), with per-folder file counts and one-line responsibilities.
3. **Folder responsibility matrix** — depends-on / depended-by per folder, with a `Templates/` row (absent from the March version) and a corrected `Bridge/` row.
4. **Startup sequence** — the two registration mechanisms (explicit phase graph in `WriteEverywhereCS2Mod.cs:28-89` vs. `IBelzontBasicSystem` self-registration) and how to tell which a system uses.
5. **The C#↔TS boundary** — the `k45::we.{domain}.{member}` convention, the six registration shapes, the `MultiUIValueBinding` `?` / `!` / `->` protocol, and a pointer to the drift test.
6. **Formula-capable field recipe** — the full ordered checklist from [04-formula-field-recipe.md](04-formula-field-recipe.md). This is the section most likely to be read.
7. **Known outliers** — the name/folder mismatches and namespace inconsistencies, documented rather than fixed (per the cleared decision).
8. **Pointers to research bundles** — where to go for depth on rendering, formulae, fonts, VT/atlas, PSL.

### Content that can be reused as-is

These March 2026 documents are still substantially correct and should be **linked, not rewritten**:

| Document | Why it still holds |
|----------|--------------------|
| [02_Formulaes/01_ArchitectureAndDataFlow.md](../2026033023_CodeStructureAnalysis/02_Formulaes/01_ArchitectureAndDataFlow.md) | Formula string format, IL compilation pipeline, variable system — unchanged in substance |
| [02_Formulaes/02_BuiltinFunctionsReference.md](../2026033023_CodeStructureAnalysis/02_Formulaes/02_BuiltinFunctionsReference.md) | Registration mechanism and the "how to add a built-in" steps are accurate; the class count has grown from 14 to 19 |
| [04_OverallModStructure/03_RenderingPipelineEndToEnd.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md) | Template → `Graphics.DrawMesh` flow, cross-system dependency table |
| [03_FontProcessing/01_ArchitectureAndPipeline.md](../2026033023_CodeStructureAnalysis/03_FontProcessing/01_ArchitectureAndPipeline.md) | Four-phase font pipeline, atlas packing, mesh output format |
| [01_ModSystems_vs_GameSystems/01_UpdatePhaseMapping.md](../2026033023_CodeStructureAnalysis/01_ModSystems_vs_GameSystems/01_UpdatePhaseMapping.md) | Phase mapping; verify against the current phase graph before linking |

The pipeline deep-dives aged well. What aged badly was the **inventory** — counts, folder shapes, and open-versus-done status.

---

## Deliverable 3 — doc-drift inventory and corrections

### `01_DirectoryOrganization.md` — eight errors

Current text in the top-level directory map (lines 8-27) versus verified reality:

| # | Current text | Reality | Severity |
|---|--------------|---------|----------|
| 1 | `├── Systems/ [10+ files] ECS systems + Templates subfolder` | `Systems/` has 13 files; **`Templates/` is a top-level folder** with 12 files | **High** — sends readers to a nonexistent path |
| 2 | `├── Bridge/ [7 files] Game API adapters` | Count correct; description inverted. `Bridge/` is the **outbound** reverse-patch API that *other mods* call into. Every class is `static` and `[Obsolete(…, true)]` precisely to discourage hard references. | **High** — actively misleading about dependency direction |
| 3 | `├── BuiltinFn/ [14 files] Formula function registries` | 19 files. Also "registries" overstates it — discovery is an AppDomain-wide reflection scan in `WEFormulaeHelper`; the attributes are metadata only. | Medium |
| 4 | `├── Utils/ [7 files] Reusable helpers` | 15 files | Medium |
| 5 | `├── Controllers/ [15 files] UI binding & system coordination` | 6 root files plus `Base/` (1), `Data/` (4), `Library/` (3) — the subfolders are invisible in this map | Medium |
| 6 | `├── IO/ [11 files]` | 12 files | Low |
| 7 | `├── Components/ [12+ files]` | 13 root files plus `WETextData/` (13) | Low |
| 8 | `├── UI/ [3 items] UI panels + images` | 2 `.cs` files plus `Images/` | Low |

Additional errors below the map:

| Location | Problem |
|----------|---------|
| Folder Responsibility Matrix | Row `**Bridge/** \| Utils/ \| Controllers/` — claims `Controllers/` depends on `Bridge/`. Wrong direction; bridges are consumed by external mods via `Harmony.ReversePatch` (`Commons/Utils/BridgeUtils.cs:160-166`). |
| Folder Responsibility Matrix | **No `Templates/` row at all**, despite it being the largest logical unit in the mod (~1,320 LOC in `WETemplateManager` partials alone). |
| Data Flow diagram | Reflects the pre-promotion layering; `Templates/` does not appear. |

### `INDEX.md` — stale framing

| Statement | Reality |
|-----------|---------|
| "Game version analyzed: Cities: Skylines II v1.5.6" | `BelzontWE.csproj` targets `<GameVersion>1.6.*</GameVersion>` |
| "Code organization is well-structured for ~120 files / ~25K LOC" | 162 mod-own files / 23.4K LOC — file count grew ~35% while LOC stayed flat, consistent with the splitting work done in Sprints 001-015 |
| "Analysis date: 2026-03-30" | Accurate, and the reason for everything above. The document is a valid snapshot; it is only misleading because nothing labels it as one. |

### `02_ImprovementOpportunities.md` — three shipped recommendations still open

| # | Recommendation | Status | Evidence |
|---|----------------|--------|----------|
| 1 | Promote `Templates/` to top-level | **Done** | `BelzontWE/Templates/` exists with 12 files |
| 2 | Consolidate value wrapper types | Open | 8 near-identical `WETextDataValue*` structs remain; see [04](04-formula-field-recipe.md) |
| 3 | BuiltinFn registration pattern | **Done (additive)** | `WEBuiltinAttributes.cs` provides `[WEBuiltinFunction]` / `[WEFormula]`; discovery unchanged |
| 4 | Sub-organize `Controllers/` | **Done** | `Controllers/Base/`, `Data/`, `Library/` exist |
| 5 | Centralize magic constants | **Done** | `Utils/WEConstants.cs` exists, with `WEConstantsTests.cs` |
| 6 | Explicit system dependency documentation | **Done** | Dependency graph comment at `WriteEverywhereCS2Mod.cs:30-72` |

Five of six have shipped. Only Improvement 2 remains genuinely open. Leaving all six phrased as open recommendations is the second agent trap in this bundle.

**Correction text for all of the above is staged verbatim in [08-doc-corrections-ready-to-apply.md](08-doc-corrections-ready-to-apply.md).** Per the cleared decision, the March bundle is annotated as historical and **kept** — not rewritten and not deleted.

---

## Deliverable 4 — `RefsLibrary/INDEX.md`

**Applied in this pack** (it is pure RefsLibrary documentation and carries no risk): a root index listing all six bundles with topic, date, and status.

Before this pack, RefsLibrary had no root index and only 3 of 5 bundles had one of their own. A reader landing in the folder saw six sibling directories with timestamp prefixes and no way to tell which described current intent versus finished history.

The status column is the load-bearing part:

| Status | Meaning |
|--------|---------|
| Historical | Accurate when written; superseded for current-state facts |
| Current intent | Design not yet built — read as a plan, not as a description of the code |
| Delivered | Feature shipped; kept as design rationale |
| Active | Current working reference |

---

## Acceptance criteria

- [ ] `AGENTS.md` exists at repo root, under 120 lines, with a verified-as-of date
- [ ] Root `README.md` exists and points to `AGENTS.md` and `BelzontWE/README.md`
- [ ] `BelzontWE/ARCHITECTURE.md` exists with all 8 required sections and a verified-as-of header
- [ ] The corrected folder map lists `Templates/` as top-level and describes `Bridge/` as outbound
- [ ] `ARCHITECTURE.md` contains the formula-field recipe from [04](04-formula-field-recipe.md)
- [ ] `2026033023_CodeStructureAnalysis/INDEX.md` carries a historical header
- [ ] `02_ImprovementOpportunities.md` marks Improvements 1, 3, 4, 5, 6 as delivered
- [x] `RefsLibrary/INDEX.md` exists and covers all six bundles with status
- [ ] No claim in either new doc contradicts a measurement in [01](01-audit-ratings-and-project-map.md)

## Effort estimate

| Deliverable | Effort |
|-------------|--------|
| `AGENTS.md` + root `README.md` | 1-2 h |
| `BelzontWE/ARCHITECTURE.md` | 3-4 h (mostly assembling verified content already in this pack) |
| March bundle annotations | 30 min (text is pre-written in [08](08-doc-corrections-ready-to-apply.md)) |
| `RefsLibrary/INDEX.md` | Done |
