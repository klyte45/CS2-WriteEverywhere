# 06 — Registering formulae (soft-dep)

WE builtins use `[WEBuiltinFunction]` + `[WEFormula(RequiredUpdateGroups = …)]` inside the WE assembly.  
Modules **must not** reference those attribute types. Instead:

1. Define **your own** annotation attributes (same shape as WE’s).
2. At startup, **scan** them and call the bridge:
   - `RegisterFormulaUtilityClass(Type utilityClass, string category)`
   - `RegisterFormulaRequiredUpdateGroups(MethodInfo method, uint[] groups)`

Call registration **after** reverse patch and **after** your update groups are registered (so picker / autosuggest can resolve ids).

## Recommended: module-local attributes + scanner

Mirror WE’s process in your assembly so formula hosts stay declarative. Attributes live only in **your** mod — WE never sees them; your scanner pushes metadata through the bridge.

### Attributes (copy into your module)

```csharp
using System;

namespace YourModule.Formulae
{
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ModFormulaCategoryAttribute : Attribute
    {
        public string Category { get; }
        public ModFormulaCategoryAttribute(string category) => Category = category;
    }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class ModFormulaAttribute : Attribute
    {
        public Type ReturnType { get; }
        public string Description { get; }
        public uint[] RequiredUpdateGroups { get; set; }

        public ModFormulaAttribute(Type returnType, string description = null)
        {
            ReturnType = returnType;
            Description = description;
        }
    }
}
```

Name them however you like; keep **class → category** and **method →** `RequiredUpdateGroups` as the two pieces WE’s bridge expects.

### Annotate formula hosts

```csharp
[ModFormulaCategory("K45::mymod.formulaCategory[stationBoard]")]
public static class MyStationBoardFn
{
    [ModFormula(typeof(string), RequiredUpdateGroups = new uint[]
    {
        MyUpdateGroups.StationBoardClock,
    })]
    public static string GetNextDeparture(Entity building) { /* … */ return ""; }
}
```

### Scanner → Bridge

```csharp
using BridgeWE;
using System;
using System.Linq;
using System.Reflection;

public static class ModFormulaPslRegistration
{
    public static void RegisterAll(Assembly assembly)
    {
        foreach (var type in assembly.GetTypes())
        {
            var cat = type.GetCustomAttribute<ModFormulaCategoryAttribute>();
            if (cat == null) continue;

            if (!WEUpdateGroupBridge.RegisterFormulaUtilityClass(type, cat.Category))
                continue;

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var formula = method.GetCustomAttribute<ModFormulaAttribute>();
                if (formula == null) continue;

                var groups = formula.RequiredUpdateGroups ?? Array.Empty<uint>();
                WEUpdateGroupBridge.RegisterFormulaRequiredUpdateGroups(method, groups);
            }
        }
    }
}
```

Call once after `DoPatches()` / namespace + group register succeed:

```csharp
ModFormulaPslRegistration.RegisterAll(typeof(Mod).Assembly);
```

On dispose (optional): `UnregisterFormulaUtilityClass(typeof(MyStationBoardFn))` for each registered host, or keep a list from the scan.

### Why this pattern

| Approach | Pros |
|----------|------|
| Attributes + scanner | Same ergonomics as WE builtins; groups stay next to the method; easy to audit |
| Hand-calling Bridge only | Fine for one or two methods; gets noisy at scale |

Both end in the same bridge APIs — the scanner is just your module’s stand-in for WE’s builtin attribute walk.

## Manual bridge calls (low-level)

If you prefer not to add attributes:

```csharp
WEUpdateGroupBridge.RegisterFormulaUtilityClass(
    typeof(MyStationBoardFn),
    "myModderSlug::myMod.formulaCategory[stationBoard]");

var method = typeof(MyStationBoardFn).GetMethod(
    nameof(MyStationBoardFn.GetNextDeparture),
    BindingFlags.Public | BindingFlags.Static);

WEUpdateGroupBridge.RegisterFormulaRequiredUpdateGroups(
    method,
    new uint[] { MyUpdateGroups.StationBoardClock });
```

Rules enforced by WE:

- Method must be a **registerable formula method** (same constraints as WE builtins: supported signature / return type).
- Declaring type must already be registered via `RegisterFormulaUtilityClass`.
- Re-registering the same method **replaces** prior groups.

Empty `groups` array is allowed but means “no PSL membership from annotation” for that method.  
Re-registering a utility class replaces its category string.

## Layout author flow

1. Author picks your formula in WE UI (after your mod registered the utility class through WE’s normal formula discovery path — if you only register PSL groups here, ensure your formulae are also visible via whatever registration path your module already uses for custom functions).
2. Autosuggest / union may pull RequiredUpdateGroups into the item’s `WEUpdateGroup` buffer.
3. Author can still add/remove groups manually in the transform / update-group UI.
4. On change, **your** code calls `RefreshGroup` for those ids ([05](05-refreshing-groups.md)).

> Soft-dep `RegisterFormula*` only wires **PSL membership metadata**. Discoverability of the formula method itself follows your existing WE module formula registration (if any). If you only ship XML layouts using WE builtins, you may skip this entire doc.

## Mixing your ids and WE builtins

A formula can list both:

```csharp
new uint[]
{
    MyUpdateGroups.CustomOccupancy,
    0x00001202u, // BuildingMainRenter — when vanilla renter events fire, WE unfreezes too
}
```

You still Refresh `CustomOccupancy` yourself; WE observers cover `BuildingMainRenter` when vanilla emits `RentersUpdated`.
