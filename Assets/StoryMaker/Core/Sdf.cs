using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>One soft primitive: a tapered capsule, an ellipsoid, or a loft drawn by its outline.</summary>
    public sealed class Blob
    {
        Vector3 a, ba, invRad, invRad2;
        float len2, r1, r2, bulge, minRad;
        bool ellipsoid, rotated, limb;
        Quaternion inv = Quaternion.identity;
        Vector3 center;
        float bound, reach = 1f;

        public static Blob Cone(Vector3 a, Vector3 b, float r1, float r2, float bulge = 0)
        {
            var o = new Blob { a = a, ba = b - a, r1 = r1, r2 = r2, bulge = bulge, center = (a + b) * 0.5f };
            o.len2 = Mathf.Max(1e-8f, o.ba.sqrMagnitude);
            o.bound = o.ba.magnitude * 0.5f + Mathf.Max(r1, r2) + Mathf.Max(0, bulge);
            return o;
        }

        /// <summary>A cone whose sides level out at both ends, so two that meet at a joint run into each other without a ridge.</summary>
        public static Blob Limb(Vector3 a, Vector3 b, float r1, float r2, float bulge = 0) { var o = Cone(a, b, r1, r2, bulge); o.limb = true; return o; }

        public static Blob Ball(Vector3 c, float r) => Ellipsoid(c, new Vector3(r, r, r));

        public static Blob Ellipsoid(Vector3 c, Vector3 r, Vector3 euler = default)
        {
            var o = new Blob { ellipsoid = true, center = c, bound = Mathf.Max(r.x, Mathf.Max(r.y, r.z)), minRad = Mathf.Min(r.x, Mathf.Min(r.y, r.z)) };
            o.invRad = new Vector3(1 / r.x, 1 / r.y, 1 / r.z);
            o.invRad2 = new Vector3(o.invRad.x * o.invRad.x, o.invRad.y * o.invRad.y, o.invRad.z * o.invRad.z);
            // The ellipsoid formula reads a little short off-axis. Allowing for that keeps the surface free of tiny steps where a blob starts to count.
            float ratio = o.minRad / o.bound; o.reach = 2 * ratio / (1 + ratio * ratio);
            if (euler != Vector3.zero) { o.rotated = true; o.inv = MathX.Inverse(MathX.Euler(euler)); }
            return o;
        }

        // A loft's outline, evenly spaced: how far it reaches to +x, -x, +z and -z.
        const int Steps = 48;
        Vector4[] outline; float from, perStep, capLo, capHi, box;

        /// <summary>
        /// A limb or trunk drawn by its outline. Each row is a height along the shape's own y, then how far it reaches to +x, -x, +z and -z there.
        /// </summary>
        /// <param name="square">0 = round sections, 1 = square ones.</param>
        public static Blob Loft(Vector3 origin, Quaternion turn, float endLow, float endHigh, float square, float[,] rows)
        {
            int n = rows.GetLength(0);
            float lo = rows[0, 0], hi = rows[n - 1, 0], most = 0;
            var o = new Blob { a = origin, inv = MathX.Inverse(turn), from = lo, perStep = Steps / (hi - lo), capLo = endLow, capHi = endHigh, box = square, outline = new Vector4[Steps + 3] };
            float Slope(int i, int c) { int p = Math.Max(0, i - 1), q = Math.Min(n - 1, i + 1); return (rows[q, c] - rows[p, c]) / (rows[q, 0] - rows[p, 0]); }
            for (int s = 0, i = 0; s < Steps + 3; s++)
            {
                float y = Mathf.Clamp(lo + (s - 0.5f) / o.perStep, lo, hi);
                while (i < n - 2 && y > rows[i + 1, 0]) i++;
                float w = rows[i + 1, 0] - rows[i, 0], t = (y - rows[i, 0]) / w, t2 = t * t, t3 = t2 * t;
                float At(int c) => Mathf.Max(0.001f, (2 * t3 - 3 * t2 + 1) * rows[i, c] + (t3 - 2 * t2 + t) * w * Slope(i, c) + (3 * t2 - 2 * t3) * rows[i + 1, c] + (t3 - t2) * w * Slope(i + 1, c));
                var v = o.outline[s] = new Vector4(At(1), At(2), At(3), At(4));
                most = Mathf.Max(most, Mathf.Max(Mathf.Max(v.x, v.y), Mathf.Max(v.z, v.w)));
            }
            o.center = origin + turn * new Vector3(0, (lo + hi) / 2, 0); o.bound = (hi - lo) / 2 + Mathf.Max(most, Mathf.Max(endLow, endHigh));
            return o;
        }

        float Outline(Vector3 p)
        {
            var q = inv * new Vector3(p.x - a.x, p.y - a.y, p.z - a.z);
            float u = (q.y - from) * perStep, over = 0;
            if (u < 0) { over = (q.y - from) / capLo; u = 0; } else if (u > Steps) { over = (u - Steps) / (perStep * capHi); u = Steps; }
            u += 0.5f; int i = (int)u; if (i > Steps) i = Steps; float f = u - i, w0 = 0.5f * (1 - f) * (1 - f), w2 = 0.5f * f * f, w1 = 1 - w0 - w2;
            ref Vector4 A = ref outline[i], B = ref outline[i + 1], C = ref outline[Math.Min(i + 2, Steps + 2)];
            float rx = q.x > 0 ? A.x * w0 + B.x * w1 + C.x * w2 : A.y * w0 + B.y * w1 + C.y * w2, rz = q.z > 0 ? A.z * w0 + B.z * w1 + C.z * w2 : A.w * w0 + B.w * w1 + C.w * w2;
            float x = q.x / rx, z = q.z / rz, xx = x * x, zz = z * z, sum = xx + zz, k1 = xx / (rx * rx) + zz / (rz * rz);
            if (box > 0) sum = 0.5f * (sum + Mathf.Sqrt(Mathf.Max(0, sum * sum - 4 * box * xx * zz)));
            if (over != 0) { sum += over * over; float cap = over < 0 ? capLo : capHi; k1 += over * over / (cap * cap); }
            float k0 = Mathf.Sqrt(sum); k1 = Mathf.Sqrt(k1);
            return k1 < 1e-5f ? -Mathf.Min(rx, rz) : k0 * (k0 - 1) / k1;
        }

        /// <summary>Lower bound on the distance, used to skip far-away blobs.</summary>
        public float Bound(Vector3 p)
        {
            float x = p.x - center.x, y = p.y - center.y, z = p.z - center.z;
            return Mathf.Sqrt(x * x + y * y + z * z) * reach - bound;
        }
        public Vector3 Center => center;
        public float Radius => bound;

        public float Eval(Vector3 p)
        {
            if (outline != null) return Outline(p);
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
            if (limb) { float u = t * (1 - t); return Mathf.Sqrt(px * px + py * py + pz * pz) - (r1 + (r2 - r1) * t * t * (3 - 2 * t) + bulge * 16 * u * u); }
            return Mathf.Sqrt(px * px + py * py + pz * pz) - (r1 + (r2 - r1) * t + bulge * 4 * t * (1 - t));
        }
    }

    /// <summary>Blobs melted together.</summary>
    public sealed class BlobGroup
    {
        readonly List<Blob> blobs = new List<Blob>();
        readonly List<float> soft = new List<float>();         // how each melts in; below zero = cut away
        public float k;
        Vector3 center; float radius = -1f;
        public BlobGroup(float smoothness) { k = smoothness; }
        public BlobGroup Add(Blob b, float blend = 0) { blobs.Add(b); soft.Add(blend > 0 ? blend : k); radius = -1f; return this; }
        /// <summary>Takes a shape away from everything added so far.</summary>
        public BlobGroup Carve(Blob b, float blend) { blobs.Add(b); soft.Add(-blend); return this; }

        /// <summary>Call once all blobs are in, so far-away points can skip the whole group.</summary>
        public void Close()
        {
            center = Vector3.zero;
            foreach (var b in blobs) center += b.Center / blobs.Count;
            float r = 0;
            foreach (var b in blobs) r = Mathf.Max(r, (b.Center - center).magnitude + b.Radius);
            radius = r;
        }

        public float Eval(Vector3 p)
        {
            float d = 10f;
            for (int i = 0; i < blobs.Count; i++)
            {
                float s = soft[i];
                if (s < 0) { if (blobs[i].Bound(p) < -d - s) d = Sdf.Cut(d, blobs[i].Eval(p), -s); continue; }
                if (blobs[i].Bound(p) > d + s) continue;
                d = Sdf.Union(d, blobs[i].Eval(p), s);
            }
            return d;
        }

        /// <summary>Melts this group into <paramref name="d"/>, skipping the work when it is too far away to matter.</summary>
        public float Into(float d, Vector3 p, float blend)
        {
            return Far(p, d, blend) ? d : Sdf.Union(d, Eval(p), blend);
        }

        // Half the distance is a safe guess for how short the stretched blobs can read.
        public bool Far(Vector3 p, float d, float blend) => radius > 0 && ((p - center).magnitude - radius) * 0.5f > Mathf.Max(0, d) + blend + 0.02f;
    }

    /// <summary>Shallow lines drawn on a surface: folds of skin and gaps between muscles, or ridges of bone and tendon.</summary>
    public sealed class Creases
    {
        struct Line { public Vector3 a, ba, mid; public float len2, reach2, sharp, depth, more; }
        readonly List<Line> lines = new List<Line>();
        Vector3 center; float radius;
        const float Skin = 0.02f;

        /// <param name="depth">In metres. Below zero = a ridge.</param>
        public Creases Draw(float width, float depth, params Vector3[] points) => Add(width, depth, false, points);
        /// <summary>A line that rises out of nothing and fades away again.</summary>
        public Creases Fade(float width, float depth, params Vector3[] points) => Add(width, depth, true, points);

        Creases Add(float width, float depth, bool fade, Vector3[] points)
        {
            float At(int i) { float u = i / (points.Length - 1f); return fade ? depth * MathX.Smooth(0, 0.3f, Mathf.Min(u, 1 - u)) : depth; }
            for (int i = 0; i + 1 < points.Length; i++)
            {
                Vector3 a = points[i], ba = points[i + 1] - a; float reach = ba.magnitude / 2 + width * 3;
                lines.Add(new Line { a = a, ba = ba, mid = a + ba / 2, len2 = Mathf.Max(1e-8f, ba.sqrMagnitude), reach2 = reach * reach, sharp = 0.5f / (width * width), depth = At(i), more = At(i + 1) - At(i) });
            }
            center = Vector3.zero; foreach (var l in lines) center += l.mid / lines.Count;
            radius = 0; foreach (var l in lines) radius = Mathf.Max(radius, (l.mid - center).magnitude + Mathf.Sqrt(l.reach2));
            return this;
        }

        /// <summary>The distance <paramref name="d"/> with these lines pressed into the surface. Lines that touch each other don't add up.</summary>
        public float On(float d, Vector3 p)
        {
            if (d > Skin || d < -Skin || (p - center).sqrMagnitude > radius * radius) return d;
            float down = 0, up = 0;
            for (int i = 0; i < lines.Count; i++)
            {
                var l = lines[i]; float x = p.x - l.mid.x, y = p.y - l.mid.y, z = p.z - l.mid.z;
                if (x * x + y * y + z * z > l.reach2) continue;
                x = p.x - l.a.x; y = p.y - l.a.y; z = p.z - l.a.z;
                float t = Mathf.Clamp01((x * l.ba.x + y * l.ba.y + z * l.ba.z) / l.len2); x -= l.ba.x * t; y -= l.ba.y * t; z -= l.ba.z * t;
                float h = (l.depth + l.more * t) * Mathf.Exp(-(x * x + y * y + z * z) * l.sharp);
                if (h > down) down = h; else if (h < up) up = h;
            }
            return d + (down + up) * (1 - Mathf.Abs(d) / Skin);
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
        /// Turns a distance field into a mesh ("naive surface nets"). Vertices are spread out evenly, sit exactly on the surface and
        /// take their normals from it, so thin limbs stay smooth however they cross the grid.
        /// The mesh is left open where the surface leaves the box.
        /// </summary>
        public static MeshData Mesh(Func<Vector3, float> field, Vector3 min, Vector3 max, float cell)
        {
            int nx = Mathf.CeilToInt((max.x - min.x) / cell) + 1, ny = Mathf.CeilToInt((max.y - min.y) / cell) + 1, nz = Mathf.CeilToInt((max.z - min.z) / cell) + 1;
            int row = nx, layer = nx * ny;
            var d = new float[layer * nz];
            const int B = 6;
            int bx = (nx + B - 1) / B, by = (ny + B - 1) / B, bz = (nz + B - 1) / B;
            float reach = B * cell * 1.3f;
            var empty = new bool[bx * by * bz];

            Parallel.For(0, bz, k =>
            {
                for (int j = 0; j < by; j++)
                    for (int i = 0; i < bx; i++)
                    {
                        int x1 = Math.Min(nx, (i + 1) * B), y1 = Math.Min(ny, (j + 1) * B), z1 = Math.Min(nz, (k + 1) * B);
                        var c = new Vector3(min.x + (i + 0.5f) * B * cell, min.y + (j + 0.5f) * B * cell, min.z + (k + 0.5f) * B * cell);
                        float dc = field(c);
                        bool far = empty[i + bx * (j + by * k)] = Mathf.Abs(dc) > reach;
                        for (int z = k * B; z < z1; z++)
                            for (int y = j * B; y < y1; y++)
                                for (int x = i * B; x < x1; x++)
                                    d[x + nx * (y + ny * z)] = far ? dc : field(new Vector3(min.x + x * cell, min.y + y * cell, min.z + z * cell));
                    }
            });

            // One vertex per cell the surface passes through, at the average of where it crosses the cell's edges.
            var corner = new int[8];
            for (int c = 0; c < 8; c++) corner[c] = (c & 1) + row * (c >> 1 & 1) + layer * (c >> 2 & 1);
            var index = new int[d.Length];
            var points = new List<Vector3>(); var cells = new List<int>();
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                {
                    bool edge = y % B == B - 1 || z % B == B - 1;
                    int blocks = bx * (y / B + by * (z / B));
                    for (int x = 0; x < nx - 1; x++)
                    {
                        if (!edge && x % B == 0 && empty[x / B + blocks]) { x += B - 2; continue; }      // on to the block's last column
                        int at = x + row * y + layer * z, mask = 0;
                        for (int c = 0; c < 8; c++) if (d[at + corner[c]] < 0) mask |= 1 << c;
                        if (mask == 0 || mask == 255) continue;
                        float sx = 0, sy = 0, sz = 0; int n = 0;
                        for (int c = 0; c < 8; c++)
                            for (int axis = 0; axis < 3; axis++)
                            {
                                int e = c | (1 << axis);
                                if (e == c || ((mask >> c) & 1) == ((mask >> e) & 1)) continue;
                                float da = d[at + corner[c]], db = d[at + corner[e]], t = da / (da - db);
                                sx += (c & 1) + (axis == 0 ? t : 0); sy += (c >> 1 & 1) + (axis == 1 ? t : 0); sz += (c >> 2 & 1) + (axis == 2 ? t : 0);
                                n++;
                            }
                        points.Add(new Vector3(min.x + (x + sx / n) * cell, min.y + (y + sy / n) * cell, min.z + (z + sz / n) * cell));
                        cells.Add(at);
                        index[at] = points.Count;                                                     // 0 = none
                    }
                }

            // A quad around every grid edge that crosses the surface.
            var quads = new List<int>(points.Count * 4 + 64);
            int[] step = { 1, row, layer };
            foreach (int at in cells)
            {
                int x = at % row, y = at / row % ny, z = at / layer;
                if (x == 0 || y == 0 || z == 0) continue;
                float a = d[at];
                for (int axis = 0; axis < 3; axis++)
                {
                    if (a < 0 == d[at + step[axis]] < 0) continue;
                    int u = step[(axis + 1) % 3], w = step[(axis + 2) % 3];
                    int i0 = index[at], i1 = index[at - u], i2 = index[at - u - w], i3 = index[at - w];
                    if (i0 == 0 || i1 == 0 || i2 == 0 || i3 == 0) continue;
                    quads.Add(i0 - 1); quads.Add((a < 0 ? i1 : i3) - 1); quads.Add(i2 - 1); quads.Add((a < 0 ? i3 : i1) - 1);
                }
            }

            // Onto the surface...
            int count = points.Count;
            var raw = points.ToArray(); var pos = new Vector3[count]; var norm = new Vector3[count];
            float h = cell * 0.35f, most = cell * 0.6f;
            Parallel.For(0, count, i => { norm[i] = Slope(field, raw[i], h, out float dist); pos[i] = raw[i] - norm[i] * Mathf.Clamp(dist, -most, most); });

            // ...then slide along it until evenly spaced. Open edges and creases stay put.
            var around = new Vector3[count]; var near = new int[count]; var turn = new int[count]; var held = new bool[count];
            for (int q = 0; q < quads.Count; q += 4)
                for (int k = 0; k < 4; k++)
                {
                    int i = quads[q + k], next = quads[q + (k + 1 & 3)], prev = quads[q + (k + 3 & 3)];
                    near[i]++; turn[i] += next - prev;
                    if (Vector3.Dot(norm[i], norm[next]) < 0.4f) held[i] = held[next] = true;
                }
            for (int i = 0; i < count; i++) if (near[i] < 3 || turn[i] != 0) held[i] = true;
            for (int pass = 0; pass < 5; pass++)
            {
                Array.Clear(around, 0, count);
                for (int q = 0; q < quads.Count; q += 4)
                    for (int k = 0; k < 4; k++) around[quads[q + k]] += pos[quads[q + (k + 1 & 3)]];
                for (int i = 0; i < count; i++)
                {
                    if (held[i]) continue;
                    var move = around[i] / near[i] - pos[i];
                    pos[i] += (move - norm[i] * Vector3.Dot(move, norm[i])) * 0.55f;
                }
            }
            Parallel.For(0, count, i =>
            {
                var n = Slope(field, pos[i], cell * 0.12f, out float dist);
                // On a crease the two sides pull in different directions; keep the averaged position there so hems stay straight.
                if (Vector3.Dot(norm[i], n) < 0.8f) { pos[i] = raw[i]; norm[i] = (norm[i] + n).normalized; return; }
                pos[i] -= n * Mathf.Clamp(dist, -most, most); norm[i] = n;
            });

            // Fold each quad along its flatter diagonal, which is what keeps limbs from looking notched.
            var m = new MeshData { v = new List<Vector3>(pos), n = new List<Vector3>(norm), uv = new List<Vector2>(new Vector2[count]), t = new List<int>(quads.Count * 3 / 2) };
            for (int q = 0; q < quads.Count; q += 4)
            {
                int a = quads[q], b = quads[q + 1], c = quads[q + 2], e = quads[q + 3];
                float ac = Mathf.Abs(Vector3.Dot(pos[c] - pos[a], norm[c] - norm[a])), be = Mathf.Abs(Vector3.Dot(pos[e] - pos[b], norm[e] - norm[b]));
                if (ac <= be) { m.t.Add(a); m.t.Add(b); m.t.Add(c); m.t.Add(a); m.t.Add(c); m.t.Add(e); }
                else { m.t.Add(b); m.t.Add(c); m.t.Add(e); m.t.Add(b); m.t.Add(e); m.t.Add(a); }
            }
            return m;
        }

        /// <summary>The field's direction and distance at a point, from four samples.</summary>
        static Vector3 Slope(Func<Vector3, float> f, Vector3 p, float h, out float dist)
        {
            float a = f(new Vector3(p.x + h, p.y - h, p.z - h)), b = f(new Vector3(p.x - h, p.y - h, p.z + h)),
                  c = f(new Vector3(p.x - h, p.y + h, p.z - h)), e = f(new Vector3(p.x + h, p.y + h, p.z + h));
            dist = (a + b + c + e) * 0.25f;
            var g = new Vector3(a - b - c + e, -a - b + c + e, -a + b - c + e);
            float l = g.magnitude;
            return l > 1e-9f ? g / l : Vector3.up;
        }
    }
}
