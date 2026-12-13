using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using Clock = System.Diagnostics.Stopwatch;

[assembly: KSPAssembly("PHDiagnostics", 0, 2)]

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
        private ScreenMessage banner;

        private void DisplayStatus(double seconds)
        {
            string label = schedule.Status(seconds);
            if (label == null) return;
            if (banner == null)
            {
                banner = ScreenMessages.PostScreenMessage(label, float.PositiveInfinity,
                    ScreenMessageStyle.UPPER_CENTER);
            }
            else if (banner.message != label)
            {
                banner.message = label;
                if (banner.textInstance != null) banner.textInstance.SetText(label);
            }
        }

        private void HideStatus()
        {
            var message = banner;
            banner = null;
            if (message != null && ScreenMessages.Instance != null)
                ScreenMessages.RemoveMessage(message);
        }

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
                double seconds = Clock.GetTimestamp() / (double)Clock.Frequency;
                schedule.Start(seconds);
                timingAvailable = true;
                lastFrame = 0;
                DisplayStatus(seconds);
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
            double seconds = now / (double)Clock.Frequency;
            Step step = schedule.Tick(seconds);
            if (step != Step.Complete && step != Step.Finish) DisplayStatus(seconds);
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
            if (step == Step.Complete)
            {
                HideStatus();
                ScreenMessages.PostScreenMessage("PH: Test complete | 3/3 runs recorded", 15f,
                    ScreenMessageStyle.UPPER_CENTER);
            }
            else DisplayStatus(seconds);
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
            HideStatus();
            if (!schedule.Active) return;
            schedule.Cancel();
            Debug.Log("[PHPerf] cancelled reason=" + reason);
            if (reason != "disabled" && reason != "destroyed")
                Notify("Test cancelled (" + reason + ")");
        }

        private void OnApplicationFocus(bool focus) { if (!focus) Cancel("focus"); }
        private void OnDisable() { Cancel("disabled"); }
        private void OnDestroy() { Cancel("destroyed"); }
    }
}
