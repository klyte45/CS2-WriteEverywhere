# Tier 3 — optional cleanups

*Spec written: 2026-09-16 · Status: **not implemented** — design only*

Low-risk polish, worth doing only after Tiers 1 and 2 exist. Three of the four items here were deliberately scoped **down** to documentation during the planning round.

**Decisions already cleared:**

| Item | Decision |
|------|----------|
| Naming / layering outliers | **Document in place** — no renames, no folder moves |
| Search-breaking typos | **Skip fixes** — document aliases instead |
| Folder READMEs | Write them |
| `.editorconfig` | Add it |

---

## 1. Folder-level READMEs

Zero production code folders have a `README.md` today. Five are worth three to five lines each — chosen because their purpose is either non-obvious or currently documented *incorrectly*.

Keep them short. A folder README that restates the file list will rot; one that states the folder's *contract* will not.

### `BelzontWE/Bridge/README.md` — highest value

This folder's purpose is actively mis-described in the March 2026 map, which calls it "Game API adapters" and claims `Controllers/` depends on it. Both are wrong.

> **Draft:**
>
> Outbound API surface for **other mods** to integrate with Write Everywhere. Every class here is `static` and marked `[Obsolete(…, true)]` on purpose: consumers must reach these methods via `Harmony.ReversePatch` (see `Commons/Utils/BridgeUtils.cs`) rather than taking this mod's DLL as a hard dependency.
>
> Dependency direction is **outward** — nothing inside WE consumes `Bridge/`. Adding a method here is a public API commitment.
>
> | Bridge | Lets a mod register |
> |---|---|
> | `ImageManagementBridge` | image atlases |
> | `FontManagementBridge` | font folders |
> | `MeshManagementBridge` | OBJ / in-memory meshes |
> | `TemplatesManagementBridge` | layouts and sub-templates |
> | `ModuleOptionsBridge` | fields in the WE module options panel |
> | `LocalizationBridge` | (read) WE number formatting and culture |
> | `RoadFnBridge` | (read) road segment data for formulae |

### `BelzontWE/Font/README.md` — second highest value

> **Draft:**
>
> Font rasterization and texture-atlas stack. Three layers with very different coupling:
>
> - `FileReader/` — a C# port of **stb_truetype**, apparently STBSharp lineage (`stbtt_*` / `stbrp_*` function names, `FakePtr<T>` pointer emulation, `#if !STBSHARP_INTERNAL` guards). Engine-independent; the best candidate for extraction into a game-free project.
> - `System/` — runtime glyph cache, guillotine-packed `FontAtlas`, Burst string-layout jobs. Uses Unity Jobs/Collections but no game domain types.
> - `Sprites/` — WE texture atlases, BC7 disk cache, virtual-texturing upload. **Heavily game-coupled** (`Game.*`, `Colossal.*`, `WEModData`).
>
> `MaxRectsBinPack.cs` here is a 7-line compatibility shim; the implementation lives in `Commons/Utils/AssetPipeline/KMaxRectsBinPack.cs`.
>
> **Open item for a human:** no upstream copyright or licence header appears in `FileReader/`. Provenance and attribution should be confirmed and recorded.

The licence question is flagged, not answered — it needs a person, and it also gates Option 1 in [05-test-infra-stubs-spec.md](05-test-infra-stubs-spec.md).

### `BelzontWE/Templates/README.md`

> **Draft:**
>
> Template lifecycle: how a layout definition becomes live WE entities. Promoted from `Systems/Templates/` to top-level because it is the mod's largest logical unit.
>
> `WETemplateManager` is a `partial` type split across 7 files by concern (`PrefabLayout`, `ModSubTemplates`, `CityTemplates`, `EntityProcessing`, `ModulesIntegration`, `SystemCommunication`, core) — roughly 1,320 lines total. Add new manager behaviour to the matching partial, not to the core file.
>
> `WEPrefabLayoutSystem` is currently an empty stub reserved for a later phase.

### `BelzontWE/Components/WETextData/README.md`

> **Draft:**
>
> The component family composing one WE item entity. **These are separate structs, not one partial type** — a `WETextData` type does not exist.
>
> A typical item carries `WETextDataMain` + `WETextDataMesh` + `WETextDataMaterial` + `WETextDataTransform`, plus an optional `WETextDataVariable` buffer.
>
> `WETextDataValue{String,Float,Float3,Int,Int3,Color}` are the six formula-capable value wrappers embedded in those components. Adding a formula-capable field touches ~13 files — follow the recipe in `BelzontWE/ARCHITECTURE.md`.

### `BelzontWE/BuiltinFn/README.md`

> **Draft:**
>
> Static functions callable from formulae. **No manual registration**: `WEFormulaeHelper.FilterAvailableMethodsForFormulae` scans every loaded assembly and accepts any `public static` method with exactly one parameter (or two, where the second is `Dictionary<string, string>`), a non-void return, and no generics. The first parameter's type is the formula *context* type — usually `Entity`, sometimes `string` or `Color`.
>
> `[WEBuiltinFunction("Category")]` and `[WEFormula(typeof(T), "tooltip")]` are **metadata only**, used to build the editor's picker. They do not affect discovery.
>
> To add functions: create a class in `BelzontWE.Builtin`, decorate it, add static methods. Call `ResetMethodCache()` if the cache was already built.
>
> Note the filename typo `WEUtitlitiesFn.cs` — intentionally not renamed; see `BelzontWE/ARCHITECTURE.md`.

---

## 2. Known aliases and typos — document, do not fix

Three identifiers are misspelled in ways that silently break correct-spelling search. The cleared decision is to **document** them rather than rename.

| Misspelled | Correct spelling would be | Where |
|------------|---------------------------|-------|
| `WEUtitlitiesFn` | `WEUtilitiesFn` | `BelzontWE/BuiltinFn/WEUtitlitiesFn.cs` |
| `WEPlacementAligmentUtility` | `WEPlacementAlignmentUtility` | `BelzontWE/Components/WEPlacementAlignment.cs` |
| `WETextAppearenceSettings` | `WETextAppearanceSettings` | `_Frontends/.../toolOptions/WETextAppearenceSettings.tsx` |

### Why `WEUtitlitiesFn` genuinely must not be renamed

This is not churn-avoidance — it is a save-compatibility constraint, and it is verifiable.

Formula strings store the **class name as text**. `WEFormulaeHelper.ParseFormulae` splits the stored string and reads the class name out of it:

```csharp
var parts = codePart.Substring(1).Split(new char[] { ';' });
var className = parts[0];                                        // WEFormulaeHelper.cs:164
```

Resolution then matches that string against reflected types:

```csharp
m.DeclaringType.FullName == className
  || m.DeclaringType.FullName.EndsWith($".{className}")          // WEFormulaeHelper.cs:431
```

So any user layout using a function from this class has the literal text `WEUtitlitiesFn` persisted in its XML or binary save. Renaming the class **breaks every one of those layouts** with a formula compile error. Fixing it properly would require a migration path (an alias table, or rewriting formula strings on load) — real work for a cosmetic gain.

`WEPlacementAligmentUtility` and `WETextAppearenceSettings` carry **no** such constraint (one is an internal C# static helper, the other a React component file), so renaming them would be safe. They are skipped purely to avoid churn for zero functional benefit. If a rename pass ever happens, these two are the safe ones and `WEUtitlitiesFn` is the one that needs a migration plan.

### Where to document

A short "known aliases" table in `AGENTS.md` under the naming-conventions section, so that a search returning nothing prompts a check rather than a wrong conclusion. Phrase it as search guidance, not as an apology:

> Some identifiers are misspelled and intentionally not renamed. Searching the correct spelling returns nothing — search these instead: `Utitlities` (not `Utilities`), `Aligment` (not `Alignment`, but note `WEPlacementAlignment` itself *is* correct), `Appearence` (not `Appearance`).

The `Aligment` case is the nastiest: `WEPlacementAlignment` (the enum) and `WEPlacementAligmentUtility` (its helper) sit in the same file with **different spellings of the same word**.

---

## 3. Naming and layering outliers — document, do not move

Cleared decision: no renames or folder moves. Record them in the "Known outliers" section of `BelzontWE/ARCHITECTURE.md` so readers stop treating them as clues that they have misunderstood the structure.

### Type name does not match folder

| Type | Suffix implies | Actually in | Reality |
|------|----------------|-------------|---------|
| `WEModulesSystem` | `Systems/` | `Controllers/` | It is a `BindableSystemBase` — a UI binder that happens to be a system. Correctly placed by *role*, misleadingly named. |
| `WECustomMeshLibrary` | a plain library | `Mesh/` | It is a `GameSystemBase` with a real update. Correctly placed by *subject*. |
| `WETemplateUpdateSystem`, `WETemplateQuerySystem`, `WETemplateDisposalSystem` | `Systems/` | `Templates/` | Deliberate: `Templates/` is a feature folder, and it won that argument in March. |
| `WEWorldPickerController` | a passive binder | `Controllers/` | Unlike its siblings it is a `ComponentSystemBase` running at `ModificationEnd` that mutates entities. The genuine layering exception. |

### File name does not match type name

| File | Declares |
|------|----------|
| `Overrides/AssetUploadOverrides.cs` | `PdxAssetUploadHandleOverrides` |

### Namespace does not match folder

| File | Namespace | Note |
|------|-----------|------|
| `Mesh/PrimitiveRenderInformation.cs` | `BelzontWE.Font.Utility` | Namespace claims `Font`, file lives in `Mesh/` |
| `Controllers/DebugController.cs` | `BelzontWE.Controllers` | The only controller with a sub-namespace |
| `Utils/` — 5 of 15 files | `BelzontWE.Utils` | Same folder, two namespaces |
| `IO/ObjFileHandler.cs` | `BelzontWE.IO` | The only `IO/` file with a sub-namespace |

The broader pattern is that most of the backend is a flat `BelzontWE` namespace, so **namespaces carry no navigational information**. Stating that plainly in `ARCHITECTURE.md` is more useful than the four exception rows: it tells a reader not to expect the namespace to locate the file.

---

## 4. `.editorconfig`

No `.editorconfig`, `Directory.Build.props`, analyzer ruleset, ESLint, or Prettier config exists. The only enforcement is `LangVersion 12.0` and TypeScript `strict: true`.

A minimal `.editorconfig` at the repo root should **codify what the code already does**, not impose new opinions — a formatter that reflows 23k lines of working C# is a net negative.

Observed conventions, to be confirmed against a sample before writing:

| Setting | Observed |
|---------|----------|
| Indentation | 4 spaces, C# and TS |
| Braces | Allman in C#, K&R in TS/TSX |
| `using` placement | Outside namespace |
| Private fields | Mixed: `m_` prefix (`m_eventCaller`, `m_pickerController`) and bare camelCase (`formulaeStrBnk`, `loadingFnDone`) |
| `var` | Used liberally |
| File-scoped namespaces | **Not** used — block-scoped throughout despite `LangVersion 12.0` |

The private-field inconsistency is real and pre-existing. Do **not** encode a preference for one form; either omit the rule or set it to `silent`. Encoding it would generate hundreds of warnings on untouched code, which trains people to ignore warnings.

Suggested starting scope: `indent_style`, `indent_size`, `end_of_line`, `insert_final_newline`, `charset`, and `csharp_using_directive_placement`. Nothing with a severity above `suggestion` in the first pass.

---

## Acceptance criteria

- [ ] `README.md` added to `Bridge/`, `Font/`, `Templates/`, `Components/WETextData/`, `BuiltinFn/`
- [ ] `Bridge/README.md` states the outward dependency direction explicitly
- [ ] `Font/README.md` flags the unresolved stb_truetype attribution question
- [ ] No folder README merely restates its file list
- [ ] `AGENTS.md` carries the known-aliases search guidance
- [ ] `ARCHITECTURE.md` has a "Known outliers" section covering all four categories above
- [ ] No type, file, or namespace renamed
- [ ] `.editorconfig` added, reflecting existing style, nothing above `suggestion` severity
- [ ] A build with `.editorconfig` present produces no new warnings on untouched files
