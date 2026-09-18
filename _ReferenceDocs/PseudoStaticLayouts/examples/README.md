# Examples

| File | Purpose |
|------|---------|
| [WEUpdateGroupBridge.cs](WEUpdateGroupBridge.cs) | Copy into `YourModule/WEBridge/`. Stub signatures mirror `BelzontWE.Bridge.UpdateGroupBridge`. |
| [ModDoPatchesSnippet.cs](ModDoPatchesSnippet.cs) | ReversePatch wiring + sample register/refresh calls. |

After copying the stub, add `(typeof(WEUpdateGroupBridge), "UpdateGroupBridge")` to the same list as your other WE bridges.
