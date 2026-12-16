# PH+S trusses, spokes and adapters · v13

[Design studies](README.md) · [Structural milestone](../../ROADMAP.md) · [Station plans](../multi.md#station-editor-090)

**Current decision.** [Axial nodes on truss frames](inner-frame-nodes.md) supersedes the plain-end tube rule, the Spider adapter and continuous Expert lengths below. The v13 values remain here for reproducing the studies.

**Design snapshot · 16 December 2026.** These studies describe how a straight station member meets another truss or a circular fitting. The station editor can supply a spoke length. The geometry below remains a design target for KSP.

| Source study | Use it for |
| --- | --- |
| `PH-S-Truss-A-K-v13-EN.html` | Straight members, profiles, bay layout, openings and internal mounts |
| `PH-S-Truss-Adapter-Study-v13-EN.html` | End selection, ring sections, lattice connectivity, shell shape and trial lengths |

Both filenames refer to independent design revisions. This page records the decisions without requiring the original HTML files. Where A–K still shows a radial spider or a fixed 15% allowance, use the dedicated adapter study for new designs. Keep the older rule only when reproducing A–K.

See [Truss settings](truss-settings.md) for configurable proportions, derived dimensions and save behavior. The [schema 1 example](TrussSettings.cfg) records the values below.

## Straight trusses and spokes

Choose the outside diameter D, the cross section, the construction style and the structural class separately. Each corner carries a longitudinal rail. Classic uses straight members. Bionic varies the rib paths and branching with a seed and variation control. Both use the same nominal envelope.

- **A–B** compare triangle, square, hexagon and octagon, corner rounding from 0% to 100%, rib variation and bay counts.
- **C–E** compare end fittings, clearance around a crew tunnel and member dimensions. Keep a central passage clear when fitting vessels around it.
- **F–G** illustrate equipment access through adjacent bays and a side-entry hangar. These are packaging examples. They establish no docking or crew capability.
- **H–K** cover mounts, open sides, usable width and the common cross section. J varies the side ratio for comparison. K fixes it at 2.25:1.

### Member diameters

Multiply the local outside diameter by each percentage. N, V and X describe the straight bay pattern. The adapter has its own bracing rules.

| Class | Rail | Interior transverse frame | Diagonal | Rail / interior / diagonal at D = 2.5 m, in mm |
| --- | ---: | ---: | ---: | --- |
| Light · N | 5% | 2.5% | 1.71875% | 125 / 62.5 / 42.96875 |
| Medium · V | 6.5% | 4.0625% | 3.25% | 162.5 / 101.5625 / 81.25 |
| Heavy · X | 8% | 5.6% | 4.8% | 200 / 140 / 120 |

In v13, on a truss **without adapters**, both the first and last transverse frames use the rail diameter. Interior frames stay thinner. At an adapter, use the end sections below. A–K applies its plain-end test to the whole truss. Detail the shared frame of a mixed-end assembly once when integrating the two studies.

### Profile and openings

Triangle and square have equal sides. Hexagon and octagon alternate long and short sides in a 2.25:1 ratio. Changing the opening pattern keeps the corner positions and both end frames intact. For a sharp profile with n = 6 or 8, rail diameter d and angles in radians, reproduce the centreline chords as follows.

```text
a = 2π / n
b = atan2(sin(a), 2.25 + cos(a))
long  = (D − d) × sin(a − b)
short = (D − d) × sin(b)
clear width = centreline chord − d
```

The clear width estimate excludes fittings and corner rounding. The side counts below refer to open faces along a truss, independently of hub port counts.

| Straight frame | Triangle | Square | Hexagon | Octagon | Automatic mounts |
| --- | ---: | ---: | ---: | ---: | --- |
| Full Frame | 0 | 0 | 0 | 0 | None |
| Saddle | — | 3 | 3 | 5 | One inward radial mount opposite the opening |
| Open Frame | — | 2 | 3 | 4 | Two axial mounts, one at each end of the straight section facing its centre |

Triangle supports Full Frame only and has no internal mounts in this study. Expert editing on the other profiles can assign a panel or brace and inward or outward mounts to eligible bays. Leave open bays clear and preserve the fixed Saddle mount. Class changes retain panels and node choices. Open Frame is a straight-section option only.

## Adapter selection

The study uses **0.625, 1.25, 1.875, 2.5, 3.75 and 5 m**. Select the same size or an adjacent entry. Adapter v13 also permits 1.25 ↔ 2.5 m in both directions. A–K offered that extra reduction only from 2.5 m. These presets describe physical geometry. Track attachment size, bulkhead profile and docking type separately.

| Requested connection | Treatment |
| --- | --- |
| Same polygon, same size | Direct join with zero adapter length |
| Same polygon, different size | Corner-to-corner lattice or closed transition |
| Polygon to circle, including equal diameters | Lattice or closed transition ending in a circular ring |
| Different polygon counts | Outside the two studies |

**V13 end sections.** Polygonal frames use round tubing of local rail diameter d. Only the circular, washer-shaped ring has a rectangular section. Its radial depth is 1.30d and its short axial side is 0.65d, parallel to the truss axis. Use the equivalent rail diameter at the circular end. A 2.5 m Medium ring therefore measures 211.25 mm radially by 105.625 mm axially.

### Open lattice

Each strut changes diameter linearly along its own length from the local rail diameter at one end to that at the other. This gives a conical frustum for a size change and a cylinder for equal diameters. Count only transition members below. Both perimeter frames and the adjoining straight bay are excluded.

| Profile | Polygon outlet · rotation | Diagonals + direct corner struts | Circular outlet |
| --- | ---: | ---: | --- |
| Triangle | 0° | 6 + 3 | 3 aligned ring points, 9 struts |
| Square | 0° | 8 + 4 | 4 aligned ring points, 12 struts |
| Hexagon | 60° | 12 + 0 | 6 shared ring points, 12 struts |
| Octagon | 45° | 16 + 0 | 8 shared ring points, 16 struts |

- **Triangle and square.** Place an X across each face and one direct strut per corner. Share that direct strut between neighbouring faces. For a circular end, use the same angular positions on the ring.
- **Hexagon and octagon, polygon outlet.** Rotate the outlet so long and short sides face each other. Each short inlet edge faces a long outlet edge. Connect each of the two inlet corners to both outlet corners. These mirrored groups preserve three or four reflection axes respectively. No strut terminates midway along a polygon edge.
- **Hexagon and octagon, circular outlet.** Use the angular midpoint of each pair of successive inlet corners on the ring. Connect both corners to that point. This forms a continuous zigzag without secondary members.
- **Crossings.** The mirrored pairs intersect in space. Joint shape, interference clearance and material accounting at intersections remain open.

### Closed transition

Keep the profiles aligned. Blend corresponding points on the two outlines with weight `3t² − 2t³` at normalized axial position t from 0 to 1. The transverse change has zero slope at both rims. Omit internal adapter struts and retain the adjoining truss pattern. The shell encloses the sides and leaves the end opening available.

## Trial lengths and bay count

The current design offers only the three presets. The Expert range in this snapshot describes the earlier length experiment.

Measure each adapter between its frame centre planes. Let M be the larger outside diameter of that pair. Medium is the study default. The length setting is independent of the structural class.

| Setting | Length | At M = 2.5 m |
| --- | ---: | ---: |
| Short | 20% of M | 500 mm |
| Medium | 40% of M | 1,000 mm |
| Long | 60% of M | 1,500 mm |
| Expert | Continuous 15–100% of M | 375–2,500 mm |

A–K uses a 0.4D minimum total length and a 25 m maximum. It reserves 0.15D for each diameter change and zero for matching diameters. For a combined design, substitute the actual selected length of each fitted adapter before counting bays. This also covers a circular fitting at equal diameter.

```text
straight = total − left adapter − right adapter
target pitch = D / 2
bay count = floor(straight / target pitch + 0.5)
actual pitch = straight / bay count   (positive counts only)
```

A–K rounds half bays up and shows a compact frame below D/4. The trial lengths can exhaust the available span. Flag a zero or negative remainder before applying the bay formula. Minimum usable clearance, mating-plane offsets and editor handling of short assemblies still need integration tests.

**Worked example.** A 5 m spoke with D = 2.5 m and two native ends has four 1.25 m bays. Fit one Medium transition to a 1.25 m hexagon. The adapter takes 1 m, leaving 4 m for three bays of about 1.333 m. For Medium structural class, the 12 diagonals taper from 162.5 to 81.25 mm. A–K alone would reserve 375 mm and show four bays. This difference is expected.

## Review checks

1. Switch a 2.5 m polygon between native and equal-size circular ends. Only the circular adapter consumes the selected length. Verify both the rectangular ring orientation and the open bore.
2. Reverse 1.25 ↔ 2.5 m for each profile. Check endpoint diameters, corner incidence, crossed pairs and shell continuity. Compare end and side views with the common axis marked.
3. At M = 2.5 m, try 15%, 47.375% and 100%. Expect 375, 1,184.375 and 2,500 mm respectively. Check the half-bay boundary and an overlong pair of adapters.
4. Before a structural release, verify mounting clearance, occupied-node protection, persistence, colliders, mass, cost and performance under the [game test matrix](../architecture/README.md#game-test-matrix). The studies provide geometric examples only. KSP testing and structural validation remain open.
