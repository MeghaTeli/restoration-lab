# Day 24 — performance and build size (Windows)

The guide's Day 24 targets an Android phone and WebGL; this game ships for Windows desktops and laptops, so the
same checks are run on a Windows laptop (the slower of your machines) and the Windows build.

**Setup:** Restoration Lab > 2. Build Game Scene. Settings > reviewer mode **on** (every upgrade, so the hall can
fill fast), then autopilot F5 and F6 for 4x until Hall II has artifacts on show; then back to 1x.

## 1. Measure in the Editor (F3)
Press **F3**: the panel bottom left shows fps, the worst frame, garbage per frame, batches and memory, and
`perf_run.txt` (save folder, next to `economy_run.txt`) gets a line every 10 s. Let it run 2 minutes with
visitors, staff and a night tour (F7 to skip to night).

| Metric | Target | Result |
|---|---|---|
| fps (Game view, 1920x1080) | 60 | |
| worst frame | under 25 ms (one hitch is fine) | |
| GC/frame avg in normal play | 0 B to a few hundred B (more is fine while a panel opens) | |
| batches | under 150 | |
| memory | under 300 MB (the Editor itself adds a lot: check again in the build) | |

## 2. Development build (the real numbers)
Restoration Lab > **Build Windows (Development, for F3)** → `Builds/WindowsDev/RestorationLab.exe`. Run it on
the laptop, same run as above with F3 on.

| Metric | Target | Result |
|---|---|---|
| fps, worst case | ≥ 55 | |
| GC/frame avg | as above | |
| memory | under 300 MB | |

## 3. Release build size
Restoration Lab > **Build Windows** → `Builds/Windows/`. It now strips unused code (Medium) and writes
`Builds/Windows/size_report.txt` with the 40 biggest assets. Baseline (Dec 5 build): **156 MB** on disk
(textures 50 MB, managed code 34 MB, UnityPlayer.dll 36 MB).

| Check | Expected | Result |
|---|---|---|
| Folder size (size_report.txt) | smaller than 156 MB | ___ MB |
| Start the build, play a case, quit, start again | the save loads (stripping must not break it) | |
| Case sheet, Journal, Upgrades, Settings open | no errors, everything shows | |

Send me `perf_run.txt` and `size_report.txt`: the next fix goes to the biggest item in them.

Tester: ______  Date: ______
