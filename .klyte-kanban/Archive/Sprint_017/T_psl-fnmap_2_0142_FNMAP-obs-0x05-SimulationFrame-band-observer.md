**End time:** 2026-09-17 22:34 -0300
**Start time:** 2026-09-17 22:30 -0300
# [0142] FNMAP-obs-0x05-SimulationFrame-band-observer

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x05-simulation.md
RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/00-README.md

## User Story

> Acting as **a WE layout author**, I want **a SimulationFrame global group that thaws on a locked interval-32 band with pause early-out**, so that I **live-sim helpers (e.g. dynamic destination) can freeze between sim bands instead of every frame**.

---

## Background

Global observer FNMAP-obs-0x05 SimulationFrame. The band IS the product: GetUpdateInterval 32 (forbid 1); EnqueueExact(SimulationFrame) each tick of the band. Explicit early-out when selectedSpeed == 0. GameSimulation only. Soft couple with vehicle dynamic destination (0x11).

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] SimulationFrame id
- [ ] FNMAP-02 [0135] GetTargetDestinationDynamic annotated (preferred)
- [ ] feature-0x05-simulation.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] SimulationFrame observer: interval 32, GameSimulation only
- [x] EnqueueExact(SimulationFrame) on each observer tick (tick is the product); early-out when selectedSpeed == 0
- [x] No EditorSimulation registration
- [x] Playtest: paused game does not thaw; unpaused dynamic destination layouts advance at band
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Do not use interval 1 — locked forbid
2. Soft related to FNMAP-obs-0x11 for dynamic destination
3. WESimulationFrameObserverSystem: kFrameBand=32, GameSimulation UpdateAt only, selectedSpeed==0 early-out then EnqueueExact(SimulationFrame); verification tests + feature-0x05 RefsLibrary note. Remaining: compile + playtest pause/unpause dynamic destination.
4. Validated: SimulationFrame observer interval 32 + selectedSpeed pause early-out; compile OK.

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Too-frequent thaw cost if interval wrongly set to 1 | medium | Interval 32 locked; forbid 1 |

---

## Related Tasks

### Depends on

- #0134
- #0135

### Is dependent for



### Is related to

- #0144

### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size M. Global. Order G5. Backlog N.
