# Roadmap

The order reflects technical dependencies. Milestones have no committed release dates. Only the design studies exist today.

| Milestone | Work | Evidence needed to complete it |
| --- | --- | --- |
| 0 · Design studies | Compare layouts and construction styles | Twelve layouts in two styles, with a plan view and an offline viewer. Current baseline. |
| 1 · Integration prototype | Inspect Procedural Parts v2.8.0.0, identify supported extension points, document local build setup and make one simple body | Load a part in KSP 1.12.5, attach above, below and to the side, launch and reload without losing connections |
| 2 · Editor geometry | Implement 0–16 side positions, symmetric and preset layouts, custom angles, diameter presets and Auto Fit | Reproduce the twelve layouts, reject overlap, preserve attached parts through resizing and undo |
| 3 · Structural release | Add closed empty bodies and open trusses, external handles, end finishes, dry mass, cost and collision geometry | Pass the [game tests](docs/architecture/README.md#game-test-matrix), document limits and ship with original default materials |
| 4 · Resources | Add tank and battery variants | Compare usable volume, resource amounts, dry mass and cost against documented reference parts. Test save and load. |
| 5 · Crew access | Add pressure hulls, crew capacity and a static EVA exit | Demonstrate exit, re-entry and obstruction handling with a one-sided spacer. Check occupied seats when resizing. |

## Optional work

- Once a working prototype exists, ask Nertea / Post-Kerbin Mining Corporation about local texture and endcap references. Record the scope of any permission before shipping patches.
- Test a single integrated docking port before attempting several on one part. Retain ordinary attachment points for separate docking parts.
- Defer shielded ports, moving hatches, retractable ladders and animated airlocks. A forward-facing axial shield is the first use case to evaluate.
- Evaluate additional structural patterns, cargo, control and life-support integrations after the structural baseline is stable.

Before publishing a build, document supported versions, dependencies, known issues, installation and removal. Verify the archive in a clean game installation and review the [asset inventory requirements](docs/licensing/README.md#asset-record).
