# PH-01 · Stack attachment experiment

[Roadmap](../ROADMAP.md) · [Architecture](architecture/README.md) · [Performance tests](architecture/performance.md)

**Experimental.** See [PH-Test-02 and historical timing measurements](measurements.md). Use a separate Windows KSP 1.12.5 installation and a disposable sandbox. Do not rely on these part names or save fields for long-lived craft.

## Build and check

Use Python 3.10 or later, a .NET SDK with Roslyn (tested with 10.0.405), and .NET Framework 4.8 on Windows. From the repository root, pass the game directory containing KSP_x64_Data as the argument.

```powershell
py -3 tools/build.py "PATH_TO_KSP"
py -3 tests/test_package.py -v
git diff --check
git diff --cached --check
```

The build reads local game references, compiles the plugin, runs the layout executable and writes `out/ProceduralHubs-prototype.zip`. Only use an archive from a successful run. Extract its GameData directory into the clean test copy. Keep the stock Squad assets. No dependency downloads or third-party mods are required.

The package contains one DLL, two PART definitions in one config, a shared original model, a generated four-colour texture and the license. The model generator writes a single mesh with 2,544 vertices, 1,236 triangles, one material and three box colliders. These are asset counts, not measured frame or physics costs. The boxes approximate the circular collars. The binary format reference was the [io_object_mu reader](https://github.com/taniwha/io_object_mu/blob/master/mu.py). No upstream code or models are included.

## What to compare

Find **PH-01 Fixed Hub** and **PH-01 Generated Hub** under Structural. Both have top and bottom stack nodes along Y. The control defines phSide0 on +Z in the config. The experiment adds phSide0 during module restoration and reuses the same ID. The side is a stack node. No docking or surface attachment is involved.

Use **Cycle diameter** in the editor to change all three fittings together from 1.25 to 2.5 to 0.625 metres and back. The body and colliders scale with them. **Turn side 90 deg** is available for the generated hub with the side empty. The control keeps its side fixed. Schema 1 saves diameter in millimetres and angle in degrees. Part type fixes the roles and identifiers. Mass and cost use provisional area scaling. Test values are unsuitable for balance comparisons.

Edits support ordinary stack trees only. Remove symmetry before editing. A connected side can resize but cannot turn. The editor operation holds the parent mating point fixed and shifts direct child roots to follow their ports. Actual subtree transforms, undo order, symmetry restrictions, drag refresh and loading order still need game verification. The twelve viewer layouts, wheels and curved junctions are outside this experiment.

![Core wall regression viewed along X, before and after the fix](core-walls.svg)

## Manual test card

Use the same stock parts and repeat each case for both variants. Record KSP build, plugin revision, craft, scene, first failing step and relevant log lines. Preserve a save before changing the build.

1. Inspect both hubs from both sides at all three diameters. Look along the local X axis with the side fitting pointing along +Z. Both side walls must be opaque. Turn the generated side with the port empty and check again. Check the log for loader errors. Place the hub as root. Verify three stack markers and no extra marker after copying, saving and reloading.
2. Connect a stock tank below and a child on the side. Cycle all sizes. Check the lower mating plane and the child's entire subtree. Undo, redo and reload the craft.
3. Attach the hub to its parent by the side instead. Add children on top and bottom. Repeat the size cycle. A turn with the side occupied must leave all three connections unchanged.
4. On the generated hub detach the side, turn once to +X, reattach and save under a different name. Reload directly from disk. Check the persisted angle, node ID and attachments before any edit. Repeat at 180 and 270 degrees. If the generated side loses its attachment, retain the fixed control and record a failure.
5. Launch, quicksave, quickload, switch vessels and revert. Check collisions, joint stability, mass, cost and drag. Repeat in symmetry and verify edits are refused. Do not accept a missing joint or a disconnected child as a successful reload.
6. At major milestones, run the [performance plan](architecture/performance.md#when-to-measure). Compare stock, fixed and generated cases with matching camera and counts. Check the KSP log for `[PH] Start` and `[PH] Destroy` counts after settling. Counts cover started components only and cannot prove native cleanup.

## Lifecycle and evidence

KSP owns the loaded model, shared material, texture, nodes, colliders and drag cubes. PH-01 updates model transforms on restore and explicit edits. It takes temporary position snapshots during an edit and asks KSP for a replacement drag cube on edits or a non-default start. There are no frame callbacks, event subscriptions, retained craft registries, cache or runtime mesh allocations in the module. Three integer counters track starts, releases and live components.

| Check | Current evidence |
| --- | --- |
| Windows KSP 1.12.5.3190 references | Compiled against local game assemblies. DLL references mscorlib, Assembly-CSharp and UnityEngine.CoreModule. |
| Layout tests | 12 layouts, 108 single-axis displacement cases and 6 invalid inputs |
| Package tests | Inventory, node definitions, mesh bounds, two outward triangles per core face, index range, unit normals and collider extents |
| KSP editor and flight | Corrected walls confirmed. PH-Test-02 retained the occupied 270° side through reload, launch and revert. |
| CPU, GPU, physics, idle allocations, memory and teardown | 18 starts and 18 releases in one session. Paired VAB results recorded. Flight timing and memory attribution pending. Confirmed leaks block release. |
