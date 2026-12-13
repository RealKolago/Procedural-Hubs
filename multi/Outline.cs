using System;
using System.Collections.Generic;

namespace ProceduralHubs.Multi
{
    internal struct Corner
    {
        public readonly double X, Z;
        public Corner(double x, double z) { X = x; Z = z; }
    }

    // Ordered around +Y, starting from the first gap after +Z. One unit of
    // apothem keeps the existing collar centres exactly on their mating walls.
    internal static class Outline
    {
        public static Corner[] Build(Spec s)
        {
            var normals = new List<double>(20);
            for (int i = 0; i < s.Count; ++i) if (s.Enabled(i+2)) normals.Add(s.Bearing(i+2));
            if (normals.Count == 0) normals.Add(s.Offset);
            normals.Sort();
            var points = new List<Corner>(40);
            for (int i = 0; i < normals.Count; ++i)
            {
                double a = normals[i];
                double b = i+1 == normals.Count ? normals[0]+360 : normals[i+1];
                // Split sparse gaps, including the wrap, without inventing ports.
                int steps = b-a <= 120.000001 ? 1 : (int)Math.Ceiling((b-a)/90);
                double gap = (b-a)/steps;
                for (int j = 0; j < steps; ++j)
                {
                    double start = (a+j*gap)*Math.PI/180;
                    double delta = gap*Math.PI/180;
                    double t = Math.Tan(delta/2);
                    if (s.Body == 1) points.Add(Edge(start, t));
                    else
                    {
                        points.Add(Edge(start, .80*t));
                        points.Add(Edge(start+delta, -.80*t));
                    }
                }
            }
            return points.ToArray();
        }

        private static Corner Edge(double angle, double tangent) =>
            new Corner(Math.Sin(angle)+tangent*Math.Cos(angle),
                       Math.Cos(angle)-tangent*Math.Sin(angle));
    }
}
