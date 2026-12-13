using System;
using System.Globalization;

namespace PHDiagnostics
{
    // Bounded storage. Report upper edges of 0.1 ms bins and retain the actual maximum.
    internal sealed class Histogram
    {
        private readonly int[] bins = new int[2002];
        private double peak;
        public int Count { get; private set; }

        public void Clear()
        {
            Array.Clear(bins, 0, bins.Length);
            Count = 0;
            peak = 0;
        }

        public void Record(double ms)
        {
            if (!(ms > 0) || double.IsInfinity(ms)) return;
            int bin = ms > 200 ? 2001 : (int)Math.Ceiling(ms * 10);
            bins[bin]++;
            Count++;
            peak = Math.Max(peak, ms);
        }

        public string Percentile(int percent)
        {
            if (Count == 0) return "NA";
            int rank = (int)Math.Ceiling(Count * (double)percent / 100);
            for (int i = 0; i < bins.Length; i++)
            {
                rank -= bins[i];
                if (rank <= 0)
                    return i == 2001 ? ">200" : (i / 10.0).ToString("F1", CultureInfo.InvariantCulture);
            }
            throw new InvalidOperationException();
        }

        public override string ToString()
        {
            return Count == 0 ? "NA" : Count + "/" + Percentile(50) + "/" +
                Percentile(95) + "/" + peak.ToString("F3", CultureInfo.InvariantCulture);
        }
    }

    internal enum Step { None, Begin, Sample, Finish, Complete }

    internal sealed class Schedule
    {
        public bool Active { get; private set; }
        public bool Sampling { get; private set; }
        public int Run { get; private set; }
        private const int Runs = 3, Warmup = 30, Window = 60, Gap = 10;
        private const int Total = Warmup + Runs * Window + (Runs - 1) * Gap;
        private double deadline;
        private readonly string[] labels = new string[Total + 1];

        public Schedule()
        {
            // Build all labels before the first warm-up, never in a measurement window.
            for (int seconds = 1; seconds <= Total; seconds++)
            {
                int elapsed = Total - seconds - Warmup;
                string phase = "Warm-up";
                if (elapsed >= 0)
                {
                    int run = elapsed / (Window + Gap) + 1;
                    phase = elapsed % (Window + Gap) < Window
                        ? "Run " + run + "/" + Runs : "Break before run " + (run + 1) + "/" + Runs;
                }
                labels[seconds] = "PH: Test running | " + phase + " | " +
                    seconds / 60 + ":" + (seconds % 60).ToString("00", CultureInfo.InvariantCulture) + " left";
            }
        }

        // Call after Tick. Each phase has its own deadline to account for frame overshoot.
        public string Status(double now)
        {
            if (!Active) return null;
            int future = (Runs - Run) * (Window + Gap);
            if (!Sampling) future -= Gap;
            int remaining = future + (int)Math.Ceiling(deadline - now);
            return labels[Math.Max(1, Math.Min(Total, remaining))];
        }

        public void Start(double now)
        {
            Active = true;
            Sampling = false;
            Run = 0;
            deadline = now + Warmup;
        }

        public void Cancel() { Active = Sampling = false; }

        public Step Tick(double now)
        {
            if (!Active) return Step.None;
            if (now < deadline) return Sampling ? Step.Sample : Step.None;
            if (!Sampling)
            {
                Sampling = true;
                Run++;
                deadline = now + Window;
                return Step.Begin;
            }
            Sampling = false;
            deadline = now + Gap;
            if (Run < Runs) return Step.Finish;
            Active = false;
            return Step.Complete;
        }
    }
}
