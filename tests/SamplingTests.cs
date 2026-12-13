using System;
using PHDiagnostics;

internal static class SamplingTests
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Sampling assertion failed");
    }

    static void Main()
    {
        var h = new Histogram();
        foreach (double value in new[] { -1d, 0, double.PositiveInfinity, double.NaN }) h.Record(value);
        Check(h.Count == 0 && h.ToString() == "NA");
        for (int i = 1; i <= 100; ++i) h.Record(i);
        Check(h.ToString() == "100/50.0/95.0/100.000");
        h.Clear();
        h.Record(0.01);
        h.Record(202);
        Check(h.ToString() == "2/0.1/>200/202.000");
        var s = new Schedule();
        Check(s.Tick(0) == Step.None && s.Status(0) == null);
        s.Start(0);
        for (int second = 0; second < 230; ++second)
        {
            s.Tick(second);
            string label = s.Status(second);
            int left = 230 - second;
            Check(label.StartsWith("PH: Test running | "));
            Check(label.EndsWith(left / 60 + ":" + (left % 60).ToString("00") + " left"));
            Check(object.ReferenceEquals(label, s.Status(second + .99)));
            if (second < 30) Check(label.Contains("Warm-up"));
            else if (second >= 90 && second < 100) Check(label.Contains("Break before run 2/3"));
            else if (second >= 160 && second < 170) Check(label.Contains("Break before run 3/3"));
            else Check(label.Contains("Run " + s.Run + "/3"));
        }
        Check(s.Tick(230) == Step.Complete && s.Status(230) == null);
        s.Start(0);
        for (int i = 0; i < 3; i++)
        {
            double t = 30 + 70*i;
            Check(s.Tick(t-.001) == Step.None);
            Check(s.Tick(t) == Step.Begin && s.Run == i+1);
            Check(s.Tick(t+59.99) == Step.Sample);
            Check(s.Tick(t+60) == (i == 2 ? Step.Complete : Step.Finish));
        }
        Check(!s.Active && s.Tick(999) == Step.None);
        s.Start(1000);
        Check(s.Tick(1030) == Step.Begin);
        s.Cancel();
        s.Cancel();
        Check(s.Status(1031) == null && !s.Active && !s.Sampling && s.Tick(1100) == Step.None);
        Console.WriteLine("PASS: histogram, overflow, warm-up, 3 windows, restart and cancellation");
    }
}
