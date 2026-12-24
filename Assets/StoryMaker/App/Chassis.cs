using UnityEngine;

namespace StoryMaker
{
    /// <summary>The size of something that drives along the ground, and how it rolls. The author's recordings and the player's car share it.</summary>
    public sealed class Chassis
    {
        /// <summary>Half its size and where its middle is, seen along the way it drives.</summary>
        public readonly Vector3 half, middle;
        /// <summary>How the object is turned while it drives straight ahead on flat ground.</summary>
        public readonly Quaternion sit;
        /// <summary>How far its own origin is above the ground.</summary>
        public readonly float above;
        /// <summary>1 for a car, less for something small.</summary>
        public readonly float size;

        /// <param name="now">How it is turned in the world.</param>
        /// <param name="yaw">Which way it is heading.</param>
        /// <param name="solid">Only what can be bumped into counts, and not a glow on the road, say.</param>
        public Chassis(Transform t, Quaternion now, out float yaw, bool solid = false)
        {
            solid = solid && t.GetComponentInChildren<Collider>() != null;
            Measure(t, now, solid, out var full, out _);
            // Things drive forwards, unless they are clearly longer the other way, like a train seen from the side.
            bool sideways = full.x > full.z * 2.5f;
            yaw = Heading(now * (sideways ? Vector3.right : Vector3.forward));
            var level = Quaternion.Euler(0, yaw, 0);
            sit = Quaternion.Angle(now * Quaternion.Inverse(level), Quaternion.identity) < 45f || sideways && (now * Vector3.up).y > 0.7f
                ? Quaternion.Euler(0, sideways ? -90f : 0f, 0) : Quaternion.Inverse(level) * now;
            Measure(t, now * Quaternion.Inverse(sit), solid, out half, out middle);
            size = Mathf.Clamp(Mathf.Sqrt(half.z * 0.5f), 0.35f, 1.5f);
            above = Navigator.Ground(t.position, out var y, 0.5f, 6f) ? Mathf.Max(0f, t.position.y - y) : 0f;
        }

        public static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        static void Measure(Transform t, Quaternion along, bool solid, out Vector3 half, out Vector3 middle)
        {
            var q = Quaternion.Inverse(along); Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.gameObject.layer == Looks.HandleLayer || solid && !r.TryGetComponent<Collider>(out _)) continue;
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                    var p = q * (r.transform.TransformPoint(corner) - t.position);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            bool any = lo.x <= hi.x;
            half = any ? Vector3.Max((hi - lo) / 2f, Vector3.one * 0.05f) : Vector3.one * 0.25f; middle = any ? (hi + lo) / 2f : Vector3.zero;
        }

        /// <summary>Moves on by one frame, following the ground. False when there is none under it any more.</summary>
        /// <param name="at">Where the object's origin is.</param>
        /// <param name="frame">The way it drives, tilted with the ground.</param>
        /// <param name="wheel">Degrees the front wheels are turned.</param>
        public bool Roll(ref Vector3 at, ref Quaternion frame, float speed, float wheel, float dt)
        {
            // It turns round its back wheels, like a car does.
            float heading = Heading(frame * Vector3.forward), axles = half.z * 1.2f, bend = Steering.Bend(speed, wheel, axles) * dt;
            Vector3 was = Quaternion.Euler(0, heading, 0) * Vector3.forward, now = Quaternion.Euler(0, heading + bend, 0) * Vector3.forward;
            at += was * (speed * dt) + (now - was) * (axles / 2f);
            frame = Quaternion.AngleAxis(bend, Vector3.up) * frame;

            // The ground is felt at the front, the back and both sides, a little above and well below where the slope so far says it is.
            Vector3 foot = at + Vector3.down * above, up = frame * Vector3.up, right = Vector3.Cross(Vector3.up, now);
            Vector3 l = now * (half.z * 0.6f), w = right * (half.x * 0.6f), c = now * middle.z + right * middle.x;
            float climb = Mathf.Clamp(half.z * 0.4f, 0.12f, 0.7f);
            bool any = false;
            float Height(Vector3 off)
            {
                var p = foot + off; p.y -= (up.x * off.x + up.z * off.z) / up.y;
                if (!Navigator.Ground(p, out var y, climb, 6f)) return p.y;
                any = true; return y;
            }
            float front = Height(c + l), back = Height(c - l), one = Height(c + w), other = Height(c - w);
            var slope = Vector3.Cross(l * 2f + Vector3.up * (front - back), w * 2f + Vector3.up * (one - other)).normalized;
            if (slope.y < 0.75f) slope = up;                                      // a wall or a cliff edge
            frame = Quaternion.Slerp(frame, Quaternion.LookRotation(Vector3.ProjectOnPlane(now, slope), slope), 1f - Mathf.Exp(-18f * dt));
            float ground = (front + back + one + other) / 4f + (slope.x * c.x + slope.z * c.z) / slope.y;
            at.y = Mathf.MoveTowards(foot.y, ground, (Mathf.Abs(speed) * 0.7f + 2.5f) * dt) + above;
            return any;
        }
    }
}
