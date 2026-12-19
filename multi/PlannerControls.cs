using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private int visibleRows,firstRow,fineField;
        private static readonly int[] increments={-100,-10,-1,1,10,100};
        private static readonly string[] steps={"-100","-10","-1","+1","+10","+100"};

        private void FineSteps()
        {
            if((visibleRows&(1<<fineField))==0) fineField=firstRow;
            bool count=fineField==1 || fineField==5 || fineField==10;
            GUI.Label(new Rect(10,433,310,26),titles[fineField]+(count ? "   /   count" : "   /   mm   (Shift + drag for fine control)"));
            for(int i=0;i<steps.Length;i++)
            {
                if(count && (i==0 || i==5)) continue;
                if(Button(10+i*52,464,50,steps[i]))
                    Change(fineField,values[fineField]+increments[i]);
            }
        }

        private Vector3 viewPoint;
        private Quaternion viewRotation;
        private float viewZoom=1;
        private int viewDrag;

        private float chartScale;
        private Vector2 lastPointer;
        private bool chartHover;

        // Reuse the built-in white texture for the outline and mouse glyphs.
        private static void Stroke(int x,int y,int w,int h)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);
        }

        private static void Gesture(int x,int button,string text)
        {
            const int y=436;
            var color=GUI.color;
            Stroke(x+2,y,12,1);
            Stroke(x,y+1,1,17);
            Stroke(x+15,y+1,1,17);
            Stroke(x+2,y+18,12,1);
            Stroke(x+1,y+9,14,1);
            GUI.color=Color.cyan;
            if(button==2) Stroke(x+7,y+2,2,6);
            else Stroke(x+(button==0 ? 2 : 9),y+2,5,6);
            GUI.color=color;
            GUI.Label(new Rect(x+18,y-4,66,26),text);
        }

        private void ViewControls()
        {
            if(Event.current.type!=EventType.Repaint) return;
            var color=GUI.color;
            bool active=chartHover || viewDrag!=0;
            GUI.color=active ? Color.cyan : new Color(.8f,.9f,1f,.55f);
            const int x=ChartBounds.X-1,y=ChartBounds.Y-1,n=ChartBounds.Side+2;
            Stroke(x,y,n,1);
            Stroke(x,y+n-1,n,1);
            Stroke(x,y,1,n);
            Stroke(x+n-1,y,1,n);
            GUI.color=active ? Color.cyan : color;
            string hint=viewDrag==1 ? "Rotating preview" : viewDrag==2 ? "Panning preview" :
                chartHover ? "Chart active" : "Drag on chart";
            GUI.Label(new Rect(335,402,131,26),"3D View Controls");
            GUI.Label(new Rect(466,402,131,26),hint);
            GUI.color=color;
            Gesture(336,0,"Rotate");
            Gesture(424,1,"Pan");
            Gesture(511,2,"Zoom");
        }

        // Sample once per frame outside GUI.Window. Only the ghost frame moves.
        private void Update()
        {
            chartHover=false;
            if(!plannerMode || !station || !show || shelf || historyOpen || fixes!=null ||
                exporting!=null || dragging || lostPointer || !Application.isFocused ||
                chartScale<=0 || ghost==null || !ghost.Available || !HighLogic.LoadedSceneIsEditor ||
                EditorLogic.fetch==null || EditorLogic.fetch.editorCamera==null)
            {
                viewDrag=0;
                return;
            }
            var raw=UnityEngine.Input.mousePosition;
            var point=new Vector2(raw.x,Screen.height-raw.y);
            chartHover=ChartBounds.Contains(point.x,point.y,window.x,window.y,chartScale);
            if(viewDrag!=0 && !UnityEngine.Input.GetMouseButton(viewDrag-1)) viewDrag=0;
            if(chartHover && viewDrag==0)
            {
                if(UnityEngine.Input.GetMouseButtonDown(0)) viewDrag=1;
                else if(UnityEngine.Input.GetMouseButtonDown(1)) viewDrag=2;
                lastPointer=point;
            }
            float wheel=chartHover ? UnityEngine.Input.mouseScrollDelta.y : 0;
            var delta=point-lastPointer;
            lastPointer=point;
            if(wheel==0 && (viewDrag==0 || delta.sqrMagnitude==0)) return;
            if(wheel!=0) viewZoom=Mathf.Clamp(viewZoom*Mathf.Exp(.16f*wheel),.05f,15f);
            var camera=EditorLogic.fetch.editorCamera;
            var t=camera.transform;
            if(viewDrag==1)
                viewRotation=Quaternion.AngleAxis(-delta.x*.6f,t.up)*
                    Quaternion.AngleAxis(-delta.y*.6f,t.right)*viewRotation;
            else if(viewDrag==2)
            {
                float depth=Vector3.Dot(viewPoint-t.position,t.forward);
                float scale=2*depth*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)/Mathf.Max(1,camera.pixelHeight);
                viewPoint+=(t.right*delta.x-t.up*delta.y)*scale;
            }
            anchor=Matrix4x4.TRS(viewPoint,viewRotation,Vector3.one*viewZoom);
            ghost.Place(anchor);
        }
    }
}
