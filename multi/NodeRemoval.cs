using System.Collections.Generic;
using UnityEngine;

namespace ProceduralHubs.Multi
{
    internal static class NodeRemoval
    {
        public static void Deactivate(List<AttachNode> active, AttachNode node)
        {
            if (node == null || !active.Remove(node)) return;

            // KSP 1.12.5 dereferences both icon and renderer in DestroyNodeIcon.
            // Unity's null comparison also handles a destroyed native object.
            var icon = node.icon;
            if (icon != null)
            {
                if (icon.GetComponent<Renderer>() != null)
                    node.DestroyNodeIcon();
                else
                    UnityEngine.Object.Destroy(icon);
            }
            // Destroy is deferred. This node may be re-enabled during the same frame.
            node.icon = null;
        }
    }
}
