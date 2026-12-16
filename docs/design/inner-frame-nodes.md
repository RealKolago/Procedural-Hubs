# PH+S axial nodes on truss frames

**Accepted design · 16 December 2026.** This decision updates the [v13 truss studies](trusses-and-adapters-v13.md) for plain ends, adapter choices and internal axial attachments. Implementation and KSP testing remain planned.

Download [PH-S-Truss-Inner-Frame-Nodes-v2-EN.html](PH-S-Truss-Inner-Frame-Nodes-v2-EN.html) and open it offline. Select a frame in the longitudinal section to compare its two faces and the enlarged ring section. Forward points right. The arrows identify active internal attachments. External stack connections are outside this diagram.

## Where the nodes sit

Open Frame supplies **two internal axial nodes**, one at each boundary of the straight section. Both face the usable space between them. Resolve each end independently.

| End | Supporting frame | Aft station A | Forward station E |
| --- | --- | --- | --- |
| Plain | Native end frame | Points forward | Points aft |
| With adapter | Inner adapter frame at the straight section | Points forward | Points aft |

An adapter moves the exterior connection away from the straight section. Keep the internal mount at the adapter base. A mixed truss uses the plain rule on one side and the adapter rule on the other. The insert shares the existing perimeter and consumes no extra bay or adapter length.

The Radial Spider is an **internal insert only**. The available adapter lengths are Short, Medium and Long at 20%, 40% and 60% of the larger diameter of each pair. These choices apply in both modes. Keep the [lattice and closed transitions](trusses-and-adapters-v13.md#open-lattice), including equal-diameter circular transitions. Equal polygons of equal size join directly.

## Insert and direction

Preserve the complete perimeter, its longitudinal rails and the side openings. Change only the material inside the transverse frame. A transverse Panel is separate from a side-bay panel.

| Insert | Centre | Ring visible from | Active directions | Total ring depth |
| --- | --- | --- | --- | --- |
| Bare | Open | Neither face | None | 0 |
| Spider | Shared V Tips and open ring | Both faces | Forward, aft or both | 100% |
| Panel, single | Solid plate | Active face only | Forward or aft | 50% |
| Panel, double | Solid plate | Both faces | Forward and aft | 50% per face, 100% total |

- **Open Frame** lets the builder switch either end independently between Spider and Panel. The directions stay inward. Intermediate frames start bare. The study shows one of each insert for comparison.
- **Expert** lets the builder select any eligible station, including an intermediate frame, and choose Bare, Spider or Panel. A fitted station permits forward, aft or both. A double node comprises two separately attachable directions at one station. Seeing a Spider ring from both sides does not activate a second node.
- The study covers square, hexagonal and octagonal profiles. Retain the v13 triangle restriction and the existing Saddle floor mount.

### Spider geometry · Shared V Tips

Use this pattern at every Spider station. For each perimeter edge, place one tip on the ring centreline at the angular midpoint between the two adjacent corners. Follow the actual angle of each edge, including the wrap from the last corner to the first. Keep the 2.25:1 alternating sides on hexagons and octagons.

Connect both corners of that edge to its tip. Each corner serves the two neighbouring tips. Omit direct radial struts, secondary braces and solid webs. The tapered or straight adapter lattice remains independent of this transverse insert.

| Profile | Shared tips | Spider struts |
| --- | ---: | ---: |
| Square | 4 | 8 |
| Hexagon | 6 | 12 |
| Octagon | 8 | 16 |

Changing the direction or enabling both nodes leaves this single set of struts in place. In the study, compare the two faces to check that each tip receives exactly two struts and the bore stays open.

## Dimensions

Use the structural class at the **local** diameter. Write d for the longitudinal rail diameter at the straight truss and dᵣ for the equivalent rail diameter at the node ring's own outside diameter.

| Component | Section |
| --- | --- |
| Plain end frame | Mitred rectangle, 1.30d across the face perpendicular to each edge and 0.65d parallel to the truss axis |
| Inner adapter frame | Round tube of diameter d |
| Intermediate frame | Round tube using the [interior frame percentage](trusses-and-adapters-v13.md#member-diameters) |
| Node ring | Radial width 1.30dᵣ and full axial depth 0.65dᵣ |

For a 2.5 m Medium truss the rails and inner adapter frame have a diameter of 162.5 mm. The plain end section measures 211.25 × 105.625 mm. Intermediate tubing measures 101.5625 mm in diameter.

A 1.25 m Medium insert uses dᵣ = 81.25 mm. Ring width is 105.625 mm and full depth is 52.8125 mm. Each active Panel face carries 26.40625 mm. Exclude the solid plate thickness from the total. The study leaves plate thickness and spoke widths schematic.

## Review and implementation checks

| Offline preset | Expected result |
| --- | --- |
| 01 · Plain ends | A and E are end frames. Switching inserts preserves both inward directions. |
| 02 · Two adapters | Both inserts remain on the inner adapter frames. Two Medium adapters add 2 m to the 5 m straight section. |
| 03 · Mixed ends | A carries the insert at the base of a Short adapter. E carries it at the plain end. |
| 04 · Expert | A double Panel at C adds two active directions to the two end mounts. Switching C to Bare removes only that insert. |

Inspect the inactive face of a single Panel and compare it with a single Spider. Check clearance to the nearest inner flat before accepting a ring size. Positive radial clearance alone says nothing about payload, joint or collider clearance.

For game integration, preserve each station's occupied node IDs and direction through insert switches, resizing, class changes and save/reload. Check parent and child attachments before mutation. Reject an edit that would remove an occupied direction, including a return to Open Frame that would drop an occupied Expert mount. Keep physical diameter, attachment size, bulkhead profile and docking type independent. Verify mating planes, payload clearance and attachment behaviour in the [game test matrix](../architecture/README.md#game-test-matrix).
