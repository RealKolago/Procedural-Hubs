# PH-02 · Multi-Node Hub

Experimental Windows KSP 1.12.5 part. [PH-01](prototype.md) remains available under its original part and module names. Use a disposable sandbox. No additional mod is required. **Start with a fresh craft. The current build accepts only PH-02 schema 13.**

## Visible chart controls 0.11.3

**Source preview.** Windows build, offline tests and in-game validation pending. Keep the 0.11.2 installation until the new package passes its checks.

In the toolbar station planner, drag inside the outlined diagram. The frame turns cyan on hover and during a drag. The mouse symbols below the diagram mark the left button for rotation, the right button for panning and the wheel for zoom. **Centre preview** sits next to **Auto-Fix**. Segment and shared port information now appear above the history buttons. The existing chart bounds and input processing are unchanged. The window draws the outline and icons on repaint with the existing Unity white texture. No additional texture or callback needs cleanup.

### Next in-game checks

- **T12-R3** · Open the empty VAB and SPH. Check the frame against the actual hit area after moving the window. Verify each mouse symbol, active hint, centre action and footer with Details on and off. Hide the preview, then try an invalid plan. Check the disabled controls and confirm Auto-Fix remains accessible. Check that the standalone planner still offers Centre preview and part editing still offers Apply.
- **T13 follow-up** · Save an independent hub with a unique name. Verify the exact title in the list and name field after refresh and restart. Keep existing presets.
- **T14** · Deferred from 0.11.2 at the player's request. No in-game pass yet.

### T14 draft history

1. Start a fresh toolbar session. Check Initial draft and disabled Undo and Redo. Drag Hub core continuously through several values. Release outside the slider. Expect one entry, one Undo to the original and one Redo to the final value. Repeat with Shift and in the standalone part editor. Drag back to the starting value and check that no edit is added.
2. Try separate fine-step clicks, a confirmed numeric edit, a parameter lock and a docking change. Undo and redo each. Verify values, warnings, diagram and preview together. With the pointer over the window and no active text field check Ctrl+Z, Ctrl+Y and Ctrl+Shift+Z.
3. Enter an invalid plan. Cancel the Auto-Fix review, then reopen and confirm. Only confirmation adds a correction entry. Undo must restore the invalid draft and its warning. Redo must restore the corrected draft.
4. Load a different station preset, then Reset. Undo both in sequence. Jump to an earlier step via History. Make a new edit and confirm Redo is disabled. Switching roles, toggling preview, moving the ghost and centring it should add no edits.
5. Check the configured 100-edit limit and scrolling separately. Record any unexpected grouping with the starting value, final value and a history screenshot.

## Chart input 0.11.2

**Windows build and installation passed** at `e22790873d2c1c640e154709ffb08db575ae74c5`. All C# checks including ChartBounds and all nine Python tests passed. Nine presets, PluginData and 90 managed files were preserved.

**T12-R2 passed all six reported groups** in KSP-Dev. The empty VAB detected chart hover before and after moving the window. Rotation, pan, zoom and centring worked without changing the stock camera or history. Drag release outside, Alt+Tab, hidden preview, History, Auto-Fix and editor close behaved as expected. The player observed no 3D preview during Auto-Fix. A placed capsule remained unchanged. Compact and longer tooltips were readable. The empty SPH passed opening, motion and reset. The player requested a more obvious control surface.

**Build** · Run `python tools/build.py "<KSP root>" --multi`. Preserve PluginData.

The toolbar planner now samples mouse input once per frame over the small diagram. The window owns the drag and uses the same bounds and scale as the texture. A drag can continue outside until release. Focus loss, disabled preview, another workspace or a modal dialog cancels capture. Movement changes the ghost transform only. No temporary part, new camera, event subscription or mesh rebuild is needed. The tooltip box follows the text size. Performance and flight remain unmeasured.

### T12-R2 regression

1. Open a fresh empty VAB without ever placing a part. Hover over the chart centre and its corners. Look for **Chart active** in cyan. Move the window and repeat at another resolution. Outside the chart the hint returns to **3D via chart**.
2. Left-drag to rotate and right-drag to pan. Check **Rotating preview** and **Panning preview** and verify visible motion. Release outside, move back and check that motion stops. Try losing focus mid-drag. Wheel both ways over the chart. Centre preview must restore the original framing.
3. Compare history and dimensions before and after. The stock camera and empty craft must stay unchanged. Repeat with a placed part and in the SPH. Check that the shelf, history, hidden preview and Auto-Fix dialog suppress chart input and closing the window releases editor controls.
4. Check that all four role hints fit on one line and longer editor hints remain readable.

## Planner controls 0.11.1

**Windows build and installation passed** with all C# checks, 9/9 Python tests and nine presets preserved. T12-R1 in KSP-Dev was partial.

- R1.1 and R1.5 passed. The UI was legible, with a request for smaller role tips. Normal and Shift drags, step buttons and numeric edits worked.
- R1.2 failed. In an empty VAB all three chart gestures had no effect. Centre preview worked after a part was added, the view moved and the part removed. Camera isolation and unchanged history during successful gestures remain unverified. The cause was not established.
- R1.3 passed. The 12/6 plan showed one through four real pieces per spoke and 19, 25, 31 and 37 total parts respectively.
- R1.4 passed. Reserve kept the full station visible, left a ring-side gap and blocked generation above zero. The gap closed at zero.
- Independent preset naming and T14 drag grouping still need explicit retests.

### Findings from 0.11.0

- T11 passed in the empty VAB. The toolbar, tooltip, window and cleanup worked.
- T12 was partial. Framing, position, visibility, role changes and teardown worked. No perceptible slowdown was reported. Stock camera motion required a placed part in the tested setup. A 100 m ring required two pieces because 45.875 m exceeds the 32 m limit. The preview drew an extra line across the centre of each piece and switched to a single part when external space was requested.
- T13 passed station loading, all four roles, library management and restart persistence. The 16-segment, eight-spoke plan used 33 parts after raising Hub core from 2563 to 3326 mm. Independent part loading worked, but the selected title was Hub instead of PH-Hub-T13. The cause remains unconfirmed.
- T14 has a confirmed grouping defect. A single drag recorded multiple changes. Other history checks remain open.

### Retest on 0.11.1

1. Open the toolbar in an empty VAB and SPH. Check readability over the parts list and tooltips. Drag **on the small station chart** with the left button to rotate the ghost or the right button to pan. Use the wheel there to zoom. Centre preview resets the frame. Check that the ship, camera, plan and history are unchanged by these controls.
2. With the default 12/6 plan, check the ring outline and segment ends. At one piece per spoke expect 19 parts and no mid-spoke seam. Two pieces give 25 parts with one real seam per spoke. Check both exports. Only the preview lines changed. Keep the existing mesh and collider tests.
3. **Reserve** was Other parts. It is the total space in mm per spoke for manually fitted hardware in addition to stock docking pairs. With one piece, direct connections and Reserve 97, expect 20778 mm per spoke. Show the full assembly with an illustrative gap at the ring end. Check stock docking gaps separately. Export still requires all Direct and Reserve 0.
4. Drag Hub core continuously and release, including a release outside the track. Verify one history entry, one Undo back to the original and one Redo to the final value. Repeat with a standalone slider. Test dragging back to the starting value, changing tabs and cancelling. Check that a later click is separate.
5. On Geometry select a numeric field or slider and check the fine-step row. Try ±1, ±10 and ±100 mm, then enter a value directly. Hold Shift before a drag for finer adjustments. Counts remain integers. The upper and lower bounds still apply.
6. Check the button order Ring junction, Ring segment, Spoke, Station hub. Hover over the first two for the distinction. Load the 16/8 station and verify eight highlighted junctions or eight intervening segments. Preset role IDs remain unchanged.
7. Open Independent parts with no selection. Verify the empty name blocks Save new. Enter a unique title, save and check the selected row and confirmation against the title. Refresh, reopen and restart. Check the exact title again. Repeat for Stations. Existing titles are preserved. Use Rename to correct a previously saved title.

## Independent planner 0.11.0

**Windows build verified.** The player reported that compilation, C# offline tests, 9/9 Python tests and installation passed. Five presets were preserved. Flight and performance measurements remain open. Build with `python tools/build.py "<KSP root>" --multi`. Preserve PluginData. Schema 13 and the direct craft format are unchanged.

1. In an empty VAB or SPH, click the ring with six white spokes and a cyan hub. The stock toolbar button opens the station planner. **Centre preview** places the overlay in front of the current editor camera. The initial view stays fixed in world space while you move the camera. Use Configure hub on a placed PH-02 to edit that part with Apply.
2. Select a row under Presets → Stations and click **Load station**. The complete plan opens on Station hub. Switch roles to inspect other dimensions. Keep independent part presets on their own tab.
3. For direct plans the toolbar shows the entire station. With docking hardware or extra lengths it previews the selected part. Generate station still requires direct connections and zero extra length. Export to a VAB craft or subassembly, including from the SPH. Existing craft and files remain protected.
4. **Auto-Fix** is available for invalid plans. Mark a field with **L** to exclude it from automatic correction. Manual changes, preset loads and Reset can still change its value. Auto-Fix preserves spoke count, ports, docking and extra hardware. Choose between tied segment counts, inspect the proposed values, then confirm or cancel. Select compatible stock docking sizes manually.
5. Use **Undo**, **Redo** or **History** across draft tabs. With the pointer over the draft window and no text field active, use Ctrl+Z, Ctrl+Y or Ctrl+Shift+Z. History covers draft edits including locks and corrections. Applying a part edit, resynchronising with KSP or closing the window ends the current history. Files and applied craft changes are outside draft undo. Set `PH_PLANNER.historyLimit` in Multi.cfg (default 100, range 1–1000).

### Acceptance for the source preview

Follow the [seven work packages](architecture/station-planner.md). Repeat the 12/6 export and 4/4 height case below. Include an empty editor, a loaded craft and an occupied part. Confirm a slider drag yields one edit, switching tabs yields none, invalid values return on Undo and a new edit clears Redo. Check focus against stock keyboard shortcuts, scene changes, icon cleanup and repeated preview memory use. Record 0.11.0 results separately from the historical tests.

## Station export 0.10.0

**Experimental Windows build.** See the [field results](#field-results) and the [next editor plan](architecture/station-planner.md). Use a disposable save and back up PluginData. No ReCoupler installation is required to exercise the tree.

### Named presets

Open Presets, choose Stations or Independent parts, and search by title. Save new stores a new file under GameData/ProceduralHubs/PluginData with a generated identifier. The two libraries are independent. There is no slot limit. The old Station0–7 and Part0–7 text files appear in their respective lists without a migration write. Select a row to load it, rename it, replace it or delete it. Confirm destructive actions with a second click. Each of the four Load buttons restores the **entire station plan**. The button selects which role to preview and prepare for Apply. Apply changes only the selected PH-02. Generate station uses the complete plan.

### Generate a complete craft

1. Place a fresh PH-02, open Station editor and configure the plan or load a station preset. Disable all three Stock docking pairs and set Other parts to zero. Equal spoke pieces are supported.
2. Choose **Generate station** to see a full overlay centred on the selected PH-02. Check the part count and free seams. Back discards the overlay. Apply continues to edit one part.
3. Enter a new name. Save as VAB craft writes to the current save under `Ships/VAB`. Save as subassembly uses `Subassemblies`. Existing files are never overwritten by the exporter. Save any unrelated work before opening the generated file through the stock editor.
4. The central hub is the root. Each spoke owns one branch segment followed by its sector's plain segments. For N segments, S spokes and P pieces per spoke expect 1 + S × P + N parts, exactly S × P + N parent links and S free pairs of matching rim nodes. The default yields **19 parts, 18 links and 6 free seams**. A geometric match alone supplies no connection force. Physical seam closure and optional mod interoperability need separate flight checks.

Before export the editor held only a single role draft. The new overlay uses the same part profiles at their planned positions. The window owns the overlay and releases it on Back, replacement or shutdown. Only explicit shelf actions scan or write files. The generator builds a bounded tree on request and serialises on save. No active ship replacement or flight hooks are added.

### Field results

Reported on 2026-12-17 and 2026-12-18 for PH-02 0.10.0 in the Windows KSP 1.12.5 development installation without ReCoupler. Build with `python tools/build.py "<KSP root>" --multi`. The local build, packaged offline tests, DLL version, archive integrity, backup and installation passed. Existing presets and PluginData were preserved. The following results are player reports, separate from the build checks.

| ID | Check | Result |
| --- | --- | --- |
| T01 | Generate a station and import the VAB craft | PASS |
| T02 | Named presets | PARTIAL. Saving, scrolling, renaming, replacing and deleting were observed. Confirm the four load actions below. |
| T03 | Export and use a subassembly | PASS |
| T04 | Split spokes | PASS. The 4-segment, 4-spoke example with two pieces per spoke shows 13 parts and 2.1875 m per piece. |
| T05 | Odd segment count | PASS |
| T06 | Save and reload | PASS |
| T07 | Flight and physics without ReCoupler | NOT TESTED |
| T08 | Flight with optional ReCoupler seam closure | DEFERRED. ReCoupler was absent. |

**Finish T02.** Save a distinctive plan with 12 segments and 6 spokes, then change a dimension in the draft. Select the saved row and choose **Load Ring + inner**. Check that the saved dimensions return and the branch segment is selected. Repeat from the same preset with **Load Spoke**, **Load Station hub** and **Load Plain ring**. Expect the same plan each time with a different active role. No Apply is needed. Generate station should show all 19 parts with one piece per spoke, direct connections and zero extra length. A 4/4 station uses only branch segments, so it cannot demonstrate a plain segment in the assembled preview.

**Ring section warning.** With Width 2000 mm, Height 1000 mm and both port diameters 1250 mm, “Enlarge ring section for ports” blocks generation. Set Height to at least 1250 mm. Width must accommodate the rim port and Height must accommodate both diameters. Ring dia. controls the centreline diameter and can stay at 20000 mm.

### Remaining coverage

Group results above do not certify every edge case. Retain these checks for regression testing.

- Check both legacy libraries, at least nine entries each, search, cancellation, duplicate names, restart, malformed files and a read-only folder.
- Inspect transforms, dynamic node IDs, attachment directions and schema 13 fields after a second save. Check both axial attachment choices on the hub and rejection of duplicate exports or external hardware.
- Check preview teardown, unchanged existing attachments, collider clearance, memory and repeated overlay cost.
- For T07 provide control and power, then check launch, quickload, revert and stability at the free seams. For T08 repeat with the optional mod and verify physical closure in flight. A visually continuous ring does not establish a joint.

## Station chart fix 0.9.0.1

The 0.9.0 VAB report showed detached spokes and segments outside a moved editor window. The chart now draws a single local texture. Each editor owns one 256 x 256 mask, a color buffer and a texture, refreshed after a plan or role change. Disabling the editor drops both buffers and destroys the texture. No change to physical parts or saved plans.

Offline checks cover four role highlights, clear borders and connected spokes with 3, 7, 12 and 64 segments. In KSP 1.12.5, open the default 12/6 plan, move the window across the VAB and check the diagram at two UI scales. Switch roles and tabs, cancel and reopen. Confirm the chart stays inside its panel with no stray lines. In-game retest and memory profiling pending.

## Station editor 0.9.0

![Before and after, schematic plan views](station.svg)

Build with `python tools/build.py "<KSP root>" --multi` on Windows with stock 1.12.5. Extract the archive at the game root. Use a disposable sandbox and fresh parts. The station editor stores a plan snapshot on each configured PH-02. Applying a change only updates that part. Reload a common preset when building the next part. The last valid plan is also remembered in memory across editor windows, including after Cancel. Cancel leaves the craft unchanged.

1. Open Configure hub on a fresh PH-02. Switch between Standalone part editor and Station editor. Check that the independent draft survives. Turn on Show Preview.
2. Select Ring + inner in Geometry. Start with a 50 m centreline circle, 12 segments, 6 spokes and a 3.75 m hub. Check the 30 degree sector and 20.875 m direct spoke. Use a branch at every second segment and Plain ring elsewhere. The diagram is schematic.
3. In Docking toggle Ring - ring alone. The shared radial diameter should still allow 625 through 5000 mm. Enable either radial pair to limit it to 625, 1250 or 2500 mm. Choose a supported diameter if a previous custom value blocks Apply. Use Auto fit hub for larger fittings.
4. With all three pairs enabled at 1250 mm, expect 19.7434672 m per spoke before display rounding and 48 separate ports. Two pieces and 1000 mm of other parts per spoke give 9.3717336 m each. Extra parts and joins between pieces are manual. The parts counter excludes these extras.
5. Save a named station in Presets. Load Hub, Spoke, Inner and Plain separately onto fresh parts. Apply each, reload the craft and check attachment planes, preview cleanup and occupied-node protection. Check the standalone library independently. Preserve PluginData when upgrading.
6. Manually add matching unshielded Clamp-O-Trons at each planned interface. Test a partial arc, clearance at the inner node, flight, quickload and revert. Check long sectors particularly carefully as the single convex collider bridges the inside of the arc.

Distances use nominal stack spacings from stock 1.12.5 configs (Jr. 147.4114, standard 282.8832 and Sr. 290 mm). Each radial pair subtracts two spacings. Each rim face moves back by one spacing along its tangent. The plan assumes matching ports. Physical docking, closure and compatibility have to be checked in game. Integrated docking, automatic external hardware placement, interior variants, resource use and balance are future work.

The editor caches chart positions and labels on plan changes. A single value snapshot is shared. Preset disk I/O runs on explicit shelf actions. The existing part and ghost owners release replaced meshes and clean up on cancellation or destruction. Windows compilation and offline geometry tests passed, including 24 size and interface combinations. In-game UI, preset disk round trips, editor and flight results, managed and native memory, CPU, GPU and physics costs remain unmeasured.

![Schematic top views at 1.25 m port diameter](multi.svg)

## Install and try

Use the [prototype prerequisites](prototype.md#build-and-check) and run these commands from the repository root.

```powershell
py -3 tools/build.py "PATH_TO_KSP" --multi
py -3 tests/test_multi.py -v
```

With KSP closed, move the previous `GameData/ProceduralHubsMulti` folder outside GameData before extracting `out/PH-02.zip` at the game root. The new archive uses only `GameData/ProceduralHubs`. Do not load both copies. Preserve unrelated files if PH-01 is installed. The PHMultiHub part, PHMulti module and ProceduralHubsMulti.dll retain their identifiers. Find **PH-02 Multi-Node Hub (experimental)** under Structural. Save test craft separately. Removing the folder disables parts used by those craft.

## Saddle profile (0.8.9.3)

![Top view of the same gap between two arms in 0.8.9.2 and 0.8.9.3](throat.png)

The outlines are orthographic projections of the generated triangles. The opening faces up. At 50% Joint in this example the saddle reaches 67.7 mm closer to the axis. The side walls keep their original tangents. When core clearance is tight, the curve uses only the available depth so eligible saddles remain visible. The same geometry drives preview and flight, with unchanged triangle count and node positions.

For a focused VAB check, use a regular cylinder with six 1250 mm arms, Overall 3750 mm, Core 2563 mm, Side 593.5 mm, Core height 2000 mm, linked 375 mm ends and Blended at 50%. Look straight down between two arms. Compare the preview and applied U, then check the upper and lower fillets under oblique light. Repeat at 25% and 100%.

## Saddle transitions (0.8.9.2)

![Blended at the same dimensions before and after extending the saddle](saddle.png)

Offline render of the generated skins under the same oblique light. Use a regular cylinder with six 1250 mm arms, zero offset, Core 2563 mm, Overall 3750 mm, Side 593.5 mm, Core height 2500 mm and linked 375 mm ends. Set Blended and Joint 100%.

The previous saddle ended on the tube flanks. Now each side follows the upper and lower fillet arcs from 67.5 degrees around the arm to the core. The saddle copies the arm positions and normals along those boundaries. The barrel, arms and saddle remain separate closed surfaces within the same render mesh. A continuous appearance under KSP lighting still needs visual verification.

Each saddle now uses 300 vertices and 596 triangles. The editor preview reuses two rows of points. No collider, node, persistence or flight update changes.

1. Orbit the preview and applied hub under grazing light. Check above and below the gaps between arms for pinching, visible lines or flicker.
2. Vary Joint from 100% to 50% and back. Check the reserve near the end of each arm. Confirm that Cancel restores the original shape.
3. Save and reload, then verify the shape at launch.

## Blended saddles (0.8.9)

![Uniform and Blended at the same dimensions](blended.png)

Offline render of the generated skins. Both cylinders use six regular 1250 mm arms at Joint 100%, Core 2563 mm, Overall 3478 mm, Core height 2400 mm and separate Top and Bottom extensions of 400 and 250 mm.

Under **Cylinder > Rounding**, click **Joint mode** to switch between **Uniform** (default) and **Blended**. Keep the same Joint percentage to compare. Blended adds a curved saddle across each eligible gap. In 0.8.9.1 the fillet also grows above and below each side arm. The radius varies smoothly with the squared sine of the angle around the arm. Neighbor clearance controls the flanks. The top and underside can use up to one quarter of the diameter, leaving 100 mm straight at the tip. In the example the radius varies from 9.3 to 312.5 mm. At zero percent no saddles appear. A low percentage can leave the saddle inside the body, in which case it is omitted.

The first version considers consecutive equal-diameter arms separated by at most 75 degrees, with half the chord between their roots at most 1.16 times the arm radius. A visible saddle also needs enough extension behind the 100 mm straight reserve. The editor shows how many pairs qualify. If none fit, increase Joint, reduce Core at fixed Overall, or increase Overall at fixed Core. Other shapes retain their existing joints.

The saddle is a closed render surface overlapping the body and seats. Its hidden back is inside the hub. This is a visual experiment. The saddle itself adds no collider or mass. The upper and lower fillets can increase the minimum core height, moving axial attachments and updating the mass estimate. A smaller manual height rises to the required minimum. Side node locations stay fixed. In 0.8.9.1 each saddle added 170 vertices and 336 triangles to the existing skin. Draft refreshes used one row of points. Applied meshes use the existing part ownership and disposal paths. No new flight updates or materials.

### Focused VAB checks

1. Reproduce the image settings. Expect six blended pairs. Orbit the preview and applied hub, especially at grazing angles. Check the edges for seams and flicker.
2. Switch between modes with parts attached at fixed Joint and 2400 mm height. Verify the attachments stay put. Repeat from Uniform at 1950 mm and check that Blended raises the height to 2323 mm. Inspect both the top and underside of each arm. Cancel a preview and check the previous shape returns.
3. Set one side to 625 mm in Expert ports. Expect four pairs. Set Joint to zero and verify all saddles disappear.
4. Save and reload a Blended hub. Verify mode, appearance and attachment positions in the editor and at launch.

## Core height and number entry (0.8.8)

![Same mesh settings with automatic and manual core height](height.png)

Offline renders of the generated skin with Joint at 100%. The left core measures 2382.7 mm and the right measures 3400 mm. Both use the same side node radius.

**Dimensions > Core height** sets the height of the solid center in whole millimetres. Slopes and port extensions are additional. Use the slider or type a value up to 32000 mm. **Auto height** follows the minimum from side port sizes, joint clearance and edge rounding. A larger minimum raises an existing manual setting. A typed value below the minimum is rejected. Tube arms retain their own lengths. Schema 13 stores zero for automatic height.

**Rounding > Joint** shows the tightest side radius at the current percentage, its maximum in mm and the limiting dimension. For a Core limit increase Core while keeping enough Side extension. For a Side limit increase Overall with Core fixed. The last 100 mm stay straight. The port diameter also caps each radius at one quarter of that diameter.

**Focused VAB checks for KSP 1.12.5** (pending)

1. Select digits with Shift and arrows, double-click or Ctrl+A. Try Left, Right, Home, End, Backspace, Delete, paste and the numeric keypad. Clear the field completely. Escape discards the buffer. Enter, Tab or clicking away previews a change. Apply commits it. Check keyboard shortcuts after closing the window.
2. With six regular 1250 mm sides, set Overall to 3478, Core to 2563 and Joint to 100%. Expect about 9.3 mm. Change Core to 3000. Expect Side 239 mm and Joint 117.5 mm. Check that editing Side as 457,5 restores the first case.
3. Attach parts above and below. Set Core height to 2500, apply, save and reload. Check the axial attachments and unchanged side positions. Restore Auto height, then cancel and verify the applied height remains.

Only completed number edits update the preview. The window owns the text buffer and keyboard lock. Leaving the field drops keyboard capture and disabling the window releases the editor lock. Existing mesh ownership and cleanup apply. No new flight callbacks.

## Joint rounding and editor changes (0.8.7)

This development build drops all previous PH-02 save formats. Place new parts in a disposable sandbox. Old craft and vessels are unsupported. No save files are deleted by the plugin.

![Generated four-way hub with sharp and rounded roots](joints.png)

Offline mesh comparison. The core diameter and the radial node circle remain fixed. Larger joints can raise the body height to keep the root below the rim.

- **Rounding > Joint** blends solid side extensions into the actual wall and axial extensions into flat end faces. The default is 0%. Each port uses its own available space at 100%, allowing for neighbours and a straight 100 mm grip zone. Sloped ends retain their separate Port blend. Tubes keep their own section control.
- **Transitions** groups the Body and Port radii, linkage and Inward/Outward controls with the slope settings. The units toggle also affects polygon corners. Joint always uses percent.
- **Dimensions** buffers typed numbers until Enter, Tab or a click outside the field. Side accepts half millimetres with a decimal point or comma. Other dimensions take whole millimetres. Apply commits the preview.
- When the layout raises the minimum core diameter, the preview shortens the sides down to 100 mm before increasing the node circle. **Auto Fit** next to Dimensions remains accessible when Layout is collapsed. It tries Compact fit and can reset incompatible fixed radii if needed.

Each rounded root adds six rings of 32 vertices to the existing body mesh. Preview geometry uses the same sampling code. No new colliders, renderers, update loops or materials are introduced. The part retains ownership and releases replaced meshes on edit and destruction. The editor owns and clears its preview buffers. Extension collision, in-game performance and EVA interaction remain unverified.

### VAB regression check

1. Place a new Beveled Polygon, five sides, 1.25 m ports, both transitions at 30 degrees. Set Overall to 3478, then Core to 2195. Verify Side shows 641.5.
2. Select six sides. Expect Core 2563 and Side 457.5 at Overall 3478. Try the sliders, then collapse Layout and check Auto Fit.
3. Type Side as 457,5 and 457.5. Try Top and Bottom with the ends unlinked. Verify Enter, Tab, clicking another field and Apply. Partial input must not resize the hub.
4. Compare Joint 0%, 50% and 100% on a cylinder and both polygons. Check the last 100 mm stay straight. Check flat and sloped ends and the linked and split directions.
5. Apply, save and reload a new craft, including a Tubes part. Check attachments in flight and after revert.

**Historical notes follow.** The compatibility instructions for previous releases do not apply to the current build.

## Port extensions (0.8.6)

![The same 2.8 m core with flush nodes and with extensions](extensions.png)

Offline render of the generated meshes. New solid hubs start with 150 mm straight extensions. The last 100 mm are reserved for future tangential handrails, even without handles. Body and slope rounding end before this zone. The example uses longer extensions.

Open **Configure hub > Dimensions (mm)**. All five values have a field and slider. Changes are staged until Apply.

- **Overall** displays ⌀ or Ø when available in the active font. Its value is twice the distance from the centre to a side node, even with one or an odd number of sides. This changes the shared projection while preserving the core. It does not measure polygon corners or axial height.
- **Core** is the diameter across tangent walls. **Side** is the distance from the wall to each side node. Editing either selects Manual fit and holds 2R fixed. Side allows half millimetres. If the core is at its minimum, increase Overall first. With zero sides only the core diameter is available.
- **Top** and **Bottom** add length beyond the respective transition. Use **Ends: linked** to change them together or **Ends: separate** to set them independently. This link is separate from slope settings.
- Auto Fit and other geometry edits can change the core and thus 2R. The radial node diameter is limited to 32 m. At some inward rounding settings the requested core cannot be reached in whole millimetres. Change rounding or select a nearby value.

Older solid craft load with their original node positions. **Enable extensions (150 mm)** opts into schema 12. Check the preview before applying, as edge limits can also change. Keep a separate save for older plugin versions. Tubes retain their own length controls.

Extensions use the existing render mesh and preview buffers. Port reach changes invalidate the mesh on edit. The part releases replaced meshes and disposes its own meshes on destruction. The core collider stays unchanged. Long extensions have no separate collision surface. Mass and cost remain experimental. No new in-game measurements are available.

### Focused VAB check

1. Open a previous solid craft, check node locations, enable extensions and cancel.
2. On a new cylinder choose one side. Set Overall to 4000, then Core to 2800. Verify Side reads 600 and the side node is 2 m from the centre.
3. Set Side to 800. Check Core becomes 2400 and Overall remains 4000. Repeat with three sides. A setting below 100 must block Apply.
4. Unlink ends. Set Top to 400 and Bottom to 250. Check attached parts in preview and after Apply. Check a rounded polygon and an axial slope.
5. Save a copy, reload, check flight and revert. Verify Tubes still have their original controls.

## Side supports (0.8.5)

![A straight blue module against a cylinder before and after adding a flat support](side-seats.png)

A round side port meets a cylinder at a tangent. With six 1.25 m sides and Standard fit, the 2.682 m body left about 155 mm of space at the outer edge. A plain circular support now fills that space up to the existing node plane. The offline render shows the same generated mesh with and without the supports and an illustrative blue module.

Supports appear on solid bodies where the wall curves away or a flat face is too narrow. They also appear at unused side ports. Tubes, axial nodes, node sizes and attachment distances are unchanged from 0.8.4. The overlay uses the same rim coordinates. There is no docking function or separate collider.

Each support adds 130 vertices and 128 triangles to the existing render mesh. The part reuses the mesh until its geometry changes and releases it on replacement or destruction. The preview only updates its own buffers. Unrounded cylinders retain their original shared collider. No in-game performance numbers have been measured for this change.

### VAB check

1. Choose Cylinder, Regular, six sides, 1.25 m, Standard. Attach a straight 1.25 m part. Look down at the seam and inspect both sides.
2. Change the offset on a free hub. Check the preview and applied geometry. Try a rounded polygon and a flat square face.
3. Switch to Tubes on a copy. Verify the ends remain plain. Reload a saved craft and check attachment alignment.

## Flush stack nodes (0.8.4)

![The previous collar cuts through the taper on the left. The same body with bare nodes is on the right.](flush.png)

Offline comparison using the generated tube mesh and the original PH-02 collar profile. Both ends are 2.5 m and the six sides are 1.25 m. The former neck extended 0.75 m into each taper. Removing the collar also removes its box collider. All PH-02 shapes use the core collider and bare stack nodes. Tube length now ends at the attachment plane. The preview uses the tube outline or a flat guide for solid bodies. Add a separate docking part when needed.

**Older craft:** Node IDs and stack sizes are unchanged. Nodes move inward by 20% of the port diameter (250 mm at 1.25 m and 500 mm at 2.5 m). Stored positions of attached parts are not migrated. Keep the original save and test on a copy. Detach and snap parts back onto the new planes in the editor if needed. Avoid upgrading active flights in place.

### VAB regression check

1. Place a new Tubes hub with the dimensions above, 100% Corner and Auto lengths. Inspect both tapers and the six ends from several angles.
2. Snap separate 1.25 m and 2.5 m docking parts to matching nodes. Verify alignment after changing length, applying, saving and reloading.
3. Switch to a solid body and inspect the node centres. On curved walls a flat attached part meets the tangent plane at its centre. Check flight and revert on a copy.

Earlier sections below describe the controls and measurements in those versions.

## Independent tube arms (0.8.3)

![Equal arms, extended top and bottom, then different widths with 40% corners](tube-arms.png)

Offline views of the generated body mesh without attachment collars. The middle example changes only the axial lengths. The right example uses a smaller top and a wider bottom with short transitions to the central joint.

Choose **Layout > Body > Tubes**. One **Corner** slider applies to the whole body. Its radius is a percentage of half the tube width. New tubes start round at 100%. Set 0% for square or any intermediate value for rounded corners.

- Select **Top**, **Bottom** or **Side** in Ports. Side controls all radial arms together. Set all copies the width across groups while keeping separate length settings.
- **Auto** uses the shortest length that clears the joint. **Manual** offers a slider and millimetre input. Length runs from the centre to the base of the collar. The attachment point includes the collar as well.
- Increasing the width or narrowing the angle between arms can raise the minimum length. Check the preview before applying. Equal widths keep a constant section to the centre.
- Older tube saves retain their profile and placement on load. Independent settings use schema 11. Keep a separate craft copy if you need to return to an earlier release.

### Focused VAB check

1. Load a previous tube craft. Check the collars and cancel an edit.
2. On a new four-side tube with both ends enabled, try 0%, 40% and 100%. Set all widths to 1.25 m.
3. Set Top to 2300 mm and Bottom to 1400 mm. Leave Side on Auto. Check that each length edit moves only its own group and that attached parts follow on Apply.
4. Try widths of 0.625 m on Top and 1.875 m on Bottom. Save, reload and verify the preview and attachments in flight.

The following section records the previous controls and save formats for comparison.

## Tube bodies and percentage defaults (0.8.2)

![Four radial and two axial tubes with three different closed sections](tube-sections.png)

The three views use the generated mesh vertices and normals at 1.25 m, without the round attachment collars. The rounded square uses 40% of the half width. These are offline renders.

Select **Layout > Body > Tubes**. The layout, count, Top and Bottom, branch toggles and orientation stay in place. Regular supports 0 through 16 sides with at least one active port in total. L, T, Y, Cross and Ring Segment use their existing angle controls. Use the same Body menu to return to a solid. Cancel discards the draft.

- Round uses the outside diameter. Square and Rounded Square use the width across flats. Rounded Square has a corner slider, presets and step buttons in percent of the half width. Zero gives sharp corners and 100% a circle. All three are closed with round collars.
- The first side supplies the starting size, or the first active axial port on an axial-only body. One size then applies to every slot. Switching to Tubes replaces solid-body rounding, slopes and fit settings. Use a copy when testing. The preview shows the distance from the centre to the collar base. Tight angles lengthen the arms and the 32 m guard remains active.
- Opening a solid hub starts the rounding editor in percent even on older millimetre craft. Changing the unit in the editor is still possible. Opening and cancelling leave the saved configuration untouched. Applying edits uses the chosen units.
- Earlier planar round T, Y and Cross bodies use schema 9. Other tube configurations use schema 10. Previous releases cannot read the new schema.

### Geometry and ownership

![Planar examples from the earlier tube design](tube-joints.svg)

Adjacent arms share half-ellipse samples. Axial branches split those seams. Uncovered sectors use a closed patch, and square axial ends adapt to the radial faces near the centre. The preview and installed skin use the same generator. The existing overlay releases its buffers with the editor, and the part disposes of replaced and destroyed meshes. There is no new flight update. The convex collision proxy uses six support points per tip and can bridge gaps. Mass and cost remain estimates.

### Focused tube check

1. Open a copy of a hub saved in mm. Verify percent on opening, switch to mm and check the same radius. Cancel and reopen.
2. Select Tubes with four sides and both axial ports. Try all three sections. Check the centre from above and below. Verify the 0%, 40% and 100% corner settings.
3. Try one, five, eight and sixteen sides. Toggle Top and Bottom. Try L, T, Y, Cross and a Ring Segment with each branch. Check the gaps when picking and watch the attached parts.
4. Save, reload, copy and edit the copy. Compare Apply with the preview. Switch back to Cylinder. Launch and revert.

## Dual edges and slope angles (0.8.0)

![Sections from the PH-02 mesh buffers before and after the change](dual-edges.svg)

The diagram samples a 3.75 m manual base with 1.25 m ports. The reference uses 1.25 m rises and a 360 mm body edge. The new sections use 45 degrees and 100% rounding at the same drawing scale. They show the skin without collars.

- **Transitions** starts linked on new parts. Choose Degrees for 45 degrees, use 15, 30, 45 or 60 degree presets, or adjust in 0.1 degree steps from 1 to 85. The reference angle is measured from the end plane. Height follows radial run times the tangent, rounded to millimetres. A rise above 16 m blocks Apply. Flat remains the initial end. Auto and fixed mm remain available. Relinking copies Top.
- **Rounding** starts at 25% outward on new parts. The shared direction button reverses both blends. Unlink Body and Port to edit separate values and directions. Relinking copies Body. Body inward extends the wall radius and side attachment planes. Port inward adds a neck to the rise and moves the axial plane. Outward blends keep the end planes. Flat ends retain the original rim and have no port blend.
- Percent presets use the available budget. The shortest active transition limits the range to keep a straight section between the two tangent blends. Fixed values that no longer fit block Apply until corrected. A single sign steps by 0.1 percentage points or 1 mm. A double sign steps by 1 percentage point or 10 mm. Hover over the buttons for help.
- **Side** sets all enabled side diameters together. Mixed sizes are preserved until edited. Expert ports exposes individual side ports and bearings. Set all includes both axial and inactive slots.
- **Compatibility**. Schema 8 stores angle mode as negative tenths (-10 through -850), alongside flat (0), Auto (-1) and fixed millimetres. Schemas 1 through 7 retain the earlier mesh on load. Editing an end, changing the edge blend or resetting opts into the new path. Use copies for testing. Older builds cannot load schema 8.
- **Runtime**. Draft edits compute layout and bounded profile samples. The existing overlay reads those rows. Apply, restore and copy use the same rows for the skin. The convex hull approximates inward curves. Existing ownership, cancellation and destruction paths remain unchanged. No additional flight update or tooltip resources are registered. Absolute mesh dimensions enter the mesh reuse check. Mass and cost remain estimates.

### Focused KSP 1.12.5 checks

1. Load a copy of an earlier PH-02 craft and check attachment alignment before editing. Add a new hub and open Rounding. Check the linked default and all four step tooltips in both units.
2. Select Degrees and cycle all four presets. Resize the axial ports. Verify the angle persists and the height follows. Unlink ends, set Bottom to a fixed height, then link again.
3. At 45 degrees compare all four combinations at 100% with the sections above. Inspect the side inward transition for a second bulge. Compare preview and Apply with attached parts. Repeat on polygon and beveled bodies.
4. Check Side, then an individual side in Expert ports. Cancel a change. Save, reload, copy and edit the copy. Launch, check the attachments and revert. Check the log for exceptions.

The following versioned sections describe earlier controls and test cases.

## Auto Fit 2.0 and draft editing (0.6)

![Barrel outlines at equal scale with four, six and eight 1.25 m ports](auto-fit.svg)

Choose **Configure hub** and change Auto Fit. New parts and Reset use Compact. Older Legacy craft show As saved and retain their sizing until a visible fit mode is selected. Legacy is no longer offered in the menu. Compact uses 40 mm of projected clearance between radial profiles. Standard and Spacious use 100 and 250 mm. These are design margins. They do not include attached modules. Manual specifies the diameter between opposite wall planes in whole millimetres. Use minimum rounds the Compact lower bound up to the next millimetre. Polygon corners can extend beyond this diameter.

For a pair separated by twice the half-angle h, set s = sin(h), c = |cos(h)|. The largest projection of the normalized collar toward its neighbour is max(0.40c + 0.30s, 0.48c − 0.09s, 0.50c − 0.12s). These extrema come from the neck, shoulder and flange of the original lathe profile. Multiply by the sum of the diameters, add the chosen margin and divide by 2s to obtain a sufficient radius on the pair's separating axis. This is a conservative bound for unequal sizes. The existing absolute, side and axial lower bounds, automatic height and 32 m body envelope still apply.

All edits are staged. Reset stages a four-side Compact hub. Cancel, closing the window and switching hubs discard the draft. Apply is the single commit point and rechecks parent, children and symmetry. Details shows port totals and the provisional mass and cost factor. Invalid dimensions block Apply. Unrounded non-legacy fit modes use schema 5. Save test craft separately since older versions cannot open those saves.

Show Preview draws a simplified translucent envelope in the editor camera. Green indicates an allowed edit, amber indicates growth and red marks a conflicting attached port. Removing a port can highlight its original position. An invalid shape without drawable geometry shows an error instead. The cyan cross follows the draft port. The overlay uses the projected parent shift. Attached payloads remain in their committed positions until Apply.

The editor owns the temporary material and its camera callback. The overlay caches bounded lists of local triangle and edge vertices and coalesces rapid edits at approximately 20 Hz. It never creates attachment nodes, physical colliders, drag cubes or scene objects. The editor releases the overlay on cancellation, disable, part loss, preview deactivation and successful commit. Ship changes trigger revalidation. A missing preview shader leaves numeric editing available.

## Manual wall diameter and focus (0.6.1)

In Manual, drag the slider for a coarse change or use minus and plus for one millimetre at a time. Travel is quadratic from the current Compact minimum to the largest whole millimetre within the 32 m body envelope, including polygon corners. The number field remains authoritative while typing. A valid draft supplies its own bounds. Only invalid manual layouts need a fallback Compact calculation. No new frame callback or persisted field is required.

Focused KSP 1.12.5 retest with a disposable craft:

1. Set a cylinder to six regular 1.25 m sides. Choose Manual. Check the left stop at 2563 mm, step to 2564 and back. Type 2562 and confirm Apply stays blocked through repaints. Recover with Use minimum. Check both polygon shapes at the right stop.
2. Drag with Show Preview on. Cancel once, then Apply a new diameter. Confirm the attached tank follows only on Apply. Verify undo and redo.
3. Copy a hub. On the copy, type a different diameter, press Enter to leave the field without applying, then move outside the panel. Pick up the copy and delete it in the parts list. Repeat with an outside click instead of Enter. Verify that the original survives and that no ghost, cross, input lock or window remains. Report separately if picking up the part fails.

## Port growth in Manual (0.6.2)

Increasing an active port via a preset, typed diameter, reset or Set all raises the draft wall diameter to the new whole-millimetre minimum only when necessary. The field, slider and preview use the same proposed layout. Reducing a port preserves the chosen wall diameter. Use minimum still shrinks it explicitly. Direct wall input, saved craft validation, envelope limits and connection guards remain strict. Apply commits the draft and Cancel discards it.

Focused check: start with six regular 1.25 m sides on a cylinder, both axial ports at 1.25 m, Manual at 2563 mm. Apply. Increase Top to 3.75 m. Expect 4125 mm in the draft. Cancel and verify 2563 mm. Repeat and Apply. Reduce Top to 1.25 m and verify 4125 mm is retained. Use minimum should return to 2563 mm.

## Transitions and relative rounding (0.7.2)

![Flat and independently tapered end sections at equal scale](transitions.svg)

The operator confirmed the 0.7.1.1 polygon switch checks. Save 0.7.2 examples separately. Slopes, linking or relative rounding select schema 7. Earlier craft load with flat ends, independent controls and millimetre radii.

- **Transitions** controls each end separately. Flat preserves the previous end. Auto Fit adds a slope with an axial rise equal to half the radial reduction in Compact, the full reduction in Standard, Manual body fit and saved Legacy, or 1.5 times the reduction in Spacious. Manual accepts 1–16000 mm or a slider. Auto heights use the same bounds. The cap apothem is half the configured port diameter, limited to 95% of body radius when necessary. Disabling a node keeps the closed end and its stored port size.
- **Link ends** copies the Top setting, then edits either end together. Auto Fit still derives each rise from that end's diameter. Use linked Manual for equal heights. The central belt stays fixed locally. When attached to a parent, the hub moves to maintain the anchor. The displayed height excludes the collars.
- **Rounding > Units** switches between mm and percentages for both sliders. Edge uses its full available range first. Corner uses the remaining budget. The buttons step by one percentage point and the heading shows resolved mm. Proportions persist as geometry changes. Switching back stores current millimetres. A cylinder has no Corner control.
- Slopes use scaled copies of the belt outline to carry polygon fillets to the cap. A rounded rim joins the taper tangentially in the reference wall section. The simplified convex proxy uses up to 30 points per ring and four rings. It can differ at curved edges. The provisional mass and cost factor includes a tapered wall estimate. No tank volume or curved transition presets are added.

Focused KSP 1.12.5 checks:

1. Load a copy of an earlier craft. Check unchanged dimensions, flat ends and millimetre mode. On a new four-side Compact polygon, set Corner 100% and Edge 0%. Increase all port diameters and check that Corner stays at 100%. Switch to mm and back without a visible jump.
2. Set Top to Manual 600 mm and Bottom to Manual 200 mm. Preview and cancel, then apply. Confirm 800 mm additional height and unchanged local side positions. Check both occupied axial ports and repeat with the hub mounted by a side.
3. Link ends, edit Bottom, unlink and choose Auto Fit on one end. Disable an unoccupied node and verify the slope remains closed. Repeat on Cylinder and Beveled Polygon with rounding.
4. Save separately, reload, copy and edit the copy. Verify undo, redo, launch, revert and log cleanup.

## Rounding (0.7.0)

![Cross sections of a square hub before and after rounding](rounding.svg)

Open **Configure hub > Rounding**. Edge rounds both horizontal rims. Corner rounds the vertical ridges of Polygon and Beveled Polygon. Switching to Cylinder clears Corner in the draft. Both sliders use geometry-dependent stops, one-millimetre buttons and a zero reset. A later change of port layout can invalidate an existing radius. Reduce it before applying.

### Switching polygon bodies (0.7.1.1)

The operator confirmed the 0.7.1 checks and reported a blocked switch from a heavily rounded triangle to Beveled Polygon. Changing the body now reduces Corner to the new maximum if necessary. The draft reports the old and new values. Smaller radii stay unchanged. Edge remains fixed. If Edge alone exceeds the available space, Apply remains blocked. Saved layouts are still validated strictly.

Focused VAB check with three regular 1.25 m side ports, Compact and Edge 0:

1. Apply Polygon with Corner at 935 mm. Choose Beveled Polygon. Expect the preview, slider and status to show the adjustment to 280 mm. Cancel and check the original polygon still has 935 mm.
2. Repeat and Apply. Save a copy, reload and verify the beveled body and 280 mm. Switch back to Polygon and check that 280 mm is retained.
3. Set Corner to 100 mm and switch to Beveled Polygon. The value should stay at 100 mm.

### Adaptive limits (0.7.1)

The combined Edge and Corner budget is bounded by the apothem and the available length on each face after accounting for the turns at both ends. Retain 0.2 percent to avoid degenerate edges. Edge also leaves room for axial port necks. No fixed 250 mm ceiling applies. A regular square with four 1.25 m sides in Compact has a 935 mm Corner stop at zero Edge. Bevel faces can constrain the radius sooner.

The height follows the larger of the original half-height and the largest active side neck radius plus Edge, with a 1 mm minimum half-belt. The top and bottom move symmetrically in preview and on Apply. Radial positions remain fixed in local coordinates. Reducing Edge removes unneeded height. This uses the existing height-dependent mass and cost approximation.

Absolute nonzero radii on unlinked flat ends use schema 6. Without other new options, zeroing both restores the original body path and the previous schema for that configuration.

Focused KSP 1.12.5 checks:

1. Load a copy of an existing PH-02 craft. Both radii should start at zero. Try Cylinder with four regular 1.25 m side ports. Preview Edge 50 mm, cancel, repeat and apply. Check both ends, seams and collar alignment.
2. Switch to Polygon, set Edge 100 mm and Corner 150 mm. Rotate and compare the ghost with Apply. Repeat on Beveled Polygon. Check that connected parts stay in place.
3. Use a new four-side Compact cylinder with 1.25 m ports. Set Edge to 250 mm. Expect height to grow from 1.375 to 1.500 m. Check axial attachments and Cancel, then Apply. Reset Edge, select Polygon and try Corner above 250 mm and at the right stop. Test undo and redo.
4. Save a rounded craft separately, reload and copy. Change just the copy. Detach it with the ghost active, then launch and revert the original. Inspect the console and log for exceptions.

The render mesh samples circular corner arcs and three, five or eight segments per rounded rim. The preview shares these local contours and skips texture bands. The convex collider retains the unrounded envelope, so picking and contacts near rounded edges can extend slightly outside the visible skin. Mass, cost and displayed size still use the original approximation. No native mesh is created during preview. Generated mesh pairs are reused only while their normalized geometry matches.

## Body selection (0.4)

![Cylinder and both polygon outlines with the same six attachment planes](bodies.svg)

In **Configure hub**, expand Layout and select Cylinder, Polygon or Beveled Polygon. The top view shows the body envelope for six 1.25 m side ports and a 3.33 m top port. Fittings are schematic. Auto Fit reports twice the maximum body radius and the body height, excluding fittings. Check payload clearance near corners.

Polygon places a tangent wall at each side bearing. Gaps over 120 degrees receive additional walls at intervals of at most 90 degrees. With zero sides the shell is square. These extra walls have no nodes. Beveled Polygon trims 20% of the distance from each corner towards each adjacent tangency. Neither operation moves the attachment planes. The 32 m body limit includes corners.

## Layout templates (0.5)

![Original regular pattern and five parameterized layouts](patterns.svg)

Choose a template to stage its defaults. Use the slider or minus/plus buttons to stage its parameter. Apply commits the proposed geometry after clearance and attachment checks. Tight angles may exceed the 32 m body limit. Changing a template or applying its parameter replaces individual bearings.  Top, Bottom, Offset all and diameters remain independent.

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
| Offset all | Apply a whole number from 0 to 359 degrees to the radial group. Zero offset returns to zero. |
| Ports | Select Top, Bottom or a side by number. Side 1 is phSide0. |
| Diameter | Click a preset or type 0.625–5 m in 0.001 m steps. Either decimal separator works. The input updates one draft port. Set all includes dormant slots. The 1.25 m button restores the selected size. |
| Expert angles → One side | Enter the selected side's absolute bearing in whole degrees from 0 to 359. Zero faces +Z, 90 faces +X. Use template angle restores its exact template position including offset. Other sides retain fractional spacing. |
| Reset | Stage four regular sides, both axial ports, zero offset and 1.25 m diameters. Connection checks still apply. |

Combine edits before pressing Apply. A reset that would overlap a neighbour is rejected. Custom diameters use the nearest physical preset for the discrete stack size, preferring the smaller diameter on ties. The bulkhead profile stays fixed. No docking capability is implied.

## Focused VAB check

- Load a copy of an older hub. Verify Legacy dimensions. On a regular cylinder with six 1.25 m ports, switch from Legacy (3.330 m) to Compact (2.562 m). Compare Standard (2.682 m) and Spacious (2.982 m).
- Set Manual to 2562 mm and check rejection. Use minimum should give 2563 mm. Change body and diameter together, toggle Show Preview, then Cancel and check the original craft. Repeat with Apply and verify undo and reload.
- Try removing an occupied side and inspect the red marker. Test while attached by a parent node. Check that deleting a hub, switching scenes and closing the window leave no overlay or input lock.


1. Load a copy of a schema 1–3 craft. Check the original ports and attachments. Test each template, including a 91° Y and a 60° Cross.
2. Select Ring Segment, apply 7, enable both branches and attach a tank to Outer. Disable Inner. Verify the tank follows the same Outer port. Disabling occupied Outer must fail. Repeat with Outer as parent.
3. Save separately, reload, copy, undo, redo, launch and revert. Check branch flags, diameters and angles. Test 3 and 64 segments and all four branch combinations.
4. Return to Regular and expand Expert angles. Reproduce the 0.4 report with six regular 1.25 m sides and no attached side parts. Select Beveled Polygon, Side 1 and type 45 degrees. In Legacy expect a 15 degree gap to Side 2 at 60 degrees and a preview of 3.668 to 15.361 m. Cancel and check that the part and its attachments have not moved. Repeat with Apply, then restore the template angle. Set Offset all to 45 degrees and verify the original envelope. Repeat for Polygon (3.85 to 17.47 m for the single edit) and try 60 degrees on Side 1 at zero offset to verify duplicate rejection.

5. Load a copy of a 0.3 cylinder with six sides and both axial nodes occupied. Verify the default cylinder, then switch between all shapes. Check flat faces, corner clearance, collider picking and attached parts. Save each polygon separately, reload, copy and change only the copy. Delete the original and switch the copy back to Cylinder. Test undo, redo, launch and revert.

   Open a 0.2 craft under a new name. Check all active node IDs and attachments. Change count through 0, 1, 2 and 16 on a free hub. Check patterns, toggles, marker and resets.
6. On a fresh root hub set seven sides, disable Top, set offset 359 and attach a tank to Side 3. Set Side 2 to 58 degrees and Side 3 to 2.137 m. Verify that Side 3 keeps its bearing and the tank follows the change in reach. Save, reload, copy, launch and revert. Compare settings and connections.
7. Try removing or redirecting a connected side, including via reset. Repeat with a side connected to the parent. Verify rejection without displacement. Test undo and redo after an allowed change.
8. Type with the cursor outside the window, switch hubs, close, delete and switch scenes. Check that editor controls return and no extra windows or markers remain. Inspect KSP.log for exceptions.

## Geometry and ownership

Schema 4 stores a template ID (1–5), parameter and branch mask. Previous builds cannot read schema 4. Ring Segment reserves four radial slots even when branches are disabled. Rim A/B use phSide0/1 and Inner/Outer use phSide2/3 respectively. Disabling Inner never renumbers Outer. The two mask bits toggle Inner and Outer independently. Expert overrides retain the underlying template and leave all other bearings exact.

Schema 1 retains the original count, offset, axial flags, regular or explicit bearings and 18 preset codes. Schema 2 allows a leading m followed by 18 four-digit millimetre values and/or a --- token for any regular side among explicit three-digit relative bearings. Regular cylinders retain schema 1 or 2. Schema 3 stores regular-mode Polygon (body 1) or Beveled Polygon (body 2) with either encoding. Release 0.3 cannot read these polygon saves. Keep a separate cylinder copy. Side IDs follow slot number. In Regular, removing sides truncates the active range and preserves dormant sizes. No enabled slot gets renumbered. A candidate cannot delete or redirect a connected slot. Explicit symmetry edits are unsupported. The module checks the parent and direct children before editing, shifts the hub to preserve the parent anchor and applies absolute child positions. Rollback restores the prior specification and positions on a failed drag refresh.

Auto Fit grows a closed body to fit the axial flanges, side heights and radial necks. In Legacy, the separation at the inner neck radius must cover both half-diameters plus 40 mm. Duplicate bearings and bodies above 32 m diameter are rejected. This is local clearance only. Check attached payloads separately. Mass and cost still use the provisional cylinder approximation. The model uses a convex core collider and approximate box proxies for the collars.

KSP owns the model, materials, texture and colliders. One body and eighteen named collar transforms are authored offline. Inactive slots stay in memory and their game objects are disabled. The module keeps at most 18 slot references of each kind per hub. Each active collar adds 272 rendered triangles. The original cylinder uses 512. Each unrounded polygon edge costs 16 visible triangles and four convex proxy triangles before cooking. These are geometry counts, not measured GPU costs.

Only restore and explicit edits can build meshes. Each generated body owns one normalized skin and one matching convex proxy. Rounded bodies also check the radii, width and height before reuse. Mesh replacement keeps the old pair until the candidate succeeds, restores bindings on failure and destroys discarded meshes. Returning to an unrounded Cylinder reuses the borrowed model meshes. Destruction releases owned meshes. The module has no frame callback, listener or static craft registry. A temporary editor component draws a single IMGUI window while open. It releases its control lock on disable and is destroyed on close or loss of the selected part. Temporary edit snapshots are local. Drag cubes refresh on start and committed geometry changes.

## Evidence and limits

The offline suite checks 1,608 regular configurations plus presets, wraparound, invalid inputs and connection guards. Package tests inspect the indexed surfaces, 18 collar transforms, end planes and collision proxies. PH-01 package contents remain unchanged. The schematic is original. The binary format reference is listed in the [PH-01 notes](prototype.md).

The original PH-02 VAB test confirmed side growth and diameter cycling. Removing a side, disabling an unoccupied axial port or selecting a smaller preset triggered a NullReferenceException in AttachNode.DestroyNodeIcon. The editor reported the rollback under Auto Fit. Version 0.2 calls the KSP cleanup method only for a live icon with a renderer and clears the cached icon reference. The field is now labelled Status.

The build runs the removal code with test doubles for missing, live, incomplete and stale icons and 35 layout transitions. The operator reported successful in-game retesting of the 0.2 fix. Version 0.3 passes offline checks including mixed bearing tokens, dormant sizes, schema validation and decimal input. The operator confirmed the 0.3 editor checks. A saved six-side schema 2 craft loaded with eight nodes. Version 0.4 adds 110 offline polygon cases checking reach, tangency, winding, closed edges, proxy bounds and disposal with Unity test doubles. The operator reported working 0.4 controls with unexpected growth for individual angles. Offline 0.4.1 tests reproduce this case and check the approval condition, wraparound, invalid angles and rotation. Version 0.5 passes 2,976 offline ring layouts (62 counts × 4 radial masks × 4 axial masks × 3 bodies), 118 polygon mesh cases and template checks. The operator reported successful 0.5 testing. Version 0.6 adds 6,120 mixed-size pair checks against all lathe samples. The 0.6.0 operator run passed 19 of 20 checks including preview, attachment guards, loading, launch and revert. Check 18 was blocked because the copy could not be deleted with Configure hub open. The cause is unconfirmed. The operator confirmed the 0.6.1 retest. An outside click keeps Configure hub and the preview open. Picking up and detaching the edited part closes both. Preserve this interaction. The operator confirmed all focused 0.6.2 checks. Native resource lifetime verification remains pending. The [PH-01 VAB comparison](measurements.md#paired-vab-comparison) is historical context only. PH-02 timing, allocation and cleanup measurements are pending the [milestone comparison](architecture/performance.md#when-to-measure).
