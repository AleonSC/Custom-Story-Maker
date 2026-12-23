using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>One soft primitive: a tapered capsule or an ellipsoid.</summary>
    public sealed class Blob
    {
        Vector3 a, ba, rad, invRad, invRad2;
        float len2, r1, r2, bulge, minRad;
        bool ellipsoid, rotated;
        Quaternion inv = Quaternion.identity;
        Vector3 center;
        float bound;

        public static Blob Cone(Vector3 a, Vector3 b, float r1, float r2, float bulge = 0)
        {
            var o = new Blob { a = a, ba = b - a, r1 = r1, r2 = r2, bulge = bulge, center = (a + b) * 0.5f };
            o.len2 = Mathf.Max(1e-8f, o.ba.sqrMagnitude);
            o.bound = o.ba.magnitude * 0.5f + Mathf.Max(r1, r2) + Mathf.Max(0, bulge);
            return o;
        }

        public static Blob Ball(Vector3 c, float r) => Ellipsoid(c, new Vector3(r, r, r));

        public static Blob Ellipsoid(Vector3 c, Vector3 r, Vector3 euler = default)
        {
            var o = new Blob { ellipsoid = true, center = c, rad = r, bound = Mathf.Max(r.x, Mathf.Max(r.y, r.z)), minRad = Mathf.Min(r.x, Mathf.Min(r.y, r.z)) };
            o.invRad = new Vector3(1 / r.x, 1 / r.y, 1 / r.z);
            o.invRad2 = new Vector3(o.invRad.x * o.invRad.x, o.invRad.y * o.invRad.y, o.invRad.z * o.invRad.z);
            if (euler != Vector3.zero) { o.rotated = true; o.inv = MathX.Inverse(MathX.Euler(euler)); }
            return o;
        }

        /// <summary>Lower bound on the distance, used to skip far-away blobs.</summary>
        public float Bound(Vector3 p)
        {
            float x = p.x - center.x, y = p.y - center.y, z = p.z - center.z;
            return Mathf.Sqrt(x * x + y * y + z * z) - bound;
        }

        public float Eval(Vector3 p)
        {
            if (ellipsoid)
            {
                var q = new Vector3(p.x - center.x, p.y - center.y, p.z - center.z);
                if (rotated) q = inv * q;
                float ax = q.x * invRad.x, ay = q.y * invRad.y, az = q.z * invRad.z;
                float k0 = Mathf.Sqrt(ax * ax + ay * ay + az * az);
                float bx = q.x * invRad2.x, by = q.y * invRad2.y, bz = q.z * invRad2.z;
                float k1 = Mathf.Sqrt(bx * bx + by * by + bz * bz);
                return k1 < 1e-6f ? -minRad : k0 * (k0 - 1f) / k1;
            }
            float px = p.x - a.x, py = p.y - a.y, pz = p.z - a.z;
            float t = (px * ba.x + py * ba.y + pz * ba.z) / len2;
            t = t < 0 ? 0 : t > 1 ? 1 : t;
            px -= ba.x * t; py -= ba.y * t; pz -= ba.z * t;
            return Mathf.Sqrt(px * px + py * py + pz * pz) - (r1 + (r2 - r1) * t + bulge * 4 * t * (1 - t));
        }
    }

    /// <summary>Blobs melted together.</summary>
    public sealed class BlobGroup
    {
        readonly List<Blob> blobs = new List<Blob>();
        public float k;
        public BlobGroup(float smoothness) { k = smoothness; }
        public BlobGroup Add(Blob b) { blobs.Add(b); return this; }

        public float Eval(Vector3 p)
        {
            float d = 10f;
            for (int i = 0; i < blobs.Count; i++)
            {
                if (blobs[i].Bound(p) > d + k) continue;
                d = Sdf.Union(d, blobs[i].Eval(p), k);
            }
            return d;
        }
    }

    public static class Sdf
    {
        public static float Union(float a, float b, float k)
        {
            float h = k - Mathf.Abs(a - b);
            float m = a < b ? a : b;
            return h <= 0 ? m : m - h * h / (4 * k);
        }
        public static float Cut(float a, float b, float k) => -Union(-a, b, k);        // a minus b
        public static float Both(float a, float b, float k) => -Union(-a, -b, k);

        /// <summary>
        /// Turns a distance field into a mesh ("naive surface nets"), with vertices pulled onto the surface and exact normals.
        /// The mesh is left open where the surface leaves the box.
        /// </summary>
        public static MeshData Mesh(Func<Vector3, float> field, Vector3 min, Vector3 max, float cell)
        {
            int nx = Mathf.CeilToInt((max.x - min.x) / cell) + 1, ny = Mathf.CeilToInt((max.y - min.y) / cell) + 1, nz = Mathf.CeilToInt((max.z - min.z) / cell) + 1;
            var d = new float[nx * ny * nz];
            const int B = 6;
            int bx = (nx + B - 1) / B, by = (ny + B - 1) / B, bz = (nz + B - 1) / B;
            float reach = B * cell * 1.3f;

            Parallel.For(0, bz, k =>
            {
                for (int j = 0; j < by; j++)
                    for (int i = 0; i < bx; i++)
                    {
                        int x1 = Math.Min(nx, (i + 1) * B), y1 = Math.Min(ny, (j + 1) * B), z1 = Math.Min(nz, (k + 1) * B);
                        var c = new Vector3(min.x + (i + 0.5f) * B * cell, min.y + (j + 0.5f) * B * cell, min.z + (k + 0.5f) * B * cell);
                        float dc = field(c);
                        bool far = Mathf.Abs(dc) > reach;
                        for (int z = k * B; z < z1; z++)
                            for (int y = j * B; y < y1; y++)
                                for (int x = i * B; x < x1; x++)
                                    d[x + nx * (y + ny * z)] = far ? dc : field(new Vector3(min.x + x * cell, min.y + y * cell, min.z + z * cell));
                    }
            });

            var m = new MeshData();
            var index = new int[nx * ny * nz];
            for (int i = 0; i < index.Length; i++) index[i] = -1;
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int at = x + nx * (y + ny * z), mask = 0;
                        for (int c = 0; c < 8; c++) if (d[at + (c & 1) + nx * ((c >> 1 & 1) + ny * (c >> 2 & 1))] < 0) mask |= 1 << c;
                        if (mask == 0 || mask == 255) continue;
                        float sx = 0, sy = 0, sz = 0; int n = 0;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 0; axis < 3; axis++)
                            {
                                int e = c | (1 << axis);
                                if (e == c || ((mask >> c) & 1) == ((mask >> e) & 1)) continue;
                                float da = d[at + (c & 1) + nx * ((c >> 1 & 1) + ny * (c >> 2 & 1))], db = d[at + (e & 1) + nx * ((e >> 1 & 1) + ny * (e >> 2 & 1))];
                                float t = da / (da - db);
                                sx += (c & 1) + (axis == 0 ? t : 0); sy += (c >> 1 & 1) + (axis == 1 ? t : 0); sz += (c >> 2 & 1) + (axis == 2 ? t : 0);
                                n++;
                            }
                        index[at] = m.v.Count;
                        m.v.Add(new Vector3(min.x + (x + sx / n) * cell, min.y + (y + sy / n) * cell, min.z + (z + sz / n) * cell));
                    }

            int[] step = { 1, nx, nx * ny };
            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int at = x + nx * (y + ny * z);
                        for (int axis = 0; axis < 3; axis++)
                        {
                            float a = d[at], b = d[at + step[axis]];
                            if (a < 0 == b < 0) continue;
                            int u = step[(axis + 1) % 3], w = step[(axis + 2) % 3];
                            int i0 = index[at], i1 = index[at - u], i2 = index[at - u - w], i3 = index[at - w];
                            if (i0 < 0 || i1 < 0 || i2 < 0 || i3 < 0) continue;
                            if (a < 0) { m.t.Add(i0); m.t.Add(i1); m.t.Add(i2); m.t.Add(i0); m.t.Add(i2); m.t.Add(i3); }
                            else { m.t.Add(i0); m.t.Add(i2); m.t.Add(i1); m.t.Add(i0); m.t.Add(i3); m.t.Add(i2); }
                        }
                    }

            // Pull vertices onto the true surface and read normals straight from the field.
            var verts = m.v.ToArray();
            var norms = new Vector3[verts.Length];
            float h = cell * 0.35f;
            Parallel.For(0, verts.Length, i =>
            {
                var p = verts[i];
                var g = Gradient(field, p, h);
                float dist = field(p);
                var q = p - g * Mathf.Clamp(dist, -cell * 0.6f, cell * 0.6f);
                var n = Gradient(field, q, h);
                // On a crease the two sides pull in different directions; keep the averaged position there so hems stay straight.
                bool crease = Vector3.Dot(g, n) < 0.93f;
                verts[i] = crease ? p : q;
                norms[i] = crease ? (g + n).normalized : n;
            });
            m.v = new List<Vector3>(verts);
            m.n = new List<Vector3>(norms);
            m.uv = new List<Vector2>(new Vector2[verts.Length]);
            return m;
        }

        static Vector3 Gradient(Func<Vector3, float> f, Vector3 p, float h)
        {
            var g = new Vector3(
                f(new Vector3(p.x + h, p.y, p.z)) - f(new Vector3(p.x - h, p.y, p.z)),
                f(new Vector3(p.x, p.y + h, p.z)) - f(new Vector3(p.x, p.y - h, p.z)),
                f(new Vector3(p.x, p.y, p.z + h)) - f(new Vector3(p.x, p.y, p.z - h)));
            float l = g.magnitude;
            return l > 1e-9f ? g / l : Vector3.up;
        }
    }
}
