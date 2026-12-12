# itch.io page: Restoration Lab 1.0.0 (Windows)

Everything for the itch.io page in one place. The texts are drafts: change any word so it sounds like you.

## Files to upload

| File | Where it comes from | itch.io field |
|---|---|---|
| `Builds/RestorationLab-1.0.0-windows.zip` | Restoration Lab > **Build Windows** writes it after a successful build (the game only, no debug folder, no playtest launcher) | Uploads > kind **Executable**, platform **Windows** |
| `docs/Store/itch_cover.png` (630 × 500) | `Tools/art/make_store_art.py` | Cover image |
| `docs/Store/itch_banner.png` (1260 × 300) | same | Edit theme > Banner |
| 3–5 screenshots, 1920 × 1080 | **F12** in the game saves to `Pictures\Restoration Lab` | Screenshots |
| `docs/Store/app_icon.png` (512 × 512) | same script; also the `.exe` icon | (not needed on itch.io; keep for later stores) |

### Screenshots to take (F12, full screen 1920 × 1080, Settings closed)
1. The whole museum: both halls with displays, visitors walking (zoom out with the mouse wheel).
2. A case sheet in E1 with a shard selected, so the detail table shows material, style and tool marks.
3. A refusal: the sheet's message naming the clue (for example the rotary-drill tool marks in T3).
4. Hall II: the dig yard with a pit and the wash basin, or a night tour with the lanterns.
5. The Staff panel with hired people and levels, or the Journal.

## Short description (itch.io "Short description or tagline", under 80 characters)

> Run a museum lab: rebuild ancient artifacts and expose the forgeries.

## Full description

> **Restoration Lab** is a calm isometric museum game with real deduction.
>
> Bring shards from the crates, open the case file at your workbench and put each piece back where it belongs.
> Every shard has a material, an era style and the marks of the tool that shaped it, and every case file says
> what the original was made of, when and how. Some shards belong to something else. Some are forgeries. A wrong
> guess costs you a mistake and a little of your museum's rating, so read the evidence before you place.
>
> **What you do**
> - Restore 14 artifacts across two halls: 8 Egyptian pieces, from an offering bowl to the twin canopic jars of
>   Imsety and Hapy, and 6 Roman pieces, dug up in the yard and washed before they reach the bench.
> - Flag forgeries for a bounty. Put finished artifacts on display and watch the hall come back to life.
> - Sell tickets, buy upgrades, and hire a digger, a courier, a ticket clerk, cleaners and restorers. Train them
>   to work faster.
> - When a hall is finished it never goes quiet: collectors walk in with the piece they want in a thought cloud.
>   Restore it, keep spares in the storeroom, and hand it over. Your staff can run it all on their own.
> - Keep the floor clean: visitors leave litter, and a dirty museum closes until it is swept.
> - After dark, lead a lantern tour through your displays.
>
> **Fair puzzles.** Each case has exactly one correct solution; a validator checks every case on every change.
> Hints come in three levels, and a Journal explains each clue the first time it decides a shard.
>
> **Details**
> - Windows 10 or 11, 64-bit. Keyboard (WASD or arrows, Space or E) and mouse wheel to zoom.
> - About __ hours to restore both halls, then endless play.
> - No ads, no in-app purchases, no account. The game collects no personal data; your save stays on your computer.
> - F12 saves a screenshot.
>
> Made by Megha Teli with Unity. Environment art by Kenney and Quaternius (CC0). Fonts: Fredoka, Nunito and
> Lora (SIL Open Font License). Full credits in the game (Settings > Help > Credits) and in LICENCES.txt.

## Page settings

| Field | Value |
|---|---|
| Kind of project | Downloadable |
| Pricing | No payments (or "$0 or donate", your choice) |
| Release status | Released |
| Genre | Puzzle |
| Tags | puzzle, isometric, idle, museum, management, deduction, relaxing, singleplayer |
| Made with | Unity |
| Average session | About an hour |
| Inputs | Keyboard, Mouse |
| Accessibility | (tick only what is true) |
| Visibility | **Restricted** with a password for the Day 27 playtesters; **Public** on Day 29 after the smoke test |

## Before you press Public
- [ ] The zip was made by **Build Windows** after the last change (Settings shows **1.0.0**).
- [ ] Downloaded from the itch.io page in a private browser window, unzipped, played T1 to the display.
- [ ] The description's claims are still true (cases, playtime, staff).

Fill in "About __ hours" from your own run (`economy_run.txt`) or the playtest logs before you publish.
Unity's engine sends anonymous hardware statistics by default (Player Settings > Submit Analytics), which is why the
text says "no personal data" rather than "no data".
