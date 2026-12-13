using System;
using UnityEngine;

[assembly: System.Reflection.AssemblyFileVersion("0.8.3.0")]
[assembly: KSPAssembly("ProceduralHubsMulti", 0, 8)]

namespace ProceduralHubs.Multi
{
    public sealed class PHMulti : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public int schema = 1;
        [KSPField(isPersistant = true)] public int upperArmMm;
        [KSPField(isPersistant = true)] public int lowerArmMm;
        [KSPField(isPersistant = true)] public int sideArmMm;
        [KSPField(isPersistant = true)] public int tubeSection;
        [KSPField(isPersistant = true)] public int tubeCornerRate;
        [KSPField(isPersistant = true)] public bool splitEdges;
        [KSPField(isPersistant = true)] public bool bodyIn;
        [KSPField(isPersistant = true)] public bool portIn;
        [KSPField(isPersistant = true)] public int portEdgeMm;
        [KSPField(isPersistant = true)] public int portEdgeRate;
        [KSPField(isPersistant = true)] public int body;
        [KSPField(isPersistant = true)] public int edgeMm;
        [KSPField(isPersistant = true)] public int topRise;
        [KSPField(isPersistant = true)] public int bottomRise;
        [KSPField(isPersistant = true)] public bool linkEnds;
        [KSPField(isPersistant = true)] public bool relativeRadii;
        [KSPField(isPersistant = true)] public int edgeRate;
        [KSPField(isPersistant = true)] public int cornerRate;
        [KSPField(isPersistant = true)] public int cornerMm;
        [KSPField(isPersistant = true)] public int fit;
        [KSPField(isPersistant = true)] public int manualMm;
        [KSPField(isPersistant = true)] public int pattern;
        [KSPField(isPersistant = true)] public int patternValue;
        [KSPField(isPersistant = true)] public int ringBranches;
        [KSPField(isPersistant = true)] public int sides = 4;
        [KSPField(isPersistant = true)] public int offset;
        [KSPField(isPersistant = true)] public int axes = 3;
        [KSPField(isPersistant = true)] public string sizes = "111111111111111111";
        [KSPField(isPersistant = true)] public string angles = "regular";

        [KSPField(guiActiveEditor = true, guiName = "Layout")] public string summary = "Loading";
        [KSPField(guiActiveEditor = true, guiName = "Selected")] public string selection = "";
        [KSPField(guiActiveEditor = true, guiName = "Status")] public string result = "";

        private int selected = 2;
        private Layout current;
        private Transform core;
        [SerializeField] private Mesh cylinderSkin, cylinderHull;
        [NonSerialized] private BodyMeshes owned;
        private Transform[] collars;
        private AttachNode[] nodes;

        public override void OnLoad(ConfigNode config)
        {
            base.OnLoad(config);
            if (schema < 11) upperArmMm=lowerArmMm=sideArmMm=0;
            if (schema < 10) tubeSection = tubeCornerRate = 0;
            if (schema < 8)
            {
                splitEdges = bodyIn = portIn = false;
                portEdgeMm = portEdgeRate = 0;
            }
            if (schema < 7)
            {
                topRise = bottomRise = edgeRate = cornerRate = 0;
                relativeRadii = linkEnds = false;
            }
            if (schema < 6) edgeMm = cornerMm = 0;
            if (schema < 5) fit = manualMm = 0;
            if (schema < 3) body = 0;
            if (schema < 4) pattern = patternValue = ringBranches = 0;
            Restore();
        }

        public override void OnCopy(PartModule source)
        {
            base.OnCopy(source);
            var original = source as PHMulti;
            if (original != null)
            {
                cylinderSkin = original.cylinderSkin;
                cylinderHull = original.cylinderHull;
            }
            Restore();
        }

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
            Layout saved;
            try
            {
                saved = new Spec { Tubes = schema>=9 && schema<=11, Independent = schema==11,
                    UpperArm=upperArmMm, LowerArm=lowerArmMm, SideArm=sideArmMm, Modern = schema >= 8,
                    Section = tubeSection, TubeRate = tubeCornerRate, Split = splitEdges, BodyIn = bodyIn, PortIn = portIn, PortMm = portEdgeMm, PortRate = portEdgeRate,
                    TopMm = topRise, BottomMm = bottomRise, Linked = linkEnds,
                    Relative = relativeRadii, EdgeRate = edgeRate, CornerRate = cornerRate,
                    EdgeMm = edgeMm, CornerMm = cornerMm, Fit = (FitMode)fit, ManualMm = manualMm, Body = body, Count = sides, Axes = axes, Offset = offset,
                    Mode = (Pattern)pattern, Value = patternValue, Branches = ringBranches,
                    Sizes = sizes, Angles = angles }.Restore(schema);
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
            try { Install(saved, false); }
            catch (Exception ex) { current = null; result = "Body restore failed"; Debug.LogException(ex); }
        }

        private void OnDestroy()
        {
            owned?.Dispose();
            owned = null;
        }

        private void Install(Layout layout, bool refresh)
        {
            // Legacy cylinders need no additional Unity components or allocations.
            if (owned == null && layout.OutlinePoints == null && cylinderSkin == null)
            {
                Apply(layout);
                if (refresh) RefreshDrag();
                return;
            }
            var filter = core.GetComponent<MeshFilter>();
            var collider = core.GetComponent<MeshCollider>();
            if (filter == null || collider == null) throw new InvalidOperationException("Missing core components");
            var oldSkin = filter.sharedMesh;
            var oldHull = collider.sharedMesh;
            if (cylinderSkin == null) cylinderSkin = oldSkin;
            if (cylinderHull == null) cylinderHull = oldHull;
            var next = layout.OutlinePoints == null ? null :
                owned != null && owned.Matches(layout) ? owned : new BodyMeshes(layout);
            try
            {
                Mesh skin = next == null ? cylinderSkin : next.Skin;
                Mesh hull = next == null ? cylinderHull : next.Hull;
                if (oldSkin != skin) filter.sharedMesh = skin;
                if (oldHull != hull) collider.sharedMesh = hull;
                Apply(layout);
                if (refresh) RefreshDrag();
            }
            catch
            {
                try
                {
                    if (filter.sharedMesh != oldSkin) filter.sharedMesh = oldSkin;
                    if (collider.sharedMesh != oldHull) collider.sharedMesh = oldHull;
                }
                finally { if (next != owned) next?.Dispose(); }
                throw;
            }
            if (owned != next) owned?.Dispose();
            owned = next;
        }

        private static Vector3 Normal(Port p) => new Vector3(p.X, p.Y, p.Z);
        private static Vector3 Point(Port p) => Normal(p) * p.Reach;

        private void Apply(Layout layout)
        {
            core.localScale = layout.Spec.Tubes ? Vector3.one : new Vector3(layout.Radius, layout.HalfHeight, layout.Radius);
            for (int i = 0; i < Layout.Slots; ++i)
            {
                Port p = layout.Ports[i];
                var t = collars[i];
                var node = nodes[i];
                if (!p.Enabled)
                {
                    NodeRemoval.Deactivate(part.attachNodes, node);
                    t.gameObject.SetActive(false);
                    continue;
                }
                var normal = Normal(p);
                var up = i < 2 ? Vector3.forward : Vector3.up;
                t.localRotation = Quaternion.LookRotation(normal, up);
                t.localScale = Vector3.one * p.Diameter;
                t.localPosition = normal * layout.Wall(i);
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
            schema = layout.Spec.Schema;
            upperArmMm=layout.Spec.UpperArm;
            lowerArmMm=layout.Spec.LowerArm;
            sideArmMm=layout.Spec.SideArm;
            tubeSection = layout.Spec.Section;
            tubeCornerRate = layout.Spec.TubeRate;
            splitEdges = layout.Spec.Split;
            bodyIn = layout.Spec.BodyIn;
            portIn = layout.Spec.PortIn;
            portEdgeMm = layout.Spec.PortMm;
            portEdgeRate = layout.Spec.PortRate;
            fit = (int)layout.Spec.Fit;
            manualMm = layout.Spec.ManualMm;
            body = layout.Spec.Body;
            topRise = layout.Spec.TopMm;
            bottomRise = layout.Spec.BottomMm;
            linkEnds = layout.Spec.Linked;
            relativeRadii = layout.Spec.Relative;
            edgeRate = layout.Spec.EdgeRate;
            cornerRate = layout.Spec.CornerRate;
            edgeMm = layout.Spec.EdgeMm;
            cornerMm = layout.Spec.CornerMm;
            pattern = (int)layout.Spec.Mode;
            patternValue = layout.Spec.Value;
            ringBranches = layout.Spec.Branches;
            sides = layout.Spec.Count;
            offset = layout.Spec.Offset;
            axes = layout.Spec.Axes;
            angles = layout.Spec.Angles;
            sizes = layout.Spec.Sizes;
            summary = (layout.Spec.Tubes ? "Tube " : "") + (layout.Spec.Mode == Pattern.Ring ? "Ring " + patternValue + " segments" :
                layout.Spec.ModeName + " / " + layout.Spec.ActiveSides + " sides") + " / " + offset + " deg / " +
                ((axes & 1) != 0 ? "Top " : "") + ((axes & 2) != 0 ? "Bottom" : "") +
                (angles == "regular" ? "" : " Custom");
            result = string.Format("Auto Fit: {0:F2} x {1:F2} m", layout.OuterRadius*2, layout.TotalHeight);
            if (!layout.Ports[selected].Enabled)
                selected = Array.FindIndex(layout.Ports, p => p.Enabled);
            Select(selected);
        }

        internal Layout Current => current;
        internal int Selected => selected;

        internal void Select(int slot)
        {
            if (current == null || !current.Ports[slot].Enabled) return;
            selected = slot;
            selection = (slot < 2 ? Layout.Id(slot) : current.Spec.Mode == Pattern.Ring ?
                Spec.RingLabel(slot) : "Side " + (slot-1)) + " / " +
                current.Spec.Millimetres(slot) + " mm" +
                (slot < 2 ? "" : " / " + current.Spec.Bearing(slot).ToString("0.##") + " deg");
        }

        [KSPEvent(active = true, guiActiveEditor = true, guiName = "Configure hub")]
        public void Configure()
        {
            if (current != null && HighLogic.LoadedSceneIsEditor && EditorLogic.fetch != null)
                HubEditor.Open(this);
        }

        private int Slot(Part neighbor)
        {
            var n = part.FindAttachNodeByPart(neighbor);
            return n == null ? -1 : Array.IndexOf(nodes, n);
        }

        internal string CheckEdit(Layout next, out Vector3 shift, out int conflict)
        {
            shift = Vector3.zero;
            conflict = -1;
            if (part.symmetryCounterparts.Count != 0) return "Remove symmetry first";
            for (int i = 0; i < nodes.Length; ++i)
                if (nodes[i]?.attachedPart != null && !current.KeepsConnection(next, i))
                { conflict = i; return "Detach " + Layout.Id(i) + " first"; }
            int anchor = part.parent == null ? -1 : Slot(part.parent);
            if (part.parent != null && (anchor < 0 || !current.KeepsConnection(next, anchor)))
            { conflict = anchor; return "Check parent port"; }
            foreach (var child in part.children)
            {
                int slot = Slot(child);
                if (slot < 0 || !current.KeepsConnection(next, slot) || child.symmetryCounterparts.Count != 0)
                { conflict = slot; return "Check child port or symmetry"; }
            }
            shift = anchor < 0 ? Vector3.zero : -Delta(next, anchor);
            return null;
        }

        internal void Edit(Layout next)
        {
            if (current == null || !HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) return;
            Vector3 shift;
            int conflict;
            string error = CheckEdit(next, out shift, out conflict);
            if (error != null) { result = error; return; }
            var moves = new Move[part.children.Count];
            for (int i = 0; i < moves.Length; i++)
            {
                var child = part.children[i];
                int slot = Slot(child);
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
                Install(next, true);
            }
            catch (Exception ex)
            {
                part.transform.position = origin;
                foreach (var move in moves) move.Target.position = move.Before;
                selected = oldSelected;
                Apply(old);
                result = "Edit failed: " + ex.GetType().Name;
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
