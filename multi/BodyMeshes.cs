using System;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One immutable, normalized render/proxy pair per live polygonal hub.
    // The part owns this pair. No access to MeshFilter.mesh or Renderer.material.
    internal sealed class BodyMeshes : IDisposable
    {
        private readonly Corner[] outline;
        public Mesh Skin, Hull;

        public BodyMeshes(Corner[] points)
        {
            outline = points;
            try
            {
                Skin = new Mesh { name = "PH02 polygon" };
                Hull = new Mesh { name = "PH02 convex proxy" };
                Fill(Skin, points, false);
                Fill(Hull, points, true);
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

        private static readonly float[] Levels = { -1, -.93f, -.84f, -.81f, .81f, .84f, .93f, 1 };
        private static readonly int[] Colors = { 3, 1, 2, 0, 2, 1, 3 };

        private static void Fill(Mesh mesh, Corner[] points, bool proxy)
        {
            int bands = proxy ? 1 : Colors.Length;
            var vertices = new Vector3[points.Length*(6+4*bands)];
            var indices = new int[points.Length*(6+6*bands)];
            var uv = proxy ? null : new Vector2[vertices.Length];
            int v = 0, t = 0;
            for (int i = 0; i < points.Length; ++i)
            {
                var a = points[i];
                var b = points[(i+1)%points.Length];
                for (int side = -1; side <= 1; side += 2)
                {
                    indices[t++] = v;
                    indices[t++] = v+1;
                    indices[t++] = v+2;
                    vertices[v++] = new Vector3(0,side,0);
                    vertices[v++] = At(side > 0 ? a : b,side);
                    vertices[v++] = At(side > 0 ? b : a,side);
                    if (!proxy) for (int k = v-3; k < v; ++k) uv[k] = new Vector2(.125f,.5f);
                }
                for (int j = 0; j < bands; ++j)
                {
                    float low = proxy ? -1 : Levels[j], high = proxy ? 1 : Levels[j+1];
                    indices[t++] = v;
                    indices[t++] = v+1;
                    indices[t++] = v+2;
                    indices[t++] = v;
                    indices[t++] = v+2;
                    indices[t++] = v+3;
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
            if (!proxy) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private static Vector3 At(Corner p, float y) => new Vector3((float)p.X,y,(float)p.Z);
    }
}
