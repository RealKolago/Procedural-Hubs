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

        private void ViewControls()
        {
            var color=GUI.color;
            if(chartHover || viewDrag!=0) GUI.color=Color.cyan;
            string hint=viewDrag==1 ? "Rotating preview" : viewDrag==2 ? "Panning preview" :
                chartHover ? "Chart active" : "3D via chart";
            GUI.Label(new Rect(10,731,146,26),hint);
            GUI.color=color;
            GUI.Label(new Rect(158,731,440,26),"Left drag rotates   /   Right drag pans   /   Wheel zooms");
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
