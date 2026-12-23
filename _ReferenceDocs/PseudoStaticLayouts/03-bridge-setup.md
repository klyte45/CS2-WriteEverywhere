# 03 — Bridge setup (soft dependency)

Write Everywhere exposes PSL through `BelzontWE.Bridge.UpdateGroupBridge`.  
Your module must **not** compile against that type. Copy a stub and **Harmony ReversePatch** the real methods at runtime — same approach as `WETemplatesManagementBridge`, `WEFontManagementBridge`, etc.

## Files to add

| Path (typical) | Role |
|----------------|------|
| `WEBridge/WEUpdateGroupBridge.cs` | Stub methods + `NotImplementedException` (see [examples/WEUpdateGroupBridge.cs](examples/WEUpdateGroupBridge.cs)) |
| Your `Mod.DoPatches()` | ReversePatch each public static method onto the WE type named `UpdateGroupBridge` |

## Reverse patch loop

Match existing modules (`VanillaThemeOverrides`, `PTVehiclesModule`, …):

1. Resolve the loaded `BelzontWE` executable asset / assembly.
2. Find exported type **`UpdateGroupBridge`** (class name only — ignore namespace when searching).
3. For every `public static` method on **your** stub, find the WE method with the **same name and parameter types**, then `Harmony.ReversePatch(srcMethod, stubMethod)`.

Snippet: [examples/ModDoPatchesSnippet.cs](examples/ModDoPatchesSnippet.cs).

Add the stub type to your existing bridge list:

```csharp
(typeof(WEUpdateGroupBridge), "UpdateGroupBridge"),
```

## Failure modes

| Symptom | Cause | Action |
|---------|-------|--------|
| `BelzontWE` asset missing | WE not loaded | Fail module init / warn; do not crash |
| Type `UpdateGroupBridge` not found | Old WE | Skip PSL; log that WE is too old |
| Method missing on WE | API drift | Log method name; remaining methods may still work |

## After patching — call order

1. `RegisterUpdateGroupNamespace(assembly, ns)`
2. `RegisterUpdateGroup(assembly, id, localeKey)` for each id
3. Optional: `RegisterFormulaUtilityClass` + `RegisterFormulaRequiredUpdateGroups`
4. On gameplay mutations: `RefreshGroup` / `RefreshGroupByMask`
5. Optional: `SubscribeUpdateGroupRefresh(assembly, b, f, callback)` to react when WE (or another module) promotes an unfreeze for overlapping masks; `UnsubscribeUpdateGroupRefresh(assembly)` on unload

Do registration once when the world / mod is ready (same place you register templates/fonts).

## Obsolete attribute on WE side

WE marks `UpdateGroupBridge` with `[Obsolete(..., true)]` to discourage hard references. Your stub is a different type in `BridgeWE` (or your namespace) — that is intentional.
