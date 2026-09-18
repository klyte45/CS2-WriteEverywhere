**Start time:** 2026-09-17 21:26 -0300
# [0137] FNMAP-obs-0x00-Effects-DayNight-verification

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x00-effects.md
RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/00-README.md
BelzontWE/Systems/WEDayNightEffectObserverSystem.cs

## User Story

> Acting as **a WE developer**, I want **confirm DayNightEffect observer stays correct and NeverUpdating never gets an observer or EnqueueExact**, so that I **Effects remain the reference global poll pattern and NeverUpdating stays a no-op thaw target**.

---

## Background

Global observer task FNMAP-obs-0x00 (feature 0x00). Mostly verification: DayNightEffect already wired via WEDayNightEffectObserverSystem (interval 128, after LightingSystem PreCulling). NeverUpdating must never be enqueued. Settled: keep 128; no photo-mode playtest; reserve future Effects 0x02+ in catalog only; EnqueueExact(0) guard is convention only.

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] locale/ids for DayNight if needed
- [ ] feature-0x00-effects.md Settled table accepted
- [ ] Existing DayNight observer path known

---

## Acceptance Criteria / Definition of Done (DoD)

- [ ] WEDayNightEffectObserverSystem remains interval 128 after LightingSystem (PreCulling); edge-detect night threshold → EnqueueExact(DayNightEffect)
- [ ] NeverUpdating never enqueued by any WE observer
- [ ] Playtest: day↔night and load thaw DayNight layouts; photo-mode optional/manual only
- [ ] No new Effects event observers beyond DayNight; future 0x02+ reserved in catalog only
- [ ] Compile succeeds after user builds solution (if any code touched)

---

## Implementation Notes

1. Likely docs/playtest only — reference pattern for other G polls
2. Interval policy: 07-observer-placement/00-README.md
3. No FNMAP-03 required

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Accidental EnqueueExact(0) | low | Convention + code review; never treat 0 as thaw signal |

---

## Related Tasks

### Depends on

- #0134

### Is dependent for



### Is related to

- #0135

### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size S. Global. Order G0. Backlog N.
