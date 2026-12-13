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
            public bool Taper;
        }

        private readonly Sample[] path;
        private readonly Row[] rows;
        private readonly bool smooth, lowerInside, upperInside;
        public int Count => path.Length;
        public int Bands => rows.Length-1;
        public readonly int Steps, Low, High;
        public float Level(int j) => (float)rows[j].Y;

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
            lowerInside=layout.Bottom.Inside && layout.Bottom.BodyTrim>0;
            upperInside=layout.Top.Inside && layout.Top.BodyTrim>0;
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
            Low = BandsFor(layout.Bottom);
            High = Low+7;
            rows = new Row[High+1+BandsFor(layout.Top)];
            for (int j=0; j<4; ++j)
            {
                double y = (j==0 ? 1 : j==1 ? .93 : j==2 ? .84 : .81);
                if(s.JointRate>0) y=1-(1-y)*.25;
                rows[Low+j] = new Row { Y=-y*(layout.Bottom.Modern ? layout.Bottom.Belt(height) : height-edge)/height, Horizontal=1 };
                rows[High-j] = new Row { Y=y*(layout.Top.Modern ? layout.Top.Belt(height) : height-edge)/height, Horizontal=1 };
            }
            End(layout.Bottom,-1,Low,radius,height,edge);
            End(layout.Top,1,High,radius,height,edge);
        }

        private int BandsFor(Layout.EndShape e) => e.Modern ? e.BodySteps+1+e.PortSteps :
            Steps+(e.RiseMm > 0 ? 1 : 0);

        // Travel up the profile in a radial section. Derivatives supply the
        // normal in normalized mesh space before the core transform scales it.
        private void Blended(Layout.EndShape e,int sign,int start,double radius,double height)
        {
            double b=e.BodyTrim, p=e.PortTrim, c=e.Cosine, s=e.Sine;
            double level=height+e.Lift, plane=height+e.RiseMm*.001;
            double origin=e.Inside ? b : 0;
            int index=start;
            for (int j=1;j<=e.BodySteps;++j)
            {
                double t=(double)j/e.BodySteps, u=1-t;
                index+=sign;
                rows[index]=new Row {
                    Inset=(origin+b*(t*t*c-(e.Inside ? u*u : 0)))/radius,
                    Y=sign*(level+b*(t*t*s-(e.Inside ? 0 : u*u)))/height,
                    Horizontal=radius*(t*s+(e.Inside ? 0 : u)),
                    Vertical=sign*height*(t*c+(e.Inside ? u : 0)), Taper=true };
            }
            double tip=origin+e.Run-(e.Neck>0 ? 0 : p);
            for (int j=0;j<=e.PortSteps;++j)
            {
                double t=e.PortSteps==0 ? 0 : (double)j/e.PortSteps, u=1-t;
                index+=sign;
                rows[index]=new Row {
                    Inset=(tip+p*((e.Neck>0 ? 0 : t*t)-u*u*c))/radius,
                    Y=sign*(plane+e.Neck*t*t-p*u*u*s)/height,
                    Horizontal=radius*(u*s+(e.Neck>0 ? t : 0)),
                    Vertical=sign*height*(u*c+(e.Neck>0 ? 0 : t)), Taper=true };
            }
        }

        private void End(Layout.EndShape end,int sign,int start,double radius,double height,double edge)
        {
            if (end.Modern)
            {
                Blended(end,sign,start,radius,height);
                return;
            }
            bool slope = end.RiseMm > 0;
            double turn = Math.PI/2;
            if (slope)
            {
                // Tangent from the rim arc to the requested cap in a wall section.
                double run = radius*(1-end.Scale)+edge, rise = end.RiseMm*.001+edge;
                turn = Math.Atan2(run,rise)-Math.Asin(edge/Length(run,rise));
                rows[start+sign*(Steps+1)] = new Row { Y=sign*end.Plane/height,
                    Inset=1-end.Scale, Taper=true, Horizontal=radius*Math.Cos(turn),
                    Vertical=sign*height*Math.Sin(turn) };
            }
            for (int j=1; j<=Steps; ++j)
            {
                double angle = turn*j/Steps;
                rows[start+sign*j] = new Row {
                    Y=sign*(1-edge*(1-Math.Sin(angle))/height),
                    Inset=edge*(1-Math.Cos(angle))/radius, Taper=slope,
                    Horizontal=radius*Math.Cos(angle), Vertical=sign*height*Math.Sin(angle) };
            }
        }

        public int Color(int band)
        {
            int k = Math.Min(band-Low,High-1-band);
            return k < 0 ? 0 : k==0 ? 3 : k==1 ? 1 : k==2 ? 2 : 0;
        }

        public Vector3 Point(int i,int j)
        {
            var p = path[i];
            var r = rows[j];
            if (r.Taper) return new Vector3((float)(p.X*(1-r.Inset)),(float)r.Y,(float)(p.Z*(1-r.Inset)));
            return new Vector3((float)(p.X-p.DX*r.Inset),(float)r.Y,(float)(p.Z-p.DZ*r.Inset));
        }

        public Vector3 SurfaceNormal(int i,int j,int face,int band)
        {
            var p = path[i];
            var r = rows[j];
            if ((j==Low && band<Low) || (j==High && band>=High))
            {
                var next = rows[j==Low ? Low-1 : High+1];
                if (Steps==0) r=next;
                else if (j==Low ? lowerInside : upperInside)
                    r=new Row { Taper=true, Vertical=j==Low ? -1 : 1 };
            }
            double x=p.NX,z=p.NZ;
            if (!smooth)
            {
                var a=path[face];
                var b=path[(face+1)%Count];
                x=a.Z-b.Z; z=b.X-a.X;
                double d=Length(x,z);
                x/=d; z/=d;
            }
            if (r.Taper) r.Vertical *= p.X*x+p.Z*z;
            double len=Length(r.Horizontal,r.Vertical);
            return new Vector3((float)(x*r.Horizontal/len),(float)(r.Vertical/len),(float)(z*r.Horizontal/len));
        }
    }
}
