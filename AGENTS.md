# Working on Procedural Hubs

These instructions apply throughout the repository. Use English for project files, user-facing strings, commit messages and pull requests.

## Start here

Read [README.md](README.md), the [roadmap](ROADMAP.md) and the relevant [design](docs/design/README.md) or [architecture](docs/architecture/README.md) section. Check the current tree and preserve unrelated edits. Keep changes scoped to the requested milestone.

## Design rules

- Count radial positions separately from top and bottom. Preserve the difference between a T and a Y with the same count.
- Keep the physical diameter, KSP attachment size, bulkhead profile and docking type separate. Never infer docking compatibility from visual fit.
- Preserve node IDs across edits. Reject removal of an occupied node before mutating the craft. Check both parent and child attachments.
- Keep handles behind the mating plane and clear of the attachment envelope. Keep open truss ports visibly open.
- Maintain a usable default appearance when optional mods are absent. Consult the [licensing matrix](docs/licensing/README.md) before adding references or files.
- Keep KSP and Unity game binaries, local paths, saves and generated build output out of source control.

## Verification

Run the checks supported by the changed files. There is currently no C# project or game test runner.

1. For documentation, check relative links, images and agreement between the README, roadmap and design tables. Run `git diff --check` and `git diff --cached --check` as appropriate.
2. For viewer edits, open `docs/design/viewer.html` offline. Check all 12 layouts in both styles, rotation, top view, the EVA rails and the empty opening of the opposed layout. Compare against `docs/design/layouts.svg`. Update affected illustrations.
3. For future game changes, record the game and dependency versions, build command and actual editor and flight results. Use the [test matrix](docs/architecture/README.md#game-test-matrix). Include a reproduction craft or steps for attachment regressions when practical.

In the PR, explain the change, list tests actually run and identify anything untested. Distinguish viewer checks from KSP results. Include before/after views for geometry changes and provenance for any third-party material.
