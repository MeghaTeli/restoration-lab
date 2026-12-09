# Day 27 — Blind playtest with adults (Windows)

**Goal:** 3–5 adults who have never seen the game play for 20 minutes each, on your laptop or desktop. You collect
what confused or bored them and how far they got. You stay silent; the game keeps the notes.

## 1. Prepare (30 min)

1. Restoration Lab > 2. Build Game Scene, then Restoration Lab > **Build Windows**. Next to `RestorationLab.exe`
   in `Builds/Windows/` there is now **`Start playtest.bat`**: it starts the game with the playtest log on.
2. Before each player: start the game, Settings > **Reset progress**, quit. (The log's first line says
   "fresh save" or warns you that it is not.)
3. Reviewer mode is off in a Release build, F7 does nothing, autopilot stays off unless they find it.
4. Print the form below or make it a Google Form; have a phone ready to record the screen and voice if the player
   agrees.

## 2. Each session (20 min + 5 min form)

1. Double-click `Start playtest.bat`.
2. Read only this, then stay silent:

   > "This is a game about restoring artifacts in a museum. Please think out loud while you play. I can't help
   > you, that is the test. There are no wrong answers. Stop whenever you like."

3. Write down what they **say** (quotes). The game writes what they **do**.
4. At 20 minutes the game says "That's 20 minutes: thank you for playing!". Stop there, or earlier if they quit.
5. Close the game (the log adds a summary), then the form.

### What the log records
File: `%USERPROFILE%\AppData\LocalLow\Megha Teli\Restoration Lab\playtest_<date>_<time>.txt`
(Settings > For testing > Save folder in the Editor opens the same folder).

| Line | Meaning |
|---|---|
| `FIRST shards in hands` / `FIRST case sheet opened` / `FIRST case finished` / `FIRST artifact on display` | the first-three-minutes milestones (target: display under 3:00) |
| `case finished: T2 …, 2 stars, 1 mistakes, 0 hints, 3:40 on it` | one line per case |
| `REFUSED: …` | every wrong try, with the clue the game named |
| `HESITATION: stood still 15 s … near <station>: "<its button text>" (greyed out)` | lost: what was in front of them |
| `HESITATION: case sheet open 60 s without trying a shard` | stuck on a case |
| `opened panel: …`, `message: …` | where they looked for help, and every message the game showed |
| last lines | last case reached, cases, mistakes, hints, refusals, hesitations, coins |

## 3. The form

1. Age group (adult check only): 18–24 / 25–34 / 35+
2. How often do you play games on a PC or laptop? never / sometimes / weekly / daily
3. What was the goal of the game, in one sentence?
4. The moment you felt most clever:
5. The moment you felt most confused:
6. Would you keep playing? 1 2 3 4 5
7. Which case did you reach? (the log says too)
8. Which case felt unfair?
9. When did you first notice tool marks?
10. What would you do with more coins?

## 4. Summarise (40 min)

| Player | Last case | First display (min) | Mistakes | Hints | Hesitations | Most confused | Quote | Keep playing (1–5) |
|---|---|---|---|---|---|---|---|---|
| P1 | | | | | | | | |
| P2 | | | | | | | | |
| P3 | | | | | | | | |
| P4 | | | | | | | | |
| P5 | | | | | | | | |

**Top 3 problems** (by how many players hit them; a HESITATION at the same place for 2+ players counts):

1.
2.
3.

Make a GitHub issue for each one with the `playtest` label and a P1–P3 priority (I can create them from your
notes and the log files).

Typical findings and their one-place fixes (guide):

| Finding | Fix |
|---|---|
| "I didn't know shards could be wrong" | a T2 message on first open: "Some shards don't belong. Check the material." |
| "Forgery flagging felt like guessing" | T3's hint level 1 names the clue type (`T3.json`, then run the validator) |
| Economy too slow mid-game | lower the Satchel 8 or Magnifier cost in `Balance.cs` |

Tester: Megha Teli   Dates: ______
