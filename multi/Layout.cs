using System;
using System.Globalization;

namespace ProceduralHubs.Multi
{
    // Slot 0/1 is top/bottom. Slot 2+i always means phSide{i}, never a list index in KSP.
    internal struct Spec
    {
        public int Count, Offset, Axes, Body;
        public string Sizes, Angles;

        public bool Enabled(int slot) => slot < 2 ? (Axes & (1 << slot)) != 0 : slot < Count + 2;

        public double Bearing(int slot)
        {
            if (slot < 2) return 0;
            int side = slot - 2;
            double degrees = Angles == "regular" || Angles[side*3] == '-' ?
                side * 360.0 / Count : Number(Angles, side*3, 3);
            return (degrees + Offset) % 360;
        }

        public void SetCount(int count)
        {
            Count = count;
            Angles = "regular";
        }

        public static Spec Default => new Spec {
            Count = 4, Axes = 3, Sizes = new string('1', Layout.Slots), Angles = "regular"
        };

        public int Schema => Body != 0 ? 3 : Sizes.Length == Layout.Slots && !Angles.Contains("---") ? 1 : 2;

        public Layout Restore(int schema)
        {
            var layout = new Layout(this);
            if (Body != 0 ? schema != 3 : schema != 2 && (schema != 1 || Schema != 1))
                throw new ArgumentException("Unsupported schema");
            return layout;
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
            if (Body < 0 || Body > 2 || Count < 0 || Count > 16 || Offset < 0 || Offset >= 360 ||
                Axes < 0 || Axes > 3 || (Axes == 0 && Count == 0))
                throw new ArgumentException("Invalid layout or no active port");
            if (Sizes == null || (Sizes.Length != Layout.Slots &&
                (Sizes.Length != 1+4*Layout.Slots || Sizes[0] != 'm')))
                throw new ArgumentException("Invalid sizes");
            for (int i = 0; i < Layout.Slots; ++i) Millimetres(i);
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

        public void Resize(int slot, int mm, bool all)
        {
            if (mm < 625 || mm > 5000 || slot < 0 || slot >= Layout.Slots)
                throw new ArgumentOutOfRangeException();
            var codes = new char[Layout.Slots];
            var values = new System.Text.StringBuilder("m", 1+4*Layout.Slots);
            bool standard = true;
            for (int i = 0; i < Layout.Slots; ++i)
            {
                int value = all || i == slot ? mm : Millimetres(i);
                int preset = Array.IndexOf(Layout.Diameters, value);
                if (preset < 0) standard = false;
                codes[i] = (char)('0'+preset);
                values.Append(value.ToString("D4", CultureInfo.InvariantCulture));
            }
            Sizes = standard ? new string(codes) : values.ToString();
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
                if (i == slot) continue;
                double delta = Math.Abs(angle-spec.Bearing(i));
                double distance = Math.Min(delta, 360-delta);
                if (distance < Gap) { Gap = distance; Neighbor = i; }
            }
            string near = Neighbor < 0 ? "" : string.Format("Side {0} gap {1:0.##} deg  |  ", Neighbor-1, Gap);
            try { Target = new Layout(spec); }
            catch (ArgumentException ex) { Message = near + ex.Message; return; }
            NeedsConsent = Target.Radius > current.Radius + 1e-5f ||
                           Target.OuterRadius > current.OuterRadius + 1e-5f;
            Message = near + string.Format("Body {0:F2} -> {1:F2} m",
                current.OuterRadius*2, Target.OuterRadius*2);
        }
    }

    internal struct Port
    {
        public bool Enabled;
        public float X, Y, Z, Diameter, Reach;
        public int StackSize;
    }

    internal sealed class Layout
    {
        public const int Slots = 18;
        public static readonly int[] Diameters = { 625, 1250, 1875, 2500, 3750, 5000 };
        private static readonly int[] StackSizes = { 0, 1, 2, 2, 3, 4 };
        public readonly Port[] Ports = new Port[Slots];
        public readonly Spec Spec;
        public readonly Corner[] OutlinePoints;
        public readonly float Radius, HalfHeight, Factor, OuterRadius;

        public static string Id(int i) => i == 0 ? "top" : i == 1 ? "bottom" : "phSide" + (i - 2);

        public Layout(Spec spec)
        {
            spec.Validate();
            Spec = spec;
            double radius = .625, height = .3125, area = 0;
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
                radius = Math.Max(radius, (i < 2 ? .55 : .75) * d);
                if (i < 2) continue;
                height = Math.Max(height, .55 * d);
                // Bound each radial neck by a tube starting 0.30 diameters inside the shell.
                // Project the two tubes onto their separating axis, including wraparound.
                for (int j = 2; j < i; ++j)
                {
                    double half = Math.Abs(spec.Bearing(i) - spec.Bearing(j)) * Math.PI / 360;
                    double gap = Math.Sin(half);
                    if (gap < 1e-8) throw new ArgumentException("Duplicate side angle");
                    double other = Ports[j].Diameter;
                    double need = .30 * Math.Max(d, other) + (.5 * (d + other) + .04) / (2 * gap);
                    radius = Math.Max(radius, need);
                }
            }
            if (radius > 16) throw new ArgumentException("Auto Fit exceeds 32 m body");
            Radius = (float)radius;
            OuterRadius = Radius;
            if (spec.Body != 0)
            {
                OutlinePoints = Outline.Build(spec);
                foreach (var v in OutlinePoints)
                    OuterRadius = Math.Max(OuterRadius, (float)(radius*Math.Sqrt(v.X*v.X+v.Z*v.Z)));
                if (OuterRadius > 16) throw new ArgumentException("Corners exceed 32 m envelope");
            }
            HalfHeight = (float)height;
            for (int i = 0; i < Slots; ++i)
                if (Ports[i].Enabled)
                    Ports[i].Reach = (i < 2 ? HalfHeight : Radius) + .20f * Ports[i].Diameter;
            Factor = (float)((radius * radius + 2 * radius * height + .15 * area) / 4);
        }

        public bool KeepsConnection(Layout next, int i)
        {
            Port a = Ports[i], b = next.Ports[i];
            return a.Enabled && b.Enabled && Math.Abs(a.X-b.X) < 1e-6f &&
                Math.Abs(a.Z-b.Z) < 1e-6f && a.Y == b.Y;
        }
    }
}
