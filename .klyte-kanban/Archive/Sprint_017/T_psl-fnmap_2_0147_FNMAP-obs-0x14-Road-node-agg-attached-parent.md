**End time:** 2026-09-18 00:56 -0300
**Start time:** 2026-09-18 00:54 -0300
# [0147] FNMAP-obs-0x14-Road-node-agg-attached-parent

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x14-road-net.md
BelzontWE/Systems/WENodeExtraDataUpdater.cs
BelzontWE/BuiltinFn/WERoadFn.cs

## User Story

> Acting as **a WE layout author**, I want **entity-scoped RoadNodeExtraData / RoadAggregation / AttachedParentNet Refresh hooks**, so that I **road/prop layouts thaw when node extra data, aggregation, or attached parent net geometry/composition changes**.

---

## Background

E Refresh FNMAP-obs-0x14 Road/net. E flex: EntityQuery observers OK. RoadNodeExtraData = inline EnqueueExact in WENodeExtraDataUpdater rebuild + 2B erase. RoadAggregation = UpdateAfter AggregateSystem (Mod2B). AttachedParentNet = Mod3 CompositionSelect + Mod4 Geometry. LHT stays city G.

---

## Definition of Ready (DoR)

- [ ] FNMAP-03 [0136] entity Refresh + road binders
- [ ] FNMAP-01/02 [0134]/[0135] road group ids + annotations
- [ ] feature-0x14-road-net.md Settled table accepted
- [ ] WENodeExtraDataUpdater / 2B paths known

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] RoadNodeExtraData: EnqueueExact(node) on WENodeExtraDataUpdater rebuild and on 2B erase
- [x] RoadAggregation: Modification2B observer after AggregateSystem; expand aggregate Updated → member edges; Harmony only if playtest misses
- [x] AttachedParentNet: Mod3 after CompositionSelectSystem + Mod4 after GeometrySystem; subject = parent edge; LHT not folded in
- [x] Interval 1 special for Updated/Created queries with empty early-out
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Subject for aggregation = edge not aggregate entity
2. Building fan-out remains in FNMAP-obs-0x12 (duplicate)
3. E hook lock: inline for RoadNodeExtraData; Harmony/write-path for Aggregation and AttachedParentNet — no Updated-query observers.
4. Shipped: RoadNodeExtraData inline rebuild+2B erase; WERoadAggregationObserverSystem after AggregateSystem; WEAttachedParentNetObserverSystem Mod3+Mod4. RequireAnyForUpdate. Stop for compile/playtest validation.
5. Validated. Closing with autoCommit whole-repo + RefsLibrary.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| 2B erase extra thaw vs stale frame before rebuild | medium | Settled: enqueue both rebuild and 2B |

---

## Related Tasks

### Depends on

- #0136
- #0134
- #0135

### Is dependent for



### Is related to

- #0145
- #0140

### Groups with

- FNMAP-obs-E

## Other Notes

Epic psl-fnmap. Size L. Entity. Order E14. Blocked on FNMAP-03. Backlog N.
