using System;
using System.Collections.Generic;
using ProceduralHubs.Multi;

internal static class MultiTests
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("PH-02 layout assertion failed");
    }

    static void Reject(Spec spec)
    {
        try { new Layout(spec); }
        catch (ArgumentException) { return; }
        throw new Exception("Invalid spec accepted");
    }

    static void Inspect(Layout layout)
    {
        var ids = new HashSet<string>();
        int active = 0;
        for (int i = 0; i < Layout.Slots; i++)
        {
            Check(ids.Add(Layout.Id(i)));
            var p = layout.Ports[i];
            if (!p.Enabled) continue;
            active++;
            Check(Math.Abs(p.X*p.X + p.Y*p.Y + p.Z*p.Z - 1) < 1e-5);
            Check(p.StackSize >= 0 && p.StackSize <= 4);
            Check(Math.Abs(p.Reach - .2*p.Diameter -
                (i < 2 ? layout.HalfHeight : layout.Radius)) < 1e-5);
            if (i < 2) { Check(layout.Radius >= p.Diameter/2); continue; }
            Check(layout.HalfHeight > p.Diameter/2);
            for (int j = 2; j < i; ++j)
            {
                var q = layout.Ports[j];
                double dx = p.X - q.X, dz = p.Z - q.Z;
                double available = Math.Sqrt(dx*dx + dz*dz) *
                    (layout.Radius - .30*Math.Max(p.Diameter, q.Diameter));
                Check(available + .00001 >= .5*(p.Diameter + q.Diameter) + .04);
            }
        }
        Check(active == layout.Spec.Count + (layout.Spec.Axes & 1) + (layout.Spec.Axes >> 1));
    }

    public static void Main()
    {
        NodeRemovalTests.Run();
        int cases = 0;
        Spec s = new Spec { Sizes = new string('1', 18), Axes = 3, Angles = "regular" };
        Check(Layout.Id(0) == "top" && Layout.Id(1) == "bottom" && Layout.Id(2) == "phSide0");
        for (int count = 0; count <= 16; ++count)
        for (int axes = 0; axes <= 3; ++axes)
        foreach (int angle in new[] { 0, 1, 15, 90, 270, 359 })
        foreach (string sizes in new[] { "012345012345012345", new string('0',18),
                                         new string('1',18), new string('5',18) })
        {
            s.Count = count; s.Axes = axes; s.Offset = angle; s.Sizes = sizes;
            if (axes == 0 && count == 0) { Reject(s); continue; }
            Inspect(new Layout(s));
            cases++;
        }
        s = new Spec { Count = 3, Axes = 3, Sizes = new string('1', 18), Angles = "000090270" };
        var tee = new Layout(s);
        Inspect(tee);
        Check(tee.Ports[3].X == 1 && tee.Ports[4].X == -1);
        s.SetCount(3);
        var y = new Layout(s);
        Check(tee.KeepsConnection(y, 2) && !tee.KeepsConnection(y, 3));
        s.SetCount(2);
        var opposed = new Layout(s);
        Check(!y.KeepsConnection(opposed, 4));
        s.TurnOne(3, 5);
        Check(!opposed.KeepsConnection(new Layout(s), 3));
        s.Angles = "000090";
        Inspect(new Layout(s));
        s.Angles = "000000"; Reject(s);
        s.Angles = "359001"; Reject(s);
        s.Angles = "001360"; Reject(s);
        s.Count = 5; s.Angles = "000055145215295"; Inspect(new Layout(s));
        s.SetCount(1); s.Axes = 1; s.Offset = 270;
        var elbow = new Layout(s);
        Check(elbow.Ports[2].X == -1 && elbow.Ports[0].Enabled && !elbow.Ports[1].Enabled);
        s.Axes = 2;
        Check(!elbow.KeepsConnection(new Layout(s), 0));
        s.Offset = 0;
        Check(!elbow.KeepsConnection(new Layout(s), 2));
        s.Offset = 270; s.Sizes = "112111111111111111";
        Check(elbow.KeepsConnection(new Layout(s), 2));
        s.SetCount(17); Reject(s);
        s.SetCount(-1); Reject(s);
        s.SetCount(2); s.Sizes = "1"; Reject(s);
        s.Sizes = new string('6',18); Reject(s);
        Console.WriteLine("PASS: " + cases + " regular layouts plus presets, clearance, edit guards and invalid saves");
    }
}
