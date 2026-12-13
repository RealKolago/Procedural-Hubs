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

| Control | Behavior |
| --- | --- |
| Add / Remove side | 0–16 equally spaced sides. Changing the count resets custom bearings to regular spacing. |
| Toggle top / bottom | Independent axial ports. At least one total port must remain. |
| Layout | From regular, cycle through radial L, T and Y. A custom layout returns to regular. Axial ports are independent of these presets. |
| Select next port | Cycle through enabled fittings. Side 1 is phSide0. |
| Step | Cycle through 15°, 5° and 1°. |
| Offset + / − | Turn every radial fitting around Y. Zero faces +Z, 90° faces +X. |
| Selected side + / − | Turn only the selected side. The first custom edit rounds regular bearings to whole degrees. |
| Cycle selected / all diameters | Choose 0.625, 1.25, 1.875, 2.5, 3.75 or 5 m. All copies the next preset of the selected port to every slot. |

## Focused VAB check

1. Place a hub as root. Expect four radial and two axial markers. Check the sides and cylinder caps in the editor and part icon. Change count through 0, 1, 2 and 16. Verify inactive fittings disappear and markers do not accumulate.
2. With one side enabled, disable the top for an elbow. Attach a tank to the side. Removing the side or turning it should be rejected. Try changing diameter, then undo and redo. Check for gaps.
3. Start another craft with the hub attached to its parent by a side. Check that the occupied parent connection cannot be removed or turned. Change the opposite fitting and verify that the parent stays fixed.
4. Save a custom layout with an occupied side and one disabled axial port. Reload and verify bearings, individual sizes, active ports and connections. Launch and revert. Inspect the log for [PH02] and exceptions.

## Geometry and ownership

The saved schema stores count, offset, axial flags, regular or explicit bearings and one size code per stable slot. Side IDs follow slot number. Removing sides truncates the active range and preserves dormant sizes. No enabled slot gets renumbered. A candidate cannot delete or redirect a connected slot. Explicit symmetry edits are unsupported. The module checks the parent and direct children before editing, shifts the hub to preserve the parent anchor and applies absolute child positions. Rollback restores the prior specification and positions on a failed drag refresh.

Auto Fit grows a closed barrel to fit the axial flanges, side heights and radial necks. For each pair, the separation at the inner neck radius must cover both half-diameters plus 40 mm. Duplicate bearings and bodies above 32 m diameter are rejected. This is local clearance only. Check attached payloads separately. Mass and cost are provisional. The model uses a convex core collider and approximate box proxies for the collars.

KSP owns the model, materials, texture and colliders. One body and eighteen named collar transforms are authored offline. Inactive slots stay in memory and their game objects are disabled. The module keeps at most 18 slot references of each kind per hub. Each active collar adds 272 rendered triangles to the 512-triangle body, up to 5,408 triangles. These are geometry counts, not measured GPU costs. Transforms and attachment nodes change on restore or explicit edits. The module has no frame callback, listener, static craft registry or runtime mesh factory. Temporary edit snapshots are local. Drag cubes refresh on start and committed geometry changes.

## Evidence and limits

The offline suite checks 1,608 regular configurations plus presets, wraparound, invalid inputs and connection guards. Package tests inspect the indexed surfaces, 18 collar transforms, end planes and collision proxies. PH-01 package contents remain unchanged. The schematic is original. The binary format reference is listed in the [PH-01 notes](prototype.md).

The original PH-02 VAB test confirmed side growth and diameter cycling. Removing a side, disabling an unoccupied axial port or selecting a smaller preset triggered a NullReferenceException in AttachNode.DestroyNodeIcon. The editor reported the rollback under Auto Fit. Version 0.2 calls the KSP cleanup method only for a live icon with a renderer and clears the cached icon reference. The field is now labelled Status.

The build runs the removal code with test doubles for missing, live, incomplete and stale icons and 35 layout transitions. In KSP, place a fresh hub as root, add four sides, remove one, switch each axial port off and on and cycle through L, T and Y. Verify the markers and check the log for exceptions. Repeat with an occupied port to confirm that its removal is blocked. In-game verification of the fix, reconstruction and flight physics is pending. The [PH-01 VAB comparison](measurements.md#paired-vab-comparison) is historical context only. PH-02 timing, allocation and cleanup measurements are pending the [milestone comparison](architecture/performance.md#when-to-measure).
