# Station rings and spoke junctions · study 15

[Offline study](PH-S-Station-Ring-Study-v15-EN.html) · [Preset file](StationRingSettings.cfg) · [Truss dimensions](truss-settings.md) · [Internal mounts](inner-frame-nodes.md)

**Design reference for milestone 3.** The offline HTML implements this comparison. PH-02 does not read the file or implement this optimiser. The existing station editor, craft format and runtime defaults stay unchanged.

## Ring construction

Start and reset with a continuous lattice girder and no spoke. A ring of N identical segments turns through 360° / N per segment. End planes follow the local tangents. Use square, hexagonal or octagonal cross-sections with rounding through to a circle. Use the same envelope for a closed panel shell. Expert mode mixes skins and open fields by face and bay. Retain the Light N, Medium V and Heavy X structural classes.

- Combine full girder, Open Frame and Saddle sections along one arc. A contiguous Open Frame run has two tangent mounts facing into the opening. A saddle retains its floor and a separate floor fitting.
- Inner frames support a bare perimeter, a plain panel without a fitting, a node panel or a profile-following EVA hatch. Follow the [axial mount rules](inner-frame-nodes.md) for Spider and Panel. Lattice hubs have no internal nodes. The earlier hub study uses V pairs plus direct members for round and polygonal ports. Its rectangular end sections also apply to plain truss ends.
- Allow a square or circular outer hatch on any panel that fits. The study checks both usable dimensions against the selected clearance plus 0.25 m. For an inner hatch check the clear opening and adjacent bay depth against the selected Kerbal clearance. Reject undersized openings. The initial 1.0 m allowance needs an in-game suited Kerbal test.

### Planned lattice preview

Once lattice rings are available, draw the actual structural bays **within each ring segment**. Use the same frame positions, rails and diagonals as the generated section. Emphasise the two segment end planes and draw intermediate frames more lightly. Respect open, saddle and panelled bays. Omit tessellation lines. A bay division does not create an extra KSP part or attachment seam.

For example, with 12 ring segments and four bays per segment, the preview shows 48 bays grouped into 12 arcs of 30° each. The ring still contributes 12 parts. This example does not set a default bay count.

## Spoke geometry

Keep the port centred on the arc and directed inward. Its transition length is Short, Medium or Long at 20%, 40% or 60% of the larger diameter. Default to Medium. Compare layouts at one fixed mating plane. A round spoke uses eight rails and circular hoops. A circular end can also terminate a polygonal profile.

Connect straight tapered braces only to existing rail and transverse frame crossings on the inner face. Leave the far side clear. For each symmetric frame span compare the four corners with all available crossings along both rails. This removes the four-point limit. It does not enumerate every subset. A saddle is eligible where the inner face and both rails survive. Reject missing support, occupied hatch fields, incompatible roll, insufficient radial room and overlapping ports. The study excludes Open Frame bays from the port footprint.

For M ring crossings and K spoke tips the closed strip has M + K braces and M + K triangles. Use the actual 3D joint centres and straight chords to measure all three angles of every triangle. Minimise RMS deviation from 60° within the tested patterns. Use the worst single deviation to break ties. The unfolded strip shows connectivity. The amber highlight identifies the triangle with the largest deviation.

## Priorities and configuration

Download both files and open the HTML locally. Choose **Octo → Octo**, then open **Design priorities → Preset file** and select the CFG. No network or game installation is needed. The embedded presets work independently. The study imports the file for this page session only.

| Preset | Stiffness | Mass | Assembly | Angles |
| --- | ---: | ---: | ---: | ---: |
| Standard | 35% | 35% | 15% | 15% |
| Economy | 30% | 35% | 25% | 10% |
| Stiffness first | 65% | 15% | 10% | 10% |

**Standard** replaces the trial 45/25/20/10 split. Use Weighted by default. Keep the angle-only and balanced stiffness selectors and the manual crossing selection for comparison. Lock up to two percentages. Preset changes and imports respect the locks. Redistribute free values proportionally with largest-remainder rounding, splitting equally when all remaining weights are zero. Reset releases locks and uses the active Standard. Built-in presets restores the embedded table.

The independent schema 1 root `PH_STATION_RING_SETTINGS` contains one `schemaVersion = 1` and exactly one each of `STANDARD`, `ECONOMY` and `STIFFNESS_FIRST`. Each block requires `stiffnessPercent`, `massPercent`, `assemblyPercent` and `anglesPercent` once. Use integers 0–100 summing to 100 per block. Unknown keys, duplicate entries or malformed values reject the whole import and preserve the previous presets. Double-slash comments are supported. Keep the truss schema separate. Proposed future game path is `GameData/ProceduralHubs/Settings/StationRingSettings.cfg`. Preserve existing craft choices when changing new-part defaults.

## Scoring and limits

Evaluate the angle-selected pattern for each span and crossing count. Test forces and moments independently along tangent X, radial Y and ring-normal Z. The local model fixes the ring crossings, treats the port as rigid and uses pin-jointed solid tapered bars of equal modulus. It includes translation and rotation coupling through a six-degree-of-freedom stiffness matrix. For each load use reciprocal diagonal compliance with the other five motions free. Divide by the best eligible stiffness in that column. Exclude unrestrained or ill-conditioned layouts from weighted selection.

| Factor | Calculation |
| --- | --- |
| Stiffness | Square root of the product of the weakest relative stiffness and the geometric mean of all six relative stiffnesses |
| Mass | Minimum eligible brace volume divided by candidate brace volume, assuming equal density |
| Assembly | Minimum eligible brace-end count divided by candidate end count, two ends per brace |
| Angles | 1 / (1 + (RMS deviation / 60°)²) |

Score = 100 × the weighted geometric mean of the four factors. Higher wins within the same configuration. Balanced stiffness alone maximises the weakest column. Only the connecting braces vary. Volume and connection count approximate material and labour. Actual KSP funds, welds, hollow members, joint flexibility, ring and saddle deformation, failure loads, buckling, collisions and physical ring closure remain open.

## Regression example

Use the Octo → Octo shortcut with an unrounded 2.5 m Medium girder, 2.5 m spoke, 10 m radius, eight modules, four spokes and a 40% transition.

| Frames | Crossings | Braces | RMS | Standard score |
| --- | ---: | ---: | ---: | ---: |
| F2–F4 corners | 4 | 12 | 27.87° | 70.26 |
| F2–F4 all | 6 | 14 | 20.06° | 71.28 |
| F1–F5 all | 10 | 18 | 20.27° | 72.06 |
| F0–F6 all | 14 | 22 | 28.27° | 56.67 |

Standard selects ten crossings, Economy four and the angle-only mode six. Check that the port stays fixed across these changes. Use **Saddle + spoke** to check floor and spoke coexistence. Rotate the saddle opening into the support face to check rejection. Test locks, invalid CFG imports and Reset before changing the defaults.
