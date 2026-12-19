using System;
using System.Globalization;

namespace ProceduralHubs.Multi
{
    // One value snapshot. Dimensions are mm, including the ring centreline diameter.
    internal struct StationPlan
    {
        public int Diameter, Segments, Width, Height, Stub, Spokes, Overall, Core;
        public int Port, Rim, Pieces, Extra, Dock;
        public const int HubPair=1, RingPair=2, Seam=4;
        public const int Ring=0, Spoke=1, Hub=2, Plain=3;
        public static StationPlan Default => new StationPlan {
            Diameter=50000, Segments=12, Width=3750, Height=2500, Stub=375, Spokes=6,
            Overall=3750, Core=2563, Port=1250, Rim=1250, Pieces=1
        };
        public bool Radial => (Dock&3)!=0;
        public double Inner => (Diameter-Width)*.5-Stub;
        public double Gap => Inner-Overall*.5;
        public double Hardware => ((Dock&1)+((Dock>>1)&1))*2*Stack(Port);
        public double Setback => (Dock&Seam)==0 ? 0 : Stack(Rim);
        public double Length => (Gap-Hardware-Extra)/Pieces;
        public int ExternalCount => 2*(Spokes*((Dock&1)+((Dock>>1)&1))+Segments*((Dock>>2)&1));
        // For visual planning, place the unassigned reserve at the ring end.
        public double SpokeCentreMm(int index) =>
            Overall*.5+((Dock&HubPair)!=0 ? 2*Stack(Port) : 0)+(index+.5)*Length;
        public double HalfAngle => Math.PI/Segments;

        // Nominal distances between stack nodes in the KSP 1.12.5 configs.
        public static double Stack(int mm) => mm==625 ? 147.4114 : mm==1250 ? 282.8832 : mm==2500 ? 290 : 0;
        public static string Model(int mm) => mm==625 ? "Jr." : mm==1250 ? "Standard" : mm==2500 ? "Sr." : "Custom";

        public string Encode(int role) => string.Join(":",new[]{role,Diameter,Segments,Width,Height,Stub,
            Spokes,Overall,Core,Port,Rim,Pieces,Extra,Dock});

        public static StationPlan Decode(string data,out int role)
        {
            var fields=data.Split(':');
            if(fields.Length!=14) throw new ArgumentException("Invalid station record");
            int[] n=new int[14];
            for(int i=0;i<n.Length;i++)
                if(!int.TryParse(fields[i],NumberStyles.None,CultureInfo.InvariantCulture,out n[i]))
                    throw new ArgumentException("Invalid station number");
            role=n[0];
            if(role>Plain) throw new ArgumentException("Invalid station part");
            var p=new StationPlan { Diameter=n[1],Segments=n[2],Width=n[3],Height=n[4],Stub=n[5],
                Spokes=n[6],Overall=n[7],Core=n[8],Port=n[9],Rim=n[10],Pieces=n[11],Extra=n[12],Dock=n[13] };
            p.Check();
            return p;
        }

        public void Check()
        {
            if(Diameter<10000 || Diameter>150000 || Segments<3 || Segments>64 ||
               Width<1000 || Width>8000 || Height<1000 || Height>8000 ||
               Stub<100 || Stub>1200 || Extra<0 || Extra>10000 || Pieces<1 || Pieces>12 ||
               Core<1250 || Overall>32000 || Overall<Core+200 || Dock<0 || Dock>7 ||
               Port<625 || Port>5000 || Rim<625 || Rim>5000)
                throw new ArgumentException("Check station dimensions");
            if(Spokes<2 || Spokes>16 || Segments%Spokes!=0)
                throw new ArgumentException("Spokes must divide segment count");
            if((Radial && Stack(Port)==0) || ((Dock&Seam)!=0 && Stack(Rim)==0))
                throw new ArgumentException("Select a Stock docking diameter");
            if(Port>Height || Rim>Math.Min(Width,Height))
                throw new ArgumentException("Enlarge ring section for ports");
            if(Length<Port) throw new ArgumentException("Spoke too short for this diameter");
            if(Length>32000) throw new ArgumentException("Split spoke into more pieces");
            if(2*(Inner-((Dock&RingPair)!=0 ? 2*Stack(Port) : 0))*Math.Sin(HalfAngle)<Port ||
               (Diameter-Width)*Math.Sin(HalfAngle)-2*Setback<Port+100)
                throw new ArgumentException("Ring ports need more clearance");
            if(Diameter*Math.Sin(HalfAngle)>32000)
                throw new ArgumentException("Use more segments for this span");
        }

        public Spec Part(int role)
        {
            Check();
            var s=Spec.Fresh;
            if(role==Hub)
            {
                s.EnableStubs();
                s.SetCount(Spokes);
                s.Resize(2,Port,false,true);
                s.Fit=FitMode.Manual;
                s.ManualMm=Core;
                s.SideTwice=Overall-Core;
            }
            else
            {
                s=s.SelectBody(3);
                s.Axes=0;
                s.SetCount(2);
                if(role!=Spoke)
                {
                    s.Choose(Pattern.Ring);
                    s.Value=Segments;
                    s.Branches=role==Ring ? 1 : 0;
                }
                s.Resize(2,Port,true);
                if(role!=Spoke) { s.Resize(2,Rim,false); s.Resize(3,Rim,false); }
            }
            s.Station=Encode(role);
            return s;
        }

        public int MinimumCore()
        {
            var s=Spec.Fresh;
            s.EnableStubs();
            s.SetCount(Spokes);
            s.Resize(2,Port,false,true);
            return new Layout(s).CoreMm;
        }
    }
}
