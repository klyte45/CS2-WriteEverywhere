# Adding a formula-capable field — the layer recipe

*Derived: 2026-09-16 · Reference implementation: commit `43538b7` "Added formula support to Array Instancing's Count and Gap Meters properties" · Bug it caused: `7dfd8f2`*

This is the mod's most common feature shape and its most expensive one. A single formula-capable field crosses **9 layers**. Nothing in the repo documents the sequence today — recovering it requires reading a git commit.

**This document is the content that belongs in `BelzontWE/ARCHITECTURE.md`** once Tier 1 lands. It lives here first because it is audit output.

## Why write this down

Commit `43538b7` added formula support to two fields and touched 21 files. Four commits later, `7dfd8f2` (shipped as v2.0.0r8, "Fixed wrong field set when editing instancing gap meter value") fixed this:

```diff
- ArrayInstancingGapMeters.Value = transform.arrayInstancingCount.defaultValue;
+ ArrayInstancingGapMeters.Value = transform.arrayInstancingGapMeters.defaultValue;
```

A copy-paste slip between two adjacent near-identical binding blocks, invisible to the compiler, shipped to users. That is the tax this pattern charges. The recipe below makes the pattern explicit; the consolidation epic at the end proposes removing it.

---

## Two paths

| Path | When | Extra cost |
|------|------|-----------|
| **A — new field, existing type** | The field's type is already supported: `float`, `int`, `float3`, `int3`, `string`, `UnityEngine.Color`, `Entity[]` | ~13 files |
| **B — new field, new type** | The type has no `WETextDataValue*` wrapper yet | Path A **plus** ~4 engine files |

`43538b7` was a Path B change (it introduced `int3`) bundled with two Path A fields, which is why it reached 21 files. Most future work is Path A.

Currently supported types and their wrappers (6 total):

| Type | Wrapper |
|------|---------|
| `string` | `WETextDataValueString` |
| `float` | `WETextDataValueFloat` |
| `float3` | `WETextDataValueFloat3` |
| `int` | `WETextDataValueInt` |
| `int3` | `WETextDataValueInt3` |
| `UnityEngine.Color` | `WETextDataValueColor` |

`Entity[]` is handled directly in `WEFormulaeHelper` (`cachedFnsEntityArray`) with no wrapper struct.

---

## Path A — checklist

Work in this order. Each step depends on the previous one compiling.

### 1. Host component — `Components/WETextData/WETextData{Main,Mesh,Material,Transform}.cs`

Add the wrapper field and a `SetFormulae*` method.

```csharp
public WETextDataValueInt3 arrayInstancingCount;

public byte SetFormulaeArrayInstancingCount(string newFormulae, out string[] errorFmtArgs)
    => arrayInstancingCount.SetFormulae(newFormulae, out errorFmtArgs);
```

Pick the host by what the field describes: geometry/placement → `Transform`, text/image/mesh source → `Mesh`, shader/colour → `Material`, identity → `Main`.

### 2. Value wrapper — `Components/WETextData/WETextDataValue{T}.cs`

**Path A: nothing to do.** Reuse the existing wrapper.

For reference, each wrapper is ~60-76 lines and carries the same six members: `defaultValue`, `formulaeStrBnk` (index into `WEStringsBank`), `formulaeCompilationStatus`, `InitializedEffectiveText`, `EffectiveValue`, and a `static readonly WEFormulaeEvalCore.EvalConfig<T> s_config` supplying `nullFnFallback`, `errorFallback`, and `equalityCheck`. Evaluation delegates to `WEFormulaeEvalCore.TryEvaluate`.

### 3. XML DTO — `IO/WETextDataXml.cs`

The subtlest step. Three things must happen together:

**3a.** Add the `Formulae{T}Xml` field:

```csharp
public WETextDataXml.FormulaeInt3Xml arrayInstancesData = new();
```

**3b.** Bump `CURRENT_VERSION` on the containing nested class (`43538b7` took the transform block from 4 to 5).

**3c.** Add a **legacy read branch** in the binary reader so existing saves still load:

```csharp
if (version <= 4)
{
    reader.Read(out float3 arraySpacing);
    this.arraySpacing = (Vector3Xml)(Vector3)arraySpacing;
}
else
{
    reader.ReadNullCheck(out arraySpacingData);
}
```

**3d.** If the field previously existed as a plain value, keep a **write-only shim property** so old *XML* (not just binary) still deserializes:

```csharp
[DefaultValue(null)]
public Vector3Xml arraySpacing
{
    set
    {
        if (arraySpacingData == null) arraySpacingData = new() { defaultValue = value };
        else arraySpacingData.defaultValue = value;
    }
    get => default;   // never re-serialized
}
```

The `get => default` is deliberate: the shim accepts legacy input and never writes the old shape back.

### 4. XML mapping — `Utils/WEXmlExtensions.cs`

Two directions, both required:

```csharp
// component -> xml
arrayInstancesData = value.arrayInstancingCount.ToXml(),
// xml -> component
arrayInstancingCount = value.arrayInstancesData.ToComponent(),
```

Path B additionally needs the `ToXml` / `ToComponent` pair for the new wrapper type itself.

### 5. Controller — `Controllers/Data/WETextData{…}Controller.cs`

The most repetitive step: **four bindings per field**, then four wiring calls.

```csharp
public MultiUIValueBinding<int3, int[]> ArrayInstancing { get; private set; }
public MultiUIValueBinding<string>   ArrayInstancingFormulaeStr { get; private set; }
public MultiUIValueBinding<int>      ArrayInstancingFormulaeCompileResult { get; private set; }
public MultiUIValueBinding<string[]> ArrayInstancingFormulaeCompileResultErrorArgs { get; private set; }
```

In `DoInitValueBindings`:

```csharp
// 5a. construct (note the deparse/parse lambdas for vector types)
ArrayInstancing = new(default, $"{PREFIX}{nameof(ArrayInstancing)}", EventCaller, CallBinder,
    (x, _) => new[] { x.x, x.y, x.z }, (x, _) => new int3(x[0], x[1], x[2]));
ArrayInstancingFormulaeStr = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeStr)}", EventCaller, CallBinder);
ArrayInstancingFormulaeCompileResult = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeCompileResult)}", EventCaller, CallBinder);
ArrayInstancingFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);

// 5b. write-back on UI edit
ArrayInstancing.OnScreenValueChanged += (x) => PickerController.EnqueueModification<int3, WETextDataTransform>(
    x, (x, currentItem) => { currentItem.arrayInstancingCount.defaultValue = x;
        EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(m_pickerController.CurrentSubEntity.Value);
        return currentItem; });

// 5c. formula edit -> SetFormulae*
SetupOnFormulaeChangedAction(PickerController,
    (ref WETextDataTransform data, string newFormulae, out string[] errorArgs)
        => data.SetFormulaeArrayInstancingCount(newFormulae, out errorArgs),
    ArrayInstancingFormulaeStr, ArrayInstancingFormulaeCompileResult, ArrayInstancingFormulaeCompileResultErrorArgs);
```

In the current-item-changed handler:

```csharp
// 5d. refresh both the value and the formula state on selection change
ResetScreenFormulaeValue(transform.arrayInstancingCount.Formulae,
    ArrayInstancingFormulaeStr, ArrayInstancingFormulaeCompileResult, ArrayInstancingFormulaeCompileResultErrorArgs);
ArrayInstancing.Value = transform.arrayInstancingCount.defaultValue;
```

> **This is where `7dfd8f2` went wrong.** Step 5d is written once per field, adjacent to a near-identical block for the neighbouring field, and the compiler cannot tell `arrayInstancingCount` from `arrayInstancingGapMeters`. When adding two related fields at once, write 5d for both **last**, and read each line against its own field name rather than pattern-matching the block above.

If the field affects instancing or geometry, remember the `SafeSetComponentEnabled<WETemplateDirty*>` call in 5b — without it the change does not trigger a re-evaluation.

### 6. Consumers — `Systems/`, `Templates/`

Read `EffectiveValue` (never `defaultValue`) wherever the field is consumed. `43538b7` touched:

| File | Role |
|------|------|
| `Systems/WEPreCullingSystem.cs` | Reads the effective value during culling/instancing |
| `Systems/WEGamePropSpawnSystem.cs` | Reads it when spawning sub-entities |
| `Templates/WETemplateManager.EntityProcessing.cs` | Applies it during template instantiation |
| `Tools/WEWorldPickerTool.cs` | Uses it for gizmo/preview geometry |

Which consumers apply depends entirely on the field. This is the step with no mechanical rule — grep for the neighbouring field's name to find every read site.

### 7. Frontend service — `_Frontends/UI/k45-we-vuio/src/services/`

Add the four binding keys to the `_prefix`-bearing object for the owning domain. `InitializeBindings` (`WorldPickerService.tsx:35-43`) turns object keys into channels, so the key **must exactly match** the C# `nameof(...)`:

```ts
const WETextDataTransformController = {
    _prefix: "k45::we.dataTransform",
    ArrayInstancing: MultiUIValueBinding<number3>,
    ArrayInstancingFormulaeStr: MultiUIValueBinding<string>,
    ArrayInstancingFormulaeCompileResult: MultiUIValueBinding<number>,
    ArrayInstancingFormulaeCompileResultErrorArgs: MultiUIValueBinding<string[]>,
}
```

A mismatch here fails **silently at runtime**, not at compile time. This is exactly what [03-tier2-contract-test-spec.md](03-tier2-contract-test-spec.md) is designed to catch.

### 8. Frontend view — `src/toolOptions/`

Render the field. Use the shared `FormulaeEditRow` (`src/common/FormulaeEditRow.tsx`, 250 lines) rather than hand-rolling the value + formula-override pair. `43538b7` touched `WEInstancingView.tsx`, `WETextValueSettings.tsx`, and `WEFormulaeEditor.tsx`.

### 9. Tests — `BelzontWE.Tests/Components/WETextData/`

Add cases to the mirroring `WETextData{…}Tests.cs`. The existing wrapper tests (`WETextDataValueInt3Tests.cs` and siblings) are the pattern: default value, formula compile success/failure, effective-value evaluation, dirty propagation.

### 10. i18n

New UI labels need entries. Per `.cursor/rules/i18n-entries.mdc`, **never edit `i18n.csv`** — create `BelzontWE/i18n/{feature}_entries.txt` with the 7-column tab-separated format and let the human merge via the Excel macros.

---

## Path B — additional engine work

Only when introducing a type with no wrapper.

### B1. New wrapper — `Components/WETextData/WETextDataValue{T}.cs`

Copy an existing wrapper of similar shape (`WETextDataValueInt3.cs` for vectors, `WETextDataValueFloat.cs` for scalars) and adjust `s_config`:

```csharp
private static readonly WEFormulaeEvalCore.EvalConfig<int3> s_config = new()
{
    nullFnFallback = new int3(int.MinValue, int.MinValue, int.MinValue),
    errorFallback  = new int3(int.MinValue, int.MinValue, int.MinValue),
    equalityCheck  = (a, b) => a.x == b.x && a.y == b.y && a.z == b.z,
};
```

### B2. Formulae engine — `Utils/WEFormulaeHelper.cs`

Five separate edits, all required (from the `43538b7` diff):

| Edit | Code |
|------|------|
| Sentinel "NaN" value | `public static int3 NaNint3 => new(int.MinValue, int.MinValue, int.MinValue);` |
| Cache dictionary | `private static readonly Dictionary<string, BaseCache<int3>> cachedFnsInt3 = new();` |
| Cache accessor | `public static FormulaeFn<int3> GetCachedInt3Fn(string formulae) => …` |
| `GetCachedFn<T>` dispatch | `if (typeof(T) == typeof(int3)) return (FormulaeFn<T>)(object)GetCachedInt3Fn(formulae);` |
| Cache-selection ternary + total count + the `InvalidCastException` message listing supported types | `: typeof(T) == typeof(int3) ? cachedFnsInt3` |
| **IL emit for the fallback path — twice** | `iLGenerator.Emit(OpCodes.Call, typeof(WEFormulaeHelper).GetProperty(nameof(NaNint3), …).GetMethod);` |

The IL emit appears in **two** places (the null-function path and the error path). Missing one produces an invalid stack at runtime, not a compile error.

### B3. XML DTO — `IO/WETextDataXml.cs`

Add the nested `Formulae{T}Xml` class alongside `FormulaeFloat3Xml`, `FormulaeInt3Xml`, etc.

### B4. XML mapping — `Utils/WEXmlExtensions.cs`

Add the `ToXml` / `ToComponent` pair for the new wrapper:

```csharp
public static WETextDataXml.FormulaeInt3Xml ToXml(this WETextDataValueInt3 value) => new()
{ defaultValue = (Vector3Xml)value.defaultValue, formulae = value.Formulae };

public static WETextDataValueInt3 ToComponent(this WETextDataXml.FormulaeInt3Xml value)
    => value is null ? default : new() { defaultValue = value.defaultValue, Formulae = value.formulae };
```

### B5. Built-in helpers — `BuiltinFn/`

Optional but usually wanted: constructors and accessors so formulae can *produce* the new type. `43538b7` added `int3` helpers to `WEVectorsFn.cs`, `WEVariablesFn.cs`, and `WEUtitlitiesFn.cs`.

No registration needed — discovery is an AppDomain-wide reflection scan (`WEFormulaeHelper.FilterAvailableMethodsForFormulae`). Methods qualify by signature: exactly one parameter (or two with `Dictionary<string, string>` second), non-void return, non-generic, first parameter matching the formula context type.

---

## Summary table

| # | Layer | Path A | Path B extra |
|---|-------|:------:|:------------:|
| 1 | Host component + `SetFormulae*` | yes | — |
| 2 | Value wrapper | reuse | **new file** |
| 3 | XML DTO + version bump + legacy branch | yes | + new `Formulae{T}Xml` |
| 4 | XML mapping (both directions) | yes | + `ToXml`/`ToComponent` |
| 5 | Controller: 4 bindings + 4 wiring calls | yes | — |
| 6 | Consumers (`Systems/`, `Templates/`, `Tools/`) | varies | — |
| 7 | Frontend service binding keys | yes | — |
| 8 | Frontend view | yes | — |
| 9 | Tests | yes | + wrapper tests |
| 10 | i18n `*_entries.txt` | if new labels | — |
| B2 | `WEFormulaeHelper` (6 edits, IL emit twice) | — | **yes** |
| B5 | `BuiltinFn/` constructors | — | usually |

## The three silent-failure points

Ranked by how long they take to diagnose:

1. **Frontend binding key ≠ C# `nameof`** — no error anywhere; the control renders with a default value forever. Mitigated by [03](03-tier2-contract-test-spec.md).
2. **Missing XML legacy-read branch** — existing user layouts fail to load or silently lose the field. Only caught by loading an old save.
3. **Path B: IL emit added in one of two places** — invalid stack at first evaluation of a formula that hits the missing path.

Add a fourth, empirically: **copy-paste error in controller step 5d**, which is how `7dfd8f2` happened.

---

## Follow-up epic — consolidate the value wrappers

This is **Improvement 2** from [02_ImprovementOpportunities.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/02_ImprovementOpportunities.md), still genuinely open (the other five have shipped). Per the cleared decision it is scoped as a **follow-up Kanban epic**, not part of this remediation.

Outline for whoever picks it up:

| Aspect | Notes |
|--------|-------|
| **Problem** | 6 wrapper structs, ~60-76 lines each, differing only in `T` and the three `s_config` members. Every new type duplicates the whole shape, and `WEFormulaeHelper` needs 6 parallel edits. |
| **Obvious approach** | `WETextDataValue<T>` generic struct. **Verify feasibility first:** these are `IComponentData` on ECS entities, and Unity ECS restricts generic component types. This is likely the reason the duplication exists. |
| **Fallback approach** | Keep the 6 structs but generate them from a T4/source generator, or extract the shared body into a non-component generic helper struct the wrappers embed. |
| **Second target** | The controller-side 4-binding block (step 5). A helper like `RegisterFormulaeField(nameof(X), getter, setter)` collapsing 5a-5d into one call would remove the copy-paste class of bug entirely — arguably higher value than the struct work, and not blocked by ECS constraints. |
| **Prerequisite** | This recipe documented and proven on one more field, so the abstraction is derived from two real cases rather than one. |
| **Risk** | Touches serialization of every existing field. Needs the round-trip XML tests in `BelzontWE.Tests/IO/` green before and after, plus a manual load of a pre-change save. |

Recommendation: do the **controller helper** first. It is unblocked, removes the observed bug class, and does not touch serialization.
