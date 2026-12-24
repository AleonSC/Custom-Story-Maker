using System;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>The geometry behind dragging handles in the 3D view.</summary>
    public static class GizmoMath
    {
        /// <summary>How far along an axis line the mouse ray passes closest.</summary>
        public static float AlongAxis(Vector3 from, Vector3 dir, Vector3 origin, Vector3 axis)
        {
            float b = Vector3.Dot(dir, axis), denom = 1f - b * b;
            var w = origin - from;
            if (denom < 1e-4f) return 0f;                                  // looking straight down the axis
            return (b * Vector3.Dot(dir, w) - Vector3.Dot(axis, w)) / denom;
        }

        public static bool OnPlane(Vector3 from, Vector3 dir, Vector3 point, Vector3 normal, out Vector3 hit)
        {
            hit = point;
            float d = Vector3.Dot(dir, normal);
            if (Mathf.Abs(d) < 1e-3f) return false;
            float t = Vector3.Dot(point - from, normal) / d;
            if (t < 0f) return false;
            hit = from + dir * t;
            return true;
        }

        /// <summary>Signed angle in degrees from a to b around an axis, matching the way Unity turns things.</summary>
        public static float Angle(Vector3 a, Vector3 b, Vector3 axis) =>
            Mathf.Atan2(Vector3.Dot(axis, Vector3.Cross(a, b)), Vector3.Dot(a, b)) * Mathf.Rad2Deg;

        public static float Snap(float v, float step) => step <= 0f ? v : (float)Math.Round(v / step) * step;
        public static Vector3 Snap(Vector3 v, float step) => new Vector3(Snap(v.x, step), Snap(v.y, step), Snap(v.z, step));

        public static Quaternion AngleAxis(float degrees, Vector3 axis)
        {
            float a = degrees * MathX.Deg * 0.5f, s = Mathf.Sin(a);
            axis = axis.normalized;
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(a));
        }

        /// <summary>Distance in pixels from a point to a line segment.</summary>
        public static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = d.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return (a + d * t - p).magnitude;
        }

        /// <summary>Does the line from a to b go through a trigger area? Both points are in the area's own space.</summary>
        public static bool Crosses(VolumeShape shape, Vector3 a, Vector3 b)
        {
            float t0 = 0f, t1 = 1f; var d = b - a;
            bool Slab(float from, float along)
            {
                if (Mathf.Abs(along) < 1e-7f) return Mathf.Abs(from) <= 0.5f;
                float x = (-0.5f - from) / along, y = (0.5f - from) / along;
                t0 = Mathf.Max(t0, Mathf.Min(x, y)); t1 = Mathf.Min(t1, Mathf.Max(x, y));
                return t0 <= t1;
            }
            bool Round(float aa, float ad, float dd)
            {
                if (dd < 1e-9f) return aa <= 0.25f;
                float under = ad * ad - dd * (aa - 0.25f);
                if (under < 0f) return false;
                under = Mathf.Sqrt(under);
                t0 = Mathf.Max(t0, (-ad - under) / dd); t1 = Mathf.Min(t1, (-ad + under) / dd);
                return t0 <= t1;
            }
            switch (shape)
            {
                case VolumeShape.Sphere: return Round(Vector3.Dot(a, a), Vector3.Dot(a, d), Vector3.Dot(d, d));
                case VolumeShape.Cylinder: return Slab(a.y, d.y) && Round(a.x * a.x + a.z * a.z, a.x * d.x + a.z * d.z, d.x * d.x + d.z * d.z);
                default: return Slab(a.x, d.x) && Slab(a.y, d.y) && Slab(a.z, d.z);
            }
        }

        /// <summary>Is a point inside a trigger area? The point is in the area's own space, where the area is one unit across.</summary>
        public static bool Inside(VolumeShape shape, Vector3 p)
        {
            switch (shape)
            {
                case VolumeShape.Sphere: return p.sqrMagnitude <= 0.25f;
                case VolumeShape.Cylinder: return p.x * p.x + p.z * p.z <= 0.25f && Mathf.Abs(p.y) <= 0.5f;
                default: return Mathf.Abs(p.x) <= 0.5f && Mathf.Abs(p.y) <= 0.5f && Mathf.Abs(p.z) <= 0.5f;
            }
        }
    }
}
