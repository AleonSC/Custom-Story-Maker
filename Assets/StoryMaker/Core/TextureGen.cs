using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace StoryMaker
{
    public sealed class TextureData { public int size; public Color32[] albedo, normal; }

    /// <summary>
    /// Seamless surface patterns made from maths, so the project ships no image files.
    /// Each pattern returns brightness (tinted by the object's colour) and height (turned into a normal map).
    /// </summary>
    public static class TextureGen
    {
        public static readonly string[] Names =
        {
            "Plain", "Grass", "Dirt", "Sand", "Snow", "Stone", "Cobblestone", "Bricks", "Concrete", "Plaster", "Planks", "Wood", "Bark", "Shingles", "Tiles",
            "Checker", "Metal", "Fabric", "Carpet", "Stripes", "Dots", "Leaves", "Water", "Marble", "Moon dust", "Hull panels", "Window lights", "Raindrops", "Soft spot"
        };

        const int Size = 256;

        public static TextureData Make(string name)
        {
            var d = new TextureData { size = Size, albedo = new Color32[Size * Size], normal = new Color32[Size * Size] };
            var h = new float[Size * Size];
            float bump = 2f;
            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    var (b, height, tint) = Sample(name, (x + 0.5f) / Size, (y + 0.5f) / Size, out float strength);
                    bump = strength;
                    h[x + y * Size] = height;
                    float v = Mathf.Clamp01(b);
                    d.albedo[x + y * Size] = new Color(Mathf.Clamp01(v * tint.r), Mathf.Clamp01(v * tint.g), Mathf.Clamp01(v * tint.b), tint.a);
                }
            });
            Parallel.For(0, Size, y =>
            {
                for (int x = 0; x < Size; x++)
                {
                    float H(int i, int j) => h[MathX.Mod(i, Size) + MathX.Mod(j, Size) * Size];
                    var n = new Vector3((H(x - 1, y) - H(x + 1, y)) * bump, (H(x, y - 1) - H(x, y + 1)) * bump, 1).normalized;
                    d.normal[x + y * Size] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1);
                }
            });
            return d;
        }

        static float Fbm(float u, float v, int period, int oct, int seed) => MathX.TileFbm(u, v, period, oct, seed);
        static float Frac(float x) => x - Mathf.Floor(x);

        static (float bright, float height, Color tint) Sample(string name, float u, float v, out float bump)
        {
            bump = 2f;
            Color w = Color.white;
            switch (name)
            {
                case "Grass":
                {
                    float a = Fbm(u, v, 11, 3, 1), b = MathX.TileNoise(u * 90, v * 45, 45 * 2, 2) * 0.5f + MathX.TileNoise(u * 60, v * 128, 128, 3) * 0.5f;
                    bump = 3; return (0.72f + 0.13f * a + 0.28f * (b - 0.5f), b, Color.Lerp(new Color(0.98f, 0.99f, 0.86f), new Color(0.92f, 1, 0.9f), a));
                }
                case "Dirt": { float a = Fbm(u, v, 5, 5, 11), s = Mathf.Max(0, MathX.TileNoise(u * 40, v * 40, 40, 12) - 0.8f) * 3; bump = 5; return (0.58f + 0.42f * a + s * 0.2f, a + s * 0.4f, w); }
                case "Sand": { float r = 0.5f + 0.5f * Mathf.Sin((v * 10 + 0.6f * Fbm(u, v, 4, 2, 21)) * 2 * Mathf.PI), g = MathX.TileNoise(u * 128, v * 128, 128, 22); bump = 1.4f; return (0.82f + 0.08f * r + 0.1f * g, r * 0.6f + g * 0.3f, w); }
                case "Snow": { float a = Fbm(u, v, 5, 3, 31), g = MathX.TileNoise(u * 128, v * 128, 128, 32); bump = 3; return (0.9f + 0.08f * a + 0.03f * g, a, new Color(0.96f, 0.98f, 1)); }
                case "Stone": { float a = Fbm(u, v, 4, 5, 41), c = Mathf.Abs(Fbm(u, v, 5, 3, 42) - 0.5f) * 2; float crack = MathX.Smooth(0.06f, 0f, c); bump = 6; return (0.6f + 0.4f * a - 0.25f * crack, a - 0.5f * crack, w); }
                case "Cobblestone": { Cells(u, v, 7, 51, out float edge, out float id); float m = MathX.Smooth(0.02f, 0.16f, edge); bump = 7; return (0.32f + m * (0.42f + 0.22f * id) + 0.1f * Fbm(u, v, 24, 2, 52), m * 0.7f + 0.1f * id, w); }
                case "Bricks": { Rows(u, v, 4, 8, 0.5f, 0.035f, 0.07f, 61, out float m, out float id); float n = Fbm(u, v, 24, 3, 62); bump = 5; return (Mathf.Lerp(0.88f, 0.55f + 0.27f * id + 0.16f * n, m), m * 0.7f + n * 0.12f, Color.Lerp(new Color(1, 0.98f, 0.95f), w, m)); }
                case "Concrete": { float a = Fbm(u, v, 4, 4, 71), g = MathX.TileNoise(u * 100, v * 100, 100, 72), pit = Mathf.Max(0, 0.16f - MathX.TileNoise(u * 34, v * 34, 34, 73)) * 4; bump = 2.5f; return (0.74f + 0.18f * a + 0.06f * g - pit * 0.3f, a * 0.4f + g * 0.1f - pit, w); }
                case "Plaster": { float a = Fbm(u, v, 12, 4, 81); bump = 1.8f; return (0.9f + 0.1f * a, a, w); }
                case "Planks":
                {
                    Rows(v, u, 1, 6, 0.37f, 0.008f, 0.05f, 91, out float m, out float id);
                    float g = Grain(v, u * 6 + id * 7.3f, 92); bump = 3.5f;
                    return (Mathf.Lerp(0.25f, 0.6f + 0.2f * id + 0.24f * g, m), m * 0.5f + g * 0.16f, w);
                }
                case "Wood": { float g = Grain(v, u * 5, 101); bump = 1.6f; return (0.62f + 0.36f * g, g * 0.5f, w); }
                case "Bark": { float a = Mathf.Abs(MathX.TileNoise(u * 14 + 2.2f * MathX.TileNoise(u * 7, v * 7, 7, 112), v * 3, 14 * 3, 111) - 0.5f) * 2; bump = 9; return (0.42f + 0.58f * a, a, w); }
                case "Shingles":
                {
                    float r = v * 8, row = Mathf.Floor(r), f = Frac(r), c = u * 6 + (row % 2) * 0.5f, id = MathX.Hash01(MathX.Mod(Mathf.FloorToInt(c), 6), (int)row + 5), e = Mathf.Min(Frac(c), 1 - Frac(c));
                    float gap = MathX.Smooth(0.01f, 0.05f, e); bump = 7;
                    return ((0.55f + 0.25f * id + 0.2f * (1 - f)) * Mathf.Lerp(0.4f, 1, gap) * Mathf.Lerp(0.5f, 1, MathX.Smooth(1, 0.9f, f)), (1 - f) * 0.7f * gap, w);
                }
                case "Tiles": { Rows(u, v, 4, 4, 0, 0.018f, 0.018f, 131, out float m, out float id); bump = 5; return (Mathf.Lerp(0.6f, 0.92f + 0.08f * id, m), m * 0.6f, w); }
                case "Checker": { bool on = (Mathf.FloorToInt(u * 4) + Mathf.FloorToInt(v * 4)) % 2 == 0; bump = 0; return (on ? 1 : 0.35f, 0, w); }
                case "Metal": { float g = MathX.TileNoise(u * 4, v * 128, 128, 141); float ex = Mathf.Min(Frac(u * 2), 1 - Frac(u * 2)), ey = Mathf.Min(Frac(v * 2), 1 - Frac(v * 2)), seam = MathX.Smooth(0.004f, 0.02f, Mathf.Min(ex, ey)), rx = ex - 0.07f, ry = ey - 0.07f, rivet = MathX.Smooth(0.03f, 0.018f, Mathf.Sqrt(rx * rx + ry * ry)); bump = 4; return ((0.8f + 0.16f * g) * Mathf.Lerp(0.5f, 1, seam) + rivet * 0.08f, seam * 0.5f + rivet * 0.5f, w); }
                case "Fabric": { float a = Mathf.Sin(u * 64 * 2 * Mathf.PI), b = Mathf.Sin(v * 64 * 2 * Mathf.PI); bump = 1.4f; float k = Mathf.Max(a, b); return (0.82f + 0.12f * k + 0.08f * Fbm(u, v, 8, 2, 151), k * 0.5f, w); }
                case "Carpet": { float g = MathX.TileNoise(u * 128, v * 128, 128, 161), a = Fbm(u, v, 6, 3, 162); bump = 3; return (0.68f + 0.2f * g + 0.14f * a, g, w); }
                case "Stripes": bump = 0; return (Frac(u * 4) < 0.5f ? 1 : 0.42f, 0, w);
                case "Dots": { float x = Frac(u * 4) - 0.5f, y = Frac(v * 4) - 0.5f; bump = 0; return (Mathf.Lerp(1, 0.4f, MathX.Smooth(0.27f, 0.25f, Mathf.Sqrt(x * x + y * y))), 0, w); }
                case "Leaves": { Cells(u, v, 11, 171, out float edge, out float id); float m = MathX.Smooth(0, 0.3f, edge); bump = 6; return (0.36f + 0.34f * id + 0.32f * m, m * 0.7f + id * 0.3f, Color.Lerp(new Color(0.9f, 1, 0.8f), new Color(1, 0.96f, 0.72f), id)); }
                case "Water": { float a = Fbm(u, v, 5, 3, 181), b = Mathf.Abs(Fbm(u, v, 7, 2, 182) - 0.5f) * 2; bump = 5; return (0.8f + 0.22f * a, a + b * 0.3f, w); }
                case "Marble": { float a = Fbm(u, v, 4, 5, 191), vein = Mathf.Abs(Mathf.Sin((u + v + a * 1.6f) * 2 * Mathf.PI)); bump = 0.3f; return (0.72f + 0.28f * Mathf.Pow(vein, 0.35f), 0, w); }
                case "Moon dust":
                {
                    // Craters of three sizes: a dark bowl inside a raised, brighter rim.
                    float a = Fbm(u, v, 5, 5, 201), g = MathX.TileNoise(u * 128, v * 128, 128, 202), h = 0, shade = 0;
                    foreach (var (n, seed, deep) in new[] { (3, 211, 1f), (7, 212, 0.6f), (15, 213, 0.35f) })
                    {
                        float x = u * n, y = v * n; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
                        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                        {
                            int cx = MathX.Mod(ix + i, n), cy = MathX.Mod(iy + j, n); float r = 0.12f + 0.26f * MathX.Hash01(cx + seed, cy + 31);
                            if (MathX.Hash01(cx, cy + seed * 2) < 0.45f) continue;
                            float px = ix + i + 0.5f + 0.4f * (MathX.Hash01(cx + seed, cy) - 0.5f), py = iy + j + 0.5f + 0.4f * (MathX.Hash01(cx, cy + seed) - 0.5f);
                            float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y)) / r, bowl = MathX.Smooth(1f, 0.35f, d), rim = Mathf.Exp(-(d - 1.05f) * (d - 1.05f) * 28);
                            h += deep * r * 2.2f * (0.5f * rim - bowl); shade += deep * (0.09f * rim - 0.13f * bowl);
                        }
                    }
                    bump = 5; return (0.66f + 0.24f * a + 0.06f * g + shade, 0.35f * a + 0.05f * g + h, w);
                }
                case "Hull panels":
                {
                    // Large plates with a few split in two, thin dark gaps and small fixings in the corners.
                    float x = u * 2, y = v * 2; int cx = MathX.Mod(Mathf.FloorToInt(x), 2), cy = MathX.Mod(Mathf.FloorToInt(y), 2); float fx = Frac(x), fy = Frac(y), id = MathX.Hash01(cx + 221, cy + 7);
                    bool split = (cx + cy) % 2 == 0; if (split) { id = MathX.Hash01(cx + 5, cy + (fy < 0.5f ? 222 : 223)); fy = Frac(fy * 2); }
                    float ex = Mathf.Min(fx, 1 - fx), ey = Mathf.Min(fy, 1 - fy) * (split ? 0.5f : 1), gap = MathX.Smooth(0.008f, 0.022f, Mathf.Min(ex, ey)), rx = ex - 0.07f, ry = ey - 0.07f, dot = MathX.Smooth(0.02f, 0.012f, Mathf.Sqrt(rx * rx + ry * ry));
                    bump = 4; return (Mathf.Lerp(0.5f, 0.9f + 0.09f * id, gap) - 0.22f * dot, gap * 0.6f - dot * 0.3f, w);
                }
                case "Window lights":
                {
                    // Sixteen floors of sixteen windows. About a third have someone home, each with its own lamp and curtains.
                    float x = u * 16, y = v * 16; int cx = MathX.Mod(Mathf.FloorToInt(x), 16), cy = MathX.Mod(Mathf.FloorToInt(y), 16); float fx = Frac(x), fy = Frac(y), id = MathX.Hash01(cx + 231, cy + 5), floor = MathX.Hash01(cy + 232, 9);
                    float pane = MathX.Smooth(0.12f, 0.2f, fx) * MathX.Smooth(0.88f, 0.8f, fx) * MathX.Smooth(0.2f, 0.28f, fy) * MathX.Smooth(0.86f, 0.78f, fy);
                    bool on = id < (floor > 0.85f ? 0.75f : 0.3f); float lamp = 0.45f + 0.55f * MathX.Hash01(cx + 7, cy + 233);
                    bump = 3; return (Mathf.Lerp(0.07f, on ? lamp * (0.75f + 0.25f * fy) : 0.025f, pane), -0.5f * pane, w);
                }
                case "Raindrops":
                {
                    // Drops of three sizes and a few that have started to run. The clear parts are see-through on glass.
                    float h = 0;
                    foreach (var (n, seed, few) in new[] { (6, 241, 0.72f), (13, 242, 0.62f), (31, 243, 0.55f) })
                    {
                        float x = u * n, y = v * n; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), cx = MathX.Mod(ix, n), cy = MathX.Mod(iy, n);
                        if (MathX.Hash01(cx + seed, cy) < few) continue;
                        float r = 0.08f + 0.17f * MathX.Hash01(cx, cy + seed), px = x - ix - 0.5f - 0.5f * (MathX.Hash01(cx + seed, cy + 3) - 0.5f), py = (y - iy - 0.5f - 0.5f * (MathX.Hash01(cx + 3, cy + seed) - 0.5f)) * 0.8f;
                        h = Mathf.Max(h, Mathf.Sqrt(Mathf.Max(0, 1 - (px * px + py * py) / (r * r))) * (6f / n + 0.25f));
                    }
                    float s = u * 7; int col = MathX.Mod(Mathf.FloorToInt(s), 7); float drift = 0.5f + 0.25f * Mathf.Sin((v + MathX.Hash01(col, 244)) * 2 * Mathf.PI) + 0.1f * Mathf.Sin((v * 3 + MathX.Hash01(col, 245)) * 2 * Mathf.PI), run = Frac(v + MathX.Hash01(col, 246));
                    float trail = MathX.Smooth(0.07f, 0.02f, Mathf.Abs(Frac(s) - drift)) * MathX.Smooth(0.45f, 0.4f, run) * MathX.Smooth(0f, 0.3f, run);
                    h = Mathf.Max(h, trail * 0.4f); bump = 6; return (1, h * 0.5f, new Color(1, 1, 1, Mathf.Lerp(0.16f, 1, Mathf.Clamp01(h * 1.6f))));
                }
                case "Soft spot":
                {
                    // Laid over a shape once, from the middle outwards: a pool of light, a stain or a puddle without an edge.
                    float x = Mathf.Min(u, 1 - u) * 2, y = Mathf.Min(v, 1 - v) * 2, far = Mathf.Sqrt(x * x + y * y) + 0.05f * (Fbm(u, v, 6, 2, 251) - 0.5f);
                    bump = 0; return (1, 0, new Color(1, 1, 1, Mathf.Pow(MathX.Smooth(1f, 0f, far / 0.96f), 2.2f)));
                }
                default: bump = 0; return (1, 0, w);
            }
        }

        static float Grain(float along, float across, int seed)
        {
            float w = MathX.TileNoise(along * 3, across * 3, 768, seed) * 1.4f;
            return 0.5f + 0.32f * Mathf.Sin((across * 4 + w) * 2 * Mathf.PI) * MathX.TileNoise(along * 4, across * 5, 1024, seed + 1) + 0.3f * (MathX.TileNoise(along * 8, across * 40, 4096, seed + 2) - 0.5f);
        }

        static void Rows(float u, float v, int cols, int rows, float shift, float gapU, float gapV, int seed, out float mask, out float id)
        {
            float r = v * rows; int row = Mathf.FloorToInt(r);
            float c = u * cols + (shift == 0.5f ? row % 2 * 0.5f : Frac(row * shift));
            int col = Mathf.FloorToInt(c);
            float eu = Mathf.Min(Frac(c), 1 - Frac(c)), ev = Mathf.Min(Frac(r), 1 - Frac(r));
            mask = MathX.Smooth(gapU * 0.6f, gapU * 1.5f, eu) * MathX.Smooth(gapV * 0.6f, gapV * 1.5f, ev);
            id = MathX.Hash01(MathX.Mod(col, cols) + seed, MathX.Mod(row, rows));
        }

        static void Cells(float u, float v, int n, int seed, out float edge, out float id)
        {
            float x = u * n, y = v * n; int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float d1 = 9, d2 = 9; id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int cx = MathX.Mod(ix + i, n), cy = MathX.Mod(iy + j, n);
                    float px = ix + i + 0.15f + 0.7f * MathX.Hash01(cx + seed, cy), py = iy + j + 0.15f + 0.7f * MathX.Hash01(cx, cy + seed);
                    float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < d1) { d2 = d1; d1 = d; id = MathX.Hash01(cx + seed * 3, cy + 7); } else if (d < d2) d2 = d;
                }
            edge = d2 - d1;
        }
    }
}
