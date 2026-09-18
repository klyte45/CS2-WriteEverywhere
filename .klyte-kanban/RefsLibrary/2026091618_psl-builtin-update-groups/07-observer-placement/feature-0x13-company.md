# Feature `0x13` — Company / trade cost (global band 1024)

*Part of pack `2026091618_psl-builtin-update-groups` → [00-README](00-README.md). Docs only.*

| Field | Value |
|-------|--------|
| Feature | `0x13` Company / renter trade cost |
| Scope | **G** — [02](../02-global-vs-entity-bounded.md), [04](../04-group-catalog.md) |
| Domain subject | N/A (layout-owner thaw unused for G) |
| Formulae | `WERenterFn.GetTradeCost*` — [05](../05-formula-to-groups.md) |
| Future board task | `FNMAP-obs-0x13` |
| Vanilla research | kcs2m `Game.dll` (buildGuid `d124bec16c0748da9ebf48366d9c1d68`) |

**Scope lock (2026-09-17):** Keep **`CompanyTradeCost`** as its own global group. Primary observer: `GetUpdateInterval` **1024** → `EnqueueExact(CompanyTradeCost)` on `GameSimulation` (pause early-out like SimulationFrame). Do **not** fold into `SimulationFrame`. Avoid city-wide E ChangeFilter as the primary path.

**Update interval:** **1024** (power-of-2; display-tolerant prices).

---

## Catalog events

| Enum | Id | Scope | Formulae | What changes |
|------|-----|-------|----------|--------------|
| `CompanyTradeCost` | `0x00001301` | **G** | `GetTradeCost*` | Trade cost slots — global thaw every **1024** sim ticks |

`0x00001300` reserved (feature base).

---

## Summary recommendation

| Approach | Verdict |
|----------|---------|
| **Global band observer `CompanyTradeCost` @ 1024** | **Preferred** |
| **Fold into `SimulationFrame`** | **Do not** — keep a dedicated id / slower cadence |
| **Global `RefreshGroup(CompanyTradeCost)`** | Optional rare / mod path |
| **ChangeFilter + entity Enqueue over all TradeCost** | **Avoid** as primary |
| **Harmony on `EconomyUtils.SetTradeCost`** | **Avoid** (Burst) |

Building ↔ company occupancy remains `BuildingMainRenter` (`0x12`).

---

## WE surface (in-repo)

```11:24:BelzontWE/BuiltinFn/WERenterFn.cs
        [WEFormula(typeof(TradeCost))]
        public static TradeCost GetTradeCost(Entity reference, Dictionary<string, string> vars) => ...
        public static TradeCost GetTradeCost0(Entity reference) => ... // buffer[0]
        // GetTradeCost1 … GetTradeCost4 → buffer[1]…[4]
```

- Reads `DynamicBuffer<TradeCost>` on `reference` (typically the company from `WEBuildingFn.GetBuildingMainRenter`).
- Index helpers use **buffer slot**, while vanilla `EconomyUtils.GetTradeCost` / `SetTradeCost` key by **`Resource`**. New `costs.Add` can shift slot indices → Refresh on any buffer mutate (including Add) is required for `GetTradeCost0`…`4`.

Domain at freeze: **none** for this G id. Formulae keep `RequiredUpdateGroups = CompanyTradeCost`; observer thaws globally on the 1024 band.

---

## Vanilla: `TradeCost` buffer

### Type (kcs2m `Game/Companies/TradeCost.cs`)

`IBufferElementData`: `m_Resource`, `m_BuyCost`, `m_SellCost`, `m_LastTransferRequestTime`.

### Who gets the buffer (prefabs)

| Prefab / archetype | Path |
|--------------------|------|
| `ProcessingCompany` | adds `TradeCost` |
| `StorageCompany` | adds `TradeCost` |
| `CargoTransportStation` | adds `TradeCost` |
| `OutsideConnection` | adds `TradeCost` |
| City entity | `CitySystem` migration / `AddBuffer<TradeCost>(m_City)` |

Serialization gap-fill: `RequiredComponentSystem` adds missing `TradeCost` on `ProcessingCompany`; `TradeCostFixSystem` RW-migrates existing buffers.

### Shared write helper

`EconomyUtils.SetTradeCost(resource, newcost, costs, keepLastTime, buyLerp, sellLerp)` (`Game/Economy/EconomyUtils.cs` ~266): update matching `m_Resource` row or `costs.Add`. This is the choke point for **value** writes — but not for `.Clear()`.

### Writers (SetTradeCost call sites)

| System | Job (Burst) | Interval | Subjects written |
|--------|-------------|----------|------------------|
| `ResourceBuyerSystem` | `BuyJob` **Burst** | `16` | Seller + buyer company buffers (skips OC seller sell-side / OC buyer in some branches) |
| `ResourceExporterSystem` | `HandleExportsJob` **Burst** | `16` | Buyer / seller / OC export partners |
| `StorageTransferSystem` | `HandleTransfersJob` **Burst** | `16` | Source, destination, **and city** `TradeCost` |
| `StorageCompanySystem` | `StorageJob` (+ helpers) **RW** | `64` | Storage / station / OC station companies; also `.Clear()` on some entities |
| `TradeSystem` | `TradeJob` **Burst** | `262144 / 128` (~128/day) | Outside-connection `StorageCompany` buffers from cached OC prices |
| `CitySystem` | managed deserialize | once | City buffer seed (version migration) |

Debug: `DebugSystem` can `.Clear()` TradeCost buffers — ignore for production observer unless needed.

**No** `Event` + `TradeCostUpdated`-style component found (unlike `RentersUpdated` for `0x12`).

### Readers (no Refresh)

Pathfind / AI / UI read-only: `BuyingCompanySystem`, `ResourcePathfindSetup`, `ResourceAvailabilitySystem`, `CommercialAISystem`, `ProfitabilitySection`, `DeveloperInfoUISystem`, happiness helpers, etc.

---

## Harmony vs ChangeFilter vs poll

| Approach | Why |
|----------|-----|
| **Harmony `EconomyUtils.SetTradeCost`** | Hot callers are Burst → postfix **does not run** on the real write path. |
| **Harmony multi-system `OnUpdate`** | Many systems; still need entity list of what changed → reinvent ChangeFilter. |
| **`EntityQuery` + `SetChangedVersionFilter(TradeCost)`** | Catches buffer writes/Clear from any system after last complete; subject = changed entity. Vanilla already uses this pattern (`CountHouseholdDataSystem`). |
| **Poll domain subjects** | Safer / cheaper if city-wide ChangeFilter is noisy (OC + city + every storage). Prefer intersect ChangeFilter results with known `WEUpdateGroupDomain` subjects for `0x1301`. |

---

## Recommended observer (design)

### `WECompanyTradeCostObserverSystem`

Register in `WriteEverywhereCS2Mod` on `SystemUpdatePhase.GameSimulation`, **after** the frequent writers (at least `UpdateAfter` relative to `ResourceBuyerSystem` / `StorageTransferSystem` / `ResourceExporterSystem`; also after `StorageCompanySystem` / `TradeSystem` when practical — or run at EndFrame / late simulation so all Burst jobs of the frame have completed).

```csharp
// Sketch — requires FNMAP-03 Entity overloads
public partial class WECompanyTradeCostObserverSystem : GameSystemBase
{
    EntityQuery m_changedTradeCosts; // TradeCost + SetChangedVersionFilter
    // Optional: exclude OutsideConnection / city if product decides WE never binds those

    protected override void OnCreate()
    {
        m_changedTradeCosts = GetEntityQuery(ComponentType.ReadOnly<TradeCost>());
        m_changedTradeCosts.SetChangedVersionFilter(ComponentType.ReadOnly<TradeCost>());
        // Prefer RequireForUpdate only when any Frozen membership exists (impl detail)
    }

    protected override void OnUpdate()
    {
        var ug = WEUpdateGroupSystem.Instance;
        if (ug == null) return;

        var entities = m_changedTradeCosts.ToEntityArray(Allocator.Temp);
        for (int i = 0; i < entities.Length; i++)
        {
            // Optional gate: only if subject appears in WEUpdateGroupDomain for 0x1301
            ug.EnqueueExact(entities[i], (uint)WEBuiltinUpdateGroups.CompanyTradeCost);
            // Bridge: UpdateGroupBridge.RefreshGroup(entities[i], CompanyTradeCost);
        }
        entities.Dispose();
    }

    public override int GetUpdateInterval(SystemUpdatePhase phase) => 16; // locked — match buyer/export/transfer; never 1
}
```

Thaw drain remains `WEUpdateGroupSystem` — observer only enqueues.

### Cost / noise notes

- OC + city trade costs change often via `TradeSystem` / `StorageTransferSystem`. **Intersect with domain subjects** once FNMAP-03 stores `WEUpdateGroupDomain`, or exclude `OutsideConnection` / city entity from the query if layouts never target them.
- Buy/sell lerps can rewrite costs frequently (interval 16). Entity Refresh + Frozen membership keeps work proportional to layouts that opted into `CompanyTradeCost`, not all companies.

### Mod Refresh

Other mods that mutate `TradeCost` without going through vanilla writers should call:

```csharp
UpdateGroupBridge.RefreshGroup(companyEntity, WEBuiltinUpdateGroups.CompanyTradeCost);
```

---

## Domain binder (FNMAP-03)

| Step | Rule |
|------|------|
| Resolve | Entity argument to `WERenterFn.GetTradeCost*` that has (or is expected to have) `TradeCost` |
| Typical chain | Building layout → `GetBuildingMainRenter` → company entity → store as domain for `0x1301` |
| Store | `WEUpdateGroupDomain` `{ GroupId = 0x00001301, Domain = company }` |
| Thaw | Condition `Subject == Domain` for matching group |

If the formula reads TradeCost on a different entity than the geometry target, binder must follow the eval-time entity graph (not assume building == company).

---

## Cross-feature

| Related | Interaction |
|---------|-------------|
| `BuildingMainRenter` `0x1202` | Occupancy change → new company domain on next freeze; does **not** replace TradeCost Refresh for price changes on the current company |
| City economy globals (`CityMoney`, …) | Separate; city `TradeCost` buffer is still entity-bounded under `0x1301` if a formula points at the city entity |

---

## Dependencies

| Task | Why |
|------|-----|
| **FNMAP-03** | Entity Refresh API (layout-owner thaw); not required for this G band |
| FNMAP-01 | Enum / register `CompanyTradeCost = 0x00001301` |
| (optional) FNMAP-obs-0x12 | Shared building→renter binding patterns; not a hard blocker |

---

## Open questions

**Settled (review — 2026-09-17 scope lock):**

| Topic | Decision |
|-------|----------|
| E vs G | **G** — keep dedicated id; not city-wide E observe |
| Primary path | Global observer **`CompanyTradeCost` @ interval 1024** |
| Fold into `SimulationFrame` | **No** — slower dedicated band |
| Dedicated ChangeFilter E observer | **Do not ship** as primary |
| Mod Refresh | Optional `RefreshGroup(CompanyTradeCost)` |

---
