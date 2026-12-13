using System;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One immutable, normalized render/proxy pair per live generated body.
    // The part owns this pair. No access to MeshFilter.mesh or Renderer.material.
    internal sealed class BodyMeshes : IDisposable
    {
        private readonly Corner[] outline;
        public Mesh Skin, Hull;

        private readonly int edge, corner;
        private readonly bool tubes;
        private readonly float radius, height;
        private readonly Layout.EndShape top, bottom;

        public BodyMeshes(Layout l) : this(l.OutlinePoints,l.Profile,l)
        {
            tubes = l.Spec.Tubes;
            edge = l.Spec.EdgeMm;
            corner = l.Spec.CornerMm;
            radius = l.Radius;
            height = l.HalfHeight;
            top = l.Top;
            bottom = l.Bottom;
        }

        public bool Matches(Layout l) => tubes==l.Spec.Tubes &&
            (!tubes || (radius==l.Radius && height==l.HalfHeight)) && top.Equals(l.Top) && bottom.Equals(l.Bottom) &&
            edge == l.Spec.EdgeMm && corner == l.Spec.CornerMm &&
            (l.Profile == null || (radius == l.Radius && height == l.HalfHeight)) && Matches(l.OutlinePoints);

        public BodyMeshes(Corner[] points, RoundedProfile profile = null, Layout layout = null)
        {
            outline = points;
            try
            {
                Skin = new Mesh { name = "PH02 body" };
                Hull = new Mesh { name = "PH02 convex proxy" };
                if (layout!=null && layout.Spec.Tubes)
                {
                    PipeMesh(Skin,layout,32,false);
                    PipeMesh(Hull,layout,16,true);
                    return;
                }
                Fill(Skin, points, false, profile);
                if (layout != null && layout.Spec.Sloped) TaperHull(Hull,layout);
                else Fill(Hull, points, true);
            }
            catch { Dispose(); throw; }
        }

        // A shared half ellipse belongs to each angular gap. Address it by
        // the same index on both arms so even the polar seams match exactly.
        internal static int Previous(Layout l,int arm)
        {
            double gap=360;
            int previous=-1;
            for(int i=0;i<l.Spec.Count;i++)
            {
                if(i==arm) continue;
                double d=(l.Spec.Bearing(arm+2)-l.Spec.Bearing(i+2)+360)%360;
                if(d<gap) { gap=d; previous=i; }
            }
            return previous;
        }

        internal static Vector3 PipePoint(Layout l,int arm,int previous,int j,int n,bool seam)
        {
            j%=n;
            int k=Math.Min(j,n-j);
            double a=2*Math.PI*k/n;
            double y=Math.Cos(a), lateral=k==0 || k==n/2 ? 0 : Math.Sin(a);
            if(seam)
            {
                if(lateral==0) return new Vector3(0,(float)(y*l.HalfHeight),0);
                var cut=l.OutlinePoints[j==k ? arm : previous];
                return new Vector3((float)(lateral*cut.X),(float)(y*l.HalfHeight),(float)(lateral*cut.Z));
            }
            var p=l.Ports[arm+2];
            double side=lateral*l.HalfHeight*(j==k ? 1 : -1);
            return new Vector3((float)(l.Radius*p.X+side*p.Z),(float)(y*l.HalfHeight),
                (float)(l.Radius*p.Z-side*p.X));
        }

        private static void PipeMesh(Mesh mesh,Layout l,int n,bool proxy)
        {
            int count=l.Spec.Count;
            var verts=new Vector3[count*(3*n+1)];
            var indices=new int[count*9*n];
            var normals=proxy ? null : new Vector3[verts.Length];
            var uv=proxy ? null : new Vector2[verts.Length];
            int t=0;
            for(int i=0;i<count;i++)
            {
                var p=l.Ports[i+2];
                int prev=Previous(l,i), start=i*(3*n+1), center=start+3*n;
                verts[center]=new Vector3(p.X,0,p.Z);
                if(!proxy) { normals[center]=verts[center]; uv[center]=new Vector2(.125f,.5f); }
                for(int j=0;j<n;j++)
                {
                    int a=start+j, b=start+(j+1)%n;
                    for(int k=0;k<2;k++)
                    {
                        var v=PipePoint(l,i,prev,j,n,k==0);
                        verts[a+k*n]=new Vector3(v.x/l.Radius,v.y/l.HalfHeight,v.z/l.Radius);
                    }
                    verts[a+2*n]=verts[a+n];
                    if(!proxy)
                    {
                        double angle=2*Math.PI*j/n;
                        double x=Math.Sin(angle)*l.Radius,y=Math.Cos(angle)*l.HalfHeight;
                        double len=Math.Sqrt(x*x+y*y);
                        normals[a]=normals[a+n]=new Vector3((float)(x*p.Z/len),(float)(y/len),(float)(-x*p.X/len));
                        normals[a+2*n]=verts[center];
                        uv[a]=uv[a+n]=uv[a+2*n]=new Vector2(.125f,.5f);
                    }
                    indices[t++]=a; indices[t++]=a+n; indices[t++]=b+n;
                    indices[t++]=a; indices[t++]=b+n; indices[t++]=b;
                    indices[t++]=center; indices[t++]=b+2*n; indices[t++]=a+2*n;
                }
            }
            mesh.vertices=verts;
            mesh.triangles=indices;
            if(!proxy) { mesh.normals=normals; mesh.uv=uv; }
            mesh.RecalculateBounds();
        }

        public bool Matches(Corner[] points)
        {
            if (points == null || points.Length != outline.Length) return false;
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

        private static void Fill(Mesh mesh, Corner[] points, bool proxy, RoundedProfile profile = null)
        {
            int bands = proxy ? 1 : profile?.Bands ?? Colors.Length;
            int count = profile?.Count ?? points.Length;
            var vertices = new Vector3[count*(6+4*bands)];
            var indices = new int[count*(6+6*bands)];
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
            mesh.vertices = vertices;
            if (!proxy) mesh.uv = uv;
            mesh.triangles = indices;
            if (normals != null) mesh.normals = normals;
            else if (!proxy) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static Vector3 At(Corner p, float y) => new Vector3((float)p.X,y,(float)p.Z);
    }
}
