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

    static void CheckAnglePlans()
    {
        var spec = Spec.Default;
        spec.SetCount(6);
        double[] expected = { 10.63307, 17.46673, 15.36092 };
        for (int body = 0; body < 3; ++body)
        {
            spec.Body = body;
            var current = new Layout(spec);
            var plan = new AnglePlan(current,2,45);
            Check(plan.NeedsConsent && plan.Neighbor == 3 && plan.Gap == 15);
            Check(Math.Abs(2*plan.Target.OuterRadius-expected[body]) < .0001);
            Check(current.Spec.Angles == "regular" && current.Spec.Bearing(2) == 0);
            Check(plan.Target.Spec.Bearing(3) == 60);
            Check(!new AnglePlan(plan.Target,2,null).NeedsConsent);
            Check(new AnglePlan(current,2,60).Target == null);
            Check(new AnglePlan(current,2,59).Target == null);
            var wrap = new AnglePlan(current,2,315);
            Check(wrap.Neighbor == 7 && wrap.Gap == 15 && wrap.NeedsConsent);
            var rotated = spec;
            rotated.Offset = 45;
            Check(Math.Abs(new Layout(rotated).OuterRadius-current.OuterRadius) < .00001);
        }
        spec.SetCount(1);
        var single = new AnglePlan(new Layout(spec),2,45);
        Check(single.Neighbor == -1 && !single.NeedsConsent);
        spec.SetCount(7);
        var seven = new Layout(spec);
        var moved = new AnglePlan(seven,3,58);
        Check(moved.NeedsConsent && seven.KeepsConnection(moved.Target,4));
        Console.WriteLine("PASS: angle growth preview, 45/60 reproduction, wrap, invalid edits and group rotation");
    }

    public static void Main()
    {
        NodeRemovalTests.Run();
        BodyTests.Run();
        CheckAnglePlans();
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
        s.SetBearing(3, 185);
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
        int mm;
        Check(Spec.TryDiameter("1,234", out mm) && mm == 1234);
        Check(Spec.TryDiameter("0.625", out mm) && mm == 625);
        foreach (var bad in new[] { "NaN", "5.001", "0.624", "1.2345", "1,2.0", "1e2", "" })
            Check(!Spec.TryDiameter(bad, out mm));
        s = Spec.Default;
        Check(s.Schema == 1);
        s.SetCount(7);
        s.Offset = 359;
        s.Axes = 2;
        var regular = s.Restore(1);
        s.SetBearing(3, 58);
        s.Resize(0, 773, false);
        s.Resize(4, 2137, false);
        Check(s.Schema == 2);
        var copy = new Spec { Count = s.Count, Offset = s.Offset, Axes = s.Axes,
            Angles = s.Angles, Sizes = s.Sizes };
        var restored = copy.Restore(2);
        Inspect(restored);
        Check(copy.Bearing(3) == 58 && !regular.KeepsConnection(restored, 3));
        for (int i = 2; i < 9; ++i)
            if (i != 3) Check(regular.KeepsConnection(restored, i) && copy.Bearing(i) == regular.Spec.Bearing(i));
        Check(copy.Millimetres(4) == 2137 && restored.Ports[4].StackSize == 2);
        copy.Axes = 3;
        Check(Math.Abs(copy.Restore(2).Ports[0].Diameter - .773) < 1e-6);
        copy.SetBearing(3, null);
        Check(copy.Angles == "regular");
        copy.Resize(3, 1250, true);
        Check(copy.Schema == 1 && copy.Sizes == Spec.Default.Sizes);
        foreach (int version in new[] { 0, 1, 3 })
        {
            try { s.Restore(version); throw new Exception("Invalid schema accepted"); }
            catch (ArgumentException) { }
        }
        var invalid = s;
        invalid.Angles = "--0" + s.Angles.Substring(3); Reject(invalid);
        invalid = s;
        invalid.Sizes = "m0624" + s.Sizes.Substring(5); Reject(invalid);
        invalid.Sizes = "m5001" + s.Sizes.Substring(5); Reject(invalid);
        invalid.Sizes = s.Sizes.Substring(1); Reject(invalid);
        invalid.Sizes = null; Reject(invalid);
        Console.WriteLine("PASS: " + cases + " regular layouts plus presets, clearance, edit guards and invalid saves");
    }
}
