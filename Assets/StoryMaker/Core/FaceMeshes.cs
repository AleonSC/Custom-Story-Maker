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
        public string slot;          // colour key, or a #hex colour
        public string group;         // "gaze" turns with the eye, "upper"/"lower" are lids
        public float smooth;
    }

    /// <summary>The parts of the face that move: eyes, lids and mouth.</summary>
    public static class FaceMeshes
    {
        public static FaceShape Shape(string expression, float talk)
        {
            var s = new FaceShape { lids = 1f, wide = 1f, smile = 0.12f };
            switch (expression)
            {
                case "Happy": s.smile = 1f; s.wide = 1.18f; s.browRaise = 0.35f; s.lids = 0.88f; s.open = 0.12f; break;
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
                Part(Cap(r, 0, 100, 10, 24), "#F6F3EE", "gaze", 0.8f),
                Part(Cap(r * 1.012f, 0, 37, 4, 24), "eyes", "gaze", 0.85f),
                Part(Cap(r * 1.026f, 0, 18.5f, 3, 18), "#0C0B0E", "gaze", 0.9f),
                Part(Turned(Cap(r * 1.05f, 0, 7.5f, 2, 10), MathX.Euler(-20, 16, 0)), "#FFFFFF", "gaze", 0.9f),
                Part(Cap(r * 1.075f, 0, 91, 10, 24), "skin", "upper", 0.35f),
                Part(Cap(r * 1.07f, 0, 91, 10, 24), "skin", "lower", 0.35f),
            };
            if (f.lash > 0.05f) l.Add(Part(Band(r, 86 - 4 * f.lash, 95 + 3 * f.lash, r * 1.082f, r * (1.10f + 0.07f * f.lash)), "#17110F", "upper", 0.2f));
            return l;
        }

        /// <summary>Lids are half-shells that swing over the eyeball.</summary>
        public static Quaternion LidRotation(FaceModel f, string group, float open)
        {
            if (group == "gaze") return Quaternion.identity;
            open = Mathf.Clamp(open, 0f, 1.25f);
            return group == "upper" ? MathX.Euler(0, 0, f.eyeTilt) * MathX.Euler(-MathX.Lerp(53, 121, open), 0, 0) : MathX.Euler(0, 0, f.eyeTilt * 0.6f) * MathX.Euler(MathX.Lerp(122, 129, open), 0, 0);
        }

        public static Quaternion BrowRotation(FaceModel f, float angle) => MathX.Euler(0, 0, f.browAngle + angle);

        // ---- Mouth ----

        const int Cols = 15;
        public sealed class MouthMesh { public MeshData lips, inside; }

        public static MouthMesh Mouth(FaceModel f, FaceShape s)
        {
            var m = new MouthMesh { lips = new MeshData(), inside = new MeshData() };
            float w = f.mouthW * s.wide, open = s.open * 0.0115f;
            Vector3 At(float x, float y, float lift) => new Vector3(x, y, f.Z(x, y) + lift);
            var top = new Vector3[4, Cols]; var bot = new Vector3[4, Cols]; var gap = new Vector3[2, Cols];
            for (int i = 0; i < Cols; i++)
            {
                float u = -1 + 2f * i / (Cols - 1), taper = Mathf.Sqrt(Mathf.Max(0, 1 - u * u)), x = u * w;
                float y = f.mouthY + s.smile * 0.0068f * (u * u - 0.35f), o = open * taper, lip = f.lip * (0.12f + 0.88f * taper);
                float bow = 1 - 0.28f * Mathf.Exp(-u * u * 40);                     // cupid's bow
                float yt = y + o * 0.45f, yb = y - o;
                top[0, i] = At(x, yt + lip * bow, 0.0002f); top[1, i] = At(x, yt + lip * bow * 0.6f, 0.0017f * taper + 0.0003f); top[2, i] = At(x, yt + lip * 0.15f, 0.0016f * taper + 0.0003f); top[3, i] = At(x, yt - 0.0002f, -0.0006f);
                bot[0, i] = At(x, yb + 0.0002f, -0.0006f); bot[1, i] = At(x, yb - lip * 0.25f, 0.0017f * taper + 0.0003f); bot[2, i] = At(x, yb - lip * 0.8f, 0.0021f * taper + 0.0003f); bot[3, i] = At(x, yb - lip * 1.25f, 0.0002f);
                gap[0, i] = At(x, yt + 0.0004f, 0.0003f); gap[1, i] = At(x, yb - 0.0004f, 0.0003f);
            }
            Strip(m.lips, top, 4); Strip(m.lips, bot, 4); Strip(m.inside, gap, 2);
            m.lips.Smooth(120); m.inside.Smooth(120);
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

        static MeshData Turned(MeshData m, Quaternion q)
        {
            for (int i = 0; i < m.v.Count; i++) { m.v[i] = q * m.v[i]; m.n[i] = q * m.n[i]; }
            return m;
        }
    }
}
