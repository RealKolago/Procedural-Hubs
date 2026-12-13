# PH-02 · Multi-Node Hub

Experimental Windows KSP 1.12.5 part. [PH-01](prototype.md) remains available under its original part and module names. Use a disposable sandbox. No craft migration or additional mod is required.

![Schematic top views at 1.25 m port diameter](multi.svg)

## Install and try

Use the [prototype prerequisites](prototype.md#build-and-check) and run these commands from the repository root.

```powershell
py -3 tools/build.py "PATH_TO_KSP" --multi
py -3 tests/test_multi.py -v
```

With KSP closed extract `out/PH-02.zip` at the game root. It adds only `GameData/ProceduralHubsMulti`. Find **PH-02 Multi-Node Hub (experimental)** under Structural. Save test craft separately. Removing the folder disables parts used by those craft.

## Body selection (0.4)

![Cylinder and both polygon outlines with the same six attachment planes](bodies.svg)

In **Configure hub**, expand Layout and select Cylinder, Polygon or Beveled Polygon. The top view shows the body envelope for six 1.25 m side ports and a 3.33 m top port. Fittings are schematic. Auto Fit reports twice the maximum body radius and the body height, excluding fittings. Check payload clearance near corners.

Polygon places a tangent wall at each side bearing. Gaps over 120 degrees receive additional walls at intervals of at most 90 degrees. With zero sides the shell is square. These extra walls have no nodes. Beveled Polygon trims 20% of the distance from each corner towards each adjacent tangency. Neither operation moves the attachment planes. The 32 m body limit includes corners.

## Layout templates (0.5)

![Original regular pattern and five parameterized layouts](patterns.svg)

Choose a template to commit its defaults. Use the slider or minus/plus buttons to stage its parameter. Apply commits the proposed geometry after clearance and attachment checks. Tight angles may exceed the 32 m body limit. Changing a template or applying its parameter replaces individual bearings. With overrides present, the parameter button reads **Replace**. Top, Bottom, Offset all and diameters remain independent.

| Template | Parameter and default | Geometry at zero offset |
| --- | --- | --- |
| Regular | 0–16 sides, initially 4 | Equally spaced from 0°. Switching back uses the active radial count. |
| L | 1–180°, default 90° | One fixed arm at 0°, one at the selected angle. |
| T | 1–179°, default 90° | Opposed arms at 270° and 90°. The branch starts at 270° plus the chosen angle. |
| Y | 1–179°, default 120° | Stem at 0°. The fork opens symmetrically about 180°. |
| Cross | 1–179°, default 90° | Two opposed pairs, one at 0°/180°, the other rotated by the chosen angle. |
| Ring Segment | 3–64 segments, default 8 | Two rim ports about the inward axis. Inner and Outer start off. |

A ring segment is one straight-sided junction. For N segments, the rim ports enclose 180° − 360°/N. Each lies half that angle either side of Inner (0°). Outer points at 180°. The calculation uses double precision until projection to game coordinates. The display rounds to two decimals. A seven-segment ring shows 128.57°. Matching effective edge lengths are needed for a regular ring. This does not create a complete wheel or close a KSP part tree.

## Configure hub

Place the part and choose **Configure hub** in its right-click menu. Drag the title to move the window. Fold Layout or Ports to save space. A cyan cross marks the projected centre of the current attachment plane, including ports behind the body. Rotate the camera when two markers line up.

| Control | Behavior |
| --- | --- |
| Sides | Stage 0–16 with the slider. Apply commits a changed count with regular spacing. |
| Top / Bottom | Toggle each axial port independently. Keep at least one active port. |
| Offset all | Apply a whole number from 0 to 359 degrees to the radial group. Reset returns to zero. |
| Ports | Select Top, Bottom or a side by number. Side 1 is phSide0. |
| Diameter | Click a preset or type 0.625–5 m in 0.001 m steps. Either decimal separator works. Apply changes one port. Set all includes dormant slots. Reset restores 1.25 m. |
| Expert angles → One side | Enter the selected side's absolute bearing in whole degrees from 0 to 359. Zero faces +Z, 90 faces +X. Reset restores its exact template position including offset. Other sides retain fractional spacing. |
| Reset hub | Confirm to restore four regular sides, both axial ports, zero offset and 1.25 m diameters. Connection checks still apply. |

Commit one field at a time. Other edits reload staged values. A reset that would overlap a neighbour is rejected. Custom diameters use the nearest physical preset for the discrete stack size, preferring the smaller diameter on ties. The bulkhead profile stays fixed. No docking capability is implied.

### Expert angle preview

Expert angles starts closed. Expand it under Ports and select a side. Older explicit L, T and custom saves keep their stored directions as overrides.

Changing **One side** previews the nearest angular neighbour and the old and proposed body envelopes. The smallest gap often drives Auto Fit. With unequal sizes a different pair may govern clearance. The preview uses the same layout calculation as the edit and builds no Unity meshes. It runs only on changed input or angle reset.

If the wall radius or outer envelope would increase, Apply or angle Reset requests **Allow growth**. Cancel restores the input. Invalid targets cannot be committed. Approval still goes through the normal attachment checks. Use **Offset all** to rotate the entire pattern without changing the gaps. Reset a previously edited side first if you want the regular pattern back.

## Focused VAB check

1. Load a copy of a schema 1–3 craft. Check the original ports and attachments. Test each template, including a 91° Y and a 60° Cross.
2. Select Ring Segment, apply 7, enable both branches and attach a tank to Outer. Disable Inner. Verify the tank follows the same Outer port. Disabling occupied Outer must fail. Repeat with Outer as parent.
3. Save separately, reload, copy, undo, redo, launch and revert. Check branch flags, diameters and angles. Test 3 and 64 segments and all four branch combinations.
4. Return to Regular and expand Expert angles. Reproduce the 0.4 report with six regular 1.25 m sides and no attached side parts. Select Beveled Polygon, Side 1 and type 45 degrees. Expect a 15 degree gap to Side 2 at 60 degrees and a preview of 3.67 to 15.36 m. Apply and cancel. Check that the part and its attachments have not moved. Repeat with Allow growth, then reset Side 1. Set Offset all to 45 degrees and verify the original envelope. Repeat for Polygon (3.85 to 17.47 m for the single edit) and try 60 degrees on Side 1 at zero offset to verify duplicate rejection.

5. Load a copy of a 0.3 cylinder with six sides and both axial nodes occupied. Verify the default cylinder, then switch between all shapes. Check flat faces, corner clearance, collider picking and attached parts. Save each polygon separately, reload, copy and change only the copy. Delete the original and switch the copy back to Cylinder. Test undo, redo, launch and revert.

   Open a 0.2 craft under a new name. Check all active node IDs and attachments. Change count through 0, 1, 2 and 16 on a free hub. Check patterns, toggles, marker and resets.
6. On a fresh root hub set seven sides, disable Top, set offset 359 and attach a tank to Side 3. Set Side 2 to 58 degrees and Side 3 to 2.137 m. Verify that Side 3 keeps its bearing and the tank follows the change in reach. Save, reload, copy, launch and revert. Compare settings and connections.
7. Try removing or redirecting a connected side, including via reset. Repeat with a side connected to the parent. Verify rejection without displacement. Test undo and redo after an allowed change.
8. Type with the cursor outside the window, switch hubs, close, delete and switch scenes. Check that editor controls return and no extra windows or markers remain. Inspect KSP.log for exceptions.

## Geometry and ownership

Schema 4 stores a template ID (1–5), parameter and branch mask. Previous builds cannot read schema 4. Ring Segment reserves four radial slots even when branches are disabled. Rim A/B use phSide0/1 and Inner/Outer use phSide2/3 respectively. Disabling Inner never renumbers Outer. The two mask bits toggle Inner and Outer independently. Expert overrides retain the underlying template and leave all other bearings exact.

Schema 1 retains the original count, offset, axial flags, regular or explicit bearings and 18 preset codes. Schema 2 allows a leading m followed by 18 four-digit millimetre values and/or a --- token for any regular side among explicit three-digit relative bearings. Regular cylinders retain schema 1 or 2. Schema 3 stores regular-mode Polygon (body 1) or Beveled Polygon (body 2) with either encoding. Release 0.3 cannot read these polygon saves. Keep a separate cylinder copy. Side IDs follow slot number. In Regular, removing sides truncates the active range and preserves dormant sizes. No enabled slot gets renumbered. A candidate cannot delete or redirect a connected slot. Explicit symmetry edits are unsupported. The module checks the parent and direct children before editing, shifts the hub to preserve the parent anchor and applies absolute child positions. Rollback restores the prior specification and positions on a failed drag refresh.

Auto Fit grows a closed body to fit the axial flanges, side heights and radial necks. For each pair, the separation at the inner neck radius must cover both half-diameters plus 40 mm. Duplicate bearings and bodies above 32 m diameter are rejected. This is local clearance only. Check attached payloads separately. Mass and cost still use the provisional cylinder approximation. The model uses a convex core collider and approximate box proxies for the collars.

KSP owns the model, materials, texture and colliders. One body and eighteen named collar transforms are authored offline. Inactive slots stay in memory and their game objects are disabled. The module keeps at most 18 slot references of each kind per hub. Each active collar adds 272 rendered triangles. The original cylinder uses 512. Each polygon edge costs 16 visible triangles and four convex proxy triangles before cooking. These are geometry counts, not measured GPU costs.

Only restore and explicit edits can build meshes. Each polygon owns one normalized skin and one matching convex proxy. Changes that preserve the outline reuse both. Mesh replacement keeps the old pair until the candidate succeeds, restores bindings on failure and destroys discarded meshes. Returning to Cylinder reuses the borrowed model meshes. Destruction releases owned meshes. The module has no frame callback, listener or static craft registry. A temporary editor component draws a single IMGUI window while open. It releases its control lock on disable and is destroyed on close or loss of the selected part. Temporary edit snapshots are local. Drag cubes refresh on start and committed geometry changes.

## Evidence and limits

The offline suite checks 1,608 regular configurations plus presets, wraparound, invalid inputs and connection guards. Package tests inspect the indexed surfaces, 18 collar transforms, end planes and collision proxies. PH-01 package contents remain unchanged. The schematic is original. The binary format reference is listed in the [PH-01 notes](prototype.md).

The original PH-02 VAB test confirmed side growth and diameter cycling. Removing a side, disabling an unoccupied axial port or selecting a smaller preset triggered a NullReferenceException in AttachNode.DestroyNodeIcon. The editor reported the rollback under Auto Fit. Version 0.2 calls the KSP cleanup method only for a live icon with a renderer and clears the cached icon reference. The field is now labelled Status.

The build runs the removal code with test doubles for missing, live, incomplete and stale icons and 35 layout transitions. The operator reported successful in-game retesting of the 0.2 fix. Version 0.3 passes offline checks including mixed bearing tokens, dormant sizes, schema validation and decimal input. The operator confirmed the 0.3 editor checks. A saved six-side schema 2 craft loaded with eight nodes. Version 0.4 adds 110 offline polygon cases checking reach, tangency, winding, closed edges, proxy bounds and disposal with Unity test doubles. The operator reported working 0.4 controls with unexpected growth for individual angles. Offline 0.4.1 tests reproduce this case and check the approval condition, wraparound, invalid angles and rotation. Version 0.5 passes 2,976 offline ring layouts (62 counts × 4 radial masks × 4 axial masks × 3 bodies), 118 polygon mesh cases and template checks. Live 0.5 interaction, craft loading, flight, collider cooking and native resource lifetime remain unverified. The [PH-01 VAB comparison](measurements.md#paired-vab-comparison) is historical context only. PH-02 timing, allocation and cleanup measurements are pending the [milestone comparison](architecture/performance.md#when-to-measure).
