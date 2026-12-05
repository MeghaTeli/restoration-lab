# Dev log — Day 01 — 2026-12-04

**Goal for today:** empty Unity 6 Universal 2D project under Git with LFS.

## Done

- Unity 6.3 LTS (6000.3.22f1) project `RestorationLab` created from the Universal 2D template.
- `.gitignore`, `.gitattributes` (LFS: png, wav, ttf, kra, psd) and `README.md` added; `git init` on `main`.

## Tomorrow

- Day 02: packages, folders, case data, validator and CI.

---

# Dev log — Day 02 — 2026-12-04

**Goal for today:** packages, folder layout, case data, validator and CI.

## Done

- Newtonsoft Json added; TDD folder layout created; case files, hall layout, tools and `.github/` copied.

---

# Dev log — Day 03 — 2026-12-04

**Goal for today:** pure-C# data layer (`RL.Core`, no engine references) and the first EditMode tests.

## Done

- `RL.Core.asmdef`, `Clues.cs`, `CaseModel.cs`, `CaseLoader.cs`, `CaseState.cs`.
- `RL.Tests.asmdef`, `TestCases.cs`, `LoaderTests.cs` (Day 03 version, no `HallLayoutTests` yet).

## Verification

- [x] Test Runner EditMode: 7/7 passed
- [x] Console: no errors

---

# Dev log — Day 04 — 2026-12-05

**Goal for today:** `CaseRules` decides every shard exactly like the Python validator; rules and parity tests.

## Done

- `CaseRules.cs`, `Feedback.cs`, `CaseRulesTests.cs`, `ParityTests.cs`.
- Player settings: Resizable Window on (Windows landscape target).

## Broke / surprised me

| Problem | Cause | Fix | Time lost |
|---|---|---|---|
| The guide's Step 6 swap (fit search before the modern-tool check) made no test fail | A shard with a modern tool never fits a slot, because benches only list ancient tools, so it still reaches the flag check | Moved the modern-tool check after the "store by shape" check instead | 10 min |

## Decisions (and why)

- Target is Windows only, landscape (desktop and laptop). The UI will use a 1920x1080 reference, not the guide's 1080x1920.

## Verification

- [x] Test Runner EditMode: 21/21 passed (Unity)
- [x] Parity proven: with the modern-tool check moved after the store check, 4 tests fail (`T3_ShardD_IsAForgery`, `Place_Forgery_IsRefusedWithToolClue`, `Store_Forgery_IsRefusedWithoutMistake`, `EveryCase_MatchesPythonValidator`); restored, all green.

## Interview note

> The parity test runs the C# rules and the Python validator's answers over every case, so a rule changed in one language and not the other fails the build.

---

# Dev log — Day 05 — 2026-12-05

**Goal for today:** the rest of Core (economy, iso maths, path finding, save model, progression, hall layout) and Gate G1.

## Done

- `Balance.cs`, `IsoMath.cs`, `GridPath.cs`, `SaveData.cs`, `Progression.cs`, `HallLayout.cs`.
- `LoaderTests.cs` back to the full version (with `HallLayoutTests`), `MathAndEconomyTests.cs` added.

## Gate G1

- [x] Test Runner EditMode: 35/35 passed (Unity)
- [x] Validator: `ALL CASES OK`
- [x] `RL.Core.asmdef`: noEngineReferences still true

---

# Dev log — Day 06 — 2026-12-05

**Goal for today:** all art, fonts and audio for the first playable build, with import settings applied by code.

## Done

- `RL.Editor.asmdef` (Day 06 version) and `SpriteImportRules.cs`.
- Kenney Dungeon, Library and Prototype packs (CC0) in `Assets/Art/Kenney/`. Tiny Dungeon and Furniture Pack left out on purpose (not isometric / different scale).
- `make_art.py` generated 31 UI sprites, 38 shard sprites, the placeholder artifact and 18 lab-robot frames.
- Fonts (Fredoka, Nunito, Lora), 17 sound effects, 2 music loops, `credits.txt`, `Licences/`, `LICENCES.txt`.
- `docs/hall_preview.png` rendered with `preview_hall.py`: identical to the guide's reference.

---

# Dev log — Day 07 — 2026-12-05

**Goal for today:** `RL.Presentation` assembly with `Game` (the one state owner), `SaveSystem`, `AudioManager`, `Palette`.

## Done

- `RL.Presentation.asmdef` (references Core, Input System, URP, uGUI) and folders `Systems`, `World`, `Player`, `Agents`, `UI`.
- `Palette.cs`, `SaveSystem.cs` (PlayerPrefs), `AudioManager.cs`, `Game.cs`.

## Decisions (and why)

- Kept PlayerPrefs saves: on Windows they live in the registry under the company/product name, survive restarts, and need no file handling.

## Verification

- [x] Console: no errors (RL.Presentation.dll compiled)
- [x] Test Runner EditMode: 35/35 passed

---

# Dev log — Day 08 — 2026-12-05

**Goal for today:** input, character animation, carried stack, camera, UI factory, case sheet and panels compile.

## Done

- `InputReader.cs`, `CharacterSprite.cs`, `CarryStack.cs`, `CameraFollow.cs`, `ArtifactArt.cs`.
- `UIFactory.cs`, `CaseSheet.cs`, `Panels.cs` (as in the guide for now).

## Decisions (and why)

- Windows landscape: keyboard (WASD/arrows, Space/E, Esc) and mouse-wheel zoom already work; the camera already uses a wider landscape view size.
- The case sheet and panels are laid out for a portrait phone. They will be reworked for 1920x1080 and built into the scene (visible in edit mode) once the HUD canvas exists (Day 09/10), when the layout can be seen.

## Verification

- [x] Console: no errors
- [x] Test Runner EditMode: 35/35 passed

---

# Dev log — Day 09 — 2026-12-05

**Goal for today:** stations, the player controller, visitors and staff compile.

## Done

- `Station.cs` and `CrateStation`, `BenchStation`, `PedestalStation`, `BoothStation`, `DeskStation`.
- `PlayerController.cs`, `PathWalker.cs`, `VisitorSpawner.cs`, `Staff.cs`.

## Decisions (and why)

- Edit-mode check: stations only switch sprites that already exist in the scene (placed by the Day 10 scene builder), so everything is visible in the Scene view. Only visitors are spawned at runtime, from a template saved in the scene.

## Broke / surprised me

| Problem | Cause | Fix | Time lost |
|---|---|---|---|
| `PedestalStation.cs(15,16): error CS0246: 'Light2D' could not be found` | In Unity 6.3 (URP 17.3) the 2D renderer classes moved into their own assembly, `Unity.RenderPipelines.Universal.2D.Runtime`; the guide was written for the older layout | Added that assembly to the references in `RL.Presentation.asmdef` (namespace is unchanged) | 5 min |

## Verification

- [x] Console: no errors after the asmdef fix
- [x] Test Runner EditMode: 35/35 passed
