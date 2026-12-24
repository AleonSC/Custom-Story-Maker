using System;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Pure C# maths, so geometry and poses can be built on worker threads and unit-tested outside Unity.</summary>
    public static class MathX
    {
        public const float Deg = Mathf.PI / 180f;

        public static Quaternion Euler(float x, float y, float z)
        {
            x *= Deg * 0.5f; y *= Deg * 0.5f; z *= Deg * 0.5f;
            var qx = new Quaternion(Mathf.Sin(x), 0, 0, Mathf.Cos(x));
            var qy = new Quaternion(0, Mathf.Sin(y), 0, Mathf.Cos(y));
            var qz = new Quaternion(0, 0, Mathf.Sin(z), Mathf.Cos(z));
            return qy * qx * qz;
        }
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        /// <summary>Degrees in Unity's Z-X-Y order, each between -180 and 180.</summary>
        public static Vector3 ToEuler(Quaternion q)
        {
            float sx = 2f * (q.w * q.x - q.y * q.z);
            const float R = 180f / Mathf.PI;
            if (Mathf.Abs(sx) > 0.9999995f)
                return new Vector3(90f * Mathf.Sign(sx), Mathf.Atan2(2f * (q.w * q.y - q.x * q.z), 1f - 2f * (q.y * q.y + q.z * q.z)) * R, 0f);
            return new Vector3(Mathf.Asin(sx) * R, Mathf.Atan2(2f * (q.w * q.y + q.x * q.z), 1f - 2f * (q.x * q.x + q.y * q.y)) * R, Mathf.Atan2(2f * (q.w * q.z + q.x * q.y), 1f - 2f * (q.x * q.x + q.z * q.z)) * R);
        }

        /// <summary>The rotation that turns the X, Y and Z axes into these three, which have to be at right angles.</summary>
        public static Quaternion Axes(Vector3 x, Vector3 y, Vector3 z)
        {
            float trace = x.x + y.y + z.z;
            Quaternion q;
            if (trace > 0f) { float s = Mathf.Sqrt(trace + 1f) * 2f; q = new Quaternion((y.z - z.y) / s, (z.x - x.z) / s, (x.y - y.x) / s, s / 4f); }
            else if (x.x > y.y && x.x > z.z) { float s = Mathf.Sqrt(1f + x.x - y.y - z.z) * 2f; q = new Quaternion(s / 4f, (x.y + y.x) / s, (z.x + x.z) / s, (y.z - z.y) / s); }
            else if (y.y > z.z) { float s = Mathf.Sqrt(1f + y.y - x.x - z.z) * 2f; q = new Quaternion((x.y + y.x) / s, s / 4f, (y.z + z.y) / s, (z.x - x.z) / s); }
            else { float s = Mathf.Sqrt(1f + z.z - x.x - y.y) * 2f; q = new Quaternion((z.x + x.z) / s, (y.z + z.y) / s, s / 4f, (x.y - y.x) / s); }
            return q;
        }

        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ---- Noise ----

        static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        public static float Hash01(int x, int y) => Hash(x, y, 17);

        /// <summary>Smooth value noise, 0-1.</summary>
        public static float Noise(float x, float y, float z)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fy = y - iy, fz = z - iz;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
            float a = Lerp(Lerp(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), fx), Lerp(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), fx), fy);
            float b = Lerp(Lerp(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), fx), Lerp(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), fx), fy);
            return Lerp(a, b, fz);
        }

        /// <summary>Value noise that repeats every <paramref name="period"/> cells, for tiling textures.</summary>
        public static float TileNoise(float x, float y, int period, int seed)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int x0 = Mod(ix, period), x1 = Mod(ix + 1, period), y0 = Mod(iy, period), y1 = Mod(iy + 1, period);
            return Lerp(Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        public static float TileFbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileNoise(u * period, v * period, period, seed + i) * amp;
                norm += amp; amp *= 0.5f; period *= 2;
            }
            return sum / norm;
        }

        public static int Mod(int a, int b) { int m = a % b; return m < 0 ? m + b : m; }

        // ---- Easing ----

        public static float Ease(string name, float t)
        {
            t = Mathf.Clamp01(t);
            switch (name)
            {
                case "Linear": return t;
                case "Bounce":
                {
                    const float n = 7.5625f, d = 2.75f;
                    if (t < 1 / d) return n * t * t;
                    if (t < 2 / d) { t -= 1.5f / d; return n * t * t + 0.75f; }
                    if (t < 2.5f / d) { t -= 2.25f / d; return n * t * t + 0.9375f; }
                    t -= 2.625f / d; return n * t * t + 0.984375f;
                }
                case "Overshoot": { const float c = 1.70158f; float u = t - 1; return 1 + (c + 1) * u * u * u + c * u * u; }
                default: return t * t * (3 - 2 * t);
            }
        }
    }
}
