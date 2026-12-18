using UnityEngine;

namespace ProceduralHubs.Multi
{
    public sealed partial class HubEditor
    {
        private struct Snapshot
        {
            internal StationPlan Plan;
            internal Spec Solo;
            internal bool Station;
            internal int Slot,Role,Page,Locks;
            internal string Offset,Diameter,Bearing,Top,Bottom,Arm,Error;
            internal bool Angle;
        }

        private DraftHistory<Snapshot> history;
        private Snapshot dragStart;
        private bool dragging,historyOpen,navigating;
        private string actionName;
        private Vector2 historyScroll;
        private int locks;

        private void StartHistory()
        {
            int limit=100;
            var settings=GameDatabase.Instance.GetConfigNodes("PH_PLANNER");
            int configured;
            if(settings!=null && settings.Length>0 && int.TryParse(settings[0].GetValue("historyLimit"),out configured))
                limit=configured;
            history=new DraftHistory<Snapshot>(limit);
            dragging=historyOpen=false;
            fixes=null;
        }

        private Snapshot Capture()
        {
            return new Snapshot { Plan=plan,Solo=station?solo:draft,Station=station,
                Slot=station?soloSlot:selected,Role=role,Page=page,Locks=locks,
                Offset=offset,Diameter=diameter,Bearing=bearing,Top=topText,Bottom=bottomText,
                Arm=armText,Angle=invalidAngle,Error=!station && target==null?status:null };
        }

        private void Navigate(int step)
        {
            if(step<0 || step>history.Count || step==history.Cursor) return;
            navigating=true;
            historyOpen=dragging=shelf=false;
            activeField=null;
            GUI.FocusControl(null);
            var state=history.Move(step);
            plan=state.Plan; solo=state.Solo; soloSlot=state.Slot;
            station=state.Station; role=state.Role; page=state.Page; locks=state.Locks;
            if(station) Replan();
            else
            {
                selected=soloSlot;
                Stage(solo);
                if(state.Error!=null)
                {
                    draft=solo;
                    offset=state.Offset; diameter=state.Diameter; bearing=state.Bearing;
                    topText=state.Top; bottomText=state.Bottom; armText=state.Arm;
                    invalidAngle=state.Angle;
                    Invalid(state.Error);
                }
            }
        }

        private void Record(Snapshot before)
        {
            var after=Capture();
            if(before.Station!=after.Station && actionName==null) return;
            bool invalidText=!before.Station && !after.Station &&
                (before.Error!=null || after.Error!=null) &&
                (before.Error!=after.Error || before.Offset!=after.Offset ||
                 before.Diameter!=after.Diameter || before.Bearing!=after.Bearing ||
                 before.Arm!=after.Arm || before.Top!=after.Top || before.Bottom!=after.Bottom);
            bool geometry=!before.Plan.Equals(after.Plan) || !before.Solo.Equals(after.Solo);
            if(!geometry && before.Locks==after.Locks && !invalidText) return;
            string label=actionName;
            if(label==null && before.Locks!=after.Locks) label="Parameter lock";
            if(label==null && after.Station)
            {
                label="Docking";
                for(int i=0;i<titles.Length;i++)
                {
                    int a=PlannerRules.Value(before.Plan,i),b=PlannerRules.Value(after.Plan,i);
                    if(a!=b) { label=titles[i]+"   "+a+" -> "+b; break; }
                }
            }
            history.Push(before,after,label ?? "Part geometry");
        }

        private bool sliderGrabbed;

        private float Slider(Rect area,float value,float min,float max)
        {
            int old=GUIUtility.hotControl;
            float next=GUI.HorizontalSlider(area,value,min,max);
            if(Event.current.rawType==EventType.MouseDown && old!=GUIUtility.hotControl)
                sliderGrabbed=true;
            return next;
        }

        private void Draw(int id)
        {
            var type=Event.current.rawType;
            bool input=type==EventType.MouseDown || type==EventType.MouseDrag ||
                type==EventType.MouseUp || type==EventType.KeyDown;
            var before=input ? Capture() : default(Snapshot);
            var current=history;
            navigating=sliderGrabbed=false;
            actionName=null;
            if((historyOpen || fixes!=null) && Button(window.width-44,3,35,"X")) { Close(); return; }
            if(historyOpen) { DrawHistory(); return; }
            if(fixes!=null) DrawFixes();
            else
            {
                if(!shelf && exporting==null)
                {
                    int y=(int)window.height-35;
                    GUI.enabled=history.Cursor>0;
                    if(Button(10,y,94,"Undo")) { GUI.enabled=true; Navigate(history.Cursor-1); return; }
                    GUI.enabled=history.Cursor<history.Count;
                    if(Button(110,y,94,"Redo")) { GUI.enabled=true; Navigate(history.Cursor+1); return; }
                    GUI.enabled=true;
                    if(Button(210,y,178,"History"))
                    {
                        historyOpen=true;
                        historyScroll.y=Mathf.Max(0,history.Cursor*31-180);
                        return;
                    }
                }
                DrawBody(id);
            }
            if(!enabled || !input || navigating || current!=history) return;
            // Only a captured slider groups mouse events. Buttons fire on release.
            if(type==EventType.MouseDown && sliderGrabbed)
            { dragStart=before; dragging=true; }
            if(dragging && type==EventType.MouseDrag) return;
            if(dragging && type==EventType.MouseDown) return;
            if(dragging && type==EventType.MouseUp)
            {
                before=dragStart;
                dragging=false;
                if(plannerMode && show && target!=null && (!station || !invalidPlan)) Evaluate();
            }
            Record(before);
        }

        private void DrawHistory()
        {
            GUI.Label(new Rect(10,33,370,28),"Draft history   /   Select a step to restore");
            historyScroll=GUI.BeginScrollView(new Rect(10,66,375,338),historyScroll,
                new Rect(0,0,350,(history.Count+1)*31));
            int first=Mathf.Max(0,(int)historyScroll.y/31),jump=-1;
            for(int i=first;i<=Mathf.Min(first+12,history.Count);i++)
                if(Pick(0,31*i,346,history.Title(i),i==history.Cursor)) jump=i;
            GUI.EndScrollView();
            if(jump>=0) { historyOpen=false; Navigate(jump); }
            if(Button(10,414,375,"Back")) historyOpen=false;
            GUI.DragWindow(new Rect(0,0,350,30));
        }
    }
}
