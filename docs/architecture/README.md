# Proposed architecture

[Design inputs](../design/README.md) · [Milestones](../../ROADMAP.md)

Target stock KSP 1.12.5 with Procedural Hubs as the only installed mod. [ADR-0001](ADR-0001-standalone-architecture.md) records the decision. The [Procedural Parts v2.8.0.0 review](procedural-parts-2.8.0.0.md) remains a technical reference. The [PH-01 experiment](../prototype.md) must verify when KSP resolves saved side attachments. The components below describe planned responsibilities.

## One layout for geometry and attachments

| Component | Responsibility |
| --- | --- |
| Saved hub specification | Store schema version, body dimensions, construction, interior function and material choices |
| Port layout | Store stable port ID, role, enabled state, angle, elevation, diameter, extension and end fitting |
| Geometry solver | Resolve dimensions and clearance, then return one set of local transforms shared by mesh, colliders and nodes |
| KSP adapter | Apply validated changes to attachment nodes, connected parts and symmetry counterparts |
| Appearance | Map surface regions to allowed materials, keeping a built-in fallback |
| Function and balance | Compute dry mass, cost and usable volume, then update the relevant resource or crew module |

Keep persistent IDs independent of list order. Reserve top and bottom IDs, allocate a new radial ID when adding a port, and retain it across rotations. Save individual angles as well as the preset name. A preset edit must not silently move an attachment to a different physical port.

## Geometry and clearance

For a local Y-up frame, use +Z as the top of the plan view and +X as its right edge. For angle θ the outward radial vector is (sin θ, 0, cos θ). Offset the mating center along that vector by the body radius at the port plus the neck extension. Axial normals point along ±Y. Verify the sign convention in the editor.

- For zero ports skip radial placement. For one port use its selected direction. For two ports use the actual angle pair.
- For a regular polygon with one port per face and n ≥ 3, the minimum across-flats diameter from face width alone is **w / tan(π/n)**. Include flange and margin in w. This bound does not cover axial fit, handles or asymmetric layouts.
- For custom layouts check circular wraparound, including 359° next to 1°. Test all necks, rims, grips and reserved exit volumes. Check axial clearances and available height as well.
- Auto Fit grows the affected dimensions when possible. Manual mode identifies the conflicting ports and retains the last valid state on failure.

## Editor lifecycle

1. Read the current specification, attachment graph and symmetry group. Resolve linked, grouped or individual dimensions.
2. Build the candidate layout. Reject duplicate positions, invalid dimensions, occupied removals and blocked exits before changing the craft.
3. Build the replacement geometry and colliders. Preserve the parent connection as the anchor. Move attached child subtrees with their ports and apply the same change to symmetry counterparts.
4. Refresh mass, cost, resource limits and aerodynamic data when relevant. Commit the new specification only after all steps succeed. Restore the previous state if application fails.
5. On reload, rebuild from the saved specification before resolving attachments. Test the actual callback order in KSP. Avoid regenerating meshes every frame.

Size visual geometry in metres. Map KSP node size and bulkhead profile separately. A functional docking module also needs its own compatible type and transform. An integrated port remains experimental.

For trusses, estimate material volume from member cross-sections and lengths. For closed structures use shell area and thickness. Add fitting and equipment mass once. Exclude walls, tunnels and equipment from usable volume and exclude stored resources from dry mass. Calibrate coefficients against comparable parts before setting gameplay values.

## Runtime resource ownership

Follow the [performance and lifetime plan](performance.md). The hub owns its live geometry and subscriptions. A candidate edit owns its temporary resources until commit. On success, transfer ownership and release the replaced objects. On failure, discard the candidate without destroying the active geometry. Keep borrowed materials and shared assets under their original owners.

Use change notifications to invalidate affected work. Keep collision and drag refresh separate from paint changes. Check idle costs, edit spikes and retained objects on the standalone build before measuring integrations.

## Game test matrix

The [PH-Test-02 run](../measurements.md) covers a subset of the matrix. No row is fully qualified. The browser study exercises geometry only.

| Case | Expected result |
| --- | --- |
| Inline, single, elbow, T, Y, custom, 16 sides | Correct positions, outward normals and empty openings |
| Attach by a side, resize, rotate, undo, redo | Parent remains fixed and each child stays on the same ID |
| Remove an occupied port or choose overlapping angles | Clear error and unchanged craft, including symmetry copies |
| Save craft, reload, launch, quickload, switch vessels | Geometry, attachments and selected resources survive |
| Remove an optional visual pack | Default materials appear without changing dimensions or connections |
| Resize a filled tank or occupied cabin | Explicit handling of overflow or occupied seats, no silent loss |
| EVA exit and re-entry | A clear hatch permits passage and an obstructed hatch fails safely |
| Experimental multiple docking ports | Test targeting, simultaneous connections, independent undocking and reload before declaring support |
