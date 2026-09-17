# Feature `0x13` — Company / trade cost (entity-bounded) observer / Refresh placement

*Part of pack `2026091618_psl-builtin-update-groups` → [00-README](00-README.md). Docs only.*

| Field | Value |
|-------|--------|
| Feature | `0x13` Company / renter trade cost |
| Scope | **E** (entity-bounded) — [02](../02-global-vs-entity-bounded.md), [04](../04-group-catalog.md) |
| Domain subject | Entity holding `Game.Companies.TradeCost` buffer (company / renter / storage / OC / rarely city) — [03](../03-entity-refresh-api.md) binder |
| Formulae | `WERenterFn.GetTradeCost*` — [05](../05-formula-to-groups.md) |
| Future board task | `FNMAP-obs-0x13` (**depends** `FNMAP-03` entity Refresh) |
| Vanilla research | kcs2m `Game.dll` (buildGuid `d124bec16c0748da9ebf48366d9c1d68`) |

**Blocked without FNMAP-03:** observers must call `RefreshGroup(Entity subject, …)` / `EnqueueExact(subject, …)`. Global Refresh would thaw every layout listing `CompanyTradeCost` city-wide.

**Update interval:** ChangeFilter observer → **`GetUpdateInterval` = 16** (locked — matches economy writer cadence; **≥ 2**, not default `1`). See [interval policy](00-README.md).

---

## Catalog events

| Enum | Id | Formulae | What changes |
|------|-----|----------|--------------|
| `CompanyTradeCost` | `0x00001301` | `GetTradeCost`, `GetTradeCost0`…`GetTradeCost4` | `DynamicBuffer<TradeCost>` slots (`m_Resource`, `m_BuyCost`, `m_SellCost`, `m_LastTransferRequestTime`) on the subject company |

`0x00001300` reserved (feature base). No other events in this band today.

---

## Summary recommendation

| Approach | Verdict |
|----------|---------|
| **WE system + `SetChangedVersionFilter(TradeCost)`** after economy writers | **Preferred.** No vanilla discrete event for trade-cost mutations. |
| **Banded poll of known `WEUpdateGroupDomain` subjects** | **Optional** if ChangeFilter over-fires or misses Clear paths in playtest. |
| **Harmony postfix on `EconomyUtils.SetTradeCost`** | **Avoid** — all hot paths call it from **Burst** jobs (`BuyJob`, `HandleExportsJob`, `HandleTransfersJob`, `TradeJob`, `StorageJob`). |
| **Harmony on each writer `OnUpdate`** | **Avoid** — brittle multi-target; ChangeFilter covers the same writes. |

Subject for Refresh = the **company entity whose buffer was written** (buyer, seller, source, destination, OC storage, etc.), not the building. Building ↔ company occupancy is `BuildingMainRenter` (`0x12`).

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

Domain at freeze: the **entity holding `TradeCost`** passed into `WERenterFn` (catalog / [03](../03-entity-refresh-api.md): company / renter).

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
| **FNMAP-03** | Entity-scoped `EnqueueExact` / bridge overloads + domain buffer |
| FNMAP-01 | Enum / register `CompanyTradeCost = 0x00001301` |
| (optional) FNMAP-obs-0x12 | Shared building→renter binding patterns; not a hard blocker |

---

## Open questions

1. **Exclude OC / city from ChangeFilter query?** Most WE signs bind processing/commercial renters; excluding OC+city reduces noise.
2. **Domain gate vs thaw all changed TradeCost entities?** Prefer domain-intersect once `WEUpdateGroupDomain` exists; until then ChangeFilter alone may over-enqueue (still OK if few Frozen members).
3. **Phase registration:** Exact `UpdateAfter` chain vs single late-`GameSimulation` / EndFrame pass after all economy Burst completes — confirm against WE’s existing update registration style.
4. **Slot vs resource semantics:** Should future builtins expose resource-keyed getters (vanilla style) so index shift is less of a Refresh hazard? Out of scope for observer, but motivates Refresh on Add.
5. **Clear-only paths** (`StorageCompanySystem` Clear): confirm ChangeVersion bumps for buffer Clear; if not, add optional subject poll for domain companies.
