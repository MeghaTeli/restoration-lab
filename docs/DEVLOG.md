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

---

# Dev log — Day 10 — 2026-12-05

**Goal for today:** HUD, scene builder, first playable hall.

## Done

- `Hud.cs`, `VirtualJoystick.cs`, `RLMenu.cs`, `SceneBuilder.cs`, final `RL.Editor.asmdef`.

## Decisions (and why) — Windows landscape, visible in edit mode

- HUD canvas: reference 1920x1080 (guide: 1080x1920), match 0.5. Hall progress card moved top-right beside the pills; curator card, toast and side buttons moved up to fit 1080 high. Fits 1366x768, 16:10 and 4:3.
- Case sheet: three columns (case facts | slots | shard tray, clues, Flag/Store) instead of a stacked phone sheet. Tray cells 124x112 so 14 shards (E2) fit in 3 rows.
- Panels: centred column (60% wide) instead of full width; vibration toggle only on phones; how-to-play mentions mouse-wheel zoom.
- On-screen joystick only with a touchscreen.
- `Hud.BuildLayout()` and `CaseSheet.Build()` need no game state, so `SceneBuilder` saves a HUD preview (with sample numbers) and the hidden case sheet into the scene: the UI is visible in the Scene view without Play. At Play the preview is replaced.
- Editor camera starts at the landscape play size (4.2) so the Scene/Game view matches Play.
- `RLMenu` Set Up Project: Windows player settings (borderless full screen at native resolution, resizable 1920x1080 window, run in background, company name "Megha Teli"); WebGL and Android builds removed.
- `RL.Editor.asmdef` also references `Unity.RenderPipelines.Universal.2D.Runtime` (SceneBuilder uses `Light2D`, same Unity 6.3 change as Day 09).

## Visual pass (after first play)

First play looked blurry, dull and empty: orange placeholder blocks, one big bare floor, the player hard to spot, stations blending in, HUD covering the hall. Changes:

- **Sharper art:** `SpriteImportRules` v2. World art now has mipmaps (Kaiser filter) with trilinear filtering and BC7 compression; UI is uncompressed. Cause of the blur: 256 px tiles shown at ~128 px with no mipmaps, plus normal compression and a Game view scale below 1x.
- **No orange blocks:** Kenney stand-ins for unpainted Own: props (`StandIns` in `SceneBuilder.cs`, `STAND_INS` in `preview_hall.py`): stone columns as pedestals (artifact on top), decorated table as ticket booth, open chest as cash, candle stands as palms, wooden pile as dig mound. Your own art still wins once it exists.
- **Rooms:** half-walls with doorways between dig site, lab, office and the exhibit hall; bookcases, barrels, display cases, candle stands; a bordered exhibit floor with a red runner; the lab bench is a decorated table. Every station is still reachable (tests 35/35 and a reachability check).
- **Colour and light:** brighter neutral global light, warm point lights on candle stands, post-processing profile `Assets/Settings/HallPostFx.asset` (contrast, saturation, soft bloom, light vignette).
- **Player and stations stand out:** `PlayerHighlight.cs` — pulsing teal ring and a soft light on the player, gold ring under the station the action button refers to.
- **HUD:** smaller, semi-transparent cards (pills 228x62, hall card 420x92, curator 350x140), smaller action button, bubbles and coin pops.
- **Stations no longer blend in:** coloured floor markers under every station (`Tools/art/make_markers.py` → `Assets/Art/Markers/pad_WxH.png`, placed by `SceneBuilder.AddMarker`): orange crates, teal benches (faint until Bench 2 is bought), purple desk, green ticket booth, gold pedestals and cabinet. The lab floor is now pale blue-grey tiles (`Prototype:floor` tinted D5E2E4) so the wooden tables contrast with it.

## Modern museum look (props rendered from free 3D kits)

A torch-lit, fully furnished version was tried first (banners, candle stands, stone, palms); it looked cluttered and old-fashioned, so the hall is now a clean modern museum with far less decoration.

- **`Tools/art/render_props.py`**: a small numpy software renderer that turns OBJ models, and simple `box:` shapes, into isometric sprites with Kenney's exact camera (30° down, 45° turned, 256 px per tile, bottom-centre pivot at the front cell's bottom corner). Flat shading, 3x supersampling, textures or material colours, optional tints. No Unity needed. Every sprite and its size/turn/colour is listed in `Tools/art/props_spec.txt`; output `Assets/Art/Sprites/Rendered/`.
- **Look:** pale tiled floors with thin grout (stone lobby, oak gallery, blue-grey lab, concrete storage), white walls with grey skirting, low white partitions with oak caps, white plinths, glass vitrines, a white-and-oak reception desk with a teal stripe, white lab tables, an oak desk with a monitor, a white storage cabinet, cardboard boxes on pallets; Kenney Furniture Kit sofa, glass coffee table, potted plants and floor lamps. Coin pile (Quaternius) and dig mound (Kenney Graveyard rocks) kept.
- **New sprite kind `Art:name`** in the hall layout, for props, floors and walls: placed once per footprint like `Own:` (`LegendEntry.IsOwn` covers both). `SceneBuilder.RenderedTops` gives artifact heights on the plinth and showcase; `LightHeights` puts a soft light in each floor lamp.
- **Layout:** stations unchanged; decoration cut to 4 plants, 2 lamps, a gallery bench and a lobby sofa corner. New role `decor` = furniture with no job. Reachability re-checked (all stations reachable from the entrance; tests 35/35).
- **Spawn fix:** player, digger and courier started inside blocked cells; moved to free floor (3,6), (3,3), (7,6).
- **Light:** neutral global light 1.0; post-processing toned down (contrast 6, saturation 4, faint bloom, light vignette) and re-applied on every scene build.

## Hall I sprite pack v3 (Egyptian design) - current look

The modern version was replaced by the developer's own Hall I sprite pack v3 and its layout.

- 44 baked props in `Assets/Art/Kenney/Baked/Isometric/` (`Baked:<name>`, 4 facings, soft baked shadows) and multi-tile props in `Assets/Art/Sprites/Props/` (`Own:` ticket booth, workbench, large table, visitor bench, entrance sign). All rendered from CC0 Quaternius and Kenney kits by `Tools/art/make_sprite_pack.py`.
- `hall_egypt.txt` v3: dig site with crates, rubble and tools; plank lab with bookcases; gallery with sandstone columns, white pedestals with info stands, red Eye of Horus runner, obelisks, palms, braziers, wall torches and banners; lobby with market-stall ticket booth and "Preserve, Explore, Learn" sign. Same stations and coordinates; no dig mound (it was only a stand-in name). All 14 stations reachable, spawns on free cells, tests 35/35.
- Lights: `SceneBuilder.LightHeights` now matches sprite names without the facing suffix and adds a warm point light at every `candle_stand`, `wall_torch` and `brazier`. Global light 0.88, slightly warm; torch lights radius 1.8, intensity 0.55 (softer than the earlier torch-lit attempt).
- The modern layout is kept at `Tools/art/layouts/hall_egypt_modern.txt` (its sprites stay in `Assets/Art/Sprites/Rendered/`); copy it over `Assets/Resources/Halls/hall_egypt.txt` and rebuild the scene to switch back.

## Game UI rebuild (from the Game UI design PDF)
The hall stays exactly as the v3 pack left it; only the interface changed.
- HUD: dark glass pills for coins, rating and visitors (top-left), hall progress card (top-centre), curator request card with reward chips, side buttons for Journal, Upgrades (badge = upgrades you can afford) and Staff, a gold action button with a context line above it. World bubbles and the "shards in hand" tag use the same pills.
- Case sheet: full-screen dark sheet. Case file on the left (material, era, allowed tool marks, the forgery warning, mistakes), the artifact's slots stacked in the middle (slot width follows its shape; matching slots glow gold for the selected shard), shards on the bench and the selected shard's clue tiles on the right, with Place / Storage / Flag forgery.
- Upgrades: one panel with "Robot & lab" and "Staff" tabs, three-column cards showing what changes (6 → 8 and so on) and a gold price button when affordable.
- Case restored: new card (Game.CaseRestored event) with stars, mistakes / forgeries / hints, the artifact, and only rewards the game really gives.
- Left out on purpose: the phone layout (game is Windows landscape), ad buttons, a coin shop and level/hall screens that do not exist yet.

## Human cast v2 and the desert outside
- Characters: Maya (player), Omar (Digger), Leo (Courier), Sam behind the ticket booth, Dr. Nadia beside the upgrades desk and four visitor looks, each with their own 18 frames in `Assets/Art/Sprites/Characters/<who>/`. The colour tints on staff and visitors are gone (they coloured the skin too). The pack's generator scripts are in `Tools/art/people/`.
- Outside: no more dark void. `Tools/art/make_outside.py` writes `Assets/Resources/Halls/outside_egypt.txt`: a ring of sand 14 cells wide, a stone path out of the entrance lined with palms, four oasis patches, and scattered cacti, dry grass and sandstone rocks (only low ones near the open front edges so nothing hides the hall). Sprites come from the CC0 Kenney Nature Kit through `render_props.py` (`Tools/art/outdoor_spec.txt`; the renderer gained `material=!HEX` to replace a colour). The camera background is a warm haze. Preview: `docs/hall_preview_outside.png`.

## Day 11 fixes from play-testing
- Carried shards and artifacts now sit on the tray in the character's hands (front and back view, mirrored, bobbing with the walk), not above the head. Standing still while carrying keeps the tray pose instead of the empty-handed idle frame. Staff carry the same way.
- The placeholder artifact lost its floor shadow (it showed on the person when carried).
- HUD: smaller stat pills and a narrower Hall card, so the visitors pill is no longer covered on 16:10 laptop screens.
- `CaseReplayTests`: all 8 reference solutions and all 12 look-alikes checked in code (55 tests).

## Artifacts (guide Days 16-17)
- One artifact per case in `Assets/Resources/Artifacts/<id>.png`: Offering Bowl, Scribe's Palette, Heart Scarab, Votive Stela, Canopic Jar of Neferhotep, Cosmetic Jar, Ka Statue of Meryt, Twin Jars of Imsety and Hapy. Built from simple shapes in `Tools/art/artifacts_spec.txt`; `render_props.py` gained `lathe=` (turned jars and bowls), `ring=` (painted bands) and `ball=` (heads, scarab back). Preview: `docs/previews/artifacts.png`.
- They show on the carry tray, the pedestals (scale 0.9), the cabinet's middle shelf (scale 0.6) and the Case restored card. Pedestal and shelf now put the artifact's foot on the surface instead of 0.25 units above it.

## Shard art pass (guide Day 14)
- `Tools/art/make_shards.py` redraws the 24 shards as pieces of their part (a rim keeps its curved lip, a handle its loop, a crown its points, a face its eyes), broken out by a jagged fracture, with a darker broken edge, light from the top left and a crack. Still greyscale, tinted by material. `make_art.py` calls it and no longer overwrites the human cast.
- Marks are bolder, centred and dark blue, and the case sheet now draws them over the shard picture. Preview: `docs/previews/shards.png`.

## Sprite atlases (guide Day 18)
- `Restoration Lab > 3. Build Sprite Atlases` (`AtlasBuilder.cs`, also run by Build Windows) switches the project to Sprite Atlas V2 and writes three atlases in `Assets/Art/Atlases/`: World (only the Kenney, prop and desert sprites the scene uses, not whole packs), Characters (every frame of the cast) and UI_Shards (the Resources folders loaded at run time). Tight packing, no rotation, no compression, 4 px padding. Goal: under 150 batches in a full hall.
- Carry pose fix: the cast pack rotated both arms -78 degrees, which points them backwards, away from the tray (hands hidden behind the body from the back, one arm sticking out in front view). `Tools/art/people/make_people.py` now uses +78, and the carry frames of all nine characters were re-rendered (other frames unchanged). The tray itself did not move, so CarryStack's offsets still fit.

## Staff and visitors (guide Day 19)
- `StaffPathTests`: on the real Hall I layout the Digger, the Courier, visitors and the player can reach every station they use, with Bench 2 locked and bought; spawns are on free cells (60 tests).
- Staff never teleport: if a route ever fails, they wait 2 s and plan again instead of delivering in place.

## Economy, curator, Journal (guide Day 20)
- Curator payout moved into Core (`Curator.Claim`): it pays every request that is complete, in order, once each, and saves straight away. Before, a request that was already complete when the previous one paid out waited for the next action. `CuratorTests` replays Hall I: the three requests pay after T3, M2 and M2, each once, and the card then disappears (62 tests).
- Timed fresh run: `EconomyLog` writes `economy_run.txt` in the save folder with the play time, case and coins each time an upgrade first becomes affordable, a case finishes, something is bought or the curator pays. Reset progress starts a new file; reviewer mode is not logged. Settings has "Open economy run log" in the Editor and dev builds only.
- Journal toast now reads "New Journal entry: material. Open the Journal to read it."
- A case can be finished without flagging its forgery, so "Catch 2 forgeries" could stay at 0/2 forever on a finished hall. Once every case is done and every artifact is on display, any request left is retired unpaid and the card goes away. Checked on load too (64 tests).

## UI polish for Windows screens (guide Day 21, adapted from phones)
- The guide's phone sweep (notches, safe areas, portrait) does not apply: the game is Windows landscape. Instead the UI must fit desktops and laptops from 1366x768 to ultrawide.
- Canvas scaler: Expand instead of match 0.5. The full 1920x1080 layout always fits; 16:10 and 3:2 laptops get extra height and ultrawide gets extra width, instead of the layout being squeezed sideways (the old visitors-pill overlap on 16:10) or shrunk in height on 21:9.
- No text below 20 at the reference size (about 14 px on a 1366x768 laptop): the curator tag, bench caption, case-file labels and restored-card tile labels went from 18-19 to 20-21.
- `Restoration Lab > 4. Add Windows Screen Sizes` adds eight "RL ..." sizes to the Game view dropdown for the sweep. Checklist: `docs/QA_Day21.md`.
- Day 20 timed run result: with 1,000 start coins the Digger and Satchel 8 were affordable before T1, and the +2,000 curator payout after T3 made Magnifier, Bench 2, Courier and Satchel 10 all affordable at M1. Tuned in `Balance.cs` only: start coins 1,000 → 300 (Digger now needs T1–T3 tickets and the T3 forgery bounty), Courier 1,500 → 2,500 and Large satchel 2,400 → 3,000 (both need the M2 payouts). The run log now also records what the start coins buy at 0:00.

## Audio mix (guide Day 22)
- `AudioManager` mix table: one level per effect, so the sounds heard most (footstep, chime, register, UI taps) sit lower than rare ones (fanfare, unlock). Footsteps every 0.42 s instead of 0.38 s.
- Effects play on a pool of six sources. Before, the random pitch was set on the one shared source, which also bent any sound still ringing (a fanfare could slide in pitch when a footstep played). Repeated sounds vary by ±8 %, and the same sound is not started twice within 60 ms.
- The title card now plays `title_loop` (it was never used); Begin / Continue crossfades to the hall loop. Both loops were measured: no gap or click at the loop point.
- Settings are saved when any panel closes, so slider changes survive a forced close.
- New music (`Tools/audio/make_music.py`, made from maths, your own work): the old loops were a few held sine tones with no melody. Second version after "too sharp": melody and ney an octave lower, darker plucks, soft drum without noise ticks, highs rolled off above 2 kHz, peaks at -8 dB. Hall: 16 bars at 84 BPM in D Hijaz, a plucked oud tune with tremolo on long notes, bass on the roots, a harmonium drone, a frame drum in the maqsum rhythm, and in the second half a ney flute answer and the full rhythm; stereo with a stone-room reverb, ~46 s, wrapped so it loops without a seam. Title: the same tune at 72 BPM with oud and ney, no drums. `make_sfx.py` no longer overwrites the music.

## The first three minutes, autopilot and a hall that comes alive (guide Day 23, extended)
- Guidance lives in the game: Dr. Nadia, the curator, talks you through T1 in a speech card with her portrait (typewriter text, five progress dots), and `GuideMarkers` draws the way in the hall itself: a wave of golden lights along the walking path from Maya to the next station, a pulsing ring under it and a gold arrow above it. After the first display she sends you to the ticket booth, then steps back. The step comes from the save (`Onboarding.Next`, `OnboardingTests`).
- Autopilot (F5, F6 for 1x/2x/4x): Maya plays by herself with the real rules: walks the grid to the crates, delivers, opens the case and solves it shard by shard in the sheet (select, then place / flag / store, so every move is visible), carries the artifact to its pedestal, collects tickets and buys upgrades. Mentioned on the title card.
- Case sheet: the artifact's picture sits behind its slots as a ghost that fills in as pieces go back and glows when whole; each slot shows the missing piece's outline and mark, then the real shard once placed.
- Hall revival (`HallRevival`, `RevivalItem`, tagged by SceneBuilder): the number of artifacts on display (0-8) is the hall's stage. At 0 it is dim and cool with rubble along the walls and its furnishings missing (rubble stands in for solid pieces); each display clears rubble and brings things back with a pop and a line from the curator: carpets (1), banners and torches lit (2), palms and benches (3), braziers lit (4), the sarcophagus (5), obelisks (6), urns and vases (7), full golden light (8). The global light warms with every stage but never goes dark, because the desert outside shares it. The scene is saved finished, so edit mode shows the whole hall.
- Restoration board: the case sheet's middle is now the artifact itself, broken into its real pieces (`Tools/art/make_artifact_pieces.py` renders each artifact 4x sharper and cuts it top to bottom along jagged break lines, one piece per slot; the twin jars are split down the middle first; 56 files in `Resources/ArtifactPieces`). Missing pieces are dark gaps with a small label (shape · mark); gaps the selected shard has the shape for glow gold. Drag a shard from the bench onto a gap (or select it and click the gap): a right piece snaps in with a warm flash, a wrong one shakes red. The bench shows each shard as the piece it looks like (tinted when its material differs). When the last piece goes in, the whole artifact glows, stars fly out and RESTORED is stamped, then the Case restored card follows.
- Day cycle (`DayCycle`, 8 real minutes a day): dawn, morning, midday, evening, dusk, night. The light colour and brightness follow the time (blue but playable at night), flames burn brighter after dark and the desert sky turns navy. A pill beside the settings button shows the time of day; F7 skips ahead.

## Hall II, stage 1: the Roman wing and the corridor

- The museum layout is now 30 x 14 cells: Hall I (columns 0-13, unchanged), a two-cell corridor (columns 14-15,
  rows 10-11) and Hall II, the Roman wing (columns 16-29). `HallLayout` has `Width` and `Height` instead of `Size`,
  and the floor glyph `_` means "no floor" (the desert between the halls; never walkable).
- Hall II: white marble with a darker border and a terracotta checker in the middle, a pillar colonnade on the side
  facing Hall I instead of a wall, six plinths and two showcases (empty for now: its cases are stage 2), urns, an
  altar, benches, palms, a brazier, torches and banners, and a red runner from the corridor.
- The corridor has a rope gate (`HallGate`, layout role `gate`). It blocks the way until all 8 Hall I artifacts are
  on display; then the rope drops, `HallLayout.GateOpen` lets paths use the corridor and Dr. Nadia announces it.
  Walking up to it earlier tells you how many artifacts are left.
- The edge collider is traced round every floor cell, so it follows both halls and the corridor.
- `make_outside.py` keeps the desert off the new floor, leaves the gap between the halls as plain sand and moves an
  oasis that was where Hall II now stands. `preview_hall.py` draws wide layouts.
- Tests: the layout is 30 x 14; Hall II is unreachable with the gate closed and reachable with it open; the gap
  between the halls has no floor.

## Hall II, stage 2: the Roman cases

- Six Roman cases after the eight Egyptian ones (`"hall": 2` in the case file): R1 Portrait Bust of Livia (marble),
  R2 Wine Amphora (terracotta), R3 Bronze Statuette of Mercury, R4 Glass Perfume Flask, R5 Oil Lamp of Fortis and
  R6 Mosaic of the Seasons (Expert). New vocabulary: materials marble, bronze, terracotta and glass; styles AUG-A
  (Augustan), FLA-B (Flavian), SEV-C (Severan); hand tools iron chisel, casting file, potter's wheel, blowpipe and
  clay mould; marks laurel and letters. `rl_validate.py` knows them and `expected.json` has all 14 solutions.
- A hall's cases start only when every artifact of the halls before it is on display (`Progression.HallOpen`), the
  same rule that drops the rope gate.
- Hall II has its own workshop at the back: a crate and the Roman workbench. Stations carry their hall; crates and
  benches only work for cases of their own hall, and say where to go otherwise. The Digger, the Courier, the
  autopilot and the guide all go to the hall of the current work (`Game.WorkHall`).
- Displays are grouped by the case file's `display`: Hall I's pedestals and cabinet, Hall II's 4 plinths and 2
  showcases (`Progression.DisplayOrder`, `PedestalStation.group` / `Accepts`). Visitors walk through the corridor
  to look at Roman pieces once they are on show.
- Dr. Nadia guides the first Roman case step by step, like the first Egyptian one (`Onboarding` per hall,
  `SaveData.toured`). The hall card on the HUD switches to "HALL II · ANCIENT ROME" with its own count.
- Art: the six artifacts are box/lathe models in `artifacts_spec.txt` (hall sprites in `Resources/Artifacts`, broken
  pieces for the board in `Resources/ArtifactPieces`); `make_shards.py --marks=laurel,letters` draws the new marks.
- Tests: `HallTwoTests` (cases and displays match the layout, cases wait for Hall I, displays fill per kind, the
  Roman guide, every Hall II station reachable through the corridor). Path tests load the layout with the gate open.
- Fix: shards left in the satchel after a case could block the game. The autopilot would not buy Bench 2 with
  full hands (it stood at the booth collecting coins forever at E2), and a player holding spare shards could not
  pick up a finished artifact. Now the autopilot delivers shards the bench still needs first and buys Bench 2 as
  soon as it has the coins; taking an artifact sends spare shards back to storage (`Game.SpareShards`,
  `Game.CanTakeArtifact`).

## Hall II, stage 3: the dig, the wash basin and night tours

- **Excavation yard.** The museum is now 30 x 19: a 10 x 5 yard of packed earth opens off the front of Hall II
  (columns 18-27, rows 14-18) with two roped-off dig pits and tools lying around. Roman shards no longer come in a
  crate (Hall II's crate is gone): press at a pit to dig; every `Balance.DigStrokesPerFind` (2) strokes turn up
  `ShardsPerFind` (2) muddy shards. The pit jolts on each stroke and shows "Digging 1/2".
- **Wash basin.** Beside the Roman workbench. Muddy shards (`SaveData.carriedDirty`, drawn brown on the tray and
  in the carry tag) must be washed before the bench takes them; one press washes them all. The satchel limit counts
  clean and muddy together (`Excavation.Carried`). Hall I is unchanged: its crates hold clean shards.
- **Night tours.** A lantern by the entrance. After dark (`DayCycle.IsNight`), with 3 or more artifacts on display,
  press it: three visitors follow your footsteps to up to 4 displays (`NightTour.PickStops`: spread over everything
  on show, always including the newest). The next stop glows, has a purple bubble and the golden trail points to
  it. Each stop pays 100 in tips; all stops pay a 300 bonus and +0.1 rating. One tour a night (`DayCycle.Day`);
  at dawn the group goes home and you keep the tips.
- The Roman guide has six steps (dig, wash, deliver, open, pick up, display); the dots on the guide card follow
  the hall (`Onboarding.StepCount(hall)`, `Number(step, hall)`).
- The Digger digs at a pit, washes at the basin and carries the shards to the Roman bench. The autopilot digs,
  washes, and runs a tour every night.
- Art: `dig_pit`, `wash_basin` and `tour_lantern` are `box:` models in `Tools/art/props_spec.txt`; the yard is kept
  clear of desert props by `make_outside.py`. Sounds: `dig.wav` and `splash.wav` from `Tools/audio/make_sfx.py`.
- Tests: `StageThreeTests` (digging, washing, old saves, the Roman guide, tour stops and pay) and a Digger path test
  pit -> basin -> Roman bench; the player can reach every station including the new ones.

## Performance and build size (guide Day 24, adapted for Windows)

The guide's Day 24 is about an Android phone, WebGL and a Play Store signing key; the game is for Windows, so the
same idea is applied there: measure first, then fix the biggest item. Checklist: `docs/QA_Day24.md`.

- **Measuring:** `PerfOverlay` (F3) shows fps, the worst frame of the last 2 s, garbage per frame, batches,
  SetPass calls and memory (Unity's ProfilerRecorder: Editor and Development builds), and writes a line to
  `perf_run.txt` every 10 s. New menu item **Build Windows (Development, for F3)**.
- **Per-frame garbage removed:**
  - each of the 12 displays rebuilt its list of shown artifacts twice a frame: `Game.DisplayOrder` now keeps it
    until something new goes on display;
  - every path search rebuilt the 30x19 walkable grid: `HallLayout.Walkable` shares one per gate/bench state;
  - HUD: the action button, context line and station bubbles are rebuilt 10 times a second or when the station
    in reach changes (positions still every frame); no `ToList`/LINQ in per-frame loops; the carry tag and the
    bench case card change their text only when the numbers change;
  - a new one-sprite array per carrying character per frame, the day-cycle part name (LINQ) and the autopilot
    label are gone.
- **Build size:** the Windows build now uses Medium code stripping, with `Assets/link.xml` keeping the game's own
  assemblies whole (the save and case files are read by reflection). Every build writes `size_report.txt` with its
  size on disk and the 40 biggest assets. Baseline before this: 156 MB (textures 50 MB, managed code 34 MB).
- Tests: `PerformanceTests` (the shared walkable grid follows the gate and matches a fresh one).

## Endless play: commissions, staff levels, cleaners, and a new Settings panel

From play-testing: Hall I went silent once it was finished, staff could not be improved, and the Settings
sliders were broken. The game is now an endless idle-arcade loop that staff can run on their own.

- **Commissions** (`Core/Workshop.cs`). Once a hall is fully restored, its bench (Bench 1, the Roman workbench)
  takes collectors' commissions forever: bring 4 shards (Hall I crates; Hall II dig and wash), restore it (each
  press adds 2 of 10 work, or a Restorer works on their own), take the piece and sell it at the ticket booth
  (Hall I 400, Hall II 650, up to +20% with a 5-star rating). Up to 3 finished pieces wait on the bench. Pieces
  are named after the hall's own artifacts in rotation. The bench bubble shows "Commission 40%" / "2 ready to sell".
- **Staff** (`Staffing`, `Agents/Staff.cs`): limited hires and training.
  - Digger: shards for the current case and for commissions (takes turns when both need them).
  - Courier: artifacts to their display, then commission pieces to the booth.
  - Ticket clerk (new): Sam collects the booth every 10 s.
  - Cleaners (new, up to 2): sweep up litter.
  - Restorers (new, one per finished hall): work on that hall's commissions.
  - Every role trains from level 1 to 5, each level +25% speed (walking and working); training cost doubles
    per level. New people are in the scene from the start and hidden until hired.
- **Litter** (`LitterManager`): visitors sometimes drop litter at a display. Each piece costs 2.5% of visitors
  (never below 70%), shown in the visitors/min pill. Sweep it yourself (the action button; litter never takes
  the button from a station) or hire cleaners.
- **Staff panel**: a card per role with hires (e.g. "1 of 2 hired"), level pips, speed, what they do, and Hire and
  Train buttons. Restorers unlock when their hall is fully restored.
- **Settings**: rebuilt in sections: Sound (music and effects sliders with percentages; the old sliders' fill kept
  a 100x100 default size and covered the labels), Display (full screen, performance panel), Play (autopilot,
  staff), Help (how to play, a new Controls page, credits), For testing (Editor and development builds only:
  reviewer mode, logs, save folder), and Reset.
- Autopilot keeps the workshops going after the last hall, sells pieces, sweeps litter and trains staff.
- Tests: `EndlessTests` (workshop opening, shards and work, the shelf, piece rotation, prices, training and limits,
  litter, old saves); staff start cells in `StaffPathTests`.

## Day 25: QA pass 1 (Windows)

The guide's three platforms (Editor, WebGL, Android) became Editor, Release build on the desktop, Release build on
the laptop. `docs/QA_Day25.md` is the QA Test Plan rewritten for keyboard, mouse and window sizes, plus new rows
for the dig yard (DG-01), the ticket clerk and training (SF-04/05), endless play (EN-01..07) and Settings (UI-05).
Results go in `docs/QA_Day25_results.csv`, one column per platform.

Checked before touching Unity: 98 tests pass, the validator passes all 14 cases, no unused-pack files, no keystore.
Three failures for Day 26:
- P1 BL-01 (#16): F7 (skip to the next part of the day) works in Release builds.
- P1 AS-04 (#17): the in-game credits name 3 Kenney packs; LICENCES.txt has 7 kits plus Quaternius.
- P2 AS-04 (#18): LICENCES.txt still asks to confirm the Bfxr2 terms, and does not list dig.wav and splash.wav.

## Day 26 (started): fixes for #16, #17, #18
- #16: F7 only skips the time of day when `Debug.isDebugBuild` (Editor and development builds).
- #17: credits.txt now lists all seven Kenney kits and the Quaternius props, matching LICENCES.txt.
- #18: LICENCES.txt records the Bfxr terms (full rights, any use) and lists dig.wav and splash.wav.
- Panels scrolled about 1 px per mouse-wheel notch (ScrollRect default sensitivity 1). Every modal now uses 60
  (about one row per notch) and clamps at the ends instead of bouncing.

## Day 27 prep: blind playtest kit (Windows)
- `Systems/PlaytestLog.cs`: started with `-playtest` (the build now has `Start playtest.bat` next to the exe) or
  Settings > For testing > Playtest log. Writes `playtest_<date>_<time>.txt` in the save folder: the first-shard /
  first-case / first-display times, every case (stars, mistakes, hints, minutes), every refusal and message, the
  panels opened, and each hesitation (15 s standing still, with what was in reach; 60 s on the case sheet without a
  try). At 20 minutes the game thanks the player; closing adds a summary. It never changes the game.
- `docs/Playtest_Day27.md`: the session script, the form (PC version), what each log line means, and the summary table.

## Day 28: release candidate 1.0.0
- Version 1.0.0: `RLMenu.Version` is stamped into Player Settings by Set Up Project and by every build; Settings
  shows "Restoration Lab 1.0.0" at the bottom (and "(development)" in debug builds); the playtest log quotes it.
- `docs/Smoke_RC1.md`: the 10-minute smoke test on desktop and laptop, and Gate G5. Open P0/P1 issues: 0.
  Tests 98/98, validator ALL CASES OK. The Day 27 playtest fixes come in before the tag.

## Day 29 prep: itch.io (Windows)
The guide publishes WebGL and Android too; this game is Windows only, so Day 29 is one itch.io page with a download.
- `Tools/art/make_store_art.py` makes `docs/Store/app_icon.png` (canopic jar on teal, 512x512), `itch_cover.png`
  (630x500) and `itch_banner.png` (1260x300) from the hall render, the 4x jar render and Fredoka.
- The icon is the .exe and window icon (`Assets/Art/Icon/app_icon.png`, set by Set Up Project and every build).
- **Build Windows** now also writes `Builds/RestorationLab-1.0.0-windows.zip`: the game only (no `_DoNotShip`
  debug folder, size report or playtest launcher).
- F12 saves a screenshot to `Pictures\Restoration Lab` (for the store screenshots; players can use it too).
- The Controls page lists F7 only in debug builds (it does nothing in Release, #16).
- `docs/Store/itch_listing.md`: files, screenshot list, short and full description, page settings, checklist.
- First 1.0.0 build: 296 MB (40 MB zipped). size_report.txt: the Characters atlas was 131 MB, World 33 MB,
  UI_Shards 25 MB, all uncompressed RGBA (180 character frames packed at their full 256x512). The atlases now use
  BC7 on Windows (AtlasBuilder), about a quarter of the size; the rebuild's size_report shows the new total.
- Rebuilt with BC7: **158 MB** on disk (was 296), **36 MB** zipped. Characters 32 MB, World 8 MB, UI_Shards 6 MB.

## Collectors, storeroom, reaction clouds, closed when dirty (before RC1)
From play-testing: someone should come for the finished pieces, with a cloud showing what they want; a storeroom
for spare pieces; visitors should show how they feel; and a dirty museum should stop getting visitors.
- **Collectors** (`Agents/Collector.cs`, `CollectorManager`): once a hall takes commissions, a collector walks in
  at most every 50 s (two at a time), waits on a gold counter mat by the ticket booth (`c` in the layout,
  `CounterStation`) with a thought cloud of the piece they want and a patience bar (150 s). Hand it over and they
  pay (same price as before); if you do not have it, the bench makes that piece next (`WorkshopSave.next`).
  They leave cross if nobody brings it; nothing is lost. The booth no longer buys pieces.
- **Storeroom** (`StoreroomStation`, the tall shelves in the Hall I workshop): holds 8 finished pieces. Store
  what you finish; take out the one a collector wants. Bubble: "Storeroom 3/8", gold "Collector's piece!".
- **Courier**: brings a waiting collector their piece (storeroom or bench), otherwise moves finished pieces from
  the benches to the storeroom. **Autopilot** does the same, and sweeps first when the museum is closed.
- **Thought clouds** (`UI/Clouds.cs`, art by `Tools/art/make_bubbles.py`): collectors' wishes; visitors' heart,
  smile or wow at a display, a frown next to litter, an angry face when turned away, a coin when a collector is paid.
- **Litter grows with visitors**: every third look at a display leaves a piece (was a 30% chance). At 8 pieces
  the museum **closes for cleaning** (no new visitors, no tickets, the booth says "Closed: sweep up!", the pill
  says "Closed"); it opens again at 3 or fewer. Cleaners sweep whatever appears.
- Tests: `CollectorTests` (7): storeroom, wishes, ordering the wish next, bench takes the wanted piece, closing
  and reopening, old saves. 105 tests pass.

## First-time guidance for everything new
Feedback: "as a first time user I should be guided for all new things". Dr. Nadia's card and the golden floor
trail (the first-case guide) now also lead the player through each new thing the first time (`Core/Tips.cs`,
`Hud.CurrentTip`), worked out from the save every frame; only "done" is saved (`SaveData.tips`):
- **Collector orders**, step by step until the first sale: bring 4 shards (wash them in Hall II), lay them on
  the bench, restore, pick the piece up, store it, take out the wanted one, hand it to the collector, or wait
  for one. Quiet while a case is being worked on, unless a piece is in hand or a collector is waiting.
- **Litter**: the first piece on the floor (until you sweep once or hire a Cleaner).
- **Closed for cleaning**: every time, pointing at the nearest litter.
- **Night tour**: the first night a tour can start, pointing at the lantern.
- **Staff**: after the first sale, points at the Upgrades desk (until it is opened).
- Tests: `TipsTests` (5). 110 tests pass.

## Tidier visitors, roomier Hall I
Feedback: not every visitor should make the floor dirty, and the hall was cramped to walk through.
- **Litter**: only about 1 visitor in 4 (`Balance.LitterbugChance`) drops a single piece somewhere on the way;
  the rest are tidy. Before, every third look at a display left a piece (about 2 in 3 visitors).
- **Hall I**: removed the four info stands squeezed between the pedestals (rows 7 and 10), so each gap between
  pedestals is now two cells wide instead of one and you can walk straight through the rows.

## Mopping instead of litter, wide aisles in Hall I
Feedback: Hall I was too cramped to work and clean in; there was nowhere to put the rubbish; cleaning should be
mopping the floor where people walk, not picking up paper.
- **Hall I aisles**: the three columns behind the first row of pedestals, the two visitor benches and the
  sarcophagus in the middle of the floor moved to the front edge of the hall (row 13), next to the other
  columns. The floor between the displays is now open all the way across (checked: every walkable tile is still
  reachable from the entrance).
- **Dirty floor**: visitors who bring in mud (about 1 in 4) leave a dirty patch with footprints where they stood
  (`Resources/UI/dirt_a/b.png`, drawn by `Tools/art/make_mop_art.py`). No more paper litter, so no bin needed.
- **The mop**: a blue-marked bucket near the ticket booth (`&`, `MopStation`). Take the mop and every dirty patch
  you walk over is cleaned as you pass; you can still carry shards, artifacts and pieces while holding it. The
  mop shows in your hand and swishes as you walk. Put it back at the bucket any time.
- The tips, the museum-closed message, the booth bubble, How to play, the Cleaner's description and the
  autopilot (fetches the mop first) all use the new mopping.

## Guided lessons, a real cleaner, name badges
Feedback: every new thing should pause the game and walk the player through it once, step by step ("click this,
then this"), including Settings and Upgrades; the cleaner should look like a cleaner, with a mop and a badge.
- **Coach** (`UI/Coach.cs`): the first time something new comes up, the museum pauses (`Time.timeScale = 0`:
  visitors, staff, collectors, the clock and ticket money stop; Maya still walks, Coach steps her physics) and
  Dr. Nadia's lesson card says exactly what to do, "STEP 2 OF 5". A bobbing gold arrow and a glowing frame
  point at the button to click (`Resources/UI/coach_arrow.png`, `Tools/art/make_coach_art.py`); the golden
  floor trail leads to the place to walk to. A step ends when you have done it, or with Next if it only
  explains. Lessons (each once, saved in `SaveData.tips`):
  case sheet (shards, clues, Place / Flag / Storage, Hint) · your HUD (coins, rating, visitors, hall card,
  collect tickets, side buttons, Settings: open, what is there, close) · first upgrade (walk to the desk, read a
  card, buy, Staff tab, close) · dirty floor (take the mop, walk over the dirt) · collector orders (shards,
  restore, storeroom, collector; the museum runs while you wait for one) · staff (open, what each does, close)
  · night tour. The first case's walking steps also pause the museum. Never during autopilot.
  Settings > Help has "Guided lessons: Replay".
- **Cleaner**: own sprites (`Tools/art/people/make_people.py cleaner`): blue overalls with a yellow badge, cap,
  and a mop in hand. **Name badges** (`UI/NameTags.cs`) over every visible staff member ("Cleaner",
  "Courier · Leo", ...) and over collectors.
- Paused-safe: the dig animation, toasts and coin pops use unscaled time; Maya animates on unscaled time.

## Walking: no more snagging, nothing under the booth
Playtest: Maya caught on everything while walking and could stand under the ticket booth's canopy.
- The player's collider now has a frictionless physics material (`PlayerController.Awake`). With Unity's
  default friction the round collider gripped the corners of the diamond-shaped prop footprints; now it slides
  along and around them.
- The booth's footprint is 0.3 tiles bigger on every side (its canopy overhangs its 2x2 tiles), with a larger
  reach so it can still be used from the same spots.
- HUD: Journal, Upgrades and Staff moved from a tall column on the right edge (it covered the upgrades desk and
  its bubbles on a laptop) to a compact row at the top right, beside the Settings gear.
- Lesson card redesigned (playtest: "not clean"): dark card with a gold title and white text (it vanished on the
  cream panels), a soft shadow, sized to its text; with a panel open it sits in the free strip at the very top
  (or bottom), never over the panel's tabs, coins or close button. The time-of-day pill moved under the top-right
  buttons (it covered Upgrades). The upgrade lesson's "buy" step also counts a purchase made one step early.

## A bigger Hall I, coins on the counter, a mop in hand
Playtest: the hall still felt congested; the coin pile and the mop bucket stood in the walkway; the mop did
not look held.
- **Hall I is 4 rows deeper** (museum floor rows 5-17, was 5-13), using the empty desert in front of it, so Hall
  II, the corridor and the dig yard do not move. Two rows of pedestals four rows apart (rows 8 and 12), the
  runner carpet between them, wide aisles, the front edge (columns, benches, sarcophagus) at row 17 and the
  entrance at (1, 17). The desert (`make_outside.py`) and the tests follow the new entrance.
- **Coins** are drawn on the booth's counter (`SceneBuilder.PutOnCounter`, a sorting group just in front of
  the booth). **The mop bucket** stands against the left wall beside the entrance carpet.
- **Mop in hand**: `make_people.py` renders `maya_mop` (Maya gripping the mop in her right hand, head on the
  floor, rocking as she walks) and the cleaner the same way. `CharacterSprite.mopDirections` swaps Maya's frames
  while she holds the mop.
- Fix: a cleaner who had no route to a dirty patch (a Hall II cleaner while the corridor gate is shut) waited and
  then cleaned it from afar, so dirt vanished with nobody moving. Cleaners now only pick dirt they can walk to,
  and clean only when standing at it (`Staff.CleanerLoop`, `LitterManager.ByDistance`).

## Hall II stays completely closed until it opens
Playtest: Hall II should be closed and nothing should work there until the player unlocks it.
- `Station.Locked` (Hall II while `HallGate.Opened` is false): no bubbles, no action button, no coloured floor
  outlines (shown when the rope drops), and the player cannot use anything there.
- Hall II staff (the second cleaner, the Hall II restorer) stay hidden and idle until it opens; the second
  cleaner can only be hired once it is open ("When Hall II opens"). Visitors only visit open halls.
- Lesson card over the case sheet: compact (smaller type, fits the strip between the case title and Hint) so it
  no longer spills over the columns; big targets (board, shard tray, panel grid) get the glowing frame only, no
  arrow over their heading; the time-of-day pill hides while the case sheet or a panel is open.
- Lesson card colours follow the background: cream with dark text over the dark case sheet (it vanished there),
  dark with white text over panels and the hall; a gold rim around it everywhere.
- Camera follows Maya during a lesson pause (SmoothDamp on unscaled time); her highlight ring keeps pulsing.
- Lessons wait until your hands are free: none starts while you carry an artifact or a finished piece (except
  the collector-orders lesson, which is about carrying pieces). The mop itself works with full hands.

## Strict closing for cleaning
Playtest: when the floor is full of dirt no customer should come in, with clear guidance.
- Three levels (`Balance.CleannessOf`): clean (0-4 patches), **warning** (5-7: the visitors pill turns yellow,
  "Dirty 5/8", and Dr. Nadia warns once), **closed** (8: pill "CLOSED mop N more").
- Closed is strict: no visitors spawn at all (the old "walk up and turn back" visitors are gone), no
  collectors, no tickets; everyone inside stops at once, frowns and walks out without dropping more dirt.
  Opens again at 3 patches or fewer (`Balance.PatchesToReopen`).
- First time it closes, a paused lesson (`Tips.Closed`): why it closed, where the count is, take the mop, mop
  the patches (live count) until it reopens. It also counts as the mop lesson. Runs even with full hands.
- Tests: warning/closed levels, patches-to-reopen, the closed text (112 pass).
- A "Storeroom" sign (teal tag, `NameTags`) at the foot of the workshop shelf, always shown, so the place for
  finished collector pieces is easy to find even when it has no bubble.

## First-play museum walkthrough (practice jobs, not waiting for situations)
Playtest: guide the new player through every part of the museum, creating the situations instead of waiting.
- `Coach` lesson `tour` runs once, right after the HUD lesson (after the first artifact is on display). The
  museum is paused; for each place the player walks there (golden lights) and then hears what it is for:
  shard crates, workbench, a display pedestal, the ticket booth.
- Practice jobs it sets up (`Step.OnStart`): a dirty patch near you (take the mop, mop it); a practice copy of
  your first artifact in your hands (store it in the Storeroom); a practice collector who wants it
  (`CollectorManager.Send`, `Collector.Practice`: patient, not counted as a real sale) - take it out of the
  Storeroom and hand it over at the counter. The practice sale pays once (`SaveData.practiceSold`), replays pay
  nothing for the gift piece.
- Then the Upgrades desk (grid, Staff tab, close), the Journal (open, close), the lantern for night tours, and
  where Hall II opens. It also counts as the mop and staff lessons.

## Case sheet lesson in plain words, one button at a time
Playtest: "Now decide. Genuine and it belongs here: click Place..." was not understandable, and it stayed on
screen after the case sheet closed.
- One idea per step, each with the arrow on that exact thing: the case sheet, the CASE FILE, click a shard, its
  clues, then PLACE / FLAG FORGERY / STORAGE explained one by one.
- The first decision is guided with the answer: `Coach.FirstChoice` uses `CaseRules.Decide` to say what this
  shard is ("This one is FAKE...") and puts the arrow on the right button.
- Closing the case sheet stops the lesson (not marked done); it starts again when the sheet opens.
- Fix: the walkthrough started in the middle of a job (6 shards in hand). Long lessons (the HUD lesson and the
  walkthrough) now wait for a quiet moment (`Coach.Calm`): empty hands, no case half-done on the bench, no
  finished artifact waiting, no panel open.

## Guide and flow audit
Went through every guide system (first-case steps, every Coach lesson, the walkthrough, the HUD tips) and the
order a new player meets them. Fixed:
- **The Upgrades desk always opens Upgrades.** Before the Magnifier was bought it only sold the Magnifier, so
  "walk to the Upgrades desk and open it" (walkthrough, upgrades lesson) could not be done. The Magnifier is a
  card in the panel; the desk's bubble is now "Upgrade ready!" (gold) when something is affordable.
- **The "Your museum" lesson starts right after the first display** (it says the "Splendid!" line itself).
  Before, it waited out the 9-second line, the player picked up the next shards, and it waited a whole case.
  Then the walkthrough, then the first upgrade (which now waits for the walkthrough and a quiet moment).
- **Staff and upgrades lessons wait for a quiet moment** (`Coach.Calm`), like the walkthrough.
- **The walkthrough** skips the mop practice when the mop lesson already ran (it just shows the bucket), uses
  the Hall I lantern, and frames the Journal's pages (not its close button).
- **Animations during a lesson pause**: the rope to Hall II drops in real time (it stayed up, and "Hall II is
  open" was late, while the Hall II first-case guide paused the museum); the hall revival too.
- **Lanterns in closed Hall II** never count as ready (night lesson and tip pointed there).
- Text: "Upgrade it at the Upgrades desk" (was "Staff & Upgrades").
- Decision: Hall II's first-case guide (dig, wash, restore, display) lets the museum keep running; only the
  very first case in Hall I pauses it. During it, closing for cleaning is still taught/said (the closed lesson
  and tip may show), and collectors wait until it is over so the collector-orders lesson comes first.

## Guide bot (automated new-player playtest)

`Assets/Tests/PlayMode/GuideBotTests.cs` plays a brand-new game using only the guide: it presses Next, clicks the
button a lesson points at, and walks to where the golden trail leads (Autopilot with `FollowsGuide`). It uses its own
save key and is muted. It fails if it gets stuck for 150 s, if one lesson step lasts over 300 s, on any error in the
log, or if the bot records a problem (no path, action button picking the wrong station, can't get within reach).
It passes once case, hud, tour, upgrades and orders are done, Hall II is open and toured, and a collector has bought a piece.

Run (Unity closed on the project, or on a copy with a different productName):
`Unity.exe -batchmode -projectPath <project> -runTests -testPlatform PlayMode -testFilter GuideBotTests -testResults results.xml -logFile unity.log`
or Window > General > Test Runner > PlayMode > GuideBotTests. The log lists every lesson step (`[GuideBot]` lines).

Bugs it found and fixed:
- Dirty-floor lesson came before the welcome lesson; it now follows the welcome and the walkthrough.
- Lesson text started with lowercase "press Space"; "Upgrades button on the right" now says "top right".
- One leftover shard in the satchel kept the welcome lesson away for a whole case.
- At the crates the action button offered Bench 1 (shared stand cell); the station the guide points at now wins.
- Collector-orders lesson looped: with a piece already in the storeroom it sent the player to make more instead of
  waiting for a collector; and collectors were held back while Hall II's first-case guide ran, so none could come.
- Result: full run passes in about 3.5 minutes with no issues.

## Guide demo (F7)

F7 (or Settings > Play > Guide demo > Watch) starts a brand-new museum on its own save slot
(`SaveSystem.DemoKey`), and Maya plays it by doing only what Dr. Nadia's lessons show, as the guide bot does. In the demo she
waits on each lesson card long enough to read it (about 3 words a second, 2 to 9 s, shorter at F6 2x/4x). F5 lets you take
over and hand back; F7 again reloads your own museum exactly as it was and clears the demo slot. While the scene is
swapped, `SaveSystem.Frozen` stops any save being written to the wrong slot. `GuideDemoTests` checks all of this (passes).

## Smooth panel scrolling

Playtest: the Settings list did not scroll smoothly. Each wheel notch jumped 360 px in one frame (the Input System sends 6
per notch, times our ScrollRect sensitivity 60), and the gaps between rows did not catch the wheel. New `SmoothScroll` on
every panel list: one notch glides about one row (120 px) on unscaled time, spinning the wheel stops cleanly at the ends,
grabbing the list stops the glide. An invisible backdrop makes the wheel and dragging work over the gaps too.
`SmoothScrollTests` checks it (passes).

## Golden trail missing, blank portrait (playtest)

- "Where is the golden light?": the project has Enter Play Mode options with domain reload off. GuideMarkers cached its
  generated sprites in statics with `??=`; when Play stops Unity destroys them, but `??` is a plain C# null check and
  keeps the dead objects, so from the second Play on the trail, ring and arrow drew nothing. Now uses Unity's `== null`.
- Dr. Nadia's portrait on the guide card was an empty teal box: her sprite stands at the bottom of a 256 x 512 canvas
  and the frame showed its empty top. `Hud.Bust` finds her visible pixels (through a render texture, so the texture
  needn't be readable) and crops head and shoulders.
- `GuideVisualsTests` destroys the trail sprites, reloads the hall and checks the lights come back, and checks the
  portrait is a crop around her (passes).

## Name badges only when needed (playtest)

Badges over every person ("Ticket clerk · Sam", "Digger · Omar", "Courier · Leo", "Restorer · Hall I", "Storeroom")
overlapped each other and the station bubbles. Now a badge shows only when Maya is within 1.6 units of that person or
place, for 4 s when someone new appears (a hire, a collector walking in), while Dr. Nadia's card or lesson names them,
and (storeroom sign) while Maya carries a collector piece. A badge that would cover a station bubble or a nearer badge
is hidden, and badges fade in and out. `NameTagsTests` checks far people have no badge, walking up shows one, and no two
visible badges overlap (passes). The autopilot / guide demo pill moved under the hall card: at the bottom it covered
the end of Dr. Nadia's line.

## Guide focus (playtest: "only what the guide shows should work")

New `GuideFocus`: while a lesson card or a hall's first-case guide runs, only the station Dr. Nadia points at can be
used (for the shard step any crate or dig pit of that hall; with the museum closed for cleaning the mop and dirt always
work). While her card only explains (Next) or points at a button, no station works. Journal, Upgrades, Staff and the
Settings gear are greyed out unless she asks for that one. Other stations' bubbles and name badges are hidden. The
action button says "Follow the golden lights" or "Read Dr. Nadia's card" instead of "Walk to a station". Free play,
hints and the night tour are not affected. Name badges next to Maya now lift over a station bubble instead of hiding.
All play tests pass, including the full guide bot (198 s, no issues) with focus on.

## Storeroom chooser, mop back in the bucket, layout, Journal with clips (playtest)

- Storeroom: Space at the shelves (hands free) opens a Storeroom panel with every stored piece, its picture and a Take
  button; the one a waiting collector wants is gold. Carrying a piece, Space still puts it on the shelf. Taking a piece
  nobody asked for says so. The tour and orders lessons point at the right Take button once the panel is open.
- Mop: every mopping lesson (tour, dirty floor, closed) ends with "take the mop back to the blue bucket"; in free play a
  hint and the golden lights ask for it whenever the floor is clean and the mop is still in hand; the autopilot does it.
- Carrying with the mop: no tray in those frames, so the carried piece/artifact floats over Maya's head (it was hidden).
- Layout: the storeroom was a 3-cell bookcase sticking out from the back wall right beside Bench 1, so Maya vanished
  behind it at the bench. It is now 3 bookcases against the back wall (cells 11-13, row 0; the two decor bookcases and
  the candle moved). (A version that kept the shelf and allowed it only from its right side was tried; the developer
  preferred the wall.) Stand cells prefer the camera side. The entrance sign got a thin collider margin (a wide one
  closed the path to the mop: guide bot).
- Behind a tall prop: no tricks. Fading the prop made the shelves vanish, and a teal outline through the prop made
  Maya look like a ghost ("don't make the player invisible, keep it natural"). Both removed: the fix is the layout
  (nothing tall stands in front of the places she works) and stand cells on the camera side.
- Journal: tabs How to play / Clues / Cases. How to play has a page per part of the game (11, `Core/HowToPlay`) with
  the rules in plain words and a looping clip from the real game (`ClipPlayer`, 30 frames in a 6x5 sheet,
  `Resources/Clips/<id>.png`). Clips are recorded by `ClipRecorder` (explicit play-mode tool: plays the guide like the
  guide bot and films each part, zoomed on Maya in the hall). In the list a clip is a still with a play button ("no need to play
  it continuously"); click it to see it large on a solid dark card with its title and rules, playing; a click anywhere
  closes it (`JournalClipTests`). Clip frames are 640 x 360 in a 3840 x 1800 JPG (341 x 192 were blurry when
  enlarged), recorded at 2560 x 1440 and halved twice; imported without mipmaps at full size. Clues shows all four (unlearned ones locked); Cases is a
  picture grid with stars.
- Tests: `StoreroomAndMopTests` (panel lists every piece, choose one, it is drawn on Maya, over her head with the mop,
  Space puts it back; clean floor + mop in hand -> lights and hint lead to the bucket). Full guide bot passes on the new
  layout (217 s, no issues).

## The case sheet guide only the first time (playtest)

- "The guide pops up for every new artifact." The case-sheet lesson was marked done only when its last card
  ("Well done! Do the same for every shard...") got its Next click; closing the sheet before that reset it, so it
  started again on the next case. Now it counts as done once the player has made a correct choice (or only that last
  card was left), and it never starts once any artifact has been restored, which also fixes existing saves.
  Test: `CaseGuideOnceTests`.

## Day 30: history clean-up, developer keys off in Release

- Git history rewritten so the credits only ever name Megha Teli (every commit of `credits.txt`); `main`,
  `release/1.0.0` and the tag `g1-core-verified` force-pushed, merged branches deleted.
- F5 (autopilot), F6 (its speed) and F7 (guide demo) are developer tools: they answer only in the Editor and in
  Development builds (`Autopilot.KeysEnabled` = `Debug.isDebugBuild`). Their Settings rows moved to "For testing",
  which a Release build does not show, and the help text and Controls page list them only there.
- The "skip to the next time of day" testing key moved from F7 to F8: since the guide demo, F7 did both.
