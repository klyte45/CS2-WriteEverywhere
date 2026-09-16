# Commons `AssetPipeline` — namespace boundary fix

*Spec written: 2026-09-16 · Status: **not implemented** — design only · Target repo: `CS2-BelzontCommons` (submodule)*

The `Commons` submodule is a **shared** library used across Klyte mods, but 7 of its files declare a **WE-branded** namespace: `BelzontWE.Commons.Utils.AssetPipeline`. A second mod consuming Commons would have to write `using BelzontWE.Commons.Utils.AssetPipeline;` to use generic rectangle packing.

**Decision already cleared:** in scope for a future **code fix** in the submodule.

## Current state

`BelzontWE/Commons/` holds 57 C# files. Namespace distribution:

| Namespace | Files | Assessment |
|-----------|------:|------------|
| `Belzont.Utils` | ~30 | Correct |
| `Belzont.Interfaces` | 6 | Correct |
| `Belzont.Serialization` | 4 | Correct |
| `Belzont.Systems` | 2 | Correct |
| `Belzont.Overrides` | 1 | Correct |
| `Belzont.AssemblyUtility` | 1 | Correct |
| `BelzontCommons.Assets` | 1 | Slight outlier (`BelzontCommons` vs `Belzont`) but mod-neutral |
| `System.Runtime.CompilerServices` | 1 | `IsExternalInit` polyfill — correct by necessity |
| **`BelzontWE.Commons.Utils.AssetPipeline`** | **7** | **Wrong — mod-specific name in a shared library** |

### The 7 files

All under `BelzontWE/Commons/Utils/AssetPipeline/`:

| File | Lines | Purpose |
|------|------:|---------|
| `KMaxRectsBinPack.cs` | 468 | MaxRects bin packing; `Colossal.Serialization.Entities.ISerializable` |
| `KAtlasCacheFile.cs` | 281 | Atlas + packer state persisted to disk (`.we.bc7`) |
| `KAtlasBC7Utils.cs` | 155 | BC7 texture compression |
| `KVTPreprocessingUtils.cs` | 112 | Virtual-texturing preprocessing |
| `KGeometryHelper.cs` | 78 | Atlas geometry / UV / decal-cube helpers |
| `KSpriteInfo.cs` | 64 | Base sprite rect + metadata |
| `KTextureLoadingUtils.cs` | 46 | Texture load helpers |

Every type already uses the mod-neutral `K` prefix (`KMaxRectsBinPack`, `KSpriteInfo`) matching the rest of Commons (`KFileUtils`, `KTextureUtils`, `KMathUtils`). **Only the namespace is wrong** — the types were named correctly from the start.

## The intended namespace is already recorded in the code

Two compatibility shims in the mod state the intended target, and it is not the namespace that shipped:

```csharp
// Compatibility shim: all logic moved to Belzont.Utils.KMaxRectsBinPack (Commons).
public class MaxRectsBinPack : KMaxRectsBinPack
```
— `BelzontWE/Font/Sprites/MaxRectsBinPack.cs:3`

```csharp
// Compatibility shim: all logic moved to Belzont.Utils.KAtlasBC7Utils (Commons).
```
— `BelzontWE/Utils/WEAtlasBC7Utils.cs:6`

Both say **`Belzont.Utils`**. The extraction was meant to land there and the namespace declaration never followed. `KMaxRectsBinPack.cs:1` even opens with `using Belzont.Utils;`, which would become redundant once the type lives in that namespace.

This removes most of the design question: the fix is to finish a move that was already intended, and the comments become true instead of misleading.

## Related leakage (documentation only, no code change)

Three more WE references inside Commons. None justify a code change; the first two are helpful signposts.

| Location | Content | Action |
|----------|---------|--------|
| `KSpriteInfo.cs:12` | `/// The WE-specific CachedBRI render cache lives in the WE subclass WESpriteInfo.` | Keep — accurate and useful |
| `KVTPreprocessingUtils.cs:11` | `/// WE-specific upload, GUID generation, and tile-file management live in WEAtlasVTUtils.` | Keep — accurate and useful |
| `BasicIMod.cs:361` | Commented-out `//Options.OPTION[BelzontWE.BelzontWE.WriteEverywhereCS2Mod.WEModData.ToolReduceMovementStrenght]` | Delete — dead commented code, also carries the `Strenght` typo |

`Commons/_Prompts/*.md` (3 agent workflow prompts) reference `BelzontWE.sln` build commands. Out of scope: they are agent tooling, not library code.

---

## Recommended fix

**Rename the namespace to `Belzont.Utils.AssetPipeline`.** Keep the folder where it is.

| Option | Verdict |
|--------|---------|
| Rename to `Belzont.Utils.AssetPipeline` | **Recommended.** Matches the documented intent, keeps the sub-namespace that groups 7 related files, mod-neutral. |
| Rename to flat `Belzont.Utils` | Works and matches the shim comments exactly, but drops a useful grouping into an already 30-file namespace. |
| Move the folder into the mod repo | **Rejected.** The code is genuinely generic — rectangle packing, BC7 compression, texture loading. It belongs in Commons; only its label was wrong. |
| Leave as-is | **Rejected** by the cleared decision. |

### Risk assessment: low

The three things that could have made this dangerous do not apply.

**1. Disk cache format — unaffected.** `KAtlasCacheFile` uses hand-rolled `BinaryReader`/`BinaryWriter` with an explicit magic and version (`MAGIC = 0x37434257`, `FORMAT_VERSION = 3`, asserted in `WEAtlasCacheFileTests.cs:35-39`). Field layout is positional; no type or namespace name is written. Existing `.we.bc7` caches keep loading.

**2. Game save data — unaffected.** `KMaxRectsBinPack` and `KSpriteInfo` implement `Colossal.Serialization.Entities.ISerializable`, which is the game's structural interface (`Serialize<TWriter>` / `Deserialize<TReader>` with a `CURRENT_VERSION` constant). It writes fields positionally and does **not** embed assembly-qualified type names the way `BinaryFormatter` would. Verified at `KMaxRectsBinPack.cs:1-11`.

**3. Formula strings — unaffected.** Formulae resolve types by name from user-authored strings (see [06-tier3-optional-cleanups.md](06-tier3-optional-cleanups.md)), but no `K*` AssetPipeline type is formula-reachable: discovery requires a `public static` method whose first parameter matches a formula context type, and these are instance/utility classes outside `BuiltinFn/`.

Remaining risk is ordinary compile breakage in dependent repos, which is what the submodule pointer bump manages.

---

## Consumers to update

**13 files** reference the namespace. All are in *this* repo; the Commons change lands first, then the pointer bump.

### Inside Commons (8 references, 7 files)

The 7 `namespace` declarations, plus one using-alias:

```csharp
using HeuristicMethod = BelzontWE.Commons.Utils.AssetPipeline.KMaxRectsBinPack.FreeRectChoiceHeuristic;
```
— `KAtlasCacheFile.cs:6`

### Mod (`BelzontWE/`) — 9 files

| File | Reference |
|------|-----------|
| `Overrides/GameUIResourceHandlerOverrides.cs:3` | `using` |
| `Font/Sprites/WEAtlasesLibrary.cs:3` | `using` |
| `Font/Sprites/WETextureAtlas.cs:3, :18` | `using` + `HeuristicMethod` alias |
| `Font/Sprites/WERenderingHelper.cs:1` | `using` |
| `Font/Sprites/WESpriteInfo.cs:1` | `using` |
| `Font/Sprites/WEAtlasLoadingUtils.cs:1` | `using` |
| `Font/Sprites/MaxRectsBinPack.cs:1` | `using` (+ its comment becomes correct) |
| `Utils/WEAtlasVTUtils.cs:3` | `using` |
| `Utils/WEAtlasBC7Utils.cs:1` | `using` (+ its comment becomes correct) |

### Tests — 2 files

| File | Reference |
|------|-----------|
| `BelzontWE.Tests/Font/Sprites/WEAtlasCacheFileTests.cs:2, :8` | `using` + `HeuristicMethod` alias |
| `BelzontWE.Tests/Font/Sprites/AtlasOptimizationIntegrationTests.cs:5` | `using` |

---

## Execution plan

`Commons` is a **separate git repository** (`https://github.com/klyte45/CS2-BelzontCommons.git`), currently at `3698b647` on `heads/master`. The change spans two repos and must be ordered.

| Step | Repo | Action |
|------|------|--------|
| 1 | Commons | Change the 7 `namespace` declarations to `Belzont.Utils.AssetPipeline` |
| 2 | Commons | Update the `HeuristicMethod` alias in `KAtlasCacheFile.cs:6` |
| 3 | Commons | Remove the now-redundant `using Belzont.Utils;` where the new namespace makes it implicit |
| 4 | Commons | Delete the dead commented line at `BasicIMod.cs:361` |
| 5 | Commons | Commit and push to `CS2-BelzontCommons` |
| 6 | WE | Bump the submodule pointer |
| 7 | WE | Update the 9 mod `using` directives and 2 aliases |
| 8 | WE | Update the 2 test files |
| 9 | WE | Fix the two shim comments to name the real namespace (they will finally be accurate) |
| 10 | WE | **Ask the user to compile** (`.cursor/rules/build-workflow.mdc` forbids agent backend builds) |
| 11 | WE | Confirm the atlas test suite passes, especially `WEAtlasCacheFileTests` and `AtlasOptimizationIntegrationTests` |
| 12 | WE | Manually verify an existing `.we.bc7` cache still loads (format is unaffected, but cheap to confirm) |

### Coordination warning

Other Klyte mods consuming `CS2-BelzontCommons` will break at step 5 if they reference these types. Two of the reserved namespaces in the PSL research (`0xF450` AddressesCS2, `0xF451` ExtendedTransportManager) indicate sibling mods exist in this ecosystem. **Confirm with the user which other mods consume Commons before pushing**, and whether a transitional type-forward or a coordinated bump is needed.

This is the main reason the change is specced rather than executed here: it is a cross-repo action with blast radius outside this workspace.

---

## Acceptance criteria

- [ ] All 7 AssetPipeline files declare `Belzont.Utils.AssetPipeline`
- [ ] No file in Commons declares a namespace containing `BelzontWE`
- [ ] `HeuristicMethod` aliases updated in Commons (1) and WE (2)
- [ ] 9 mod `using` directives and 2 test files updated
- [ ] The two shim comments in `MaxRectsBinPack.cs` and `WEAtlasBC7Utils.cs` name the actual namespace
- [ ] Dead commented line removed from `BasicIMod.cs:361`
- [ ] `KSpriteInfo` / `KVTPreprocessingUtils` doc comments referencing WE subclasses **retained**
- [ ] Solution compiles (user-run)
- [ ] `WEAtlasCacheFileTests` and `AtlasOptimizationIntegrationTests` pass
- [ ] Existing `.we.bc7` disk cache loads without regeneration
- [ ] Submodule pointer bumped in WE
- [ ] Other Commons consumers identified and coordinated

## Effort estimate

| Item | Effort |
|------|--------|
| Commons rename (steps 1-5) | 30 min |
| WE consumer updates (steps 6-9) | 30 min |
| Verification (steps 10-12) | 30 min + user compile |
| Cross-mod coordination | Unknown — depends on how many mods consume Commons |
