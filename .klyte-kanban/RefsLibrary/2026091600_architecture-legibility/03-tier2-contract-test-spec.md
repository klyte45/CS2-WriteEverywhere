# Tier 2 — C#↔TS channel contract drift test

*Spec written: 2026-09-16 · Status: **not implemented** — design only*

The lowest-scoring dimension in the audit (4/10). ~100 channel names are duplicated as string literals across the Cohtml boundary with nothing verifying them. This spec describes a test that catches divergence at build time.

**Decisions already cleared:** drift **test** (not codegen); **C# NUnit** inside `BelzontWE.Tests`; the known drifts get **fixed**, not permanently allowlisted.

## Why a test and not codegen

Codegen (emitting a TS constants file from the C# binders) is strictly stronger — names could not diverge at all. It was considered and set aside because:

- It changes the authoring flow for every future channel, and the frontend currently reads naturally with inline literals.
- It requires a build-order dependency from `_Frontends` onto a C# generator, complicating the existing MSBuild → npm orchestration in `_Build/Frontend.targets`.
- The drift test delivers most of the value at a fraction of the disruption: it catches exactly the failures observed in this audit.

Codegen remains a reasonable later evolution if the channel count keeps growing.

---

## How the contract works today

C# registers **relative** addresses; `BasicIMod` prefixes them. TS hardcodes the **full** string.

```
C#:  private const string PREFIX = "layouts.";
     callBinder($"{PREFIX}listCityTemplates", ListCityTemplates);
                    │
                    └─ BasicIMod.SelfRegiterUIEvents prefixes "{EuisModderIdentifier}::{EuisModAcronym}."
                       = "k45::we."   (Acronym "WE" lowercased)
TS:  engine.call("k45::we.layouts.listCityTemplates")
```

Binding registration lives at `Commons/Utils/BasicIMod.cs:407-413`. The acronym comes from `EuisModAcronym => Acronym.ToLower()`.

### The six C# registration shapes

A naive single-regex audit misses whole controllers. All six must be parsed:

| # | Shape | Where | Example |
|---|-------|-------|---------|
| 1 | `callBinder($"{PREFIX}x", …)` | `Controllers/`, `Controllers/Library/`, `FileController` | `WELayoutController.cs:31` |
| 2 | `CallBinder($"{PREFIX}x", …)` | `Controllers/Data/` — capitalized **property** inherited from Commons `DataBaseController` | `WETextDataMeshController.cs:85` |
| 3 | `eventCaller($"{PREFIX}x", …)` | `DebugController` — the `SetupCallBinder` **parameter is named `eventCaller`** | `DebugController.cs:30-35` |
| 4 | `new(default, $"{PREFIX}{nameof(X)}", …)` | `MultiUIValueBinding` — **expands to three channels** | `WETextDataMaterialController.cs:89` |
| 5 | `eventCaller($"{PREFIX}x!", new object[0])` | Push event | `WEModulesSystem.cs:345` |
| 6 | `m_eventCaller?.Invoke($"{PREFIX}x!", …)` | Push event | `WEWorldPickerController.cs:403` |

Shape 3 is the reason `DebugController` is easy to miss — its binder parameter has the wrong name. Shape 2 is the reason the `Data/` controllers (which hold the two misfiled channels) are easy to miss.

There is also a **seventh, different mechanism** that must be handled separately:

| Shape | Where | Produces |
|-------|-------|----------|
| `new TriggerBinding<int>("k45::we.main", "setTabActive", …)` | `Systems/WEMainUISystem.cs:19` | `k45::we.main.setTabActive` — a Colossal `UISystemBase` binding, already fully qualified, not routed through `BasicIMod` |

### `MultiUIValueBinding` expansion rule

One C# declaration produces **three** wire channels (`Commons/UI/MultiUIValueBinding.cs:31-32`):

| Suffix | Direction | Registered when |
|--------|-----------|-----------------|
| `?` | UI reads current value | always |
| `!` | UI writes new value | only if `isReadOnlyForUI == false` |
| `->` | C# pushes update to UI | always |

So `CurrentTree = new(default, $"{PREFIX}{nameof(CurrentTree)}", …)` yields `k45::we.wpicker.CurrentTree?`, `…!`, and `…->`.

`IsMoveableGeometry` is declared `isReadOnlyForUI: true` (`WEWorldPickerController.cs:262`) and therefore has **no `!` channel**. The TS side marks it `MultiUIValueReadOnlyBinding`. This asymmetry is intentional and the test must model it rather than allowlist it.

This shape dominates by volume — `WETextDataMaterialController` alone declares ~60 bindings, mostly the mechanical triple `{Field}FormulaeStr` / `{Field}FormulaeCompileResult` / `{Field}FormulaeCompileResultErrorArgs`.

### The TS side

| # | Shape | Where | Example |
|---|-------|-------|---------|
| 1 | `engine.call("k45::we.…")` | `src/services/*.tsx` | `LayoutsService.tsx:22` |
| 2 | `engine.on/off("k45::we.…!")` | `src/toolOptions/*.tsx` | `WETextHierarchyView.tsx:278-279` |
| 3 | `engine.trigger("k45::we.…")` | `src/mainUI/WEMainUI.tsx:42` | |
| 4 | `_prefix: "k45::we.wpicker"` + `Name: MultiUIValueBinding<T>` entries | `WorldPickerService.tsx:45-61` | Expanded by `InitializeBindings` at line 40 as `prefix + "." + key` |

Shape 4 is a declarative object literal, not a call — the binding names are **object keys**, joined to `_prefix` at runtime. The parser must read the keys of each `_prefix`-bearing object. There are four such objects in `WorldPickerService.tsx`: `wpicker`, `dataMain`, `dataTransform`, and the material/mesh ones.

---

## Test design

### Placement

`BelzontWE.Tests/Contracts/UiChannelContractTests.cs`, namespace `BelzontWE.Tests.Contracts` (matching the folder convention in `BelzontWE.Tests/README.md`).

This is a **source-text analysis** test, not a reflection test. It must not require a game install or a loaded `World`, so it runs even when `GAME_DLLS_AVAILABLE` is undefined — making it the first test in the suite that is genuinely CI-safe.

### Locating the repo

Test binaries run from `BelzontWE.Tests/bin/<Config>/net48/`. Walk up from `TestContext.CurrentContext.TestDirectory` until a directory containing `BelzontWE.sln` is found; fail with a clear message if not found. Do not hardcode relative hop counts — they break when the target framework or output path changes.

### Scan scope

| Side | Include | Exclude |
|------|---------|---------|
| C# | Files under `BelzontWE/` containing `SetupCallBinder` or `DoInitValueBindings`, plus `BelzontWE/Commons/Systems/BaseFileController.cs`, plus `Systems/WEMainUISystem.cs` | `obj/`, `bin/`; everything in `BuiltinFn/` |
| TS | `_Frontends/UI/k45-we-vuio/src/**/*.{ts,tsx}` | `node_modules/`, `dist/`, `types/`, `_shared/` |

**Two scoping traps:**

1. **`BuiltinFn/WEParameterFn.cs` declares `private const string PREFIX = "!!r"`** — a *formula variable* prefix, unrelated to UI channels. A blanket `PREFIX = "…"` scan picks it up and produces garbage. Scoping by `SetupCallBinder` / `DoInitValueBindings` presence excludes it cleanly.
2. **Commons must be partially included.** `BaseFileController` (`PREFIX = "file."`) binds `listFiles`, while the mod's own `FileController` binds the other four `file.*` channels. Omitting Commons produces a false "TS calls unbound channel" for `k45::we.file.listFiles`.

### Excluded by design: parameterized commons channels

`_Frontends/UI/_shared/vuio-commons/` builds channel names from runtime arguments and cannot be resolved statically:

| File | Pattern | Why excluded |
|------|---------|--------------|
| `src/services/BaseFileService.tsx:8` | `` `${baseCallPrefix}.file.listFiles` `` | Prefix is a function parameter; targets whichever mod calls it |
| `src/components/whatsNew/whatsNewService.ts:16` | `` `k45::${normalizeAcronym(acronym)}.whatsNew` `` | Acronym-parameterized; **no C# counterpart exists in this repo**, so the whatsNew feature is currently unwired in WE |

Excluding `_shared/` is correct rather than a compromise: those files are a shared library that deliberately does not know which mod it serves. Record the exclusion in the test's XML doc comment so the reason survives.

### Normalization

Build two `HashSet<string>` of fully-qualified channel names and compare.

| Step | Rule |
|------|------|
| 1 | Per C# file, capture `private const string PREFIX = "<p>"` |
| 2 | For shapes 1-3, 5, 6: channel = `"k45::we." + p + <captured name>` (names in shapes 5-6 already carry their trailing `!`) |
| 3 | For shape 4: emit `"k45::we." + p + <Name> + "?"`, `+ "->"`, and `+ "!"` unless `isReadOnlyForUI: true` appears in the declaration |
| 4 | For shape 7: channel = `"<group>." + "<name>"` from the `TriggerBinding` arguments |
| 5 | TS shapes 1-3: take the literal verbatim |
| 6 | TS shape 4: for each object with `_prefix`, emit `<_prefix> + "." + <key>` for every non-`_`-prefixed key, expanded with `?` / `->` / `!` (omit `!` for `MultiUIValueReadOnlyBinding`) |

Compare case-sensitively. Channel names mix camelCase methods (`listCityTemplates`) with PascalCase binding properties (`CurrentTree`) and that distinction is load-bearing.

### Assertions

Three separate assertions so failures are actionable:

| Assertion | Failure meaning |
|-----------|-----------------|
| `csharpOnly` is empty (modulo allowlist) | C# exposes a channel no UI consumes — dead surface |
| `tsOnly` is empty (modulo allowlist) | UI calls a channel nothing binds — **runtime failure**, highest severity |
| Domain check: every TS literal's `{domain}` segment matches the service file it lives in (modulo allowlist) | Channel is bound and called correctly but the caller is **misfiled**, hurting findability |

The third assertion is what catches drifts 2 and 3 below. It is the one most likely to need a considered allowlist, since a few cross-domain calls are legitimately convenient.

### Allowlist

A single `static readonly string[]` in the test file, each entry carrying an inline comment explaining **why** it is exempt and, where relevant, the task that will remove it. No external config file — the justification should be impossible to read without also reading the exemption.

---

## Known drifts, and what to do with each

Per the cleared decision these get **fixed** rather than allowlisted. Expected end state: an empty allowlist except for the documented `_shared/` exclusion.

| # | Channel | Current state | Resolution |
|---|---------|---------------|------------|
| 1 | `formulae.getFormulaHealth` | Bound at `WEFormulaeController.cs:33`; **no TS caller anywhere in the repo** | **Decide then act.** This is the backend half of March recommendation 8, "unified formula health reporting" — it shipped and the frontend never consumed it. Either wire it into the formulae editor (it was built for a reason) or remove the binder and the `GetFormulaHealth` method. Do not leave it dangling. |
| 2 | `dataMaterial.isDecalMesh` | Bound at `WETextDataMaterialController.cs:199`; called from `WorldPickerService.tsx:379` | Move the TS wrapper into a `DataMaterialService` (or the existing material settings module). Runtime behavior unchanged. |
| 3 | `dataMesh.getGamePropEntries` | Bound at `WETextDataMeshController.cs:85`; called from `WorldPickerService.tsx:385`, consumed by `WETextValueSettings.tsx:91` | Move the TS wrapper into a `DataMeshService`. Runtime behavior unchanged. |
| 4 | `customMesh.listModMeshes` | **Commented out** at `WECustomMeshLibraryController.cs:21`; no TS caller | Consistent on both sides, so the test will not flag it. Either delete the commented line or add a one-line note saying why it is parked. |

Drifts 2 and 3 do **not** cause runtime errors — both channels are correctly bound. They are findability defects: a developer looking for the `dataMaterial` surface opens a `dataMaterial` service that does not exist, while the call hides in the world-picker service.

---

## What this test does not cover

Worth stating so the green check is not over-trusted:

- **Argument arity and types.** `engine.call("…setFieldValue", moduleId, field, "" + value)` matching a C# `Action<string, string, string>` is unverified. Type-level verification is the argument for codegen.
- **Payload shape.** TS `WETextItemResume[]` versus C# `WETextItemResume` DTO changes are invisible to a name-only diff.
- **Dynamic prefixes in `_shared/`.** Excluded by design (see above).
- **Vanilla bindings.** `bindValue` / `useValue` against game modules (`index.tsx:32`, `WriteEverywhereToolOptions.tsx:93`) are a separate contract with the game, not with this mod's C#.

---

## Acceptance criteria

- [ ] `BelzontWE.Tests/Contracts/UiChannelContractTests.cs` exists and runs without a game install
- [ ] All six C# registration shapes plus the `TriggerBinding` shape are parsed
- [ ] `MultiUIValueBinding` triples expand correctly, and `isReadOnlyForUI: true` suppresses the `!` channel
- [ ] `BuiltinFn/WEParameterFn.cs` `PREFIX = "!!r"` is not picked up
- [ ] `Commons/Systems/BaseFileController.cs` is in scope (no false positive on `file.listFiles`)
- [ ] `_shared/` exclusion is documented in the test's doc comment
- [ ] Three assertions present: `csharpOnly`, `tsOnly`, domain-match
- [ ] Repo root discovered by walking up to `BelzontWE.sln`, not by hardcoded hops
- [ ] Drifts 1-3 resolved; allowlist contains only the documented `_shared/` exclusion
- [ ] Test fails loudly if either side's channel count drops to zero (guards against a regex that silently stops matching)

The last criterion matters more than it looks. The most likely long-term failure of this test is not a false positive — it is a refactor that changes a registration shape, the regex quietly matching nothing, and the test passing vacuously forever.

## Effort estimate

| Item | Effort |
|------|--------|
| Parser + test | 4-6 h (the C# side's six shapes are the bulk) |
| Fix drifts 2-3 (move TS wrappers) | 1 h |
| Resolve drift 1 (wire or remove) | 1-3 h depending on the choice |
