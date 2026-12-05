# Day 11 — case verification (QA Test Plan section 6)

The rules are already checked in code (`Assets/Tests/EditMode/CaseReplayTests.cs`: all 8 solutions reach 3 stars,
all 12 look-alikes are refused with the right clue). This sheet is the same check **in the real game**: it proves the
sheet, the buttons and the save apply the rules.

**Setup:** Play > Settings (gear, top right) > **Reviewer mode** on (99,999 coins, Bench 2 owned). Turn it off again before Day 25.

**Notation:** `a>0.1` = shard a into Bench 1, slot 1 (tap the slot, or select the shard and press Place).
`>1.3` = the second jar (tab at the top of the sheet), slot 3. `store` = Storage, `flag` = Flag forgery.

## 1. Look-alikes first (each one must be refused, and the message must name this clue)

| Case | Try | Expected refusal | OK? |
|---|---|---|---|
| T2 | e → slot 3 | Wrong material (faience vs limestone) | |
| T3 | d → slot 1 | Tool marks: rotary drill | |
| M1 | e → slot 2 | Wrong era style (A vs B) | |
| M2 | g → slot 3 / h → slot 3 / f → slot 5 | material / style / tool marks | |
| M3 | g → slot 3 | Wrong era style (B vs C) | |
| E1 | g → 2 / h → 4 / i → 3 / j → 6 | tool / tool / material / style | |
| E2 | g → Imsety slot 3 | Wrong era style for this jar | |

Each wrong try costs a mistake, so those cases will finish with fewer stars; that is expected. To see 3 stars in the
game, play T1 without any wrong try.

## 2. Solutions (each case must finish and show the Case restored card)

| Case | Solution | Stars | OK? |
|---|---|---|---|
| T1 | a>0.1 b>0.2 c>0.3 | | |
| T2 | a>0.1 b>0.2 c>0.3 d>0.4 e>store | | |
| T3 | a>0.1 b>0.2 c>0.3 d>flag | | |
| M1 | a>0.1 b>0.2 c>0.3 d>0.4 e>store f>store | | |
| M2 | a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store | | |
| M3 | a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store | | |
| E1 | a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>0.6 g>flag h>flag i>store j>store | | |
| E2 | a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>1.1 g>1.3 h>1.2 i>1.4 j>1.5 k>flag l>flag m>store n>store | | |

## 3. Other checks

| Check | Expected | OK? |
|---|---|---|
| Storage on a fake | refused, **no** mistake added | |
| Store a needed shard, then tap it ("in storage · tap") | it comes back to the bench | |
| Stars | 3 − mistakes (min 1), max 2 after the third hint | |
| Hint button | reveals hint 1, 2, 3 in order | |
| Delete Save, play T1–T3 without reviewer mode | Digger (800) affordable around T3 | |

## 4. Windows build (replaces the guide's WebGL / itch.io steps: the game is Windows landscape)

| Check | Expected | OK? |
|---|---|---|
| Restoration Lab > Build Windows | `Builds/Windows/RestorationLab.exe`, 0 errors | |
| Run the .exe on the desktop and on the laptop | landscape, UI fits, no black areas | |
| Play a little, quit, start again | title shows **Continue** with your progress | |

Tester: ______  Date: ______
