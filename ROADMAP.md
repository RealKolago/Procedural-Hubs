# Roadmap

The order reflects technical dependencies. Milestones have no committed release dates. [PH-01](docs/prototype.md) is in development. Milestone 1 remains open until the stock game tests and measurements pass.

| Milestone | Work | Evidence needed to complete it |
| --- | --- | --- |
| 0 · Design studies | Compare layouts and construction styles | Twelve layouts in two styles, with a plan view and an offline viewer. Current baseline. |
| 1 · Standalone prototype | Document the build and create a simple body with two axial nodes and one side node. Compare fixed and generated nodes. | Attach, resize, launch and reload on stock KSP 1.12.5 with only Procedural Hubs installed. Capture the first performance baseline and teardown counts. |
| 2 · Editor geometry | Implement 0–16 side positions, symmetric and preset layouts, custom angles, diameter presets and Auto Fit | Reproduce the twelve layouts, reject overlap, preserve attached parts through resizing and undo |
| 3 · Structural release | Add closed empty bodies and open trusses, external handles, end finishes, dry mass, cost and collision geometry | Pass the [game tests](docs/architecture/README.md#game-test-matrix), document limits and ship with original default materials |
| 4 · Resources | Add tank and battery variants | Compare usable volume, resource amounts, dry mass and cost against documented reference parts. Test save and load. |
| 5 · Crew access | Add pressure hulls, crew capacity and a static EVA exit | Demonstrate exit, re-entry and obstruction handling with a one-sided spacer. Check occupied seats when resizing. |

## Transition to PH-02

[PH-Test-02](docs/measurements.md) verified one occupied generated side through launch and revert. The first paired VAB comparison is recorded. The [separate PH-02 experiment](docs/multi.md) is available for focused verification while the remaining milestone 1 measurements stay open. Start with 0, 1, 2 and 16 sides, then cover the intermediate counts, angle offsets, independent axial toggles and per-port diameters. Keep phSide0 on migrated craft. Check both ends of each connection before disabling a port. Reject overlap or use Auto Fit before mutating any attachment.

## PH-02 station planner

The [0.10.0 field results](docs/multi.md#field-results) cover export and editor workflows. Finish the preset role check, then test flight without ReCoupler. Track optional seam closure separately.

The [0.11.0 plan and acceptance checks](docs/architecture/station-planner.md) cover a station draft independent of placed parts, a stock toolbar button, a scene preview, one Load station action, shared undo and redo, field diagnostics and Auto-Fix with parameter locks. Keep Configure hub for edits to a specific part. The 0.11.0 source preview is ready for Windows build and editor validation. The ring and truss studies remain separate.

## Planned modules

The [ring and spoke study](docs/design/station-rings.md) adds an offline comparison for milestone 3. Validate saddle supports, hatch clearance and six-axis load behaviour before adopting the [preset file](docs/design/StationRingSettings.cfg) in the game.

The [v13 truss and adapter studies](docs/design/trusses-and-adapters-v13.md) inform milestone 3. Follow the [axial node decision](docs/design/inner-frame-nodes.md) for plain ends, three adapter lengths and internal mounts. Check inward placement at mixed ends and occupied directions on double nodes. Validate adapter length budgets, crossing joints and attachment clearance before integrating spoke geometry. The trial dimensions leave the milestone acceptance checks unchanged.

Both [module designs](docs/design/README.md#planned-modules) build on the structural baseline. Their release order is open.

| Module | What players build | Acceptance checks |
| --- | --- | --- |
| Curved Junction | A bend with optional branches for spokes and bridges between rings | Check a curved T with an inward branch, an axial branch and both together. Verify mating planes, clearance and stable node IDs after resizing and reloading. |
| Procedural Wheel | One part containing the rim, spokes and central hub | Verify a wheel with eight spokes and a rim alone. Check that the bore stays clear in the latter. Compare physics, CPU, GPU and memory costs with an equivalent segmented build. |

Players assemble spacedocks from parts. A complete procedural spacedock is outside the current scope. Revisit pearlescent finishes and bioluminescent details later.

## Performance at major milestones

Use [focused checks](docs/architecture/performance.md#when-to-measure) between major milestones. At each major milestone, measure editor work, idle flight, scaling, repeated removal and scene transitions for supported features. Compare CPU, GPU and memory costs against the last accepted build. Resolve confirmed leaks before release.

## Optional work

- Follow [ADR-0001](docs/architecture/ADR-0001-standalone-architecture.md). After the standalone baseline, test permitted texture packs with and without Procedural Parts. Verify that a missing integration leaves saved attachments intact.

- Once a working prototype exists, ask Nertea / Post-Kerbin Mining Corporation about local texture and endcap references. Record the scope of any permission before shipping patches.
- Follow the [per-port docking plan](docs/design/docking-ports.md). Keep mounts for separate stock parts and prove one integrated stock-compatible port before testing two independent visitors on one hub. Choose compatible counterparts before generation. Defer universal ports and optional mod profiles until the stock cases pass.
- Defer shielded ports, moving hatches, retractable ladders and animated airlocks. A forward-facing axial shield is the first use case to evaluate.
- Evaluate additional structural patterns, cargo, control and life-support integrations after the structural baseline is stable.

Before publishing a build, document supported versions, dependencies, known issues, installation and removal. Verify the archive in a clean game installation and review the [asset inventory requirements](docs/licensing/README.md#asset-record).

## Rounded bodies and independent end profiles (studies 16 and 17)

Planned for the 0.7 series. Preserve flat legacy ends and zero radii on existing craft.

- Round body edges and polygon corners within the available clearance. Continue corner fillets along sloped faces. Keep all mating planes flat.
- Configure Top and Bottom independently, with optional linking. Each end has a profile, Auto Fit or manual height in millimetres, and a separate node toggle. Allow closed ends such as a convex dome with the axial node disabled. Protect occupied nodes.
- Support flat and sloped ends for all bodies. Add concave, convex and S-curve profiles to cylinders. Support adjustable radii, with linked body and port radii by default for the S-curve.
- Extend beyond the central belt so radial ports retain their local positions. Validate end heights, radii, collisions and attachment shifts before Apply. Preview both ends. Evaluate radial port blends separately.
- Bound tessellation and collider complexity. Verify cleanup on replacement, cancellation and deletion. Compare CPU, GPU and memory at the geometry milestone.

## Release example collection

Ship loadable craft progressively with the features they demonstrate. Start with Hub Basics, Orbital Laboratory and Orbital Tug. Follow with Fuel Depot, Seven, Von Braun, Double Ring, Solar Power Station, Bionic Station and Alien Habitat when their parts are available.

- Keep the base collection on stock KSP plus Procedural Hubs, without DLC. Supply optional integrations separately and label requirements such as ReCoupler.
- Include thumbnails and short English and German build notes, with installation instructions that preserve existing saves.
- Verify loading and attachment integrity on a clean installation before packaging each craft. Check ring closure separately. Reuse representative large builds as milestone performance fixtures.
- Distribute craft as data with no example-specific runtime plugin. The 0.5 experimental package contains no example craft yet.


### Docking evidence boundary

PH-DOCK-001 and PH-DOCK-002A completed offline feasibility and static reference preparation. Integrated ports, independent multi-port docking, save/reload and SpaceY compatibility remain unverified in native KSP. Follow the [per-port plan](docs/design/docking-ports.md#offline-findings-and-remaining-native-gates): prove the one-port and two-port stock reference before runtime integration. Optional mod profiles remain lower priority than stock mounts and integrated stock targets.
