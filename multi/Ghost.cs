using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProceduralHubs.Multi
{
    // One window-owned overlay. Rebuild local vertices on draft changes only.
    // No GameObjects, scene meshes, nodes, colliders or physics for the draft.
    internal sealed class Ghost : IDisposable
    {
        private readonly List<Vector3> faces = new List<Vector3>(1024);
        private readonly List<Vector3> edges = new List<Vector3>(512);
        private readonly Vector3[] bridgeRow=new Vector3[2*BodyMeshes.Row];
        private readonly Material ink;
        private readonly Transform root;
        private Vector3 shift;
        private float refreshAfter;
        private Layout pendingLive, pendingDraft;
        private Vector3 pendingDelta;
        private Color pendingColor;
        private int pendingConflict;
        private Color tint;
        public bool Available => ink != null;

        private Matrix4x4 anchor;
        internal void Place(Matrix4x4 frame) { if(independent) anchor=frame; }
        private readonly bool independent;
        public Ghost(Transform root, Matrix4x4 anchor)
        {
            this.root = root;
            this.anchor=anchor;
            independent=root==null;
            var shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null || !shader.isSupported) return;
            ink = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            ink.SetInt("_SrcBlend",(int)BlendMode.SrcAlpha);
            ink.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            ink.SetInt("_Cull",(int)CullMode.Off);
            ink.SetInt("_ZWrite",0);
            ink.SetInt("_ZTest",(int)CompareFunction.Always);
            Camera.onPostRender += Render;
        }

        public void Dispose()
        {
            Camera.onPostRender -= Render;
            if (ink != null) UnityEngine.Object.Destroy(ink);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
            faces.Add(c); faces.Add(d); faces.Add(a);
            edges.Add(a); edges.Add(b); edges.Add(c); edges.Add(d);
        }

        private static Vector3 Point(Layout l, int i)
        {
            if (l.OutlinePoints == null)
            {
                double a = i*Math.PI/16;
                return new Vector3((float)Math.Sin(a),0,(float)Math.Cos(a))*l.Radius;
            }
            var p = l.OutlinePoints[i];
            return new Vector3((float)p.X,0,(float)p.Z)*l.Radius;
        }

        private void RoundedShell(Layout l)
        {
            var profile = l.Profile;
            int last = profile.Bands;
            var scale = new Vector3(l.Radius,l.HalfHeight,l.Radius);
            for (int i=0; i<profile.Count; ++i)
            {
                int next=(i+1)%profile.Count;
                var a=Vector3.Scale(profile.Point(i,0),scale);
                var b=Vector3.Scale(profile.Point(next,0),scale);
                faces.Add(Vector3.down*l.Bottom.Plane); faces.Add(b); faces.Add(a);
                edges.Add(a); edges.Add(b);
                // Skip the flat texture bands. Trace just the end contours and belt.
                for (int j=0; j<last;)
                {
                    j = j==profile.Low ? profile.High : j+1;
                    var c=Vector3.Scale(profile.Point(next,j),scale);
                    var d=Vector3.Scale(profile.Point(i,j),scale);
                    faces.Add(a); faces.Add(b); faces.Add(c);
                    faces.Add(c); faces.Add(d); faces.Add(a);
                    if (j==last || j==profile.Low || j==profile.High)
                    { edges.Add(c); edges.Add(d); }
                    if (j==profile.High && l.Spec.Body!=0) { edges.Add(a); edges.Add(d); }
                    a=d; b=c;
                }
                faces.Add(Vector3.up*l.Top.Plane); faces.Add(a); faces.Add(b);
            }
        }

        private void Shell(Layout l)
        {
            if (l.Spec.Tubes)
            {
                TubeMesh.Preview(l,faces,edges);
                return;
            }
            if (l.Profile != null) { RoundedShell(l); return; }
            int n = l.OutlinePoints == null ? 32 : l.OutlinePoints.Length;
            Vector3 h = Vector3.up*l.HalfHeight;
            for (int i = 0; i < n; ++i)
            {
                Vector3 a = Point(l,i), b = Point(l,(i+1)%n);
                Quad(a-h,b-h,b+h,a+h);
                faces.Add(h); faces.Add(a+h); faces.Add(b+h);
                faces.Add(-h); faces.Add(a-h); faces.Add(b-h);
                if (l.OutlinePoints != null) { edges.Add(a-h); edges.Add(a+h); }
            }
        }

        private void Seat(Layout l,Port p)
        {
            float rear=BodyMeshes.Back(l,p);
            var centre=new Vector3(p.X*p.Reach,p.Y*p.Reach,p.Z*p.Reach);
            var a=BodyMeshes.Rim(p,0,p.Reach);
            var back=p;
            back.Diameter+=2*p.Blend;
            var b=BodyMeshes.Rim(back,0,rear);
            for(int i=1;i<=BodyMeshes.Segments;i++)
            {
                var c=BodyMeshes.Rim(p,i%BodyMeshes.Segments,p.Reach);
                back.Diameter=p.Diameter+2*BodyMeshes.JointRadius(p,i%BodyMeshes.Segments);
                var d=BodyMeshes.Rim(back,i%BodyMeshes.Segments,rear);
                faces.Add(centre); faces.Add(a); faces.Add(c);
                var left=a; var right=c;
                if(p.Blend>0)
                    for(int j=0;j<=BodyMeshes.JointSteps;j++)
                    {
                        var x=BodyMeshes.Joint(l,p,i-1,j);
                        var y=BodyMeshes.Joint(l,p,i%BodyMeshes.Segments,j);
                        faces.Add(left); faces.Add(x); faces.Add(right);
                        faces.Add(right); faces.Add(x); faces.Add(y);
                        left=x; right=y;
                    }
                faces.Add(left); faces.Add(b); faces.Add(right);
                faces.Add(right); faces.Add(b); faces.Add(d);
                edges.Add(a); edges.Add(c);
                a=c; b=d;
            }
        }

        private void NodeOutline(Port p)
        {
            var n = new Vector3(p.X,p.Y,p.Z);
            var u = p.Y == 0 ? Vector3.up : Vector3.forward;
            var v = Vector3.Cross(n,u);
            var front = PHMulti.Point(p);
            Vector3 a = u*(.5f*p.Diameter);
            for (int i = 1; i <= 16; ++i)
            {
                double angle = i*Math.PI/8;
                var b = (u*(float)Math.Cos(angle)+v*(float)Math.Sin(angle))*(.5f*p.Diameter);
                edges.Add(front+a); edges.Add(front+b);
                a = b;
            }
        }

        public void Set(Layout live, Layout draft, Vector3 delta, Color color, int conflict)
        {
            pendingLive = live;
            pendingDraft = draft;
            pendingDelta = delta;
            pendingColor = color;
            pendingConflict = conflict;
            if (conflict >= 0 || Time.realtimeSinceStartup >= refreshAfter) Refresh();
        }

        private void Refresh()
        {
            var live = pendingLive;
            var draft = pendingDraft;
            var conflict = pendingConflict;
            var delta = pendingDelta;
            var color = pendingColor;
            pendingLive = pendingDraft = null;
            refreshAfter = Time.realtimeSinceStartup + .05f;
            faces.Clear();
            edges.Clear();
            tint = color;
            shift = delta;
            if (conflict >= 0)
            {
                shift = Vector3.zero;
                NodeOutline(live.Ports[conflict]);
                return;
            }
            if (draft == null) return;
            bool shell = live.Spec.Station!=draft.Spec.Station || live.Spec.Blended!=draft.Spec.Blended || live.Spec.JointRate!=draft.Spec.JointRate || live.Spec.SideTwice!=draft.Spec.SideTwice || live.Spec.TopStub!=draft.Spec.TopStub ||
                live.Spec.BottomStub!=draft.Spec.BottomStub || live.UpperWall!=draft.UpperWall || live.LowerWall!=draft.LowerWall ||
                (draft.Spec.Tubes && live.Spec.Sizes!=draft.Spec.Sizes) ||
                live.Spec.Section!=draft.Spec.Section || live.Spec.TubeRate!=draft.Spec.TubeRate ||
                live.Spec.Tubes!=draft.Spec.Tubes || live.Spec.Axes!=draft.Spec.Axes || live.Top.Plane != draft.Top.Plane || live.Bottom.Plane != draft.Bottom.Plane ||
                !live.Top.Equals(draft.Top) || !live.Bottom.Equals(draft.Bottom) ||
                live.Spec.EdgeMm != draft.Spec.EdgeMm || live.Spec.CornerMm != draft.Spec.CornerMm ||
                live.Radius != draft.Radius || live.HalfHeight != draft.HalfHeight ||
                live.Spec.Body != draft.Spec.Body || delta != Vector3.zero ||
                ((draft.Spec.Body != 0 || draft.Spec.Tubes) && (live.Spec.Angles != draft.Spec.Angles ||
                live.Spec.Offset != draft.Spec.Offset || live.Spec.Mode != draft.Spec.Mode ||
                live.Spec.Value != draft.Spec.Value || live.Spec.Count != draft.Spec.Count ||
                live.Spec.Branches != draft.Spec.Branches));
            if (shell) Shell(draft);
            if(draft.SaddleCount>0)
            {
                int width=BodyMeshes.Row;
                for(int pair=0;pair<draft.SaddleCount;pair++)
                for(int j=0;j<BodyMeshes.Rows;j++)
                {
                    int current=(j%2)*width, previous=width-current;
                    BodyMeshes.BridgeRow(draft,draft.Saddles[pair],j,bridgeRow,current,null);
                    if(j==0) continue;
                    for(int i=0;i<width-1;i++)
                    {
                        int a=previous+i,b=current+i;
                        faces.Add(bridgeRow[a]); faces.Add(bridgeRow[a+1]); faces.Add(bridgeRow[b]);
                        faces.Add(bridgeRow[b]); faces.Add(bridgeRow[a+1]); faces.Add(bridgeRow[b+1]);
                    }
                }
            }
            if (draft.Spec.Tubes && shell) return; // Tube preview includes the actual end outlines.
            for (int i = 0; i < Layout.Slots; ++i)
            {
                var a = live.Ports[i];
                var b = draft.Ports[i];
                if (b.Enabled && (shell || !live.KeepsConnection(draft,i) ||
                    a.Diameter != b.Diameter || a.Reach != b.Reach))
                {
                    if (BodyMeshes.NeedsSeat(draft,i)) Seat(draft,b);
                    else NodeOutline(b);
                }
                else if (a.Enabled && !b.Enabled && !shell) NodeOutline(a);
            }
        }

        // Build one overlay on demand, reusing the same part profiles as the draft.
        internal void Single(Layout shape)
        {
            faces.Clear();
            edges.Clear();
            tint=Color.cyan;
            Shell(shape);
            for(int i=0;i<Layout.Slots;i++)
                if(shape.Ports[i].Enabled && BodyMeshes.NeedsSeat(shape,i))
                    Seat(shape,shape.Ports[i]);
        }

        internal void Station(StationTree tree)
        {
            faces.Clear();edges.Clear();pendingLive=pendingDraft=null;
            shift=Vector3.zero;tint=Color.cyan;
            foreach(var item in tree.Parts) AddShape(item.Shape,item.Yaw,item.X,item.Z);
        }

        // A plan with gaps has no connected KSP tree. Keep this visual only.
        internal void WithGaps(StationPlan p)
        {
            Single(new Layout(p.Part(StationPlan.Hub)));
            var spoke=new Layout(p.Part(StationPlan.Spoke));
            var ring=new Layout(p.Part(StationPlan.Ring));
            int span=p.Segments/p.Spokes;
            var plain=span>1 ? new Layout(p.Part(StationPlan.Plain)) : null;
            for(int i=0;i<p.Segments;i++)
            {
                double a=2*i*p.HalfAngle,x=Math.Sin(a),z=Math.Cos(a);
                bool branch=i%span==0;
                AddShape(branch ? ring : plain,a+Math.PI,x*p.Diameter*.0005,z*p.Diameter*.0005);
                if(!branch) continue;
                for(int j=0;j<p.Pieces;j++)
                {
                    double distance=p.SpokeCentreMm(j)*.001;
                    AddShape(spoke,a,x*distance,z*distance);
                }
            }
        }

        private void AddShape(Layout shape,double yaw,double x,double z)
        {
            int f=faces.Count,e=edges.Count;
            Shell(shape);
            for(int i=0;i<Layout.Slots;i++)
                if(shape.Ports[i].Enabled && BodyMeshes.NeedsSeat(shape,i))
                    Seat(shape,shape.Ports[i]);
            var q=Quaternion.AngleAxis((float)yaw*Mathf.Rad2Deg,Vector3.up);
            var pos=new Vector3((float)x,0,(float)z);
            for(int i=f;i<faces.Count;i++)faces[i]=pos+q*faces[i];
            for(int i=e;i<edges.Count;i++)edges[i]=pos+q*edges[i];
        }

        private void Render(Camera camera)
        {
            if ((!independent && root == null) || ink == null || !HighLogic.LoadedSceneIsEditor ||
                EditorLogic.fetch == null || camera != EditorLogic.fetch.editorCamera) return;
            if (pendingLive != null && Time.realtimeSinceStartup >= refreshAfter) Refresh();
            if ((faces.Count == 0 && edges.Count == 0) || !ink.SetPass(0)) return;
            GL.PushMatrix();
            try
            {
                GL.modelview = camera.worldToCameraMatrix;
                GL.LoadProjectionMatrix(camera.projectionMatrix);
                GL.MultMatrix(Matrix4x4.Translate(shift)*(independent ? anchor : root.localToWorldMatrix));
                Draw(faces,GL.TRIANGLES,.115f);
                Draw(edges,GL.LINES,.94f);
            }
            finally { GL.PopMatrix(); }
        }

        private void Draw(List<Vector3> points, int mode, float alpha)
        {
            GL.Begin(mode);
            try
            {
                GL.Color(new Color(tint.r,tint.g,tint.b,alpha));
                for (int i = 0; i < points.Count; ++i) GL.Vertex(points[i]);
            }
            finally { GL.End(); }
        }
    }
}
