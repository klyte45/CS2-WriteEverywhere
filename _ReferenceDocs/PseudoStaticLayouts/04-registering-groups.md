# 04 — Registering groups

Requires a working reverse-patched [WEUpdateGroupBridge](examples/WEUpdateGroupBridge.cs) ([03](03-bridge-setup.md)).

## 1. Claim a namespace

```csharp
public const ushort UpdateGroupNamespace = 0xA1B2; // pick your own stable ushort

public static bool TryRegisterPslNamespace()
{
    return WEUpdateGroupBridge.RegisterUpdateGroupNamespace(
        typeof(Mod).Assembly,
        UpdateGroupNamespace);
}
```

Returns `false` if the namespace is taken, forbidden, reserved for another product, or you already own four namespaces.

> NOTE: If you want to claim permanently a namespace for your mod without risk of being overwritten by someone's else module, you can talk with Klyte to him put a protection on that ID for you. You will need just to pass the dll name of your module.
>
> Examples of already claimed namespaces:
> - `0xF450` → `AddressesCS2`; `0xF451` → `ExtendedTransportManager`; `0xF452`–`0xF45F` forbidden
> - `0xF460` → `K45WE_PTVehicleModule`; `0xF461` → `K45WE_VanillaThemeOverride`; `0xF462` → `AddressesRoadMarkerBrPack`; `0xF463`–`0xF46F` forbidden (future WE modules) 

## 2. Define ids under that namespace

```csharp
public static class MyUpdateGroups
{
    // (ns << 16) | (feature << 8) | event
    public const uint StationBoardClock = (uint)(UpdateGroupNamespace << 16) | 0x000101u;
    public const uint FuelPriceTable    = (uint)(UpdateGroupNamespace << 16) | 0x000201u;
}
```

Keep a short public catalog in your mod docs so layout authors know which hex ids to tick in the WE UI.

## 3. Register each group

```csharp
static string HexKey(uint id) => "0x" + id.ToString("X8");

public static void RegisterPslGroups()
{
    var asm = typeof(Mod).Assembly;
    WEUpdateGroupBridge.RegisterUpdateGroup(asm, MyUpdateGroups.StationBoardClock, HexKey(MyUpdateGroups.StationBoardClock));
    WEUpdateGroupBridge.RegisterUpdateGroup(asm, MyUpdateGroups.FuelPriceTable, HexKey(MyUpdateGroups.FuelPriceTable));
}
```

### Locale keys

- The third argument is a **locale entry key** for the update-group picker label.
- Using `0xXXXXXXXX` matches WE builtins and works if you ship that key in your i18n (or rely on hex fallback UX).
- Prefer a namespaced key such as `yourModderSlug::yourMod.psl[fuelPriceTable]` if you already use that pattern.

## 4. Optional inventory

```csharp
var all = WEUpdateGroupBridge.GetRegisteredUpdateGroups();
// Dictionary<uint, string> — WE builtins + every module that registered
```

Useful for debug tools; not required for normal Refresh.

## Checklist

- [ ] Namespace claimed once after reverse patch succeeds  
- [ ] Every shipped id registered before layouts that use it are expected to freeze  
- [ ] Refresh overload documented per id (city-wide vs subject — [02](02-update-group-ids.md), [05](05-refreshing-groups.md))  
- [ ] Refresh calls wired on every write path ([05](05-refreshing-groups.md))  
