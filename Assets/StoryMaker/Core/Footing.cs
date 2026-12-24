using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Remembers how high everything in a scene stands above the ground, so it can go up and down with it.</summary>
    public sealed class Footing
    {
        sealed class Foot { public SceneObject o; public Vector3 pos, up, at; public float ground; }
        readonly List<Foot> feet = new List<Foot>();

        public Footing(Land land, List<SceneObject> objects)
        {
            var inside = Inside(objects);
            foreach (var o in objects)
            {
                if (!string.IsNullOrEmpty(o.parent) && objects.Exists(p => p.id == o.parent)) continue;
                if (!Loose(inside, o)) { Add(o, o.pos, Vector3.up); continue; }
                // The trees of a wood each follow the ground where they stand.
                var x = Xf.Of(o); var up = Xf.Div(MathX.Inverse(x.rot) * Vector3.up, x.scale);
                foreach (var c in inside[o.id]) Add(c, x.Point(c.pos), up);
            }
            void Add(SceneObject o, Vector3 at, Vector3 up) { if (land.Over(at.x, at.z)) feet.Add(new Foot { o = o, pos = o.pos, up = up, at = at, ground = land.Height(at.x, at.z) }); }
        }

        /// <summary>Moves what stands on changed ground, and gives back which objects those were.</summary>
        public List<SceneObject> Follow(Land land)
        {
            var moved = new List<SceneObject>();
            foreach (var f in feet)
            {
                float by = land.Height(f.at.x, f.at.z) - f.ground; var to = f.pos + f.up * by;
                if (Mathf.Abs(by) < 0.0005f) to = f.pos; else to = new Vector3(Mathf.Round(to.x * 1000f) / 1000f, Mathf.Round(to.y * 1000f) / 1000f, Mathf.Round(to.z * 1000f) / 1000f);
                if (f.o.pos == to) continue;
                f.o.pos = to; moved.Add(f.o);
            }
            return moved;
        }

        public void Restore() { foreach (var f in feet) f.o.pos = f.pos; }

        // ---- What stands on what ----

        static Dictionary<string, List<SceneObject>> Inside(List<SceneObject> objects)
        {
            var r = new Dictionary<string, List<SceneObject>>();
            foreach (var o in objects) if (!string.IsNullOrEmpty(o.parent)) { if (!r.TryGetValue(o.parent, out var l)) r[o.parent] = l = new List<SceneObject>(); l.Add(o); }
            return r;
        }

        /// <summary>A collection of separate things, like a wood or a camp, rather than one building.</summary>
        public static bool Loose(List<SceneObject> objects, SceneObject o) => Loose(Inside(objects), o);

        static bool Loose(Dictionary<string, List<SceneObject>> inside, SceneObject o)
        {
            if (o.kind != ObjKind.Group || !inside.TryGetValue(o.id, out var parts) || parts.FindAll(c => c.kind == ObjKind.Group).Count < 5) return false;
            Vector2 lo = Vector2.one * 1e6f, hi = -lo; float floor = 0f;
            foreach (var c in parts)
            {
                lo = Vector2.Min(lo, new Vector2(c.pos.x, c.pos.z)); hi = Vector2.Max(hi, new Vector2(c.pos.x, c.pos.z));
                // A floor or a road of its own holds everything together.
                if (c.kind == ObjKind.Shape && SetPieces.IsRoof(c)) return false;
                if (c.kind == ObjKind.Shape) floor += c.scale.x * c.scale.z;
            }
            var s = hi - lo;
            return Mathf.Max(s.x, s.y) > 10f && floor < s.x * s.y * 0.35f;
        }

        /// <summary>The part of something that touches the ground, as a box that is turned with it.</summary>
        /// <param name="middle">The middle of its underside, in the scene.</param>
        public static bool Base(List<SceneObject> objects, SceneObject o, out Vector3 middle, out float halfX, out float halfZ, out float yaw)
        {
            var inside = Inside(objects); var root = Xf.World(objects, o); yaw = Mathf.Repeat(MathX.ToEuler(root.rot).y, 360f);
            var back = MathX.Euler(0, -yaw, 0); var found = new List<(Vector3 lo, Vector3 hi)>(); float low = float.MaxValue;
            void Add(SceneObject x, Xf w, int depth)
            {
                if (x.shape != null && !x.hidden)
                {
                    Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
                    for (int i = 0; i < 8; i++) { var p = back * w.Point(new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                    found.Add((lo, hi)); low = Mathf.Min(low, lo.y);
                }
                if (depth < 32 && inside.TryGetValue(x.id, out var parts)) foreach (var c in parts) Add(c, w.Child(Xf.Of(c)), depth + 1);
            }
            Add(o, root, 0);
            middle = root.pos; halfX = halfZ = 0f; if (found.Count == 0) return false;
            // Set pieces are built on a floor at zero, and anything sticking out below that is a foundation.
            if (o.kind == ObjKind.Group) low = root.pos.y;
            Vector3 a = Vector3.one * float.MaxValue, b = -a;
            foreach (var (lo, hi) in found) if (lo.y < low + 0.3f) { a = Vector3.Min(a, lo); b = Vector3.Max(b, hi); }
            if (a.x > b.x) return false;
            middle = MathX.Euler(0, yaw, 0) * new Vector3((a.x + b.x) / 2f, 0f, (a.z + b.z) / 2f); middle.y = low; halfX = (b.x - a.x) / 2f; halfZ = (b.z - a.z) / 2f;
            return true;
        }

        /// <summary>Flattens the ground under something wide, such as a house, so no hill comes up through its floor.</summary>
        /// <param name="anyway">Also for small things.</param>
        public static Patch Level(Land land, List<SceneObject> objects, SceneObject o, bool anyway = false)
        {
            if (Loose(objects, o) || !Base(objects, o, out var m, out var x, out var z, out var yaw)) return Patch.None;
            if (!anyway && (Mathf.Min(x, z) < 1.75f || Mathf.Max(x, z) > 40f)) return Patch.None;
            float lo = float.MaxValue, hi = float.MinValue; var turn = MathX.Euler(0, yaw, 0);
            for (int j = -4; j <= 4; j++) for (int i = -4; i <= 4; i++) { var p = m + turn * new Vector3(x * i / 4f, 0, z * j / 4f); float y = land.Height(p.x, p.z); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y); }
            if (hi - m.y < 0.03f && m.y - lo < 0.03f) return Patch.None;
            return land.Level(m, x + 0.4f, z + 0.4f, yaw, Mathf.Clamp(Mathf.Max(hi - m.y, m.y - lo) * 2.5f, 1.5f, 12f));
        }

        /// <summary>Puts each part of something loose down on the ground where it is.</summary>
        public static bool Settle(Land land, List<SceneObject> objects, SceneObject o)
        {
            var inside = Inside(objects); if (!Loose(inside, o)) return false;
            var x = Xf.World(objects, o); var up = Xf.Div(MathX.Inverse(x.rot) * Vector3.up, x.scale);
            foreach (var c in inside[o.id]) { var p = x.Point(c.pos); if (land.Over(p.x, p.z)) c.pos += up * (land.Height(p.x, p.z) - x.pos.y); }
            return true;
        }
    }
}
