using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// The parts of a moving object that turn by themselves: wheels roll as far as they travel, rotors spin all the time.
    /// They are found by name, so anything the author calls "Wheel" or "Rotor" does the same.
    /// </summary>
    public sealed class Wheels
    {
        sealed class Part { public Transform t; public Vector3 pos, axle; public Quaternion rot; }
        sealed class Wheel { public Transform on; public Vector3 middle, axle, last; public float radius, angle; public List<Part> parts = new List<Part>(); }

        readonly List<Wheel> wheels = new List<Wheel>();
        readonly List<Part> rotors = new List<Part>(); float spin;

        public Wheels(World world, ObjectView root)
        {
            var tree = world.Tree(root);
            foreach (var v in tree)
            {
                if (v == root) continue;
                var o = v.data; string name = Plain(o.name);
                if (name == "rotor" || name == "propeller") { rotors.Add(new Part { t = v.t, rot = MathX.Euler(o.rot), axle = Flattest(tree, v) }); continue; }
                bool group = o.kind == ObjKind.Group;
                if (name != "wheel" && name != "tyre" && name != "tire" || o.kind != ObjKind.Shape && !group || !group && Within(tree, o, "wheel")) continue;
                var w = new Wheel { on = v.t.parent, middle = o.pos, axle = group ? Vector3.right : MathX.Euler(o.rot) * Vector3.up, radius = group ? 0f : Biggest(o.scale) / 2f };
                if (group) foreach (var x in tree) if (x.data.parent == o.id) w.radius = Mathf.Max(w.radius, Biggest(x.data.scale) * o.scale.y / 2f);
                if (Mathf.Abs(w.axle.y) > 0.5f || w.radius < 0.001f) continue;              // lying flat
                foreach (var x in tree)
                    if (x == v || x.data.parent == o.parent && Goes(x.data.name) && Vector3.ProjectOnPlane(x.data.pos - o.pos, w.axle).magnitude < w.radius * 0.9f && Mathf.Abs(Vector3.Dot(x.data.pos - o.pos, w.axle)) < w.radius)
                        w.parts.Add(new Part { t = x.t, pos = x.data.pos, rot = MathX.Euler(x.data.rot) });
                w.last = w.on.TransformPoint(w.middle);
                wheels.Add(w);
            }
        }

        /// <summary>"Front wheel 2" is a wheel; a steering wheel isn't one of these.</summary>
        static string Plain(string name)
        {
            name = name.ToLowerInvariant().TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (name.Contains("steering")) return "";
            int cut = name.LastIndexOf(' ');
            return cut < 0 ? name : name.Substring(cut + 1);
        }

        static bool Goes(string name) { name = Plain(name); return name == "hub" || name == "spoke" || name == "rim"; }
        static bool Within(List<ObjectView> tree, SceneObject o, string name) { var p = tree.Find(x => x.data.id == o.parent); return p != null && p != tree[0] && Plain(p.data.name) == name; }
        static float Biggest(Vector3 v) => Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z)));

        /// <summary>The direction a rotor is thinnest in, which is what it spins around.</summary>
        static Vector3 Flattest(List<ObjectView> tree, ObjectView v)
        {
            Vector3 reach = v.data.kind == ObjKind.Shape ? v.data.scale : Vector3.zero;
            foreach (var x in tree)
            {
                if (x.data.parent != v.data.id) continue;
                var q = MathX.Euler(x.data.rot); var s = x.data.scale;
                Vector3 a = q * new Vector3(s.x, 0, 0), b = q * new Vector3(0, s.y, 0), c = q * new Vector3(0, 0, s.z);
                for (int i = 0; i < 3; i++) reach[i] = Mathf.Max(reach[i], Mathf.Abs(a[i]) + Mathf.Abs(b[i]) + Mathf.Abs(c[i]));
            }
            return reach.x < reach.y && reach.x < reach.z ? Vector3.right : reach.z < reach.y ? Vector3.forward : Vector3.up;
        }

        public void Tick(float dt)
        {
            foreach (var w in wheels)
            {
                var now = w.on.TransformPoint(w.middle);
                var moved = w.on.InverseTransformVector(now - w.last); w.last = now;
                if (moved.sqrMagnitude > 25f || moved.sqrMagnitude < 1e-10f) continue;        // jumped back to the start, or stands still
                w.angle = Mathf.Repeat(w.angle + Vector3.Dot(moved, Vector3.Cross(w.axle, Vector3.up)) / w.radius * Mathf.Rad2Deg, 360f);
                var q = Quaternion.AngleAxis(w.angle, w.axle);
                foreach (var p in w.parts) { p.t.localPosition = w.middle + q * (p.pos - w.middle); p.t.localRotation = q * p.rot; }
            }
            if (rotors.Count == 0) return;
            spin = Mathf.Repeat(spin + dt * 1100f, 360f);
            foreach (var p in rotors) p.t.localRotation = p.rot * Quaternion.AngleAxis(spin, p.axle);
        }
    }
}
