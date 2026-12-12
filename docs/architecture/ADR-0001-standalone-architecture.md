# ADR-0001 · Standalone architecture

**Accepted** · Applies to the first game prototype and future releases.

## Decision

Target Kerbal Space Program 1.12.5 with Procedural Hubs as the only installed mod. The core must build and load with the relevant KSP and Unity references alone. It must supply a complete part definition, usable original materials and its own save format. A clean installation must support placing, editing, saving, loading and flying a hub without another mod.

Procedural Parts (PP) v2.8.0.0 remains a [technical reference](procedural-parts-2.8.0.0.md) and an optional compatibility target. This decision supersedes the earlier proposal to require PP for the initial texture adapter.

## Reasons

The PP shape lifecycle includes internal abstract methods. Its default stack initializer moves side connections onto the longitudinal axis. Its resource switcher assumes an active PP shape. A required PP installation would still leave us responsible for the features that define a hub. A fork would add release and maintenance work.

A standalone core gives us control over when geometry changes and when resources are released. We accept the cost of implementing and testing placement, persistence, geometry, material binding, mass, cost and aerodynamic updates ourselves. Independence alone does not establish a performance advantage.

## Boundaries

| Area | Core behavior | Optional work |
| --- | --- | --- |
| Assembly loading | Keep third-party assemblies out of core references, field types, attributes and startup paths. | Ship a separate adapter only with its dependencies present. Test its removal. |
| Part config | Ship a complete stock-readable PART definition. No Module Manager patch is needed to create it. | Patches may add compatibility when their targets exist. |
| Appearance | Use original defaults. Persist the requested finish separately from the active fallback. | Evaluate an independent reader for compatible STRETCHYTANKTEXTURES data after the game database is ready. Respect [asset permissions](../licensing/README.md). |
| Geometry and physics | Own port transforms, clearances, colliders and aerodynamic refresh. | Evaluate ROUtils or FAR only against a working baseline. |
| Saves | Store versioned dimensions, stable port IDs, roles and angles. Regenerate runtime objects on load. | Avoid optional provider types in core saves. A missing finish must not change mass, geometry or attachments. |

Do not require PP, Module Manager, KSP Community Fixes, ROUtils or Textures Unlimited for baseline tests. Check a texture pack's own prerequisites separately. An entry that depends on a missing patch or texture must fall back locally without repeated searches. No compatibility claim follows from reading a config node.

## Acceptance

1. Inspect the built core assembly references and the release archive. Exclude optional binaries, game DLLs and patches required for the base part.
2. Run the [game test matrix](README.md#game-test-matrix) for implemented features in a clean KSP 1.12.5 installation. Start with fixed top, bottom and side connections. Repeat with saved, generated side positions.
3. For each visual integration, test absent, present and removed after saving. Compare the same craft's attachment IDs, transforms, mass and appearance. Check that the missing provider does not leave an exception loop.
4. Apply the [performance and lifetime checks](performance.md) to the baseline and each adapter separately. Record unsupported cases explicitly.

Revisit this decision if a required game feature cannot be delivered through the baseline API. Document the failing experiment and alternatives before adding a mandatory dependency.
