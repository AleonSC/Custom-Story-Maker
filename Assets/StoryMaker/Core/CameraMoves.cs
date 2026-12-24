using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Turns a hand-flown take into a smooth <see cref="CameraMove"/>, and reads it back at any moment.</summary>
    public static class CameraMoves
    {
        public const float MaxSeconds = 180f;
        const float PerSecond = 12f;                       // moments kept; the curve through them fills in the rest
        const float Grid = 60f;                            // how finely a take is looked at while smoothing it

        /// <summary>Where the camera was during recording, measured from the camera object.</summary>
        public struct Sample { public float time; public CameraMoment at; }

        /// <param name="smooth">0 = as recorded, 1 = very smooth. The first and last pictures always stay where they were.</param>
        public static CameraMove Make(List<Sample> take, float smooth)
        {
            if (take == null || take.Count < 2) return null;
            float start = take[0].time, length = take[take.Count - 1].time - start;
            if (length <= 0.05f) return null;

            // Even steps first, so uneven frame rates make no difference.
            int fine = Mathf.Max(2, Mathf.RoundToInt(length * Grid) + 1);
            var even = new List<CameraMoment>(fine);
            for (int i = 0, k = 0; i < fine; i++)
            {
                float t = start + length * i / (fine - 1);
                while (k < take.Count - 2 && take[k + 1].time < t) k++;
                float span = take[k + 1].time - take[k].time;
                var a = take[k].at; var b = take[k + 1].at;
                var m = Mix(a, b, span > 0f ? Mathf.Clamp01((t - take[k].time) / span) : 1f);
                if (i > 0) m.rot = Near(m.rot, even[i - 1].rot);
                even.Add(m);
            }

            // In steps. Never reaches further than half the take, or a short one would be flattened.
            float spread = Mathf.Min(Mathf.Lerp(0.03f, 0.5f, Mathf.Clamp01(smooth)) / length, 1f / 6f) * (fine - 1);
            int count = Mathf.Max(2, Mathf.RoundToInt(length * PerSecond) + 1);
            var move = new CameraMove { seconds = length };
            for (int i = 0; i < count; i++) move.moments.Add(Average(even, (fine - 1) * (float)i / (count - 1), spread));
            return move;
        }

        /// <summary>A weighted average of what happened around one moment.</summary>
        static CameraMoment Average(List<CameraMoment> l, float at, float spread)
        {
            int from = Mathf.FloorToInt(at - spread * 3f), to = Mathf.CeilToInt(at + spread * 3f);
            Vector3 pos = Vector3.zero; float x = 0, y = 0, z = 0, w = 0, zoom = 0, sum = 0;
            for (int i = from; i <= to; i++)
            {
                float d = (i - at) / spread, k = Mathf.Exp(-0.5f * d * d);
                var m = Beyond(l, i);
                pos += m.pos * k; zoom += m.zoom * k; sum += k;
                x += m.rot.x * k; y += m.rot.y * k; z += m.rot.z * k; w += m.rot.w * k;
            }
            return new CameraMoment { pos = pos / sum, rot = Unit(new Quaternion(x, y, z, w)), zoom = zoom / sum };
        }

        /// <summary>Past either end the path carries on mirrored through the end point, which is what keeps the ends in place.</summary>
        static CameraMoment Beyond(List<CameraMoment> l, int i)
        {
            int last = l.Count - 1;
            return i < 0 ? Mirror(l[-i], l[0]) : i > last ? Mirror(l[2 * last - i], l[last]) : l[i];
        }

        static CameraMoment Mirror(CameraMoment m, CameraMoment end) => new CameraMoment
        {
            pos = end.pos * 2f - m.pos, zoom = end.zoom * 2f - m.zoom,
            rot = new Quaternion(end.rot.x * 2f - m.rot.x, end.rot.y * 2f - m.rot.y, end.rot.z * 2f - m.rot.z, end.rot.w * 2f - m.rot.w)
        };

        // ---- Going round and round ----

        /// <summary>Whether the end came back near enough to the start to be led all the way there.</summary>
        public static bool CanJoin(CameraMove move)
        {
            var l = move.moments; float length = 0f;
            for (int i = 1; i < l.Count; i++) length += (l[i].pos - l[i - 1].pos).magnitude;
            return Meet(l[0], l[l.Count - 1], length);
        }

        /// <summary>Whether two places along a path are near enough to be made one.</summary>
        /// <param name="length">How far it is from one to the other along the path.</param>
        public static bool Meet(CameraMoment start, CameraMoment end, float length) => (end.pos - start.pos).magnitude <= Mathf.Min(8f, Mathf.Max(0.02f, length * 0.25f)) && Turn(end.rot, start.rot) < 75f;

        /// <summary>Bends the second half of a move so that it ends exactly where it started.</summary>
        public static void Join(CameraMove move)
        {
            var l = move.moments; int last = l.Count - 1;
            var gap = l[0].pos - l[last].pos; float zoom = l[0].zoom - l[last].zoom;
            var turn = Near(l[0].rot * MathX.Inverse(l[last].rot), Quaternion.identity);
            // Also arriving the way it sets off, or it would swerve there. Unless it had come to a stop.
            var swerve = Vector3.zero;
            if (last >= 4)
            {
                Vector3 off = (l[1].pos - l[0].pos) * 1.5f - (l[2].pos - l[1].pos) * 0.5f, on = (l[last].pos - l[last - 1].pos) * 1.5f - (l[last - 1].pos - l[last - 2].pos) * 0.5f;
                if (on.magnitude > off.magnitude * 0.4f) swerve = (off - on) * (last * 0.5f);
            }
            for (int i = 1; i <= last; i++)
            {
                float k = MathX.Smooth(0.5f, 1f, (float)i / last), u = Mathf.Max(0f, 2f * i / last - 1f);
                var m = l[i];
                m.pos += gap * k + swerve * (u * u * (u - 1f)); m.zoom += zoom * k;
                m.rot = Unit(new Quaternion(turn.x * k, turn.y * k, turn.z * k, 1f + (turn.w - 1f) * k) * m.rot);
                l[i] = m;
            }
        }

        /// <summary>Whether a move ends where it began, so it can go on for ever without a jump.</summary>
        public static bool Joined(CameraMove move) => (move.moments[move.moments.Count - 1].pos - move.moments[0].pos).magnitude < 0.005f && Turn(move.moments[move.moments.Count - 1].rot, move.moments[0].rot) < 0.5f;

        /// <summary>The angle between two directions, in degrees.</summary>
        static float Turn(Quaternion a, Quaternion b) => 2f * Mathf.Acos(Mathf.Min(1f, Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;

        /// <summary>Where the camera is some seconds into the move. Before the start and after the end it stands still.</summary>
        /// <param name="round">It is <see cref="Joined"/> and repeats, so it doesn't slow down at the ends.</param>
        public static CameraMoment At(CameraMove move, float time, bool round = false)
        {
            var l = move.moments; int last = l.Count - 1;
            float at = move.seconds > 0f ? Mathf.Clamp01(time / move.seconds) * last : last;
            int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, last - 1);
            float t = at - i;
            CameraMoment b = l[i], c = l[i + 1]; c.rot = Near(c.rot, b.rot);
            CameraMoment a = i > 0 ? l[i - 1] : round ? l[last - 1] : Mirror(c, b), d = i + 2 <= last ? l[i + 2] : round ? l[1] : Mirror(b, c);
            a.rot = Near(a.rot, b.rot); d.rot = Near(d.rot, c.rot);
            // A smooth curve that goes exactly through every moment.
            float t2 = t * t, t3 = t2 * t;
            float ka = 0.5f * (-t3 + 2f * t2 - t), kb = 0.5f * (3f * t3 - 5f * t2 + 2f), kc = 0.5f * (-3f * t3 + 4f * t2 + t), kd = 0.5f * (t3 - t2);
            return new CameraMoment
            {
                pos = a.pos * ka + b.pos * kb + c.pos * kc + d.pos * kd,
                zoom = a.zoom * ka + b.zoom * kb + c.zoom * kc + d.zoom * kd,
                rot = Unit(new Quaternion(a.rot.x * ka + b.rot.x * kb + c.rot.x * kc + d.rot.x * kd, a.rot.y * ka + b.rot.y * kb + c.rot.y * kc + d.rot.y * kd,
                    a.rot.z * ka + b.rot.z * kb + c.rot.z * kc + d.rot.z * kd, a.rot.w * ka + b.rot.w * kb + c.rot.w * kc + d.rot.w * kd))
            };
        }

        /// <summary>Null when a move can't be played, for files that were edited by hand or damaged.</summary>
        public static CameraMove Repair(CameraMove m)
        {
            if (m?.moments == null || m.moments.Count < 2 || float.IsNaN(m.seconds) || float.IsInfinity(m.seconds)) return null;
            m.seconds = Mathf.Clamp(m.seconds, 0.1f, MaxSeconds * 10f);
            return m;
        }

        static CameraMoment Mix(CameraMoment a, CameraMoment b, float t)
        {
            var q = Near(b.rot, a.rot);
            return new CameraMoment
            {
                pos = Vector3.LerpUnclamped(a.pos, b.pos, t), zoom = MathX.Lerp(a.zoom, b.zoom, t),
                rot = Unit(new Quaternion(MathX.Lerp(a.rot.x, q.x, t), MathX.Lerp(a.rot.y, q.y, t), MathX.Lerp(a.rot.z, q.z, t), MathX.Lerp(a.rot.w, q.w, t)))
            };
        }

        /// <summary>Two opposite quaternions are the same rotation; this picks the one closer to another.</summary>
        static Quaternion Near(Quaternion q, Quaternion to) => q.x * to.x + q.y * to.y + q.z * to.z + q.w * to.w < 0f ? new Quaternion(-q.x, -q.y, -q.z, -q.w) : q;

        static Quaternion Unit(Quaternion q)
        {
            float n = Mathf.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return n < 1e-5f ? Quaternion.identity : new Quaternion(q.x / n, q.y / n, q.z / n, q.w / n);
        }
    }
}
