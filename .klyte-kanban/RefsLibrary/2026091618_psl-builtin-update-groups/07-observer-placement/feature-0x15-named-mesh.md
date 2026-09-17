# Feature `0x15` — Named entity / mesh cosmetics (observer placement)

**Task (future backlog):** `FNMAP-obs-0x15`  
**Depends on:** `FNMAP-03` (entity-scoped Refresh + domain buffer) · **also:** `FNMAP-obs-0x02` (`GameLocale`) for translated display names  
**Catalog:** [04-group-catalog.md](../04-group-catalog.md) · **Matrix:** [05-formula-to-groups.md](../05-formula-to-groups.md) · **Entity API:** [03-entity-refresh-api.md](../03-entity-refresh-api.md)  
**Docs only** — no product code in this pack.

## Events

| Enum (proposed) | Id | Scope | Domain entity | Hook | Placement verdict |
|-----------------|-----|-------|---------------|------|-------------------|
| `EntityDisplayName` | `0x00001501` | E | Named entity (arg to `GetEntityName`; apply `Controller` remap) | `NameSystem.SetCustomName` (+ global `GameLocale`) | **Harmony postfix** on `SetCustomName` → entity `EnqueueExact`; locale via `FNMAP-obs-0x02` |
| `MeshColorChannels` | `0x00001502` | E | Meshed entity (`MeshColor` buffer owner) | After `MeshColorSystem` writes / same update signals | **Observer `UpdateAfter<…, MeshColorSystem>`** mirroring vanilla update query (+ event fan-out) |

Both need **`RefreshGroup(Entity subject, …)`** from [03](../03-entity-refresh-api.md). Do **not** ship these observers before FNMAP-03 (global thaw would over-unfreeze city-wide).

**Update interval:** `EntityDisplayName` = Harmony (no interval). `MeshColorChannels` Updated/Event drain → **`GetUpdateInterval` = 1** (**special case** — one-frame tags; empty-query early-out). See [interval policy](00-README.md).

---

## Summary

- `WEUtitlitiesFn.GetEntityName` → `NameSystem.GetName(e).Translate()` (WE `NameSystemExtensions.Translate` resolves Custom / Localized / Formatted via `activeDictionary`). Custom renames go through **`NameSystem.SetCustomName`** only (no C# rename event). Localized strings also need **global** `GameLocale` (`0x00000201`).
- `GetMainMeshColor1/2/3` read `MeshColor[0].m_ColorSet.m_Channel0/1/2`. The **authoritative writer** is `MeshColorSystem.SetMeshColorsJob` (also applies enabled `CustomMeshColor`). Player SIP edits write `CustomMeshColor` + `BatchesUpdated` via `VisualCustomizeSection`; route recolor / renter changes fan in through `ColorUpdated` / `RentersUpdated` events.
- Domain binder ([03](../03-entity-refresh-api.md)): subject = entity passed to the formula (usually `TargetEntityEffective`); for names, mirror vanilla and remap with `Controller.m_Controller` when present.

---

## Formulae ↔ groups

| Method | Returns | Suggested groups | Domain |
|--------|---------|------------------|--------|
| `GetEntityName` | `string` | `EntityDisplayName`, `GameLocale` | Named entity arg |
| `GetMainMeshColor1` | `Color` | `MeshColorChannels` | Meshed entity arg |
| `GetMainMeshColor2` | `Color` | `MeshColorChannels` | Meshed entity arg |
| `GetMainMeshColor3` | `Color` | `MeshColorChannels` | Meshed entity arg |

Source: `BelzontWE/BuiltinFn/WEUtitlitiesFn.cs`; matrix [05](../05-formula-to-groups.md).

---

## `EntityDisplayName` (`0x00001501`)

### What changes

Displayed name string for an entity after `GetName` + `Translate`:

- Player / UI **custom** rename / clear
- Active localization dictionary changes (Localized / Formatted branches) → covered by **`GameLocale`**, not this observer
- Indirect GetName branches (brand, spawnable building, stop, citizen, …) when **components** change without `SetCustomName` — **out of scope for v1 automatic hooks**; pair with other feature groups or mod `RefreshGroup(subject, EntityDisplayName)` when those domains matter

### Vanilla / WE evidence (kcs2m + in-repo)

| Item | Location |
|------|----------|
| System | `Game.dll` → `Game/UI/NameSystem.cs` |
| Write API | `SetCustomName(Entity entity, string name)` (~L214) — remaps `Controller` → `m_Controller`; empty/whitespace clears `m_Names` + ECB `RemoveComponent<CustomName>` + `BatchesUpdated`; else sets `m_Names[entity]` + ECB `AddComponent<CustomName>` + `BatchesUpdated` |
| Storage | Private `Dictionary<Entity, string> m_Names`; marker `Game.UI.CustomName` (`Game/UI/CustomName.cs`, empty `IComponentData`) |
| Read API | `GetName(Entity, bool omitBrand = false)` (~L289) — same Controller remap; custom → `Name.CustomName`; else Localized/Formatted helpers |
| No C# event | No `onNameChanged` / similar on `NameSystem` |
| Call sites | `TitleSection.OnRename` (`Game/UI/InGame/TitleSection.cs` ~L48–51); `TransportationOverviewUISystem.SetLineName` (~L231–236); editor `WaterPanelSystem` |
| WE read | `WEUtitlitiesFn.GetEntityName` → `GetName(...).Translate()`; `BelzontWE/Commons/Utils/NameSystemExtensions.cs` |

### Recommendation

| Option | Verdict |
|--------|---------|
| Poll `CustomName` + compare strings | Weak — string lives in private dictionary; poll is late and incomplete for clear |
| Query `CustomName` + `BatchesUpdated` | Partial — catches apply frame but not alone enough for clear edge cases / ordering |
| **Harmony postfix `NameSystem.SetCustomName`** | **Preferred** — single choke point for all vanilla (and most mod) renames |
| Subscribe to a vanilla C# event | **Impossible** — none exists |

**Also required:** `FNMAP-obs-0x02` global `GameLocale` thaw so Localized/Formatted names update without per-entity rename. Do not try to entity-Refresh every named entity on locale change.

### Domain subject

```csharp
// Mirror NameSystem.SetCustomName / GetName
Entity ResolveNamedSubject(Entity e, EntityManager em)
{
    if (em.TryGetComponent(e, out Game.Vehicles.Controller c) && c.m_Controller != Entity.Null)
        return c.m_Controller;
    return e;
}
```

Freeze binder for `0x1501`: resolve formula arg the same way so thaw subject matches rename subject.

### Code sketch

```csharp
// Harmony — BelzontWE (sketch). After FNMAP-03 + enum expansion.
[HarmonyPatch(typeof(NameSystem), nameof(NameSystem.SetCustomName))]
static class NameSystem_SetCustomName_Patch
{
    static void Postfix(NameSystem __instance, Entity entity, string name)
    {
        if (entity == Entity.Null) return;
        var em = __instance.EntityManager;
        var subject = entity;
        if (em.TryGetComponent(entity, out Game.Vehicles.Controller controller)
            && controller.m_Controller != Entity.Null)
            subject = controller.m_Controller;

        // FNMAP-03 entity overload:
        WEUpdateGroupSystem.Instance?.EnqueueExact(subject, 0x00001501u);
        // Bridge: UpdateGroupBridge.RefreshGroup(subject, 0x00001501u);
    }
}
```

Registration: standard WE Harmony bootstrap (same as other patches). No special `UpdateAfter` phase for the patch itself; thaw still drains in `WEUpdateGroupSystem` EndFrame.

Optional thin system (only if Harmony is deferred):

```csharp
// Fallback sketch — weaker than SetCustomName postfix
public partial class WEEntityDisplayNameObserverSystem : GameSystemBase
{
    EntityQuery m_renamed; // CustomName + BatchesUpdated, Exclude Deleted

    protected override void OnUpdate()
    {
        using var entities = m_renamed.ToEntityArray(Allocator.Temp);
        for (int i = 0; i < entities.Length; i++)
            WEUpdateGroupSystem.Instance?.EnqueueExact(entities[i], 0x00001501u);
    }
}
// UpdateAfter EndFrameBarrier consumers / MainLoop — still misses clear-name path
// when CustomName is removed unless a second query tracks BatchesUpdated without CustomName.
```

### Alternatives rejected

| Alternative | Why |
|-------------|-----|
| Global `RefreshGroup(EntityDisplayName)` on rename | Over-thaws every layout listing the group |
| Only hook `TitleSection.OnRename` | Misses transport overview + editor + mods calling `SetCustomName` |
| Locale-only | Misses custom renames; Locale is a **separate** global id |

### Risks

- Mods that rewrite names **without** `SetCustomName` must call entity Refresh themselves (document in bridge / modding notes).
- Postfix runs before EndFrameBarrier applies `CustomName` ECB — acceptable: formulae re-read on thaw after barrier; subject Entity is already correct.
- Consist cars: always Refresh **controller** subject so layouts bound to controller match `GetName` remap.

---

## `MeshColorChannels` (`0x00001502`)

### What changes

`MeshColor` buffer channel colors (WE reads **index 0** only: `m_Channel0/1/2`).

### Vanilla evidence (kcs2m)

| Item | Location |
|------|----------|
| Buffer | `Game/Rendering/MeshColor.cs` — `IBufferElementData` `{ ColorSet m_ColorSet; }` |
| Channels | `Game/Rendering/ColorSet.cs` — `m_Channel0/1/2` (+ indexer) |
| Writer system | `Game/Rendering/MeshColorSystem.cs` — `SetMeshColorsJob` RW `BufferLookup<MeshColor>`; `ApplyCustomMeshColors` copies enabled `CustomMeshColor` |
| Custom override | `Game/Rendering/CustomMeshColor.cs` — enableable buffer; SIP `VisualCustomizeSection.TryEnsureCustomMeshColor` / `ApplyCustomMeshColorChanges` (~L85–106): enable + `BatchesUpdated` |
| Update query | `m_UpdateQuery`: (`MeshColor` + Any(`Updated`,`BatchesUpdated`,`Deleted`)) **or** (`Event` + Any(`RentersUpdated`,`ColorUpdated`)) |
| Fan-out | `FindUpdatedMeshColorsJob`: `RentersUpdated.m_Property` (+ `SubObject` recurse); `ColorUpdated.m_Route` → `RouteVehicle` / `LayoutElement` vehicles |
| Route color UI | `ColorSection` / `TransportationOverviewUISystem` emit `new ColorUpdated(route)` (`Game/Routes/ColorUpdated.cs`) |

WE does **not** read `CustomMeshColor` directly — only the post-`MeshColorSystem` `MeshColor` buffer. Observer must run **after** colors are applied.

### Recommendation

| Option | Verdict |
|--------|---------|
| Harmony only on `VisualCustomizeSection.ApplyCustomMeshColorChanges` | Incomplete — misses route color, renters, season/plant, tool overrides |
| Poll all `MeshColor` entities | Too expensive |
| **`WEMeshColorChannelsObserverSystem` after `MeshColorSystem`** | **Preferred** — reuse the same update query / fan-out subjects vanilla just rewrote |
| Family-mask global thaw | Wrong scope (E) |

Phase: register `UpdateAfter<WEMeshColorChannelsObserverSystem, MeshColorSystem>(…)` on the phase where `MeshColorSystem` runs (confirm at implement time via kcs2m / runtime; commonly rendering-adjacent). Enqueue is phase-agnostic; thaw remains EndFrame.

**v1 scope:** handle (1) `MeshColor` + `BatchesUpdated`/`Updated` entities as subjects, and (2) `ColorUpdated` / `RentersUpdated` event fan-out to the **meshed** entities (vehicles / property / subobjects), matching `FindUpdatedMeshColorsJob`. Plant season smooth passes are optional / band later if WE layouts ever bind plant mesh colors.

### Domain subject

- Formula arg entity that owns the `MeshColor` buffer (building, vehicle car, prop, …).
- For `ColorUpdated`: subjects are **vehicles** (and layout cars), **not** the route entity (route color itself is feature `0x10` / `RouteColor`).
- For `RentersUpdated`: subject = property (and subobjects that have `MeshColor`) — if a WE formula reads a subobject’s mesh color, domain row must be that subobject; binder uses formula arg.

### Code sketch

```csharp
// BelzontWE/Systems/WEMeshColorChannelsObserverSystem.cs (sketch)
using Game.Buildings;
using Game.Common;
using Game.Rendering;
using Game.Routes;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// After MeshColorSystem rewrites MeshColor, thaw MeshColorChannels (0x00001502) per subject.
    /// </summary>
    public partial class WEMeshColorChannelsObserverSystem : GameSystemBase
    {
        EntityQuery m_direct;   // MeshColor + Any(Updated, BatchesUpdated)
        EntityQuery m_events;   // Event + Any(RentersUpdated, ColorUpdated)
        BufferLookup<Game.Objects.SubObject> m_subObjects;
        BufferLookup<RouteVehicle> m_routeVehicles;
        BufferLookup<Game.Vehicles.LayoutElement> m_layout;
        BufferLookup<MeshColor> m_meshColors;

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            using (var ents = m_direct.ToEntityArray(Allocator.Temp))
            {
                for (int i = 0; i < ents.Length; i++)
                    ug.EnqueueExact(ents[i], 0x00001502u);
            }

            using var events = m_events.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < events.Length; i++)
            {
                var e = events[i];
                if (EntityManager.TryGetComponent(e, out RentersUpdated ru))
                {
                    EnqueueIfMeshed(ug, ru.m_Property);
                    EnqueueSubObjects(ug, ru.m_Property);
                }
                if (EntityManager.TryGetComponent(e, out ColorUpdated cu))
                    EnqueueRouteVehicles(ug, cu.m_Route);
            }
        }

        void EnqueueIfMeshed(WEUpdateGroupSystem ug, Entity subject)
        {
            if (m_meshColors.HasBuffer(subject))
                ug.EnqueueExact(subject, 0x00001502u);
        }

        void EnqueueSubObjects(WEUpdateGroupSystem ug, Entity owner) { /* recurse SubObject like FindUpdatedMeshColorsJob */ }
        void EnqueueRouteVehicles(WEUpdateGroupSystem ug, Entity route) { /* RouteVehicle + LayoutElement like vanilla */ }

        // SPECIAL CASE: Updated / BatchesUpdated / Event are one-frame.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
```

Registration sketch:

```csharp
updateSystem.UpdateAfter<WEMeshColorChannelsObserverSystem, MeshColorSystem>(
    /* same SystemUpdatePhase as MeshColorSystem — confirm at implement */);
```

Bridge / mod:

```csharp
UpdateGroupBridge.RefreshGroup(meshedEntity, 0x00001502u);
```

### Alternatives rejected

| Alternative | Why |
|-------------|-----|
| Observe `CustomMeshColor` enable only | Misses procedural / route / renter recolors that never touch custom buffer |
| Hook before `MeshColorSystem` | WE would re-read stale `MeshColor` |
| Global Refresh on any mesh change | City-wide over-thaw |

### Risks

- Duplicating `FindUpdatedMeshColorsJob` fan-out can drift if vanilla adds new event types — keep a comment + kcs2m re-check at implement.
- `Deleted` in vanilla query: prefer **not** enqueueing deleted subjects (thaw miss is fine).
- Season/plant `UpdateFrame` smooth path can rewrite many `MeshColor`s — do **not** subscribe to full `m_AllQuery` / plant band in v1 unless a concrete WE formula needs it.
- Overlap with `RouteColor` (`0x1004`): route UI fires `ColorUpdated` which updates **vehicle** mesh colors; layouts reading line color via a future route formula use `0x10`, layouts reading `GetMainMeshColor*` use `0x1502` with **vehicle** subject.

---

## Interaction with `GameLocale` (`0x00000201`)

| Change | Refresh |
|--------|---------|
| Custom rename (`SetCustomName`) | Entity `EntityDisplayName` only |
| Locale / dictionary rebuild | Global `GameLocale` only (covers all Localized/Formatted `GetEntityName` outputs) |
| Both in one session | Both fire independently — over-thaw OK |

`GetEntityName` annotations must list **both** ids ([05](../05-formula-to-groups.md)). Observer task `FNMAP-obs-0x15` does **not** implement locale; it **depends** on `FNMAP-obs-0x02` being present for correct name thaw under locale switches.

---

## Implementation checklist (`FNMAP-obs-0x15`)

1. Land **FNMAP-03** entity `EnqueueExact(Entity, …)` + domain binder for NamedMesh (`Controller` remap for names).
2. Expand enum / registration: `EntityDisplayName = 0x00001501`, `MeshColorChannels = 0x00001502` (FNMAP-01).
3. Annotate `WEUtitlitiesFn` formulae (FNMAP-02).
4. Harmony postfix `NameSystem.SetCustomName` → entity Refresh `0x1501`.
5. `WEMeshColorChannelsObserverSystem` after `MeshColorSystem` → entity Refresh `0x1502`.
6. Confirm `FNMAP-obs-0x02` ships for `GameLocale`.
7. Playtest: SIP rename building/line; SIP visual customize channels; line recolor (vehicle mesh); locale switch (translated names).

---

## Open questions (non-blocking for doc)

- Exact `SystemUpdatePhase` for `MeshColorSystem` at implement time (attribute search was noisy — confirm with kcs2m context / runtime before registering `UpdateAfter`).
- Whether v1 should Refresh **all** `MeshColor` buffer indices’ owners when multi-mesh entities change non-`[0]` slots (WE only reads `[0]` today — subject remains the entity).
- Whether destination formulae that call `GetEntityName` on a **different** entity than geometry need extra binder tests beyond TargetEntityEffective (covered by freeze-time domain rows in FNMAP-03).
