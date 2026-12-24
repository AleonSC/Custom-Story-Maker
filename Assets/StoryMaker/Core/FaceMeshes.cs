using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    public struct FaceShape
    {
        public float smile, open, wide;         // mouth
        public float browRaise, browAngle;      // degrees; positive angle = inner ends down (angry)
        public float lids;                      // 1 = open, 0 = shut
        public static FaceShape Lerp(FaceShape a, FaceShape b, float t) => new FaceShape
        {
            smile = MathX.Lerp(a.smile, b.smile, t), open = MathX.Lerp(a.open, b.open, t), wide = MathX.Lerp(a.wide, b.wide, t),
            browRaise = MathX.Lerp(a.browRaise, b.browRaise, t), browAngle = MathX.Lerp(a.browAngle, b.browAngle, t), lids = MathX.Lerp(a.lids, b.lids, t)
        };
    }

    public sealed class FacePart
    {
        public MeshData mesh;
        public string slot;          // see FaceMeshes.Slot
        public string group;         // "gaze" turns with the eye, "upper"/"lower" are lids
        public float smooth;
    }

    /// <summary>The parts of the face that move: eyes, lids and mouth.</summary>
    public static class FaceMeshes
    {
        public const string Inside = "#4A1A1B", Teeth = "#F4F0E6";

        /// <summary>What rosy skin does to the skin colour, from 0 (nothing) to 1.</summary>
        public static Color Flushed(float t) => Color.Lerp(Color.white, new Color(1f, 0.72f, 0.66f), t);

        /// <summary>A face part's colour: a colour key, a key made darker or lighter ("eyes*0.4"), or a #hex colour.</summary>
        public static Color Slot(CharacterDef d, string s)
        {
            if (s[0] == '#') return Hex.Parse(s);
            if (s == "brows") s = "hair*0.8";
            int by = s.IndexOf('*');
            if (by < 0) return CharacterCatalog.Color(d, s);
            float k = Val.Num(s.Substring(by + 1)); var c = CharacterCatalog.Color(d, s.Substring(0, by));
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), 1);
        }

        public static FaceShape Shape(string expression, float talk)
        {
            var s = new FaceShape { lids = 1f, wide = 1f, smile = 0.36f };
            switch (expression)
            {
                case "Happy": s.smile = 1f; s.wide = 1.16f; s.browRaise = 0.35f; s.lids = 0.86f; s.open = 0.42f; break;
                case "Sad": s.smile = -0.85f; s.browAngle = -17; s.browRaise = 0.1f; s.lids = 0.72f; s.wide = 0.9f; break;
                case "Angry": s.smile = -0.55f; s.browAngle = 21; s.browRaise = -0.55f; s.lids = 0.74f; s.wide = 0.95f; break;
                case "Surprised": s.smile = 0f; s.open = 0.85f; s.wide = 0.72f; s.browRaise = 1.15f; s.lids = 1.2f; break;
                case "Scared": s.smile = -0.5f; s.open = 0.35f; s.wide = 1.05f; s.browRaise = 0.8f; s.browAngle = -15; s.lids = 1.2f; break;
                case "Smug": s.smile = 0.65f; s.wide = 1f; s.browAngle = 9; s.browRaise = 0.1f; s.lids = 0.62f; break;
                case "Sleepy": s.smile = 0f; s.lids = 0.32f; s.browRaise = 0.25f; s.browAngle = -5; break;
            }
            s.open = Mathf.Max(s.open, talk);
            return s;
        }

        /// <summary>Right eye, centred on the eyeball. Mirror X for the left.</summary>
        public static List<FacePart> EyeParts(FaceModel f)
        {
            float r = f.eyeR;
            var l = new List<FacePart>
            {
                Part(Cap(r, 0, 100, 12, 32), "#F6F3EE", "gaze", 0.7f),
                Part(Cap(r * 1.006f, 0, 30.5f, 4, 32), "eyes*0.5", "gaze", 0.8f),              // dark rim, iris, lighter ring, pupil
                Part(Cap(r * 1.010f, 0, 28f, 4, 32), "eyes", "gaze", 0.8f),
                Part(Turned(Cap(r * 1.013f, 0, 19.5f, 4, 28), MathX.Euler(4, 0, 0)), "eyes*1.4", "gaze", 0.8f),
                Part(Cap(r * 1.022f, 0, 13.5f, 3, 28), "#0B0A0E", "gaze", 0.9f),
                Part(Bright(Turned(Cap(r * 1.034f, 0, 6.5f, 2, 16), MathX.Euler(-13, 12, 0))), "#FFFFFF", "gaze", 0.9f),
                Part(Bright(Turned(Cap(r * 1.034f, 0, 3f, 2, 12), MathX.Euler(9, -8, 0))), "#FFFFFF", "gaze", 0.9f),
                Part(Cap(r * 1.075f, 0, 91, 12, 32), "skin", "upper", 0.35f),
                Part(Cap(r * 1.065f, 0, 91, 12, 32), "skin", "lower", 0.35f),
            };
            if (f.lash > 0.05f) l.Add(Part(Ends(Band(r, 88.5f - 3f * f.lash, 92.5f + 1.5f * f.lash, r * 1.080f, r * (1.092f + 0.07f * f.lash)), r), "#2B1C18", "upper", 0.2f));
            return l;
        }

        /// <summary>Lids are half-shells that swing over the eyeball.</summary>
        public static Quaternion LidRotation(FaceModel f, string group, float open)
        {
            if (group == "gaze") return Quaternion.identity;
            open = Mathf.Clamp(open, 0f, 1.25f);
            return group == "upper" ? MathX.Euler(0, 0, f.eyeTilt) * MathX.Euler(-MathX.Lerp(72, 115, open), 0, 0) : MathX.Euler(0, 0, f.eyeTilt) * MathX.Euler(MathX.Lerp(107, 112, open), 0, 0);
        }

        public static Quaternion BrowRotation(FaceModel f, float angle) => MathX.Euler(0, 0, f.browAngle + angle);

        // ---- Mouth ----

        const int Cols = 23, Across = 7;
        public sealed class MouthMesh { public MeshData lips, inside, teeth; }

        public static MouthMesh Mouth(FaceModel f, FaceShape s)
        {
            var m = new MouthMesh { lips = new MeshData(), inside = new MeshData(), teeth = new MeshData() };
            float w = f.mouthW * s.wide, open = s.open * 0.0125f, lip = f.lip * (1 - 0.22f * Mathf.Max(0, s.smile));        // a smile stretches the lips thinner
            Vector3 At(float x, float y, float lift) => new Vector3(x, y, f.Z(x, y) + lift);
            float Bump(float x, float at, float wide) => Mathf.Exp(-(x - at) * (x - at) / (wide * wide));
            var top = new Vector3[Across, Cols]; var bot = new Vector3[Across, Cols]; var gap = new Vector3[2, Cols]; var bite = new Vector3[2, Cols];
            for (int i = 0; i < Cols; i++)
            {
                float u = -1 + 2f * i / (Cols - 1), a = Mathf.Abs(u), arc = Mathf.Max(0, 1 - u * u), x = u * w;
                // The line where the lips meet dips in the middle, where the upper lip is fullest.
                float y = f.mouthY + s.smile * 0.0068f * (u * u - 0.35f) - 0.0007f * Bump(u, 0, 0.2f) + 0.0004f * Bump(a, 0.42f, 0.2f), o = open * Mathf.Sqrt(arc);
                float up = lip * (0.05f + 1.12f * Mathf.Pow(arc, 0.75f)) * (1 + 0.12f * Bump(a, 0.25f, 0.15f) - 0.20f * Bump(u, 0, 0.11f)), low = lip * (0.05f + 1.42f * Mathf.Pow(arc, 0.8f)), full = 0.25f + 0.75f * arc;
                float yt = y + o * 0.42f, yb = y - o;
                for (int k = 0; k < Across; k++)
                {
                    float v = k / (Across - 1f), round = Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)), tuck = v > 0.8f ? (v - 0.8f) * 5 : 0;
                    top[k, i] = At(x, yt + up * (1 - v), 0.0002f + f.lip * 0.34f * round * full + 0.0002f * tuck);
                    bot[Across - 1 - k, i] = At(x, yb - low * (1 - v), 0.0002f + f.lip * 0.50f * round * full + 0.0002f * tuck);
                }
                gap[0, i] = At(x, yt + 0.00040f, 0.0010f); gap[1, i] = At(x, yb - 0.00030f, 0.0010f);
                float show = Mathf.Min(0.0066f, (yt - yb) * 0.80f) * (a < 0.9f ? 1 : 0);
                bite[0, i] = At(x * 0.9f, yt + 0.0002f, 0.0014f); bite[1, i] = At(x * 0.9f, yt - show, 0.0014f);
            }
            Strip(m.lips, top, Across); Strip(m.lips, bot, Across); Strip(m.inside, gap, 2); if (open > 0.0008f) Strip(m.teeth, bite, 2);
            m.lips.Smooth(120);
            for (int i = 0; i < m.lips.n.Count; i++) m.lips.n[i] = (m.lips.n[i] + new Vector3(0, 0.1f, 1.1f)).normalized;      // soft light, so the edges don't look cut out
            m.inside.Smooth(120); m.teeth.Smooth(120);
            return m;
        }

        static void Strip(MeshData m, Vector3[,] g, int rows)
        {
            // Rows run top to bottom, columns run -x to +x; the front of the face looks along +z.
            for (int r = 0; r + 1 < rows; r++)
                for (int i = 0; i + 1 < Cols; i++) m.Quad(g[r, i], g[r + 1, i], g[r + 1, i + 1], g[r, i + 1]);
        }

        // ---- Bits of sphere ----

        static FacePart Part(MeshData m, string slot, string group, float smooth) => new FacePart { mesh = m, slot = slot, group = group, smooth = smooth };

        /// <summary>Part of a sphere around +Z between two angles.</summary>
        static MeshData Cap(float r, float from, float to, int rings, int segs) => Rings(from, to, r, r, rings, segs);
        static MeshData Band(float r, float from, float to, float r0, float r1) => Rings(from, to, r0, r1, 2, 28);

        static MeshData Rings(float from, float to, float r0, float r1, int rings, int segs)
        {
            var m = new MeshData();
            Vector3 P(int i, int k)
            {
                float t = i / (float)rings, a = MathX.Lerp(from, to, t) * MathX.Deg, b = 2 * Mathf.PI * (k % segs) / segs, r = MathX.Lerp(r0, r1, t);
                return new Vector3(Mathf.Sin(a) * Mathf.Cos(b) * r, Mathf.Sin(a) * Mathf.Sin(b) * r, Mathf.Cos(a) * r);
            }
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < segs; k++)
                {
                    Vector3 a = P(i, k), b = P(i + 1, k), c = P(i + 1, k + 1), d = P(i, k + 1);
                    if ((a - d).sqrMagnitude < 1e-14f) m.Tri(a, b, c); else m.Quad(a, b, c, d);
                }
            // Face away from the centre.
            var n = Vector3.Cross(m.v[1] - m.v[0], m.v[2] - m.v[0]);
            if (Vector3.Dot(n, m.v[0] + m.v[1] + m.v[2]) < 0) m.Flip();
            return m.Smooth(180);
        }

        /// <summary>Tucks the ends of the lashes in at the corners of the eye.</summary>
        static MeshData Ends(MeshData m, float r)
        {
            for (int i = 0; i < m.v.Count; i++)
            {
                float far = m.v[i].magnitude, x = m.v[i].x / far, t = x < 0 ? MathX.Smooth(0.55f, 0.85f, -x) : MathX.Smooth(0.93f, 0.985f, x);       // further by the nose
                m.v[i] *= MathX.Lerp(far, Mathf.Min(far, r * (x < 0 ? 0.96f : 1.04f)), t) / far;
            }
            return m;
        }

        /// <summary>Lit from above whichever way it faces: the glint in an eye.</summary>
        static MeshData Bright(MeshData m) { for (int i = 0; i < m.n.Count; i++) m.n[i] = new Vector3(0, 0.8f, 0.6f); return m; }

        static MeshData Turned(MeshData m, Quaternion q)
        {
            for (int i = 0; i < m.v.Count; i++) { m.v[i] = q * m.v[i]; m.n[i] = q * m.n[i]; }
            return m;
        }
    }
}
