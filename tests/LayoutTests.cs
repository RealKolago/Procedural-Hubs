using System;
using ProceduralHubs;

internal static class LayoutTests
{
    static void Check(bool ok)
    {
        if (!ok) throw new Exception("Layout assertion failed");
    }

    static void Reject(int diameter, int angle)
    {
        try { new HubLayout(diameter, angle); }
        catch (ArgumentOutOfRangeException) { return; }
        throw new Exception("Accepted invalid input");
    }

    public static void Main()
    {
        int[] x = { 0, 1, 0, -1 }, z = { 1, 0, -1, 0 };
        int[] sizes = { 625, 1250, 2500 };
        for (int i = 0; i < sizes.Length; ++i)
        for (int j = 0; j < 4; ++j)
        {
            var h = new HubLayout(sizes[i], 90 * j);
            Check(h.SideX == x[j] && h.SideZ == z[j]);
            Check(h.Reach == .875f * sizes[i] / 1250f && h.StackSize == i);
            Check(h.NextDiameter == sizes[(i+1)%3] && h.NextAngle == (j+1)%4 * 90);
            float next = new HubLayout(h.NextDiameter, h.Angle).Reach;
            foreach (int anchor in new[] { -1, 0, 1 })
            foreach (int child in new[] { -1, 0, 1 })
            {
                float move = HubLayout.Offset(next - h.Reach, anchor, child);
                Check(h.Reach * (child - anchor) + move == next * (child - anchor));
                Check(move + HubLayout.Offset(h.Reach - next, anchor, child) == 0);
            }
            Check(h.MassFactor == new[] { .25f, 1f, 4f }[i]);
        }
        Reject(0, 0);
        Reject(-625, 0);
        Reject(1251, 0);
        Reject(1250, -90);
        Reject(1250, 360);
        Reject(1250, 45);
        Console.WriteLine("PASS: 12 layouts, 108 axis offsets and 6 invalid inputs");
    }
}
