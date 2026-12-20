# PH-01 · Evidence and measurement method

[Build and manual tests](prototype.md) · [Performance plan](architecture/performance.md)

## PH-Test-02 · 2026-12-13

Windows x64, KSP 1.12.5.3190, Squad and Procedural Hubs only. No timing probe was installed for this run. Rebuilding commit `68f8e01938ef5b99ac1434a2934de0dda759148b` with .NET SDK 10.0.405 against the clean game produced the same five package files as installed, compared individually. The user had installed the original prototype plus the corrected model.

Reproduce with a Mk1 cockpit, fixed hub, generated hub and stock station hub in line. Cycle the generated diameter to 2.5 m, turn its empty side to 270° and attach a small stock tank by its top. Save as PH-Test-02, reload, enter flight, then revert to the editor.

| Evidence | Observation |
| --- | --- |
| Operator in VAB | Side walls visible after the model fix. Cycling moved connected parts. An occupied side prevented rotation. |
| Saved craft and launch autosave | Schema 1, 2500 mm, 270°, phSide0 at (-1.75, 0, 0) m facing -X, reciprocal connection to fuelTankSmall. Fixed control at 1250 mm and 0° with a free side. |
| KSP log, editor reload, flight start and revert | Generated hub reported 2500 mm, 270° and sideAttached=True on starts 14, 16 and 18. The control reported a free side. |
| Session through shutdown | 18 starts, 18 releases, nine returns to zero, final live count zero. Includes earlier tests in the same process. |

The launch log includes a 0.110 m ground placement adjustment and a drag cube refresh for the cockpit. The short launch and revert verify scene transfer only. Sustained flight, aerodynamic accuracy, quickload, symmetry, side as parent, undo and other angles remain open. Component counts cannot establish absence of retained native or managed objects. No craft or raw game logs are distributed.

## First complete editor sequence · 2026-12-13

PH-Test-02, five parts, 3840 × 2160, VSync 1, frame cap 120. The second session in Player.log completed all three windows with PHDiagnostics 0.1. The first session lost focus and was excluded. These are game-wide observations before the 0.2 status display, with no stock control.

| Run | Seconds | Frames | Mean FPS | p50 ms | p95 ms | Peak ms | GC0 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 60.007 | 5411 | 90.17 | 11.0 | 12.6 | 92.103 | 1 |
| 2 | 60.005 | 5432 | 90.53 | 11.0 | 12.6 | 65.880 | 1 |
| 3 | 60.003 | 5379 | 89.65 | 11.1 | 12.9 | 71.575 | 1 |

Across the first and last snapshots (including breaks), managed bytes fell from 746622976 to 661684224 after rising in the first two windows. Unity allocated bytes fell from 1277363229 to 1277342781. Reserved bytes stayed at 1415581696. CPU and GPU timings and graphics driver bytes were unavailable. Neither per-hub overhead nor leak freedom can be inferred. Collect comparable control and candidate sequences with the same probe version.

## Paired VAB comparison

On 2026-12-13 both sequences completed in one KSP session with PHDiagnostics 0.2, five parts, 3840 × 2160, VSync 1 and cap 120. Identify craft by contents. The earlier PH-Test-02 name was reused for the stock control.

| Order | Saved craft | Hub configuration | Frames / seconds | Mean FPS |
| --- | --- | --- | --- | ---: |
| 1 | PH-Test-02 | Three stock station hubs, zero live PH components | 15,825 / 180.011 | 87.91 |
| 2 | PH-Stock-01 | One stock hub, PHFixed 1.25 m and PHGenerated 2.5 m at 270° with tank attached | 15,749 / 180.018 | 87.49 |

Both craft also contained a Mk1 cockpit and a small tank. The stock control used the same loaded plugins. The log shows both PH instances released before the first measurement and both started before the second.

| Craft | FPS by window | p95 by window (ms) | Peak (ms) | Managed change (MiB) | Unity allocated change (KiB) |
| --- | --- | --- | ---: | ---: | ---: |
| PH-Test-02 | 87.20 / 86.95 / 89.58 | 13.2 / 13.3 / 12.9 | 46.698 | +95.14 | +7.20 |
| PH-Stock-01 | 84.69 / 88.36 / 89.41 | 14.1 / 12.9 / 12.8 | 70.470 | −69.71 | +4.66 |

The observed difference was −0.43 FPS (−0.48%), smaller than the spread within either sequence. This comparison cannot isolate per-hub cost. Both sequences recorded one generation-zero collection per window and unchanged Unity reserved bytes within each sequence. Changes span the first through last snapshots including breaks. CPU and GPU timings and graphics driver bytes were unavailable. No leak conclusion follows from process-wide memory deltas.

## Reproducing the historical measurements

The optional PHDiagnostics 0.2 probe was built separately from both mod packages. The [archived build instructions and source](https://github.com/RealKolago/Procedural-Hubs/blob/da636f6ecf6f5ac88beae3992de3a7e6c8c4827b/docs/measurements.md#measure-a-stationary-craft) are available at the original public revision. Use that revision for the historical commands.

Each stationary sequence uses a 30-second warm-up, three 60-second windows and two 10-second breaks. Compare the same camera, hardware, quality settings and part count. Discard sequences with focus loss, scene changes, edits, camera movement, pauses or time warp. Account for the probe's own overhead with a matched control.

## Reading the results

Each [PHPerf] result contains wall-clock intervals between updates and, when supported, Unity CPU and GPU frame times. Fields are sample count / p50 / p95 / maximum in milliseconds. Percentiles use upper edges of 0.1 ms bins with overflow above 200 ms. Timing samples without a fresh completion stamp and nonpositive values are discarded. NA means unavailable. Unity timings may cover fewer frames than the wall clock and do not isolate main-thread or physics time.

Before and after fields are managed memory estimates / Unity allocated / Unity reserved / graphics driver bytes, game-wide. They can overlap. Do not sum them or infer allocation rates from their difference. gc0 is the generation-zero collection count delta. The probe does not force collection. Per-hub allocation traces, edit latency, physics, GPU resource retention and leak attribution require separate profiling. The first editor sequence alone does not establish a performance baseline.
