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
