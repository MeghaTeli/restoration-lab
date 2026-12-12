# Day 28 — Release candidate 1.0.0: smoke test and Gate G5 (Windows)

The guide smoke-tests Windows, WebGL and Android. This game ships for Windows only, so RC1 is tested on the
**desktop** and the **laptop**, 10 minutes each, from the same Release build.

**Build:** Restoration Lab > 2. Build Game Scene, then Restoration Lab > **Build Windows** (stamps version 1.0.0).
Copy the whole `Builds/Windows/` folder to the laptop.

## Smoke test (10 min per machine)

| # | Step | Expected | Desktop | Laptop |
|---|---|---|---|---|
| 1 | Start the game, Settings > Reset progress | fresh museum, 300 coins | | |
| 2 | Play T1 and put it on display | Dr. Nadia guides every step; T1 in the cabinet | | |
| 3 | Close the game (Alt+F4), start it again | Continue; T1 still on display, coins the same | | |
| 4 | Earn and buy the Digger (Upgrades) | coins taken; the Digger walks and brings shards | | |
| 5 | Settings | Sound, Display, Play, Help, Progress; **no "For testing"**; bottom line says **Restoration Lab 1.0.0** | | |
| 6 | Help > Credits | Megha Teli; all Kenney kits, Quaternius, fonts, Bfxr | | |
| 7 | Press F5, F6, F7, F8 and F3 | F5-F8 do nothing; F3 shows fps only (other counters n/a); Settings has no Autopilot or Guide demo | | |
| 8 | Full screen off / on, then resize the window | HUD fits, nothing overlaps | | |

## Gate G5 — Release candidate

| Check | Expected | Result |
|---|---|---|
| Open P0/P1 issues | 0 | 0 on Dec 9 (#16, #17 closed by PR #19) |
| Tests, validator, CI | green | 98 tests pass, ALL CASES OK (Dec 9); Dec 12: 112 EditMode + all PlayMode (guide bot, Journal, storeroom, case guide) pass; CI on PR #21 |
| Smoke test on desktop and laptop | pass | |
| Reviewer mode default | off | off (`SaveData.settings.reviewerUnlock` is false by default and hidden in Release) |
| Version | 1.0.0 | Player Settings and every build |
| Playtest top 3 fixed | done | Dec 12, PR #21: guide focus and demo, storeroom and mop, Journal clips, case guide only once; F5-F8 off in Release |

After the gate: merge `release/1.0.0`, then `git tag g5-rc1` and push the tag. From then on, only P0 fixes.

Tester: Megha Teli   Date: ______
