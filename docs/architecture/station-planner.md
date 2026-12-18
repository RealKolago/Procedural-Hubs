# PH+S station planner · 0.11.0

**Agreed scope, 2026-12-18.** The [source preview](../multi.md#independent-planner-0110) targets stock KSP 1.12.5. The checks below remain acceptance targets until verified in the game. The [0.10.0 workflow and results](../multi.md#field-results) describe the installed version. Follow the [standalone architecture](ADR-0001-standalone-architecture.md) and [editor lifecycle](README.md#editor-lifecycle).

## Two ways to open the editor

| Entry | Starting view | Effect on the craft |
| --- | --- | --- |
| PH+S toolbar button in the VAB or SPH | Station planner, including in an empty building | Plan, preview, save presets and export without creating a temporary part. Leave any open craft untouched. |
| Configure hub on a PH-02 | Editor for that part, with access to station planning | Apply affects only the selected part. Recheck occupied nodes and attachments before applying. |

Keep direct export to a VAB craft or subassembly, the hub root, the existing tree topology and the no-overwrite rule. Keep the direct-connection and zero-extra-length restrictions. Opening the planner from the SPH does not change the export destination. Physical ring closure remains a separate flight concern.

## Work packages and acceptance

### WP1 · Independent station draft

Move plan state, validation and export inputs out of the selected part's lifecycle. Use the same calculations for both entry points. Keep the independent part draft separate. Offer Apply only with a valid part target.

**Check** that an empty VAB can export the default 12/6 plan with 19 parts, 18 parent links and six free seams. Repeat with an existing craft. Closing or cancelling must preserve its parts and attachments.

### WP2 · Stock toolbar

Register one button in the VAB and SPH. Use an original white ring with six spokes and a turquoise hub on a transparent background. Use the tooltip “Procedural Hubs and Stations”. Toggle a single window and synchronise its button when closed via X. Remove the button and event handlers on scene teardown.

**Check** repeated opening, closing, switching buildings and returning from flight. Verify the icon at small UI scales and check for duplicate buttons or windows.

### WP3 · Independent 3D preview

Give the toolbar preview its own scene anchor. The current overlay uses the selected part transform. Preserve that placement for part-based preview. Keep the ghost visual only. Rebuild on relevant draft changes and release owned meshes, materials and anchors on replacement, cancellation, window close or scene exit.

**Check** centring and orientation in both buildings with and without a craft. Confirm that previews create no craft nodes or physics objects. Measure repeated preview cost and idle allocations separately.

### WP4 · One Load station action

Replace the four station load buttons with **Load station**. Restore the complete plan once. Select Ring + inner, Spoke, Station hub or Plain ring inside the station editor. Keep the searchable station and independent part libraries separate and retain existing preset compatibility.

**Check** a 12/6 preset with all four roles. Switch roles without reloading or changing dimensions. A 4/4 plan must generate zero plain segments. Loading a preset must leave the craft untouched.

### WP5 · Undo, redo and history

Provide Undo, Redo and a collapsible history with direct navigation across editor tabs. Cover station and standalone edits, dimensions, node changes, profiles, layouts, locks, Auto Fit, Auto-Fix, preset loads and Reset. Carry the same behaviour forward to future panel, adapter, bracing and hatch controls.

- Store bounded draft snapshots, including temporarily invalid values and lock state. Default to 100 undo steps with a configurable limit. Keep scene objects out of snapshots.
- Record one slider drag, confirmed numeric entry, preset load, reset or compound correction as one action. Three separate increment clicks produce three steps.
- Restore diagnostics and preview on navigation. Tab changes and preview toggles create no entries. A new edit after Undo clears the redo branch.
- Handle Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z while the editor owns focus. Respect text editing and prevent double processing by KSP. Keep applied craft edits under KSP's own history. Draft history never rewrites preset files or exported craft.

**Check** undo and redo across tabs, history limits, direct jumps, invalid drafts and keyboard focus. Undo a correction that changed multiple fields in one step. Verify a subsequent edit clears Redo.

### WP6 · Field diagnostics

Highlight each invalid field and show its actual value, required bound and unit. Example for the [reported ring section](../multi.md#field-results) with both ports at 1250 mm and Width at 2000 mm.

> Ring height is 1000 mm. Minimum required height is 1250 mm.

**Check** heights of 1000, 1249, 1250 and 1500 mm. Only the first two should fail this rule. Test a wider rim port independently. Update diagnostics immediately after editing, loading, undo and redo.

### WP7 · Auto-Fix and parameter locks

Show a contextual Auto-Fix action. Calculate a candidate on a copy, respect every lock and prefer preserving selected port diameters. Show current and proposed values before confirmation. Revalidate the whole candidate and commit it as one undoable edit. On cancellation or failure leave the draft unchanged. Explain conflicting constraints and which locks could be released. Never unlock silently.

| Constraint | Proposed correction when unlocked |
| --- | --- |
| Ring section too small | Raise Width to at least the rim diameter and Height to at least the larger port diameter. Change only deficient fields. |
| Hub clearance | Reuse Auto fit hub and recheck spoke length. |
| Spoke piece too long | Increase the piece count within supported limits. |
| Insufficient spoke length or ring port clearance | Increase the ring diameter only as needed and recheck all clearances. |
| Segment count incompatible with spokes | Offer the nearest valid multiple within bounds. Show both choices on a tie. |

**Check** the reported example with ring diameter 20000 mm, four segments, four spokes and both diameters fixed at 1250 mm. Propose only Height 1000 → 1250 mm. With Height also locked, explain the conflict. Test cancellation, an unsatisfiable plan, coupled corrections and a valid plan requiring no changes.
