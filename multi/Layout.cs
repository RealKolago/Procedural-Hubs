using System;

namespace ProceduralHubs.Multi
{
    // Slot 0/1 is top/bottom. Slot 2+i always means phSide{i}, never a list index in KSP.
    internal struct Spec
    {
        public int Count, Offset, Axes;
        public string Sizes, Angles;

        public bool Enabled(int slot) => slot < 2 ? (Axes & (1 << slot)) != 0 : slot < Count + 2;

        public double Bearing(int slot)
        {
            if (slot < 2) return 0;
            int side = slot - 2;
            double degrees = Angles == "regular" ? side * 360.0 / Count :
                int.Parse(Angles.Substring(side * 3, 3), System.Globalization.CultureInfo.InvariantCulture);
            return (degrees + Offset) % 360;
        }

        public void SetCount(int count)
        {
            Count = count;
            Angles = "regular";
        }

        public void TurnOne(int slot, int degrees)
        {
            if (slot < 2 || !Enabled(slot)) throw new ArgumentOutOfRangeException(nameof(slot));
            // Convert an evenly spaced layout to explicit whole-degree bearings once.
            var result = new System.Text.StringBuilder(Count * 3);
            for (int i = 2; i < Count + 2; ++i)
            {
                int angle = ((int)Math.Round(Bearing(i)) + 720 - Offset + (i == slot ? degrees : 0)) % 360;
                result.Append(angle.ToString("D3", System.Globalization.CultureInfo.InvariantCulture));
            }
            Angles = result.ToString();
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
        public readonly float Radius, HalfHeight, Factor;

        public static string Id(int i) => i == 0 ? "top" : i == 1 ? "bottom" : "phSide" + (i - 2);

        private static bool Digits(string text, int length, char max)
        {
            if (text == null || text.Length != length) return false;
            foreach (char c in text) if (c < '0' || c > max) return false;
            return true;
        }

        public Layout(Spec spec)
        {
            if (spec.Count < 0 || spec.Count > 16 || spec.Offset < 0 || spec.Offset >= 360 ||
                spec.Axes < 0 || spec.Axes > 3 || (spec.Axes == 0 && spec.Count == 0) ||
                !Digits(spec.Sizes, Slots, (char)('0' + Diameters.Length - 1)) ||
                (spec.Angles != "regular" && !Digits(spec.Angles, spec.Count * 3, '9')))
                throw new ArgumentException("Invalid layout or no active port");
            Spec = spec;
            double radius = .625, height = .3125, area = 0;
            for (int i = 0; i < Slots; ++i)
            {
                if (!spec.Enabled(i)) continue;
                if (i >= 2 && spec.Angles != "regular" &&
                    int.Parse(spec.Angles.Substring((i - 2) * 3, 3)) >= 360)
                    throw new ArgumentException("Invalid bearing");
                int preset = spec.Sizes[i] - '0';
                float d = Diameters[preset] * .001f;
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
