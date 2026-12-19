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

        // The chart is an input surface. Leave the stock camera and the ship alone.
        private void ViewControls()
        {
            var area=new Rect(342,176,224,224);
            int id=GUIUtility.GetControlID(FocusType.Passive,area);
            var e=Event.current;
            bool over=area.Contains(e.mousePosition);
            var camera=EditorLogic.fetch.editorCamera;
            GUI.Label(new Rect(10,731,580,26),"3D via chart   /   Left drag rotates   /   Right drag pans   /   Wheel zooms");
            if(camera==null) return;
            if(over && e.type==EventType.MouseDown && e.button<=1 && GUIUtility.hotControl==0)
            {
                GUIUtility.hotControl=viewDrag=id;
                e.Use();
                return;
            }
            if(viewDrag!=0 && e.rawType==EventType.MouseUp)
            {
                if(GUIUtility.hotControl==viewDrag) GUIUtility.hotControl=0;
                viewDrag=0;
                e.Use();
                return;
            }
            if(over && e.type==EventType.ScrollWheel)
                viewZoom=Mathf.Clamp(viewZoom*Mathf.Exp(-.08f*e.delta.y),.05f,15f);
            else if(viewDrag!=0 && e.type==EventType.MouseDrag)
            {
                var t=camera.transform;
                if(e.button==0)
                    viewRotation=Quaternion.AngleAxis(-e.delta.x,t.up)*
                        Quaternion.AngleAxis(-e.delta.y,t.right)*viewRotation;
                else
                {
                    float depth=Vector3.Dot(viewPoint-t.position,t.forward);
                    float scale=2*depth*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)/600;
                    viewPoint+=(t.right*e.delta.x-t.up*e.delta.y)*scale;
                }
            }
            else return;
            anchor=Matrix4x4.TRS(viewPoint,viewRotation,Vector3.one*viewZoom);
            ghost?.Place(anchor);
            e.Use();
        }
    }
}
