using System;
using System.Collections.Generic;
using ProceduralHubs.Multi;
using UnityEngine;

// Capture the exact Unity buffers submitted by BodyMeshes without a game process.
namespace UnityEngine
{
    internal struct Vector2
    {
        public float x,y;
        public Vector2(float x, float y) { this.x=x; this.y=y; }
    }

    internal struct Vector3
    {
        public float x,y,z;
        public Vector3(float x, float y, float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
    }

    internal sealed class Mesh : Object
    {
        public string name;
        public Vector3[] vertices, normals;
        public Vector2[] uv;
        public int[] triangles;
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
    }
}

internal static class BodyTests
{
    private static void Check(bool ok, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
    {
        if (!ok) throw new Exception("PH-02 body assertion failed at line " + line);
    }

    private static void Inspect(Mesh mesh, bool proxy,int seats=0)
    {
        var v = mesh.vertices;
        var t = mesh.triangles;
        if (proxy) Check(t.Length/3 <= 240 && mesh.uv == null);
        else Check(mesh.uv.Length == v.Length);
        var edges = new HashSet<Tuple<Vector3,Vector3>>();
        for (int i = 0; i < t.Length; i += 3)
        {
            var a = v[t[i]];
            var b = v[t[i+1]];
            var c = v[t[i+2]];
            var u = b-a;
            var w = c-a;
            var relative=a;
            int stride=12*BodyMeshes.Segments;
            int local=i-(t.Length-seats*stride);
            if(local>=0)
            {
                int f=v.Length-(seats-local/stride)*(4*BodyMeshes.Segments+2);
                // Each embedded seat is a closed shell around its own centre.
                relative=a-new Vector3((v[f].x+v[f+1].x)/2,(v[f].y+v[f+1].y)/2,(v[f].z+v[f+1].z)/2);
            }
            Check(relative.x*(u.y*w.z-u.z*w.y)+relative.y*(u.z*w.x-u.x*w.z)+relative.z*(u.x*w.y-u.y*w.x) > 0);
            Check(edges.Add(Tuple.Create(a,b)) && edges.Add(Tuple.Create(b,c)) && edges.Add(Tuple.Create(c,a)));
        }
        foreach (var e in edges) Check(edges.Contains(Tuple.Create(e.Item2,e.Item1)));
    }

    private static void Compare(Spec s)
    {
        var cylinder = new Layout(s);
        Check(cylinder.OutlinePoints == null);
        for (int body = 1; body <= 2; ++body)
        {
            s.Body = body;
            var layout = new Layout(s);
            var points = layout.OutlinePoints;
            Check(points.Length >= 3 && points.Length <= 40);
            Check(layout.Radius == cylinder.Radius && layout.OuterRadius >= layout.Radius);
            for (int i = 0; i < Layout.Slots; ++i)
            {
                if (!s.Enabled(i)) continue;
                Check(layout.KeepsConnection(cylinder,i) && layout.Ports[i].Reach == cylinder.Ports[i].Reach);
                if (i < 2) continue;
                int contacts = 0;
                foreach (var p in points)
                {
                    double dot = p.X*layout.Ports[i].X+p.Z*layout.Ports[i].Z;
                    Check(dot < 1.000001);
                    if (Math.Abs(dot-1) < .000001) ++contacts;
                }
                Check(contacts == 2);
            }
            var pair = new BodyMeshes(points);
            var skin = pair.Skin;
            var hull = pair.Hull;
            Inspect(skin,false);
            Inspect(hull,true);
            Check(pair.Matches(Outline.Build(s)));
            pair.Dispose();
            pair.Dispose();
            Check(skin.DestroyCalls == 1 && hull.DestroyCalls == 1);
        }
    }

    private static void Rounded()
    {
        int cases = 0;
        for (int body=0; body<=2; ++body)
        foreach (int count in new[] { 0,1,2,3,4,6,9,16 })
        foreach (int edge in new[] { 0,1,50,125 })
        foreach (int corner in new[] { 0,1,75 })
        {
            if ((body==0 && corner!=0) || edge+corner==0) continue;
            var s = Spec.Default;
            s.Body = body;
            s.Offset = 17;
            s.SetCount(count);
            var baseline = new Layout(s);
            s.EdgeMm=edge; s.CornerMm=corner;
            var l = new Layout(s);
            Check(l.Profile != null && l.Radius==baseline.Radius && l.HalfHeight==baseline.HalfHeight);
            for (int i=0;i<Layout.Slots;++i)
                if (s.Enabled(i)) Check(l.KeepsConnection(baseline,i) && l.Ports[i].Reach==baseline.Ports[i].Reach);
            using (var meshes = new BodyMeshes(l))
            {
                Inspect(meshes.Skin,false,meshes.SeatCount);
                Inspect(meshes.Hull,true);
                Check(meshes.Matches(new Layout(s)) && !meshes.Matches(baseline));
                Check(meshes.Skin.normals.Length==meshes.Skin.vertices.Length);
                foreach (var n in meshes.Skin.normals)
                    Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1) < .00001);
                Check(meshes.Skin.triangles.Length/3 <= 36*128+meshes.SeatCount*4*BodyMeshes.Segments);
            }
            ++cases;
        }
        var invalid = Spec.Default;
        invalid.EdgeMm = new Layout(invalid).MaxEdgeMm + 1;
        try { new Layout(invalid); throw new Exception("Excessive rim radius"); }
        catch (ArgumentException) { }
        invalid.EdgeMm = 1;
        try { invalid.Restore(5); throw new Exception("Rounded in old schema"); }
        catch (ArgumentException) { }
        invalid.CornerMm = 5;
        try { new Layout(invalid); throw new Exception("Cylinder corner radius"); }
        catch (ArgumentException) { }
        invalid = Spec.Default;
        invalid.Body = 2;
        invalid.SetCount(4);
        invalid.Fit = FitMode.Compact;
        invalid.CornerMm = 250;
        invalid.EdgeMm = 175;
        try { new Layout(invalid); throw new Exception("Short bevel accepted"); }
        catch (ArgumentException ex) { Check(ex.Message.Contains("short polygon")); }
        invalid.SetCount(16);
        using (var wide = new BodyMeshes(new Layout(invalid))) Inspect(wide.Skin,false,wide.SeatCount);
        var ring = Spec.Default;
        ring.Body = 1;
        ring.Choose(Pattern.Ring);
        ring.Value = 7;
        ring.EdgeMm = 30;
        ring.CornerMm = 40;
        for (int mask=0;mask<=3;++mask)
        {
            ring.Branches = mask;
            var l = new Layout(ring);
            using (var meshes = new BodyMeshes(l))
            {
                Inspect(meshes.Skin,false,meshes.SeatCount);
                var other = ring;
                other.EdgeMm++;
                Check(!meshes.Matches(new Layout(other)));
                other = ring;
                other.Fit = FitMode.Manual;
                other.ManualMm = l.MinimumMm+1000;
                Check(!meshes.Matches(new Layout(other)));
            }
        }
        Console.WriteLine("PASS: " + cases + " rounded profiles, closed meshes, normals, reuse and schema");
    }

    private static void AdaptiveRadii()
    {
        var s = Spec.Default;
        s.Fit = FitMode.Compact;
        var flat = new Layout(s);
        Check(flat.Radius == .9375f);
        Check(new Layout(s).Spec.Fit == FitMode.Compact);
        Check(new Layout(Spec.Default).Spec.Fit == FitMode.Compact);
        s.EdgeMm = 250;
        var taller = new Layout(s);
        Check(Math.Abs(taller.HalfHeight-.75) < .000001);
        Check(taller.Ports[0].Reach > flat.Ports[0].Reach && taller.Ports[1].Reach > flat.Ports[1].Reach);
        Check(taller.Ports[2].Reach == flat.Ports[2].Reach);
        s.EdgeMm = 0;
        Check(new Layout(s).HalfHeight == flat.HalfHeight);
        s.Body = 1;
        Check(new Layout(s).MaxCornerMm > 900);
        int cases = 0;
        foreach (var fit in new[] { FitMode.Compact, FitMode.Standard, FitMode.Spacious })
        for (int body=0; body<=2; ++body)
        for (int sides=0; sides<=16; ++sides)
        {
            s = Spec.Default;
            s.Fit = fit;
            s.SetCount(sides);
            s.Body = body;
            s.Offset = 19;
            var bounds = new Layout(s);
            for (int mode=0;mode<(body==0 ? 1 : 3);++mode)
            {
                var probe = s;
                if (mode==0) probe.EdgeMm = bounds.MaxEdgeMm;
                else
                {
                    if (mode==2) probe.EdgeMm = bounds.MaxEdgeMm/2;
                    probe.CornerMm = new Layout(probe).MaxCornerMm;
                }
                var layout = new Layout(probe);
                using (var meshes = new BodyMeshes(layout)) Inspect(meshes.Skin,false,meshes.SeatCount);
                if (mode==0) ++probe.EdgeMm;
                else ++probe.CornerMm;
                try { new Layout(probe); throw new Exception("Allowed radius above slider bound"); }
                catch (ArgumentException) { }
                ++cases;
            }
        }
        foreach (int body in new[] { 1,2 })
        foreach (int segments in new[] { 3,7,64 })
        for (int mask=0;mask<=3;mask++)
        {
            s = Spec.Default;
            s.Fit = FitMode.Compact;
            s.Body = body;
            s.Choose(Pattern.Ring);
            s.Value = segments;
            s.Branches = mask;
            s.EdgeMm = new Layout(s).MaxEdgeMm/2;
            s.CornerMm = new Layout(s).MaxCornerMm;
            using (var meshes = new BodyMeshes(new Layout(s))) Inspect(meshes.Skin,false,meshes.SeatCount);
        }
        Console.WriteLine("PASS: " + cases + " radius stops, 24 ring extremes, auto height and attachment reach");
    }

    private static void BodyChange()
    {
        int cases = 0;
        foreach (var fit in new[] { FitMode.Compact, FitMode.Standard, FitMode.Spacious, FitMode.Manual })
        foreach (int sides in new[] { 3, 4, 6, 16 })
        foreach (int edge in new[] { 0, 100 })
        {
            var s = Spec.Default;
            s.Fit = fit;
            if (fit == FitMode.Manual) s.ManualMm = 7000;
            s.SetCount(sides);
            s.Body = 1;
            s.EdgeMm = edge;
            s.CornerMm = new Layout(s).MaxCornerMm;
            var live = new Layout(s);
            var proposed = live.Spec;
            proposed.Body = 2;
            var next = new Layout(proposed,bodyChanged:true);
            Check(next.Spec.CornerMm == next.MaxCornerMm && next.Spec.CornerMm <= s.CornerMm);
            Check(next.Spec.EdgeMm == edge && next.Spec.ManualMm == s.ManualMm);
            Check(next.HalfHeight == live.HalfHeight && next.Radius == live.Radius);
            Check(live.Spec.Body == 1 && live.Spec.CornerMm == s.CornerMm);
            Check(new Layout(next.Spec).MaxEdgeMm == next.MaxEdgeMm);
            using (var meshes = new BodyMeshes(next)) Inspect(meshes.Skin,false,meshes.SeatCount);
            if (sides == 3)
            {
                Check(next.Spec.CornerMm < s.CornerMm);
                try { new Layout(proposed); throw new Exception("Invalid saved radius accepted"); }
                catch (ArgumentException) { }
                if (edge == 0 && fit == FitMode.Compact)
                    Console.WriteLine("Compact triangle: Corner " + s.CornerMm + " -> " + next.Spec.CornerMm + " mm");
            }
            proposed.CornerMm = next.MaxCornerMm/2;
            var smaller = new Layout(proposed,bodyChanged:true);
            Check(smaller.Spec.CornerMm == proposed.CornerMm);
            proposed.Body = 1;
            Check(new Layout(proposed,bodyChanged:true).Spec.CornerMm == proposed.CornerMm);
            ++cases;
        }
        var impossible = Spec.Default;
        impossible.Body = 2;
        impossible.SetCount(3);
        impossible.Fit = FitMode.Compact;
        impossible.EdgeMm = 400;
        impossible.CornerMm = 100;
        try { new Layout(impossible,bodyChanged:true); throw new Exception("Edge silently reduced"); }
        catch (ArgumentException) { }
        Console.WriteLine("PASS: " + cases + " polygon switches, strict restore and fixed Edge");
    }

    private static void Transitions()
    {
        int cases = 0;
        foreach (int body in new[] {0,1,2})
        foreach (int sides in new[] {3,4,7,16})
        foreach (int axes in new[] {0,1,2,3})
        foreach (int top in new[] {0,-1,1,600})
        foreach (int bottom in new[] {0,-1,200})
        foreach (int edge in new[] {0,50})
        {
            if (top==0 && bottom==0) continue;
            var s=Spec.Default;
            s.Fit=FitMode.Compact;
            s.Body=body;
            s.Axes=axes;
            s.SetCount(sides);
            s.EdgeMm=edge;
            s.CornerMm=body==0 ? 0 : 75;
            s.Resize(1,1875,false);
            var baseline=new Layout(s);
            s.TopMm=top;
            s.BottomMm=bottom;
            var l=new Layout(s);
            Check(l.Top.Plane==l.HalfHeight+l.Top.RiseMm*.001f);
            Check(l.Bottom.Plane==l.HalfHeight+l.Bottom.RiseMm*.001f);
            Check(top<0 ? l.Top.RiseMm>0 : l.Top.RiseMm==top);
            Check(bottom<0 ? l.Bottom.RiseMm>0 : l.Bottom.RiseMm==bottom);
            for (int i=0;i<Layout.Slots;++i)
            {
                Check(l.Ports[i].Enabled==baseline.Ports[i].Enabled);
                if (!l.Ports[i].Enabled) continue;
                Check(l.KeepsConnection(baseline,i));
                float delta = i==0 ? l.Top.RiseMm*.001f : i==1 ? l.Bottom.RiseMm*.001f : 0;
                Check(Math.Abs(l.Ports[i].Reach-baseline.Ports[i].Reach-delta)<.00001);
            }
            using (var meshes=new BodyMeshes(l))
            {
                Inspect(meshes.Skin,false,meshes.SeatCount);
                Inspect(meshes.Hull,true);
                Check(!meshes.Matches(baseline));
                foreach (var mesh in new[] { meshes.Skin,meshes.Hull })
                {
                    float hi=0,lo=0;
                    foreach (var v in mesh.vertices)
                    {
                        hi=Math.Max(hi,v.y);
                        lo=Math.Min(lo,v.y);
                    }
                    Check(Math.Abs(hi*l.HalfHeight-l.Top.Plane)<.00001);
                    Check(Math.Abs(lo*l.HalfHeight+l.Bottom.Plane)<.00001);
                }
            }
            var relative=new Layout(l.WithRelative(true));
            Check(relative.Spec.EdgeMm==edge && relative.Spec.CornerMm==s.CornerMm);
            Check(relative.WithRelative(false).Equals(s));
            ++cases;
        }
        foreach (int body in new[] {0,1,2})
        foreach (int edgeRate in new[] {0,1,500000,Spec.Full})
        foreach (int height in new[] {1,16000})
        {
            var s=Spec.Default;
            s.Body=body;
            s.Fit=FitMode.Compact;
            s.Relative=true;
            s.EdgeRate=edgeRate;
            s.CornerRate=body==0 ? 0 : Spec.Full;
            s.TopMm=height;
            s.BottomMm=-1;
            var l=new Layout(s);
            using (var meshes=new BodyMeshes(l))
            {
                Inspect(meshes.Skin,false,meshes.SeatCount);
                Inspect(meshes.Hull,true);
                foreach (var n in meshes.Skin.normals)
                    Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1) < .00001);
                var other=s;
                other.TopMm=height==1 ? 2 : 1;
                Check(!meshes.Matches(new Layout(other)));
            }
        }
        var linked=Spec.Default;
        linked.Linked=true;
        linked.SetEnd(false,425);
        Check(linked.TopMm==425 && new Layout(linked).Bottom.RiseMm==425);
        linked.SetEnd(true,-1);
        Check(linked.BottomMm==-1);
        linked.Body=1;
        linked.Relative=true;
        linked.EdgeRate=500000;
        linked.CornerRate=Spec.Full;
        var small=new Layout(linked);
        linked.Resize(0,2500,true);
        var big=new Layout(linked);
        Check(big.Spec.EdgeMm>small.Spec.EdgeMm && big.Spec.CornerMm==big.MaxCornerMm);
        Check(big.Spec.EdgeRate==500000 && big.Spec.CornerRate==Spec.Full);
        try { linked.Restore(6); throw new Exception("Old schema accepted slope"); }
        catch (ArgumentException) { }
        linked.SetEnd(true,16001);
        try { new Layout(linked); throw new Exception("Height overflow"); }
        catch (ArgumentException) { }
        Console.WriteLine("PASS: " + cases + " axial profiles, independent nodes, linked heights and percentage round trips");
    }

    private static void DualEdges()
    {
        int cases=0;
        foreach (int body in new[]{0,1,2})
        foreach (int deg in new[]{15,30,45,60})
        foreach (int mask in new[]{0,1,2,3})
        foreach (int rate in new[]{0,1000,250000,Spec.Full})
        {
            var s=Spec.Fresh;
            s.Body=body;
            s.SetEnd(true,-10*deg);
            s.BodyIn=(mask&1)!=0;
            s.PortIn=(mask&2)!=0;
            s.Split=s.BodyIn!=s.PortIn;
            s.EdgeRate=rate;
            if (s.Split) s.PortRate=rate;
            if (body!=0) s.CornerRate=500000;
            var l=new Layout(s);
            Check(new Layout(l.Spec).Spec.Equals(l.Spec));
            var e=l.Top;
            Check(Math.Abs(e.RiseMm-e.Run*1000*Math.Tan(deg*Math.PI/180))<=.501);
            Check(Math.Abs(l.Ports[0].Reach-e.Plane)<.00001);
            Check(Math.Abs(l.Ports[2].Reach-l.Radius)<.00001);
            using (var pair=new BodyMeshes(l))
            {
                Inspect(pair.Skin,false,pair.SeatCount);
                Inspect(pair.Hull,true);
                foreach(var n in pair.Skin.normals)
                    Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1)<.00001);
                Check(pair.Matches(l));
            }
            if (body==0 && rate==Spec.Full && mask==3)
            {
                var q=l.Profile;
                // Follow the side-to-cap section. A single inward blend must
                // turn monotonically from horizontal to vertical.
                double last=0;
                for(int j=q.High;j<q.Bands;++j)
                {
                    var a=q.Point(0,j);
                    var b=q.Point(0,j+1);
                    double angle=Math.Atan2((b.y-a.y)*l.HalfHeight,(a.z-b.z)*l.Radius);
                    Check(angle>=last-.001 && angle<=Math.PI*.5+.001);
                    last=angle;
                }
            }
            ++cases;
        }
        foreach(int mode in new[]{0,-1,1,16000,-10,-850})
        foreach(int body in new[]{0,1,2})
        foreach(bool inward in new[]{true,false})
        {
            var a=Spec.Fresh;
            a.Body=body;
            a.Linked=false;
            a.TopMm=mode;
            a.BottomMm=-300;
            a.BodyIn=a.PortIn=inward;
            a.EdgeRate=Spec.Full;
            a.CornerRate=body==0 ? 0 : Spec.Full;
            var l=new Layout(a);
            Check(l.Spec.EdgeMm==l.EdgeBudget);
            var fixedUnits=new Layout(l.WithRelative(false));
            Check(fixedUnits.Top.Plane==l.Top.Plane && fixedUnits.Radius==l.Radius);
            using(var pair=new BodyMeshes(l))
            {
                Inspect(pair.Skin,false,pair.SeatCount);
                Inspect(pair.Hull,true);
            }
        }
        var resize=Spec.Fresh;
        resize.SetEnd(true,-450);
        var small=new Layout(resize);
        resize.Resize(2,2500,false,true);
        var big=new Layout(resize);
        Check(big.Top.RiseMm>small.Top.RiseMm && big.Spec.TopMm==-450);
        resize.Fit=FitMode.Manual;
        resize.ManualMm=10000;
        resize.SetEnd(true,-850);
        try { new Layout(resize); throw new Exception("excess rise"); } catch(ArgumentException) {}
        var sides=Spec.Fresh;
        sides.Choose(Pattern.Ring);
        sides.Branches=2;
        Check(sides.Resize(2,1875,false,true));
        Check(sides.Millimetres(0)==1250 && sides.Millimetres(1)==1250 &&
              sides.Millimetres(2)==1875 && sides.Millimetres(3)==1875 &&
              sides.Millimetres(4)==1250 && sides.Millimetres(5)==1875);
        var split=Spec.Fresh;
        split.Split=true;
        split.PortRate=Spec.Full;
        split.SetEnd(true,-450);
        var before=new Layout(split);
        split.PortIn=true;
        using(var m=new BodyMeshes(before)) Check(!m.Matches(new Layout(split)));
        split.Couple();
        Check(split.PortRate==0 && !split.PortIn && !split.Split);
        try { split.Restore(7); throw new Exception("schema downgrade"); } catch(ArgumentException) {}
        split.SetEnd(true,-851);
        try { new Layout(split); throw new Exception("angle range"); } catch(ArgumentException) {}
        Console.WriteLine("PASS: "+cases+" dual edge and degree profiles");
    }

    private static void TubeSurface(Layout l,Mesh skin)
    {
        for(int i=0;i<skin.vertices.Length;i++)
        {
            var v=skin.vertices[i];
            var n=skin.normals[i];
            Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1)<.00001);
            double best=0;
            foreach(var p in l.Ports)
                if(p.Enabled) best=Math.Max(best,v.x*p.X+v.y*p.Y+v.z*p.Z);
            if(Math.Abs(best-l.Radius)<.00001 || (l.Spec.Enabled(0) && Math.Abs(v.y-l.UpperWall)<.00001) || (l.Spec.Enabled(1) && Math.Abs(v.y+l.LowerWall)<.00001)) continue; // flat terminal caps
            double d=v.x*v.x+v.y*v.y+v.z*v.z-best*best;
            Check(Math.Abs(d-l.HalfHeight*l.HalfHeight)<.00005);
        }
    }

    private static void GeneralTubes()
    {
        int count=0;
        foreach(Pattern mode in Enum.GetValues(typeof(Pattern)))
        for(int axes=0;axes<4;axes++)
        for(int k=0;k<(mode==Pattern.Regular ? 17 : mode==Pattern.Ring ? 4 : 1);k++)
        {
            if(mode==Pattern.Regular && k==0 && axes==0) continue;
            var s=Spec.Fresh;
            s.Choose(mode);
            s.Axes=axes;
            s.Offset=17;
            if(mode==Pattern.Regular) s.SetCount(k);
            if(mode==Pattern.Ring) s.Branches=k;
            var t=s.SelectBody(3);
            foreach(int rate in new[]{0,250000,Spec.Full})
            {
                var square=t;
                square.Section=rate==0 ? 1 : 2;
                square.TubeRate=rate;
                var q=new Layout(square);
                using(var pair=new BodyMeshes(q))
                {
                    Inspect(pair.Skin,false,pair.SeatCount);
                    foreach(var n in pair.Skin.normals)
                        Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1)<.00001);
                    Check(!pair.Matches(new Layout(t)));
                    if(rate==Spec.Full) TubeSurface(q,pair.Skin);
                    if(k==4 && mode==Pattern.Regular && axes==3)
                    {
                        // A square port has more reach at a corner than a round port.
                        double far=0;
                        foreach(var v in pair.Skin.vertices)
                            if(Math.Abs(v.y-q.UpperWall)<.00001)
                                far=Math.Max(far,Math.Sqrt(v.x*v.x+v.z*v.z));
                        double c=(double)rate/Spec.Full;
                        Check(Math.Abs(far/q.HalfHeight-(Math.Sqrt(2)*(1-c)+c))<.00001);
                    }
                }
            }
            Check(t.Mode==mode && t.Count==s.Count && t.Axes==axes && t.Branches==s.Branches);
            t.Resize(2,1250,true);
            var l=new Layout(t);
            using(var pair=new BodyMeshes(l))
            {
                Inspect(pair.Skin,false,pair.SeatCount);
                Inspect(pair.Hull,true);
                TubeSurface(l,pair.Skin);
                Check(pair.Matches(new Layout(t)));
                var solid=new Layout(t.SelectBody(0));
                for(int i=0;i<Layout.Slots;i++)
                    if(s.Enabled(i))
                    {
                        Check(solid.KeepsConnection(l,i));
                        Check(Math.Abs(l.Ports[i].Reach-l.Wall(i))<.00001);
                    }
            }
            count++;
        }
        foreach(int mm in new[]{99,132})
        {
            var old=Spec.Default;
            old.EdgeMm=mm;
            var saved=new Layout(old);
            var input=saved.WithRelative(true);
            Check(input.Relative && new Layout(input).Spec.EdgeMm==mm && !saved.Spec.Relative);
        }
        Console.WriteLine("PASS: "+count+" hub tube layouts, axial combinations and percent conversion");
    }

    private static void TubeJunctions()
    {
        int tubes=0;
        foreach(var mode in new[]{Pattern.T,Pattern.Y,Pattern.Cross})
        foreach(int size in Layout.Diameters)
        foreach(int rotation in new[]{0,17,359})
        foreach(int angle in new[]{60,90,120})
        {
            var s=Spec.Fresh; s.Choose(mode); s.Axes=0; s=s.SelectBody(3);
            s.Resize(2,size,false,true);
            s.Offset=rotation;
            s.Value=angle;
            var l=new Layout(s);
            Check(l.Spec.Axes==0 && l.Profile==null);
            var solid=Spec.Fresh;
            solid.Choose(mode);
            solid.Value=angle;
            solid.Offset=rotation;
            var old=new Layout(solid);
            Check(!old.KeepsConnection(l,0) && !old.KeepsConnection(l,1));
            using(var pair=new BodyMeshes(l))
            {
                Check(pair.Matches(l) && !pair.Matches(old));
                TubeSurface(l,pair.Skin);
                Inspect(pair.Skin,false,pair.SeatCount);
                Inspect(pair.Hull,true);
                for(int i=0;i<s.Count;i++)
                {
                    Check(old.KeepsConnection(l,i+2));
                    var p=l.Ports[i+2];
                    Check(Math.Abs(p.Diameter-size*.001)<.00001);
                }
            }
            ++tubes;
        }
        var bad=Spec.Fresh; bad.Choose(Pattern.Cross); bad.Axes=0; bad=bad.SelectBody(3);
        bad.Resize(2,2500,false);
        try { new Layout(bad); throw new Exception("Mixed tube sizes"); } catch(ArgumentException) {}
        bad.Resize(2,1250,false);
        bad.Value=1;
        try { new Layout(bad); throw new Exception("Oversized joint"); } catch(ArgumentException) {}
        Console.WriteLine("PASS: "+tubes+" constant diameter T/Y/Cross junctions");
    }

    private static void IndependentArms()
    {
        int count=0;
        foreach(int sides in new[] {0,1,3,4,6,8,16})
        foreach(int rate in new[] {0,400000,Spec.Full})
        foreach(int upper in new[] {625,1250,2500,5000})
        {
            var s=Spec.Fresh;
            s.SetCount(sides);
            s.Resize(0,upper,false);
            s.Resize(1,1875,false);
            s=s.SelectBody(3);
            Check(s.RoundRate==Spec.Full);
            s.Section=2; s.TubeRate=rate;
            s.Resize(2,1250,false,true);
            Check(s.Millimetres(0)==upper && s.Millimetres(1)==1875);
            var baseline=s.Restore(13);
            s.SetLength(0,5250);
            s.SetLength(1,2650);
            s.SetLength(2,6200);
            var l=s.Restore(13);
            Check(l.Spec.Equals(s) && Math.Abs(l.TotalHeight-7.9)<.00001);
            Check(Math.Abs(l.Ports[0].Reach-5.25)<.00001);
            Check(Math.Abs(l.Ports[1].Reach-2.65)<.00001);
            for(int i=2;i<sides+2;i++) Check(Math.Abs(l.Ports[i].Reach-6.2)<.00001);
            using(var mesh=new BodyMeshes(l))
            {
                Inspect(mesh.Skin,false,mesh.SeatCount);
                Inspect(mesh.Hull,true);
                Check(!mesh.Matches(baseline));
                var changed=s;
                changed.SetLength(0,7000);
                var longer=new Layout(changed);
                Check(!mesh.Matches(longer) && longer.Ports[1].Reach==l.Ports[1].Reach &&
                    longer.Ports[2].Reach==l.Ports[2].Reach);
                var width=s;
                width.Resize(1,625,false);
                Check(!mesh.Matches(new Layout(width)));
                foreach(var n in mesh.Skin.normals)
                    Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1)<.00001);
                float high=0,low=0;
                foreach(var v in mesh.Skin.vertices)
                { high=Math.Max(high,v.y); low=Math.Min(low,v.y); }
                Check(high==l.UpperWall && low==-l.LowerWall);
            }
            s.SetLength(0,1);
            var min=new Layout(s);
            Check(min.Spec.UpperArm==min.UpperMin);
            s.SetLength(0,0);
            Check(new Layout(s).UpperWall==baseline.UpperWall);
            ++count;
        }
        // Six 1.25 m sides and two 2.5 m ends used to expose the embedded
        // collar neck through the taper. Check the actual mating planes.
        var six=Spec.Fresh.SelectBody(3);
        six.SetCount(6);
        six.Resize(0,2500,false);
        six.Resize(1,2500,false);
        var flush=new Layout(six);
        using(var model=new BodyMeshes(flush))
        {
            Inspect(model.Skin,false,model.SeatCount);
            for(int i=0;i<8;i++)
            {
                var port=flush.Ports[i];
                Check(port.Enabled && port.StackSize==(i<2 ? 2 : 1));
                Check(port.Reach==flush.Wall(i));
                bool cap=false;
                foreach(var v in model.Skin.vertices)
                    if(Math.Abs(v.x-port.X*port.Reach)<1e-5 &&
                       Math.Abs(v.y-port.Y*port.Reach)<1e-5 &&
                       Math.Abs(v.z-port.Z*port.Reach)<1e-5) cap=true;
                Check(cap);
            }
        }
        Console.WriteLine("PASS: six radial and two axial nodes on cap centres");
        Console.WriteLine("PASS: "+count+" independent tube lengths and widths");
    }

    private static void SideSeats()
    {
        foreach(int count in new[]{1,4,6,16})
        foreach(int angle in new[]{0,17})
        foreach(int edge in new[]{0,250000,1000000})
        {
            var s=Spec.Fresh;
            s.Fit=FitMode.Standard;
            s.SetCount(count);
            s.Offset=angle;
            s.EdgeRate=edge;
            var l=new Layout(s);
            using(var m=new BodyMeshes(l))
            {
                Check(m.SeatCount==count && m.Matches(new Layout(s)));
                Inspect(m.Skin,false,m.SeatCount);
                if(l.OutlinePoints==null) Check(m.Hull==null);
                else Inspect(m.Hull,true);
                var v=m.Skin.vertices;
                int first=v.Length-count*(4*BodyMeshes.Segments+2);
                for(int i=0;i<count;i++)
                {
                    var p=l.Ports[i+2];
                    Check(p.Reach==l.Radius);
                    for(int j=0;j<BodyMeshes.Segments;j++)
                    {
                        var a=v[first+2+4*j]; var b=v[first+3+4*j];
                        double x=(a.x*p.Z-a.z*p.X)*l.Radius, y=a.y*l.HalfHeight;
                        Check(Math.Abs(x*x+y*y-.25*p.Diameter*p.Diameter)<.00001);
                        Check(Math.Abs(a.x*p.X+a.z*p.Z-1)<.00001);
                        Check(b.x*b.x+b.z*b.z<1);
                    }
                    first+=4*BodyMeshes.Segments+2;
                }
                s.Offset+=5;
                Check(!m.Matches(new Layout(s)));
            }
        }
        var flat=Spec.Fresh;
        flat.Body=1; flat.EdgeRate=0;
        using(var m=new BodyMeshes(new Layout(flat))) Check(m.SeatCount==0);
        Console.WriteLine("PASS: 24 cylinder seat layouts, flat face, cache and flush planes");
    }

    private static void Extensions()
    {
        int cases=0;
        foreach(int count in new[]{0,1,3,6,9,16})
        foreach(int body in new[]{0,1,2})
        foreach(int axes in new[]{0,1,2,3})
        {
            if(count==0 && axes==0) continue;
            var s=Spec.Fresh;
            s.SetCount(count);
            s.Axes=axes;
            s.Body=body;
            var old=new Layout(s);
            s.EnableStubs();
            var l=s.Restore(13);
            Check(l.Spec.Restore(13).Spec.Equals(l.Spec));
            Check(l.SpanMm==l.CoreMm+(count>0 ? 300 : 0));
            using(var mesh=new BodyMeshes(l))
            {
                Check(mesh.Matches(l) && !mesh.Matches(old));
                Inspect(mesh.Skin,false,mesh.SeatCount);
                var v=mesh.Skin.vertices;
                int first=v.Length-mesh.SeatCount*(4*BodyMeshes.Segments+2);
                for(int i=0;i<Layout.Slots;i++)
                {
                    if(!s.Enabled(i)) continue;
                    var p=l.Ports[i];
                    Check(Math.Abs(p.Reach-l.Wall(i)-.15)<1e-5);
                    Check(Math.Abs(old.Ports[i].Reach-old.Wall(i))<1e-5);
                    var centre=v[first];
                    Check(Math.Abs(centre.x*l.Radius-p.X*p.Reach)<1e-5 &&
                          Math.Abs(centre.y*l.HalfHeight-p.Y*p.Reach)<1e-5 &&
                          Math.Abs(centre.z*l.Radius-p.Z*p.Reach)<1e-5);
                    first+=4*BodyMeshes.Segments+2;
                }
                Check(first==v.Length);
            }
            cases++;
        }
        var defaults=Spec.Fresh;
        defaults.EnableStubs();
        var fresh=defaults.Restore(13);
        Check(Math.Abs(fresh.Ports[0].Reach-.8375)<.00001);
        Check(Math.Abs(fresh.Ports[2].Reach-1.0875)<.00001);
        var one=Spec.Fresh;
        one.EnableStubs(); one.SetCount(1);
        var expanded=new Layout(new Layout(one).Dimension(0,4000));
        var demo=new Layout(expanded.Dimension(1,2800));
        Check(demo.Spec.SideTwice==1200 && demo.Ports[2].Reach==2f);
        var longer=new Layout(demo.Dimension(2,1600));
        Check(longer.CoreMm==2400 && longer.SpanMm==4000);
        var odd=new Layout(longer.Dimension(0,4001));
        Check(odd.SpanMm==4001 && odd.Spec.SideTwice==1601);
        var linked=new Layout(odd.Dimension(3,400));
        Check(linked.Spec.BottomStub==400);
        var split=linked.Spec;
        split.LinkStubs=false;
        var ends=new Layout(new Layout(split).Dimension(4,250));
        Check(ends.Spec.TopStub==400 && ends.SpanMm==4001);
        Check(Math.Abs(ends.TotalHeight-ends.Top.Plane-ends.Bottom.Plane-.65)<1e-5);
        var bad=ends.Spec;
        bad.TopStub=99;
        try { new Layout(bad); throw new Exception("Short axial extension accepted"); }
        catch(ArgumentException) {}
        try { ends.Dimension(2,199); throw new Exception("Short side extension accepted"); }
        catch(ArgumentException) {}
        var tube=ends.Spec.SelectBody(3);
        Check(!tube.Stubs && tube.Tubes && tube.SelectBody(0).Stubs);
        Console.WriteLine("PASS: "+cases+" extension layouts, 2R, odd mm, linked ends and keep-out");
    }

    private static void EditorDimensions()
    {
        int n;
        foreach(var text in new[]{"641.5","641,5"})
            Check(Spec.TrySize(2,text,out n) && n==1283);
        foreach(var text in new[]{"", "4.", "12,3", "-1", "1e2", "30000.1", "a"})
            Check(!Spec.TrySize(2,text,out n));
        foreach(int i in new[]{0,1,3,4})
            Check(Spec.TrySize(i,"2800",out n) && n==2800 && !Spec.TrySize(i,"150.5",out n));

        var s=Spec.Fresh;
        s.EnableStubs();
        s.SetCount(5);
        s.Body=2; s.Fit=FitMode.Manual;
        s.ManualMm=2195; s.SideTwice=1283;
        s.SetEnd(true,-300);
        var five=new Layout(s);
        Check(five.SpanMm==3478);
        s.SetCount(6);
        var six=new Layout(s,true);
        Check(six.CoreMm==2563 && six.Spec.SideTwice==915 && six.SpanMm==3478);
        var revised=new Layout(six.Dimension(1,2700));
        Check(revised.SpanMm==3478 && revised.Spec.SideTwice==778);
        s.SideTwice=200;
        var minimal=new Layout(s,true);
        Check(minimal.SpanMm==2763 && minimal.CoreMm==2563 && minimal.Spec.SideTwice==200);
        for(int i=1;i<=12;i++)
        {
            try { six.Spec.Restore(i); throw new Exception("Previous schema accepted"); }
            catch(ArgumentException) {}
        }
        Check(six.Spec.Restore(13).SpanMm==3478);
        Console.WriteLine("PASS: dimensions, 5 to 6 sides at 3478 mm, 100 mm floor, save formats");
    }

    private static void SaddleTests()
    {
        int count=0;
        foreach(int sides in new[]{5,6,8,12,16})
        foreach(int rate in new[]{250000,500000,Spec.Full})
        foreach(int extension in new[]{100,101,150,458,594})
        {
            var s=Spec.Fresh;
            s.SetCount(sides); s.EnableStubs(); s.SideTwice=2*extension;
            s.Offset=17; s.JointRate=rate;
            var plain=new Layout(s);
            s.Blended=true;
            var l=s.Restore(13);
            Check(l.SpanMm==plain.SpanMm && l.TotalHeight>=plain.TotalHeight);
            for(int i=2;i<Layout.Slots;i++)
            {
                var port=l.Ports[i];
                if(!port.Enabled) continue;
                Check(port.Reach==plain.Ports[i].Reach && port.Blend==plain.Ports[i].Blend);
                double peak=Math.Min(port.Diameter*.25,(extension-100)*.001)*rate/Spec.Full;
                Check(Math.Abs(BodyMeshes.JointRadius(port,8)-peak)<.00001);
                Check(BodyMeshes.JointRadius(port,24)==BodyMeshes.JointRadius(port,8));
                Check(BodyMeshes.JointRadius(port,0)==port.Blend);
                if(port.Blend==0) continue;
                for(int j=0;j<BodyMeshes.Segments;j++)
                for(int step=0;step<=BodyMeshes.JointSteps;step++)
                {
                    var q=BodyMeshes.Joint(l,port,j,step);
                    Check(Math.Abs(q.x*port.Z-q.z*port.X)<=port.Diameter*.5+port.Blend+.00001);
                    Check(Math.Abs(q.y)<l.HalfHeight);
                    Check(port.Reach-port.X*q.x-port.Z*q.z>.09999);
                }
            }
            if(extension==100) Check(l.SaddleCount==0);
            if(extension==458 && rate==Spec.Full) Check(l.SaddleCount==sides);
            using(var pair=new BodyMeshes(l))
            {
                Check(pair.Matches(l) && !pair.Matches(plain));
                var mesh=pair.Skin;
                Check(mesh.vertices.Length<65535);
                var edges=new HashSet<Tuple<int,int>>();
                int begin=mesh.triangles.Length-l.SaddleCount*BodyMeshes.BridgeIndices;
                for(int k=begin;k<mesh.triangles.Length;k+=3)
                {
                    int a=mesh.triangles[k],b=mesh.triangles[k+1],c=mesh.triangles[k+2];
                    var u=mesh.vertices[b]-mesh.vertices[a]; var v=mesh.vertices[c]-mesh.vertices[a];
                    double x=u.y*v.z-u.z*v.y,y=u.z*v.x-u.x*v.z,z=u.x*v.y-u.y*v.x;
                    Check(x*x+y*y+z*z>0);
                    Check(edges.Add(Tuple.Create(a,b)) && edges.Add(Tuple.Create(b,c)) && edges.Add(Tuple.Create(c,a)));
                }
                foreach(var e in edges) Check(edges.Contains(Tuple.Create(e.Item2,e.Item1)));
                for(int k=0;k<l.SaddleCount;k++)
                {
                    var saddle=l.Saddles[k];
                    int first=mesh.vertices.Length-(l.SaddleCount-k)*BodyMeshes.BridgeVertices;
                    // A parabolic waist has positive constant second differences.
                    int waist=first+BodyMeshes.Half*BodyMeshes.Row;
                    double last=0;
                    Check(saddle.Throat>=l.Radius+.00099 && saddle.Curve>=0 && saddle.Curve<=1);
                    for(int i=1;i<BodyMeshes.Steps;i++)
                    {
                        var a=mesh.vertices[waist+i-1];
                        var b=mesh.vertices[waist+i];
                        var c=mesh.vertices[waist+i+1];
                        double curvature=(a.x-2.0*b.x+c.x)*saddle.X+(a.z-2.0*b.z+c.z)*saddle.Z;
                        Check(curvature>0);
                        if(saddle.Curve==1 && i>1) Check(Math.Abs(curvature-last)<.000003);
                        last=curvature;
                    }
                    for(int side=0;side<2;side++)
                    for(int sign=-1;sign<=1;sign+=2)
                    for(int step=0;step<=BodyMeshes.JointSteps;step++)
                    {
                        int row=BodyMeshes.Half+sign*(BodyMeshes.Flank+step);
                        int idx=first+row*BodyMeshes.Row+side*BodyMeshes.Steps;
                        int slot=side==0 ? saddle.A : saddle.B;
                        int angle=(BodyMeshes.Segments+(side==0 ? sign*BodyMeshes.Flank :
                            BodyMeshes.Segments/2-sign*BodyMeshes.Flank))%BodyMeshes.Segments;
                        var p=BodyMeshes.Joint(l,l.Ports[slot],angle,step);
                        var expected=new Vector3(p.x/l.Radius,p.y/l.HalfHeight,p.z/l.Radius);
                        Check(expected.Equals(mesh.vertices[idx]));
                        int seat=Array.IndexOf(mesh.vertices,expected,0,mesh.vertices.Length-l.SaddleCount*BodyMeshes.BridgeVertices);
                        Check(seat>=0 && mesh.normals[seat].Equals(mesh.normals[idx]));
                    }
                    for(int j=first;j<first+BodyMeshes.BridgeVertices;j++)
                    {
                        var n=mesh.normals[j];
                        Check(Math.Abs(n.x*n.x+n.y*n.y+n.z*n.z-1)<.00001);
                        var v=mesh.vertices[j];
                        foreach(int slot in new[]{saddle.A,saddle.B})
                        {
                            var p=l.Ports[slot];
                            Check(plain.Ports[slot].Reach==p.Reach);
                            Check(p.Reach-(p.X*v.x+p.Z*v.z)*l.Radius>.09999);
                        }
                    }
                    count++;
                }
            }
        }
        var demo=Spec.Fresh;
        demo.EnableStubs(); demo.SetCount(6); demo.Fit=FitMode.Manual;
        demo.ManualMm=2563; demo.SideTwice=915; demo.Blended=true; demo.JointRate=Spec.Full;
        demo.CoreHeightMm=1950;
        var grown=new Layout(demo);
        Check(grown.SaddleCount==6 && grown.Spec.CoreHeightMm==2323);
        Check(Math.Abs(grown.Ports[2].Blend-.0093425)<.00001);
        Check(Math.Abs(BodyMeshes.JointRadius(grown.Ports[2],8)-.3125)<.00001);
        Check(grown.Spec.Restore(13).HalfHeight==grown.HalfHeight);
        var topView=demo;
        topView.CoreHeightMm=2000;
        topView.SideTwice=1187;
        topView.TopStub=topView.BottomStub=375;
        topView.JointRate=Spec.Full/2;
        var section=new Layout(topView);
        Check(section.SaddleCount==6 && section.SpanMm==3750);
        foreach(var saddle in section.Saddles)
            Check(Math.Abs(saddle.Throat-(1.25+.625*Math.Cos(Math.PI/6)/4))<.00001);
        demo.Resize(2,625,false);
        Check(new Layout(demo).SaddleCount==4);
        demo.JointRate=0;
        Check(new Layout(demo).SaddleCount==0);
        Check(!demo.SelectBody(1).Blended && !demo.SelectBody(3).Blended);
        Check(count==478);
        Console.WriteLine("PASS: "+count+" closed saddles, mixed ports, cache, normals and straight reserve");
    }

    private static void EditHeightTests()
    {
        var e=new NumberEdit();
        e.Begin("2195");
        e.Arrow(-1,false); e.Delete(true); e.Insert("8"); e.Delete(false);
        Check(e.Text=="218" && e.Cursor==3);
        e.Move(0,false); e.Delete(true); e.Arrow(1,false); e.Arrow(1,true);
        e.Insert("00"); Check(e.Text=="2008" && e.Cursor==3);
        e.Move(0,false); e.Move(e.Text.Length,true); e.Delete(false);
        Check(e.Text=="" && e.Cursor==0);
        e.Insert("641,5"); e.Insert("invalid"); e.Insert("123456");
        Check(e.Text=="641,5");
        e.Move(1,false); e.Move(4,true); e.Arrow(-1,false);
        Check(e.Cursor==1 && e.Anchor==1);
        e.Move(5,true); e.Arrow(1,false); e.Delete(false);
        Check(e.Cursor==5 && e.Text=="641,5");

        foreach(int body in new[]{0,1,2})
        {
            var s=Spec.Fresh;
            s.EnableStubs(); s.SetCount(6); s.Body=body;
            s.JointRate=Spec.Full; s.Fit=FitMode.Manual;
            s.ManualMm=2563; s.SideTwice=915;
            var compact=new Layout(s);
            Check(compact.SideConstraint=="Core" && Math.Abs(compact.SideLimit-.0093425)<.00001);
            var wider=new Layout(compact.Dimension(1,3000));
            Check(wider.SpanMm==3478 && Math.Abs(wider.SideLimit-.1175)<.00001);
            var tall=wider.Dimension(5,2500).Restore(13);
            Check(tall.HalfHeight==1.25f && tall.CoreMm==3000 && tall.SpanMm==3478);
            Check(tall.Ports[2].Blend==wider.Ports[2].Blend && tall.Ports[2].Reach==wider.Ports[2].Reach);
            Check(tall.Ports[0].Reach>wider.Ports[0].Reach && tall.Ports[1].Reach>wider.Ports[1].Reach);
            using(var pair=new BodyMeshes(tall)) Check(pair.Skin.vertices.Length>0);
            try { tall.Dimension(5,tall.MinimumHeightMm-1); throw new Exception("Short core"); }
            catch(ArgumentException) {}
            var shorter=tall.Spec;
            shorter.CoreHeightMm=1;
            Check(new Layout(shorter).Spec.CoreHeightMm==tall.MinimumHeightMm);
            shorter.CoreHeightMm=0;
            Check(new Layout(shorter).HalfHeight==wider.HalfHeight);
        }
        Console.WriteLine("PASS: number buffer, caret, deletion, selection, height, side limits and axial reach");
    }

    private static void JointTests()
    {
        int cases=0;
        foreach(int body in new[]{0,1,2})
        foreach(bool blended in body==0 ? new[]{false,true} : new[]{false})
        foreach(int sides in new[]{1,4,6,16})
        foreach(int rate in new[]{0,500000,Spec.Full})
        foreach(int slope in new[]{0,-300})
        {
            var s=Spec.Fresh;
            s.EnableStubs(); s.JointRate=rate; s.Blended=blended;
            s.SetCount(sides); s.Body=body; s.SetEnd(true,slope);
            if(body>0) s.CornerRate=500000;
            s.SideTwice=800; s.Offset=17;
            var l=s.Restore(13);
            using(var pair=new BodyMeshes(l))
            {
                var t=pair.Skin.triangles;
                var v=pair.Skin.vertices;
                var edges=new HashSet<Tuple<Vector3,Vector3>>();
                // A saddle shares its two rim curves with the seats. Each
                // closed shell must still pair every directed edge exactly once.
                int firstBridge=t.Length-l.SaddleCount*BodyMeshes.BridgeIndices;
                for(int i=0;i<t.Length;i+=3)
                {
                    if(i>=firstBridge && (i-firstBridge)%BodyMeshes.BridgeIndices==0)
                    {
                        foreach(var e in edges) Check(edges.Contains(Tuple.Create(e.Item2,e.Item1)));
                        edges.Clear();
                    }
                    var a=v[t[i]]; var b=v[t[i+1]]; var c=v[t[i+2]];
                    var u=b-a; var w=c-a;
                    double x=u.y*w.z-u.z*w.y,y=u.z*w.x-u.x*w.z,z=u.x*w.y-u.y*w.x;
                    Check(x*x+y*y+z*z>0);
                    Check(edges.Add(Tuple.Create(a,b)) && edges.Add(Tuple.Create(b,c)) && edges.Add(Tuple.Create(c,a)));
                }
                foreach(var e in edges) Check(edges.Contains(Tuple.Create(e.Item2,e.Item1)));
                foreach(var normal in pair.Skin.normals)
                    Check(Math.Abs(normal.x*normal.x+normal.y*normal.y+normal.z*normal.z-1)<.00001);
                for(int i=0;i<Layout.Slots;i++)
                {
                    var p=l.Ports[i];
                    if(!p.Enabled) continue;
                    if(rate==0 || i<2 && slope!=0) { Check(p.Blend==0); continue; }
                    Check(p.Blend>0);
                    for(int j=0;j<BodyMeshes.Segments;j++)
                    for(int k=0;k<=BodyMeshes.JointSteps;k++)
                    {
                        var a=BodyMeshes.Joint(l,p,j,k);
                        Check(p.Reach-(p.X*a.x+p.Y*a.y+p.Z*a.z)>.09999);
                    }
                }
            }
            cases++;
        }
        Console.WriteLine("PASS: "+cases+" joint blends, closed meshes, normals and 100 mm reserve");
    }

    public static void Run()
    {
        EditorDimensions();
        JointTests();
        EditHeightTests();
        SaddleTests();
        Extensions();
        SideSeats();
        IndependentArms();
        DualEdges();
        TubeJunctions();
        GeneralTubes();

        Transitions();
        BodyChange();
        AdaptiveRadii();
        Rounded();
        var s = Spec.Default;
        for (int count = 0; count <= 16; ++count)
        foreach (int angle in new[] { 0, 17, 359 })
        {
            s.SetCount(count);
            s.Offset = angle;
            Compare(s);
        }
        s.SetCount(2); s.Angles = "000090"; Compare(s);
        s.SetCount(3); s.Angles = "000090270"; Compare(s);
        s.SetCount(7); s.SetBearing(3,58); Compare(s);
        s.SetCount(6); s.Offset = 0; s.Resize(0,3330,false); s.Resize(1,2500,false);
        Compare(s);
        s.Body = 1;
        Check(new Layout(s).OutlinePoints.Length == 6);
        try { s.Restore(2); throw new Exception("Polygon in old schema"); }
        catch (ArgumentException) { }
        s.SetCount(3); s.Angles = "000006120";
        try { new Layout(s); throw new Exception("Oversized corners"); }
        catch (ArgumentException) { }
        s.Body = 0;
        Check(new Layout(s).Radius < 16);
        s.Choose(Pattern.Ring);
        for (int mask = 0; mask <= 3; ++mask)
        {
            s.Branches = mask;
            s.Value = 7;
            Compare(s);
        }
        Console.WriteLine("PASS: 118 polygon variants, port planes, meshes, hulls, winding and disposal");
    }
}
