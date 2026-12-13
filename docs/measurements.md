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

## Measure a stationary craft

Build the optional instrument from the project root on Windows using the [prototype prerequisites](prototype.md).

```powershell
py -3 tools/build.py "PATH_TO_KSP" --diagnostics
py -3 -m unittest discover -s tests -p test_report.py -v
py -3 tools/report.py "PATH_TO_KSP/KSP.log"
```

The last command reads one run's log after testing. Copy the log before restarting KSP. An exit code of zero means complete measurement windows and consistent counters only. A log without probe data still yields a lifecycle summary and exits nonzero.

1. With KSP closed, extract `out/PHDiagnostics.zip` at the game root. Only GameData/PHDiagnostics is added. Remove that folder with KSP closed to uninstall. The ordinary build excludes the probe.
2. Start with PH-Test-02 in the VAB. Hold **left Ctrl + left Shift** and tap **F8**. Check the warm-up message. Keep the game focused and the view and craft unchanged. One sequence takes about **230 seconds** (30 s warm-up, three 60 s samples, two 10 s gaps). Wait for the completion message.
3. Repeat with the craft stationary in flight. Start each sequence explicitly. The shortcut cancels an active sequence. Losing focus, changing part count or leaving the scene also cancels it. Discard runs with edits, camera movement, pauses or time warp even if the part count stayed constant.
4. Repeat with the same probe and settings for a stock control, then fixed and generated variants. Record hardware, quality, resolution, camera and craft per the performance plan. An idle comparison alone cannot close milestone 1.

## Reading the results

Each [PHPerf] result contains wall-clock intervals between updates and, when supported, Unity CPU and GPU frame times. Fields are sample count / p50 / p95 / maximum in milliseconds. Percentiles use upper edges of 0.1 ms bins with overflow above 200 ms. Timing samples without a fresh completion stamp and nonpositive values are discarded. NA means unavailable. Unity timings may cover fewer frames than the wall clock and do not isolate main-thread or physics time.

Before and after fields are managed memory estimates / Unity allocated / Unity reserved / graphics driver bytes, game-wide. They can overlap. Do not sum them or infer allocation rates from their difference. gc0 is the generation-zero collection count delta. The probe does not force collection. Per-hub allocation traces, edit latency, physics, GPU resource retention and leak attribution require separate profiling. No timing or memory baseline has been captured yet.

## Ownership

One optional scene component checks the shortcut in editor and flight. It has no hub dependency, static craft references, event subscriptions, jobs or output files beyond ordinary log messages. Three bounded histograms total 6,006 integer bins plus one timing slot. Frame sampling runs only during a requested window. State belongs to the scene and is discarded on teardown. No per-frame logging or hub callbacks are added. Measure the instrument overhead with a matched control.
