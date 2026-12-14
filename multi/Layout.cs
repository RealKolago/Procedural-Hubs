using System;
using System.Globalization;

namespace ProceduralHubs.Multi
{
    // Per-window edit buffer. Cursor positions are gaps between digits.
    internal sealed class NumberEdit
    {
        public string Text { get; private set; }
        public int Cursor, Anchor;
        public int Start => Math.Min(Cursor,Anchor);
        public int End => Math.Max(Cursor,Anchor);
        public void Begin(string text) { Text=text; Anchor=Cursor=text.Length; }
        public void Move(int position,bool extend)
        {
            Cursor=Math.Max(0,Math.Min(Text.Length,position));
            if(!extend) Anchor=Cursor;
        }
        public void Arrow(int step,bool extend)
        {
            Move(!extend && Cursor!=Anchor ? (step<0 ? Start : End) : Cursor+step,extend);
        }
        public void Delete(bool back)
        {
            if(Cursor==Anchor) Move(Cursor+(back ? -1 : 1),true);
            if(Cursor!=Anchor) Insert("");
        }
        public void Insert(string value)
        {
            if(value==null || Text.Length-(End-Start)+value.Length>10) return;
            foreach(char c in value) if((c<'0'||c>'9') && c!=',' && c!='.') return;
            int at=Start;
            Text=Text.Remove(at,End-at).Insert(at,value);
            Anchor=Cursor=at+value.Length;
        }
    }

    internal enum FitMode { Compact=1, Standard, Spacious, Manual }

    internal enum Pattern { Regular = 0, L = 1, T = 2, Y = 3, Cross = 4, Ring = 5 }

    // Slot 0/1 is top/bottom. Slot 2+i always means phSide{i}, never a list index in KSP.
    internal struct Spec
    {
        public string Station;
        public int Count, Offset, Axes, Body;
        public string Sizes, Angles;
        public Pattern Mode;
        public FitMode Fit;
        // Twice the projection in mm keeps odd overall diameters exact.
        public int SideTwice, TopStub, BottomStub;
        public bool LinkStubs;
        public bool Stubs => SideTwice!=0;
        public const int Reserve=100;
        public void EnableStubs()
        {
            Modern=true;
            SideTwice=300;
            TopStub=BottomStub=150;
            LinkStubs=true;
        }
        public int ManualMm, EdgeMm, CornerMm;
        // Flat = 0, Auto = -1, otherwise manual millimetres.
        public int TopMm, BottomMm;
        public bool Linked, Relative;
        // Store angle mode as negative tenths of a degree (-10..-850).
        public bool Modern, Split, BodyIn, PortIn, Tubes;

        // 0 round, 1 square, 2 rounded square. Rate is a fraction of half width.
        public int Section, TubeRate;
        public int RoundRate => Section==0 ? Full : TubeRate;
        // Zero selects the geometric minimum. Positive lengths end at the mating plane.
        public int UpperArm, LowerArm, SideArm;
        public int LengthMm(int i) => i==0 ? UpperArm : i==1 ? LowerArm : SideArm;
        public void SetLength(int i,int mm)
        {
            if (i==0) UpperArm=mm;
            else if (i==1) LowerArm=mm;
            else SideArm=mm;
        }

        public Spec SelectBody(int index)
        {
            if (index==(Tubes ? 3 : Body)) return this;
            var next=this;
            next.Blended=false;
            if (index==3)
            {
                next.CoreHeightMm=next.JointRate=next.TopStub=next.BottomStub=next.SideTwice=0;
                next.LinkStubs=false;
                next.Tubes=next.Modern=next.Relative=next.Linked=true;
                next.Body=next.ManualMm=next.EdgeMm=next.CornerMm=0;
                next.EdgeRate=next.CornerRate=next.TopMm=next.BottomMm=0;
                next.BodyIn=false;
                next.Couple();
                next.Fit=FitMode.Compact;
                int source=ActiveSides>0 ? 2 : Enabled(0) ? 0 : 1;
                next.Resize(2,Millimetres(source),false,true);
            }
            else
            {
                if (Tubes) { next.EdgeRate=Full/4; next.EnableStubs(); }
                next.Tubes=false;
                next.UpperArm=next.LowerArm=next.SideArm=0;
                next.Section=next.TubeRate=0;
                next.Body=index;
                if (index==0) next.CornerMm=next.CornerRate=0;
            }
            return next;
        }
        public int PortMm, PortRate;
        public void Couple()
        {
            Split = false;
            PortMm = PortRate = 0;
            PortIn = BodyIn;
        }
        public static Spec Fresh
        {
            get
            {
                var s = Default;
                s.Fit = FitMode.Compact;
                s.Modern = s.Linked = s.Relative = true;
                s.EdgeRate = Full/4;
                return s;
            }
        }
        private bool ValidEnd(int value) => (value >= -1 && value <= 16000) ||
            (Modern && value <= -10 && value >= -850);
        public int EdgeRate, CornerRate;
        public const int Full = 1000000;
        public bool Sloped => TopMm != 0 || BottomMm != 0;
        public void SetEnd(bool top, int value)
        {
            if (top || Linked) TopMm = value;
            if (!top || Linked) BottomMm = value;
        }
        public double Clearance => Fit == FitMode.Standard ? .1 : Fit == FitMode.Spacious ? .25 : .04;
        public int Value, Branches;

        public static string RingLabel(int i) => i == 2 ? "Rim A" : i == 3 ? "Rim B" : i == 4 ? "Inner" : "Outer";
        public int ActiveSides => Mode == Pattern.Ring ? 2+(Branches&1)+(Branches>>1) : Count;
        public double Interior => 180.0-360.0/Value;
        public string ModeName => Mode == Pattern.Ring ? "Ring Segment" : Mode.ToString();

        public bool Enabled(int slot)
        {
            if (slot < 2) return (Axes & (1 << slot)) != 0;
            if (slot >= Count+2) return false;
            return Mode != Pattern.Ring || slot < 4 || (Branches & (1 << (slot-4))) != 0;
        }

        public void Choose(Pattern mode)
        {
            int active = ActiveSides;
            Mode = mode;
            Branches = 0;
            Value = mode == Pattern.Regular ? 0 : mode == Pattern.Ring ? 8 : mode == Pattern.Y ? 120 : 90;
            Count = mode == Pattern.Regular ? active : mode == Pattern.L ? 2 :
                mode == Pattern.T || mode == Pattern.Y ? 3 : 4;
            Angles = "regular";
        }

        private double BaseAngle(int i)
        {
            switch (Mode)
            {
                case Pattern.L: return i == 0 ? 0 : Value;
                case Pattern.T: return i == 0 ? (270+Value)%360 : i == 1 ? 90 : 270;
                case Pattern.Y: return i == 0 ? 0 : 180+(i == 1 ? -.5 : .5)*Value;
                case Pattern.Cross: return (i/2)*180+(i%2)*Value;
                case Pattern.Ring: return i == 0 ? Interior/2 : i == 1 ? 360-Interior/2 : i == 2 ? 0 : 180;
                default: return i*360.0/Count;
            }
        }

        public double Bearing(int slot)
        {
            if (slot < 2) return 0;
            int side = slot - 2;
            double degrees = Angles == "regular" || Angles[side*3] == '-' ?
                BaseAngle(side) : Number(Angles, side*3, 3);
            return (degrees + Offset) % 360;
        }

        public void SetCount(int count)
        {
            Mode = Pattern.Regular;
            Value = Branches = 0;
            Count = count;
            Angles = "regular";
        }

        public static Spec Default => new Spec {
            Fit=FitMode.Compact, Count = 4, Axes = 3, Sizes = new string('1', Layout.Slots), Angles = "regular"
        };

        public const int CurrentSchema=13;
        public int JointRate, CoreHeightMm;
        public bool Blended;

        public Layout Restore(int schema)
        {
            if(schema!=CurrentSchema || !Modern || Fit<FitMode.Compact || Tubes==Stubs)
                throw new ArgumentException("Unsupported PH-02 save. Place a new hub.");
            return new Layout(this);
        }

        public static bool TrySize(int row,string text,out int value)
        {
            value=0;
            decimal mm;
            if(string.IsNullOrEmpty(text) || text.EndsWith(".") || text.EndsWith(",") ||
               !decimal.TryParse(text.Replace(',','.'),NumberStyles.AllowDecimalPoint,
                    CultureInfo.InvariantCulture,out mm) || mm>32000) return false;
            if(row==2) mm*=2;
            if(mm!=decimal.Truncate(mm)) return false;
            value=(int)mm;
            return true;
        }

        public void SetBearing(int slot, int? absolute)
        {
            if (slot < 2 || !Enabled(slot) || absolute < 0 || absolute >= 360)
                throw new ArgumentOutOfRangeException();
            string tokens = Angles == "regular" ? new string('-', Count*3) : Angles;
            int start = (slot-2)*3;
            string token = absolute.HasValue ?
                ((absolute.Value + 360 - Offset) % 360).ToString("D3", CultureInfo.InvariantCulture) : "---";
            Angles = tokens.Remove(start, 3).Insert(start, token);
            if (Angles == new string('-', Count*3)) Angles = "regular";
        }

        private static int Number(string text, int start, int length)
        {
            int value = 0;
            for (int i = start; i < start+length; ++i)
            {
                if (text[i] < '0' || text[i] > '9') throw new ArgumentException("Invalid digits");
                value = value * 10 + text[i] - '0';
            }
            return value;
        }

        public void Validate()
        {
            if ((uint)CoreHeightMm>32000 || (Tubes && CoreHeightMm!=0)) throw new ArgumentException("Invalid core height");
            if ((uint)JointRate>Full || (Tubes && JointRate!=0)) throw new ArgumentException("Invalid joint radius");
            if (Stubs ? (!Modern || Tubes || SideTwice<2*Reserve || SideTwice>32000 ||
                TopStub<Reserve || TopStub>16000 || BottomStub<Reserve || BottomStub>16000 ||
                (LinkStubs && TopStub!=BottomStub)) : TopStub!=0 || BottomStub!=0 || LinkStubs)
                throw new ArgumentException("Keep 100 mm clear at each port");
            if (!Modern && (Split || BodyIn || PortIn) ||
                !Split && (BodyIn != PortIn || PortMm != 0 || PortRate != 0) ||
                (uint)PortMm > 16000 || (uint)PortRate > Full || (!Relative && PortRate != 0))
                throw new ArgumentException("Invalid edge settings");
            if (!ValidEnd(TopMm) || !ValidEnd(BottomMm) ||
                (Linked && TopMm != BottomMm)) throw new ArgumentException("Invalid end heights");
            if ((uint)EdgeRate > Full || (uint)CornerRate > Full ||
                (!Relative && (EdgeRate != 0 || CornerRate != 0)) || (Body == 0 && CornerRate != 0))
                throw new ArgumentException("Invalid radius percentage");
            if ((uint)EdgeMm > 16000 || (uint)CornerMm > 16000 || (Body == 0 && CornerMm != 0))
                throw new ArgumentException("Invalid body radii");
            if (Fit<FitMode.Compact || Fit>FitMode.Manual ||
                (Fit == FitMode.Manual ? ManualMm < 1250 || ManualMm > 32000 : ManualMm != 0))
                throw new ArgumentException("Invalid body diameter or fit mode");
            if (Body < 0 || Body > 2 || Count < 0 || Count > 16 || Offset < 0 || Offset >= 360 ||
                Axes < 0 || Axes > 3 || (Axes == 0 && Count == 0))
                throw new ArgumentException("Invalid layout or no active port");
            if ((uint)Mode > (uint)Pattern.Ring ||
                (Mode == Pattern.Regular && Value != 0) ||
                (Mode != Pattern.Ring && Branches != 0) ||
                (Mode == Pattern.Ring && (Value < 3 || Value > 64 || Branches < 0 || Branches > 3)) ||
                (Mode != Pattern.Regular && Mode != Pattern.Ring &&
                    (Value < 1 || Value > (Mode == Pattern.L ? 180 : 179))))
                throw new ArgumentException("Invalid layout control");
            var expected = this;
            expected.Choose(Mode);
            if (Count != expected.Count) throw new ArgumentException("Invalid layout slot count");
            if (Sizes == null || (Sizes.Length != Layout.Slots &&
                (Sizes.Length != 1+4*Layout.Slots || Sizes[0] != 'm')))
                throw new ArgumentException("Invalid sizes");
            for (int i = 0; i < Layout.Slots; ++i) Millimetres(i);
            if ((!Tubes && (UpperArm!=0 || LowerArm!=0 || SideArm!=0)) ||
                (uint)UpperArm>16000 || (uint)LowerArm>16000 || (uint)SideArm>16000)
                throw new ArgumentException("Invalid tube length");
            if ((uint)Section>2 || (!Tubes && Section!=0) || (uint)TubeRate>Full ||
                (Section!=2 && TubeRate!=0)) throw new ArgumentException("Invalid tube section");
            if (Tubes && string.IsNullOrEmpty(Station))
            {
                if (!Modern || Body!=0 || Sloped || Split || BodyIn ||
                    CornerMm!=0 || EdgeMm!=0 || EdgeRate!=0 || Fit!=FitMode.Compact)
                    throw new ArgumentException("Invalid tube body settings");
                for (int i=2;i<Count+2;i++)
                    if (Enabled(i) && Millimetres(i)!=Millimetres(2))
                        throw new ArgumentException("Use one tube diameter");
            }
            if (Angles == "regular") return;
            if (Count == 0 || Angles == null || Angles.Length != Count*3)
                throw new ArgumentException("Invalid angles");
            for (int i = 0; i < Angles.Length; i += 3)
                if (!(Angles[i] == '-' && Angles[i+1] == '-' && Angles[i+2] == '-') &&
                    Number(Angles, i, 3) >= 360) throw new ArgumentException("Invalid bearing");
        }

        public int Millimetres(int slot)
        {
            if (Sizes.Length == Layout.Slots)
            {
                int index = Number(Sizes, slot, 1);
                if (index >= Layout.Diameters.Length) throw new ArgumentException("Invalid preset");
                return Layout.Diameters[index];
            }
            int mm = Number(Sizes, 1+4*slot, 4);
            if (mm < 625 || mm > 5000) throw new ArgumentException("Invalid diameter");
            return mm;
        }

        public static bool TryDiameter(string text, out int mm)
        {
            mm = 0;
            decimal metres;
            if (string.IsNullOrEmpty(text) || !decimal.TryParse(text.Replace(',', '.'),
                NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out metres) ||
                metres < .625m || metres > 5m || metres*1000 != decimal.Truncate(metres*1000)) return false;
            mm = (int)(metres*1000);
            return true;
        }

        public bool Resize(int slot, int mm, bool all, bool sidesOnly = false)
        {
            if (mm < 625 || mm > 5000 || slot < 0 || slot >= Layout.Slots)
                throw new ArgumentOutOfRangeException();
            var codes = new char[Layout.Slots];
            var values = new System.Text.StringBuilder("m", 1+4*Layout.Slots);
            bool standard = true, grew = false;
            for (int i = 0; i < Layout.Slots; ++i)
            {
                int previous = Millimetres(i);
                bool change = all || (sidesOnly ? i >= 2 && (Tubes || Enabled(i)) : slot == i);
                int value = change ? mm : previous;
                if (value > previous && Enabled(i)) grew = true;
                int preset = Array.IndexOf(Layout.Diameters, value);
                if (preset < 0) standard = false;
                codes[i] = (char)('0'+preset);
                values.Append(value.ToString("D4", CultureInfo.InvariantCulture));
            }
            Sizes = standard ? new string(codes) : values.ToString();
            return grew;
        }
    }

    // A managed proposal only. The live part and its meshes are untouched.
    internal sealed class AnglePlan
    {
        public readonly Layout Target;
        public readonly bool NeedsConsent;
        public readonly string Message;
        public readonly int Neighbor = -1;
        public readonly double Gap = 360;

        public AnglePlan(Layout current, int slot, int? degrees)
        {
            var spec = current.Spec;
            spec.SetBearing(slot, degrees);
            double angle = spec.Bearing(slot);
            for (int i = 2; i < spec.Count+2; ++i)
            {
                if (i == slot || !spec.Enabled(i)) continue;
                double delta = Math.Abs(angle-spec.Bearing(i));
                double distance = Math.Min(delta, 360-delta);
                if (distance < Gap) { Gap = distance; Neighbor = i; }
            }
            string near = Neighbor < 0 ? "" : string.Format("{0} gap {1:0.##} deg  |  ",
                spec.Mode == Pattern.Ring ? Spec.RingLabel(Neighbor) : "Side " + (Neighbor-1), Gap);
            try { Target = new Layout(spec); }
            catch (ArgumentException ex) { Message = near + ex.Message; return; }
            NeedsConsent = Target.Radius > current.Radius + 1e-5f ||
                           Target.OuterRadius > current.OuterRadius + 1e-5f;
            Message = near + string.Format("Body {0:F2} -> {1:F2} m",
                current.OuterRadius*2, Target.OuterRadius*2);
        }
    }

    internal struct Saddle
    {
        public int A,B;
        public double X,Z,Depth,Radius,Throat,Curve;
    }

    internal struct Port
    {
        public bool Enabled;
        public float OffsetZ;
        public float X, Y, Z, Diameter, Reach, Blend, ExtraBlend;
        public int StackSize;
    }

    internal sealed class Layout
    {
        public const int Slots = 18;
        public static readonly int[] Diameters = { 625, 1250, 1875, 2500, 3750, 5000 };
        private static readonly int[] StackSizes = { 0, 1, 2, 2, 3, 4 };
        public readonly Port[] Ports = new Port[Slots];
        public readonly StationPlan Plan;
        public readonly bool Curved;
        public readonly Spec Spec;
        public readonly Corner[] OutlinePoints;
        public readonly RoundedProfile Profile;
        public readonly float Radius, HalfHeight, Factor, OuterRadius;

        public static string Id(int i) => i == 0 ? "top" : i == 1 ? "bottom" : "phSide" + (i - 2);

        // Retain the historical Auto Fit envelope so saved body dimensions stay stable.
        private static double Support(double sin, double cos) =>
            Math.Max(.40*cos + .30*sin, Math.Max(.48*cos - .09*sin, .50*cos - .12*sin));

        public readonly int MinimumMm;
        public readonly int MaximumMm, MinimumHeightMm;
        public readonly Saddle[] Saddles;
        public readonly int SaddleCount;
        public readonly double SideLimit;
        public readonly string SideConstraint;
        public readonly int MaxEdgeMm, MaxCornerMm, EdgeBudget;
        public readonly EndShape Top, Bottom;
        public readonly float UpperWall, LowerWall;
        public readonly int UpperMin, LowerMin, SideMin;
        public int ArmMinimum(int slot) => slot==0 ? UpperMin : slot==1 ? LowerMin : SideMin;
        public int ArmMaximum(int slot) => slot<2 ? 16000 :
            (int)Math.Floor(Math.Sqrt(256-HalfHeight*HalfHeight)*1000);
        private static float ResolveArm(ref Spec s,int slot,int min)
        {
            int value=s.LengthMm(slot);
            if(value!=0 && value<min) s.SetLength(slot,min);
            return Math.Max(value,min)*.001f;
        }
        public float TotalHeight => Spec.Tubes ?
            (Spec.Enabled(0) ? UpperWall : HalfHeight)+(Spec.Enabled(1) ? LowerWall : HalfHeight) :
            Top.Plane + Bottom.Plane + (Ports[0].Enabled ? Spec.TopStub*.001f : 0) +
            (Ports[1].Enabled ? Spec.BottomStub*.001f : 0);
        public int CoreMm => (int)Math.Round(Radius*2000);
        public int SpanMm => CoreMm+(Spec.ActiveSides>0 ? Spec.SideTwice : 0);
        public float DisplayDiameter => Spec.Stubs ? SpanMm*.001f : OuterRadius*2;

        // Editing either the core or the projection holds the node circle fixed.
        public Spec Dimension(int row,int mm)
        {
            var s=Spec;
            if(!s.Stubs || (uint)mm>32000) throw new ArgumentException("Check dimension in mm");
            if(row==5)
            {
                if(mm<MinimumHeightMm) throw new ArgumentException("Height min " + MinimumHeightMm + " mm");
                s.CoreHeightMm=mm;
                return s;
            }
            if(row==3 || row==4)
            {
                if(row==3 || s.LinkStubs) s.TopStub=mm;
                if(row==4 || s.LinkStubs) s.BottomStub=mm;
                return s;
            }
            if(row==0)
            {
                s.SideTwice=mm-CoreMm;
                if(s.SideTwice<2*Spec.Reserve) throw new ArgumentException("Overall min " + (CoreMm+200) + " mm");
                return s;
            }
            int core=row==1 ? mm : SpanMm-mm;
            if(s.ActiveSides>0)
            {
                s.SideTwice=SpanMm-core;
                if(s.SideTwice<2*Spec.Reserve) throw new ArgumentException("Allow 100 mm on each side");
            }
            s.Fit=FitMode.Manual;
            s.ManualMm=core;
            // Inward slope edges add to the apothem. Solve for the pre-blend width.
            if(s.BodyIn && s.Sloped)
            {
                int lo=MinimumMm,hi=Math.Min(core,MaximumMm);
                while(lo<=hi)
                {
                    s.ManualMm=(lo+hi)/2;
                    int width;
                    try { width=new Layout(s).CoreMm; }
                    catch(ArgumentException) { hi=s.ManualMm-1; continue; }
                    if(width==core) return s;
                    if(width<core) lo=s.ManualMm+1; else hi=s.ManualMm-1;
                }
                throw new ArgumentException("Core unavailable with this rounding");
            }
            return s;
        }
        public float Wall(int i) => Spec.Tubes ? (i==0 ? UpperWall : i==1 ? LowerWall : Radius) : i == 0 ? Top.Plane : i == 1 ? Bottom.Plane : Radius;

        private static int Rate(int value,int max) =>
            max == 0 ? 0 : (int)Math.Round(value*(double)Spec.Full/max);

        public Spec WithRelative(bool relative)
        {
            var s = Spec;
            if (s.Relative == relative) return s;
            s.Relative = relative;
            s.PortRate = relative ? Rate(s.PortMm,EdgeBudget) : 0;
            s.EdgeRate = relative ? Rate(s.EdgeMm,EdgeBudget) : 0;
            s.CornerRate = relative ? Rate(s.CornerMm,MaxCornerMm) : 0;
            return s;
        }

        public struct EndShape
        {
            public readonly int RiseMm;
            public readonly float Plane, Scale;
            public readonly double BodyTrim, PortTrim, Neck, Run, Lift, Sine, Cosine;
            public readonly bool Modern, Inside;
            public double Belt(double height) => height + Lift - (Inside ? 0 : BodyTrim);
            public int BodySteps => BodyTrim > 0 ? 6 : 0;
            public int PortSteps => PortTrim > 0 ? 6 : 0;
            public EndShape(Spec s, int slot, float radius, float height, float wall) : this()
            {
                int value = slot == 0 ? s.TopMm : s.BottomMm;
                double cap = Math.Min(radius*.95, s.Millimetres(slot)*.0005);
                double factor = s.Fit == FitMode.Compact ? .5 : s.Fit == FitMode.Spacious ? 1.5 : 1;
                RiseMm = value == -1 ? Math.Min(16000,Math.Max(1,(int)Math.Round((radius-cap)*1000*factor,
                    MidpointRounding.AwayFromZero))) : value;
                if (value < -1)
                {
                    double mm = (radius-cap)*1000*Math.Tan(-value*Math.PI/1800);
                    if (mm >= 16000.5) throw new ArgumentException("Slope exceeds 16 m. Reduce angle.");
                    RiseMm = Math.Max(1,(int)Math.Round(mm));
                }
                Modern = s.Modern && value != 0;
                if (Modern)
                {
                    Inside = s.BodyIn;
                    Run = radius-cap;
                    double rise = RiseMm*.001;
                    double length = Math.Sqrt(Run*Run+rise*rise);
                    Sine = rise/length;
                    Cosine = Run/length;
                    // Reserve straight slope between both quadratic tangent blends.
                    BodyTrim = Inside ? wall-radius : Math.Min(s.EdgeMm*.001,length*.40);
                    double port = (s.Split ? s.PortMm : s.EdgeMm)*.001;
                    PortTrim = Math.Min(port,length*.40);
                    if (s.PortIn) Neck = PortTrim;
                    else
                    {
                        PortTrim = Math.Min(PortTrim,Run*.29);
                        Lift = rise*PortTrim/Run;
                    }
                }
                Plane = height + RiseMm*.001f + (float)Neck;
                Scale = value == 0 ? 1f : (float)(cap/wall);
            }
        }

        // Quadratic travel gives finer control near the compact limit.
        public float SliderPosition(int mm)
        {
            if (mm <= MinimumMm) return 0;
            if (mm >= MaximumMm) return 1;
            return (float)Math.Sqrt((double)(mm-MinimumMm)/(MaximumMm-MinimumMm));
        }

        public int SliderDiameter(float position)
        {
            double t = Math.Max(0, Math.Min(1, position));
            return MinimumMm + (int)Math.Round((MaximumMm-MinimumMm)*t*t);
        }

        public Layout(Spec spec, bool portGrew = false, bool bodyChanged = false)
        {
            spec.Validate();
            int role=-1;
            if(!string.IsNullOrEmpty(spec.Station))
            {
                Plan=StationPlan.Decode(spec.Station,out role);
                var canonical=Plan.Part(role);
                if(role==StationPlan.Hub) spec.EdgeMm=canonical.EdgeMm;
                if(!spec.Equals(canonical)) throw new ArgumentException("Inconsistent station part");
                Curved=role==StationPlan.Ring || role==StationPlan.Plain;
            }
            int left = -1, right = -1;
            double radius = .625, height = .3125, area = 0;
            double axialNeck = 0, sideNeck = .001;
            for (int i = 0; i < Slots; ++i)
            {
                if (!spec.Enabled(i)) continue;
                int mm = spec.Millimetres(i);
                int preset = 0;
                for (int k = 1; k < Diameters.Length; ++k)
                    if (Math.Abs(Diameters[k]-mm) < Math.Abs(Diameters[preset]-mm)) preset = k;
                float d = mm * .001f;
                double a = spec.Bearing(i) * Math.PI / 180;
                var p = new Port {
                    Enabled = true, Diameter = d, StackSize = StackSizes[preset],
                    X = i < 2 ? 0 : (float)Math.Sin(a), Y = i == 0 ? 1 : i == 1 ? -1 : 0,
                    Z = i < 2 ? 0 : (float)Math.Cos(a)
                };
                Ports[i] = p;
                area += d * d;
                double diameter = mm/1000.0;
                if (!spec.Tubes || i>=2) radius = Math.Max(radius, (i < 2 ? .55 : .75) * diameter);
                if (i < 2)
                {
                    axialNeck = Math.Max(axialNeck,mm*(spec.Stubs ? .0005 : .0004));
                    continue;
                }
                sideNeck = Math.Max(sideNeck,mm*.0004);
                height = Math.Max(height, .55 * d);
                for (int j = 2; j < i; ++j)
                {
                    if (!Ports[j].Enabled) continue;
                    double half = Math.Abs(spec.Bearing(i) - spec.Bearing(j)) * Math.PI / 360;
                    double gap = Math.Sin(half);
                    if (gap < 1e-8) throw new ArgumentException("Duplicate side angle");
                    double other = Ports[j].Diameter;
                    double need = ((diameter+Math.Round(other,3))*Support(gap, Math.Abs(Math.Cos(half))) + spec.Clearance)/(2*gap);
                    // Straight extensions occupy the full diameter at the wall.
                    // Dense layouts must leave room for both roots, even at zero blend.
                    if(spec.Stubs) need=Math.Max(need,((diameter+Math.Round(other,3))*.25+.005)/(.99*gap));
                    if (need > radius) { radius = need; left = j; right = i; }
                }
            }
            if(Curved || role==StationPlan.Spoke)
            {
                Spec=spec;
                OutlinePoints=new Corner[0];
                if(Curved)
                {
                    // Local +Z points toward the station centre. Rim normals
                    // are tangents, not vectors from this part's origin.
                    double a=Plan.HalfAngle, R=Plan.Diameter*.0005;
                    Radius=OuterRadius=(float)((R+Plan.Width*.0005)*Math.Sin(a));
                    HalfHeight=Plan.Height*.0005f;
                    for(int i=2;i<=3;i++)
                    {
                        Ports[i].Reach=(float)(R*Math.Tan(a)-Plan.Setback*.001);
                        Ports[i].OffsetZ=(float)(R*(1-1/Math.Cos(a)));
                    }
                    if(Ports[4].Enabled) Ports[4].Reach=(Plan.Width*.5f+Plan.Stub)*.001f;
                    Factor=(float)(R*a*(Plan.Width+Plan.Height)*.001);
                }
                else
                {
                    Radius=OuterRadius=(float)(Plan.Length*.0005);
                    HalfHeight=Plan.Port*.0005f;
                    Ports[2].Reach=Ports[3].Reach=Radius;
                    Factor=Radius*HalfHeight*.5f;
                }
                return;
            }
            if (spec.Tubes)
            {
                // A section reaches its neighbour at r*cot(gap/2). Leave
                // straight pipe beyond the most distant seam for the attachment.
                double r=spec.Millimetres(2)*.0005;
                if (spec.Axes!=0) radius=Math.Max(radius,1.55*r);
                var axes=new Corner[spec.Count+2];
                for(int i=0;i<spec.Count+2;i++)
                {
                    if(!spec.Enabled(i)) continue;
                    axes[i]=i<2 ? new Corner(0,i==0 ? 1 : -1) : new Corner(Ports[i].X,Ports[i].Z);
                    if (i<2) continue;
                    for(int j=2;j<i;j++)
                    {
                        if(!spec.Enabled(j)) continue;
                        double half=Math.Abs(spec.Bearing(j)-spec.Bearing(i))*Math.PI/360;
                        radius=Math.Max(radius,r*Math.Abs(Math.Cos(half))/Math.Sin(half)+.55*r);
                    }
                }
                HalfHeight=(float)r;
                SideMin=(int)Math.Ceiling(radius*1000-1e-6);
                UpperMin=(int)Math.Ceiling(1.55*Math.Max(r,spec.Millimetres(0)*.0005)*1000-1e-6);
                LowerMin=(int)Math.Ceiling(1.55*Math.Max(r,spec.Millimetres(1)*.0005)*1000-1e-6);
                if(SideMin>ArmMaximum(2)) throw new ArgumentException("Tube span exceeds 32 m");
                if(spec.SideArm>ArmMaximum(2)) spec.SideArm=ArmMaximum(2);
                Radius=ResolveArm(ref spec,2,SideMin);
                UpperWall=ResolveArm(ref spec,0,UpperMin);
                LowerWall=ResolveArm(ref spec,1,LowerMin);
                Spec=spec;
                OutlinePoints=axes;
                OuterRadius=spec.ActiveSides==0 ? HalfHeight : (float)Math.Sqrt(Radius*Radius+r*r);
                double material=0;
                for(int i=0;i<axes.Length;i++)
                {
                    if (!Ports[i].Enabled) continue;
                    Ports[i].Reach=Wall(i);
                    material+=Wall(i)*.5*Ports[i].Diameter;
                    if(i<2) OuterRadius=Math.Max(OuterRadius,Ports[i].Diameter*.5f);
                }
                Factor=(float)((material+.15*area)/4);
                return;
            }
            if(spec.Stubs) radius=Math.Ceiling(radius*2000-1e-8)/2000;
            if (radius > 16) throw new ArgumentException("Auto Fit exceeds 32 m body");
            MinimumMm = (int)Math.Ceiling(radius*2000 - 1e-8);
            if (spec.Fit == FitMode.Manual)
            {
                // On an editor layout change, use spare projection before growing 2R.
                if (portGrew && spec.ManualMm < MinimumMm)
                {
                    if(spec.Stubs && spec.ActiveSides>0)
                        spec.SideTwice=Math.Max(2*Spec.Reserve,spec.SideTwice-(MinimumMm-spec.ManualMm));
                    spec.ManualMm=MinimumMm;
                }
                if (spec.ManualMm < MinimumMm)
                {
                    string reason = left < 0 ? "Body" : "Sides " + (left-1) + "/" + (right-1);
                    throw new ArgumentException(reason + " need at least " + MinimumMm + " mm");
                }
                radius = spec.ManualMm / 2000.0;
            }
            Radius = (float)radius;
            OuterRadius = Radius;
            MaximumMm = 32000;
            if (spec.Body != 0)
            {
                OutlinePoints = Outline.Build(spec);
                double extent = 1;
                foreach (var v in OutlinePoints)
                    extent = Math.Max(extent, Math.Sqrt(v.X*v.X+v.Z*v.Z));
                OuterRadius = Math.Max(OuterRadius, (float)(radius*extent));
                MaximumMm = (int)Math.Floor(32000 / extent + 1e-8);
                if (OuterRadius > 16) throw new ArgumentException("Corners exceed 32 m envelope");
            }
            int combined = RoundedProfile.CombinedLimit(OutlinePoints,radius);
            EdgeBudget = Math.Min(combined,(int)Math.Floor((radius-axialNeck)*1000+1e-7));
            // Stop the slider where the shortest active slope runs out of room.
            // Use the unextended apothem to avoid feedback from an inward edge.
            if (spec.Modern && spec.Sloped)
            {
                for (int i=0;i<2;++i)
                {
                    if ((i==0 ? spec.TopMm : spec.BottomMm)==0) continue;
                    var end = new EndShape(spec,i,Radius,0,Radius);
                    double length = end.Run/end.Cosine;
                    double available = spec.BodyIn ? .4*end.Run : .4*length;
                    if (!spec.PortIn) available = Math.Min(available,.29*end.Run);
                    EdgeBudget = Math.Min(EdgeBudget,(int)Math.Floor(available*1000+1e-6));
                }
            }
            if (spec.Relative) spec.EdgeMm = (int)Math.Round(EdgeBudget*(double)spec.EdgeRate/Spec.Full);
            MaxCornerMm = spec.Body == 0 ? 0 : Math.Max(0,combined-spec.EdgeMm);
            if (spec.Relative) spec.CornerMm = (int)Math.Round(MaxCornerMm*(double)spec.CornerRate/Spec.Full);
            // Only a user-initiated shape change may trim the draft corner.
            // Keep Edge fixed. Restore and direct radius edits remain strict.
            if (bodyChanged && spec.CornerMm > MaxCornerMm)
                spec.CornerMm = MaxCornerMm;
            MaxEdgeMm = Math.Max(0,Math.Min(combined-spec.CornerMm,EdgeBudget));
            if (spec.EdgeMm+spec.CornerMm > combined)
                throw new ArgumentException("Reduce radii for short polygon edges or body width");
            if (spec.EdgeMm > MaxEdgeMm)
                throw new ArgumentException("Edge max " + MaxEdgeMm + " mm");
            if (spec.Split && spec.Relative)
                spec.PortMm = (int)Math.Round(EdgeBudget*(double)spec.PortRate/Spec.Full);
            if (spec.PortMm > EdgeBudget) throw new ArgumentException("Port edge max " + EdgeBudget + " mm");
            float baseRadius = Radius;
            if (spec.BodyIn && spec.Sloped)
            {
                double extra = spec.EdgeMm*.001;
                OuterRadius *= (float)((radius+extra)/radius);
                radius += extra;
                Radius = (float)radius;
                if (OuterRadius > 16) throw new ArgumentException("Inside edge exceeds 32 m envelope");
            }
            Spec = spec;
            // A joint may use only the space behind the straight EVA reserve.
            // Leave room between adjacent fillets and keep side roots off the rim.
            SideLimit=double.PositiveInfinity;
            for(int i=0;i<Slots;i++)
            {
                if(!Ports[i].Enabled) continue;
                double r=Ports[i].Diameter*.5;
                double free=(i==0 ? spec.TopStub : i==1 ? spec.BottomStub : spec.SideTwice*.5)-Spec.Reserve;
                double limit=Math.Min(r*.5,free*.001);
                if(i<2)
                {
                    // A sloped end already has its own tangent port blend.
                    if((i==0 ? spec.TopMm : spec.BottomMm)!=0) continue;
                    limit=Math.Min(limit,.99*radius-spec.EdgeMm*.001-r);
                }
                else
                {
                    double coreLimit=.90*radius-r;
                    for(int j=2;j<Slots;j++)
                    {
                        if(i==j || !Ports[j].Enabled) continue;
                        double gap=(spec.Bearing(i)-spec.Bearing(j))*Math.PI/360;
                        coreLimit=Math.Min(coreLimit,.99*radius*Math.Abs(Math.Sin(gap))-(r+Ports[j].Diameter*.5)*.5);
                    }
                    if(Math.Min(limit,coreLimit)<SideLimit)
                    {
                        SideLimit=Math.Max(0,Math.Min(limit,coreLimit));
                        SideConstraint=coreLimit<=limit ? "Core" : free*.001<=r*.5 ? "Side" : "port diameter";
                    }
                    limit=Math.Min(limit,coreLimit);
                }
                double blend=limit*spec.JointRate/Spec.Full;
                if(blend<.0001) continue;
                Ports[i].Blend=(float)blend;
                if(i>=2)
                {
                    // Grow only vertically. At the flanks the uniform fillet
                    // still fits between adjacent arms, even on a dense hub.
                    double vertical=blend;
                    if(spec.Blended && spec.Body==0 && spec.Stubs)
                        vertical=Math.Max(blend,Math.Min(r*.5,free*.001)*spec.JointRate/Spec.Full);
                    Ports[i].ExtraBlend=(float)(vertical-blend);
                    sideNeck=Math.Max(sideNeck,(r+vertical)/.94);
                }
            }
            height = Math.Max(height,sideNeck+spec.EdgeMm*.001);
            MinimumHeightMm=(int)Math.Ceiling(height*2000-1e-6);
            if(spec.CoreHeightMm>0)
            {
                spec.CoreHeightMm=Math.Max(spec.CoreHeightMm,MinimumHeightMm);
                if(spec.CoreHeightMm>32000) throw new ArgumentException("Core height exceeds 32 m");
                height=spec.CoreHeightMm*.0005;
                Spec=spec;
            }
            HalfHeight = (float)height;
            if(spec.Blended && spec.Body==0 && spec.Stubs && spec.JointRate>0 && spec.ActiveSides>=2 &&
                spec.SideTwice>2*Spec.Reserve)
            {
                Saddles=new Saddle[spec.ActiveSides];
                for(int i=2;i<Slots;i++)
                {
                    if(!Ports[i].Enabled) continue;
                    int next=-1;
                    double gap=360;
                    for(int j=2;j<Slots;j++)
                    {
                        if(i==j || !Ports[j].Enabled) continue;
                        double angle=(spec.Bearing(j)-spec.Bearing(i)+360)%360;
                        if(angle<gap) { next=j; gap=angle; }
                    }
                    if(next<0 || gap>75 || Ports[i].Diameter!=Ports[next].Diameter) continue;
                    double half=gap*Math.PI/360, r=Ports[i].Diameter*.5;
                    double sin=Math.Sin(half), cos=Math.Cos(half);
                    // Only span close roots. Bound the depth by both straight reserves.
                    if(radius*sin>1.16*r) continue;
                    double seam=r*cos/sin;
                    double maxDepth=Math.Min(radius+spec.SideTwice*.0005-Spec.Reserve*.001,seam+r);
                    double depth=seam+(maxDepth-seam)*spec.JointRate/Spec.Full;
                    double width=depth*sin-r*cos;
                    // The tangent parabola doubles the old quartic drop.
                    // Spend only available clearance so tight pairs stay visible.
                    double drop=width*cos/(4*sin);
                    double oldMid=depth*cos+r*sin-drop;
                    if(width<.001 || oldMid<radius+.001) continue;
                    double curve=Math.Min(1,(oldMid-radius-.001)/drop);
                    double mid=spec.Bearing(i)*Math.PI/180+half;
                    Saddles[SaddleCount++]=new Saddle { A=i,B=next, X=Math.Sin(mid),Z=Math.Cos(mid),
                        Throat=oldMid-curve*drop,Curve=curve,Depth=depth,Radius=r };
                }
            }
            Top = new EndShape(spec,0,baseRadius,HalfHeight,Radius);
            Bottom = new EndShape(spec,1,baseRadius,HalfHeight,Radius);
            if (spec.Sloped || spec.EdgeMm != 0 || spec.CornerMm != 0 || spec.JointRate!=0)
            {
                if (OutlinePoints == null) OutlinePoints = RoundedProfile.Circle();
                Profile = new RoundedProfile(this);
            }
            for (int i = 0; i < Slots; ++i)
                if (Ports[i].Enabled)
                {
                    float extra=i==0 ? spec.TopStub*.001f : i==1 ? spec.BottomStub*.001f : spec.SideTwice*.0005f;
                    Ports[i].Reach = Wall(i)+extra;
                    area+=Ports[i].Diameter*extra;
                }
            if(spec.Stubs && SpanMm>32000) throw new ArgumentException("Overall diameter exceeds 32 m");
            Factor = (float)((radius * radius + 2 * radius * height + radius*.0005*((Top.RiseMm+Top.Neck*1000)*(1+Top.Scale)+(Bottom.RiseMm+Bottom.Neck*1000)*(1+Bottom.Scale)) + .15 * area) / 4);
        }

        public bool KeepsConnection(Layout next, int i)
        {
            Port a = Ports[i], b = next.Ports[i];
            return a.Enabled && b.Enabled && Math.Abs(a.X-b.X) < 1e-6f &&
                Math.Abs(a.Z-b.Z) < 1e-6f && a.Y == b.Y;
        }
    }
}
