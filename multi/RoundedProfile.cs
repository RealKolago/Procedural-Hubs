using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // Dimensionless mesh coordinates. Inset each wall along its own normal,
    // including small bevel faces which are not tangent to the incircle.
    internal sealed class RoundedProfile
    {
        private struct Sample
        {
            public double X, Z, DX, DZ, NX, NZ;
        }

        private struct Row
        {
            public double Y, Inset, Horizontal, Vertical;
        }

        private readonly Sample[] path;
        private readonly Row[] rows;
        private readonly bool smooth;
        public int Count => path.Length;
        public int Bands => rows.Length-1;
        public readonly int Steps;

        public static Corner[] Circle()
        {
            var points = new Corner[32];
            for (int i=0; i<points.Length; ++i)
                points[i] = new Corner(Math.Sin(i*Math.PI/16),Math.Cos(i*Math.PI/16));
            return points;
        }

        private static double Length(double x, double z) => Math.Sqrt(x*x+z*z);
        private static Corner Normal(Corner a, Corner b)
        {
            double x = a.Z-b.Z, z = b.X-a.X;
            double d = Length(x,z);
            return new Corner(x/d,z/d);
        }

        // On each straight face both ends consume (edge + corner) * tan(turn/2).
        // Keep 0.2 percent of the face to avoid zero-area triangles at the stop.
        private static double Trim(Corner a, Corner b, Corner c)
        {
            var u = Normal(a,b);
            var v = Normal(b,c);
            return Math.Abs(u.Z*v.X-u.X*v.Z)/(1+u.X*v.X+u.Z*v.Z);
        }

        public static int CombinedLimit(Corner[] points, double radius)
        {
            double limit = radius;
            if (points != null)
            {
                int n = points.Length;
                double left = Trim(points[n-1],points[0],points[1]);
                for (int i=0; i<n; ++i)
                {
                    var a = points[i];
                    var b = points[(i+1)%n];
                    double right = Trim(a,b,points[(i+2)%n]);
                    if (left+right > 0)
                        limit = Math.Min(limit,radius*Length(b.X-a.X,b.Z-a.Z)/(left+right));
                    left = right;
                }
            }
            return (int)Math.Floor(limit*998 + 1e-7);
        }

        public RoundedProfile(Layout layout)
        {
            var s = layout.Spec;
            var points = layout.OutlinePoints;
            double radius = layout.Radius, height = layout.HalfHeight;
            double edge = s.EdgeMm*.001, corner = s.CornerMm*.001;
            smooth = s.Body == 0 || corner > 0;
            var samples = new List<Sample>(points.Length);
            for (int i=0; i<points.Length; ++i)
            {
                var a = points[(i+points.Length-1)%points.Length];
                var b = points[i];
                var c = points[(i+1)%points.Length];
                if (s.Body == 0)
                {
                    samples.Add(new Sample { X=b.X, Z=b.Z, DX=b.X, DZ=b.Z, NX=b.X, NZ=b.Z });
                    continue;
                }
                var u = Normal(a,b);
                var v = Normal(b,c);
                double dot = Math.Min(1,u.X*v.X+u.Z*v.Z);
                double dx = (u.X+v.X)/(1+dot), dz = (u.Z+v.Z)/(1+dot);
                double angle = Math.Acos(dot);
                int steps = corner == 0 ? 0 : Math.Max(2,(int)Math.Ceiling(angle*(s.CornerMm > 250 ? 5 : 3)));
                for (int k=0; k<=steps; ++k)
                {
                    double t = steps == 0 ? 0 : angle*k/steps;
                    double x = u.X*Math.Cos(t)+u.Z*Math.Sin(t);
                    double z = u.Z*Math.Cos(t)-u.X*Math.Sin(t);
                    samples.Add(new Sample { X=b.X+(x-dx)*corner/radius, Z=b.Z+(z-dz)*corner/radius,
                        DX=dx, DZ=dz, NX=x, NZ=z });
                }
            }
            path = samples.ToArray();
            Steps = edge == 0 ? 0 : s.EdgeMm <= 25 ? 3 : s.EdgeMm <= 250 ? 5 : 8;
            rows = new Row[8+2*Steps];
            for (int j=0; j<4; ++j)
            {
                double y = (1-edge/height)*(j==0 ? 1 : j==1 ? .93 : j==2 ? .84 : .81);
                rows[Steps+j] = new Row { Y=-y, Horizontal=1 };
                rows[Bands-Steps-j] = new Row { Y=y, Horizontal=1 };
            }
            for (int j=0; j<Steps; ++j)
            {
                double t = j*Math.PI/(2*Steps);
                double inset = edge*(1-Math.Sin(t))/radius;
                double y = 1-edge*(1-Math.Cos(t))/height;
                // Compensate for Unity's inverse-transpose transform of normals.
                double h = radius*Math.Sin(t), v = height*Math.Cos(t);
                rows[j] = new Row { Y=-y, Inset=inset, Horizontal=h, Vertical=-v };
                rows[Bands-j] = new Row { Y=y, Inset=inset, Horizontal=h, Vertical=v };
            }
        }

        public int Color(int band)
        {
            int k = Math.Min(band,Bands-1-band)-Steps;
            return k < 0 ? 0 : k==0 ? 3 : k==1 ? 1 : k==2 ? 2 : 0;
        }

        public Vector3 Point(int i,int j)
        {
            var p = path[i];
            var r = rows[j];
            return new Vector3((float)(p.X-p.DX*r.Inset),(float)r.Y,(float)(p.Z-p.DZ*r.Inset));
        }

        public Vector3 SurfaceNormal(int i,int j,int face)
        {
            var p = path[i];
            var r = rows[j];
            double x=p.NX,z=p.NZ;
            if (!smooth)
            {
                var a=path[face];
                var b=path[(face+1)%Count];
                x=a.Z-b.Z; z=b.X-a.X;
                double d=Length(x,z);
                x/=d; z/=d;
            }
            double len=Length(r.Horizontal,r.Vertical);
            return new Vector3((float)(x*r.Horizontal/len),(float)(r.Vertical/len),(float)(z*r.Horizontal/len));
        }
    }
}
