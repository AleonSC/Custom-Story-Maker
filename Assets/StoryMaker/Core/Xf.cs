using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Position, rotation and scale worked out without a Unity Transform.</summary>
    public struct Xf
    {
        public Vector3 pos, scale;
        public Quaternion rot;

        public static readonly Xf Identity = new Xf { rot = Quaternion.identity, scale = Vector3.one };

        public static Xf Of(SceneObject o) => new Xf { pos = o.pos, rot = MathX.Euler(o.rot), scale = o.scale };

        public Vector3 Point(Vector3 p) => rot * Mul(p, scale) + pos;
        public Vector3 InversePoint(Vector3 p) => Div(MathX.Inverse(rot) * (p - pos), scale);
        public Xf Child(Xf c) => new Xf { pos = Point(c.pos), rot = rot * c.rot, scale = Mul(scale, c.scale) };
        public Xf ToLocal(Xf world) => new Xf { pos = InversePoint(world.pos), rot = MathX.Inverse(rot) * world.rot, scale = Div(world.scale, scale) };

        public static Vector3 Mul(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        static float D(float a, float b) => Mathf.Abs(b) < 1e-5f ? a : a / b;
        public static Vector3 Div(Vector3 a, Vector3 b) => new Vector3(D(a.x, b.x), D(a.y, b.y), D(a.z, b.z));

        public static Xf World(List<SceneObject> objects, SceneObject o)
        {
            var x = Of(o);
            var p = o;
            for (int guard = 0; guard < 64 && !string.IsNullOrEmpty(p.parent); guard++)
            {
                var id = p.parent;
                p = objects.Find(k => k.id == id);
                if (p == null) break;
                x = Of(p).Child(x);
            }
            return x;
        }

        public void ApplyTo(SceneObject o) { o.pos = Round(pos, 1000f); o.rot = Round(MathX.ToEuler(rot), 100f); o.scale = Round(scale, 1000f); }
        static Vector3 Round(Vector3 v, float f) => new Vector3(Mathf.Round(v.x * f) / f, Mathf.Round(v.y * f) / f, Mathf.Round(v.z * f) / f);
    }
}
