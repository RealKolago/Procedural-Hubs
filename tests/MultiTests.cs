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
            Check(Math.Abs(p.Reach -
                (i < 2 ? layout.HalfHeight : layout.Radius)) < 1e-5);
            if (i < 2) { Check(layout.Radius >= p.Diameter/2); continue; }
            Check(layout.HalfHeight > p.Diameter/2);
            for (int j = 2; j < i; ++j)
            {
                var q = layout.Ports[j];
                if (!q.Enabled) continue;
                double dx = p.X - q.X, dz = p.Z - q.Z;
                double half = Math.Abs(layout.Spec.Bearing(i)-layout.Spec.Bearing(j))*Math.PI/360;
                double available = Math.Sqrt(dx*dx+dz*dz)*layout.Radius;
                Check(available+.00001 >= Extent(half,p.Diameter)+Extent(half,q.Diameter)+layout.Spec.Clearance);
            }
        }
        Check(active == layout.Spec.ActiveSides + (layout.Spec.Axes & 1) + (layout.Spec.Axes >> 1));
    }

    static void CheckAnglePlans()
    {
        var spec = Spec.Default;
        spec.SetCount(6);
        double[] expected = { 9.501145,15.607337,13.725697 };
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

    static void CheckTemplates()
    {
        var s = Spec.Default;
        // Re-read legacy preset tokens, including an occupied T axis.
        s.Angles = "000090270";
        s.Count = 3;
        var legacy = new Layout(s);
        s.Choose(Pattern.T);
        for (int i = 0; i < 5; ++i) Check(legacy.KeepsConnection(new Layout(s),i));
        s.Choose(Pattern.L);
        Check(s.Bearing(2) == 0 && s.Bearing(3) == 90);
        s.Value = 135;
        Inspect(new Layout(s));
        Check(s.Bearing(3) == 135);
        s.Choose(Pattern.T);
        var tee = new Layout(s);
        s.Value = 65;
        var branch = new Layout(s);
        Check(s.Bearing(2) == 335 && tee.KeepsConnection(branch,3) &&
              tee.KeepsConnection(branch,4) && !tee.KeepsConnection(branch,2));
        s.Choose(Pattern.Y);
        Check(s.Bearing(3) == 120 && s.Bearing(4) == 240);
        s.Value = 91;
        Check(s.Bearing(3) == 134.5 && s.Bearing(4) == 225.5);
        Inspect(new Layout(s));
        s.Choose(Pattern.Cross);
        s.Value = 60;
        Check(s.Bearing(3) == 60 && s.Bearing(4) == 180 && s.Bearing(5) == 240);
        Inspect(new Layout(s));
        s.Choose(Pattern.Ring);
        Check(s.Value == 8 && s.Branches == 0);
        int cases = 0;
        for (int n = 3; n <= 64; ++n)
        for (int flags = 0; flags < 4; ++flags)
        for (int axes = 0; axes < 4; ++axes)
        for (int body = 0; body < 3; ++body)
        {
            s.Axes = axes; s.Body = body; s.Branches = flags; s.Value = n;
            s.Offset = 359;
            var saved = new Spec { Fit=FitMode.Compact, Count = s.Count, Offset = s.Offset, Axes = axes, Body = body,
                Angles = s.Angles, Sizes = s.Sizes, Mode = (Pattern)(int)s.Mode, Value = n, Branches = flags };
            var ring = new Layout(saved);
            Check(saved.Enabled(4) == ((flags&1)!=0) && saved.Enabled(5) == ((flags&2)!=0));
            Check(saved.Bearing(4) == 359 && saved.Bearing(5) == 179);
            double interior = (saved.Bearing(2)-saved.Bearing(3)+360)%360;
            Check(Math.Abs((180-interior)*n-360) < 1e-10);
            Inspect(ring);
            ++cases;
        }
        s.Value = 7;
        s.Resize(5,1473,false);
        var all = new Layout(s);
        s.Branches = 2;
        var outer = new Layout(s);
        Check(all.KeepsConnection(outer,5) && !all.KeepsConnection(outer,4));
        Check(outer.Spec.Millimetres(5) == 1473 && Layout.Id(5) == "phSide3");
        var plan = new AnglePlan(outer,2,0);
        Check(plan.Neighbor != 4);
        s.SetBearing(2,70);
        Check(new Layout(s).Spec.Bearing(3) == outer.Spec.Bearing(3));
        s.SetBearing(2,null);
        Check(s.Bearing(2) == outer.Spec.Bearing(2));
        try { s.Restore(3); throw new Exception("Template in legacy schema"); }
        catch (ArgumentException) { }
        s.Value = 2; Reject(s);
        s.Value = 65; Reject(s);
        s.Value = 7; s.Branches = 4; Reject(s);
        s.Branches = 0; s.Count = 3; Reject(s);
        s.Choose(Pattern.Cross); s.Value = 180; Reject(s);
        s.Mode = (Pattern)77; Reject(s);
        Console.WriteLine("PASS: L/T/Y/Cross and " + cases + " ring cases, sparse slots and legacy guards");
    }

    // Independent check of all lathe samples, including the recessed face.
    static double Extent(double a, double diameter)
    {
        double[] r = { .4,.4,.48,.48,.5,.5,.47,.39,.36,0 };
        double[] z = { -.3,.06,.09,.12,.12,.17,.2,.2,.17,.17 };
        double high = 0;
        for (int i = 0; i < r.Length; ++i)
            high = Math.Max(high,r[i]*Math.Abs(Math.Cos(a))-z[i]*Math.Sin(a));
        return high*diameter;
    }

    static void CheckFit()
    {
        int cases = 0;
        var s = Spec.Default;
        foreach (var fit in new[] { FitMode.Compact, FitMode.Standard, FitMode.Spacious })
        for (int sides = 2; sides <= 16; ++sides)
        for (int body = 0; body < 3; ++body)
        {
            s.Fit = fit; s.Body = body; s.SetCount(sides);
            s.Sizes = "012345012345012345";
            var m = new Layout(s);
            for (int i = 2; i < sides+2; ++i)
            for (int j = 2; j < i; ++j)
            {
                double a = Math.Abs(s.Bearing(i)-s.Bearing(j))*Math.PI/360;
                double available = 2*m.Radius*Math.Sin(a)-Extent(a,m.Ports[i].Diameter)-Extent(a,m.Ports[j].Diameter);
                Check(available+1e-5 >= s.Clearance);
                ++cases;
            }
        }
        s = Spec.Default;
        s.Fit = FitMode.Compact;
        foreach (var expected in new[] { 1.875, 2.56205080757, 3.26873859956 })
        {
            var auto = new Layout(s);
            Check(Math.Abs(auto.Radius*2-expected) < .00001);
            var fixedSize = s;
            fixedSize.Fit = FitMode.Manual;
            fixedSize.ManualMm = auto.MinimumMm;
            Check(Math.Abs(new Layout(fixedSize).Radius*2000-auto.MinimumMm)<.001);
            --fixedSize.ManualMm;
            Reject(fixedSize);
            s.SetCount(s.Count+2);
        }
        for (int body = 0; body < 3; ++body)
        {
            var probe = Spec.Default;
            probe.Body = body;
            probe.SetCount(6);
            probe.Fit = FitMode.Compact;
            var bounds = new Layout(probe);
            Check(bounds.SliderDiameter(0) == bounds.MinimumMm);
            Check(bounds.SliderDiameter(1) == bounds.MaximumMm);
            for (int mm = bounds.MinimumMm; mm <= bounds.MaximumMm; ++mm)
                Check(bounds.SliderDiameter(bounds.SliderPosition(mm)) == mm);
            probe.Fit = FitMode.Manual;
            probe.ManualMm = bounds.MaximumMm;
            Check(new Layout(probe).OuterRadius <= 16);
            ++probe.ManualMm;
            Reject(probe);
        }
        s.SetCount(2); s.Angles = "359014";
        var tight = new Layout(s);
        Check(tight.Radius*2 < 10.63);
        Check(2*tight.Radius*Math.Sin(Math.PI/24)-2*Extent(Math.PI/24,1.25) >= .03999);
        s.Choose(Pattern.Ring); s.Value = 7; s.Branches = 2;
        Check(new Layout(s).KeepsConnection(new Layout(s),5));
        try { s.Restore(4); throw new Exception("Invalid fit schema"); }
        catch (ArgumentException) { }
        s.Fit = (FitMode)99; Reject(s);
        Console.WriteLine("PASS: Auto Fit 2.0, " + cases + " mixed pairs, reference sizes and manual limits");
    }

    static void CheckManualGrowth()
    {
        for (int body = 0; body < 3; ++body)
        {
            var s = Spec.Default;
            s.Body = body;
            s.SetCount(6);
            s.Fit = FitMode.Manual;
            s.ManualMm = 2563;
            var original = new Layout(s);
            bool grew = s.Resize(2,1875,false);
            Check(grew);
            Reject(s);
            var larger = new Layout(s,grew);
            Check(larger.MinimumMm > 2563 && larger.Spec.ManualMm == larger.MinimumMm);
            Check(original.Spec.ManualMm == 2563 && s.ManualMm == 2563);
            s = larger.Spec;
            grew = s.Resize(2,625,false);
            Check(!grew && new Layout(s,grew).Spec.ManualMm == larger.MinimumMm);
            s.ManualMm = 7000;
            grew = s.Resize(2,1250,false);
            Check(grew && new Layout(s,grew).Spec.ManualMm == 7000);
            s.ManualMm = 2563;
            grew = s.Resize(0,3750,false);
            Check(grew && new Layout(s,grew).Spec.ManualMm == 4125);
            grew = s.Resize(0,3750,true);
            var all = new Layout(s,grew);
            Check(grew && all.Spec.ManualMm == all.MinimumMm && all.MinimumMm > 4125);
            Check(!s.Resize(0,3750,true));
            Check(!s.Resize(17,5000,false));
        }
        Console.WriteLine("PASS: manual growth, strict wall edits, shrink, spare room, axial and Set all");
    }

    private static void StationCases()
    {
        var p=StationPlan.Default;
        const int n=StationChart.Size;
        var pixels=new byte[n*n];
        for(int role=0;role<4;role++)
        {
            StationChart.Render(p,role,pixels);
            Check(pixels[128*n+128]==(role==2 ? StationChart.Selected : StationChart.Hub));
            Check(pixels[188*n+128]==(role==1 ? StationChart.Selected : StationChart.Spoke));
            Check(pixels[235*n+128]==(role==0 ? StationChart.Selected : StationChart.Ring));
            Check(pixels[221*n+182]==(role==3 ? StationChart.Selected : StationChart.Ring));
        }
        foreach(int count in new[]{3,7,12,64})
        {
            var sample=p;
            sample.Segments=count;
            sample.Spokes=count==64 ? 16 : count;
            StationChart.Render(sample,StationPlan.Spoke,pixels);
            for(int i=0;i<n;i++)
                Check(pixels[i]==0 && pixels[n*(n-1)+i]==0 && pixels[i*n]==0 && pixels[i*n+n-1]==0);
            for(int i=0;i<sample.Spokes;i++)
            {
                double a=i*2*Math.PI/sample.Spokes;
                for(int r=12;r<99;r++)
                    Check(pixels[(int)(128+r*Math.Cos(a))*n+(int)(128+r*Math.Sin(a))]==StationChart.Selected);
            }
        }
        Console.WriteLine("PASS: station chart bounds, four highlights and connected spokes");
        Check(p.Length==20875 && p.ExternalCount==0);
        p.Dock=7;
        Check(p.ExternalCount==48 && Math.Abs(p.Length-19743.4672)<1e-6);
        for(int role=0;role<4;role++)
        {
            var l=p.Part(role).Restore(Spec.CurrentSchema);
            Check(l.Spec.Restore(Spec.CurrentSchema).Spec.Equals(l.Spec));
            var body=new BodyMeshes(l);
            Check(body.Skin.vertices.Length>0);
            if(l.Curved)
            {
                Check(body.Hull.triangles.Length<=720);
                var a=l.Ports[2];
                double t=p.HalfAngle;
                Check(Math.Abs((a.Reach+p.Setback/1000)*a.X-25*Math.Sin(t))<1e-5);
                Check(Math.Abs((a.Reach+p.Setback/1000)*a.Z+a.OffsetZ-25*(1-Math.Cos(t)))<1e-5);
                Check(l.Ports[4].Enabled==(role==0));
            }
            if(role==1) Check(Math.Abs(l.Ports[2].Reach*2000-p.Length)<.002);
            if(role==2) Check(l.SpanMm==3750);
            body.Dispose();
        }
        p.Port=1875;
        try { p.Check(); throw new Exception("Unsupported dock"); } catch(ArgumentException) {}
        p.Dock=StationPlan.Seam;
        p.Check();
        p.Segments=p.Spokes=7;
        p.Pieces=2;
        Check(p.Length==10437.5);
        var odd=new Layout(p.Part(0));
        Check(odd.Ports[2].X>0 && odd.Ports[3].X<0);
        p.Spokes=3;
        try { p.Check(); throw new Exception("Bad symmetry"); } catch(ArgumentException) {}
        foreach(int size in new[]{625,1250,2500})
        for(int mask=0;mask<8;mask++)
        {
            p=StationPlan.Default;
            p.Port=p.Rim=size;
            p.Dock=mask;
            p.Core=p.MinimumCore();
            p.Overall=Math.Max(p.Overall,p.Core+200);
            p.Pieces=3;
            p.Extra=233;
            double stacks=2*((mask&1)+((mask>>1)&1))*StationPlan.Stack(size);
            Check(Math.Abs(p.Length*3+stacks+233-p.Gap)<1e-6);
            for(int r=0;r<=3;r++)
            {
                var part=p.Part(r).Restore(Spec.CurrentSchema);
                Check(part.Spec.Restore(Spec.CurrentSchema).Spec.Equals(part.Spec));
            }
        }
        Console.WriteLine("Station geometry, round trips and 24 stock spacing cases passed");
    }

    private static void StationExportCases()
    {
        foreach(int segments in new[]{7,12,16})
        {
            var p=StationPlan.Default;
            p.Segments=segments;
            p.Spokes=segments==7 ? 7 : segments==12 ? 6 : 4;
            p.Pieces=segments==12 ? 1 : 2;
            if(p.Spokes==7) { p.Core=p.MinimumCore(); p.Overall=Math.Max(p.Overall,p.Core+200); }
            var tree=new StationTree(p);
            Check(tree.Parts.Count==1+p.Spokes*p.Pieces+segments && tree.Seams==p.Spokes);
            int pairs=0,free=0;
            var ids=new HashSet<string>();
            foreach(var item in tree.Parts)
            {
                Check(item.Parent==null ? ids.Count==0 : ids.Contains(item.Parent.Id));
                Check(ids.Add(item.Id));
                foreach(var link in item.Neighbors)
                {
                    Check(link.Value.Neighbors.ContainsValue(item));
                    pairs++;
                }
                if(item.Shape.Curved)
                    for(int i=2;i<=3;i++) if(!item.Neighbors.ContainsKey(i))free++;
            }
            Check(pairs==2*(tree.Parts.Count-1) && free==2*p.Spokes);
            string craft=tree.Craft("Station");
            Check(craft.Split(new[]{"link = "},StringSplitOptions.None).Length==tree.Parts.Count);
            Check(craft.Split(new[]{"stationPlan = "},StringSplitOptions.None).Length==tree.Parts.Count+1);
            Check(craft.Contains("schema = 13") && craft.Contains("attN = phSide0,"));
        }
        foreach(bool dock in new[]{false,true})
        {
            var p=StationPlan.Default;
            if(dock)p.Dock=1;else p.Extra=100;
            try { new StationTree(p); throw new Exception("Unexpected export"); }
            catch(ArgumentException) {}
        }
    }

    private static void PreviewCases()
    {
        // Empty VAB screenshot, top-left pixels at 1181 px height.
        Check(ChartBounds.Contains(550,453,24,106,1.181f));
        Check(!ChartBounds.Contains(330,453,24,106,1.181f));
        foreach(float scale in new[]{.8f,1f,1.181f,1.8f})
        {
            float x=(200+342)*scale,y=(91+176)*scale,side=224*scale;
            Check(ChartBounds.Contains(x,y,200,91,scale));
            Check(ChartBounds.Contains(x+side-1,y+side-1,200,91,scale));
            Check(!ChartBounds.Contains(x-1,y,200,91,scale));
            Check(!ChartBounds.Contains(x,y-1,200,91,scale));
            Check(!ChartBounds.Contains(766*scale,y,200,91,scale));
            Check(!ChartBounds.Contains(x,491*scale,200,91,scale));
        }

        var p=StationPlan.Default;
        var faces=new List<UnityEngine.Vector3>();
        var edges=new List<UnityEngine.Vector3>();
        foreach(int pieces in new[]{1,2})
        {
            p.Pieces=pieces;
            var tree=new StationTree(p);
            int spokes=0;
            foreach(var item in tree.Parts)
                if(item.Shape.Spec.Tubes && !item.Shape.Curved) spokes++;
            Check(spokes==6*pieces && tree.Parts.Count==13+spokes);
            var shape=new Layout(p.Part(StationPlan.Spoke));
            faces.Clear();
            edges.Clear();
            TubeMesh.Preview(shape,faces,edges);
            Check(edges.Count>0 && faces.Count>0);
            foreach(var v in edges)
                Check(Math.Abs(Math.Abs(v.z)-p.Length*.0005)<.00001);
        }

        // Four longitudinal curves and the two real end contours only.
        faces.Clear();
        edges.Clear();
        TubeMesh.Preview(new Layout(p.Part(StationPlan.Plain)),faces,edges);
        Check(edges.Count==24*4*2+2*4*2);
        p.Pieces=1;
        p.Extra=97;
        Check(p.Length==20778);
        foreach(int mask in new[]{0,1,2,3,7})
        {
            p.Dock=mask;
            p.Pieces=2;
            double start=p.SpokeCentreMm(0)-p.Length*.5;
            double end=p.SpokeCentreMm(1)+p.Length*.5;
            double pair=2*StationPlan.Stack(p.Port);
            Check(Math.Abs(start-p.Overall*.5-((mask&1)!=0 ? pair : 0))<1e-6);
            Check(Math.Abs(p.Inner-end-p.Extra-((mask&2)!=0 ? pair : 0))<1e-6);
        }
        Console.WriteLine("PASS: piece counts, preview outlines and reserved gaps");
    }

    private static void PlannerCases()
    {
        string message;
        var p=StationPlan.Default;
        p.Diameter=20000; p.Segments=p.Spokes=4;
        p.Width=2000; p.Stub=250;
        foreach(int h in new[]{1000,1249,1250,1500})
        {
            p.Height=h;
            int mask=PlannerRules.Diagnose(p,out message);
            Check(mask==(h<1250 ? 8 : 0));
            if(h<1250) Check(message.Contains("1250"));
            else PlannerRules.Validate(p);
        }
        p.Height=1000;
        var options=PlannerRules.Propose(p,4095^8,out message);
        Check(options.Count==1 && options[0].Height==1250 && p.Height==1000);
        Check(PlannerRules.Changes(p,options[0])==8);
        Check(PlannerRules.Propose(p,4095,out message).Count==0 && message.Contains("Height"));
        var history=new DraftHistory<StationPlan>(2);
        history.Push(p,options[0],"Correct height");
        Check(history.Move(0).Height==1000 && history.Move(1).Height==1250);
        p.Height=2500; p.Rim=2500;
        Check(PlannerRules.Diagnose(p,out message)==4);
        Check(PlannerRules.Propose(p,0,out message)[0].Width==2500);
        p=StationPlan.Default;
        p.Segments=9;
        options=PlannerRules.Propose(p,0,out message);
        Check(options.Count==2 && options[0].Segments==6 && options[1].Segments==12);
        Check(PlannerRules.Propose(p,2,out message).Count==0 && message.Contains("Segments"));
        history.Push(p,options[0],"Fewer");
        Check(history.Move(1).Segments==9);
        history.Push(p,options[1],"More");
        Check(history.Count==2 && history.Cursor==2 && history.Title(2)=="More");
        history.Push(options[1],p,"Edit");
        Check(history.Count==2 && history.Move(0).Segments==9 && history.Move(2).Segments==9);
        p=StationPlan.Default;
        p.Diameter=100000;
        Check(PlannerRules.Propose(p,0,out message)[0].Pieces==2);
        p.Diameter=10000;
        p.Core=1250; p.Overall=2000;
        options=PlannerRules.Propose(p,0,out message);
        // The corrected hub still leaves enough space at the requested diameter.
        int core=p.MinimumCore();
        Check(options.Count==1 && options[0].Diameter==p.Diameter &&
            options[0].Core==core && options[0].Overall==core+200 &&
            options[0].Length>p.Port);

        // At the exact spoke limit, one extra mm of section width needs
        // exactly one extra mm of centreline diameter. Keep all other inputs.
        p.Width=p.Diameter-2*p.Stub-(core+200)-2*p.Port;
        for(int extraWidth=0;extraWidth<=1;extraWidth++)
        {
            var sample=p;
            sample.Width+=extraWidth;
            var expected=sample;
            expected.Core=core;
            expected.Overall=core+200;
            expected.Diameter+=extraWidth;
            options=PlannerRules.Propose(sample,0,out message);
            Check(options.Count==1 && options[0].Equals(expected) && options[0].Length==sample.Port);
        }
        p.Port=1700; p.Dock=1;
        Check(PlannerRules.Propose(p,0,out message).Count==0 && message.Contains("stock"));
        p=StationPlan.Default;
        Check(PlannerRules.Changes(p,PlannerRules.Propose(p,0,out message)[0])==0);
        Console.WriteLine("PASS: planner bounds, locks, alternatives, coupled fixes and draft history");
    }

    public static void Main()
    {
        PreviewCases();
        PlannerCases();
        StationCases();
        StationExportCases();
        NodeRemovalTests.Run();
        BodyTests.Run();
        CheckFit();
        CheckManualGrowth();
        CheckAnglePlans();
        CheckTemplates();
        int cases = 0;
        Spec s = new Spec { Fit=FitMode.Compact, Sizes = new string('1', 18), Axes = 3, Angles = "regular" };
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
        s = new Spec { Fit=FitMode.Compact, Count = 3, Axes = 3, Sizes = new string('1', 18), Angles = "000090270" };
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

        s.SetCount(7);
        s.Offset = 359;
        s.Axes = 2;
        var regular = new Layout(s);
        s.SetBearing(3, 58);
        s.Resize(0, 773, false);
        s.Resize(4, 2137, false);

        var copy = new Spec { Fit=FitMode.Compact, Count = s.Count, Offset = s.Offset, Axes = s.Axes,
            Angles = s.Angles, Sizes = s.Sizes };
        var restored = new Layout(copy);
        Inspect(restored);
        Check(copy.Bearing(3) == 58 && !regular.KeepsConnection(restored, 3));
        for (int i = 2; i < 9; ++i)
            if (i != 3) Check(regular.KeepsConnection(restored, i) && copy.Bearing(i) == regular.Spec.Bearing(i));
        Check(copy.Millimetres(4) == 2137 && restored.Ports[4].StackSize == 2);
        copy.Axes = 3;
        Check(Math.Abs(new Layout(copy).Ports[0].Diameter - .773) < 1e-6);
        copy.SetBearing(3, null);
        Check(copy.Angles == "regular");
        copy.Resize(3, 1250, true);
        Check(copy.Sizes == Spec.Default.Sizes);
        for(int version=0;version<Spec.CurrentSchema;version++)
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
