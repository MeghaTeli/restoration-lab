# Restoration Lab
A 2D isometric museum game for adults: rebuild ancient artifacts, spot the forgeries, grow the museum.
**Play in the browser:** <itch.io link>

![Restoring the Canopic Jar of Neferhotep](docs/case_m2.png)

## The idea
- Walk, carry and unlock like an idle-arcade game, but every shard is a decision.
- Place it, flag it as a forgery, or send it to storage.
- Every forgery differs from a genuine twin in exactly one clue. Nothing is random.

## Verified difficulty (Hall I)
Numbers from `python Tools/validator/rl_validate.py Assets/Resources/Cases`.

| Case | Shards | Look-alikes | Clue types | Shape-only odds |
| --- | --- | --- | --- | --- |
| T1 | 3 | 0 | none | 1 in 1 |
| M2 | 8 | 3 | material, style, tool | 1 in 6 |
| E2 | 14 | 4 | material, style, tool, bench | 1 in 26,244 |

## How it is built
- Case rules: pure C# (`RL.Core`), immutable state, no Unity types; 30+ EditMode tests.
- A Python reference validator checks every case on every push (GitHub Actions); the C# rules must match its solutions.
- Rendering: Unity 6 URP 2D. Museum structure from Kenney's CC0 isometric packs; artifacts, shards, characters and UI by me.
- The whole hall scene is generated from a text layout by an editor tool.

## Run it
Browser: <itch.io link>. Android: <link>. Source: open in Unity 6 LTS, menu **Restoration Lab > 2. Build Game Scene**, press Play.

## Credits
See `LICENCES.txt`.
