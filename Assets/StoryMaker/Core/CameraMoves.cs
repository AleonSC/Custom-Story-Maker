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
            if (i >= 0 && i <= last) return l[i];
            var end = i < 0 ? l[0] : l[last];
            var m = l[i < 0 ? -i : 2 * last - i];
            return new CameraMoment
            {
                pos = end.pos * 2f - m.pos, zoom = end.zoom * 2f - m.zoom,
                rot = new Quaternion(end.rot.x * 2f - m.rot.x, end.rot.y * 2f - m.rot.y, end.rot.z * 2f - m.rot.z, end.rot.w * 2f - m.rot.w)
            };
        }

        /// <summary>Where the camera is some seconds into the move. Before the start and after the end it stands still.</summary>
        public static CameraMoment At(CameraMove move, float time)
        {
            var l = move.moments; int last = l.Count - 1;
            float at = move.seconds > 0f ? Mathf.Clamp01(time / move.seconds) * last : last;
            int i = Mathf.Clamp(Mathf.FloorToInt(at), 0, last - 1);
            float t = at - i;
            CameraMoment b = l[i], c = l[i + 1], a = i > 0 ? l[i - 1] : b, d = i + 2 <= last ? l[i + 2] : c;
            c.rot = Near(c.rot, b.rot); a.rot = Near(a.rot, b.rot); d.rot = Near(d.rot, c.rot);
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
