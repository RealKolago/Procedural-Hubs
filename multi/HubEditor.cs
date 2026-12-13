using System.Globalization;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    // One temporary window on the editor, never a GUI callback on each part.
    public sealed class HubEditor : MonoBehaviour
    {
        private PHMulti owner;
        private Layout displayed;
        private Rect window = new Rect(24, 80, 398, 560);
        private GUI.WindowFunction draw;
        private string lockKey, diameter, bearing, offset, countText, layoutText;
        private bool clearFocus, typing, locked, geometry = true, ports = true, menu, confirm;
        private int pending;
        private AnglePlan anglePlan;
        private bool approveGrowth;
        private readonly string[] labels = { "Top", "Bottom", "1", "2", "3", "4", "5", "6",
            "7", "8", "9", "10", "11", "12", "13", "14", "15", "16" };
        private readonly string[] presets = { "0.625", "1.25", "1.875", "2.5", "3.75", "5" };

        internal static void Open(PHMulti hub)
        {
            var host = EditorLogic.fetch.gameObject;
            var ui = host.GetComponent<HubEditor>();
            if (ui == null || !ui.enabled) ui = host.AddComponent<HubEditor>();
            ui.owner = hub;
            ui.draw = ui.Draw;
            ui.lockKey = "PH02-" + ui.GetInstanceID();
            ui.menu = ui.confirm = false;
            ui.Sync();
        }

        private void Count(int value)
        {
            pending = value;
            countText = "Sides   " + value;
        }

        private void Sync()
        {
            displayed = owner.Current;
            var s = displayed.Spec;
            Count(s.Count);
            offset = s.Offset.ToString(CultureInfo.InvariantCulture);
            layoutText = s.Angles == "000090" ? "L" : s.Angles == "000090270" ? "T" :
                s.Angles != "regular" ? "Custom" : s.Count == 3 ? "Y / Regular" : "Regular";
            ReadPort();
            confirm = false;
        }

        private void ReadPort()
        {
            anglePlan = null;
            approveGrowth = false;
            var s = displayed.Spec;
            diameter = (s.Millimetres(owner.Selected)/1000m).ToString("0.###", CultureInfo.InvariantCulture);
            bearing = s.Bearing(owner.Selected).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void Lock(bool value)
        {
            if (locked == value) return;
            if (value) InputLockManager.SetControlLock(ControlTypes.EDITOR_LOCK, lockKey);
            else InputLockManager.RemoveControlLock(lockKey);
            locked = value;
        }

        private void OnDisable() => Lock(false);

        private void Close()
        {
            enabled = false;
            owner = null;
            displayed = null;
            Destroy(this);
        }

        private void OnGUI()
        {
            var editor = EditorLogic.fetch;
            if (!HighLogic.LoadedSceneIsEditor || editor == null || owner == null ||
                owner.part == null || owner.Current == null || editor.ship == null ||
                !editor.ship.parts.Contains(owner.part))
            {
                Close();
                return;
            }
            if (displayed != owner.Current) Sync();
            var matrix = GUI.matrix;
            try
            {
                float scale = Mathf.Min(Mathf.Min(Screen.height/850f, Screen.width/430f), 1.8f);
                GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
                if (Event.current.type == EventType.Repaint) Marker(editor.editorCamera, scale);
                window.height = 156 + (geometry ? 164 + (menu ? 32 : 0) : 0) +
                    (ports ? 226 + (owner.Selected >= 2 ? 88 : 0) : 0);
                window.x = Mathf.Clamp(window.x, 0, Screen.width/scale-window.width);
                window.y = Mathf.Clamp(window.y, 0, Screen.height/scale-window.height);
                bool inside = window.Contains(Event.current.mousePosition);
                clearFocus = !inside && Event.current.type == EventType.MouseDown;
                window = GUI.Window(GetInstanceID(), window, draw, "PH-02   /   Multi-Node Hub");
                if (enabled) Lock(inside || typing);
            }
            finally { GUI.matrix = matrix; }
        }

        private void Marker(Camera camera, float scale)
        {
            if (camera == null) return;
            Port p = displayed.Ports[owner.Selected];
            var point = owner.part.transform.TransformPoint(new Vector3(p.X, p.Y, p.Z)*p.Reach);
            var pixel = camera.WorldToScreenPoint(point);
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
            GUI.Box(new Rect(x-32,y+13,64,24), labels[owner.Selected]);
        }

        private void Submit(Spec s)
        {
            GUI.FocusControl(null);
            var old = displayed.Spec;
            if (old.Sizes != s.Sizes || old.Angles != s.Angles || old.Count != s.Count ||
                old.Body != s.Body || old.Axes != s.Axes || old.Offset != s.Offset) owner.Edit(s);
            if (owner != null && owner.Current != null) Sync();
        }

        private static bool Button(float x, int y, float width, string label) =>
            GUI.Button(new Rect(x,y,width,27), label);

        private static string Field(int y, string name, string text)
        {
            GUI.SetNextControlName(name);
            return GUI.TextField(new Rect(127,y,90,27), text, 10);
        }

        private bool Degrees(string value, out int degrees)
        {
            if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out degrees)
                && degrees >= 0 && degrees < 360) return true;
            owner.result = "Use whole degrees from 0 to 359";
            return false;
        }

        private void Draw(int id)
        {
            if (clearFocus) GUI.FocusControl(null);
            if (Button(354, 3, 35, "X")) { Close(); return; }
            int y = 33;
            if (Button(10,y,378,geometry ? "-   Layout" : "+   Layout")) geometry = !geometry;
            y += 32;
            if (geometry) DrawLayout(ref y);
            if (Button(10,y,378,ports ? "-   Ports" : "+   Ports")) ports = !ports;
            y += 32;
            if (ports) DrawPorts(ref y);
            GUI.Label(new Rect(10,y,378,25), owner.result);
            y += 25;
            if (confirm)
            {
                if (Button(10,y,184,"Restore defaults")) Submit(Spec.Default);
                if (Button(200,y,188,"Cancel")) confirm = false;
            }
            else if (Button(10,y,378,"Reset hub...")) confirm = true;
            string focus = GUI.GetNameOfFocusedControl();
            typing = focus == "PH02-offset" || focus == "PH02-diameter" || focus == "PH02-angle";
            GUI.DragWindow(new Rect(0,0,350,30));
        }

        private void DrawLayout(ref int y)
        {
            var s = displayed.Spec;
            int shape = s.Body;
            if (GUI.Toggle(new Rect(10,y,104,27),shape == 0,"Cylinder",GUI.skin.button)) shape = 0;
            if (GUI.Toggle(new Rect(118,y,104,27),shape == 1,"Polygon",GUI.skin.button)) shape = 1;
            if (GUI.Toggle(new Rect(226,y,162,27),shape == 2,"Beveled Polygon",GUI.skin.button)) shape = 2;
            if (shape != s.Body) { s.Body = shape; Submit(s); }
            y += 32;
            GUI.Label(new Rect(10,y,80,26), countText);
            int next = Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(94,y+6,194,20), pending,0,16));
            if (next != pending) Count(next);
            if (Button(296,y,92,"Apply") && pending != s.Count) { s.SetCount(pending); Submit(s); }
            y += 32;
            if (Button(10,y,184,(s.Axes & 1) != 0 ? "Top   ON" : "Top   OFF")) { s.Axes ^= 1; Submit(s); }
            if (Button(200,y,188,(s.Axes & 2) != 0 ? "Bottom   ON" : "Bottom   OFF")) { s.Axes ^= 2; Submit(s); }
            y += 32;
            GUI.Label(new Rect(10,y,110,26),"Side pattern");
            if (Button(127,y,225,layoutText) | Button(355,y,33,menu ? "^" : "v")) menu = !menu;
            y += 32;
            if (menu)
            {
                if (Button(10,y,113,"Regular")) { s.SetCount(s.Count); menu = false; }
                if (Button(127,y,84,"L")) { s.Count = 2; s.Angles = "000090"; menu = false; }
                if (Button(215,y,84,"T")) { s.Count = 3; s.Angles = "000090270"; menu = false; }
                if (Button(303,y,85,"Y")) { s.SetCount(3); menu = false; }
                if (!menu) Submit(s);
                y += 32;
            }
            GUI.Label(new Rect(10,y,114,26),"Offset all (deg)");
            offset = Field(y,"PH02-offset",offset);
            int angle;
            if (Button(222,y,80,"Apply") && Degrees(offset,out angle)) { s.Offset = angle; Submit(s); }
            if (Button(307,y,81,"Reset")) { s.Offset = 0; Submit(s); }
            y += 36;
        }

        private void DrawPorts(ref int y)
        {
            var s = displayed.Spec;
            for (int i = 0; i < Layout.Slots; ++i)
            {
                GUI.enabled = s.Enabled(i);
                bool active = owner.Selected == i;
                int col = i%6;
                if (GUI.Toggle(new Rect(10+64*col,y+30*(i/6),58,27),active,labels[i],GUI.skin.button) && !active)
                {
                    GUI.FocusControl(null);
                    owner.Select(i);
                    ReadPort();
                }
            }
            GUI.enabled = true;
            y += 90;
            GUI.Label(new Rect(10,y,378,26),owner.selection);
            y += 28;
            for (int i = 0; i < presets.Length; ++i)
                if (Button(10+64*i,y,58,presets[i])) diameter = presets[i];
            y += 32;
            GUI.Label(new Rect(10,y,114,26),"Diameter (m)");
            diameter = Field(y,"PH02-diameter",diameter);
            bool one = Button(222,y,80,"Apply");
            bool all = Button(307,y,81,"Set all");
            if (one || all)
            {
                int mm;
                if (Spec.TryDiameter(diameter,out mm)) { s.Resize(owner.Selected,mm,all); Submit(s); }
                else owner.result = "Use 0.625 to 5 m in 0.001 m steps";
            }
            y += 32;
            if (Button(10,y,378,"Reset selected diameter to 1.25 m"))
            { s.Resize(owner.Selected,1250,false); Submit(s); }
            y += 36;
            if (owner.Selected < 2) return;
            GUI.Label(new Rect(10,y,114,26),"One side (deg)");
            string input = Field(y,"PH02-angle",bearing);
            if (input != bearing)
            {
                bearing = input;
                approveGrowth = false;
                int value;
                anglePlan = int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out value)
                    && value >= 0 && value < 360 ? new AnglePlan(displayed, owner.Selected, value) : null;
            }
            GUI.enabled = anglePlan != null && anglePlan.Target != null && !approveGrowth;
            if (Button(222,y,80,"Apply")) RequestAngle();
            GUI.enabled = true;
            if (Button(307,y,81,"Reset"))
            {
                anglePlan = new AnglePlan(displayed, owner.Selected, null);
                bearing = anglePlan.Target == null ? "" :
                    anglePlan.Target.Spec.Bearing(owner.Selected).ToString("0.##", CultureInfo.InvariantCulture);
                RequestAngle();
            }
            y += 32;
            GUI.Label(new Rect(10,y,378,24), anglePlan == null ?
                "Enter 0-359 deg. Offset all rotates the whole pattern." : anglePlan.Message);
            y += 24;
            if (approveGrowth)
            {
                if (Button(10,y,184,"Allow growth")) Submit(anglePlan.Target.Spec);
                if (Button(200,y,188,"Cancel")) ReadPort();
            }
            else if (anglePlan != null && anglePlan.NeedsConsent)
                GUI.Label(new Rect(10,y,378,26),"Apply will ask before enlarging the hub.");
            else
                GUI.Label(new Rect(10,y,378,26),"Other sides keep their angles.");
            y += 32;
        }

        private void RequestAngle()
        {
            if (anglePlan.Target == null) return;
            if (anglePlan.NeedsConsent) approveGrowth = true;
            else Submit(anglePlan.Target.Spec);
        }
    }
}
