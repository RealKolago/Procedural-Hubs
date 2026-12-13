// The test executable compiles the production removal path against these
// stand-ins. They are never compiled into the plugin or shipped in GameData.
using System;
using System.Collections.Generic;
using ProceduralHubs.Multi;

namespace UnityEngine
{
    internal class Object
    {
        public int DestroyCalls;
        public static void Destroy(Object obj) { obj.DestroyCalls++; }
        public static bool operator ==(Object a, Object b)
        {
            bool missingA = ReferenceEquals(a, null) || a.DestroyCalls > 0;
            bool missingB = ReferenceEquals(b, null) || b.DestroyCalls > 0;
            return (missingA && missingB) || ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object obj) => ReferenceEquals(this, obj);
        public override int GetHashCode() => base.GetHashCode();
    }

    internal sealed class Renderer : Object { }
    internal sealed class GameObject : Object
    {
        public Renderer Renderer;
        public T GetComponent<T>() where T : class
        {
            if (DestroyCalls > 0) throw new Exception("Stale icon accessed");
            return Renderer as T;
        }
    }
}

internal sealed class AttachNode
{
    public UnityEngine.GameObject icon;
    public int CleanupCalls;
    public void DestroyNodeIcon()
    {
        if (icon == null || icon.Renderer == null) throw new NullReferenceException();
        CleanupCalls++;
        UnityEngine.Object.Destroy(icon);
    }
}

internal static class NodeRemovalTests
{
    internal static void Run()
    {
        var active = new List<AttachNode>();
        var node = new AttachNode();
        var normal = new UnityEngine.GameObject { Renderer = new UnityEngine.Renderer() };
        var incomplete = new UnityEngine.GameObject();
        var stale = new UnityEngine.GameObject();
        UnityEngine.Object.Destroy(stale);
        NodeRemoval.Deactivate(active, null);
        foreach (var icon in new[] { null, normal, incomplete, stale, null })
        {
            active.Add(node);
            node.icon = icon;
            NodeRemoval.Deactivate(active, node);
            NodeRemoval.Deactivate(active, node);
            if (active.Count != 0 || !ReferenceEquals(node.icon, null))
                throw new Exception("Inactive slot retained its icon");
        }
        if (node.CleanupCalls != 1 || normal.DestroyCalls != 1 ||
            incomplete.DestroyCalls != 1 || stale.DestroyCalls != 1)
            throw new Exception("Unexpected cleanup count");

        var slots = new AttachNode[Layout.Slots];
        for (int i = 0; i < slots.Length; ++i) slots[i] = new AttachNode();
        // Recreate removal, independent axial toggles and preset transitions.
        foreach (int count in new[] { 8, 7, 2, 3, 16, 0, 4 })
        foreach (int axes in new[] { 3, 2, 3, 1, 3 })
        {
            var spec = new Spec { Count = count, Axes = axes, Offset = 0,
                                  Sizes = new string('1', 18), Angles = "regular" };
            for (int i = 0; i < slots.Length; ++i)
            {
                if (!spec.Enabled(i)) NodeRemoval.Deactivate(active, slots[i]);
                else if (!active.Contains(slots[i])) active.Add(slots[i]);
            }
            if (active.Count != count + (axes == 3 ? 2 : 1))
                throw new Exception("Incorrect node count");
        }
        Console.WriteLine("PASS: missing, live, incomplete and stale icons, reuse and 35 layout transitions");
    }
}
