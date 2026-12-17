# Truss settings · schema 1

[Reference configuration](TrussSettings.cfg) · [Truss and adapter geometry](trusses-and-adapters-v13.md) · [Standalone architecture](../architecture/ADR-0001-standalone-architecture.md)

[Station ring priorities](station-rings.md) use a separate [schema 1 preset file](StationRingSettings.cfg). The offline study reads those presets. The truss schema below remains unchanged.

**Scope.** This schema preserves the v13 experiment. For new designs follow [Axial nodes on truss frames](inner-frame-nodes.md). Use rectangular plain ends and only Short, Medium and Long adapter lengths. The historical Expert bounds do not enable a length slider. Expert node direction is an independent choice.

**Design decision.** Use a versioned set of defaults for new PH+S trusses. The example records the v13 trial values. The current build neither packages nor reads it. Installing the example alone has no effect.

The planned installation path is `GameData/ProceduralHubs/Settings/TrussSettings.cfg`. Keep one `PH_TRUSS_SETTINGS` root. Its `schemaVersion` is independent of the study revision and the PH-02 craft schema.

## What a setting controls

| Block | Meaning | Example |
| --- | --- | --- |
| GEOMETRY | Long-to-short centreline chord ratio for hexagons and octagons. Bay pitch is a percentage of the straight truss diameter D. | 2.25 gives 2.25:1. At D = 2.5 m, 50% gives a target pitch of 1.25 m. |
| CLASS | Choose one record by name. Longitudinal rails, interior transverse frames and straight-bay diagonals each use the local outside diameter as their base. | Light at 2.5 m gives 125, 62.5 and 42.96875 mm respectively. |
| ADAPTER | Multiply the larger of the two end diameters by the selected percentage. Apply the rule separately at each end. | At 2.5 m, Short, Medium and Long give 500, 1,000 and 1,500 mm. Expert spans 375–2,500 mm continuously. |
| CIRCULAR_RING | For a washer-shaped end, multiply the local rail diameter by the radial percentage. Multiply that result by the axial percentage. | A Medium rail of 162.5 mm gives 211.25 mm radial depth and 105.625 mm axial width. |

`defaultLength = Medium` selects the 40% preset independently of the structural class. Keep class identities Light/N, Medium/V and Heavy/X stable. Pattern describes straight bays. Adapter diagonals follow the local rail diameters at their endpoints.

### Values derived by the generator for v13

- Use the longitudinal diameter for both end frames of an adapter-free truss and for each polygonal end's round tubing. Only circular rings use the rectangular section. Derive the effective 65% axial factor from 130% × 50%.
- Take the diameter at each end of a tapered strut from that end's rail. Equal diameters give a cylinder. Keep corner incidence, direct struts, mirror axes and profile rotation in the [lattice rules](trusses-and-adapters-v13.md#open-lattice).
- Reserve the chosen length for each fitted adapter, including an equal-size circular end. Matching polygons of equal size consume zero. Reject a non-positive remainder before counting bays. Round half bays up. The first bay threshold is half the configured target pitch.
- The older A–K minimum total length of 0.4D needs separate clearance testing. It is unrelated to the Medium length preset. The old fixed 15% adapter allowance is also independent of the Expert lower bound.

## Loading and validation

The future loader should read the final settings once after configuration patches have run. Optional ModuleManager patches can target a named class. Keep the built-in defaults available on stock KSP without any patch dependency.

1. Require one supported root, one of each singleton block and exactly one record per class. Reject missing or duplicate required keys, unknown class or pattern pairs and unsupported schema versions.
2. Parse positive finite decimal values with a period and no percent sign, independently of the system locale. Require a side ratio of at least one, positive pitch and member dimensions, and a valid preset name. Check `0 < expertMinPercent <= shortPercent < mediumPercent < longPercent <= expertMaxPercent`. A global 100% limit on every field would invalidate the ring depth.
3. Validate the entire candidate before use. For missing or invalid global settings, use the complete built-in v13 defaults and log the cause once with the relevant field. Keep geometry checks separate. For a specific part, reject closed bores, impossible clearances and occupied-node conflicts before modifying the craft.
4. Preserve at least five decimal places **in percentage units**. One exact representation uses 10,000,000 units per whole, so 1.71875% becomes 171,875 units. The existing PH-02 scale of 1,000,000 would need 17,187.5 units. Keep that existing scale intact. Use wide intermediates and round only when converting to the required output precision.

## Save and preset behavior

| Owner | What it stores | When it applies |
| --- | --- | --- |
| Global configuration | Validated defaults and length choices | New parts |
| Player preset | Reusable profile, class, ends, dimensions and resolved geometry settings | Explicit preset selection |
| Craft or save | Versioned part snapshot with resolved proportions, dimensions, bay layout, end choices, node identities and any procedural seed | Reload, duplication and scene changes |

A class name or settings version alone cannot reproduce a build after a config edit. Restore saved geometry from the snapshot. Changing the global file must leave existing builds and saved presets unchanged. Make adoption of revised defaults an explicit editor action with preview and attachment checks. Handle incompatible saved data through a versioned migration or a clear load error. Never silently rebuild it using the current global fallback.

Keep corner rounding, Bionic variation and custom length selections with the player. Possible later defaults for class, style, frame, rounding, variation and adapter type remain outside schema 1.

## Acceptance checks for the v13 reference

- Load the example under English and German locales. Confirm all nine member dimensions against the [class table](trusses-and-adapters-v13.md#member-diameters), including the exact Light diagonal. Check the circular ring example and an unchanged polygonal frame.
- Test missing settings, duplicate classes, reversed length ordering, invalid numbers and an unknown schema. Each case must select the complete fallback without partially applying the candidate.
- Check all three presets and both Expert limits. At 2.5 m, 47.375% gives 1,184.375 mm. Test equal-size circular and polygonal ends separately.
- Save a craft and a preset, change the defaults, then reload both. Compare geometry, bay count, attachment planes and occupied node IDs. Confirm the new defaults apply to a newly created part. Repeat without optional patches.
