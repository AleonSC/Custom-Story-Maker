using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>The corners of the land that something touched, first and last included.</summary>
    public struct Patch
    {
        public int x0, z0, x1, z1;
        public Patch(int x0, int z0, int x1, int z1) { this.x0 = x0; this.z0 = z0; this.x1 = x1; this.z1 = z1; }
        public static Patch None => new Patch(int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        public bool Any => x1 >= x0 && z1 >= z0;
        public Patch With(Patch o) => !Any ? o : !o.Any ? this : new Patch(Math.Min(x0, o.x0), Math.Min(z0, o.z0), Math.Max(x1, o.x1), Math.Max(z1, o.z1));
        public Patch Grown(int by, int last) => Any ? new Patch(Math.Max(0, x0 - by), Math.Max(0, z0 - by), Math.Min(last, x1 + by), Math.Min(last, z1 + by)) : this;
    }

    /// <summary>
    /// Ground with hills: a grid of heights, and how strongly each paint covers every corner of it. Centred on the scene.
    /// The brushes change this; <see cref="Store"/> packs it back into the scene.
    /// </summary>
    public sealed class Land
    {
        public const float Highest = 60f, Unit = 0.002f;
        public const int MinCells = 16, MaxCells = 256, MaxPaints = 8, Chunk = 32;
        public static readonly string[] Shapes = { "Rolling hills", "Mountains", "River valley", "Island", "Dunes", "Flat" };

        public readonly int cells, side; public readonly float size, step;
        public readonly float[] h;
        /// <summary>One list per paint, 0-255 for each corner. Later ones lie over earlier ones.</summary>
        public readonly List<byte[]> paints = new List<byte[]>();

        public Land(float size, int cells)
        {
            this.size = Mathf.Clamp(size, 4f, 1000f); this.cells = Mathf.Clamp(cells, MinCells, MaxCells);
            side = this.cells + 1; step = this.size / this.cells; h = new float[side * side];
        }

        /// <summary>Half a metre between corners, or more when the ground is very large.</summary>
        public static int CellsFor(float size) => Mathf.Clamp(Mathf.RoundToInt(size * 2f), MinCells, MaxCells);

        // ---- Asking about it ----

        public float Edge => size / 2f;
        public Vector2 Corner(int i, int j) => new Vector2(i * step - Edge, j * step - Edge);
        public bool Over(float x, float z) => Mathf.Abs(x) <= Edge && Mathf.Abs(z) <= Edge;

        /// <summary>Exactly the height of the surface that people walk on, which is made of triangles.</summary>
        public float Height(float x, float z)
        {
            float u = Mathf.Clamp((x + Edge) / step, 0f, cells), v = Mathf.Clamp((z + Edge) / step, 0f, cells);
            int i = Mathf.Min((int)u, cells - 1), j = Mathf.Min((int)v, cells - 1), a = i + j * side; float fx = u - i, fz = v - j;
            return fz > fx ? h[a] + fz * (h[a + side] - h[a]) + fx * (h[a + side + 1] - h[a + side]) : h[a] + fx * (h[a + 1] - h[a]) + fz * (h[a + side + 1] - h[a + 1]);
        }

        public Vector3 Normal(int i, int j)
        {
            float At(int x, int z) => h[Mathf.Clamp(x, 0, cells) + Mathf.Clamp(z, 0, cells) * side];
            return new Vector3(At(i - 1, j) - At(i + 1, j), (i == 0 || i == cells ? 1.5f : 2f) * step, At(i, j - 1) - At(i, j + 1)).normalized;
        }

        public void Range(out float low, out float high) { low = float.MaxValue; high = float.MinValue; foreach (var y in h) { if (y < low) low = y; if (y > high) high = y; } }

        /// <summary>Where a line of sight meets the surface from above.</summary>
        public bool Hit(Vector3 from, Vector3 dir, float far, out Vector3 at)
        {
            dir = dir.normalized; at = from; float was = 0f; bool above = false;
            for (float d = 0f; d <= far;)
            {
                var p = from + dir * d; bool over = Over(p.x, p.z); float gap = over ? p.y - Height(p.x, p.z) : p.y + Highest + 1f;
                if (over && gap <= 0f && above)
                {
                    float a = was, b = d;
                    for (int i = 0; i < 18; i++) { float m = (a + b) / 2f; var q = from + dir * m; if (!Over(q.x, q.z) || q.y > Height(q.x, q.z)) a = m; else b = m; }
                    at = from + dir * b; at.y = Height(at.x, at.z);
                    // Coming in from the side, below the edge.
                    return (from + dir * b).y > at.y - 0.2f;
                }
                if (over && gap > 0f) above = true; else if (!over) above = true;
                was = d; d += Mathf.Clamp(gap * 0.35f, step * 0.5f, 6f);
                if (!over && dir.y >= 0f && Mathf.Abs(p.x) > Edge * 3f + 50f) break;
            }
            return false;
        }

        /// <summary>Whether all of the edge lies below this height, so water there can reach the horizon.</summary>
        public bool Sunken(float y) { for (int i = 0; i <= cells; i++) if (h[i] > y || h[i + cells * side] > y || h[i * side] > y || h[cells + i * side] > y) return false; return true; }

        // ---- Brushes ----

        /// <summary>Visits the corners within reach. The number goes from 0 in the middle to 1 at the rim.</summary>
        Patch Each(float x, float z, float reach, Action<int, float> what)
        {
            var p = new Patch(Mathf.Max(0, Mathf.CeilToInt((x - reach + Edge) / step)), Mathf.Max(0, Mathf.CeilToInt((z - reach + Edge) / step)), Mathf.Min(cells, Mathf.FloorToInt((x + reach + Edge) / step)), Mathf.Min(cells, Mathf.FloorToInt((z + reach + Edge) / step)));
            for (int j = p.z0; j <= p.z1; j++)
                for (int i = p.x0; i <= p.x1; i++)
                {
                    float d = (Corner(i, j) - new Vector2(x, z)).magnitude / reach;
                    if (d < 1f) what(i + j * side, d);
                }
            return p.Any ? p : Patch.None;
        }

        static float Dome(float d) { float k = 1f - d * d; return k * k; }
        /// <summary>Full strength in the middle, fading near the rim.</summary>
        static float Plateau(float d) => 1f - MathX.Smooth(0.55f, 1f, d);
        void Put(int i, float y) => h[i] = Mathf.Clamp(y, -Highest, Highest);

        /// <summary>Up, or down when the amount is negative.</summary>
        public Patch Raise(float x, float z, float reach, float amount) => Each(x, z, reach, (i, d) => Put(i, h[i] + amount * Dome(d)));

        public Patch Flatten(float x, float z, float reach, float to, float strength) => Each(x, z, reach, (i, d) => Put(i, Mathf.Lerp(h[i], to, strength * Plateau(d))));

        public Patch Smooth(float x, float z, float reach, float strength)
        {
            var old = (float[])h.Clone();
            // Over a wider neighbourhood for bigger brushes, or it would take forever.
            int far = Mathf.Clamp(Mathf.RoundToInt(reach / step * 0.15f), 1, 4);
            return Each(x, z, reach, (n, d) =>
            {
                int i = n % side, j = n / side; float sum = 0f, all = 0f;
                for (int b = -far; b <= far; b++)
                    for (int a = -far; a <= far; a++)
                    {
                        if (i + a < 0 || j + b < 0 || i + a > cells || j + b > cells) continue;
                        float k = 1f / (1f + a * a + b * b); sum += old[n + a + b * side] * k; all += k;
                    }
                Put(n, Mathf.Lerp(old[n], sum / all, strength * Plateau(d)));
            });
        }

        /// <summary>Makes it uneven: bumps grow the longer it is used.</summary>
        public Patch Roughen(float x, float z, float reach, float amount) => Each(x, z, reach, (n, d) =>
        {
            var c = Corner(n % side, n / side);
            Put(n, h[n] + amount * Dome(d) * (Fbm(c.x, c.y, 4.5f, 3, 71) - 0.5f) * 2f);
        });

        /// <summary>An even slope between two points, wide enough to walk or drive up.</summary>
        public Patch Ramp(Vector3 from, Vector3 to, float reach)
        {
            Vector2 a = new Vector2(from.x, from.z), b = new Vector2(to.x, to.z), way = b - a; float long2 = way.sqrMagnitude; var mid = (a + b) / 2f;
            if (long2 < 1e-4f) return Flatten(from.x, from.z, reach, from.y, 1f);
            return Each(mid.x, mid.y, Mathf.Sqrt(long2) / 2f + reach, (n, _) =>
            {
                var c = Corner(n % side, n / side); float t = Mathf.Clamp01(Vector2.Dot(c - a, way) / long2), d = (c - a - way * t).magnitude / reach;
                if (d < 1f) Put(n, Mathf.Lerp(h[n], Mathf.Lerp(from.y, to.y, t), Plateau(d)));
            });
        }

        /// <summary>Flat under a building, easing back into the slope around it.</summary>
        /// <param name="yaw">Which way the box is turned, in degrees.</param>
        public Patch Level(Vector3 middle, float halfX, float halfZ, float yaw, float margin)
        {
            float s = Mathf.Sin(yaw * MathX.Deg), c = Mathf.Cos(yaw * MathX.Deg);
            return Each(middle.x, middle.z, Mathf.Sqrt(halfX * halfX + halfZ * halfZ) + margin, (n, _) =>
            {
                var p = Corner(n % side, n / side) - new Vector2(middle.x, middle.z);
                float ox = Mathf.Max(0f, Mathf.Abs(p.x * c - p.y * s) - halfX), oz = Mathf.Max(0f, Mathf.Abs(p.x * s + p.y * c) - halfZ);
                Put(n, Mathf.Lerp(middle.y, h[n], MathX.Smooth(0f, 1f, Mathf.Sqrt(ox * ox + oz * oz) / margin)));
            });
        }

        /// <param name="paint">Which paint, or -1 for the ground underneath.</param>
        public Patch Paint(int paint, float x, float z, float reach, float strength) => Each(x, z, reach, (n, d) =>
        {
            int add = Mathf.Max(1, Mathf.RoundToInt(255f * strength * Plateau(d)));
            // What lies over it goes slower than it comes, so the ground below doesn't show through in between.
            if (paint >= 0) paints[paint][n] = (byte)Mathf.Min(255, paints[paint][n] + add * 2);
            for (int k = paint + 1; k < paints.Count; k++) paints[k][n] = (byte)Mathf.Max(0, paints[k][n] - add);
            if (paint >= 0 && paints[paint][n] == 255) for (int k = 0; k < paint; k++) paints[k][n] = 0;
        });

        // ---- Ready-made land ----

        static float Fbm(float x, float z, float scale, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, all = 0f; x = x / scale + 100f; z = z / scale + 100f;
            for (int i = 0; i < octaves; i++) { sum += MathX.Noise(x, z, seed * 7 + i * 3 + 0.5f) * amp; all += amp; amp *= 0.5f; x *= 2.03f; z *= 2.03f; }
            return sum / all;
        }

        const string Desert = "#DDC796";

        /// <summary>Gives a scene new land of a certain kind, painted to match. A different seed makes a different one.</summary>
        public static Land Make(EnvironmentDef env, string kind, int seed)
        {
            var def = env.terrain = env.terrain ?? TerrainDef.New();
            env.ground = true; env.groundSize = Mathf.Clamp(env.groundSize, 10f, 400f);
            var land = new Land(env.groundSize, CellsFor(env.groundSize));
            foreach (var _ in def.paints) land.paints.Add(new byte[land.h.Length]);
            float half = land.Edge, phase = MathX.Hash01(seed, 5) * 6.28f;
            float Hills(Vector2 p, float height) => (Fbm(p.x, p.y, 36f, 4, seed) - 0.5f) * 2.6f * height;
            float River(float z) => half * (0.36f + 0.14f * Mathf.Sin(z / half * 4.2f + phase));
            var at = new Func<Vector2, float>(_ => 0f); int main = -1; Func<Vector2, float, float> where = null;
            def.water = false; def.cliffs = kind != "Dunes";
            // Desert sand left over from an earlier try would look odd under trees.
            if (kind != "Dunes" && env.groundPattern == "Sand" && Hex.Of(env.groundColor) == Desert) { var usual = new EnvironmentDef(); env.groundPattern = usual.groundPattern; env.groundColor = usual.groundColor; }
            switch (kind)
            {
                case "Rolling hills": at = p => Hills(p, 4.5f); break;
                case "Mountains":
                {
                    float top = Mathf.Clamp(half * 0.5f, 6f, 45f);
                    at = p =>
                    {
                        float ridge = 1f - Mathf.Abs(Fbm(p.x, p.y, 42f, 5, seed) - 0.5f) * 3.4f, rise = MathX.Smooth(0.3f, 0.85f, p.magnitude / half + (Fbm(p.x, p.y, 25f, 2, seed + 9) - 0.5f) * 0.5f);
                        return Hills(p, 1.4f) + rise * top * (0.25f + 0.75f * Mathf.Max(0f, ridge) * Mathf.Max(0f, ridge));
                    };
                    main = def.PaintOf("Snow", "#F2F5FA"); where = (p, y) => MathX.Smooth(top * 0.5f, top * 0.62f, y + (Fbm(p.x, p.y, 9f, 2, seed) - 0.5f) * 5f);
                    break;
                }
                case "River valley":
                    at = p => { float d = Mathf.Abs(p.x - River(p.y)), wide = Mathf.Clamp(half * 0.09f, 1.5f, 7f); float y = Hills(p, 5f) + 1f; return (y > 0f ? y : y * 0.05f) * MathX.Smooth(wide * 2.2f, wide * 7f, d) - 2.2f * (1f - MathX.Smooth(wide * 0.5f, wide * 1.7f, d)); };
                    main = def.PaintOf("Sand", "#D8C393"); where = (p, y) => 1f - MathX.Smooth(-0.35f, 0.05f, y); def.water = true; def.waterHeight = -0.7f;
                    break;
                case "Island":
                    at = p => { float d = p.magnitude / half + (Fbm(p.x, p.y, half * 0.5f, 3, seed) - 0.5f) * 0.55f; return Mathf.Lerp(Mathf.Max(1.2f, 2.4f + Hills(p, 2.5f)), -5f, MathX.Smooth(0.5f, 0.92f, d)); };
                    main = def.PaintOf("Sand", "#D8C393"); where = (p, y) => 1f - MathX.Smooth(0.8f, 1.15f, y + (Fbm(p.x, p.y, 6f, 2, seed) - 0.5f) * 0.6f); def.water = true; def.waterHeight = 0f;
                    break;
                case "Dunes":
                    at = p =>
                    {
                        // Gentle on the windward side, steep on the other.
                        float w = p.x / 19f + p.y / 60f + (Fbm(p.x, p.y, 45f, 3, seed) - 0.5f) * 3f + phase, f = w - Mathf.Floor(w);
                        return (f < 0.72f ? MathX.Smooth(0f, 0.72f, f) : 1f - MathX.Smooth(0.72f, 1f, f)) * (1f + 3f * Fbm(p.x, p.y, 30f, 2, seed + 4)) - 1f;
                    };
                    env.groundPattern = "Sand"; env.groundColor = Hex.Parse(Desert);
                    break;
            }
            while (land.paints.Count < def.paints.Count) land.paints.Add(new byte[land.h.Length]);
            System.Threading.Tasks.Parallel.For(0, land.side, j =>
            {
                for (int i = 0; i < land.side; i++)
                {
                    var p = land.Corner(i, j); int n = i + j * land.side; float y = at(p);
                    land.Put(n, y); if (main >= 0 && where != null) land.paints[main][n] = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(where(p, y)));
                }
            });
            // The middle stays at the height it had, except where the sea decides.
            if (kind != "Island" && kind != "Flat") { float mid = land.Height(0f, 0f); if (!def.water || mid > 0f) { for (int i = 0; i < land.h.Length; i++) land.Put(i, land.h[i] - mid); def.waterHeight -= def.water ? mid : 0f; } }
            return land;
        }

        /// <summary>The same land with more around it, or cut off at the new edge.</summary>
        public Land Resized(float to)
        {
            var l = new Land(to, CellsFor(to));
            for (int k = 0; k < paints.Count; k++) l.paints.Add(new byte[l.h.Length]);
            for (int j = 0; j < l.side; j++)
                for (int i = 0; i < l.side; i++)
                {
                    var p = l.Corner(i, j); int n = i + j * l.side; l.h[n] = Height(p.x, p.y);
                    for (int k = 0; k < paints.Count; k++) l.paints[k][n] = (byte)Mathf.RoundToInt(Cover(paints[k], (p.x + Edge) / step, (p.y + Edge) / step));
                }
            return l;
        }

        // ---- The list of paints ----

        /// <summary>One more paint to use. False when there are enough already.</summary>
        public static bool AddPaint(EnvironmentDef env, GroundPaint paint)
        {
            if (env.terrain.paints.Count >= MaxPaints) return false;
            var l = From(env); env.terrain.paints.Add(paint); l.paints.Add(new byte[l.h.Length]); l.Store(env);
            return true;
        }

        public static void RemovePaint(EnvironmentDef env, int i) { var l = From(env); env.terrain.paints.RemoveAt(i); l.paints.RemoveAt(i); l.Store(env); }

        // ---- Saving ----

        /// <summary>The land of a scene. Flat where there is none, or when what was saved is damaged.</summary>
        public static Land From(EnvironmentDef env)
        {
            var d = env.terrain; var land = new Land(env.groundSize, d != null && d.cells > 0 ? d.cells : CellsFor(env.groundSize)); int all = land.h.Length;
            var raw = Unpack(d?.heights, all * 2);
            if (raw != null)
            {
                // Each height was saved as the difference from what its neighbours suggest.
                var q = new int[all];
                for (int n = 0; n < all; n++) { int z = raw[n] | raw[n + all] << 8; q[n] = (short)(Guess(q, n, land.side) + ((z >> 1) ^ -(z & 1))); land.h[n] = Mathf.Clamp(q[n] * Unit, -Highest, Highest); }
            }
            int count = d?.paints?.Count ?? 0; var cover = count > 0 ? Unpack(d.painted, all * count) : null;
            for (int k = 0; k < count; k++) { var b = new byte[all]; if (cover != null) Array.Copy(cover, k * all, b, 0, all); land.paints.Add(b); }
            return land;
        }

        public void Store(EnvironmentDef env)
        {
            var d = env.terrain = env.terrain ?? TerrainDef.New(); int all = h.Length; d.cells = cells; env.groundSize = size;
            var q = new int[all]; var raw = new byte[all * 2]; bool flat = true;
            for (int n = 0; n < all; n++)
            {
                q[n] = Mathf.RoundToInt(h[n] / Unit); flat &= q[n] == 0;
                int e = (short)(q[n] - Guess(q, n, side)), z = (e << 1) ^ (e >> 31); raw[n] = (byte)z; raw[n + all] = (byte)(z >> 8);
            }
            d.heights = flat ? "" : Pack(raw);
            var cover = new byte[all * paints.Count]; bool bare = true;
            for (int k = 0; k < paints.Count; k++) { Array.Copy(paints[k], 0, cover, k * all, all); if (bare) foreach (var b in paints[k]) if (b != 0) { bare = false; break; } }
            d.painted = bare ? "" : Pack(cover);
        }

        static int Guess(int[] q, int n, int side) => n < side ? n == 0 ? 0 : q[n - 1] : n % side == 0 ? q[n - side] : q[n - 1] + q[n - side] - q[n - side - 1];

        static string Pack(byte[] raw)
        {
            using (var ms = new MemoryStream())
            {
                using (var z = new DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(raw, 0, raw.Length);
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        static byte[] Unpack(string packed, int length)
        {
            if (string.IsNullOrEmpty(packed)) return null;
            try
            {
                var raw = new byte[length]; int at = 0, n;
                using (var z = new DeflateStream(new MemoryStream(Convert.FromBase64String(packed)), CompressionMode.Decompress))
                    while (at < length && (n = z.Read(raw, at, length - at)) > 0) at += n;
                return at == length ? raw : null;
            }
            catch (Exception e) when (e is FormatException || e is InvalidDataException) { return null; }
        }

        // ---- Showing it ----

        public int Chunks => (cells + Chunk - 1) / Chunk;

        /// <summary>One square of the surface. Texture coordinates go from 0 to 1 across the whole land.</summary>
        /// <param name="floor">Nothing goes lower than this.</param>
        public MeshData Surface(int cx, int cz, float floor = float.MinValue)
        {
            int i0 = cx * Chunk, j0 = cz * Chunk, i1 = Mathf.Min(cells, i0 + Chunk), j1 = Mathf.Min(cells, j0 + Chunk), w = i1 - i0 + 1;
            var m = new MeshData();
            for (int j = j0; j <= j1; j++)
                for (int i = i0; i <= i1; i++)
                {
                    var c = Corner(i, j); m.v.Add(new Vector3(c.x, Mathf.Max(floor, h[i + j * side]), c.y)); m.n.Add(Normal(i, j)); m.uv.Add(new Vector2((float)i / cells, (float)j / cells));
                }
            for (int j = 0; j < j1 - j0; j++)
                for (int i = 0; i < i1 - i0; i++) { int a = i + j * w; m.t.Add(a); m.t.Add(a + w); m.t.Add(a + w + 1); m.t.Add(a); m.t.Add(a + w + 1); m.t.Add(a + 1); }
            return m;
        }

        /// <summary>The sides of the block of ground, so nobody sees underneath it from its edge.</summary>
        public MeshData Rim(float deep)
        {
            var m = new MeshData();
            void Side(int start, int next, Vector3 outward)
            {
                for (int k = 0; k <= cells; k++)
                {
                    int n = start + next * k; var c = Corner(n % side, n / side); int b = m.v.Count;
                    foreach (var y in new[] { h[n], h[n] - deep }) { m.v.Add(new Vector3(c.x, y, c.y)); m.n.Add(outward); m.uv.Add(new Vector2((float)k / cells, y / size)); }
                    if (k < cells) { m.t.Add(b); m.t.Add(b + 2); m.t.Add(b + 1); m.t.Add(b + 1); m.t.Add(b + 2); m.t.Add(b + 3); }
                }
            }
            Side(0, 1, Vector3.back); Side(side * side - 1, -1, Vector3.forward); Side(cells * side, -side, Vector3.left); Side(cells, side, Vector3.right);
            return m;
        }

        /// <summary>All of it in a few large steps, for pictures: one mesh for each colour.</summary>
        public List<(MeshData mesh, Color color)> Pictured(EnvironmentDef env, int n)
        {
            var d = env.terrain; var r = new List<(MeshData mesh, Color color)> { (new MeshData(), env.groundColor), (new MeshData(), d.cliffColor) };
            foreach (var p in d.paints) r.Add((new MeshData(), p.color));
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    int mid = (2 * i + 1) * cells / (2 * n) + (2 * j + 1) * cells / (2 * n) * side, k = paints.Count - 1; while (k >= 0 && paints[k][mid] < 128) k--;
                    var m = r[k >= 0 ? k + 2 : d.cliffs && Normal(mid % side, mid / side).y < 0.75f ? 1 : 0].mesh; int at = m.v.Count;
                    for (int c = 0; c < 4; c++) { int a = (i + (c & 1)) * cells / n, b = (j + (c >> 1)) * cells / n; var p = Corner(a, b); m.v.Add(new Vector3(p.x, h[a + b * side], p.y)); m.n.Add(Normal(a, b)); }
                    foreach (var t in new[] { 0, 2, 3, 0, 3, 1 }) m.t.Add(at + t);
                }
            r.RemoveAll(x => x.mesh.v.Count == 0);
            return r;
        }

        float Cover(byte[] b, float u, float v)
        {
            u = Mathf.Clamp(u, 0f, cells); v = Mathf.Clamp(v, 0f, cells); int i = Mathf.Min((int)u, cells - 1), j = Mathf.Min((int)v, cells - 1), a = i + j * side; float fx = u - i, fz = v - j;
            return MathX.Lerp(MathX.Lerp(b[a], b[a + 1], fx), MathX.Lerp(b[a + side], b[a + side + 1], fx), fz);
        }

        /// <summary>How steep every corner is as a covering of rock: 255 on a cliff.</summary>
        public void Cliffs(byte[] into, Patch p)
        {
            for (int j = p.z0; j <= p.z1; j++) for (int i = p.x0; i <= p.x1; i++) into[i + j * side] = (byte)Mathf.RoundToInt(255f * (1f - MathX.Smooth(0.68f, 0.82f, Normal(i, j).y)));
        }

        public bool Covers(byte[] b, int cx, int cz)
        {
            for (int j = cz * Chunk; j <= Mathf.Min(cells, (cz + 1) * Chunk); j++) for (int i = cx * Chunk; i <= Mathf.Min(cells, (cx + 1) * Chunk); i++) if (b[i + j * side] > 0) return true;
            return false;
        }

        /// <summary>Draws a covering as see-through white, with ragged edges instead of a soft blur. The picture covers all of the land.</summary>
        /// <param name="wide">Pixels along each side of the whole picture.</param>
        /// <param name="p">The corners to draw; gives back which pixels those were.</param>
        public Color32[] Mask(byte[] cover, int wide, int salt, ref Patch p)
        {
            float per = (float)wide / cells;
            p = new Patch(Mathf.Clamp(Mathf.FloorToInt((p.x0 - 1) * per), 0, wide - 1), Mathf.Clamp(Mathf.FloorToInt((p.z0 - 1) * per), 0, wide - 1), Mathf.Clamp(Mathf.CeilToInt((p.x1 + 1) * per), 0, wide - 1), Mathf.Clamp(Mathf.CeilToInt((p.z1 + 1) * per), 0, wide - 1));
            var q = p; int w = q.x1 - q.x0 + 1; var px = new Color32[w * (q.z1 - q.z0 + 1)];
            System.Threading.Tasks.Parallel.For(q.z0, q.z1 + 1, y =>
            {
                for (int x = q.x0; x <= q.x1; x++)
                {
                    float u = (x + 0.5f) / per, v = (y + 0.5f) / per, k = Cover(cover, u, v) / 255f;
                    if (k > 0.004f && k < 0.996f)
                    {
                        float ragged = MathX.Noise(u * step * 1.9f, v * step * 1.9f, salt + 0.5f) * 0.65f + MathX.Noise(u * step * 5.3f, v * step * 5.3f, salt + 20.5f) * 0.35f;
                        k = MathX.Smooth(0f, 1f, (k - ragged * 0.6f) / 0.4f);
                    }
                    px[x - q.x0 + (y - q.z0) * w] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(k)));
                }
            });
            return px;
        }
    }
}
