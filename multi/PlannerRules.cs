using System;
using System.Collections.Generic;

namespace ProceduralHubs.Multi
{
    // Bit positions match the twelve station fields in the geometry and docking pages.
    internal static class PlannerRules
    {
        internal static readonly string[] Names={"Ring dia.","Segments","Width","Height","Inner stub","Spokes",
            "Hub overall","Hub core","Port dia.","Rim dia.","Pieces","Other parts"};

        internal static int Value(StationPlan p,int index)
        {
            switch(index)
            {
                case 0:return p.Diameter;
                case 1:return p.Segments;
                case 2:return p.Width;
                case 3:return p.Height;
                case 4:return p.Stub;
                case 5:return p.Spokes;
                case 6:return p.Overall;
                case 7:return p.Core;
                case 8:return p.Port;
                case 9:return p.Rim;
                case 10:return p.Pieces;
                case 11:return p.Extra;
                default:throw new ArgumentOutOfRangeException();
            }
        }

        internal static int Changes(StationPlan a,StationPlan b)
        {
            int mask=0;
            for(int i=0;i<Names.Length;i++) if(Value(a,i)!=Value(b,i)) mask|=1<<i;
            return mask;
        }

        // Invert the spoke length and both ring clearance inequalities in StationPlan.Check.
        private static int MinimumDiameter(StationPlan p)
        {
            double sine=Math.Sin(p.HalfAngle);
            double radial=p.Width+2*p.Stub+p.Overall+2*(p.Hardware+p.Extra+p.Pieces*p.Port);
            double inner=p.Width+2*p.Stub+((p.Dock&StationPlan.RingPair)!=0 ? 4*StationPlan.Stack(p.Port) : 0)+p.Port/sine;
            double rim=p.Width+(p.Port+100+2*p.Setback)/sine;
            return (int)Math.Ceiling(Math.Max(radial,Math.Max(inner,rim)));
        }

        internal static int Diagnose(StationPlan p,out string message)
        {
            int fields=0;
            message=null;
            int height=Math.Max(p.Rim,p.Port);
            if(p.Height<height) { fields|=8; message="Height "+p.Height+" mm. Minimum "+height+" mm."; }
            if(p.Width<p.Rim) { fields|=4; message+=" Width "+p.Width+" mm. Minimum "+p.Rim+" mm."; }
            if(p.Segments%p.Spokes!=0)
            {
                fields|=2;
                message=message ?? "Segments "+p.Segments+" must be a multiple of "+p.Spokes+" spokes.";
            }
            if(p.Radial && StationPlan.Stack(p.Port)==0) fields|=1<<8;
            if((p.Dock&4)!=0 && StationPlan.Stack(p.Rim)==0) fields|=1<<9;
            if((fields&768)!=0) message=message ?? "Docking requires 625, 1250 or 2500 mm. Choose a size on Docking.";
            int minimum=MinimumDiameter(p);
            if(p.Diameter<minimum)
            {
                fields|=1;
                message=message ?? "Ring dia. "+p.Diameter+" mm. Minimum "+minimum+" mm for current clearances.";
            }
            if(p.Length>32000)
            {
                fields|=1<<10;
                message=message ?? "Pieces "+p.Pieces+". Minimum "+Math.Ceiling((p.Gap-p.Hardware-p.Extra)/32000)+" per spoke.";
            }
            if(p.Diameter*Math.Sin(p.HalfAngle)>32000)
            {
                fields|=2;
                int n=(int)Math.Ceiling(Math.PI/Math.Asin(32000.0/p.Diameter));
                message=message ?? "Segments "+p.Segments+". Minimum "+n+" for this span.";
            }
            if(p.Overall<p.Core+200)
            {
                fields|=1<<6;
                message=message ?? "Hub overall "+p.Overall+" mm. Minimum "+(p.Core+200)+" mm.";
            }
            try
            {
                int core=p.MinimumCore();
                if(p.Core<core)
                {
                    fields|=1<<7;
                    message=message ?? "Hub core "+p.Core+" mm. Minimum "+core+" mm.";
                }
            }
            catch(ArgumentException e) { fields|=1<<7; message=message ?? e.Message; }
            return fields;
        }

        internal static void Validate(StationPlan p)
        {
            p.Check();
            for(int i=0;i<4;i++) new Layout(p.Part(i));
            if(p.Dock==0 && p.Extra==0) new StationTree(p);
        }

        // Preserve port sizes, spoke count, docking and extra hardware. Search nearest
        // multiples first. Keep both equidistant segment options for the player.
        internal static List<StationPlan> Propose(StationPlan original,int locks,out string reason)
        {
            var results=new List<StationPlan>(2);
            reason=null;
            var p=original;
            if((p.Radial && StationPlan.Stack(p.Port)==0) || ((p.Dock&4)!=0 && StationPlan.Stack(p.Rim)==0))
            {
                reason="Select a compatible stock diameter on Docking or choose Direct.";
                return results;
            }
            p.Width=Math.Max(p.Width,p.Rim);
            p.Height=Math.Max(p.Height,Math.Max(p.Rim,p.Port));
            try { p.Core=Math.Max(p.Core,p.MinimumCore()); }
            catch(ArgumentException e) { reason=e.Message; return results; }
            p.Overall=Math.Max(p.Overall,p.Core+200);
            if(p.Overall>32000) { reason="Hub needs more than 32000 mm. Reduce spokes or port size."; return results; }
            int conflicts=0;
            for(int distance=0;distance<=61;distance++)
            {
                for(int sign=-1;sign<=1;sign+=2)
                {
                    if(distance==0 && sign==1) continue;
                    p.Segments=original.Segments+sign*distance;
                    if(p.Segments<3 || p.Segments>64 || p.Segments%p.Spokes!=0) continue;
                    p.Pieces=original.Pieces;
                    p.Diameter=Math.Max(original.Diameter,MinimumDiameter(p));
                    p.Pieces=Math.Max(p.Pieces,(int)Math.Ceiling((p.Gap-p.Hardware-p.Extra)/32000));
                    p.Diameter=Math.Max(p.Diameter,MinimumDiameter(p));
                    if(p.Diameter>150000 || p.Diameter*Math.Sin(p.HalfAngle)>32000) continue;
                    try { Validate(p); }
                    catch(ArgumentException) { continue; }
                    int blocked=Changes(original,p)&locks;
                    if(blocked!=0) { if(conflicts==0) conflicts=blocked; continue; }
                    results.Add(p);
                }
                if(results.Count!=0) return results;
            }
            reason="No fit within limits. Check spoke count, ring size and port diameters.";
            if(conflicts!=0)
            {
                var names=new List<string>();
                for(int i=0;i<Names.Length;i++) if((conflicts&(1<<i))!=0) names.Add(Names[i]);
                reason="Unlock "+string.Join(", ",names.ToArray())+" to allow a valid correction.";
            }
            return results;
        }
    }
}
