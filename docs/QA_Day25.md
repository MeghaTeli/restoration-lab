# Day 25 — Full QA pass 1 (Gate G4: content complete)

The guide runs the QA Test Plan on the Editor, WebGL and Android. This game ships for Windows only, so the three
"platforms" are: **Editor**, the **Release build on the desktop**, the **Release build on the laptop**.
Fill the results in `docs/QA_Day25_results.csv` (open it in Excel: one column per platform, `ok` / `FAIL #issue`).

**Priorities** (QA plan section 1): **P0** wrong rule, crash, save loss, unfinishable case · **P1** misleading
display, economy exploit, stuck character, broken hint · **P2** minor visual/audio fault · **P3** polish.
Every failure becomes a GitHub issue titled like `[Case M2] look-alike h accepted in slot 3` with the template in
`.github/ISSUE_TEMPLATE/bug.md`. Day 26 fixes every P0 and P1.

## 0. Prepare (20 min)

1. Restoration Lab > 2. Build Game Scene, then Restoration Lab > Build Windows → `Builds/Windows/`.
2. Copy `Builds/Windows/` to the laptop.
3. Settings > Reset progress on each machine. **Reviewer mode off** (it only shows in the Editor and development builds).
4. Labels in GitHub: `P0` `P1` `P2` `P3` `bug` `content` `art` (I can create them if you say so).

## 1. Already checked without Unity (Dec 8)

| ID | Check | Result |
|---|---|---|
| auto | 98 EditMode tests (rules, parity for every case, economy, save, staff paths, endless play, performance) | **pass** |
| auto | `rl_validate.py` on all 14 cases against `expected.json` | **ALL CASES OK** |
| AS-03 | No files from packs marked "not used" (Tiny Dungeon, Furniture Pack, Penzilla) | **pass** (only the CC0 Furniture *Kit* licence, which is used) |
| AS-06 | No keystore or password in the repository; `*.keystore`/`*.jks` ignored | **pass** |
| BL-01 | Reviewer mode and the log buttons only in debug builds (`Debug.isDebugBuild`) | **pass** |
| BL-01 | Debug keys in a Release build | **FAIL, P1:** F7 (skip to next part of the day) works in Release, so a player can skip to night for tours. Fixed (#16): re-test. |
| AS-04 | In-game credits match `LICENCES.txt` | **FAIL, P1:** credits list only 3 Kenney packs. Missing: Kenney Furniture, Graveyard, Fantasy Town and Nature kits, and the Quaternius Fantasy Props MegaKit. Fixed (#17): re-check. |
| AS-04 | `LICENCES.txt` complete | **FAIL, P2:** the Bfxr2 terms still say "confirm", and `dig.wav` and `splash.wav` (make_sfx.py) are not listed. Fixed (#18). |


## 2. Movement, carrying, interaction (keyboard and mouse)

| ID | P | Steps | Expected |
|---|---|---|---|
| MV-01 | P0 | WASD and arrows in all 8 directions | same screen speed; screen-up moves screen-up |
| MV-02 | P0 | Walk into every prop type from all sides (bench, cabinet, crate, pit, basin, lantern, booth, plinth) | stops at the footprint, never passes through |
| MV-03 | P0 | Walk to every map edge, the corridor and the dig yard | cannot leave the floor |
| MV-04 | P1 | Circle a pedestal, shelf and booth | behind when above, in front when below, no flicker |
| MV-05 | P1 | Stand between Bench 1 and Bench 2 | nearest station highlighted; action button shows its verb |
| MV-06 | P1 | Release the keys mid-walk | stops within 0.1 s |
| CR-01 | P0 | Crate with an empty satchel | +2 shards, stack shows 2 |
| CR-02 | P0 | Crate at capacity (6) | nothing added, "Hands full" |
| CR-03 | P1 | Buy satchel 8, fill it | capacity 8, 8 shards drawn |
| CR-04 | P0 | Carry a finished artifact to a crate | refused, artifact stays in hands |
| CR-05 | P1 | Full stack behind tall props | stack sorts with its carrier |
| DG-01 | P0 | Hall II case: dig a pit (2 strokes), wash at the basin, deliver | dirty shards refused at the bench until washed; +2 after washing |

## 3. Case sheet, forgeries, storage, two benches, hints

Run CS-01 … CS-10, FG-01 … FG-04, ST-01 … ST-04, TB-01 … TB-03, HQ-01 … HQ-06 exactly as in the QA Test Plan
(sections 3–5). Window sizes for the sheet: 1920×1080 and the laptop's own resolution.

## 4. Case verification (all 14 cases, Release build)

Use `docs/QA_Day11.md` for the 8 Egyptian cases (look-alikes first, then the solutions). For the 6 Roman cases
(R1–R6), play them in order in Hall II; each must finish, and each wrong try must name its clue.

## 5. Economy, staff, save

| ID | P | Steps | Expected |
|---|---|---|---|
| EC-01 | P0 | Watch the booth 1 min at rating 3.0, 0 displays, no litter | about 16 tickets, pile caps at 9 |
| EC-02 | P0 | Collect a pile of 5 | +125 coins, the HUD rolls up |
| EC-03/04 | P0 | Buy Bench 2 with 1,499 / 1,500 coins | refused, coins unchanged / 0 coins, bench built, saved |
| EC-05 | P0 | Complete a curator request | its payout and +0.2 rating exactly once |
| EC-06 | P0 | Quit for 2 h, reopen | Welcome back: half the ticket rate × 2 h |
| EC-07 | P0 | Set the Windows clock back 1 day, reopen | no offline income, nothing negative |
| SF-01 | P1 | Hire the Digger, empty a crate | Digger brings shards, never blocks you |
| SF-02 | P1 | Hire the Courier, complete a case | Courier carries the artifact to its display |
| SF-03 | P1 | Unlock Bench 2 while staff walk | staff walk around the new bench |
| SF-04 | P1 | Hire Sam (ticket clerk) | booth emptied every 10 s |
| SF-05 | P1 | Train a role to level 2 | cost shown, coins taken, that person walks and works faster |
| SV-01 | P0 | Kill the game (Task Manager) mid-case, reopen | bench state restored, no duplicated coins or shards |
| SV-02 | P0 | Corrupt the save, launch | fresh save, no crash (the automated test covers the codec) |

## 6. Endless play (after Hall I is finished)

| ID | P | Steps | Expected |
|---|---|---|---|
| EN-01 | P0 | Finish Hall I | the bench offers a commission; Hall I never goes idle |
| EN-02 | P0 | 4 shards, 5 presses, carry to the booth | sold: 400 coins (more at a high rating), counted once |
| EN-03 | P1 | 3 pieces on the shelf | bench refuses more work until one is taken |
| EN-04 | P1 | Hire the Hall I restorer | the bench % rises on its own; Courier sells the pieces |
| EN-05 | P1 | Let visitors drop litter | visitors/min drops; sweep with the action button; cleaners sweep it |
| EN-06 | P1 | Night: start a tour from the lantern (3+ displays) | three visitors follow; tips per stop; one tour a night |
| EN-07 | P1 | Autopilot (F5) for 10 min after both halls | keeps selling, sweeping, training; never stuck |

## 7. UI, audio, build, performance

| ID | P | Steps | Expected |
|---|---|---|---|
| UI-01 | P1 | Window at 1920×1080, 1366×768, 1280×800 (16:10), full screen and windowed | HUD inside the screen, nothing overlaps |
| UI-02 | P1 | Read every case sheet on the laptop | text readable, detail table readable |
| UI-03 | P1 | Grayscale screenshot | every state also has an icon or text |
| UI-04 | P2 | Every button | pressed state and tap sound |
| UI-05 | P1 | Settings: every switch, slider, Help page | each does what its label says; sliders show % |
| AU-01 | P2 | Each action type | correct sound, no clipping when several play |
| PF-01 | P1 | Laptop, full hall, 20 visitors, F3 (development build) | 60 fps, under 150 batches |
| PF-02 | P1 | Same, 10 min | no spikes over 25 ms after the first minute |
| BL-01 | P0 | Release build | no "For testing" section in Settings; F3 shows fps only (the other counters say n/a) |

## 8. Triage (20 min)

Sort the issues P0 first. Day 26 fixes all P0 and P1, starting with the three found in section 1.

## Gate G4 — content complete

| Check | Expected | Result |
|---|---|---|
| 14 cases, all art, audio and screens present | yes | |
| QA pass 1 on Editor, desktop build, laptop build | results sheet filled | |
| Open P0 issues | listed (fixed on Day 26) | |

Tester: ______  Date: ______
