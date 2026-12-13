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
        private double deadline;

        public void Start(double now)
        {
            Active = true;
            Sampling = false;
            Run = 0;
            deadline = now + 30;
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
                deadline = now + 60;
                return Step.Begin;
            }
            Sampling = false;
            deadline = now + 10;
            if (Run < 3) return Step.Finish;
            Active = false;
            return Step.Complete;
        }
    }
}
