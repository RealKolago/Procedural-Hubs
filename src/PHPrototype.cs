using System;
using UnityEngine;

[assembly: KSPAssembly("ProceduralHubs", 0, 1)]

namespace ProceduralHubs
{
    public sealed class PHPrototype : PartModule, IPartMassModifier, IPartCostModifier
    {
        private const string SideId = "phSide0";

        [KSPField] public bool generateSide;
        [KSPField(isPersistant = true)] public int schema = 1;
        [KSPField(isPersistant = true)] public int diameterMm = 1250;
        [KSPField(isPersistant = true)] public int sideAngle;

        [KSPField(guiActiveEditor = true, guiName = "Hub")]
        public string status = "Initializing";

        private HubLayout layout;
        private bool ready;
        private Transform body;
        private AttachNode top, bottom, side;
        private static int live, started, released;
        private bool counted;

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            Restore();
        }

        public override void OnCopy(PartModule source)
        {
            base.OnCopy(source);
            Restore();
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            Restore();
            if (!counted && (HighLogic.LoadedSceneIsEditor || HighLogic.LoadedSceneIsFlight))
            {
                counted = true;
                ++live;
                ++started;
                Debug.Log("[PH] Start " + part.name + " " + status + " live=" + live +
                    " started=" + started + " sideAttached=" + (side != null && side.attachedPart != null));
            }
            if (ready && (layout.Scale != 1f || layout.Angle != 0) && counted)
            {
                try { RefreshDrag(); }
                catch (Exception error)
                {
                    status = "Drag refresh failed";
                    Debug.LogException(error);
                }
            }
        }

        private void OnDestroy()
        {
            if (!counted) return;
            counted = false;
            --live;
            ++released;
            Debug.Log("[PH] Destroy live=" + live + " released=" + released);
        }

        // Load positions without translating craft. KSP owns saved part transforms.
        private void Restore()
        {
            ready = false;
            if (part == null || part.attachNodes == null) return;
            if (schema != 1 || (!generateSide && sideAngle != 0))
            {
                status = "Unsupported saved configuration";
                return;
            }
            HubLayout saved;
            try { saved = new HubLayout(diameterMm, sideAngle); }
            catch (ArgumentOutOfRangeException) { status = "Invalid saved dimensions"; return; }

            top = part.FindAttachNode("top");
            bottom = part.FindAttachNode("bottom");
            side = part.FindAttachNode(SideId);
            if (generateSide && side == null)
            {
                side = new AttachNode {
                    id = SideId, owner = part, nodeType = AttachNode.NodeType.Stack,
                    attachMethod = AttachNodeMethod.FIXED_JOINT, ResourceXFeed = true,
                    originalSecondaryAxis = Vector3.up, secondaryAxis = Vector3.up
                };
                part.attachNodes.Add(side);
            }
            body = part.FindModelTransform("PHBody");
            if (top == null || bottom == null || side == null || body == null)
            {
                status = "Missing model or node";
                return;
            }
            if (part.attachNodes.Count != 3)
            {
                status = "Unexpected node count";
                return;
            }
            Apply(saved);
            ready = true;
        }

        private static void SetNode(AttachNode node, Vector3 normal, HubLayout next)
        {
            node.orientation = node.originalOrientation = normal;
            node.position = node.originalPosition = normal * next.Reach;
            node.size = next.StackSize;
        }

        private void Apply(HubLayout next)
        {
            body.localScale = Vector3.one * next.Scale;
            body.localRotation = Quaternion.Euler(0, next.Angle, 0);
            SetNode(top, Vector3.up, next);
            SetNode(bottom, Vector3.down, next);
            SetNode(side, new Vector3(next.SideX, 0, next.SideZ), next);
            layout = next;
            diameterMm = next.Millimetres;
            sideAngle = next.Angle;
            status = diameterMm + " mm / " + sideAngle + " deg";
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Cycle diameter", active = true)]
        public void Resize()
        {
            if (ready) Edit(new HubLayout(layout.NextDiameter, sideAngle));
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Turn side 90 deg", active = true)]
        public void Turn()
        {
            if (!ready) return;
            if (!generateSide) { status = "Fixed side control"; return; }
            if (side.attachedPart != null) { status = "Detach side first"; return; }
            Edit(new HubLayout(diameterMm, layout.NextAngle));
        }

        private void Edit(HubLayout next)
        {
            if (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null) return;
            if (part.symmetryCounterparts.Count != 0)
            {
                status = "Remove symmetry first";
                return;
            }
            AttachNode anchor = part.parent == null ? null : part.FindAttachNodeByPart(part.parent);
            if (part.parent != null && anchor != top && anchor != bottom && anchor != side)
            {
                status = "Unsupported parent connection";
                return;
            }
            // Store absolute world positions so a child is never moved twice by parenting.
            var origin = part.transform.position;
            float delta = next.Reach - layout.Reach;
            var axis = anchor == null ? Vector3.zero : anchor.orientation;
            Vector3 shift = part.transform.TransformDirection(Offset(delta, axis, Vector3.zero));
            var children = new ChildMove[part.children.Count];
            for (int i = 0; i < children.Length; ++i)
            {
                Part child = part.children[i];
                var joint = part.FindAttachNodeByPart(child);
                if ((joint != top && joint != bottom && joint != side) || child.symmetryCounterparts.Count != 0)
                {
                    status = "Unsupported child connection";
                    return;
                }
                children[i] = new ChildMove {
                    Target = child.transform,
                    Before = child.transform.position,
                    After = child.transform.position +
                        part.transform.TransformDirection(Offset(delta, axis, joint.orientation))
                };
            }

            HubLayout previous = layout;
            try
            {
                part.transform.position = origin + shift;
                foreach (var move in children) move.Target.position = move.After;
                Apply(next);
                RefreshDrag();
            }
            catch (Exception error)
            {
                part.transform.position = origin;
                foreach (var move in children) move.Target.position = move.Before;
                Apply(previous);
                Debug.LogException(error);
                status = "Edit failed";
                return;
            }
            EditorLogic.fetch.SetBackup();
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        private static Vector3 Offset(float delta, Vector3 anchor, Vector3 port)
        {
            return new Vector3(HubLayout.Offset(delta, anchor.x, port.x),
                               HubLayout.Offset(delta, anchor.y, port.y),
                               HubLayout.Offset(delta, anchor.z, port.z));
        }

        private struct ChildMove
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

        private float Factor => ready ? layout.MassFactor : 1f;
        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) => defaultMass * (Factor - 1f);
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) => defaultCost * (Factor - 1f);
        public ModifierChangeWhen GetModuleMassChangeWhen() => ModifierChangeWhen.FIXED;
        public ModifierChangeWhen GetModuleCostChangeWhen() => ModifierChangeWhen.FIXED;
    }
}
