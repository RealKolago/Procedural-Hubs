using System;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One immutable, normalized render/proxy pair per live generated body.
    // The part owns this pair. No access to MeshFilter.mesh or Renderer.material.
    internal sealed class BodyMeshes : IDisposable
    {
        private readonly Corner[] outline;
        private readonly Layout source;
        public readonly int SeatCount;
        public const int Segments = 32;

        // A flat face already wider than the port needs no extra geometry.
        internal static bool NeedsSeat(Layout l,int slot)
        {
            var p=l.Ports[slot];
            if (l.Spec.Tubes || !p.Enabled) return false;
            if (l.Spec.Stubs) return true;
            if (slot<2) return false;
            if (l.Spec.Body==0) return true;
            double r=p.Diameter*.5;
            var profile=l.Profile;
            if (profile!=null && r>l.HalfHeight*Math.Min(profile.Level(profile.High),-profile.Level(profile.Low))) return true;
            double left=0,right=0;
            int n=profile==null ? l.OutlinePoints.Length : profile.Count;
            for(int i=0;i<n;++i)
            {
                var a=profile==null ? At(l.OutlinePoints[i],0) : profile.Point(i,profile.Low);
                if (Math.Abs(a.x*p.X+a.z*p.Z-1)>1e-6) continue;
                double x=(a.x*p.Z-a.z*p.X)*l.Radius;
                left=Math.Min(left,x);
                right=Math.Max(right,x);
            }
            return left > -r+1e-6 || right < r-1e-6;
        }

        private bool SameSides(Layout l)
        {
            if (source==null || tubes) return true;
            if(source.Spec.Blended!=l.Spec.Blended || source.Spec.JointRate!=l.Spec.JointRate) return false;
            for(int i=0;i<Layout.Slots;i++)
            {
                var a=source.Ports[i]; var b=l.Ports[i];
                if(a.Enabled!=b.Enabled || (a.Enabled && (a.X!=b.X || a.Z!=b.Z || a.Diameter!=b.Diameter || a.Reach!=b.Reach || a.Blend!=b.Blend || a.ExtraBlend!=b.ExtraBlend)))
                    return false;
            }
            return radius==l.Radius && height==l.HalfHeight;
        }
        public Mesh Skin, Hull;

        private readonly int edge, corner;
        private readonly bool tubes;
        private readonly int section, tubeRate;
        private readonly float radius, height, upper, lower, upperWidth, lowerWidth;
        private readonly Layout.EndShape top, bottom;

        public BodyMeshes(Layout l) : this(l.OutlinePoints,l.Profile,l)
        {
            tubes = l.Spec.Tubes;
            upper=l.UpperWall; lower=l.LowerWall;
            upperWidth=l.Ports[0].Diameter; lowerWidth=l.Ports[1].Diameter;
            section = l.Spec.Section;
            tubeRate = l.Spec.TubeRate;
            edge = l.Spec.EdgeMm;
            corner = l.Spec.CornerMm;
            radius = l.Radius;
            height = l.HalfHeight;
            top = l.Top;
            bottom = l.Bottom;
        }

        public bool Matches(Layout l) => source?.Spec.Station==l.Spec.Station && tubes==l.Spec.Tubes && SameSides(l) &&
            (!tubes || (upper==l.UpperWall && lower==l.LowerWall && upperWidth==l.Ports[0].Diameter &&
            lowerWidth==l.Ports[1].Diameter && section==l.Spec.Section && tubeRate==l.Spec.TubeRate && radius==l.Radius && height==l.HalfHeight)) && top.Equals(l.Top) && bottom.Equals(l.Bottom) &&
            edge == l.Spec.EdgeMm && corner == l.Spec.CornerMm &&
            (l.Profile == null || (radius == l.Radius && height == l.HalfHeight)) && Matches(l.OutlinePoints);

        public BodyMeshes(Corner[] points, RoundedProfile profile = null, Layout layout = null)
        {
            source=layout;
            outline = points;
            try
            {
                Skin = new Mesh { name = "PH02 body" };
                // The unrounded cylinder already has a shared model collider.
                if(points!=null) Hull = new Mesh { name = "PH02 convex proxy" };
                if (layout!=null && layout.Spec.Tubes)
                {
                    TubeMesh.Build(layout,Skin,Hull);
                    return;
                }
                if(layout!=null)
                    for(int i=0;i<Layout.Slots;i++) if(NeedsSeat(layout,i)) SeatCount++;
                if(points==null) points=RoundedProfile.Circle();
                Fill(Skin, points, false, profile,layout,SeatCount);
                if(Hull==null) return;
                if (layout != null && layout.Spec.Sloped) TaperHull(Hull,layout);
                else Fill(Hull, points, true);
            }
            catch { Dispose(); throw; }
        }

        public bool Matches(Corner[] points)
        {
            if (points == null || outline == null) return points==outline;
            if (points.Length != outline.Length) return false;
            for (int i = 0; i < points.Length; ++i)
                if (points[i].X != outline[i].X || points[i].Z != outline[i].Z) return false;
            return true;
        }

        public void Dispose()
        {
            if (Skin != null) UnityEngine.Object.Destroy(Skin);
            if (Hull != null) UnityEngine.Object.Destroy(Hull);
            Skin = Hull = null;
        }

        // A maximum of 30 samples and four rings keeps the proxy below 255 triangles.
        private static void TaperHull(Mesh mesh,Layout l)
        {
            var points = l.OutlinePoints;
            int n = Math.Min(30,points.Length);
            int low = l.Bottom.RiseMm > 0 ? 1 : 0;
            int high = low+1;
            int last = high+(l.Top.RiseMm > 0 ? 1 : 0);
            var vertices = new Vector3[(last+1)*n+2];
            var indices = new int[n*6*(1+last)];
            int t=0;
            for (int j=0; j<=last; ++j)
            {
                float y = j<low ? -l.Bottom.Plane/l.HalfHeight : j>high ? l.Top.Plane/l.HalfHeight : j==low ?
                    -1-(float)l.Bottom.Lift/l.HalfHeight : 1+(float)l.Top.Lift/l.HalfHeight;
                float scale = j<low ? l.Bottom.Scale : j>high ? l.Top.Scale : 1;
                if (j==0 || j==last) vertices[vertices.Length-(j==0 ? 2 : 1)]=new Vector3(0,y,0);
                for (int i=0; i<n; ++i)
                {
                    var p = points[i*points.Length/n];
                    int a=j*n+i, b=j*n+(i+1)%n;
                    vertices[a]=new Vector3((float)p.X*scale,y,(float)p.Z*scale);
                    if (j==0 || j==last)
                    {
                        indices[t++]=vertices.Length-(j==0 ? 2 : 1);
                        indices[t++]=j==0 ? b : a;
                        indices[t++]=j==0 ? a : b;
                    }
                    if (j==last) continue;
                    indices[t++]=a; indices[t++]=b; indices[t++]=b+n;
                    indices[t++]=a; indices[t++]=b+n; indices[t++]=a+n;
                }
            }
            mesh.vertices=vertices;
            mesh.triangles=indices;
            mesh.RecalculateBounds();
        }

        private static readonly float[] Levels = { -1, -.93f, -.84f, -.81f, .81f, .84f, .93f, 1 };
        private static readonly int[] Colors = { 3, 1, 2, 0, 2, 1, 3 };

        private static void Fill(Mesh mesh, Corner[] points, bool proxy, RoundedProfile profile = null, Layout layout=null,int seats=0)
        {
            int bands = proxy ? 1 : profile?.Bands ?? Colors.Length;
            int count = profile?.Count ?? points.Length;
            int rings=0;
            if(seats>0 && layout.Spec.JointRate!=0)
                foreach(var port in layout.Ports) if(port.Blend>0) rings+=JointSteps+1;
            int bridges=layout==null ? 0 : layout.SaddleCount;
            var vertices = new Vector3[count*(6+4*bands)+seats*(4*Segments+2)+rings*Segments+bridges*BridgeVertices];
            var indices = new int[count*(6+6*bands)+seats*12*Segments+rings*6*Segments+bridges*BridgeIndices];
            var uv = proxy ? null : new Vector2[vertices.Length];
            var normals = profile == null ? null : new Vector3[vertices.Length];
            int v = 0, t = 0;
            for (int i = 0; i < count; ++i)
            {
                int next = (i+1)%count;
                var a = profile == null ? points[i] : default(Corner);
                var b = profile == null ? points[next] : default(Corner);
                for (int side = -1; side <= 1; side += 2)
                {
                    indices[t++] = v;
                    indices[t++] = v+1;
                    indices[t++] = v+2;
                    int row = side > 0 ? bands : 0;
                    vertices[v++] = new Vector3(0,profile == null ? side : profile.Level(row),0);
                    vertices[v++] = profile == null ? At(side > 0 ? a : b,side) : profile.Point(side>0?i:next,row);
                    vertices[v++] = profile == null ? At(side > 0 ? b : a,side) : profile.Point(side>0?next:i,row);
                    if (normals != null) for (int k=v-3;k<v;++k) normals[k] = new Vector3(0,side,0);
                    if (!proxy) for (int k = v-3; k < v; ++k) uv[k] = new Vector2(.125f,.5f);
                }
                for (int j = 0; j < bands; ++j)
                {

                    indices[t++] = v;
                    indices[t++] = v+1;
                    indices[t++] = v+2;
                    indices[t++] = v;
                    indices[t++] = v+2;
                    indices[t++] = v+3;
                    if (profile != null)
                    {
                        normals[v] = profile.SurfaceNormal(i,j,i,j);
                        vertices[v++] = profile.Point(i,j);
                        normals[v] = profile.SurfaceNormal(next,j,i,j);
                        vertices[v++] = profile.Point(next,j);
                        normals[v] = profile.SurfaceNormal(next,j+1,i,j);
                        vertices[v++] = profile.Point(next,j+1);
                        normals[v] = profile.SurfaceNormal(i,j+1,i,j);
                        vertices[v++] = profile.Point(i,j+1);
                        var color = new Vector2((profile.Color(j)+.5f)/4,.5f);
                        for (int k=v-4;k<v;++k) uv[k] = color;
                        continue;
                    }
                    float low = proxy ? -1 : Levels[j], high = proxy ? 1 : Levels[j+1];
                    vertices[v++] = At(a,low);
                    vertices[v++] = At(b,low);
                    vertices[v++] = At(b,high);
                    vertices[v++] = At(a,high);
                    if (!proxy) for (int k = v-4; k < v; ++k)
                        uv[k] = new Vector2((Colors[j]+.5f)/4, .5f);
                }
            }
            // Match the stock PH-02 barrel bevel when its sides require a generated skin.
            if(!proxy && layout!=null && layout.OutlinePoints==null)
                for(int i=0;i<v;i++)
                    if(Math.Abs(vertices[i].y)==1)
                    {
                        vertices[i].x*=.95f;
                        vertices[i].z*=.95f;
                    }
            if(seats>0)
                for(int i=0;i<Layout.Slots;i++)
                    if(NeedsSeat(layout,i)) Seat(layout,layout.Ports[i],vertices,normals,uv,indices,ref v,ref t);
            for(int i=0;i<bridges;i++)
                Bridge(layout,layout.Saddles[i],vertices,normals,uv,indices,ref v,ref t);
            mesh.vertices = vertices;
            if (!proxy) mesh.uv = uv;
            mesh.triangles = indices;
            if (normals != null) mesh.normals = normals;
            else if (!proxy) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        // A plain circular face on the existing tangent plane. Bury its back
        // inside the inscribed polygon, allowing for facets and rim rounding.
        internal static float Back(Layout l,Port p)
        {
            if(p.Y!=0) return (p.Y>0 ? l.Top.Plane : l.Bottom.Plane)-(p.Blend>0 ? .005f : .001f);
            double r=p.Diameter*.5+p.Blend, radius=l.Radius;
            double belt=l.Profile==null ? l.HalfHeight :
                l.HalfHeight*Math.Min(l.Profile.Level(l.Profile.High),-l.Profile.Level(l.Profile.Low));
            double inner=.98*radius-Math.Max(0,r-belt);
            return (float)Math.Sqrt(Math.Max(0,inner*inner-r*r));
        }

        internal static Vector3 Rim(Port p,int i,float reach)
        {
            double a=2*Math.PI*i/Segments;
            float x=(float)(p.Diameter*.5*Math.Cos(a)),y=(float)(p.Diameter*.5*Math.Sin(a));
            if(p.Y!=0) return new Vector3(x,p.Y*reach,-p.Y*y);
            return new Vector3(p.X*reach+p.Z*x,y,p.Z*reach-p.X*x);
        }

        internal const int JointSteps=5;

        // Clip the port ray against the actual convex belt, including bevels,
        // sampled corners and the 32 facets of the unrounded cylinder.
        private static readonly Corner[] Circle=RoundedProfile.Circle();
        private static double WallDepth(Layout l,Port p,double lateral,out double tilt)
        {
            tilt=0;
            if(p.Y!=0) return p.Y>0 ? l.Top.Plane : l.Bottom.Plane;
            var path=l.OutlinePoints ?? Circle;
            var profile=l.Profile;
            int n=profile==null ? path.Length : profile.Count;
            double depth=l.Radius;
            var a=profile==null ? At(path[n-1],0) : profile.Point(n-1,profile.Low);
            for(int i=0;i<n;i++)
            {
                var b=profile==null ? At(path[i],0) : profile.Point(i,profile.Low);
                double x=a.z-b.z,z=b.x-a.x;
                double facing=x*p.X+z*p.Z;
                if(facing>1e-10)
                {
                    double slope=(x*p.Z-z*p.X)/facing;
                    double hit=(x*a.x+z*a.z)*l.Radius/facing-slope*lateral;
                    if(hit<depth) { depth=hit; tilt=slope; }
                }
                a=b;
            }
            if(l.Spec.Body==0) tilt=lateral/depth;
            return depth;
        }

        // For b <= r/2 the lateral extent (r + b sin² a) cos a
        // is greatest at the flanks, so the crown cannot invade a neighbour.
        internal static float JointRadius(Port p,int i)
        {
            if(p.ExtraBlend==0) return p.Blend;
            double y=Math.Sin(i*2*Math.PI/Segments);
            return p.Blend+(float)(p.ExtraBlend*y*y);
        }

        internal static Vector3 Joint(Layout l,Port p,int i,int step)
        {
            double tilt;
            return Joint(l,p,i,step,out tilt);
        }

        private static Vector3 Joint(Layout l,Port p,int i,int step,out double tilt)
        {
            double t=step*(Math.PI*.5/JointSteps);
            double blend=JointRadius(p,i);
            double radius=p.Diameter*.5+blend*(1-Math.Cos(t));
            double wall=WallDepth(l,p,radius*Math.Cos(i*2*Math.PI/Segments),out tilt);
            double reach=wall+blend*(1-Math.Sin(t));
            if(step==JointSteps) reach-=Math.Min(.0005,blend*.1);
            p.Diameter=(float)(2*radius);
            return Rim(p,i,(float)reach);
        }

        private static void Seat(Layout l,Port p,Vector3[] v,Vector3[] normals,Vector2[] uv,int[] t,ref int start,ref int k)
        {
            int f=start,b=f+1;
            float rear=Back(l,p);
            var axis=new Vector3(p.X,p.Y,p.Z);
            v[f]=new Vector3(p.X*p.Reach/l.Radius,p.Y*p.Reach/l.HalfHeight,p.Z*p.Reach/l.Radius);
            v[b]=new Vector3(p.X*rear/l.Radius,p.Y*rear/l.HalfHeight,p.Z*rear/l.Radius);
            if(normals!=null) { normals[f]=axis; normals[b]=new Vector3(-p.X,-p.Y,-p.Z); }
            for(int i=0;i<Segments;i++)
            {
                int a=f+2+i*4,c=f+2+(i+1)%Segments*4;
                var tip=Rim(p,i,p.Reach);
                var back=p;
                back.Diameter+=2*JointRadius(p,i);
                var basePoint=Rim(back,i,rear);
                v[a]=v[a+2]=new Vector3(tip.x/l.Radius,tip.y/l.HalfHeight,tip.z/l.Radius);
                v[a+1]=v[a+3]=new Vector3(basePoint.x/l.Radius,basePoint.y/l.HalfHeight,basePoint.z/l.Radius);
                if(normals!=null)
                {
                    normals[a]=normals[f]; normals[a+1]=normals[b];
                    double angle=2*Math.PI*i/Segments;
                    double x=l.Radius*Math.Cos(angle),y=l.HalfHeight*Math.Sin(angle);
                    double d=Math.Sqrt(x*x+y*y);
                    normals[a+2]=normals[a+3]=p.Y!=0 ?
                        new Vector3((float)Math.Cos(angle),0,(float)(-p.Y*Math.Sin(angle))) :
                        new Vector3((float)(p.Z*x/d),(float)(y/d),(float)(-p.X*x/d));
                }
                t[k++]=f; t[k++]=a; t[k++]=c;
                t[k++]=b; t[k++]=c+1; t[k++]=a+1;
                int prev=a+2,next=c+2;
                if(p.Blend>0)
                    for(int step=0;step<=JointSteps;step++)
                    {
                        int row=f+2+(4+step)*Segments;
                        int left=row+i,right=row+(i+1)%Segments;
                        double tilt;
                        var point=Joint(l,p,i,step,out tilt);
                        v[left]=new Vector3(point.x/l.Radius,point.y/l.HalfHeight,point.z/l.Radius);
                        if(normals!=null)
                        {
                            normals[left]=JointNormal(l,p,i,step,tilt);
                        }
                        Strip(t,ref k,prev,next,left,right);
                        prev=left; next=right;
                    }
                Strip(t,ref k,prev,next,a+3,c+3);
            }
            int end=f+2+(4+(p.Blend>0 ? JointSteps+1 : 0))*Segments;
            while(start<end) uv[start++]=new Vector2(.125f,.5f);
        }

        internal static Vector3 JointNormal(Layout l,Port p,int i,int step,double tilt)
        {
            double angle=step*Math.PI*.5/JointSteps;
            double x=Math.Cos(i*2*Math.PI/Segments)*Math.Cos(angle);
            double y=Math.Sin(i*2*Math.PI/Segments)*Math.Cos(angle);
            double z=Math.Sin(angle);
            if(p.ExtraBlend>0)
            {
                // Circumferential derivative of the variable-radius arc.
                double a0=i*2*Math.PI/Segments;
                double cosine=Math.Cos(angle);
                double radial=p.Diameter*.5+JointRadius(p,i)*(1-cosine);
                double turn=p.ExtraBlend*Math.Sin(2*a0)*(cosine+z-1)/radial;
                x+=turn*Math.Sin(a0);
                y-=turn*Math.Cos(a0);
            }
            x+=z*tilt;
            double nx=(p.Y!=0 ? x : p.Z*x+p.X*z)*l.Radius;
            double ny=(p.Y!=0 ? p.Y*z : y)*l.HalfHeight;
            double nz=(p.Y!=0 ? -p.Y*y : p.Z*z-p.X*x)*l.Radius;
            double length=Math.Sqrt(nx*nx+ny*ny+nz*nz);
            return new Vector3((float)(nx/length),(float)(ny/length),(float)(nz/length));
        }

        // Trace the two facing arm flanks up to 67.5 degrees, then follow
        // their actual fillet rings all the way to the barrel, on both ends.
        internal const int Flank=6, Steps=12, Row=Steps+1, Half=Flank+JointSteps, Rows=2*Half+1;
        internal const int BridgeVertices=Row*Rows+1, BridgeIndices=6*Steps*(Rows-1)+6*(Steps+Rows-1);

        private static Vector3 Rail(Layout l,Saddle s,bool right,int j,out Vector3 n)
        {
            var p=l.Ports[right ? s.B : s.A];
            int k=Math.Abs(j-Half), sign=j<Half ? -1 : 1;
            int angle=sign*Math.Min(k,Flank);
            int i=(Segments+(right ? Segments/2-angle : angle))%Segments;
            double tilt;
            if(k>=Flank)
            {
                var point=Joint(l,p,i,k-Flank,out tilt);
                n=JointNormal(l,p,i,k-Flank,tilt);
                return point;
            }
            int end=(Segments+(right ? Segments/2-sign*Flank : sign*Flank))%Segments;
            var tip=Joint(l,p,end,0,out tilt);
            double depth=tip.x*p.X+tip.z*p.Z;
            double a=k*2*Math.PI/Segments;
            double t=Math.Sin(a)/Math.Sin(Flank*2*Math.PI/Segments);
            n=JointNormal(l,p,i,0,0);
            return Rim(p,i,(float)(s.Depth+(depth-s.Depth)*t*t));
        }

        internal static void BridgeRow(Layout l,Saddle s,int j,Vector3[] points,int start,Vector3[] normals)
        {
            Vector3 leftN,rightN;
            var left=Rail(l,s,false,j,out leftN);
            var right=Rail(l,s,true,j,out rightN);
            points[start]=left;
            points[start+Steps]=right;
            if(normals!=null)
            {
                normals[start]=leftN;
                normals[start+Steps]=rightN;
            }
            double ty=Math.Abs(left.y)/(Math.Sin(Flank*2*Math.PI/Segments)*(s.Radius+JointRadius(l.Ports[s.A],Flank)));
            double weight=Math.Max(0,1-ty*ty);
            weight*=weight;
            double mid=.993*l.Radius+(s.Throat-.993*l.Radius)*weight;
            for(int i=1;i<Steps;i++)
            {
                double u=2.0*i/Steps-1, q=u*u;
                var p=u<0 ? left : right;
                var n=u<0 ? leftN : rightN;
                double x=p.x*s.Z-p.z*s.X, z=p.x*s.X+p.z*s.Z;
                double nx=n.x*s.Z-n.z*s.X, nz=n.x*s.X+n.z*s.Z, ny=n.y*l.Radius/l.HalfHeight;
                double denom=nz*nz+ny*ny;
                double dz0=-x*x/z;
                double correction=(nx*x+nz*dz0)/denom;
                double dz1=dz0-correction*nz, dy1=-correction*ny;
                double dx=Math.Abs(u)*x;
                double dz=mid+q*((2-q)*(z-mid)+(q-1)*.5*dz1);
                double dy=p.y+q*(q-1)*.5*dy1;
                points[start+i]=new Vector3((float)(s.X*dz+s.Z*dx),(float)dy,(float)(s.Z*dz-s.X*dx));
            }
        }

        private static void Bridge(Layout l,Saddle s,Vector3[] v,Vector3[] normals,Vector2[] uv,int[] t,ref int start,ref int k)
        {
            int first=start, centre=first+Row*Rows;
            for(int j=0;j<Rows;j++) BridgeRow(l,s,j,v,first+j*Row,normals);
            for(int j=0;j<Rows;j++)
            for(int i=0;i<Row;i++)
            {
                int a=start++;
                var p=v[a];
                v[a]=new Vector3(p.x/l.Radius,p.y/l.HalfHeight,p.z/l.Radius);
                uv[a]=new Vector2(.125f,.5f);
                if(i<Steps && j<Rows-1) Strip(t,ref k,a,a+Row,a+1,a+Row+1);
            }
            for(int j=0;j<Rows;j++)
            for(int i=1;i<Steps;i++)
            {
                int a=first+j*Row+i;
                int b=first+j*Row+Steps/2;
                var w=v[j==Rows-1 ? b : b+Row]-v[j==0 ? b : b-Row];
                double up=j==0 || j==Rows-1 ? 0 : -(s.X*w.x+s.Z*w.z)/w.y;
                double u=(2.0*i/Steps-1);
                var edge=normals[first+j*Row+(u<0 ? 0 : Steps)];
                // Blend the linear and cubic derivatives to match the
                // clearance-limited profile before easing back into the crown.
                double radial=edge.x*s.X+edge.z*s.Z;
                double slope=Math.Abs(u)*(s.Curve+(1-s.Curve)*u*u);
                double waist=slope/(slope+(1-slope)*radial);
                double rise=Math.Min(1,Math.Abs(j-Half)/(double)Flank);
                double f=waist+(u*u-waist)*rise*rise*(3-2*rise);
                double d=(1-f)/Math.Sqrt(1+up*up);
                double x=d*s.X+f*edge.x,y=d*up+f*edge.y,z=d*s.Z+f*edge.z;
                double len=Math.Sqrt(x*x+y*y+z*z);
                normals[a]=new Vector3((float)(x/len),(float)(y/len),(float)(z/len));
            }
            // Close the hidden perimeter inside the cylinder and the two seats.
            v[centre]=new Vector3((float)(s.X*.65),0,(float)(s.Z*.65));
            normals[centre]=new Vector3((float)-s.X,0,(float)-s.Z);
            uv[start++]=new Vector2(.125f,.5f);
            for(int i=0;i<Steps;i++)
            {
                int a=first+i;
                t[k++]=centre; t[k++]=a+1; t[k++]=a;
                t[k++]=centre; t[k++]=a+(Rows-1)*Row; t[k++]=a+(Rows-1)*Row+1;
            }
            for(int j=0;j<Rows-1;j++)
            {
                int b=first+j*Row;
                t[k++]=centre; t[k++]=b; t[k++]=b+Row;
                t[k++]=centre; t[k++]=b+Steps+Row; t[k++]=b+Steps;
            }
        }

        private static void Strip(int[] t,ref int k,int a,int b,int c,int d)
        {
            t[k++]=a; t[k++]=c; t[k++]=b;
            t[k++]=b; t[k++]=c; t[k++]=d;
        }

        private static Vector3 At(Corner p, float y) => new Vector3((float)p.X,y,(float)p.Z);
    }
}
