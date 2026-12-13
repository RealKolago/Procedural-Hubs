# PH-01 · Evidence and optional runtime probe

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

## Measure a stationary craft

Build the optional instrument from the project root on Windows using the [prototype prerequisites](prototype.md).

```powershell
py -3 tools/build.py "PATH_TO_KSP" --diagnostics
py -3 -m unittest discover -s tests -p test_report.py -v
py -3 tools/report.py "PATH_TO_KSP/KSP.log"
```

The last command reads one run's log after testing. If KSP.log is buffered, use Unity's Player.log instead. Inspect each session separately when a cancellation precedes a complete run. Copy the log before restarting KSP. An exit code of zero means complete measurement windows and consistent counters only. A log without probe data still yields a lifecycle summary and exits nonzero.

1. With KSP closed, extract `out/PHDiagnostics.zip` at the game root. Only GameData/PHDiagnostics is added. Remove that folder with KSP closed to uninstall. The ordinary build excludes the probe.
2. Start with PH-Test-02 in the VAB. Hold **left Ctrl + left Shift** and tap **F8**. In version 0.2 the upper-centre **PH: Test running** message stays visible through warm-up, sampling and both breaks. It shows the phase and total remaining time. Keep the game focused and the view and craft unchanged. One sequence takes about **230 seconds** (30 s warm-up, three 60 s samples, two 10 s gaps). Wait for **PH: Test complete | 3/3 runs recorded**. It stays for 15 seconds.
3. Repeat with the craft stationary in flight. Start each sequence explicitly. The shortcut cancels an active sequence. Losing focus, changing part count or leaving the scene also cancels it. Discard runs with edits, camera movement, pauses or time warp even if the part count stayed constant.
4. Repeat with the same probe and settings for a stock control, then fixed and generated variants. Record hardware, quality, resolution, camera and craft per the performance plan. An idle comparison alone cannot close milestone 1.

## Reading the results

Each [PHPerf] result contains wall-clock intervals between updates and, when supported, Unity CPU and GPU frame times. Fields are sample count / p50 / p95 / maximum in milliseconds. Percentiles use upper edges of 0.1 ms bins with overflow above 200 ms. Timing samples without a fresh completion stamp and nonpositive values are discarded. NA means unavailable. Unity timings may cover fewer frames than the wall clock and do not isolate main-thread or physics time.

Before and after fields are managed memory estimates / Unity allocated / Unity reserved / graphics driver bytes, game-wide. They can overlap. Do not sum them or infer allocation rates from their difference. gc0 is the generation-zero collection count delta. The probe does not force collection. Per-hub allocation traces, edit latency, physics, GPU resource retention and leak attribution require separate profiling. The first editor sequence alone does not establish a performance baseline.

## Ownership

The 0.2 probe precomputes 230 countdown labels per scene. It updates one screen message at second boundaries and removes it on completion, cancellation or scene teardown. The KSP UI may introduce additional rendering or allocation costs. The countdown was tested offline. In-game verification is pending.

One optional scene component checks the shortcut in editor and flight. It has no hub dependency, static craft references, event subscriptions, jobs or output files beyond ordinary log messages. Three bounded histograms total 6,006 integer bins plus one timing slot. Frame sampling runs only during a requested window. State belongs to the scene and is discarded on teardown. No per-frame logging or hub callbacks are added. Measure the instrument overhead with a matched control.
