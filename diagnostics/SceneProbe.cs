using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using Clock = System.Diagnostics.Stopwatch;

[assembly: KSPAssembly("PHDiagnostics", 0, 1)]

namespace PHDiagnostics
{
    // This optional assembly has no dependency on the hub or any individual part.
    [KSPAddon(KSPAddon.Startup.FlightAndEditor, false)]
    public sealed class SceneProbe : MonoBehaviour
    {
        private readonly Schedule schedule = new Schedule();
        private readonly Histogram wall = new Histogram(), cpu = new Histogram(), gpu = new Histogram();
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private ulong lastFrame;
        private long previous, start;
        private Snapshot before;
        private int parts;
        private bool timingAvailable;

        private struct Snapshot
        {
            public long managed, unity, reserved, graphics;
            public int collections;

            public static Snapshot Read()
            {
                return new Snapshot {
                    managed = GC.GetTotalMemory(false),
                    unity = Profiler.GetTotalAllocatedMemoryLong(),
                    reserved = Profiler.GetTotalReservedMemoryLong(),
                    graphics = Profiler.GetAllocatedMemoryForGraphicsDriver(),
                    collections = GC.CollectionCount(0)
                };
            }

            public override string ToString()
            {
                return managed + "/" + unity + "/" + reserved + "/" +
                    (graphics > 0 ? graphics.ToString() : "NA");
            }
        }

        private static int PartCount()
        {
            if (HighLogic.LoadedSceneIsEditor)
            {
                var editor = EditorLogic.fetch;
                return editor == null || editor.ship == null ? 0 : editor.ship.parts.Count;
            }
            var vessel = FlightGlobals.ActiveVessel;
            return vessel == null ? 0 : vessel.parts.Count;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F8) && Input.GetKey(KeyCode.LeftControl) &&
                Input.GetKey(KeyCode.LeftShift))
            {
                if (schedule.Active) { Cancel("manual"); return; }
                parts = PartCount();
                if (parts == 0) { Notify("Place or select a craft first"); return; }
                schedule.Start(Clock.GetTimestamp() / (double)Clock.Frequency);
                timingAvailable = true;
                lastFrame = 0;
                Notify("Warm-up 30 s, then 3 x 60 s. Keep the view still.");
                Debug.Log("[PHPerf] start scene=" + HighLogic.LoadedScene + " parts=" + parts +
                    " resolution=" + Screen.width + "x" + Screen.height +
                    " vsync=" + QualitySettings.vSyncCount + " cap=" + Application.targetFrameRate);
                return;
            }
            if (!schedule.Active) return;
            try { Measure(); }
            catch (Exception error)
            {
                Cancel("probe-error");
                Debug.LogException(error);
            }
        }

        private void Measure()
        {
            if (PartCount() != parts) { Cancel("part-count"); return; }

            long now = Clock.GetTimestamp();
            Step step = schedule.Tick(now / (double)Clock.Frequency);
            if (step == Step.None) return;
            if (step == Step.Begin)
            {
                wall.Clear();
                cpu.Clear();
                gpu.Clear();
                previous = start = now;
                before = Snapshot.Read();
                Capture(false);
                return;
            }
            wall.Record((now - previous) * 1000.0 / Clock.Frequency);
            previous = now;
            Capture(true);
            if (step == Step.Sample) return;

            var after = Snapshot.Read();
            Debug.Log("[PHPerf] result scene=" + HighLogic.LoadedScene + " run=" + schedule.Run +
                " parts=" + parts + " seconds=" +
                ((now - start) / (double)Clock.Frequency).ToString("F3", CultureInfo.InvariantCulture) +
                " wall=" + wall + " cpu=" + cpu + " gpu=" + gpu +
                " before=" + before + " after=" + after +
                " gc0=" + (after.collections - before.collections));
            if (step == Step.Complete) Notify("Three runs complete");
            else Notify("Run " + schedule.Run + " complete. Next window in 10 s.");
        }

        private void Capture(bool record)
        {
            if (!timingAvailable) return;
            try
            {
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) == 0) return;
                var frame = timing[0];
                if (frame.cpuTimeFrameComplete == 0 || frame.cpuTimeFrameComplete <= lastFrame) return;
                lastFrame = frame.cpuTimeFrameComplete;
                if (!record) return;
                cpu.Record(frame.cpuFrameTime);
                gpu.Record(frame.gpuFrameTime);
            }
            catch (Exception)
            {
                // Some players lack platform timing support. Keep the wall clock independent.
                timingAvailable = false;
            }
        }

        private static void Notify(string message)
        {
            ScreenMessages.PostScreenMessage("PH: " + message, 4f, ScreenMessageStyle.UPPER_CENTER);
        }

        private void Cancel(string reason)
        {
            if (!schedule.Active) return;
            schedule.Cancel();
            Debug.Log("[PHPerf] cancelled reason=" + reason);
            if (reason == "manual" || reason == "part-count") Notify("Measurement cancelled");
        }

        private void OnApplicationFocus(bool focus) { if (!focus) Cancel("focus"); }
        private void OnDisable() { Cancel("disabled"); }
        private void OnDestroy() { Cancel("destroyed"); }
    }
}
