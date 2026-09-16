# Audit ratings and project map

*Measured: 2026-09-16 · All counts produced by scanning the working tree (excluding `node_modules/`, `obj/`, `bin/`, `dist/`)*

Baseline facts for the rest of this pack. Every rating below is traceable to a measurement or a cited file in this document.

---

## 1. Project map

### Size by area

| Area | Files | LOC | Notes |
|------|------:|----:|-------|
| `BelzontWE/` (mod-own C#) | 162 | 23,401 | Excludes the `Commons/` submodule |
| `BelzontWE/Commons/` (submodule) | 57 | 5,441 | `CS2-BelzontCommons` |
| `BelzontWE.Tests/` | 74 | 10,459 | ~1,036 NUnit test methods |
| `_Frontends/` TS/TSX (hand-written) | 61 | 7,159 | Excludes `types/` and `*.d.ts` |
| `_Frontends/` vanilla type stubs | ~22 | ~10,000 | `bindings.d.ts` etc., **duplicated across two packages** |
| Markdown | 203 | — | 126 Kanban tasks, ~50 RefsLibrary files, ~8 project docs |
| SCSS | 19 | ~1,100 | |

Total hand-written code: **~46,500 LOC** across 354 source files. This is a mid-size project: past the point where one person reliably holds it all in their head, well short of needing formal module boundaries.

### Submodules

| Path | Remote |
|------|--------|
| `BelzontWE/Commons` | `https://github.com/klyte45/CS2-BelzontCommons.git` |
| `_Build` | `https://github.com/klyte45/CS2-BuildFiles` |
| `_Frontends/UI/_shared/vuio-commons` | `https://github.com/klyte45/CS2-VuioCommons.git` |

### Backend folder layout (current, verified)

```
BelzontWE/
├── WriteEverywhereCS2Mod.cs   Mod entry (IMod); explicit system phase graph at lines 28-89
├── WEModData.cs               Settings / keybindings
├── Bridge/          [7]   Outbound reverse-patch API consumed by OTHER mods
├── BuiltinFn/       [19]  Formulae built-in static function library
├── Commons/         [57]  Submodule (Belzont.* shared framework)
├── Components/      [13]  ECS components
│   └── WETextData/  [13]  The WETextData* component family (~1,272 LOC)
├── Controllers/     [6]   UI binding layer
│   ├── Base/        [1]
│   ├── Data/        [4]   Per-component inspector binders
│   └── Library/     [3]   Font / atlas / mesh library UI
├── Enum/            [3]
├── Font/            [1 + 26 in 3 subfolders]
│   ├── FileReader/  [7]   stb_truetype C# port (STBSharp lineage)
│   ├── Sprites/     [9]   WE texture atlases + VT upload
│   └── System/      [10]  Runtime glyph cache / atlas / layout jobs
├── IO/              [12]  XML DTOs + formulae picker descriptors
├── Mesh/            [4]   Render-information interfaces + custom mesh library
├── Overrides/       [3]   Harmony patches
├── Systems/         [13]  ECS systems (culling, rendering, spawn, cleanup)
├── Templates/       [12]  Template lifecycle (top-level since ~Sprint 001)
├── Tools/           [2]   World picker tool
├── UI/              [2]   C# panel + editor tool registration
├── Utils/           [15]  Formulae compiler, atlas utils, XML extensions
└── i18n/            [4]   i18n.csv (572 lines, en-US + pt-BR), xlsm, keyGroups.json
```

### Frontend layout (current, verified)

```
_Frontends/UI/
├── images/                        cheatsheet.png (MSBuild-copied, not webpack)
├── k45-we-vuio/                   The mod UI package
│   ├── src/index.tsx              ModRegistrar entry; 6 vanilla module hooks
│   ├── src/mainUI/        [5]     Main panel tabs
│   ├── src/toolOptions/   [10]    World picker tool UI + formulae editor
│   ├── src/services/      [10]    C# bridge facades
│   ├── src/common/        [1]     FormulaeEditRow
│   ├── src/utils/         [3]
│   ├── src/style/         [10]    SCSS
│   ├── src/images/        [18]    Bundled SVG icons
│   └── types/             [11]    Hand-maintained vanilla stubs (~5k lines)
└── _shared/vuio-commons/          Submodule, consumed via npm `file:` at v0.0.0
    ├── src/components/    [19]    Shared dialogs/widgets (+ whatsNew/)
    ├── src/utils/         [8]
    ├── src/types/         [11]    Duplicate of the stubs above
    └── src/MultiUIValueBinding.tsx  TS half of the two-way binding protocol
```

### Startup sequence

```mermaid
flowchart TD
  OnLoad["BasicIMod.OnLoad"] --> Settings["CreateSettingsFile / WEModData"]
  Settings --> Harmony["Redirector.PatchAll (Overrides/)"]
  Harmony --> World["DoOnCreateWorld: explicit phase graph"]
  World --> Auto["RegisterBelzontSystems: IBelzontBasicSystem self-registration"]
  Auto --> UIMod["DoOnLoad: AddUIModule('k45-we-vuio')"]
  UIMod --> Bind["SelfRegiterUIEvents: bind k45::we.* channels"]
  Bind --> Ctrl["IBelzontBindable controllers"]
```

Two registration mechanisms coexist: an **explicit** phase graph in [WriteEverywhereCS2Mod.cs](../../../BelzontWE/WriteEverywhereCS2Mod.cs) lines 28-89 (which doubles as the only in-code architecture documentation), and **self-registration** via `IBelzontBasicSystem.RegisterSystem()`. Knowing which mechanism a given system uses requires opening the system.

### Largest files

| File | Lines | What it is |
|------|------:|------------|
| `Font/FileReader/FontInfo.cs` | 1,593 | stb_truetype table parsing + glyph API |
| `Font/FileReader/Common.cs` | 1,208 | stb_truetype shared algorithms |
| `IO/WETextDataXml.cs` | 913 | Entire XML schema for every WE node field |
| `Systems/WEPreCullingSystem.cs` | 819 | Culling, instancing, variable inheritance |
| `Font/Sprites/WETextureAtlas.cs` | 810 | Dynamic atlas + VT layer upload |
| `Utils/WEFormulaeHelper.cs` | 769 | Formula parser + IL codegen + caches |
| `Font/Sprites/WEAtlasesLibrary.cs` | 766 | Atlas library ECS system |
| `Commons/Utils/ReflectionUtils.cs` | 658 | Reflection helpers |
| `Controllers/WEModulesSystem.cs` | 648 | Module option field types + binders |
| `Tools/WEWorldPickerTool.cs` | 642 | In-world editing tool |

`WETemplateManager` is a `partial` type split across 7 files totalling ~1,320 lines — the largest single logical unit.

On the frontend, the two `bindings.d.ts` stubs (3,310 and 3,852 lines) dominate; the largest hand-written file is `PrefabTemplatesReplacementsTab.tsx` at 503 lines.

---

## 2. Ratings

| Dimension | Score | One-line justification |
|-----------|:-----:|------------------------|
| Findability / navigation | **7/10** | Naming conventions carry it; folders and namespaces add no signal |
| Naming consistency | **8/10** | Strong prefix/suffix discipline; a few search-breaking typos |
| Layering discipline | **6/10** | Clear intent, eroded boundaries, one 1,320-line partial god-object |
| C#↔TS contract | **4/10** | ~100 duplicated string literals, zero verification, 3 live drifts |
| Test suite — quality | **7.5/10** | ~1,036 tests, excellent on pure logic |
| Test suite — operability | **3/10** | No CI; documented game-free path does not exist |
| Documentation | **5/10** | High volume, wrong content, hidden location |
| Build / git hygiene | **8/10** | Zero committed artifacts, submodules, env-driven toolchain |
| **Overall** | **6.5/10** | Strong conventions, weak contracts, stale map |

---

## 3. Findability — the evidence

### What works

**Naming is the navigation system.** The `WE` prefix plus consistent suffixes makes grep genuinely reliable:

| Suffix | Meaning | Example |
|--------|---------|---------|
| `*System` | ECS update type | `WEPreCullingSystem` |
| `*Controller` | UI binding layer | `WELayoutController` |
| `*Bridge` | Outbound API for other mods | `ImageManagementBridge` |
| `*Xml` | XML DTO | `WETextDataXml` |
| `*Fn` | Formulae built-in class | `WERoadFn` |
| `*Desc` | Formulae picker descriptor | `WEStaticMethodDesc` |
| `*Utils` / `*Utility` | Static helpers | `WEChecksumUtils` |

**Tests mirror production 1:1.** `BelzontWE/Font/Sprites/` ↔ `BelzontWE.Tests/Font/Sprites/`. This is rarer than it should be and makes "where is this tested" a zero-thought question.

**Feature-based folders.** `Font/`, `Templates/`, `BuiltinFn/` group by capability rather than by technical layer, which matches how changes actually arrive.

### What doesn't

**Namespaces carry no navigational signal.** Almost everything is flat `BelzontWE`, with inconsistent exceptions:

| Location | Namespace | Problem |
|----------|-----------|---------|
| Most folders | `BelzontWE` | Folder path is not reflected in namespace |
| `Bridge/`, `UI/` | `BelzontWE.Bridge`, `BelzontWE.UI` | Correct, but the minority pattern |
| `Controllers/DebugController.cs` | `BelzontWE.Controllers` | Only controller with a sub-namespace |
| `Utils/` (5 of 15 files) | `BelzontWE.Utils` | Same folder, two namespaces |
| `IO/ObjFileHandler.cs` | `BelzontWE.IO` | Only `IO/` file with a sub-namespace |
| `Mesh/PrimitiveRenderInformation.cs` | `BelzontWE.Font.Utility` | File in `Mesh/`, namespace claims `Font` |

**A type's name does not predict its folder.** Four live counter-examples:

| Type | Suffix implies | Actually lives in |
|------|----------------|-------------------|
| `WEModulesSystem` | `Systems/` | `Controllers/` (it is a `BindableSystemBase`) |
| `WECustomMeshLibrary` | `Mesh/` — correct, but it is a `GameSystemBase` | `Mesh/` |
| `WETemplateUpdateSystem` | `Systems/` | `Templates/` |
| `PdxAssetUploadHandleOverrides` | a file of that name | `Overrides/AssetUploadOverrides.cs` |

**Typos silently defeat correct-spelling search.** Searching `WEUtilitiesFn`, `Alignment`, or `Appearance` returns nothing for:

- `BuiltinFn/WEUtitlitiesFn.cs` (transposed `tl`)
- `WEPlacementAligmentUtility` — note the sibling type `WEPlacementAlignment` *is* spelled correctly, so the same concept has two spellings
- `_Frontends/.../WETextAppearenceSettings.tsx`

### Measured: cross-layer change cost

The dominant findability cost is not locating *one* thing — it is locating *everything one change needs*.

Commit `43538b7`, "Added formula support to Array Instancing's Count and Gap Meters properties", is a representative single-field feature. It touched **21 files across 9 layers**:

| Layer | Files |
|-------|-------|
| Component / value wrapper | `WETextDataTransform.cs`, `WETextDataValueInt3.cs` |
| Formulae engine | `WEFormulaeHelper.cs` |
| Built-in functions | `WEVariablesFn.cs`, `WEVectorsFn.cs`, `WEUtitlitiesFn.cs` |
| XML serialization | `WETextDataXml.cs`, `WEXmlExtensions.cs` |
| Controllers | `WETextDataTransformController.cs`, `WEFormulaeController.cs` |
| ECS systems | `WEPreCullingSystem.cs`, `WEGamePropSpawnSystem.cs` |
| Templates | `WETemplateManager.EntityProcessing.cs` |
| Tool | `WEWorldPickerTool.cs` |
| Frontend | `WorldPickerService.tsx`, `WEFormulaeEditor.tsx`, `WEInstancingView.tsx`, `WETextValueSettings.tsx` |
| Tests | `WETextDataTransformTests.cs` |
| Build | `BelzontWE.csproj`, `Commons` submodule bump |

Nothing in the repo documents this sequence. Recovering it requires reading a git commit. That is the single highest-value thing to write down — see [04-formula-field-recipe.md](04-formula-field-recipe.md).

For comparison, the median non-kanban commit in the last 80 touches **3-5 files**. The 21-file case is specifically the "new formula-capable field" shape, which is the mod's most common feature type.

---

## 4. The C#↔TS seam (lowest-scoring dimension)

Channel names are duplicated as string literals on both sides of the Cohtml boundary with nothing verifying them. C# registers relative addresses that `BasicIMod` prefixes with `k45::we.`; TS hardcodes the full string.

```
C#:  private const string PREFIX = "layouts.";
     callBinder($"{PREFIX}listCityTemplates", ListCityTemplates);
        ↓  BasicIMod prefixes "k45::we."
TS:  engine.call("k45::we.layouts.listCityTemplates")
```

**Six distinct registration shapes exist on the C# side**, which is why a naive audit misses channels:

| Shape | Where | Example |
|-------|-------|---------|
| `callBinder($"{PREFIX}x", …)` | `Controllers/`, `Library/`, `FileController` | `WELayoutController.cs:31` |
| `CallBinder($"{PREFIX}x", …)` | `Controllers/Data/` (property from Commons `DataBaseController`) | `WETextDataMeshController.cs:85` |
| `eventCaller($"{PREFIX}x", …)` | `DebugController` — parameter of `SetupCallBinder` is *named* `eventCaller` | `DebugController.cs:30` |
| `new(default, $"{PREFIX}{nameof(X)}", …)` | `MultiUIValueBinding` — expands to three channels `X?`, `X!`, `X->` | `WETextDataMaterialController.cs:89` |
| `eventCaller($"{PREFIX}x!", new object[0])` | Push events | `WEModulesSystem.cs:345` |
| `m_eventCaller?.Invoke($"{PREFIX}x!", …)` | Push events | `WEWorldPickerController.cs:403` |

The `MultiUIValueBinding` shape dominates by volume: `WETextDataMaterialController` alone declares ~60 bindings, mostly the mechanical triple `{Field}FormulaeStr` / `{Field}FormulaeCompileResult` / `{Field}FormulaeCompileResultErrorArgs`.

### Live drifts found by hand-diffing

| # | Channel | Status | Severity |
|---|---------|--------|----------|
| 1 | `formulae.getFormulaHealth` | Bound at `WEFormulaeController.cs:33`; **no TS caller anywhere** | Dead surface. Notably, "unified formula health reporting" is recommendation 8 in the March bundle — the backend shipped, the frontend never consumed it. |
| 2 | `dataMaterial.isDecalMesh` | Bound at `WETextDataMaterialController.cs:199`; called from `WorldPickerService.tsx:379` | Works at runtime; **misfiled** — lives in the wrong TS service, so a developer searching a `dataMaterial` service finds nothing |
| 3 | `dataMesh.getGamePropEntries` | Bound at `WETextDataMeshController.cs:85`; called from `WorldPickerService.tsx:385` | Same as above |
| 4 | `customMesh.listModMeshes` | Commented out at `WECustomMeshLibraryController.cs:21`; no TS caller | Consistent, but dormant surface with no note explaining why |

None of these produce a compile error, a warning, or a test failure. Drift 1 is a genuine orphan; 2 and 3 are organizational rather than functional, but they are exactly the kind of thing that makes the codebase feel arbitrary to a newcomer.

Design for catching these automatically: [03-tier2-contract-test-spec.md](03-tier2-contract-test-spec.md).

---

## 5. Test suite

| Metric | Value |
|--------|-------|
| Framework | NUnit 3 + NSubstitute 5.1 + coverlet |
| Test files | 74 (71 `*Tests.cs` + 3 infra) |
| Test methods | ~1,036 `[Test]` / `[TestCase]` |
| Ignored | 43 (mostly "requires game runtime") |
| CI | **None** — removed in Sprint 003 (task TI-78) |

### Coverage by area

| Production area | Files | Test files | Assessment |
|-----------------|------:|-----------:|------------|
| `Font/` (+ subfolders) | 27 | 22 | Strong |
| `IO/` | 12 | 10 | Strong |
| `Utils/` | 15 | 10 | Strong |
| `Components/` (+ `WETextData/`) | 26 | 12 | Good |
| `Enum/` | 3 | 1 | Adequate |
| `BuiltinFn/` | 19 | 8 | Partial |
| `Systems/` | 13 | 4 | Weak |
| `Controllers/` | 14 | 2 | Weak |
| `Templates/` | 12 | 1 | Weak |
| `Bridge/` | 7 | **0** | None |
| `Mesh/` | 4 | **0** | None |
| `Overrides/` | 3 | **0** | None |
| `Tools/` | 2 | **0** | None |
| `UI/` (C#) | 2 | **0** | None |

The distribution is rational: pure-logic code is well covered, game-coupled code is not. The untested folders are the ones that need a live `World` or Harmony to exercise.

### The operability problem

The suite is high quality but can only run on a machine with Cities: Skylines II installed, and nothing runs it automatically.

| Artifact | Documented intent | Reality |
|----------|-------------------|---------|
| `GAME_DLLS_AVAILABLE` | Guard Unity-dependent tests so CI can compile | Defined at `BelzontWE.Tests.csproj:16`; **guards zero test files** |
| `_CIStubs/Managed/` | "Intentionally empty" stub folder ([README:49](../../../BelzontWE.Tests/README.md)) | **Folder does not exist** |
| `TestBase.cs` | "Shared NUnit base class (SetUp / TearDown)" | Exists; **no class inherits it** |
| GitHub Actions badge | Links to `tests.yml` | Workflow removed; badge is stale |
| `[Category("GameDlls")]` | Filterable category per README | Not applied anywhere |

Resolution chosen: implement the stubs. See [05-test-infra-stubs-spec.md](05-test-infra-stubs-spec.md).

---

## 6. Documentation

203 markdown files, well organized **for process**, poorly organized **for understanding the mod**.

| What exists | Where | Quality |
|-------------|-------|---------|
| Kanban process spec | `.klyte-kanban/README.md` | Excellent — naming, status machine, ID registry |
| Agent workflow rules | `.cursor/rules/*.mdc` (10 files, 7 always-applied) | Good — but all process, no architecture |
| Architecture research | `.klyte-kanban/RefsLibrary/` (5 bundles, ~50 files) | Good depth; **stale current-state facts** |
| Product/user docs | `BelzontWE/README.md` | Partial; says "more documentation will be added" |
| Test docs | `BelzontWE.Tests/README.md` | Good structure; describes unimplemented mechanisms |
| Build docs | `_Build/README.MD` | Adequate (submodule) |
| Shared framework | `BelzontWE/Commons/README.md` | Good — includes the `::` i18n key table |

| What's missing | Impact |
|----------------|--------|
| Repo-root `README.md` | No orientation for a human opening the repo |
| Repo-root `AGENTS.md` | Agents get 10 process rules and zero architecture context |
| `CONTRIBUTING.md` | Build prerequisites are discoverable only by reading `.csproj` imports |
| Any living architecture doc | The only map is a dated research snapshot |
| Folder-level docs | Zero `README.md` in any production code folder |
| `k45-we-vuio` README | The mod's entire UI package is undocumented in-repo |

### Measured doc drift

The only architecture map, [01_DirectoryOrganization.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/01_DirectoryOrganization.md), is wrong in eight specific ways. Full inventory with correction text in [02-tier1-front-door-and-living-map.md](02-tier1-front-door-and-living-map.md); the structural one matters most:

> `├── Systems/ [10+ files] ECS systems + Templates subfolder`

`Templates/` has been a **top-level folder** since roughly Sprint 001. It was promoted because the *sibling* document recommended exactly that ([02_ImprovementOpportunities.md:36](../2026033023_CodeStructureAnalysis/04_OverallModStructure/02_ImprovementOpportunities.md)). Three of that file's six recommendations have shipped, and all six are still written as open to-dos.

This creates a specific agent failure mode: read the map, look in `Systems/Templates/`, find nothing; read the recommendations, propose promoting `Templates/`, which was done five months ago.

Bundle-level indexing is also uneven: `2026041222_TextureSwapResearch/` and `2026042100_GamePropResearch/` have no `INDEX.md`, and RefsLibrary itself had no root index before this pack.

---

## 7. Build and hygiene

| Aspect | Finding |
|--------|---------|
| Solution | 3 projects: `BelzontWE`, `_Frontends`, `BelzontWE.Tests` (Debug/Release, Any CPU) |
| Game references | ~30 `<Reference>` via `$(CSII_MANAGEDPATH)` — env var, not NuGet, not absolute paths |
| Toolchain | Imports `$(CSII_TOOLPATH)\Mod.props` / `Mod.targets` + `_Build/belzont_public.targets` |
| Frontend build | MSBuild-orchestrated: `npm i` → `npm run build:webpack` → copy `dist/` into mod output |
| Committed artifacts | **Zero** `.dll` / `.pdb` / `obj/` / `bin/` / `dist/` / `node_modules/` tracked |
| Tracked binaries | 17, all legitimate (thumbnail, TTF, screenshots, UI PNGs, `i18n.xlsm`) |
| Version | `<Version>2.0.0.15</Version>`; Debug auto-timestamps; changelog feeds PDX publish XML |
| Style enforcement | **None** — no `.editorconfig`, `Directory.Build.props`, analyzer ruleset, ESLint, or Prettier |

Git hygiene is genuinely good. The gaps are the absence of style enforcement and the env-var prerequisites being undocumented outside the `.csproj`.

---

## 8. Where the ratings come from

| Rating | Driven by |
|--------|-----------|
| Findability 7 | Consistent naming + 1:1 test mirroring (up); flat namespaces, 4 name/folder mismatches, 3 typos, 21-file change spread (down) |
| Naming 8 | 7 reliable suffix conventions (up); 3 typos, `WEPlacementAligment` vs `WEPlacementAlignment` (down) |
| Layering 6 | Documented intent + partial-class splitting (up); `WEWorldPickerController` mutating entities, `*System` in `Controllers/`, 1,320-line partial manager (down) |
| Contract 4 | Works reliably in practice (up); ~100 unverified literals, 6 registration shapes, 3 live drifts, no shared contract (down) |
| Tests 7.5 / 3 | 1,036 methods, rational coverage distribution (up); 5 untested folders, no CI, fictional game-free path (down) |
| Documentation 5 | 203 files, excellent process spec, deep research bundles (up); no front door, wrong architecture map, 6 missing doc types (down) |
| Build 8 | Clean tree, submodules, working frontend orchestration (up); no style config, undocumented env prerequisites (down) |
