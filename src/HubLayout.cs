using System;

namespace ProceduralHubs
{
    // Geometry is in metres. The KSP stack size is a separate, discrete property.
    internal struct HubLayout
    {
        public readonly int Millimetres, Angle, StackSize;
        public readonly float Scale, Reach;
        public readonly int SideX, SideZ;

        public HubLayout(int millimetres, int angle)
        {
            switch (millimetres)
            {
                case 625: StackSize = 0; break;
                case 1250: StackSize = 1; break;
                case 2500: StackSize = 2; break;
                default: throw new ArgumentOutOfRangeException(nameof(millimetres));
            }

            if (angle < 0 || angle >= 360 || angle % 90 != 0)
                throw new ArgumentOutOfRangeException(nameof(angle));

            Millimetres = millimetres;
            Angle = angle;
            Scale = millimetres / 1250f;
            Reach = Scale * 0.875f;
            SideX = angle == 90 ? 1 : angle == 270 ? -1 : 0;
            SideZ = angle == 0 ? 1 : angle == 180 ? -1 : 0;
        }

        // Per axis, keep the parent face stationary and move each child with its face.
        public static float Offset(float reachDelta, float parentNormal, float childNormal)
            => reachDelta * (childNormal - parentNormal);

        public int NextDiameter => Millimetres == 2500 ? 625 : Millimetres * 2;
        public int NextAngle => (Angle + 90) % 360;
        public float MassFactor => Scale * Scale;
    }
}
