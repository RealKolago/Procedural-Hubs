# Runtime performance and resource lifetime

**Status — initial [paired editor measurements](../measurements.md#paired-vab-comparison) recorded.** The [standalone baseline](ADR-0001-standalone-architecture.md) still needs flight and lifetime evidence.

## When to measure

- For routine changes, run the relevant automated checks and a focused functional check if behavior changed. Reuse the latest comparable measurements with their build and scope clearly identified. Skip the full benchmark.
- At major milestones, run the full applicable comparison below, with the same probe and settings for control and candidate. Group small changes into that run.
- If a slowdown, memory growth or cleanup problem appears between milestones, investigate the affected scenario directly. Keep confirmed leaks release-blocking.

## Work only when inputs change

| Trigger | Required behavior |
| --- | --- |
| Unchanged hub in the editor or flight | No hub geometry, collider, drag or texture rebuilds. No recurring managed allocations attributable to idle hub code. Avoid per-part polling and frame logging. |
| Slider drag or symmetry edit | Merge repeated invalidations. Keep at most one pending specification per hub. Use bounded preview work. Apply the final valid state once per affected hub. |
| New shape, diameter or port position | Validate first. Rebuild only affected meshes, attachment frames and collision proxies. Refresh aerodynamics once for a committed exterior change. |
| Finish or color only | Update material parameters. Leave geometry, physics, node placement and drag data unchanged. |
| Rejected change, undo or interrupted load | Cancel stale work, release temporary resources and preserve the last valid state. Do not accumulate callbacks or retry indefinitely. |
| Vessel unload, scene exit or part destruction | Stop pending work, detach listeners and release owned resources. Repeated cleanup must be safe. |

Use bounded tessellation and simple collision proxies. Track vertices, triangles, submeshes, draw calls, material instances, collider counts and texture memory per layout. Test repeated identical hubs and unique layouts separately. Do not assume one KSP part implies one draw call. Preserve open passages and mating planes at every detail level.

## Ownership rules

- Give every subscription, callback, coroutine and pending job an owner and a matching teardown path. Pair enable and disable operations. Release any remaining ownership on destruction. Never retain a part, vessel or editor window in a long-lived registry after its lifetime ends.
- Track managed references separately from native resources. Explicitly release owned runtime meshes, material instances, generated textures, buffers and collider objects when replaced or discarded. Clear references after release. Never destroy borrowed game assets or textures owned by another mod.
- Share immutable resources when practical. Keep per-instance changes isolated. Any cache or pool must declare its owner, maximum retained bytes or entries, eviction policy and teardown point. Do not cache every intermediate slider value. Start without a cache unless measurement justifies one.
- Avoid allocating arrays or materials in recurring callbacks. Reuse bounded scratch storage. Never use periodic forced garbage collection to conceal growth.
- Keep diagnostic counters optional and bounded. Include live hub instances, outstanding subscriptions, pending work, owned native objects, cache usage, rebuilds and rejected edits. Avoid holding object references solely for measurements.

## Repeatable measurements

Record the build SHA, KSP version, installed mods, OS, CPU, GPU, RAM, resolution, quality settings, frame cap, profiler and craft. Keep camera, lighting, scene, physics settings and time warp fixed. Use the same instrumentation on both builds. Include a stock control scene to estimate background variation and compare changes with the previous accepted build on the same craft.

The following run sizes are starting points for the first prototype. Record deviations and the reason. Keep the tests finite.

| Scenario | Procedure | Evidence |
| --- | --- | --- |
| Idle | Warm up for 30 seconds. Sample 60 seconds each in editor and flight. Repeat three times. | CPU main-thread and physics time, GPU frame time, median and p95 in ms, frame spikes, managed bytes allocated per frame and garbage collections |
| Scale | Start with one hub, then 10 and 50 when supported. Compare repeated and distinct layouts. Include the maximum supported count of side ports. | Total and incremental frame cost, draw calls, triangles, colliders, managed and native memory, GPU memory where available |
| Editing | Perform 100 deterministic changes in four batches. Include resize, rotation, appearance, rejected edits, symmetry and undo as features land. Return to the same layout after each batch. | Median, p95 and worst edit time, allocation peaks and rebuild counters by category. Check color-only edits separately. |
| Part lifetime | Warm up with five create/delete cycles. Run five batches of 20 create, edit and delete cycles. Include a cancelled edit. | Compare live object and subscription counts, retained bytes and cache occupancy after each batch |
| Scene lifetime | Repeat editor → launch → revert to editor ten times. Separately repeat save/load and vessel switching ten times when supported. | Compare equivalent settled states. Check for stale callbacks, retained parts, duplicate nodes and growing native or GPU resources. |

Use the same settling interval after every batch, initially ten seconds after scene readiness and completion of deferred teardown. Record pending work at the cutoff. If work has not settled, flag the run and investigate. Compare managed snapshots at equivalent collection points. Capture allocation traces separately if instrumentation changes frame timing.

## Acceptance and regression decisions

- **Idle target** — zero recurring hub allocations and zero unsolicited rebuilds after warm-up. Attribute activity to the mod before drawing conclusions about the whole game.
- **Lifetime target** — zero orphaned instances, subscriptions, jobs or owned native resources after teardown. Document any intentionally retained shared resources and show that their count and size plateau within their declared limits.
- **Regression rule** — establish CPU, GPU, edit-latency and memory baselines with the first runnable build. Record the observed range across runs and agree limits for each scenario before declaring a release baseline. A repeatable increase beyond the agreed limit or unexplained growth across equal-state samples requires investigation. Never silently raise a baseline.
- **Leak rule** — a confirmed leak blocks release. Isolate the shortest reproducer, compare retained-object paths and native counts, then rerun the failing scenario after the fix. Rising process memory alone is insufficient proof. A flat managed heap alone cannot rule out native or GPU leaks.
- **Missing evidence** — record unavailable measurements and unsupported scenarios as unmeasured, with the reason. Never report a pass for an unobserved metric. Keep performance evidence with the relevant PR or release report.

## Report template

| Build and scene | Scenario and repetitions | Metric and unit | Baseline range | Candidate result | Limit | Verdict and evidence |
| --- | --- | --- | --- | --- | --- | --- |
| PH-01 | Idle editor, 3 × 60 s | Hub-managed bytes per frame | Unmeasured | Unmeasured | 0 recurring | Not tested |
