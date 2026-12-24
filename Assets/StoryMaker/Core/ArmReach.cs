using UnityEngine;

namespace StoryMaker
{
    /// <summary>Works out how an arm has to bend for its wrist to be somewhere.</summary>
    public static class ArmReach
    {
        public struct Bend { public Quaternion upper, lower; public Vector3 elbow, wrist; }

        /// <summary>A rotation with the bone running along <paramref name="along"/> and bending the way elbows do, away from <paramref name="pole"/>.</summary>
        static Quaternion Bone(Vector3 along, Vector3 x)
        {
            var y = -along; x = (x - y * Vector3.Dot(x, y)).normalized;
            return MathX.Axes(x, y, Vector3.Cross(x, y));
        }

        /// <param name="elbowTo">The direction the elbow points when the arm is bent.</param>
        public static Bend Solve(Vector3 shoulder, Vector3 wrist, Vector3 elbowTo, float upper, float lower)
        {
            var d = wrist - shoulder; float len = d.magnitude;
            if (len < 1e-4f) { d = Vector3.down; len = 1e-4f; } else d /= len;
            // Never quite straight, and never folded flat.
            len = Mathf.Clamp(len, Mathf.Abs(upper - lower) + 0.02f, (upper + lower) * 0.998f);
            var side = elbowTo - d * Vector3.Dot(elbowTo, d);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right);
            side.Normalize();
            float along = (upper * upper - lower * lower + len * len) / (2 * len), off = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            var b = new Bend { elbow = shoulder + d * along + side * off, wrist = shoulder + d * len };
            var x = Vector3.Cross(d, side);
            b.upper = Bone((b.elbow - shoulder).normalized, x); b.lower = Bone((b.wrist - b.elbow).normalized, x);
            return b;
        }
    }
}
