# 02 — Update group ids

## Bit layout

A full update-group id is a `uint`:

```text
bits 31..16  namespace (ushort)
bits 15..8   feature family (WE convention)
bits  7..0   event within feature
```

`fullId = (ns << 16) | (feature << 8) | event`

- Write Everywhere owns **`ns = 0x0000`**.
- Your module claims a free **namespace** ushort, then allocates feature/event bits under it.

Hex display / locale keys use eight digits: `0x00AABBCC` (see `WEUpdateGroupIdFormatting` in WE).

## WE feature bands (ns `0x0000` only)

These bands describe **who owns the Refresh**, not “global vs entity”:

| Band | Features | Meaning |
|------|----------|---------|
| **Systemwide** | `0x00`–`0x0F` → ids `0x00000XXX` | NeverUpdating (`0x00`), calendar, locale, city, mods, simulation, Effects (`0x06`), … — WE observers / internal only |
| **Externally overridable** | `0x10`+ | Route, vehicle, building, company, road, name/mesh, … — WE still observes vanilla; **modules may Refresh** when they write outside those paths |

The bridge **blocks** module Refresh (exact + mask) for the systemwide band. See [07](07-when-to-refresh-builtins.md).

Your own namespace is unrelated to this split — pick any feature/event layout you like under your `ns`.

## Namespaces

Register once at startup (after bridge reverse-patch):

```csharp
WEUpdateGroupBridge.RegisterUpdateGroupNamespace(typeof(Mod).Assembly, YourNs);
```

| Rule | Detail |
|------|--------|
| Max namespaces | **4** per assembly |
| Forbidden | `0x0000` (WE); reserved bands `0xF452`–`0xF45F` and `0xF464`–`0xF46F` |
| Reserved by assembly name | `0xF450` → `AddressesCS2`; `0xF451` → `ExtendedTransportManager`; `0xF460` → `K45WE_PTVehicleModule`; `0xF461` → `K45WE_VanillaThemeOverride`; `0xF462` → `AddressesRoadMarkerBrPack`; `0xF463` → `WE_TFM` |

AddressesCS2 (`0xF450`) currently registers: `0xF4500101` RoadMarkerParams, `0xF4500201` HighwayRouteNaming, `0xF4500301` AdrNameAggregateMembership. Street house-number / edge-range signals also use WE overridable `BuildingAddress` (`0x00001201`); generated road names use city-wide `EntityDisplayName` (`0x00001501`).
| Collision | Second claimant for the same `ns` fails |

Pick a stable namespace for your product and keep it forever (saved layouts / docs may embed the ids).

## Registering a group

```csharp
const uint MyFuelPriceChanged = (YourNs << 16) | 0x0001; // example: feature 0, event 1
WEUpdateGroupBridge.RegisterUpdateGroup(
    typeof(Mod).Assembly,
    MyFuelPriceChanged,
    "0x" + MyFuelPriceChanged.ToString("X8")); // or your i18n key for the picker label
```

- The assembly must **own** the namespace bits of the id.
- Duplicate id registration is rejected (first wins).
- Locale key is shown in WE’s update-group picker — provide a real i18n entry when you ship UI-facing labels.

## Refresh overloads (subject optional)

This is **how** you call Refresh for a given signal — not a property of the WE `0x0X` / `0x1X` bands.

| Call | Use when | Bridge |
|------|----------|--------|
| No subject | Any layout listing the id should unfreeze | `RefreshGroup(ids…)` |
| With subject | Only layouts whose **TargetEntity** is the mutated entity | `RefreshGroup(subject, ids…)` |

Wrong overload:

| Mistake | Result |
|---------|--------|
| City-wide Refresh for a true per-entity signal | Over-unfreeze (usually acceptable but expensive) |
| Subject Refresh with wrong entity | Miss (layout stays frozen) |

For **your** groups: document which overload each id expects and stick to it. For **overridable WE** ids, follow the per-id notes in [07](07-when-to-refresh-builtins.md).

## Family mask (`ByMask`)

WE uses mask `0xFFFFFF00` to unfreeze all events that share the same ns+feature (top 24 bits):

```csharp
const uint FamilyMask = 0xFFFFFF00u;
uint featureBase = (YourNs << 16) | (feature << 8); // event bits 0
WEUpdateGroupBridge.RefreshGroupByMask(featureBase, FamilyMask);
// or with subject: RefreshGroupByMask(subject, featureBase, FamilyMask);
```

WE **rejects** `RefreshGroupByMask` when `f == 0`, when the mask would match `NeverUpdating` (`0`), or when `b` is in the **systemwide** band `0x00000XXX`. The bridge also drops exact Refresh of systemwide ids from modules.

> NOTE: The feature/event split on lower bits is WE’s own convention; under **your** namespace you may use any mask and any lower-bit layout.

## Built-in WE ids

Namespace `0x0000` catalog: `WEBuiltinUpdateGroups`. Modules may Refresh **overridable** (`0x1X`+) ids when they bypass WE observers — see [07](07-when-to-refresh-builtins.md). Modules **must not** register ids under `0x0000`.
