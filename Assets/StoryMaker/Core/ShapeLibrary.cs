using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    public sealed class ShapeInfo
    {
        public string name, category;
        public Vector3 size;            // starting size when placed
        public Func<MeshData> build;
        public float smoothing;
        MeshData mesh;
        public MeshData Mesh => mesh ?? (mesh = build().Smooth(smoothing));
    }

    /// <summary>Every building block. Shapes are 1x1x1 around the origin and get stretched by the object's scale.</summary>
    public static class ShapeLibrary
    {
        public static readonly List<ShapeInfo> All = new List<ShapeInfo>();
        static readonly Dictionary<string, ShapeInfo> byName = new Dictionary<string, ShapeInfo>();

        public static ShapeInfo Get(string name) => name != null && byName.TryGetValue(name, out var s) ? s : byName["Cube"];
        public static bool Exists(string name) => name != null && byName.ContainsKey(name);

        static void Add(string category, string name, Vector3 size, float smoothing, Func<MeshData> build)
        {
            var s = new ShapeInfo { name = name, category = category, size = size, smoothing = smoothing, build = build };
            All.Add(s);
            byName[name] = s;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector2 P(float x, float y) => new Vector2(x, y);
        const float H = 0.5f;

        static ShapeLibrary()
        {
            // ---- Basic ----
            Add("Basic", "Cube", V(1, 1, 1), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Basic", "Sphere", V(1, 1, 1), 180, () => Lathe(Arc(0, 0, H, -90, 90, 16), 32));
            Add("Basic", "Cylinder", V(1, 1, 1), 40, () => Lathe(new[] { P(0, -H), P(H, -H), P(H, H), P(0, H) }, 32));
            Add("Basic", "Cone", V(1, 1, 1), 40, () => Lathe(new[] { P(0, -H), P(H, -H), P(0, H) }, 32));
            Add("Basic", "Capsule", V(0.6f, 1.2f, 0.6f), 180, () => Lathe(Join(ArcXY(0, -0.25f, H, 0.25f, -90, 0, 8), ArcXY(0, 0.25f, H, 0.25f, 0, 90, 8)), 24));
            Add("Basic", "Pyramid", V(1, 1, 1), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(0, H) }, 4, 45));
            Add("Basic", "Wedge", V(1, 1, 1), 1, () => Extrude(Turn, P(-H, -H), P(H, -H), P(H, H)));
            Add("Basic", "Rounded cube", V(1, 1, 1), 60, RoundedCube);
            Add("Basic", "Donut", V(1, 0.3f, 1), 180, () => Torus(0.35f, 0.15f, 36, 16));
            Add("Basic", "Dome", V(1, 0.5f, 1), 60, () => Lathe(Join(new[] { P(0, -H) }, ArcXY(0, -H, H, 1f, 0, 90, 12)), 32));
            Add("Basic", "Egg", V(0.7f, 1, 0.7f), 180, () => Lathe(Join(ArcXY(0, -0.1f, H, 0.4f, -90, 0, 10), ArcXY(0, -0.1f, H, 0.6f, 0, 90, 10)), 28));
            Add("Basic", "Flat panel", V(1, 0.02f, 1), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));

            // ---- Building ----
            Add("Building", "Wall", V(4, 3, 0.2f), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Building", "Wall with door", V(4, 3, 0.2f), 1, () => Boxes(
                -H, -H, -0.14f, H, 0.14f, -H, H, H, -0.14f, 0.22f, 0.14f, H));
            Add("Building", "Wall with window", V(4, 3, 0.2f), 1, () => Boxes(
                -H, -H, -0.2f, H, 0.2f, -H, H, H, -0.2f, 0.25f, 0.2f, H, -0.2f, -H, 0.2f, -0.15f));
            Add("Building", "Wall with arch", V(4, 3, 0.2f), 35, () => Extrude(null, ArchWall()));
            Add("Building", "Floor", V(4, 0.2f, 4), 1, () => new MeshData().Box(V(-H, -H, -H), V(H, H, H)));
            Add("Building", "Gable roof", V(5, 1.6f, 5), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Building", "Hip roof", V(5, 1.6f, 5), 1, () => Lathe(new[] { P(0, -H), P(H * 1.41421f, -H), P(0.12f * 1.41421f, H), P(0, H) }, 4, 45));
            Add("Building", "Gable end", V(4, 1.6f, 0.2f), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Building", "Stairs", V(1.6f, 2, 3), 1, () => Extrude(Turn, StairProfile(10)));
            Add("Building", "Spiral stairs", V(3, 3, 3), 1, SpiralStairs);
            Add("Building", "Ramp", V(2, 1, 4), 1, () => Extrude(Turn, P(-H, -H), P(H, -H), P(H, H)));
            Add("Building", "Corner ramp", V(1, 1, 1), 1, CornerWedge);
            Add("Building", "Arch", V(3, 3, 0.6f), 35, () => Extrude(null, ArchBand(0.72f)));
            Add("Building", "Pillar", V(0.6f, 3, 0.6f), 35, () => Lathe(new[] {
                P(0, -H), P(H, -H), P(H, -0.46f), P(0.42f, -0.45f), P(0.36f, -0.42f), P(0.32f, 0.42f), P(0.4f, 0.44f), P(H, 0.46f), P(H, H), P(0, H) }, 24));
            Add("Building", "Half cylinder", V(1, 1, 0.5f), 35, () => Extrude(Up, ArcXY(0, -H, H, 1, 0, 180, 18)));
            Add("Building", "Quarter round", V(1, 1, 1), 35, () => Extrude(Up, Join(new[] { P(-H, -H) }, ArcXY(-H, -H, 1, 1, 0, 90, 12))));
            Add("Building", "Tube", V(1, 1, 1), 35, () => LatheRing(new[] { P(0.38f, -H), P(H, -H), P(H, H), P(0.38f, H) }, 32));
            Add("Building", "Frame", V(1.2f, 1.2f, 0.1f), 1, () => Boxes(
                -H, -H, -0.42f, H, 0.42f, -H, H, H, -0.42f, 0.42f, 0.42f, H, -0.42f, -H, 0.42f, -0.42f));
            Add("Building", "Fence panel", V(2, 1, 0.1f), 1, FencePanel);
            Add("Building", "Curved wall", V(3, 3, 3), 35, () => Extrude(Up, CurvedBand(0.88f)));

            // ---- Prisms ----
            Add("Prisms", "Triangle", V(1, 1, 0.3f), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0, H)));
            Add("Prisms", "Pentagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(5)));
            Add("Prisms", "Hexagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(6)));
            Add("Prisms", "Octagon", V(1, 1, 0.3f), 1, () => Extrude(null, Ngon(8)));
            Add("Prisms", "Trapezoid", V(1, 1, 1), 1, () => Extrude(null, P(-H, -H), P(H, -H), P(0.25f, H), P(-0.25f, H)));
            Add("Prisms", "L shape", V(1, 1, 1), 1, () => Extrude(Up, P(-H, -H), P(H, -H), P(H, -0.1f), P(-0.1f, -0.1f), P(-0.1f, H), P(-H, H)));
            Add("Prisms", "Cross", V(1, 1, 0.3f), 1, () => Extrude(null,
                P(-0.17f, -H), P(0.17f, -H), P(0.17f, -0.17f), P(H, -0.17f), P(H, 0.17f), P(0.17f, 0.17f), P(0.17f, H), P(-0.17f, H), P(-0.17f, 0.17f), P(-H, 0.17f), P(-H, -0.17f), P(-0.17f, -0.17f)));

            // ---- Decor ----
            Add("Decor", "Star", V(1, 1, 0.25f), 1, () => Extrude(null, StarPoints(5, H, 0.21f)));
            Add("Decor", "Heart", V(1, 1, 0.3f), 35, () => Extrude(null, HeartPoints()));
            Add("Decor", "Arrow", V(1, 1, 0.2f), 1, () => Extrude(null, P(-H, -0.15f), P(0.05f, -0.15f), P(0.05f, -0.4f), P(H, 0), P(0.05f, 0.4f), P(0.05f, 0.15f), P(-H, 0.15f)));
            Add("Decor", "Crescent", V(1, 1, 0.2f), 35, () => Extrude(null, CrescentPoints()));
            Add("Decor", "Gear", V(1, 1, 0.2f), 1, () => Extrude(null, GearPoints(10)));
            Add("Decor", "Gem", V(0.6f, 0.8f, 0.6f), 1, () => Lathe(new[] { P(0, -H), P(H, 0.18f), P(0.3f, H), P(0, H) }, 8));
            Add("Decor", "Crystal", V(0.4f, 1.2f, 0.4f), 1, () => Lathe(new[] { P(0, -H), P(0.45f, -0.35f), P(H, 0.2f), P(0, H) }, 6));
            Add("Decor", "Teardrop", V(0.6f, 1, 0.6f), 180, () => Lathe(new[] {
                P(0, -H), P(0.2f, -0.46f), P(0.36f, -0.37f), P(0.46f, -0.24f), P(H, -0.08f), P(0.46f, 0.07f), P(0.35f, 0.2f), P(0.22f, 0.32f), P(0.1f, 0.43f), P(0, H) }, 24));
            Add("Decor", "Ring", V(1, 0.1f, 1), 180, () => Torus(0.45f, 0.05f, 48, 10));
            Add("Decor", "Bowl", V(0.6f, 0.3f, 0.6f), 50, () => Lathe(new[] {
                P(0, -H), P(0.22f, -H), P(0.4f, -0.2f), P(H, H), P(0.44f, H), P(0.34f, -0.1f), P(0.18f, -0.36f), P(0, -0.36f) }, 28));
            Add("Decor", "Vase", V(0.4f, 0.8f, 0.4f), 60, () => Lathe(new[] {
                P(0, -H), P(0.26f, -H), P(0.42f, -0.35f), P(H, -0.12f), P(0.42f, 0.1f), P(0.24f, 0.28f), P(0.22f, 0.38f), P(0.34f, H), P(0.28f, H), P(0.16f, 0.38f), P(0, 0.36f) }, 28));
            Add("Decor", "Rock", V(1.2f, 0.8f, 1), 30, Rock);
            Add("Decor", "Leaf", V(0.5f, 1, 0.05f), 50, () => Extrude(null, LeafPoints()));
            Add("Decor", "Spring", V(0.6f, 1, 0.6f), 180, Spring);
        }

        // ---- Builders ----

        /// <summary>Spins a (radius, height) profile around Y.</summary>
        static MeshData Lathe(Vector2[] profile, int segments, float startAngle = 0)
        {
            var m = new MeshData();
            for (int s = 0; s < segments; s++)
            {
                float a = (startAngle + 360f * s / segments) * MathX.Deg, b = (startAngle + 360f * (s + 1) / segments) * MathX.Deg;
                Vector3 At(Vector2 p, float ang) => new Vector3(Mathf.Sin(ang) * p.x, p.y, Mathf.Cos(ang) * p.x);
                for (int i = 0; i + 1 < profile.Length; i++)
                {
                    Vector2 p = profile[i], q = profile[i + 1];
                    if (p.x > 1e-6f) m.Tri(At(p, a), At(q, b), At(p, b));
                    if (q.x > 1e-6f) m.Tri(At(p, a), At(q, a), At(q, b));
                }
            }
            return m.Outward();
        }

        static MeshData LatheRing(Vector2[] loop, int segments)
        {
            var closed = new Vector2[loop.Length + 1];
            loop.CopyTo(closed, 0);
            closed[loop.Length] = loop[0];
            return Lathe(closed, segments);
        }

        static MeshData Torus(float radius, float tube, int segments, int sides)
        {
            var p = new Vector2[sides + 1];
            for (int i = 0; i <= sides; i++)
            {
                float a = 360f * (i % sides) / sides * MathX.Deg;
                p[i] = P(radius + Mathf.Cos(a) * tube, Mathf.Sin(a) * H);
            }
            return Lathe(p, segments);
        }

        // Orientation for extruded outlines: null = facing forward, Turn = outline seen from the side, Up = outline seen from above.
        static readonly Func<Vector3, Vector3> Turn = p => new Vector3(p.z, p.y, p.x);
        static readonly Func<Vector3, Vector3> Up = p => new Vector3(p.x, p.z, p.y);

        static MeshData Extrude(Func<Vector3, Vector3> orient, params Vector2[] outline)
        {
            var m = new MeshData();
            Vector3 F(Vector2 p, float z) { var q = new Vector3(p.x, p.y, z); return orient != null ? orient(q) : q; }
            var pts = new List<Vector2>(outline);
            if (Area(pts) < 0) pts.Reverse();
            foreach (var (a, b, c) in Triangulate(pts)) { m.Tri(F(a, -H), F(c, -H), F(b, -H)); m.Tri(F(a, H), F(b, H), F(c, H)); }
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                m.Quad(F(a, -H), F(b, -H), F(b, H), F(a, H));
            }
            return m.Outward();
        }

        static float Area(List<Vector2> p)
        {
            float s = 0;
            for (int i = 0; i < p.Count; i++) { var a = p[i]; var b = p[(i + 1) % p.Count]; s += a.x * b.y - b.x * a.y; }
            return s / 2;
        }

        /// <summary>Ear clipping for a simple counter-clockwise outline.</summary>
        static List<(Vector2, Vector2, Vector2)> Triangulate(List<Vector2> outline)
        {
            var r = new List<(Vector2, Vector2, Vector2)>();
            var p = new List<Vector2>(outline);
            float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            int guard = 0;
            while (p.Count > 3 && guard++ < 5000)
            {
                bool cut = false;
                for (int i = 0; i < p.Count; i++)
                {
                    Vector2 a = p[(i + p.Count - 1) % p.Count], b = p[i], c = p[(i + 1) % p.Count];
                    if (Cross(a, b, c) <= 1e-9f) continue;
                    bool inside = false;
                    foreach (var q in p)
                        if (q != a && q != b && q != c && Cross(a, b, q) >= 0 && Cross(b, c, q) >= 0 && Cross(c, a, q) >= 0) { inside = true; break; }
                    if (inside) continue;
                    r.Add((a, b, c));
                    p.RemoveAt(i);
                    cut = true;
                    break;
                }
                if (!cut) p.RemoveAt(0);
            }
            if (p.Count == 3) r.Add((p[0], p[1], p[2]));
            return r;
        }

        /// <summary>Full-depth boxes given as x0,y0,x1,y1 groups.</summary>
        static MeshData Boxes(params float[] b)
        {
            var m = new MeshData();
            for (int i = 0; i < b.Length; i += 4) m.Box(V(b[i], b[i + 1], -H), V(b[i + 2], b[i + 3], H));
            return m;
        }

        // ---- Outlines ----

        static Vector2[] Arc(float cx, float cy, float r, float from, float to, int steps) => ArcXY(cx, cy, r, r, from, to, steps);

        static Vector2[] ArcXY(float cx, float cy, float rx, float ry, float from, float to, int steps)
        {
            var p = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = MathX.Lerp(from, to, i / (float)steps) * MathX.Deg;
                float x = cx + Mathf.Cos(a) * rx, y = cy + Mathf.Sin(a) * ry;
                p[i] = P(Mathf.Abs(x) < 1e-5f ? 0 : x, y);
            }
            return p;
        }

        static Vector2[] Join(params Vector2[][] parts)
        {
            var l = new List<Vector2>();
            foreach (var a in parts) foreach (var p in a) if (l.Count == 0 || (l[l.Count - 1] - p).sqrMagnitude > 1e-9f) l.Add(p);
            return l.ToArray();
        }

        static Vector2[] Ngon(int n)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) { float a = (90 + 360f * i / n + (n % 2 == 0 ? 180f / n : 0)) * MathX.Deg; p[i] = P(Mathf.Cos(a) * H, Mathf.Sin(a) * H); }
            return p;
        }

        static Vector2[] StarPoints(int n, float outer, float inner)
        {
            var p = new Vector2[n * 2];
            for (int i = 0; i < n * 2; i++) { float a = (90 + 180f * i / n) * MathX.Deg, r = i % 2 == 0 ? outer : inner; p[i] = P(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return p;
        }

        static Vector2[] GearPoints(int teeth)
        {
            var l = new List<Vector2>();
            for (int i = 0; i < teeth; i++)
                foreach (var (o, r) in new[] { (0f, 0.38f), (0.25f, 0.38f), (0.35f, H), (0.75f, H), (0.85f, 0.38f) })
                { float a = 360f * (i + o) / teeth * MathX.Deg; l.Add(P(Mathf.Cos(a) * r, Mathf.Sin(a) * r)); }
            return l.ToArray();
        }

        static Vector2[] HeartPoints()
        {
            var p = new Vector2[40];
            for (int i = 0; i < p.Length; i++)
            {
                float t = 2 * Mathf.PI * i / p.Length, s = Mathf.Sin(t);
                float y = 13 * Mathf.Cos(t) - 5 * Mathf.Cos(2 * t) - 2 * Mathf.Cos(3 * t) - Mathf.Cos(4 * t);
                p[i] = P(s * s * s * 0.5f, (y + 2.5f) / 29f);
            }
            return p;
        }

        static Vector2[] CrescentPoints()
        {
            var l = new List<Vector2>(Arc(0, 0, H, 60, 300, 24));
            var inner = Arc(0.25f, 0, 0.433f, 270, 90, 20);
            for (int i = 1; i < inner.Length - 1; i++) l.Add(inner[i]);
            return l.ToArray();
        }

        static Vector2[] LeafPoints()
        {
            var l = new List<Vector2>();
            for (int i = 0; i <= 14; i++) { float t = i / 14f; l.Add(P(Mathf.Sin(t * Mathf.PI) * H * (1.2f - 0.5f * t), t - H)); }
            for (int i = 13; i > 0; i--) l.Add(P(-l[i].x, l[i].y));
            return l.ToArray();
        }

        static Vector2[] StairProfile(int steps)
        {
            var l = new List<Vector2> { P(H, -H), P(H, H) };
            for (int i = steps - 1; i >= 0; i--) { float x = -H + i / (float)steps; l.Add(P(x, -H + (i + 1f) / steps)); l.Add(P(x, -H + (float)i / steps)); }
            return l.ToArray();
        }

        static Vector2[] ArchWall()
        {
            var l = new List<Vector2> { P(-H, -H), P(-0.16f, -H) };
            l.AddRange(ArcXY(0, 0.05f, 0.16f, 0.2f, 180, 0, 14));
            l.AddRange(new[] { P(0.16f, -H), P(H, -H), P(H, H), P(-H, H) });
            return l.ToArray();
        }

        static Vector2[] ArchBand(float inner)
        {
            var l = new List<Vector2> { P(H, -H) };
            l.AddRange(ArcXY(0, 0, H, H, 0, 180, 20));
            l.Add(P(-H, -H)); l.Add(P(-H * inner, -H));
            l.AddRange(ArcXY(0, 0, H * inner, H * inner, 180, 0, 20));
            l.Add(P(H * inner, -H));
            return l.ToArray();
        }

        static Vector2[] CurvedBand(float inner)
        {
            var l = new List<Vector2>(ArcXY(-H, -H, 1, 1, 0, 90, 18));
            l.AddRange(ArcXY(-H, -H, inner, inner, 90, 0, 18));
            return l.ToArray();
        }

        // ---- Special shapes ----

        static MeshData CornerWedge()
        {
            var m = new MeshData();
            Vector3 a = V(-H, -H, -H), b = V(H, -H, -H), c = V(H, -H, H), d = V(-H, -H, H), top = V(H, H, H);
            m.Quad(a, b, c, d); m.Tri(b, top, c); m.Tri(c, top, d); m.Tri(a, top, b); m.Tri(d, top, a);
            return m.Outward();
        }

        static MeshData FencePanel()
        {
            var m = new MeshData();
            for (int i = 0; i < 7; i++) { float x = -0.46f + i * 0.1533f; m.Box(V(x - 0.035f, -H, -0.25f), V(x + 0.035f, H, 0.25f)); }
            m.Box(V(-H, -0.25f, 0.1f), V(H, -0.13f, H)); m.Box(V(-H, 0.2f, 0.1f), V(H, 0.32f, H));
            return m;
        }

        static MeshData SpiralStairs()
        {
            var m = new MeshData();
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = 330f * i / n * MathX.Deg, b = 330f * (i + 1.15f) / n * MathX.Deg, y0 = -H + (float)i / n, y1 = y0 + 1f / n;
                y0 = Mathf.Max(-H, y0 - 0.02f);
                Vector3 At(float ang, float r, float y) => V(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                var s = new MeshData();
                Vector3 p0 = At(a, 0.04f, y0), p1 = At(a, H, y0), p2 = At(b, H, y0), p3 = At(b, 0.04f, y0);
                Vector3 q0 = At(a, 0.04f, y1), q1 = At(a, H, y1), q2 = At(b, H, y1), q3 = At(b, 0.04f, y1);
                s.Quad(p0, p1, p2, p3); s.Quad(q3, q2, q1, q0); s.Quad(p0, q0, q1, p1); s.Quad(p1, q1, q2, p2); s.Quad(p2, q2, q3, p3); s.Quad(p3, q3, q0, p0);
                m.Append(s.Outward(), Vector3.zero);
            }
            return m.Append(Lathe(new[] { P(0, -H), P(0.05f, -H), P(0.05f, H), P(0, H) }, 10), Vector3.zero);
        }

        static MeshData CubeSphere(int n, Func<Vector3, Vector3> f)
        {
            var m = new MeshData();
            Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var d in dirs)
            {
                var u = new Vector3(d.y, d.z, d.x); var w = Vector3.Cross(d, u);
                Vector3 At(int i, int j) => f(d + u * (2f * i / n - 1) + w * (2f * j / n - 1));
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m.Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
            }
            return m.Outward();
        }

        static MeshData RoundedCube() => CubeSphere(8, p =>
        {
            const float r = 0.12f, k = H - r;
            p *= H;
            var c = V(Mathf.Clamp(p.x, -k, k), Mathf.Clamp(p.y, -k, k), Mathf.Clamp(p.z, -k, k));
            return c + (p - c).normalized * ((p - c).sqrMagnitude > 1e-10f ? r : 0);
        });

        static MeshData Rock() => CubeSphere(5, p =>
        {
            p = p.normalized;
            float r = 0.36f + 0.16f * MathX.Noise(p.x * 1.8f + 7.3f, p.y * 1.8f + 2.1f, p.z * 1.8f + 4.7f);
            return V(p.x * r, Mathf.Max(p.y * r, -0.34f) + 0.02f, p.z * r) * 1.02f;
        });

        static MeshData Spring()
        {
            var m = new MeshData();
            const int turns = 5, seg = 20, sides = 6;
            const float R = 0.42f, r = 0.07f;
            Vector3 At(int i, int s)
            {
                float a = 2 * Mathf.PI * i / seg, b = 2 * Mathf.PI * s / sides, h = -H + r + (1 - 2 * r) * i / (turns * seg);
                float rr = R + Mathf.Cos(b) * r;
                return V(Mathf.Cos(a) * rr, h + Mathf.Sin(b) * r, Mathf.Sin(a) * rr);
            }
            int total = turns * seg;
            for (int i = 0; i < total; i++) for (int s = 0; s < sides; s++) m.Quad(At(i, s), At(i + 1, s), At(i + 1, s + 1), At(i, s + 1));
            for (int s = 1; s + 1 < sides; s++) { m.Tri(At(0, 0), At(0, s), At(0, s + 1)); m.Tri(At(total, 0), At(total, s + 1), At(total, s)); }
            return m.Outward();
        }
    }
}
