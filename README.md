# Procedural Hubs

**PH-02 0.10.0 experimental** adds [named presets and direct station export](docs/multi.md#station-export-0100). The Windows build and five editor test groups passed. [Preset testing is partial and flight checks remain open](docs/multi.md#field-results).

**PH-02 0.11.3 source preview** · [Chart controls and the T14 checklist](docs/multi.md#visible-chart-controls-0113) await Windows validation. The [0.11.2 T12-R2 retest](docs/multi.md#chart-input-0112) passed in the VAB and SPH.

**PH-02 0.11.0 experimental** · [Open the station planner from the VAB or SPH toolbar](docs/multi.md#independent-planner-0110), even in an empty editor. Try Load station, draft history and lock-aware Auto-Fix. The Windows build and toolbar check passed. Further editor and flight checks remain open.

**0.9.0 experimental** adds a [station editor and reusable plans](docs/multi.md#station-editor-090) to PH-02. Standalone hubs remain independent.

Build a station junction around the modules you already have. Procedural Hubs is a planned standalone mod for Kerbal Space Program 1.12.5. The goal is to let builders choose the position, diameter and finish of each connection in the editor.

**Status — experimental Windows build.** The [PH-01 prototype](docs/prototype.md) compares a fixed side node with one created by the plugin. It compiles against KSP 1.12.5. A rotated side attachment survived editor reload, flight start and revert. See [test evidence and diagnostics](docs/measurements.md). Use a disposable sandbox.

The separate [PH-02 Multi-Node Hub](docs/multi.md) adds up to 16 side ports, independent axial toggles and automatic sizing. Configure hub offers direct port selection, numeric input and solid and tube bodies. Version 0.5 adds Regular, L, T, Y, Cross and Ring Segment controls with optional expert angles. Version 0.6 stages edits with a single Apply, profile-based Auto Fit and an optional editor overlay. New hubs use Compact. Start with fresh PH-02 parts in 0.8.8. Windows offline checks passed. The 0.6.0 operator run passed 19 of 20 checks. The 0.6.1 operator retest confirmed the slider and preview cleanup on detachment. The operator confirmed the 0.6.2 manual growth checks. Version 0.7.0 adds optional [edge and corner rounding](docs/multi.md#rounding-070). Version 0.7.1 bounds both radius controls and extends the body vertically for large rim radii. The operator passed the 0.7.1.1 polygon switch retest. Version 0.7.2 adds [independent slopes and percentage rounding](docs/multi.md#transitions-and-relative-rounding-072). [Move the old PH-02 folder out of GameData before upgrading](docs/multi.md#install-and-try).

The base mod will require only KSP. Procedural Parts is an optional compatibility target. A first [paired VAB comparison](docs/measurements.md#paired-vab-comparison) is available. Flight performance and leak checks remain open.

![Twelve hub layouts. Each pair shows a Bionic Truss on the left and an Organic Shell on the right.](docs/design/comparison.png)

PH-02 v0.8.0 adds [linked or independent edge directions, degree presets and tooltip checks](docs/multi.md#dual-edges-and-slope-angles-080). The in-game test card is pending.

PH-02 v0.8.9.3 [deepens the U between blended arms](docs/multi.md#saddle-profile-0893).

PH-02 v0.8.9.2 [extends the saddle to the upper and lower fillets](docs/multi.md#saddle-transitions-0892).

PH-02 v0.8.9.1 adds [experimental blended saddles](docs/multi.md#blended-saddles-089) between close cylinder arms.

PH-02 v0.8.8 adds [manual core height, side clearance feedback and numeric editing](docs/multi.md#core-height-and-number-entry-088).

**PH-02 v0.8.7 requires new craft.** Only schema 13 is supported. See [joint rounding and editor changes](docs/multi.md#joint-rounding-and-editor-changes-087).

### Earlier experiments

PH-02 v0.8.6 adds [manual overall diameter and port extensions](docs/multi.md#port-extensions-086).

PH-02 v0.8.5 fills gaps at curved walls with [flush side supports](docs/multi.md#side-supports-085).

PH-02 v0.8.4 uses [flush stack nodes](docs/multi.md#flush-stack-nodes-084) on all bodies.

PH-02 v0.8.3 adds [independent tube arms](docs/multi.md#independent-tube-arms-083). Set the length and width for Top, Bottom and Side separately. One corner slider takes the closed section from square to round.

## Explore the designs

The [station ring study](docs/design/station-rings.md) compares curved girders, saddle mounts and spoke bracing. Its [offline presets](docs/design/StationRingSettings.cfg) balance stiffness, mass, assembly and angles at 35/35/15/15.

The [PH+S v13 truss and adapter studies](docs/design/trusses-and-adapters-v13.md) describe spoke sizing, mounting bays and end connections for the planned structural work. The [axial node study](docs/design/inner-frame-nodes.md) updates plain ends and shows Spider and Panel inserts inside the truss.

Download [viewer.html](docs/design/viewer.html) using GitHub’s **Download raw file** button and open it locally in a browser. It works offline. Drag the model, switch construction styles or use **Top** to inspect the port angles.

- **02 · EVA spacer** fits between two station modules and adds one side exit. The yellow rails wrap around the neck behind the rim.
- **05 · T-junction** keeps two opposing side connections in line. **06 · Y-junction** divides the same three positions evenly.
- **12 · Custom** illustrates five individually positioned connections. The [plan view](docs/design/layouts.svg) shows the ports hidden behind each body.

PH-01 focuses on stack attachment, resizing and save compatibility. Docking, crew access and resource storage require separate tests.

Two [planned modules](docs/design/README.md#planned-modules) give builders a choice. Assemble a ring from curved junctions or place a complete Procedural Wheel with a hub and spokes as one part. Players can connect rings and build their own spacedocks. These modules are outside the current viewer and first prototype.

## Project guide

| Document | What to look for |
| --- | --- |
| [Design studies](docs/design/README.md) | Layouts, size presets, materials and end fittings |
| [Proposed architecture](docs/architecture/README.md) | Geometry, node identity and editor behavior |
| [Standalone decision](docs/architecture/ADR-0001-standalone-architecture.md) | Core dependencies and optional integrations |
| [Performance plan](docs/architecture/performance.md) | Frame time, memory ownership and leak tests |
| [Roadmap](ROADMAP.md) | Milestones and acceptance tests |
| [Licensing and compatibility](docs/licensing/README.md) | Asset permissions and optional mod support |
| [Contributor instructions](AGENTS.md) | How to change and verify this repository |

## License

The project's original software is available under the [MIT License](LICENSE). We intend to distribute the mod free of charge. Third-party material retains its own terms. See the [asset policy](docs/licensing/README.md) before contributing textures or models.
