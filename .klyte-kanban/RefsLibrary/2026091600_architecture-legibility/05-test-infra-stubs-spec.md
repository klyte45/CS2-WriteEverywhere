# Test infrastructure — resolving the half-state

*Spec written: 2026-09-16 · Status: **not implemented** — design only*

The test suite scores **7.5/10 on quality** and **3/10 on operability**. ~1,036 NUnit methods with a rational coverage distribution, but they can only run on a machine with Cities: Skylines II installed and the CSII modding toolchain configured, and nothing runs them automatically.

**Decisions already cleared:** implement `_CIStubs/Managed/`; **CI restore is out of scope**; delete `TestBase.cs` and the stale Actions badge.

## The half-state, precisely

Four mechanisms are documented in [BelzontWE.Tests/README.md](../../../BelzontWE.Tests/README.md) and none of them work:

| Artifact | Documented intent | Reality |
|----------|-------------------|---------|
| `GAME_DLLS_AVAILABLE` | Guard Unity-dependent tests so CI can compile the pure-.NET subset | Defined at `BelzontWE.Tests.csproj:16`. **Guards zero test files** — no `#if GAME_DLLS_AVAILABLE` appears in any `.cs` under `BelzontWE.Tests/`. |
| `_CIStubs/Managed/` | "Intentionally empty" stub folder (README line 49) | **The folder does not exist.** |
| `[Category("GameDlls")]` | Filterable category for `--filter TestCategory!=GameDlls` | **Not applied to any test.** |
| `TestBase.cs` | "Shared NUnit base class (SetUp / TearDown)" | Exists with empty `SetUp`/`TearDown`. **No test class inherits it.** |
| Actions badge | Links to `.github/workflows/tests.yml` | Workflow was deliberately removed in Sprint 003 (task TI-78). Badge is stale. |

The 43 `[Ignore]`-marked tests are a separate and *legitimate* mechanism — they correctly mark tests needing a live game runtime (e.g. `WEAtlasesLibraryVTLifecycleTests.cs`). Those stay.

## The blocker nobody documented

The chosen fix is larger than it looks, because of this dependency chain:

```mermaid
flowchart LR
  Tests["BelzontWE.Tests.csproj"] -->|ProjectReference| Prod["BelzontWE.csproj"]
  Prod -->|"Import (no Condition)"| Props["$(CSII_TOOLPATH)\Mod.props"]
  Prod -->|"Import (no Condition)"| Targets["$(CSII_TOOLPATH)\Mod.targets"]
  Prod -->|"33 Reference, no Condition"| Dlls["$(CSII_MANAGEDPATH)\*.dll"]
  Prod -->|PackageReference| Harmony["Lib.Harmony 2.2.2"]
```

The test project's own game references *are* conditional (`BelzontWE.Tests.csproj:20`, guarded by `_GameDllsAvailable`). That was a sound start. But it is defeated by the `ProjectReference` on line 64, because `BelzontWE.csproj` is **not** conditional:

- Lines 14-15 `Import` `Mod.props` and `Mod.targets` from `$(CSII_TOOLPATH)` with **no `Condition`**. MSBuild treats a missing `Import` target as an error, so on a machine without the toolchain the production project **fails to evaluate** — before any compilation is attempted.
- All **33** `<Reference>` entries resolve via `$(CSII_MANAGEDPATH)` with no `Condition`.

So `GAME_DLLS_AVAILABLE` could never have helped: the constant gates the *test* project's references, while the failure occurs in the *production* project it depends on. Populating `_CIStubs/Managed/` alone will not make the suite run game-free either.

### The 33 references

```
Cinemachine, cohtml.Net, Cohtml.Runtime, Colossal.AssetPipeline,
Colossal.AssetPipeline.Native (x2), Colossal.Collections, Colossal.Core,
Colossal.IO.AssetDatabase, Colossal.Localization, Colossal.Logging,
Colossal.Mathematics, Colossal.Mono.Cecil, Colossal.OdinSerializer,
Colossal.PSI.Common, Colossal.PSI.PdxSdk, Colossal.UI, Colossal.UI.Binding,
Game, mscorlib, System, Unity.Burst, Unity.Collections, Unity.Entities,
Unity.InputSystem.dll, Unity.Mathematics,
Unity.RenderPipelines.HighDefinition.Runtime, UnityEngine.CoreModule,
UnityEngine.ImageConversionModule, UnityEngine.InputLegacyModule,
UnityEngine.ScreenCaptureModule, UnityEngine.UnityWebRequestModule,
UnityEngine.VirtualTexturingModule
```

(`Colossal.AssetPipeline.Native` is listed twice — a duplicate worth removing while in the file.)

Hand-authoring type-only reference assemblies for `Game.dll` and `Unity.Entities.dll` is not realistic. `Game.dll` alone is the entire simulation surface.

---

## Two implementation options

### Option 1 — conditional production project + stub reference assemblies

Make the game dependency optional throughout.

| Step | Work |
|------|------|
| 1 | Add `Condition` to the two `Import` lines in `BelzontWE.csproj` so a missing `CSII_TOOLPATH` degrades instead of failing. The burst post-processor and ILMerge targets live in those files, so a stub-mode build must skip them — meaning stub mode can only produce a non-shippable assembly. |
| 2 | Introduce `$(GameManagedPath)` fallback to `_CIStubs/Managed/` in `BelzontWE.csproj`, mirroring what `BelzontWE.Tests.csproj:14` already does. |
| 3 | Generate reference assemblies for the 33 DLLs. Feasible mechanically (`Refasmer` or similar against a real install) but the **output is redistributable game API surface** — a licensing question that must be answered before committing anything to this repo. |
| 4 | Verify ~993 non-ignored tests still pass against stubs. Reference assemblies have no method bodies, so any test that *executes* game code (rather than just compiling against its types) fails at runtime with `NotImplementedException`. |

**Assessment:** technically achievable, but step 3 has a licensing blocker and step 4 likely invalidates a large fraction of the suite. Not recommended as a first move.

### Option 2 — extract a game-free logic project (recommended)

Split the genuinely game-independent code into `BelzontWE.Core` with **no** game references, and point a second test project at it.

Strong candidates, all already well covered by tests:

| Code | Files | Why it qualifies |
|------|------:|------------------|
| `Font/FileReader/` | 7 | stb_truetype port. Uses `FakePtr<T>` pointer emulation over managed arrays specifically to avoid engine types. ~3,858 LOC, 22 test files. |
| `Commons/Utils/AssetPipeline/KMaxRectsBinPack.cs` | 1 | Pure geometry/packing, 468 LOC |
| Parts of `IO/` | ~8 | XML DTOs and descriptors; some touch `Entity` |
| Parts of `Utils/` | ~6 | `WEChecksumUtils`, `WEConstants`, `WETypeExtensions` |

`Font/FileReader/` alone is the highest-value slice: it is the largest, best-tested, most engine-independent subsystem in the repo, and [01-audit-ratings-and-project-map.md](01-audit-ratings-and-project-map.md) already identifies it as a near-standalone library whose only coupling is through `Font/Sprites/`.

| Pros | Cons |
|------|------|
| No licensing question — nothing game-owned is committed | Real refactor: moving files, adjusting namespaces |
| Tests that run in the split project genuinely pass, no stub fictions | Only covers a subset; game-coupled tests still need a local install |
| Enforces the isolation boundary the audit found is only informal | Touches the build for a non-functional reason |
| Makes the [03](03-tier2-contract-test-spec.md) drift test trivially CI-safe | Needs care with `InternalsVisibleTo` (`BelzontWE/Properties/AssemblyInfo.cs`) |

**Assessment:** slower to start, but it is the only option that yields a suite which truly runs without the game, and it hardens a boundary that currently exists only by convention.

---

## Recommended sequencing

Given CI restore is out of scope, the value of either option is currently **latent** — it only pays off when something automated runs the tests. So do the honest cheap work now and defer the expensive work until CI is back on the table.

### Phase 1 — stop the documentation from lying (30 min, do now)

1. **Remove the stale Actions badge** from `BelzontWE.Tests/README.md:3`.
2. **Rewrite the "Guarded game-DLL tests" section** (lines 43-52) to state the actual situation: the suite requires a local game install plus `CSII_TOOLPATH` / `CSII_MANAGEDPATH`, because the production project references them unconditionally. Note that `GAME_DLLS_AVAILABLE` is defined but currently unused, and why it cannot help on its own.
3. **Delete `TestBase.cs`.** Zero inheritors; NUnit needs no base class. If a shared fixture is wanted later, `Fixtures/TestFontFixture.cs` is the working pattern.
4. **Remove the `_CIStubs/Managed/` reference** from the README, or mark it explicitly as "planned, not implemented" with a pointer to this document.
5. **Remove the duplicate `Colossal.AssetPipeline.Native` reference** in `BelzontWE.csproj`.

Phase 1 alone raises operability from 3/10 to roughly 5/10 — not because anything runs differently, but because the next person is no longer misled about what works.

### Phase 2 — conditional imports (1-2 h, low risk)

Add `Condition` to the two `Import` lines and a `GameManagedPath` fallback in `BelzontWE.csproj`. Even without stubs, this converts a confusing MSBuild evaluation failure into a clear diagnostic ("game assemblies not found; set CSII_MANAGEDPATH"). Useful on its own, and a prerequisite for either option above.

### Phase 3 — deferred until CI is in scope

Choose Option 2 and extract `BelzontWE.Core` starting with `Font/FileReader/`. Revisit Option 1 only if the licensing question on reference assemblies gets a clear answer.

---

## Coverage gaps (separate from operability)

Recorded here for whoever plans test work; **not** part of this remediation.

| Area | Files | Tests | Note |
|------|------:|------:|------|
| `Bridge/` | 7 | 0 | Reverse-patch surface. Testable via direct static calls — the Harmony patching is what resists testing, not the methods. |
| `Mesh/` | 4 | 0 | `WECustomMeshLibrary` needs a `World`; `ObjFileHandler` is already tested in `IO/` |
| `Overrides/` | 3 | 0 | Harmony patches; genuinely hard to unit test |
| `Tools/` | 2 | 0 | `WEWorldPickerTool` is 642 lines of interactive raycast/gizmo logic |
| `Systems/` | 13 | 4 | Untested: renderer, pre-culling, post-renderer, VT request, game-prop spawn, emissive, cleanup, node updaters, tooltip |
| `Controllers/` | 14 | 2 | Mostly UI glue; the drift test in [03](03-tier2-contract-test-spec.md) covers the channel contract, which is the part that actually breaks |
| `Templates/` | 12 | 1 | Largest logical unit in the mod with near-zero coverage — the most concerning gap |
| `BuiltinFn/` | 19 | 8 | Untested: `WELocalizationFn`, `WEModuleFn` (has a real expression parser), `WEVariablesFn`, `WERoadFn`, `WEEffectsFn`, `WEInstancingFn`, `WERenterFn`, `WEAttachedFn`, `WEUtitlitiesFn`, `WECityFn`, `WEVectorsFn` |

Two stand out as worth doing regardless of infrastructure:

- **`WEModuleFn`** (102 lines) parses a boolean expression with `&`, `|`, and parentheses. Pure logic, no game types needed beyond the mod list. Untested parser.
- **`Templates/`** at 1 test file for 12 production files, covering the mod's central template lifecycle.

---

## Acceptance criteria

### Phase 1
- [ ] Stale Actions badge removed from `BelzontWE.Tests/README.md`
- [ ] "Guarded game-DLL tests" section describes reality, including why `GAME_DLLS_AVAILABLE` cannot work alone
- [ ] `TestBase.cs` deleted
- [ ] `_CIStubs/Managed/` either removed from the README or marked planned-not-implemented
- [ ] Duplicate `Colossal.AssetPipeline.Native` reference removed from `BelzontWE.csproj`
- [ ] `[Ignore]`-marked game-runtime tests left untouched

### Phase 2
- [ ] Both `Import` lines in `BelzontWE.csproj` carry a `Condition`
- [ ] Missing game path produces a clear diagnostic, not an MSBuild evaluation failure
- [ ] A normal developer build with the toolchain present is byte-for-byte unaffected

### Phase 3 (deferred)
- [ ] Decision recorded on Option 1 vs Option 2
- [ ] If Option 2: `BelzontWE.Core` exists with zero game references and `Font/FileReader/` tests passing against it
