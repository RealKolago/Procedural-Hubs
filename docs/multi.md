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

## Configure hub (0.3)

Place the part and choose **Configure hub** in its right-click menu. Drag the title to move the window. Fold Layout or Ports to save space. A cyan cross marks the projected centre of the current attachment plane, including ports behind the body. Rotate the camera when two markers line up.

| Control | Behavior |
| --- | --- |
| Sides | Stage 0–16 with the slider. Apply commits a changed count with regular spacing. |
| Top / Bottom | Toggle each axial port independently. Keep at least one active port. |
| Side pattern | Choose Regular at the current count, L (0/90), T (0/90/270) or Y (three regular sides). The offset and axial flags stay in effect. |
| Offset | Apply a whole number from 0 to 359 degrees to the radial group. Reset returns to zero. |
| Ports | Select Top, Bottom or a side by number. Side 1 is phSide0. |
| Diameter | Click a preset or type 0.625–5 m in 0.001 m steps. Either decimal separator works. Apply changes one port. Set all includes dormant slots. Reset restores 1.25 m. |
| Angle | Enter the selected side's absolute bearing in whole degrees from 0 to 359. Zero faces +Z, 90 faces +X. Reset restores its exact regular position including offset. Other sides retain fractional spacing. |
| Reset hub | Confirm to restore four regular sides, both axial ports, zero offset and 1.25 m diameters. Connection checks still apply. |

Commit one field at a time. Other edits reload staged values. A reset that would overlap a neighbour is rejected. Custom diameters use the nearest physical preset for the discrete stack size, preferring the smaller diameter on ties. The bulkhead profile stays fixed. No docking capability is implied.

## Focused VAB check

1. Open a 0.2 craft under a new name. Check all active node IDs and attachments. Change count through 0, 1, 2 and 16 on a free hub. Check patterns, toggles, marker and resets.
2. On a fresh root hub set seven sides, disable Top, set offset 359 and attach a tank to Side 3. Set Side 2 to 58 degrees and Side 3 to 2.137 m. Verify that Side 3 keeps its bearing and the tank follows the change in reach. Save, reload, copy, launch and revert. Compare settings and connections.
3. Try removing or redirecting a connected side, including via reset. Repeat with a side connected to the parent. Verify rejection without displacement. Test undo and redo after an allowed change.
4. Type with the cursor outside the window, switch hubs, close, delete and switch scenes. Check that editor controls return and no extra windows or markers remain. Inspect KSP.log for exceptions.

## Geometry and ownership

Schema 1 retains the original count, offset, axial flags, regular or explicit bearings and 18 preset codes. Schema 2 allows a leading m followed by 18 four-digit millimetre values and/or a --- token for any regular side among explicit three-digit relative bearings. The writer uses schema 1 whenever possible. Keep backups before saving with 0.3. Earlier builds cannot load schema 2. Side IDs follow slot number. Removing sides truncates the active range and preserves dormant sizes. No enabled slot gets renumbered. A candidate cannot delete or redirect a connected slot. Explicit symmetry edits are unsupported. The module checks the parent and direct children before editing, shifts the hub to preserve the parent anchor and applies absolute child positions. Rollback restores the prior specification and positions on a failed drag refresh.

Auto Fit grows a closed barrel to fit the axial flanges, side heights and radial necks. For each pair, the separation at the inner neck radius must cover both half-diameters plus 40 mm. Duplicate bearings and bodies above 32 m diameter are rejected. This is local clearance only. Check attached payloads separately. Mass and cost are provisional. The model uses a convex core collider and approximate box proxies for the collars.

KSP owns the model, materials, texture and colliders. One body and eighteen named collar transforms are authored offline. Inactive slots stay in memory and their game objects are disabled. The module keeps at most 18 slot references of each kind per hub. Each active collar adds 272 rendered triangles to the 512-triangle body, up to 5,408 triangles. These are geometry counts, not measured GPU costs. Transforms and attachment nodes change on restore or explicit edits. The module has no frame callback, listener, static craft registry or runtime mesh factory. A temporary editor component draws a single IMGUI window while open. It releases its control lock on disable and is destroyed on close or loss of the selected part. Temporary edit snapshots are local. Drag cubes refresh on start and committed geometry changes.

## Evidence and limits

The offline suite checks 1,608 regular configurations plus presets, wraparound, invalid inputs and connection guards. Package tests inspect the indexed surfaces, 18 collar transforms, end planes and collision proxies. PH-01 package contents remain unchanged. The schematic is original. The binary format reference is listed in the [PH-01 notes](prototype.md).

The original PH-02 VAB test confirmed side growth and diameter cycling. Removing a side, disabling an unoccupied axial port or selecting a smaller preset triggered a NullReferenceException in AttachNode.DestroyNodeIcon. The editor reported the rollback under Auto Fit. Version 0.2 calls the KSP cleanup method only for a live icon with a renderer and clears the cached icon reference. The field is now labelled Status.

The build runs the removal code with test doubles for missing, live, incomplete and stale icons and 35 layout transitions. The operator reported successful in-game retesting of the 0.2 fix. Version 0.3 passes offline checks including mixed bearing tokens, dormant sizes, schema validation and decimal input. Live editor interaction, craft reconstruction and flight with 0.3 remain unverified. The [PH-01 VAB comparison](measurements.md#paired-vab-comparison) is historical context only. PH-02 timing, allocation and cleanup measurements are pending the [milestone comparison](architecture/performance.md#when-to-measure).
