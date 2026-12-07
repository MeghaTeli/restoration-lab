# Day 20 — economy, curator, Journal, offline (QA EC-05..07)

Curator payout rules are checked in code (`CuratorTests`). This sheet is the play part.

## 1. Timed fresh run (reviewer mode OFF)
Settings > Reset progress, then play T1 → M2. No stopwatch needed: Settings > **Open economy run log** shows
when each upgrade became affordable. Copy the "can afford" lines here.

| Unlock | Cost | Target | Affordable at (time, case) | OK? |
|---|---|---|---|---|
| Digger | 800 | around T3 | | |
| Satchel 8 | 900 | around M1 | | |
| Magnifier | 1,200 | before M2 | | |
| Bench 2 | 1,500 | before E2 | | |
| Courier | 1,500 | after M2 | | |
| Satchel 10 | 2,400 | late | | |

If something comes too early or late, change it in `Balance.cs` only.

## 2. Curator requests
| Check | Expected | OK? |
|---|---|---|
| After T3 is on display | +2,000 coins, rating +0.2, card shows the forgery request | |
| Second forgery flagged (M2) | +1,500, then +2,500 for three 3-star cases, card disappears | |

## 3. Journal
| Check | Expected | OK? |
|---|---|---|
| First wrong material / style / tool, first forgery | one toast "New Journal entry: …" each, only the first time | |
| Journal panel | clue entries, cases with stars, record line | |

## 4. Offline income
| Check | Expected | OK? |
|---|---|---|
| Stop, clock +2 h, Play | "Welcome back", coins ≈ half rate × 2 h | |
| Clock −1 day, Play | no popup, coins unchanged | |
| Clock reset | | |

Tester: ______  Date: ______
