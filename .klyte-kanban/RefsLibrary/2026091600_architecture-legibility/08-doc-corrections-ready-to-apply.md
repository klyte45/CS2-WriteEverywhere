# Doc corrections — ready to apply

*Staged: 2026-09-16 · Status: **not applied** — the March 2026 bundle is untouched*

Verbatim replacement text for the documentation drift catalogued in [02-tier1-front-door-and-living-map.md](02-tier1-front-door-and-living-map.md). Copy-paste ready so the correction pass is mechanical.

**Why staged rather than applied:** the planning round settled on "annotate as historical and keep" for the March bundle, with this phase producing documentation only. Editing another research bundle's content is a judgement call that deserves an explicit go-ahead — the bundle is a dated snapshot, and rewriting its body partly defeats the purpose of dating it. The headers below are additive and non-destructive by design.

## Application order

| # | File | Change type |
|---|------|-------------|
| 1 | `2026033023_CodeStructureAnalysis/INDEX.md` | Insert header block |
| 2 | `.../04_OverallModStructure/01_DirectoryOrganization.md` | Insert header block + replace map block |
| 3 | `.../04_OverallModStructure/02_ImprovementOpportunities.md` | Insert header block + replace summary table + replace conclusion |

All three take an additive header. Only items 2 and 3 replace existing body text.

---

## 1. `2026033023_CodeStructureAnalysis/INDEX.md`

**Insert immediately after line 1** (`# Code Structure Analysis — March 30, 2026`):

```markdown
> [!IMPORTANT]
> **HISTORICAL SNAPSHOT — do not use for current-state facts.**
>
> Written 2026-03-30 against game **v1.5.6** and a codebase of **~120 mod files / ~25K LOC**.
> As of 2026-09-16 the mod targets game **1.6.\*** with **162 mod files / 23.4K LOC**, and the
> folder layout has changed (most notably `Templates/` is now a top-level folder, not a
> `Systems/` subfolder).
>
> **Still accurate and worth reading:** the pipeline deep-dives — formulae architecture and
> data flow, font processing pipeline, rendering end-to-end, and update-phase mapping.
>
> **Superseded:** every file/folder inventory, and the improvement recommendations
> (five of six have shipped — see `04_OverallModStructure/02_ImprovementOpportunities.md`).
>
> For current structure see `BelzontWE/ARCHITECTURE.md`, and for the 2026-09-16 audit see
> [2026091600_architecture-legibility](../2026091600_architecture-legibility/00-README.md).
```

No other change. The "Reference Information" block at the end already records the analysis date and game version correctly — it was never wrong, only unlabelled as historical.

---

## 2. `01_DirectoryOrganization.md`

### 2a. Insert after line 3 (the `> **Purpose**:` line)

```markdown
> [!WARNING]
> **The directory map below is out of date (2026-03-30).** Known errors: `Templates/` is a
> top-level folder, not a `Systems/` subfolder; `Bridge/` is the *outbound* API consumed by
> other mods, not a game-API adapter consumed by `Controllers/`; several file counts have
> grown. Corrected map: `BelzontWE/ARCHITECTURE.md`. Details:
> [2026091600_architecture-legibility/02](../../2026091600_architecture-legibility/02-tier1-front-door-and-living-map.md).
```

### 2b. Replace the map block (lines 7-28)

The corrected tree, verified 2026-09-16:

```markdown
```
BelzontWE/
├── Bridge/          [7 files]   Outbound reverse-patch API for OTHER mods
├── BuiltinFn/       [19 files]  Formula built-in static functions (reflection-discovered)
├── Commons/         [57 files]  Git submodule — Belzont.* shared framework
├── Components/      [13 files]  ECS component definitions
│   └── WETextData/  [13 files]  WETextData* component family + 6 value wrappers
├── Controllers/     [6 files]   UI binding layer
│   ├── Base/        [1 file]
│   ├── Data/        [4 files]   Per-component inspector binders
│   └── Library/     [3 files]   Font / atlas / mesh library UI
├── Enum/            [3 files]   Enumeration types
├── Font/            [1 + 26]    Font parsing, rendering, atlas management
│   ├── FileReader/  [7 files]   stb_truetype C# port
│   ├── Sprites/     [9 files]   WE texture atlases + VT upload
│   └── System/      [10 files]  Runtime glyph cache / atlas / layout jobs
├── i18n/            [4 files]   Localization data (en-US, pt-BR)
├── IO/              [12 files]  XML DTOs + formulae picker descriptors
├── Library/         [0 files]   IL post-processor marker folder
├── Mesh/            [4 files]   Mesh rendering interfaces & custom mesh library
├── Overrides/       [3 files]   Harmony patches for game systems
├── Properties/      []          Assembly metadata
├── Resources/       [1 file]    Embedded assets (default font)
├── Screenshots/     []          Marketing assets
├── Systems/         [13 files]  ECS systems (culling, rendering, spawn, cleanup)
├── Templates/       [12 files]  Template lifecycle — TOP-LEVEL since ~Sprint 001
├── Tools/           [2 files]   World picker tool
├── UI/              [2 files]   C# panel + editor tool registration
├── Utils/           [15 files]  Formulae compiler, atlas utils, XML extensions
├── WEModData.cs                 Settings & keybindings
└── WriteEverywhereCS2Mod.cs     Mod entry point
```
```

### 2c. Folder Responsibility Matrix — replace the `Bridge/` row

Current (dependency direction inverted):

```markdown
| **Bridge/** | Utils/ | Controllers/ | Adapt game APIs for mod consumption |
```

Replacement:

```markdown
| **Bridge/** | Utils/, Font/, Mesh/, Templates/ | *(nothing internal — consumed by OTHER mods via Harmony.ReversePatch)* | Outbound integration API. All classes static and `[Obsolete(…, true)]` to prevent hard dependencies. |
```

### 2d. Folder Responsibility Matrix — add the missing `Templates/` row

Insert after the `Systems/` row:

```markdown
| **Templates/** | Components/, IO/, Utils/, Font/, Mesh/ | Controllers/, Bridge/ | Template lifecycle: layout definition → live WE entities. `WETemplateManager` is partial across 7 files (~1,320 LOC). |
```

### 2e. Data Flow diagram

The mermaid diagram in the "Data Flow Between Folders" section predates the promotion and has no `Templates/` node. Either add `TEMPLATES[Templates/]` to the Logic Layer subgraph with edges `COMP --> TEMPLATES` and `TEMPLATES --> SYS`, or delete the diagram and point at `BelzontWE/ARCHITECTURE.md`. **Deleting is preferable** — a second maintained copy of the same diagram is exactly how this drift started.

---

## 3. `02_ImprovementOpportunities.md`

### 3a. Insert after line 3 (the `> **Purpose**:` line)

```markdown
> [!NOTE]
> **Five of these six recommendations have shipped** (verified 2026-09-16). Only
> Improvement 2 (consolidate value wrapper types) remains open. See the status column in the
> Summary table below before proposing any of this work.
```

### 3b. Replace the Summary table (lines 224-231)

```markdown
| ID| Improvement | Type | Effort | Impact | Status (2026-09-16) |
|---|------------|------|--------|--------|---------------------|
| 1 | Promote Templates/ to top-level | Folder move | Low | Medium — cleaner Systems/ | **Delivered** — `BelzontWE/Templates/`, 12 files |
| 2 | Consolidate value wrapper logic | Refactor | Medium | Medium — reduces duplication | **Open** — 6 `WETextDataValue*` structs remain |
| 3 | BuiltinFn registration pattern | Additive | Low | Low — documentation benefit | **Delivered** — `WEBuiltinAttributes.cs` |
| 4 | Sub-organize Controllers/ | Folder move | Low | Low-Medium — grows with time | **Delivered** — `Base/`, `Data/`, `Library/` |
| 5 | Centralize magic constants | New file | Low | Low — self-documenting | **Delivered** — `Utils/WEConstants.cs` |
| 6 | System dependency documentation | Comment | Very low | Medium — onboarding benefit | **Delivered** — `WriteEverywhereCS2Mod.cs:30-72` |
```

### 3c. Replace the Conclusion section

Current text asserts `~120 .cs files, ~25,000 LOC` and frames all six as pending.

```markdown
## Conclusion

*Original assessment (2026-03-30):* the mod's code organization was well-structured for its
then-current size (~120 .cs files, ~25,000 LOC). All six improvements were evolutionary rather
than urgent.

*Status update (2026-09-16):* the codebase is now 162 mod-own `.cs` files / ~23.4K LOC — file
count grew ~35% while total LOC stayed flat, reflecting the splitting and extraction work of
Sprints 001-015. **Five of the six recommendations have been delivered.** Improvement 2
(consolidate value wrapper types) is the only one still open; it is scoped as a follow-up
Kanban epic in
[2026091600_architecture-legibility/04](../../2026091600_architecture-legibility/04-formula-field-recipe.md),
which also documents why the duplication is load-bearing (Unity ECS constrains generic
`IComponentData`) and proposes tackling the controller-side binding boilerplate first.
```

### 3d. Improvement 1 — add a leading status line

Insert immediately under `## Improvement 1: Separate Systems/Templates Into Its Own Folder` (line 15):

```markdown
> **Delivered.** `Templates/` is a top-level folder as of ~Sprint 001. The "Current" tree below
> describes the pre-change layout and is retained for context only.
```

Apply the equivalent one-line marker under Improvements 3, 4, 5, and 6.

---

## Correction summary

| Target | Errors fixed |
|--------|-------------|
| `INDEX.md` | Stale game version (1.5.6), stale size claim (~120 files), missing historical label |
| `01_DirectoryOrganization.md` | 8 map errors, inverted `Bridge/` dependency, missing `Templates/` row, stale data-flow diagram |
| `02_ImprovementOpportunities.md` | 5 delivered recommendations presented as open, stale size claim in conclusion |

**Total: 16 corrections across 3 files.** None require touching product code.

## Verification after applying

- [ ] No `[!IMPORTANT]` / `[!WARNING]` / `[!NOTE]` block contradicts a measurement in [01-audit-ratings-and-project-map.md](01-audit-ratings-and-project-map.md)
- [ ] All relative links resolve (note the `../../` depth from `04_OverallModStructure/` versus `../` from the bundle root)
- [ ] `Templates/` appears as top-level in the map and has a responsibility-matrix row
- [ ] `Bridge/` is described as outbound in both the map and the matrix
- [ ] The five delivered improvements carry a status marker at both the section and summary level
- [ ] The pipeline deep-dive documents are left unmodified — they are still accurate
