# Docking ports and visiting ships

[Design studies](README.md) · [Roadmap](../../ROADMAP.md) · [Standalone architecture](../architecture/ADR-0001-standalone-architecture.md)

**Design plan · PH-DOCK-001 and PH-DOCK-002A offline investigations complete; native behavior unverified.** Builders should be able to design a station for ships they already fly. Today PH-02 provides structural attachment nodes and can budget space for docking hardware in a station plan. A reserved gap or a preview collar gives no docking capability. This plan leaves current generation and export limits in place.

## Choose the visiting port before building the hub

1. Select an axial or radial position in the hub or station editor. Give it a name such as **Cargo dock A**.
2. Choose **External mount** to leave an ordinary attachment point for a separate part, or **Integrated PH port** to build the docking hardware into the hub. Allow both choices on the same station. Keep ordinary attachment points as the default for existing designs.
3. For an integrated port, select **What will dock here?** Search by visiting part, provider or size. Show the matching PH profiles and every verified counterpart for the selected profile. For an external mount, show the required space and leave docking behavior to the part the player attaches.
4. Preview the mating plane, approach direction, housing and clearance against adjacent ports, rails and structures. Explain conflicts before Apply or Generate. Show the proposed changes together and support undo and redo as a single edit.

**Example scenario.** A cargo ship already carries a SpaceY 5,000 mm port. The builder selects that visiting port and sees which integrated designs can accept it. If no verified profile exists, explain why and offer an external mount for a matching separate part. The builder can still choose a stock Junior target for a rescue craft at another position. The examined SpaceY 5,000 mm configuration uses `size4`, not the Senior `size2` protocol. An enlarged Senior is not a matching counterpart. No integrated SpaceY pairing has been validated.

## Priorities within docking work

| Priority | Scope | Evidence required |
| --- | --- | --- |
| P1 | Keep ordinary mounts for separate stock ports. Develop integrated PH ports for stock visitors. | Prove a single integrated port first. Then test independent ports on the same part, mixed with external mounts. |
| P2 | Let each integrated port use a named compatibility profile. Investigate a universal PH port accepting several explicitly listed counterpart families. | Test each allowed pairing and incompatible controls. Confirm that small ships can approach a larger housing safely. |
| P3 | Optional third-party parts, provider detection, mod-supplied profiles and custom profiles. | Check installed variants, missing providers and compatibility after updates. No mandatory third-party dependency. |

These priorities do not set a release date. Keep the data model open to later profiles without making the stock work depend on a mod catalog.

## Stock targets for the first profiles

| Visiting port family | Nominal class (mm) | Stock docking type | Planned integrated PH target |
| --- | ---: | --- | --- |
| Clamp-O-Tron Jr. | 625 | `size0` | Junior |
| Clamp-O-Tron, Shielded, Inline and Mk2 | 1,250 | `size1` | Standard |
| Clamp-O-Tron Sr. | 2,500 | `size2` | Senior |

These are intended pairings for KSP 1.12.5. Test each variant in its docking-ready state. Keep physical diameter, KSP attachment size, bulkhead profile and docking type independent. A nominal class does not specify the outside width of an inline assembly. Resizing a collar must never change its docking protocol implicitly.

## What a compatibility profile must describe

| Concern | Planned data and behavior |
| --- | --- |
| Identity | Stable profile ID and revision, provider, supported versions and part variants. Keep a stable ID for each hub position independent of display name, order and transform name. |
| Geometry | Separate mounting footprint, outer dimensions, ring diameter, clear bore, axial depth, mating plane and required approach volume. Include the swept space of any moving hardware. |
| Docking | Explicit counterpart families, module behavior, docking type, transform and orientation, active or passive role where relevant, angle constraints and capture settings. A universal profile lists each supported pairing. |
| Other capabilities | Track crew transfer and interior passage separately. A mechanical connection alone proves neither. |
| Evidence | Record source, game and provider versions, test direction and result per pairing. Distinguish verified, incompatible, untested and unavailable. Show a reason for disabled choices. |

Installed-part discovery can suggest candidates from the effective part configurations after patches. Presence, matching names and matching diameters cannot establish compatibility. Keep optional plugin types in adapters outside the core. Use original PH geometry and follow the [licensing rules](../licensing/README.md). If a provider requires custom logic that PH cannot reproduce reliably, retain the external option. Evaluate a separate helper only if the stock mechanisms prove insufficient.

Persist the choice for each position in plans, presets and craft. Resolve by stable IDs on reload. Preserve unresolved selections and warn before generation if an optional profile is missing. Never silently substitute a stock type, move a live connection or discard an occupied port. Check parent and child attachments before changing geometry or port mode. Do not remove or rebind an existing flight connection when a provider disappears. Verify failure behavior on a disposable copy before claiming save compatibility.

## Offline findings and remaining native gates

PH-DOCK-001 examined stock persistence and lifecycle paths and the existing PH attachment layout. PH-DOCK-002A prepared original static one-port and two-port reference candidates and a 77-row counterpart matrix. These are offline research results, not shipped PH functionality or successful docking tests. The broader catalog is a discovery list; community descriptions do not establish native compatibility.

Stock partner persistence uses the other part's identity and its index in the **complete PartModule list**. Target persistence also records a part and module index. Multiple modules are representable, but stable PH slot IDs alone cannot repair reordered stock module indices. Preserve module ordering, unique transforms and occupied connections across load/save. The vessel control reference does not independently preserve a selected port identity. Targeting, control selection and selective undocking need distinct tests.

Create transforms early enough for stock load/awake paths; adding names only at OnStart is insufficient. PH currently creates structural nodes, not integrated docking modules. Use an original static stock-module reference first to isolate loader and docking behavior from runtime geometry. PH-DOCK-002A's independent model readback does not prove KSP model import, capture, vessel merging, crew transfer or undocking. Dock visitors A and B in both orders before proposing runtime integration or more ports.

Prefer unchanged stock modules. Consider a generic helper with a thin PH adapter only after a reproducible native limitation; do not preemptively patch stock docking. Keep separate stock parts as the robust fallback. Fewer parts do not establish lower CPU cost: each docking module retains state-machine and search work.

The examined SpaceY effective part is `syl-docking5m`; treat historical `SYdocking5m` as a separate unresolved alias until verified. A proposed size4 profile must specify roles, snap constraints, mating plane and 5,000 mm approach clearance independently. Ring and clear-bore dimensions are not established by the nominal class. No third-party model, texture, configuration or assembly is included in this design update. Missing providers must preserve unresolved selections rather than silently substitute a stock family.

Crew transfer, physical passage and FreeIVA-style interiors are separate capabilities. An absent INTERNAL is not by itself proof that stock transfer between other crewed parts is impossible. Native evidence is still required for each claimed behavior.

## Acceptance sequence

1. On stock KSP with PH alone, load legacy craft and fit separate Junior, Standard and Senior ports. Resize, undo, redo, save and reload. Check occupied nodes and unchanged attachments.
2. Test one integrated position with each intended stock visitor. Confirm targeting, control orientation, capture, release, redocking and rejection of incompatible partners.
3. Give two ports distinct names. Dock ships A and B in both orders. Target and undock either one while leaving the other connected. Repeat after save and reload, a Tracking Station round trip, packing and unpacking, and time warp. Repeat with a mix of integrated and separate ports.
4. If independent selection or persistence fails, keep separate parts available. Compare a helper with separate docking parts before committing to a multi-port implementation. Extend to 12 or more positions only after the two-port test passes.
5. Test optional and universal profiles separately, including absent providers, conflicting definitions and mismatched roles. Record results in the [game test matrix](../architecture/README.md#game-test-matrix). Keep model checks, native flight evidence and personal usability review separate.
