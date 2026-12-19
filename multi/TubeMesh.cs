using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One watertight skin. Each pair of adjacent arms shares the exact
    // intersection samples, including the junctions with the axial tubes.
    internal sealed class TubeMesh
    {
        private readonly Layout layout;
        private readonly double r;
        private readonly List<Vector3> vertices, normals, edges;
        private const double Rad=Math.PI/180;

        private TubeMesh(Layout l,List<Vector3> preview=null,List<Vector3> lines=null)
        {
            layout=l;
            r=l.HalfHeight;
            vertices=preview ?? new List<Vector3>(320*(l.Spec.ActiveSides+2));
            if (preview==null) normals=new List<Vector3>(vertices.Capacity);
            edges=lines;
        }

        public static void Preview(Layout l,List<Vector3> faces,List<Vector3> lines)
        {
            new TubeMesh(l,faces,lines).Surface();
        }

        public static void Build(Layout l,Mesh skin,Mesh hull)
        {
            var mesh=new TubeMesh(l);
            mesh.Surface();
            mesh.Upload(skin);
            mesh.vertices.Clear();
            mesh.normals.Clear();
            mesh.Proxy();
            mesh.Upload(hull,true);
        }

        private void Upload(Mesh mesh,bool proxy=false)
        {
            int n=vertices.Count;
            var indices=new int[n];
            for(int i=0;i<n;++i) indices[i]=i;
            mesh.vertices=vertices.ToArray();
            mesh.triangles=indices;
            if(!proxy)
            {
                var uv=new Vector2[n];
                for(int i=0;i<n;++i) uv[i]=new Vector2(.125f,.5f);
                mesh.uv=uv;
                mesh.normals=normals.ToArray();
            }
            mesh.RecalculateBounds();
        }

        private static Vector3 Axis(Port p) => new Vector3(p.X,p.Y,p.Z);
        private static Vector3 Scale(Vector3 p,double s) =>
            new Vector3((float)(p.x*s),(float)(p.y*s),(float)(p.z*s));
        private static Vector3 Add(Vector3 a,Vector3 b) =>
            new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        private static double Dot(Vector3 a,Vector3 b) =>
            (double)a.x*b.x+(double)a.y*b.y+(double)a.z*b.z;
        private static float Clean(double d) => Math.Abs(d)<1e-10 ? 0 : (float)d;
        private static Vector3 Polar(double a,double distance,double y) =>
            new Vector3(Clean(distance*Math.Sin(a)),Clean(y),Clean(distance*Math.Cos(a)));

        private void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc)
        {
            // Each arm contains the origin. Orient both halves away from it.
            var u=b-a;
            var v=c-a;
            var direction=layout.Curved ? na : a;
            bool flip=direction.x*(u.y*v.z-u.z*v.y)+direction.y*(u.z*v.x-u.x*v.z)+direction.z*(u.x*v.y-u.y*v.x)<0;
            vertices.Add(a); vertices.Add(flip ? c : b); vertices.Add(flip ? b : c);
            if(normals==null) return;
            normals.Add(na); normals.Add(flip ? nc : nb); normals.Add(flip ? nb : nc);
        }

        private double Roundness => (double)layout.Spec.RoundRate/Spec.Full;

        // Intersect a unit ray with the straight face or a corner circle.
        private double Ratio(double u,double v)
        {
            double c=Roundness;
            if(c==1) return 1;
            double major=Math.Max(Math.Abs(u),Math.Abs(v));
            double minor=Math.Min(Math.Abs(u),Math.Abs(v));
            if(minor<=major*(1-c)) return 1/major;
            double diff=(major-minor)*(1-c);
            return (major+minor)*(1-c)+Math.Sqrt(Math.Max(0,c*c-diff*diff));
        }

        // Every incident wall must map a seam point identically. On a
        // radial arm its transverse coordinates are altitude and lateral.
        private Vector3 Seam(Vector3 v)
        {
            if(Roundness==1) return v;
            double h=Math.Min(1,Math.Abs(v.y)/r);
            return Scale(v,Ratio(h,Math.Sqrt(Math.Max(0,1-h*h))));
        }

        private Vector3 Section(int slot,Vector3 n,Vector3 v,out Vector3 normal)
        {
            var u=v-Scale(n,Dot(v,n));
            var x=slot<2 ? new Vector3(1,0,0) : new Vector3(n.z,0,-n.x);
            var y=slot<2 ? new Vector3(0,0,1) : new Vector3(0,1,0);
            double a=Dot(u,x)/r,b=Dot(u,y)/r;
            double ratio=Ratio(a,b), flat=1-Roundness;
            double dx=a*ratio,dy=b*ratio;
            dx-=Math.Max(-flat,Math.Min(flat,dx));
            dy-=Math.Max(-flat,Math.Min(flat,dy));
            double len=Math.Sqrt(dx*dx+dy*dy);
            normal=len<1e-8 ? Scale(u,1/r) : Add(Scale(x,dx/len),Scale(y,dy/len));
            return Scale(u,ratio);
        }

        private static Vector3 AdapterNormal(Vector3 normal,Vector3 axis,Vector3 travel)
        {
            double run=Dot(travel,axis);
            var tilted=Add(normal,Scale(axis,-Dot(travel,normal)/run));
            return Scale(tilted,1/Math.Sqrt(Dot(tilted,tilted)));
        }

        private void Arm(int slot,Vector3 a,Vector3 b)
        {
            var n=Axis(layout.Ports[slot]);
            var center=Scale(n,layout.Wall(slot));
            Vector3 na,nb;
            var u=Section(slot,n,a,out na);
            var v=Section(slot,n,b,out nb);
            if(Roundness==0)
            {
                var delta=v-u;
                var face=new Vector3(n.y*delta.z-n.z*delta.y,n.z*delta.x-n.x*delta.z,n.x*delta.y-n.y*delta.x);
                na=nb=Scale(face,(Dot(face,u)<0 ? -1 : 1)/Math.Sqrt(Dot(face,face)));
            }
            double endRadius=slot<2 ? layout.Spec.Millimetres(slot)*.0005 : r;
            if(endRadius!=r) { u=Scale(u,endRadius/r); v=Scale(v,endRadius/r); }
            var c=Add(center,u);
            var d=Add(center,v);
            a=Seam(a); b=Seam(b);
            if(slot<2 && (Roundness<1 || endRadius!=r))
            {
                // A short adapter inside the junction reconciles axial and
                // radial square orientations before the straight axial run.
                var x=Add(Scale(n,1.48*Math.Max(r,endRadius)),u);
                var y=Add(Scale(n,1.48*Math.Max(r,endRadius)),v);
                var nx=AdapterNormal(na,n,x-a);
                var ny=AdapterNormal(nb,n,y-b);
                Triangle(a,b,x,nx,ny,nx);
                Triangle(x,b,y,nx,ny,ny);
                a=x; b=y;
            }
            Triangle(a,b,c,na,nb,na);
            Triangle(c,b,d,na,nb,nb);
            Triangle(center,c,d,n,n,n);
            if(edges!=null)
            {
                // A station spoke is built from two opposing arms. Their common
                // centre is internal. Only outline the two actual mating planes.
                if(layout.Plan.Pieces==0) { edges.Add(a); edges.Add(b); }
                edges.Add(c); edges.Add(d);
            }
        }

        private void Pair(int i,int j,Vector3 a,Vector3 b)
        {
            Arm(i,a,b);
            Arm(j,a,b);
        }

        private int Steps(double arc) => Math.Max(1,(int)Math.Ceiling(
            arc*(Roundness>0 && Roundness<1 ? 32 : 16)/Math.PI-1e-8));

        // Do not span across a corner with one chord, even on rotated arms.
        private double NextSample(double t,double limit,double a,int direction)
        {
            double next=Math.Min(limit,t+Math.PI/(Roundness>0 && Roundness<1 ? 32 : 16));
            if(Roundness<1)
            {
                const double step=Math.PI/4;
                double angle=direction*a+t;
                double corner=(Math.Floor(angle/step+1e-7)+1)*step-angle;
                next=Math.Min(next,Math.Min(t+corner,(Math.Floor(t/step+1e-7)+1)*step));
            }
            return limit-next<1e-7 ? limit : next;
        }

        // One angular sector on one side of the equator. At the triple
        // intersection the radial distance is r and the altitude r*cos(half).
        private void Sector(int i,int j,double angle,double gap,int end)
        {
            int sign=end==0 ? 1 : -1;
            double half=Math.Min(gap,Math.PI)/2;
            bool axial=layout.Ports[end].Enabled;
            if(axial)
            {

                for(int side=0;side<2;side++)
                {
                    double a=side==0 ? angle : angle+gap;
                    var prev=Polar(a,r,sign*r);
                    double t=0;
                    while(t<half)
                    {
                        t=NextSample(t,half,a,side==0 ? 1 : -1);
                        var next=Polar(a+(side==0 ? t : -t),r,sign*r*Math.Cos(t));
                        Pair(side==0 ? i : j,end,prev,next);
                        prev=next;
                    }
                }
            }
            if(gap>Math.PI+1e-9)
            {
                Back(angle+Math.PI/2,gap-Math.PI,end,sign,axial,i,j);
                return;
            }
            double start=axial ? half : 0;
            double span=Math.PI/2-start;
            if(span<1e-9) return;
            int samples=Steps(span);
            int corner=Roundness<1 && start<Math.PI/4-1e-8 ? Steps(Math.PI/4-start) : 0;
            if(corner!=0) samples=corner+Steps(Math.PI/4);
            var last=Polar(angle+half,axial ? r : 0,sign*r*Math.Cos(start));
            for(int k=1;k<=samples;k++)
            {
                double t=corner==0 ? start+span*k/samples : k<=corner ?
                    start+(Math.PI/4-start)*k/corner : Math.PI/4+(k-corner)*Math.PI/(4*(samples-corner));
                var next=Polar(angle+half,r*Math.Sin(t)/Math.Sin(half),sign*r*Math.Cos(t));
                Pair(i,j,last,next);
                last=next;
            }
        }

        // A wide gap has no neighbouring cylinder behind the centre. Close
        // only that uncovered sector with a spherical patch of the same radius.
        private void Back(double a,double span,int end,int sign,bool axial,int i,int j)
        {
            double cursor=0;
            while(cursor<span)
            {
                double left=a+cursor;
                cursor=NextSample(cursor,span,a,1);
                double right=a+cursor;
                if(axial)
                {
                    Arm(end,Polar(left,r,0),Polar(right,r,0));
                    continue;
                }
                var u=Polar(left,0,sign*r);
                var v=u;
                int rows=Steps(Math.PI/2);
                for(int t=1;t<=rows;t++)
                {
                    double d=r*Math.Sin(t*Math.PI/(2*rows)),y=sign*r*Math.Cos(t*Math.PI/(2*rows));
                    var x=Polar(left,d,y);
                    var z=Polar(right,d,y);
                    if(left==a && i>=2) Arm(i,u,x);
                    if(cursor==span && j>=2) Arm(j,v,z);
                    Triangle(Seam(u),Seam(x),Seam(z),Scale(u,1/r),Scale(x,1/r),Scale(z,1/r));
                    if(t>1) Triangle(Seam(u),Seam(z),Seam(v),Scale(u,1/r),Scale(z,1/r),Scale(v,1/r));
                    u=x; v=z;
                }
            }
        }

        private void Panel(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n,bool outline=true)
        {
            Triangle(a,b,c,n,n,n);
            Triangle(a,c,d,n,n,n);
            if(edges==null || !outline) return;
            edges.Add(a); edges.Add(b); edges.Add(b); edges.Add(c);
            edges.Add(c); edges.Add(d); edges.Add(d); edges.Add(a);
        }

        // Sweep rectangular sections from -halfAngle to +halfAngle.
        // Trim both ends along the seam tangent, keeping the node planes parallel.
        private Vector3 ArcPoint(double t,int side,int vertical)
        {
            var p=layout.Plan;
            double a=p.HalfAngle*t, radius=p.Diameter*.0005;
            double radial=radius+side*p.Width*.0005;
            double trim=p.Setback*.001*t;
            return new Vector3((float)(radial*Math.Sin(a)-trim*Math.Cos(a)),
                vertical*layout.HalfHeight,(float)(radius-radial*Math.Cos(a)-trim*Math.Sin(a)));
        }

        private void Arc(bool proxy)
        {
            int steps=proxy ? 8 : 24;
            var up=new Vector3(0,1,0);
            for(int i=0;i<steps;i++)
            {
                double u=2.0*i/steps-1,v=2.0*(i+1)/steps-1;
                var outer=Polar(Math.PI-(u+v)*.5*layout.Plan.HalfAngle,1,0);
                for(int s=-1;s<=1;s+=2)
                {
                    Panel(ArcPoint(u,s,-1),ArcPoint(v,s,-1),ArcPoint(v,s,1),ArcPoint(u,s,1),Scale(outer,s),false);
                    if(edges!=null)
                    {
                        for(int h=-1;h<=1;h+=2)
                        {
                            edges.Add(ArcPoint(u,s,h));
                            edges.Add(ArcPoint(v,s,h));
                        }
                    }
                    Panel(ArcPoint(u,-1,s),ArcPoint(v,-1,s),ArcPoint(v,1,s),ArcPoint(u,1,s),Scale(up,s),false);
                }
            }
            for(int s=-1;s<=1;s+=2)
                Panel(ArcPoint(s,-1,-1),ArcPoint(s,1,-1),ArcPoint(s,1,1),ArcPoint(s,-1,1),
                    Axis(layout.Ports[s>0 ? 2 : 3]));
            if(!layout.Ports[4].Enabled) return;
            int n=proxy ? 8 : 24;
            var tip=new Vector3(0,0,layout.Ports[4].Reach);
            var axis=new Vector3(0,0,1);
            // Start inside the shell, so the entire stub meets the curved wall.
            for(int i=0;i<n;i++)
            {
                double a=i*2*Math.PI/n,b=(i+1)%n*2*Math.PI/n;
                var x=new Vector3((float)Math.Cos(a),(float)Math.Sin(a),0);
                var y=new Vector3((float)Math.Cos(b),(float)Math.Sin(b),0);
                var q=Scale(x,layout.Ports[4].Diameter*.5);
                var w=Scale(y,layout.Ports[4].Diameter*.5);
                Panel(q,w,Add(w,tip),Add(q,tip),x,false);
                if(edges!=null) { edges.Add(Add(q,tip)); edges.Add(Add(w,tip)); }
                Triangle(tip,Add(q,tip),Add(w,tip),axis,axis,axis);
            }
        }

        private void Surface()
        {
            if(layout.Curved) { Arc(false); return; }
            if(layout.Spec.ActiveSides==0)
            {
                for(int e=0;e<2;e++) Back(0,2*Math.PI,e,e==0 ? 1 : -1,layout.Ports[e].Enabled,-1,-1);
                return;
            }
            for(int i=2;i<layout.Spec.Count+2;i++)
            {
                if(!layout.Ports[i].Enabled) continue;
                int next=i;
                double a=layout.Spec.Bearing(i),gap=360;
                for(int j=2;j<layout.Spec.Count+2;j++)
                {
                    if(i==j || !layout.Ports[j].Enabled) continue;
                    double diff=(layout.Spec.Bearing(j)-a+360)%360;
                    if(diff<gap) { gap=diff; next=j; }
                }
                for(int e=0;e<2;e++) Sector(i,next,a*Rad,gap*Rad,e);
            }
        }

        // KSP cooks one convex hull. Six support points per end and an
        // interior apex keep the input at 216 triangles even with 18 arms.
        private void Proxy()
        {
            if(layout.Curved) { Arc(true); return; }
            for(int i=0;i<layout.Ports.Length;i++)
            {
                if(!layout.Ports[i].Enabled) continue;
                var n=Axis(layout.Ports[i]);
                var center=Scale(n,layout.Wall(i));
                double width=layout.Ports[i].Diameter*.5;
                var apex=Scale(n,-r*.25);
                var u=i<2 ? new Vector3(1,0,0) : new Vector3(n.z,0,-n.x);
                var v=i<2 ? new Vector3(0,0,1) : new Vector3(0,1,0);
                var a=Add(center,Scale(u,width));
                for(int k=1;k<=6;k++)
                {
                    double t=k%6*Math.PI/3;
                    var b=Add(center,Add(Scale(u,width*Math.Cos(t)),Scale(v,width*Math.Sin(t))));
                    Triangle(apex,a,b,n,n,n);
                    Triangle(center,a,b,n,n,n);
                    a=b;
                }
            }
        }
    }
}
