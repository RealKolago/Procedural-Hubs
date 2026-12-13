using System;
using UnityEngine;

[assembly: KSPAssembly("ProceduralHubsMulti", 0, 1)]

namespace ProceduralHubs.Multi
{
    public sealed class PHMulti : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public int schema = 1;
        [KSPField(isPersistant = true)] public int sides = 4;
        [KSPField(isPersistant = true)] public int offset;
        [KSPField(isPersistant = true)] public int axes = 3;
        [KSPField(isPersistant = true)] public string sizes = "111111111111111111";
        [KSPField(isPersistant = true)] public string angles = "regular";

        [KSPField(guiActiveEditor = true, guiName = "Layout")] public string summary = "Loading";
        [KSPField(guiActiveEditor = true, guiName = "Selected")] public string selection = "";
        [KSPField(guiActiveEditor = true, guiName = "Auto Fit")] public string result = "";

        private int selected = 2;
        private int angleStep = 15;
        private Layout current;
        private Transform core;
        private Transform[] collars;
        private AttachNode[] nodes;

        public override void OnLoad(ConfigNode config) { base.OnLoad(config); Restore(); }
        public override void OnCopy(PartModule source) { base.OnCopy(source); Restore(); }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            Restore();
            if (current == null) { Debug.LogError("[PH02] " + result); return; }
            if (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight)
            {
                try { RefreshDrag(); }
                catch (Exception ex) { result = "Drag refresh failed"; Debug.LogException(ex); }
                Debug.Log("[PH02] " + summary + " nodes=" + part.attachNodes.Count);
            }
        }

        private void Restore()
        {
            current = null;
            if (part == null || part.attachNodes == null) return;
            if (schema != 1) { result = "Unsupported schema"; return; }
            Layout saved;
            try
            {
                saved = new Layout(new Spec { Count = sides, Axes = axes, Offset = offset,
                    Sizes = sizes, Angles = angles });
            }
            catch (ArgumentException ex) { result = ex.Message; return; }
            core = part.FindModelTransform("PH02Core");
            if (core == null) { result = "Missing hub body"; return; }
            // Inactive collars must also be discoverable after a copy. Search the model only.
            var all = core.parent.GetComponentsInChildren<Transform>(true);
            collars = new Transform[Layout.Slots];
            nodes = new AttachNode[Layout.Slots];
            for (int i = 0; i < Layout.Slots; ++i)
            {
                string name = "PH02Port" + i;
                foreach (var t in all) if (t.name == name) { collars[i] = t; break; }
                if (collars[i] == null) { result = "Missing " + name; return; }
                nodes[i] = part.FindAttachNode(Layout.Id(i));
                if (!saved.Ports[i].Enabled && nodes[i]?.attachedPart != null)
                { result = "Occupied saved port"; return; }
            }
            Apply(saved);
        }

        private static Vector3 Normal(Port p) => new Vector3(p.X, p.Y, p.Z);
        private static Vector3 Point(Port p) => Normal(p) * p.Reach;

        private void Apply(Layout layout)
        {
            core.localScale = new Vector3(layout.Radius, layout.HalfHeight, layout.Radius);
            for (int i = 0; i < Layout.Slots; ++i)
            {
                Port p = layout.Ports[i];
                var t = collars[i];
                var node = nodes[i];
                if (!p.Enabled)
                {
                    if (node != null && part.attachNodes.Remove(node)) node.DestroyNodeIcon();
                    t.gameObject.SetActive(false);
                    continue;
                }
                var normal = Normal(p);
                var up = i < 2 ? Vector3.forward : Vector3.up;
                t.localRotation = Quaternion.LookRotation(normal, up);
                t.localScale = Vector3.one * p.Diameter;
                t.localPosition = normal * (i < 2 ? layout.HalfHeight : layout.Radius);
                t.gameObject.SetActive(true);
                if (node == null)
                {
                    node = nodes[i] = new AttachNode {
                        id = Layout.Id(i), owner = part, nodeType = AttachNode.NodeType.Stack,
                        attachMethod = AttachNodeMethod.FIXED_JOINT, ResourceXFeed = true
                    };
                }
                node.position = node.originalPosition = Point(p);
                node.orientation = node.originalOrientation = normal;
                node.secondaryAxis = node.originalSecondaryAxis = up;
                node.size = p.StackSize;
                if (!part.attachNodes.Contains(node)) part.attachNodes.Add(node);
            }
            current = layout;
            sides = layout.Spec.Count;
            offset = layout.Spec.Offset;
            axes = layout.Spec.Axes;
            angles = layout.Spec.Angles;
            sizes = layout.Spec.Sizes;
            summary = sides + " sides / " + offset + " deg / " +
                ((axes & 1) != 0 ? "Top " : "") + ((axes & 2) != 0 ? "Bottom" : "") +
                (angles == "regular" ? "" : " Custom");
            result = string.Format("{0:F2} m wide x {1:F2} m high", layout.Radius*2, layout.HalfHeight*2);
            if (!layout.Ports[selected].Enabled) NextPort();
            else ShowPort();
        }

        private void ShowPort()
        {
            selection = (selected < 2 ? Layout.Id(selected) : "Side " + (selected-1)) + " / " +
                Layout.Diameters[sizes[selected]-'0'] + " mm" +
                (selected < 2 ? "" : " / " + current.Spec.Bearing(selected).ToString("F1") + " deg") + " / step " + angleStep;
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Select next port")]
        public void NextPort()
        {
            if (current == null) return;
            do selected = (selected + 1) % Layout.Slots; while (!current.Ports[selected].Enabled);
            ShowPort();
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Add side (regular)")]
        public void AddSide() => CountChanged(1);
        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Remove side (regular)")]
        public void RemoveSide() => CountChanged(-1);
        private void CountChanged(int delta)
        {
            if (current == null) return;
            if (sides + delta < 0 || sides + delta > 16) { result = "Range: 0 to 16"; return; }
            var s = current.Spec;
            s.SetCount(sides + delta);
            Edit(s);
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Toggle top")]
        public void Top() => Toggle(1);
        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Toggle bottom")]
        public void Bottom() => Toggle(2);
        private void Toggle(int mask)
        {
            if (current == null) return;
            var s = current.Spec;
            s.Axes ^= mask;
            Edit(s);
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Step: 15 / 5 / 1 deg")]
        public void Step()
        {
            angleStep = angleStep == 15 ? 5 : angleStep == 5 ? 1 : 15;
            if (current != null) ShowPort();
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Offset +")]
        public void Rotate() => Turn(angleStep);
        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Offset -")]
        public void Reverse() => Turn(-angleStep);
        private void Turn(int degrees)
        {
            if (current == null || sides == 0) return;
            var s = current.Spec;
            s.Offset = (360 + offset + degrees) % 360;
            Edit(s);
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Layout: regular / L / T / Y")]
        public void Preset()
        {
            if (current == null) return;
            var s = current.Spec;
            if (angles == "000090") { s.Count = 3; s.Angles = "000090270"; }
            else if (angles == "000090270") s.SetCount(3);
            else if (angles != "regular") s.SetCount(sides);
            else { s.Count = 2; s.Angles = "000090"; }
            Edit(s);
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Selected side +")]
        public void Custom() => CustomTurn(angleStep);
        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Selected side -")]
        public void CustomBack() => CustomTurn(-angleStep);
        private void CustomTurn(int degrees)
        {
            if (current == null || selected < 2) { result = "Select a side"; return; }
            var s = current.Spec;
            s.TurnOne(selected, degrees);
            Edit(s);
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Cycle selected diameter")]
        public void Size() => Resize(false);
        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Cycle all diameters")]
        public void All() => Resize(true);
        private void Resize(bool all)
        {
            if (current == null) return;
            var s = current.Spec;
            char next = (char)('0' + (sizes[selected]-'0'+1) % Layout.Diameters.Length);
            var chars = sizes.ToCharArray();
            for (int i = 0; i < chars.Length; ++i) if (all || i == selected) chars[i] = next;
            s.Sizes = new string(chars);
            Edit(s);
        }

        private int Slot(Part neighbor)
        {
            var n = part.FindAttachNodeByPart(neighbor);
            return n == null ? -1 : Array.IndexOf(nodes, n);
        }

        private void Edit(Spec spec)
        {
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) return;
            Layout next;
            try { next = new Layout(spec); }
            catch (ArgumentException ex) { result = ex.Message; return; }
            if (part.symmetryCounterparts.Count != 0) { result = "Remove symmetry first"; return; }
            for (int i = 0; i < nodes.Length; ++i)
                if (nodes[i]?.attachedPart != null && !current.KeepsConnection(next, i))
                { result = "Detach " + Layout.Id(i) + " first"; return; }

            int anchor = part.parent == null ? -1 : Slot(part.parent);
            if (part.parent != null && (anchor < 0 || !current.KeepsConnection(next, anchor)))
            { result = "Check parent port"; return; }
            Vector3 shift = anchor < 0 ? Vector3.zero : -Delta(next, anchor);
            var moves = new Move[part.children.Count];
            for (int i = 0; i < moves.Length; i++)
            {
                var child = part.children[i];
                int slot = Slot(child);
                if (slot < 0 || !current.KeepsConnection(next, slot) || child.symmetryCounterparts.Count != 0)
                { result = "Check child port or symmetry"; return; }
                moves[i] = new Move { Target = child.transform, Before = child.transform.position,
                    After = child.transform.position + shift + Delta(next, slot) };
            }
            var old = current;
            var origin = part.transform.position;
            int oldSelected = selected;
            try
            {
                part.transform.position = origin + shift;
                foreach (var move in moves) move.Target.position = move.After;
                Apply(next);
                RefreshDrag();
            }
            catch (Exception ex)
            {
                part.transform.position = origin;
                foreach (var move in moves) move.Target.position = move.Before;
                selected = oldSelected;
                Apply(old);
                result = "Edit failed";
                Debug.LogException(ex);
                return;
            }
            EditorLogic.fetch.SetBackup();
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        private Vector3 Delta(Layout next, int i) =>
            part.transform.TransformDirection(Point(next.Ports[i]) - Point(current.Ports[i]));

        private struct Move
        {
            public Transform Target;
            public Vector3 Before, After;
        }

        private void RefreshDrag()
        {
            var cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            if (cube == null) throw new InvalidOperationException("Missing drag cube");
            var cubes = part.DragCubes;
            var old = cubes.Cubes.ToArray();
            try
            {
                cubes.ClearCubes();
                cubes.Cubes.Add(cube);
                cubes.ResetCubeWeights();
            }
            catch
            {
                cubes.ClearCubes();
                cubes.Cubes.AddRange(old);
                cubes.SetDragWeights();
                throw;
            }
        }

        private float Factor => current == null ? 1f : current.Factor;
        public float GetModuleMass(float m, ModifierStagingSituation s) => m * (Factor - 1f);
        public float GetModuleCost(float c, ModifierStagingSituation s) => c * (Factor - 1f);
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.FIXED;
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.FIXED;
    }
}
