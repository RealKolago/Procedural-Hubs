using System.Globalization;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One temporary window on the editor, never a GUI callback on each part.
    public sealed partial class HubEditor : MonoBehaviour
    {
        private PHMulti owner;
        private Layout displayed;
        private Rect window = new Rect(24, 80, 398, 560);
        private GUI.WindowFunction draw;
        private string lockKey, diameter, bearing, offset, countText, preview, status, metrics;
        private bool clearFocus, keyboardLocked, locked, geometry = true, ports = true, expert, details, show = true;
        private int selected, menu;
        private bool invalidAngle, shipChanged, rounding;
        private string edgeLabel, cornerLabel;
        private int edgeMax, cornerMax, portMax;
        private int armMin,armMax;
        private string armText, armHint, tubeLabel, portLabel, tip, topDegrees, bottomDegrees;
        private static readonly string[] Rates = { "0%", "10%", "25%", "50%", "75%", "100%" };
        private static readonly int[] Values = { 0, 100000, 250000, 500000, 750000, Spec.Full };
        private static readonly string[] Degrees = { "15 deg", "30 deg", "45 deg", "60 deg" };
        private bool transitions, mixedSides, dimensions;
        private Layout sizeView;
        private readonly string[] sizeText=new string[6];
        private Font overallFont;
        private string overallLabel="Overall";

        private string OverallLabel()
        {
            var font=GUI.skin.label.font ?? GUI.skin.font;
            if(font!=overallFont)
            {
                overallFont=font;
                overallLabel=font!=null && font.HasCharacter('\u2300') ? "Overall \u2300" :
                    font!=null && font.HasCharacter('\u00D8') ? "Overall \u00D8" : "Overall";
            }
            return overallLabel;
        }

        private static readonly string[] sizeNames={"Overall","Core","Side","Top","Bottom","Core height"};
        private static readonly string[] sizeIds={"PH02-overall","PH02-core","PH02-side","PH02-stubTop","PH02-stubBottom","PH02-height"};
        private string topText, bottomText;
        private string topAuto, bottomAuto;
        private Spec draft, initial;
        private Layout target;
        private readonly NumberEdit edit=new NumberEdit();
        private readonly GUIContent number=new GUIContent();
        private string activeField, heightHint, sideHint;
        private Rect fieldRect;
        private string jointLabel;
        private Vector3 shift;
        private Color tint;
        private Ghost ghost;
        private bool allowed;
        private static readonly string[] Fits = { "Compact", "Standard", "Spacious", "Manual" };
        private static readonly string[] Bodies = { "Cylinder", "Polygon", "Beveled Polygon", "Tubes" };
        private static readonly string[] Patterns = { "Regular", "L", "T", "Y", "Cross", "Ring Segment" };
        private static readonly string[] Controls = { "Sides", "Opening", "Branch", "Fork", "Axes", "Segments" };
        private string Label(int i) => draft.Mode == Pattern.Ring && i >= 2 && i <= 5 ?
            Spec.RingLabel(i) : labels[i];
        private readonly string[] labels = { "Top", "Bottom", "1", "2", "3", "4", "5", "6",
            "7", "8", "9", "10", "11", "12", "13", "14", "15", "16" };
        private readonly string[] presets = { "0.625", "1.25", "1.875", "2.5", "3.75", "5" };

        internal System.Action OnPlannerClosed;
        private bool plannerMode;
        private Matrix4x4 anchor;
        private Ghost NewGhost() => plannerMode ? new Ghost(null,anchor) : new Ghost(owner.part.transform,Matrix4x4.identity);

        // A world-space frame fixed on opening. No temporary Part or GameObject.
        private void CentrePreview()
        {
            var camera=EditorLogic.fetch.editorCamera;
            if(camera==null) { anchor=Matrix4x4.identity; return; }
            float span=station ? (plan.Diameter+plan.Width)*.001f : 12f;
            float depth=Mathf.Max(10f,span/Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
            var position=camera.ViewportToWorldPoint(new Vector3(.69f,.5f,depth));
            viewPoint=position;
            viewRotation=camera.transform.rotation*Quaternion.Euler(62,0,0);
            viewZoom=1;
            anchor=Matrix4x4.TRS(viewPoint,viewRotation,Vector3.one);
            ReleaseGhost();
        }

        internal static HubEditor Open(PHMulti hub)
        {
            var host = EditorLogic.fetch.gameObject;
            foreach(var existing in host.GetComponents<HubEditor>())
                if(existing.enabled) existing.Close();
            var ui=host.AddComponent<HubEditor>();
            ui.plannerMode=hub==null;
            ui.owner = hub;
            ui.draw = ui.Draw;
            ui.lockKey = "PH02-" + ui.GetInstanceID();
            ui.ReleaseGhost();
            ui.expert = false;
            if(ui.plannerMode)
            {
                ui.initial=Spec.Fresh;
                ui.initial.EnableStubs();
                ui.displayed=new Layout(ui.initial);
                ui.selected=2;
                ui.show=false;
                ui.Stage(ui.initial);
                ui.show=true;
                ui.BeginWorkspace();
                ui.station=true;
                ui.CentrePreview();
                ui.Replan();
            }
            else { ui.Sync(); ui.BeginWorkspace(); }
            ui.StartHistory();
            return ui;
        }

        private void OnEnable() => GameEvents.onEditorShipModified.Add(ShipModified);
        private void ShipModified(ShipConstruct ship) { shipChanged = true; }

        private void Sync(bool keepUnits=false)
        {
            displayed = owner.Current;
            selected = owner.Selected;
            // Show relative values on opening when reopening the editor.
            // Keep the explicit choice after Apply within this editor session.
            initial = displayed.Spec.Tubes || keepUnits || !string.IsNullOrEmpty(displayed.Spec.Station) ? displayed.Spec : displayed.WithRelative(true);
            Stage(initial);
        }

        private void Stage(Spec next, bool bodyChanged = false)
        {
            menu = 0;
            activeField=null;
            sizeView=null;
            draft = next;
            if (draft.Tubes)
            {
                expert=false; rounding=false; transitions=false;
            }
            if (!draft.Enabled(selected))
            {
                selected = 0;
                while (selected < Layout.Slots && !draft.Enabled(selected)) ++selected;
                if (selected == Layout.Slots) selected = 0;
            }
            offset = draft.Offset.ToString();
            topText = draft.TopMm.ToString();
            bottomText = draft.BottomMm.ToString();
            ReadPort();
            Evaluate(portGrew:true,bodyChanged:bodyChanged);
        }

        private void ReadPort()
        {
            armText = draft.LengthMm(selected).ToString();
            invalidAngle = false;
            diameter = (draft.Millimetres(selected)/1000m).ToString("0.###",CultureInfo.InvariantCulture);
            bearing = draft.Bearing(selected).ToString("0.##",CultureInfo.InvariantCulture);
        }

        private void ReleaseGhost()
        {
            ghost?.Dispose();
            ghost = null;
        }

        private void Invalid(string reason)
        {
            allowed = false;
            target = null;
            status = reason;
            tint = new Color(1,.38f,.34f);
            preview = "Edit blocked";
            metrics = "";
            ReleaseGhost();
        }

        private void Evaluate(bool portGrew = false, bool bodyChanged = false)
        {
            int value = draft.Mode == Pattern.Regular ? draft.Count : draft.Value;
            countText = Controls[(int)draft.Mode] + "  " + value +
                (draft.Mode == Pattern.Regular || draft.Mode == Pattern.Ring ? "" : " deg");
            jointLabel=Percent("Joint",draft.JointRate);
            tubeLabel = Percent("Corner",draft.RoundRate);
            string edgeName = draft.Split ? "Body" : "Both";
            edgeLabel = edgeName + " " + draft.EdgeMm + " mm";
            portLabel = "Port " + draft.PortMm + " mm";
            topDegrees = AngleText(draft.TopMm);
            bottomDegrees = AngleText(draft.BottomMm);
            mixedSides = false;
            if (!expert && selected>=2)
                for (int i=2;i<Layout.Slots;i++)
                    if (draft.Enabled(i) && draft.Millimetres(i)!=draft.Millimetres(selected))
                    { mixedSides=true; break; }
            int previousCorner = draft.CornerMm;
            cornerLabel = "Corner  " + draft.CornerMm + " mm";
            int parsed;
            if ((draft.TopMm > 0 && !ValidRise(topText)) || (draft.BottomMm > 0 && !ValidRise(bottomText)))
            { Invalid("Height must be 1 to 16000 mm"); return; }
            if (draft.Tubes && draft.LengthMm(selected)>0 &&
                (!Whole(armText,out parsed) || parsed!=draft.LengthMm(selected)))
            { Invalid("Check arm length or select Auto"); return; }
            if (!Whole(offset,out parsed) || parsed >= 360 || invalidAngle)
            { Invalid("Use whole degrees from 0 to 359"); return; }
            if (!Spec.TryDiameter(diameter,out parsed))
            { Invalid("Use 0.625 to 5 m in 0.001 m steps"); return; }
            try
            {
                target = new Layout(draft, portGrew, bodyChanged);
                if (draft.Tubes)
                {
                    if (target.Spec.LengthMm(selected)!=draft.LengthMm(selected))
                        armText=target.Spec.LengthMm(selected).ToString();
                    draft=target.Spec;
                    armMin=target.ArmMinimum(selected);
                    armMax=target.ArmMaximum(selected);
                    armHint="Min " + armMin + " mm";
                }
                if (draft.Stubs)
                {
                    sizeView=target;
                    sizeText[0]=target.SpanMm.ToString();
                    sizeText[1]=target.CoreMm.ToString();
                    sizeText[2]=(draft.SideTwice*.5m).ToString("0.#",CultureInfo.InvariantCulture);
                    sizeText[3]=draft.TopStub.ToString();
                    sizeText[4]=draft.BottomStub.ToString();
                    sizeText[5]=target.Spec.CoreHeightMm==0 ? target.MinimumHeightMm.ToString() : target.Spec.CoreHeightMm.ToString();
                    heightHint="Min " + target.MinimumHeightMm + " mm";
                    sideHint=draft.Blended && draft.Body==0 ?
                        (draft.JointRate==0 ? "Raise Joint to blend adjacent arms" : target.SaddleCount==0 ? "No saddle fits at this setting" : "Blended pairs: "+target.SaddleCount) :
                        target.SideConstraint==null ? "No side ports" :
                        string.Format("Side {0:0.#} / {1:0.#} mm  |  limit: {2}",
                            target.SideLimit*1000*draft.JointRate/Spec.Full,target.SideLimit*1000,target.SideConstraint);
                }
                topAuto = target.Top.RiseMm + " mm";
                bottomAuto = target.Bottom.RiseMm + " mm";
                if (draft.Relative)
                {
                    draft.EdgeMm = target.Spec.EdgeMm;
                    draft.CornerMm = target.Spec.CornerMm;
                    draft.PortMm = target.Spec.PortMm;
                    edgeLabel = Percent(edgeName,draft.EdgeRate);
                    portLabel = Percent("Port",draft.PortRate);
                    cornerLabel = Percent("Corner",draft.CornerRate);
                }
                else if (target.Spec.CornerMm != previousCorner)
                {
                    draft.CornerMm = target.Spec.CornerMm;
                    cornerLabel = "Corner  " + draft.CornerMm + " mm";
                }
                draft=target.Spec;
                portMax = target.EdgeBudget;
                edgeMax = target.MaxEdgeMm;
                cornerMax = target.MaxCornerMm;

            }
            catch (System.ArgumentException ex)
            {
                // A smaller body can invalidate a previously legal radius.
                var flat = draft;
                flat.EdgeMm = flat.CornerMm = flat.PortMm = 0;
                try
                {
                    var bounds = new Layout(flat);
                    portMax = bounds.EdgeBudget;
                    edgeMax = Mathf.Min(bounds.MaxEdgeMm, draft.Body == 0 ? bounds.MaxEdgeMm :
                        Mathf.Max(0,bounds.MaxCornerMm-draft.CornerMm));
                    cornerMax = Mathf.Max(0,bounds.MaxCornerMm-draft.EdgeMm);
                }
                catch (System.ArgumentException) { edgeMax = cornerMax = 0; }
                Invalid(ex.Message);
                return;
            }
            if(plannerMode)
            {
                allowed=false;
                preview="Planning only  /  Current craft unchanged";
                metrics="Use Generate station for direct craft export";
                status="Ready";
                tint=Color.white;
                if(!show) { ReleaseGhost(); return; }
                if(dragging)
                {
                    status="Release slider to refresh the 3D preview";
                    return;
                }
                try
                {
                    if(ghost==null) ghost=NewGhost();
                    if(!ghost.Available) { status="Overlay unavailable"; return; }
                    if(station && plan.Dock==0 && plan.Extra==0)
                        ghost.Station(new StationTree(plan));
                    else if(station)
                    {
                        ghost.WithGaps(plan);
                        status="Reserved gaps shown. Export needs Direct and Reserve 0.";
                    }
                    else { ghost.Single(target); status="Single part preview"; }
                }
                catch(System.ArgumentException ex) { ReleaseGhost(); status=ex.Message; }
                return;
            }
            int conflict;
            var error = owner.CheckEdit(target,out shift,out conflict);
            bool grows = target.TotalHeight > displayed.TotalHeight+.00001f || target.DisplayDiameter > displayed.DisplayDiameter+.00001f ||
                target.Top.Plane > displayed.Top.Plane+.00001f || target.Bottom.Plane > displayed.Bottom.Plane+.00001f || target.Radius > displayed.Radius+.00001f;
            bool changed = !draft.Equals(initial) && !draft.Equals(displayed.Spec);
            allowed = changed && error == null;
            tint = error != null ? new Color(1,.33f,.25f) : !changed ? Color.white :
                grows ? new Color(1,.69f,.16f) : new Color(.3f,1,.46f);
            preview = string.Format(draft.Tubes ? "Tube {1:F3} m   |   Arm {2:F3} m" : draft.Stubs ? "2R {0:F3} -> {1:F3} m   |   H {2:F3} m" : "Body {0:F3} -> {1:F3} m   |   Height {2:F3} m",
                displayed.DisplayDiameter,
                draft.Tubes ? target.Ports[selected].Diameter : target.DisplayDiameter,
                draft.Tubes ? target.Wall(selected) : target.TotalHeight);
            status = error ?? (changed ? grows ? "Body grows" : "Ready" : "Current") +
                (draft.Mode == Pattern.Ring ? "  /  " + draft.Interior.ToString("0.##") + " deg" : "") +
                (draft.Angles == "regular" ? "" : "  /  Custom");
            if (error == null && selected >= 2 && draft.Angles != "regular")
            {
                double gap = 360;
                int nearest = -1;
                for (int i = 2; i < Layout.Slots; ++i)
                {
                    if (i == selected || !draft.Enabled(i)) continue;
                    double diff = System.Math.Abs(draft.Bearing(selected)-draft.Bearing(i));
                    diff = System.Math.Min(diff,360-diff);
                    if (diff < gap) { gap = diff; nearest = i; }
                }
                if (nearest >= 0) status += string.Format("  /  Gap to {0}: {1:0.##} deg",Label(nearest),gap);
            }
            if (error == null && !draft.Relative && previousCorner != draft.CornerMm)
                status = "Corner reduced: " + previousCorner + " -> " + draft.CornerMm + " mm";
            metrics = string.Format("Ports {0} -> {1}    Mass / cost factor {2:F2} -> {3:F2}",
                PortCount(displayed.Spec),PortCount(draft),displayed.Factor,target.Factor);
            if (!show || !changed || (error != null && conflict < 0)) { ReleaseGhost(); return; }
            if (ghost == null) ghost = NewGhost();
            if (!ghost.Available) { status += " / Overlay unavailable"; return; }
            ghost.Set(displayed,target,shift,tint,conflict);
        }

        private static int PortCount(Spec s) => s.ActiveSides + (s.Axes&1) + (s.Axes>>1);

        private void Lock(bool value)
        {
            bool keyboard=value;
            if (locked == value && keyboard==keyboardLocked) return;
            keyboardLocked=keyboard;
            if (value) InputLockManager.SetControlLock(ControlTypes.EDITOR_LOCK | (keyboard ? ControlTypes.KEYBOARDINPUT : 0), lockKey);
            else InputLockManager.RemoveControlLock(lockKey);
            locked = value;
        }

        private void OnDisable()
        {
            GameEvents.onEditorShipModified.Remove(ShipModified);
            viewDrag=0;
            if(dragging && GUIUtility.hotControl==sliderId)
                GUIUtility.hotControl=0;
            Lock(false);
            ReleaseChart();
            OnPlannerClosed?.Invoke();
            OnPlannerClosed=null;
            ReleaseGhost();
        }

        internal void Close()
        {
            enabled = false;
            owner = null;
            displayed = null;
            Destroy(this);
        }

        private void OnGUI()
        {
            var editor = EditorLogic.fetch;
            if (!HighLogic.LoadedSceneIsEditor || editor == null || (!plannerMode && (owner == null ||
                owner.part == null || owner.Current == null || editor.ship == null ||
                !editor.ship.parts.Contains(owner.part))))
            {
                Close();
                return;
            }
            if (!plannerMode && displayed != owner.Current) { Sync(); BeginWorkspace(); StartHistory(); }
            else if (!plannerMode && exporting==null && shipChanged && (!station || !invalidPlan)) Evaluate();
            shipChanged = false;
            var matrix = GUI.matrix;
            try
            {

                int rows = !expert || draft.Mode == Pattern.Ring ? 1 : (draft.Count+7)/6;
                int radiusHeight=draft.Relative ? 64 : 32;
                window.height = 302 + (transitions ? 128 + (draft.Linked ? 1 : 2)*96 +
                    (draft.Split ? 2 : 1)*radiusHeight : 0) +
                    (rounding ? 96+(draft.Body==0 ? 32 : radiusHeight) : 0) +
                    (geometry ? 192 + (draft.Mode == Pattern.Ring ? 32 : 0) + (menu == 0 ? 0 : 64) : 0) +
                    (ports ? 128 + rows*30 + (expert && selected >= 2 ? 32 : 0) : 0) + (details ? 28 : 0);
                if (draft.Tubes) window.height += (geometry ? 64 : 0) - 64 + (ports ? 32 : 0);
                if (!draft.Tubes) window.height+=32+(dimensions ? 288 : 0);
                window.width=station || shelf ? 608 : 398;
                window.height=exporting!=null ? 405 : shelf ? 525 : station ? 755 : window.height+34;
                if(historyOpen) window.height=458;
                else if(fixes!=null) window.height=540;
                else if(!shelf && exporting==null) window.height+=42;
                float scale = Mathf.Min(Mathf.Min(Screen.height/Mathf.Max(1000f,window.height+24), Screen.width/(window.width+32)), 1.8f);
                chartScale=scale;
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                if (!plannerMode && exporting==null && Event.current.type == EventType.Repaint) Marker(editor.editorCamera, scale);
                window.x = Mathf.Clamp(window.x, 0, Screen.width/scale-window.width);
                window.y = Mathf.Clamp(window.y, 0, Screen.height/scale-window.height);
                bool inside = window.Contains(Event.current.mousePosition);
                var ev = Event.current;
                clearFocus |= !inside && ev.rawType == EventType.MouseDown;
                if(!dragging && inside && !shelf && exporting==null && fixes==null && activeField==null &&
                    ev.type==EventType.KeyDown && ev.control &&
                    (ev.keyCode==KeyCode.Z || ev.keyCode==KeyCode.Y))
                {
                    Navigate(history.Cursor+(ev.keyCode==KeyCode.Y || ev.shift ? 1 : -1));
                    ev.Use();
                }
                if(activeField!=null && ev.type==EventType.KeyDown) Key(ev);
                if (clearFocus && !inside) Lock(false);
                if(ev.type==EventType.Repaint)
                {
                    var color=GUI.color;
                    GUI.color=new Color(.065f,.08f,.095f,.9f);
                    GUI.DrawTexture(new Rect(window.x+2,window.y+2,window.width-4,window.height-4),Texture2D.whiteTexture);
                    GUI.color=color;
                }
                window = GUI.Window(GetInstanceID(), window, draw, "PH+S   /   Procedural Hubs and Stations");
                if (enabled) Lock(inside || activeField!=null || dragging || viewDrag!=0);
            }
            finally { GUI.matrix = matrix; }
        }

        private void Marker(Camera camera, float scale)
        {
            if (camera == null || target == null || !draft.Enabled(selected)) return;
            Port p = target.Ports[selected];
            var point = owner.part.transform.TransformPoint(PHMulti.Point(p));
            var pixel = camera.WorldToScreenPoint(point+shift);
            if (pixel.z <= 0) return;
            float x = pixel.x/scale, y = (Screen.height-pixel.y)/scale;
            var color = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x-12,y-3,24,6), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-3,y-12,6,24), Texture2D.whiteTexture);
            GUI.color = Color.cyan;
            GUI.DrawTexture(new Rect(x-11,y-1,22,2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x-1,y-11,2,22), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.Box(new Rect(x-32,y+13,64,24), Label(selected));
        }

        private bool Button(float x, int y, float width, string label, string help = null)
        {
            var rect = new Rect(x,y,width,27);
            if (help != null && Event.current.type == EventType.Repaint &&
                rect.Contains(Event.current.mousePosition)) tip = help;
            return GUI.Button(rect,label);
        }

        private string committed, committedText;

        private void Key(Event e)
        {
            switch(e.keyCode)
            {
                case KeyCode.Return: case KeyCode.KeypadEnter: case KeyCode.Tab: clearFocus=true; break;
                case KeyCode.Escape: activeField=null; break;
                case KeyCode.Home: edit.Move(0,e.shift); break;
                case KeyCode.End: edit.Move(edit.Text.Length,e.shift); break;
                case KeyCode.LeftArrow: edit.Arrow(-1,e.shift); break;
                case KeyCode.RightArrow: edit.Arrow(1,e.shift); break;
                case KeyCode.Delete: edit.Delete(false); break;
                case KeyCode.Backspace: edit.Delete(true); break;
                default:
                    if(e.control || e.command)
                    {
                        if(e.keyCode==KeyCode.A) { edit.Move(0,false); edit.Move(edit.Text.Length,true); }
                        if(e.keyCode==KeyCode.V) edit.Insert(GUIUtility.systemCopyBuffer);
                        if((e.keyCode==KeyCode.X || e.keyCode==KeyCode.C) && edit.Start!=edit.End)
                        {
                            GUIUtility.systemCopyBuffer=edit.Text.Substring(edit.Start,edit.End-edit.Start);
                            if(e.keyCode==KeyCode.X) edit.Delete(false);
                        }
                    }
                    // Unity may send separate key and character events for one digit.
                    else if(e.character>=' ') edit.Insert(e.character.ToString());
                    break;
            }
            e.Use();
        }

        private string Field(int y,string name,string text)
        {
            var rect=new Rect(127,y,90,27);
            var e=Event.current;
            var style=GUI.skin.textField;
            bool click=e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition);
            if(GUI.enabled && (click || (activeField==name && e.type==EventType.MouseDrag && e.button==0)))
            {
                bool start=activeField!=name;
                if(start) { activeField=name; edit.Begin(text); GUI.FocusControl(null); }
                number.text=edit.Text;
                edit.Move(style.GetCursorStringIndex(rect,number,e.mousePosition),!start && (!click || e.shift));
                if(e.clickCount==2) { edit.Move(0,false); edit.Move(edit.Text.Length,true); }
                e.Use();
            }
            bool focused=activeField==name;
            if(focused) fieldRect=rect;
            number.text=focused ? edit.Text : text;
            GUI.Box(rect,number,style);
            if(focused && e.type==EventType.Repaint)
            {
                float x=style.GetCursorPixelPosition(rect,number,edit.Cursor).x;
                float a=style.GetCursorPixelPosition(rect,number,edit.Anchor).x;
                var old=GUI.color;
                GUI.color=new Color(.2f,.8f,1,.35f);
                if(a!=x) GUI.DrawTexture(new Rect(Mathf.Min(a,x),y+4,Mathf.Abs(a-x),19),Texture2D.whiteTexture);
                GUI.color=Color.cyan;
                GUI.DrawTexture(new Rect(x,y+4,1,19),Texture2D.whiteTexture);
                GUI.color=old;
            }
            return committed==name ? committedText : text;
        }

        private static bool Whole(string input, out int value) =>
            int.TryParse(input,NumberStyles.None,CultureInfo.InvariantCulture,out value);

        private void DrawBody(int id)
        {
            tip = null;
            committed=null;
            if(activeField!=null && (clearFocus || (Event.current.rawType==EventType.MouseDown &&
                !fieldRect.Contains(Event.current.mousePosition))))
            {
                committed=activeField;
                committedText=edit.Text;
                activeField=null;
                int row=System.Array.IndexOf(sizeIds,committed);
                if(row>=0)
                {
                    if(committedText!=sizeText[row]) CommitSize(row,committedText);
                    else if(target==null) Evaluate();
                }
            }
            clearFocus=false;
            if (Button(window.width-44,3,35,"X")) { Close(); return; }
            if(exporting!=null){DrawExport();GUI.DragWindow(new Rect(0,0,550,30));return;}
            int y = 33;
            if(Pick(10,y,131,"Station editor",station && !shelf,
                "Plan linked ring segments, spokes and a hub."))
            { shelf=false; SwitchWorkspace(true); return; }
            if(Pick(145,y,160,"Standalone part editor",!station && !shelf,
                "Edit an independent part without changing the station plan."))
            { shelf=false; SwitchWorkspace(false); return; }
            if(Pick(309,y,79,"Presets",shelf))
            { ToggleShelf(); return; }
            if(station && !shelf)
            {
                GUI.enabled=!invalidPlan && target!=null && plan.Dock==0 && plan.Extra==0;
                bool generate=Button(395,y,201,"Generate station","Requires Direct connections and zero Reserve.");
                GUI.enabled=true;
                if(generate){PrepareStation();return;}
            }
            if(shelf) { DrawShelf(); GUI.DragWindow(new Rect(0,0,550,30)); return; }
            y+=34;
            bool nextShow = GUI.Toggle(new Rect(10,y,160,26),show,"Show Preview");
            if (nextShow != show)
            {
                show = nextShow;
                if (!show) ReleaseGhost();
                else if (target != null && (!station || !invalidPlan)) Evaluate();
            }
            if (Button(204,y,184,details ? "-   Details" : "+   Details")) details = !details;
            y += 32;
            if(station) DrawStation(ref y);
            else
            {
            if (Button(10,y,378,geometry ? "-   Layout" : "+   Layout")) geometry = !geometry;
            y += 32;
            if (geometry) DrawLayout(ref y);
            if (!draft.Tubes) DrawDimensions(ref y);
            if (Button(10,y,378,ports ? "-   Ports" : "+   Ports")) ports = !ports;
            y += 32;
            if (ports) DrawPorts(ref y);
            if (!draft.Tubes)
            {
                if (Button(10,y,378,rounding ? "-   Rounding" : "+   Rounding")) rounding = !rounding;
                y += 32;
                if (rounding)
                {
                    if(draft.Body==0)
                    {
                        if(Button(10,y,378,draft.Blended ? "Joint mode: Blended" : "Joint mode: Uniform",
                            "Blend close, equal side ports. Increase Joint and Side if no saddle fits."))
                        {
                            draft.Blended=!draft.Blended;
                            Evaluate();
                        }
                        y+=32;
                    }
                    RadiusRow(ref y,4);
                    GUI.Label(new Rect(10,y,378,26),sideHint);
                    y+=32;
                    if (draft.Body != 0) RadiusRow(ref y,2);
                }
                if (Button(10,y,378,transitions ? "-   Transitions" : "+   Transitions")) transitions = !transitions;
                y += 32;
                if (transitions)
                {
                    if (Button(10,y,378,draft.Relative ? "Units: percent (%)" : "Units: millimetres (mm)","Switch between relative rounding and fixed mm.") && target != null)
                    {
                        draft = target.WithRelative(!draft.Relative);
                        Evaluate();
                    }
                    y += 32;
                    if (Button(10,y,378,draft.Split ? "Link edges (copy Body)" : "Linked: Body + Port",
                        "Share strength and direction. Linking copies Body."))
                    {
                        draft.Modern = true;
                        if (draft.Split) draft.Couple();
                        else
                        {
                            draft.Split = true;
                            draft.PortMm = draft.EdgeMm;
                            draft.PortRate = draft.EdgeRate;
                        }
                        Evaluate();
                    }
                    y += 32;
                    if (Button(10,y,draft.Split ? 185 : 378,draft.BodyIn ? (draft.Split ? "Body: Inward" : "Both: Inward") :
                        draft.Split ? "Body: Outward" : "Both: Outward",
                        "Reverse the wall blend. Inward adds width."))
                    {
                        draft.Modern = true;
                        draft.BodyIn = !draft.BodyIn;
                        if (!draft.Split) draft.PortIn = draft.BodyIn;
                        Evaluate();
                    }
                    if (draft.Split && Button(202,y,186,draft.PortIn ? "Port: Inward" : "Port: Outward",
                        "Reverse the axial blend. Inward adds height."))
                    { draft.Modern=true; draft.PortIn=!draft.PortIn; Evaluate(); }
                    y += 32;
                    RadiusRow(ref y,0);
                    if (draft.Split) RadiusRow(ref y,1);
                    if (Button(10,y,378,draft.Linked ? "Linked: Top + Bottom" : "Link ends (copy Top)","Share the mode and value. Linking copies Top."))
                    {
                        draft.Modern = true;
                        draft.Linked = !draft.Linked;
                        if (draft.Linked) SetEnd(true,draft.TopMm);
                        else Evaluate();
                    }
                    y += 32;
                    EndRow(ref y,true);
                    if (!draft.Linked) EndRow(ref y,false);
                }
            }
            }
            GUI.Label(new Rect(10,y,window.width-20,25),preview);
            y += 25;
            if (details) { GUI.Label(new Rect(10,y,378,26),metrics); y += 28; }
            var old = GUI.contentColor;
            GUI.contentColor = tint;
            GUI.Label(new Rect(10,y,window.width-20,26),status);
            GUI.contentColor = old;
            y += 28;
            if (Button(10,y,112,"Reset","Preview default settings before applying."))
            {
                actionName="Reset";
                if(station) { plan=StationPlan.Default; Replan(); return; }
                var reset = Spec.Fresh;
                reset.EnableStubs();
                Stage(reset);
            }
            if (Button(127,y,120,"Cancel","Discard the draft and close the window.")) { Close(); return; }
            if(plannerMode && !station && Button(252,y,136,"Centre preview"))
            {
                CentrePreview();
                if(target!=null && (!station || !invalidPlan)) Evaluate();
            }
            GUI.enabled = allowed;
            if (!plannerMode && Button(252,y,136,"Apply","Apply the preview and move attached parts.") && allowed && target != null)
            {
                GUI.FocusControl(null);
                var candidate = target;
                owner.Edit(candidate);
                if (owner != null && owner.Current == candidate)
                {
                    owner.Select(selected);
                    Sync(true);
                    StartHistory();
                    if(station) Replan();
                }
                else if (owner != null) { status = owner.result; tint = Color.red; }
            }
            GUI.enabled = true;
            if (tip != null)
            {
                var mouse=Event.current.mousePosition;
                number.text=tip;
                var label=GUI.skin.label;
                float w=Mathf.Min(370,Mathf.Ceil(label.CalcSize(number).x)+2);
                float h=Mathf.Ceil(label.CalcHeight(number,w));
                float x=Mathf.Clamp(mouse.x-10,8,window.width-w-20);
                float pos=mouse.y+h+32>window.height ? mouse.y-h-14 : mouse.y+21;
                var box=new Rect(x,pos,w+12,h+6);
                var color = GUI.color;
                GUI.color = new Color(.05f,.08f,.1f,.98f);
                GUI.DrawTexture(box,Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(x+6,pos+3,w,h),number);
                GUI.color = color;
            }
            GUI.DragWindow(new Rect(0,0,350,30));
        }

        private void Choice(ref int y, int id, string label, string[] options, int index)
        {
            GUI.Label(new Rect(10,y,110,26),label);
            if (Button(127,y,225,options[index]) | Button(355,y,33,menu == id ? "^" : "v"))
                menu = menu == id ? 0 : id;
            y += 32;
            if (menu != id) return;
            for (int i = 0; i < options.Length; ++i)
            {
                if (!Button(10+128*(i%3),y+32*(i/3),122,options[i],
                    id==1 && i==3 ? "Equal pipes meet at the centre. All ports share one diameter." : null)) continue;
                var s = draft;
                if (id == 1) s=s.SelectBody(i);
                if (id == 2) s.Choose((Pattern)i);
                if (id == 3)
                {
                    s.Fit = (FitMode)(i+1);
                    s.ManualMm = s.Fit == FitMode.Manual ?
                        (s.Stubs ? Mathf.Max((target ?? displayed).MinimumMm,
                            Mathf.RoundToInt((target ?? displayed).Radius*2000)-(s.BodyIn && s.Sloped ? 2*s.EdgeMm : 0)) :
                            (target ?? displayed).MinimumMm) : 0;
                    if(s.Stubs && s.Fit==FitMode.Manual) dimensions=true;
                }
                Stage(s,bodyChanged:id == 1 && s.Body != draft.Body);
            }
            y += 32*((options.Length+2)/3);
        }

        private static bool ValidRise(string text)
        {
            int value;
            return Whole(text,out value) && value >= 1 && value <= 16000;
        }

        private void SetEnd(bool top,int value)
        {
            draft.Modern = true;
            draft.SetEnd(top,value);
            if (top || draft.Linked) topText = value.ToString();
            if (!top || draft.Linked) bottomText = value.ToString();
            Evaluate();
        }

        private void EndRow(ref int y,bool top)
        {
            int value = top ? draft.TopMm : draft.BottomMm;
            GUI.Label(new Rect(10,y,65,26),draft.Linked ? "Both" : top ? "Top" : "Bottom");
            if (Button(76,y,55,value==0 ? "[Flat]" : "Flat","Flat end without a slope.")) SetEnd(top,0);
            if (Button(135,y,69,value==-1 ? "[Auto]" : "Auto","Derive height from fit and port size.")) SetEnd(top,-1);
            if (Button(208,y,94,value < -1 ? "[Degrees]" : "Degrees","Keep the angle as diameters change."))
                SetEnd(top,value < -1 ? value : -450);
            if (Button(306,y,82,value>0 ? "[mm]" : "mm","Keep a fixed rise in millimetres."))
                SetEnd(top,value>0 ? value : value<0 && target!=null ?
                    (top ? target.Top.RiseMm : target.Bottom.RiseMm) : 250);
            y += 32;
            value = top ? draft.TopMm : draft.BottomMm;
            if (value > 0)
            {
                GUI.Label(new Rect(10,y,114,26),"Slope (mm)");
                string old = top ? topText : bottomText;
                string input = Field(y,top ? "PH02-top" : "PH02-bottom",old);
                if (input != old)
                {
                    if (top || draft.Linked) topText = input;
                    if (!top || draft.Linked) bottomText = input;
                    if (ValidRise(input)) { draft.Modern=true; draft.SetEnd(top,int.Parse(input,CultureInfo.InvariantCulture)); }
                    Evaluate();
                }
                float start = Mathf.Sqrt(value/16000f);
                float slide = Slider(new Rect(225,y+6,163,20),start,0,1);
                if (slide != start) SetEnd(top,Mathf.Max(1,Mathf.RoundToInt(slide*slide*16000)));
            }
            else if (value < -1)
            {
                GUI.Label(new Rect(10,y,92,26),top ? topDegrees : bottomDegrees);
                int next = Mathf.RoundToInt(Slider(new Rect(137,y+6,211,20),-value,10,850));
                if (Button(103,y,30,"-","Decrease angle by 0.1 degrees.")) next=Mathf.Max(10,-value-1);
                if (Button(354,y,34,"+","Increase angle by 0.1 degrees.")) next=Mathf.Min(850,-value+1);
                if (next != -value) SetEnd(top,-next);
                y += 32;
                for (int i=0;i<4;i++)
                    if (Button(10+i*96,y,90,Degrees[i],"Angle from the horizontal end plane."))
                        SetEnd(top,-150*(i+1));
            }
            else if (value < 0 && target != null)
                GUI.Label(new Rect(127,y,240,26),top ? topAuto : bottomAuto);
            y += 32;
        }

        private static string Percent(string label,int rate) =>
            label + " " + (rate/10000.0).ToString("0.#",CultureInfo.InvariantCulture) + "%";

        private static string AngleText(int value) =>
            (-value/10.0).ToString("0.0",CultureInfo.InvariantCulture)+" deg";

        private void RadiusRow(ref int y, int kind)
        {
            GUI.Label(new Rect(10,y,119,26),kind==4 ? jointLabel : kind==0 ? edgeLabel : kind==1 ? portLabel : kind==3 ? tubeLabel : cornerLabel);
            bool pct=draft.Relative;
            if (kind>=3) pct=true;
            int old=kind==4 ? draft.JointRate : kind==3 ? draft.RoundRate : pct ? (kind==0 ? draft.EdgeRate : kind==1 ? draft.PortRate : draft.CornerRate)
                        : (kind==0 ? draft.EdgeMm : kind==1 ? draft.PortMm : draft.CornerMm);
            int max=pct ? Spec.Full : kind==0 ? edgeMax : kind==1 ? portMax : cornerMax;
            int start=Mathf.Min(old,max), step=pct ? 1000 : 1;
            int next=Mathf.RoundToInt(Slider(new Rect(191,y+6,119,20),start,0,Mathf.Max(1,max)));
            if (next==start) next=old;
            else if (pct) next=Mathf.RoundToInt(next/1000f)*1000;
            if (Button(126,y,32,"--",pct ? "-1 percentage point" : "-10 mm")) next=old-10*step;
            if (Button(161,y,27,"-",pct ? "-0.1 percentage points" : "-1 mm")) next=old-step;
            if (Button(313,y,27,"+",pct ? "+0.1 percentage points" : "+1 mm")) next=old+step;
            if (Button(343,y,45,"++",pct ? "+1 percentage point" : "+10 mm")) next=old+10*step;
            y+=32;
            if (pct)
            {
                for (int i=0;i<Values.Length;++i)
                    if (Button(10+64*i,y,58,Rates[i],"Use this share of the available rounding.")) next=Values[i];
                y+=32;
            }
            if (next==old) return;
            next=Mathf.Clamp(next,0,max);
            if (kind!=2) draft.Modern=true;
            if (pct)
            {
                if (kind==4) draft.JointRate=next;
                else if (kind==3) { draft.Section=2; draft.TubeRate=next; }
                else if (kind==0) draft.EdgeRate=next;
                else if (kind==1) draft.PortRate=next;
                else draft.CornerRate=next;
            }
            else
            {
                if (kind==0) draft.EdgeMm=next;
                else if (kind==1) draft.PortMm=next;
                else draft.CornerMm=next;
            }
            Evaluate();
        }

        private void DrawDimensions(ref int y)
        {
            if(Button(10,y,252,dimensions ? "-   Dimensions (mm)" : "+   Dimensions (mm)",
                "Overall is twice the side node radius. Top and Bottom change height.")) dimensions=!dimensions;
            if(Button(268,y,120,"Auto Fit","Recover the draft with Compact fit and keep the ports."))
            {
                actionName="Auto Fit";
                var fit=draft;
                fit.Fit=FitMode.Compact;
                fit.ManualMm=0;
                Stage(fit,true);
                if(target==null && !fit.Relative)
                {
                    fit.EdgeMm=fit.CornerMm=fit.PortMm=0;
                    Stage(fit,true);
                    if(target!=null) status="Compact fit: fixed radii reset";
                }
            }
            y+=32;
            if(!dimensions) return;
            GUI.Label(new Rect(10,y,378,26),"Core and Side keep Overall fixed. Min: 100 mm");
            y+=32;
            for(int i=0;i<6;i++)
            {
                bool active=sizeView!=null && (i==5 || i==1 || (i<3 ? draft.ActiveSides>0 : draft.Enabled(i-3)));
                GUI.Label(new Rect(10,y,116,26),i==0 ? OverallLabel() : sizeNames[i]);
                if(active) SizeRow(i,y);
                else GUI.Label(new Rect(127,y,240,26),sizeView==null ? "Check layout" : "Off");
                y+=32;
            }
            if(Button(10,y,184,draft.CoreHeightMm==0 ? "[Auto height]" : "Auto height",
                "Use the minimum core height. Enter a value or drag to override. Slopes and extensions are separate."))
            { draft.CoreHeightMm=0; Evaluate(); }
            GUI.Label(new Rect(204,y,184,26),heightHint);
            y+=32;
            if(Button(10,y,184,draft.LinkStubs ? "Ends: linked" : "Ends: separate",
                "Link the extensions independently of slope settings."))
            {
                draft.LinkStubs=!draft.LinkStubs;
                if(draft.LinkStubs) draft.TopStub=draft.BottomStub=draft.Enabled(0)?draft.TopStub:draft.BottomStub;
                Evaluate();
            }
            if(Button(204,y,184,"150 mm defaults","Reset all extensions. Keep the current core."))
            { draft.EnableStubs(); Evaluate(); }
            y+=32;
        }

        private void SizeRow(int i,int y)
        {
            var l=sizeView;
            int value=i==0 ? l.SpanMm : i==1 ? l.CoreMm : i==2 ? l.Spec.SideTwice :
                i==3 ? l.Spec.TopStub : i==4 ? l.Spec.BottomStub : Mathf.Max(l.MinimumHeightMm,l.Spec.CoreHeightMm);
            int low=i==0 ? l.CoreMm+200 : i==1 ? l.MinimumMm : i==2 ? 200 : i==5 ? l.MinimumHeightMm : 100;
            int high=i==0 ? 32000 : i==1 ? Mathf.Min(l.MaximumMm,draft.ActiveSides>0 ? l.SpanMm-200 : 32000) :
                i==2 ? l.SpanMm-l.MinimumMm : i==5 ? 32000 : 16000;
            high=Mathf.Max(low,high);
            Field(y,sizeIds[i],sizeText[i]);
            float pos=high==low ? 0 : Mathf.Sqrt(Mathf.Clamp01((float)(value-low)/(high-low)));
            float next=Slider(new Rect(224,y+7,162,20),pos,0,1);
            if(next!=pos) SetSize(i,low+Mathf.RoundToInt((high-low)*next*next));
        }

        private void CommitSize(int row,string pendingSize)
        {
            int value;
            if(!Spec.TrySize(row,pendingSize,out value))
            {
                Invalid("Check mm. Side permits 0.5 mm steps.");
                return;
            }
            SetSize(row,value);
        }

        private void SetSize(int row,int value)
        {
            try
            {
                var proposed=sizeView.Dimension(row,value);
                var next=new Layout(proposed);
                draft=next.Spec;
                Evaluate();
            }
            catch(System.ArgumentException ex) { Invalid(ex.Message); }
        }

        private void DrawLayout(ref int y)
        {
            Choice(ref y,1,"Body",Bodies,draft.Tubes ? 3 : draft.Body);
            Choice(ref y,2,"Layout",Patterns,(int)draft.Mode);
            if (draft.Tubes)
            {
                GUI.Label(new Rect(10,y,378,26),"All tubes: 0% square to 100% round");
                y+=32;
                RadiusRow(ref y,3);
            }
            else
            {
                Choice(ref y,3,"Auto Fit",Fits,(int)draft.Fit-1);
            }
            bool ring = draft.Mode == Pattern.Ring;
            bool regular = draft.Mode == Pattern.Regular;
            int min = ring ? 3 : regular ? 0 : 1;
            int max = ring ? 64 : regular ? 16 : draft.Mode == Pattern.L ? 180 : 179;
            int value = regular ? draft.Count : draft.Value;
            GUI.Label(new Rect(10,y,124,27),countText);
            int next = value;
            if (Button(135,y,26,"-") && next > min) --next;
            next = Mathf.RoundToInt(Slider(new Rect(166,y+6,186,20),next,min,max));
            if (Button(360,y,28,"+") && next < max) ++next;
            if (next != value)
            {
                if (regular) draft.SetCount(next);
                else { draft.Value = next; draft.Angles = "regular"; }
                Stage(draft);
            }
            y += 32;
            if (ring)
            {
                if (Button(10,y,184,(draft.Branches&1) != 0 ? "Inner ON" : "Inner OFF"))
                { draft.Branches ^= 1; Stage(draft); }
                if (Button(200,y,188,(draft.Branches&2) != 0 ? "Outer ON" : "Outer OFF"))
                { draft.Branches ^= 2; Stage(draft); }
                y += 32;
            }
            if (Button(10,y,184,(draft.Axes&1) != 0 ? "Top ON" : "Top OFF"))
            { draft.Axes ^= 1; Stage(draft); }
            if (Button(200,y,188,(draft.Axes&2) != 0 ? "Bottom ON" : "Bottom OFF"))
            { draft.Axes ^= 2; Stage(draft); }
            y += 32;
            GUI.Label(new Rect(10,y,114,26),"Offset all (deg)");
            string angle = Field(y,"PH02-offset",offset);
            if (angle != offset)
            {
                offset = angle;
                int valueInDegrees;
                if (Whole(offset,out valueInDegrees) && valueInDegrees < 360)
                { draft.Offset = valueInDegrees; ReadPort(); Evaluate(); }
                else Invalid("Use whole degrees from 0 to 359");
            }
            if (Button(222,y,166,"Zero offset")) { draft.Offset = 0; Stage(draft); }
            y += 32;
        }

        private void ResizePort(int mm, bool all = false, bool typed = false)
        {
            bool grew = draft.Resize(selected,mm,all,!expert && selected>=2);
            if (draft.Tubes) armText=draft.LengthMm(selected).ToString();
            if (!typed) diameter = (mm/1000m).ToString("0.###",CultureInfo.InvariantCulture);
            Evaluate(grew);
        }

        private void ChangeArm(int length)
        {
            draft.SetLength(selected,length);
            armText=length.ToString();
            Evaluate();
        }

        private void DrawArm(ref int y)
        {
            int length=draft.LengthMm(selected);
            var view=target;
            GUI.Label(new Rect(10,y,110,26),"Length (mm)");
            if (Button(127,y,90,length==0 ? "[Auto]" : "Auto",
                "Use the shortest arm that clears the joint."))
                ChangeArm(0);
            if (Button(222,y,166,length==0 ? "Manual" : "[Manual]",
                "Measure from the centre to the attachment plane.") && view!=null)
                ChangeArm(Mathf.RoundToInt(view.Wall(selected)*1000));
            y+=32;
            if (view==null && length==0) { y+=32; return; }
            GUI.Label(new Rect(10,y,115,26),armHint);
            int min=armMin;
            int max=armMax;
            if (length==0)
            {
                GUI.Label(new Rect(127,y,240,26),"Automatic length");
            }
            else
            {
                string input=Field(y,"PH02-arm",armText);
                if (input!=armText)
                {
                    armText=input;
                    int mm;
                    if (Whole(input,out mm) && mm>=min && mm<=max)
                        ChangeArm(mm);
                    else Invalid("Length outside available range");
                }
                float start=Mathf.Clamp(length,min,max);
                float slide=Slider(new Rect(224,y+6,164,20),start,min,Mathf.Max(min+1,max));
                if (slide!=start) ChangeArm(Mathf.Clamp(Mathf.RoundToInt(slide),min,max));
            }
            y+=32;
        }

        private void DrawPorts(ref int y)
        {
            int shown = !expert ? 3 : draft.Mode == Pattern.Ring ? 6 : draft.Count+2;
            for (int i = 0; i < shown; ++i)
            {
                bool group = !expert && i==2;
                GUI.enabled = group ? draft.ActiveSides>0 : draft.Enabled(i);
                bool active = group ? selected>=2 : selected==i;
                var rect = new Rect(10+(expert ? 64 : 128)*(i%6),y+30*(i/6),expert ? 58 : 122,27);
                if (group && rect.Contains(Event.current.mousePosition))
                    tip="Set the diameter of all enabled side ports.";
                if (GUI.Toggle(rect,active,group ? "Side" : Label(i),GUI.skin.button) && !active)
                { GUI.FocusControl(null); selected = i; Stage(draft); }
            }
            GUI.enabled = draft.Enabled(selected);
            y += 30*((shown+5)/6);
            for (int i = 0; i < presets.Length; ++i)
                if (Button(10+64*i,y,58,presets[i])) ResizePort(Layout.Diameters[i]);
            y += 32;
            GUI.Label(new Rect(10,y,114,26),mixedSides ? "Mixed (m)" : draft.Tubes && draft.RoundRate<Spec.Full ? "Width (m)" : "Diameter (m)");
            string input = Field(y,"PH02-diameter",diameter);
            int mm;
            if (input != diameter)
            {
                diameter = input;
                if (Spec.TryDiameter(input,out mm)) ResizePort(mm,typed:true);
                else Invalid("Use 0.625 to 5 m in 0.001 m steps");
            }
            if (Button(222,y,80,"Set all","Copy this diameter to every port including Top and Bottom.") && Spec.TryDiameter(diameter,out mm))
                ResizePort(mm,all:true);
            if (Button(307,y,81,"1.25 m")) ResizePort(1250);
            y += 32;
            GUI.enabled = true;
            if (draft.Tubes) { DrawArm(ref y); return; }
            if (Button(10,y,378,expert ? "-   Expert ports" : "+   Expert ports",
                "Select individual side ports and adjust bearings."))
            { expert = !expert; ReadPort(); Evaluate(); }
            y += 32;
            if (!expert || selected < 2) return;
            GUI.Label(new Rect(10,y,115,26),"One side (deg)");
            string angle = Field(y,"PH02-angle",bearing);
            if (angle != bearing)
            {
                bearing = angle;
                int degrees;
                invalidAngle = !Whole(angle,out degrees) || degrees >= 360;
                if (!invalidAngle)
                { draft.SetBearing(selected,degrees); Evaluate(); }
                else Invalid("Use whole degrees from 0 to 359");
            }
            if (Button(222,y,166,"Use template angle"))
            { draft.SetBearing(selected,null); Stage(draft); }
            y += 32;
        }
    }
}
