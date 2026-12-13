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

        public bool Matches(Layout l) => tubes==l.Spec.Tubes &&
            (!tubes || (upper==l.UpperWall && lower==l.LowerWall && upperWidth==l.Ports[0].Diameter &&
            lowerWidth==l.Ports[1].Diameter && section==l.Spec.Section && tubeRate==l.Spec.TubeRate && radius==l.Radius && height==l.HalfHeight)) && top.Equals(l.Top) && bottom.Equals(l.Bottom) &&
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
                    TubeMesh.Build(layout,Skin,Hull);
                    return;
                }
                Fill(Skin, points, false, profile);
                if (layout != null && layout.Spec.Sloped) TaperHull(Hull,layout);
                else Fill(Hull, points, true);
            }
            catch { Dispose(); throw; }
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
