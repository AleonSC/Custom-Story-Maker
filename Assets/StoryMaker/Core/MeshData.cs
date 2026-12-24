using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Geometry that hasn't been uploaded to Unity yet.</summary>
    public sealed class MeshData
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> t = new List<int>();
        public BoneWeight[] weights;

        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { Tri(a, b, c); Tri(a, c, d); }

        public MeshData Append(MeshData o, Vector3 offset)
        {
            int b = v.Count;
            foreach (var p in o.v) v.Add(p + offset);
            foreach (var i in o.t) t.Add(b + i);
            return this;
        }

        /// <summary>Axis-aligned box, from min to max corner.</summary>
        public MeshData Box(Vector3 a, Vector3 b)
        {
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++) p[i] = new Vector3((i & 1) == 0 ? a.x : b.x, (i & 2) == 0 ? a.y : b.y, (i & 4) == 0 ? a.z : b.z);
            Quad(p[0], p[2], p[3], p[1]); Quad(p[5], p[7], p[6], p[4]);   // -z, +z
            Quad(p[4], p[6], p[2], p[0]); Quad(p[1], p[3], p[7], p[5]);   // -x, +x
            Quad(p[2], p[6], p[7], p[3]); Quad(p[0], p[1], p[5], p[4]);   // +y, -y
            return this;
        }

        public float SignedVolume()
        {
            float s = 0;
            for (int i = 0; i < t.Count; i += 3) s += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            return s / 6f;
        }

        public MeshData Flip()
        {
            for (int i = 0; i < t.Count; i += 3) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
            return this;
        }

        /// <summary>Makes a closed mesh face outwards. Unity treats clockwise triangles as front faces, which gives a positive volume here.</summary>
        public MeshData Outward() => SignedVolume() < 0 ? Flip() : this;

        /// <summary>Unity calls anything shorter than 0.00001 zero, but the faces of an eye are smaller than that and need a normal too.</summary>
        static Vector3 Unit(Vector3 v) { float m = v.magnitude; return m > 0f ? v / m : v; }

        /// <summary>Welds vertices and smooths normals wherever faces meet at less than <paramref name="angle"/> degrees.</summary>
        public MeshData Smooth(float angle)
        {
            float cos = Mathf.Cos(angle * MathX.Deg);
            int triCount = t.Count / 3;
            var faceN = new Vector3[triCount];
            var faces = new Dictionary<(int, int, int), List<int>>();
            (int, int, int) Key(Vector3 p) => ((int)Math.Round(p.x * 10000), (int)Math.Round(p.y * 10000), (int)Math.Round(p.z * 10000));
            for (int f = 0; f < triCount; f++)
            {
                Vector3 a = v[t[f * 3]], b = v[t[f * 3 + 1]], c = v[t[f * 3 + 2]];
                faceN[f] = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(v[t[f * 3 + k]]);
                    if (!faces.TryGetValue(key, out var list)) faces[key] = list = new List<int>();
                    list.Add(f);
                }
            }
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nt = new List<int>(t.Count);
            var seen = new Dictionary<(int, int, int, int, int, int), int>();
            for (int f = 0; f < triCount; f++)
            {
                if (faceN[f].sqrMagnitude < 1e-16f) continue;
                var fn = Unit(faceN[f]);
                for (int k = 0; k < 3; k++)
                {
                    var p = v[t[f * 3 + k]];
                    var key = Key(p);
                    var sum = Vector3.zero;
                    foreach (var g in faces[key]) if (Vector3.Dot(Unit(faceN[g]), fn) >= cos) sum += faceN[g];
                    sum = Unit(sum);
                    var nk = (key.Item1, key.Item2, key.Item3, (int)Math.Round(sum.x * 200), (int)Math.Round(sum.y * 200), (int)Math.Round(sum.z * 200));
                    if (!seen.TryGetValue(nk, out var idx)) { idx = nv.Count; seen[nk] = idx; nv.Add(p); nn.Add(sum); }
                    nt.Add(idx);
                }
            }
            v = nv; n = nn; t = nt;
            uv = new List<Vector2>(new Vector2[v.Count]);
            return this;
        }

        /// <summary>Copy with world-scale box-projected UVs, so textures keep their size however the shape is stretched.</summary>
        /// <param name="bareTop">Flat tops get one plain spot of the texture: the roof of a building has no windows in it.</param>
        public MeshData BoxMapped(Vector3 scale, float tiling, bool bareTop = false)
        {
            var o = new MeshData();
            var map = new Dictionary<(int, int), int>();
            float inv = 1f / Mathf.Max(0.01f, tiling);
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 a = Mul(v[t[i]], scale), b = Mul(v[t[i + 1]], scale), c = Mul(v[t[i + 2]], scale);
                var fn = Vector3.Cross(b - a, c - a);
                float x = Mathf.Abs(fn.x), y = Mathf.Abs(fn.y), z = Mathf.Abs(fn.z);
                int axis = y >= x && y >= z ? 1 : x >= z ? 0 : 2;
                for (int k = 0; k < 3; k++)
                {
                    var key = (t[i + k], axis);
                    if (!map.TryGetValue(key, out var idx))
                    {
                        idx = o.v.Count; map[key] = idx;
                        var p = Mul(v[t[i + k]], scale);
                        o.v.Add(v[t[i + k]]); o.n.Add(n[t[i + k]]);
                        o.uv.Add(bareTop && axis == 1 ? Vector2.zero : (axis == 0 ? new Vector2(p.z, p.y) : axis == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y)) * inv);
                    }
                    o.t.Add(idx);
                }
            }
            return o;
        }

        /// <summary>Copy with the texture laid over its broad sides once, from edge to edge, with its corner in their middle. The narrow sides get the texture's middle.</summary>
        public MeshData OnceMapped(Vector3 scale)
        {
            var o = BoxMapped(Vector3.one, 1f); var area = new Vector3(scale.y * scale.z, scale.x * scale.z, scale.x * scale.y); float most = Mathf.Max(area.x, Mathf.Max(area.y, area.z)) * 0.5f;
            for (int i = 0; i < o.t.Count; i += 3)
            {
                var f = Vector3.Cross(o.v[o.t[i + 1]] - o.v[o.t[i]], o.v[o.t[i + 2]] - o.v[o.t[i]]); float x = Mathf.Abs(f.x), y = Mathf.Abs(f.y), z = Mathf.Abs(f.z);
                if ((y >= x && y >= z ? area.y : x >= z ? area.x : area.z) < most) for (int k = 0; k < 3; k++) o.uv[o.t[i + k]] = new Vector2(0.5f, 0.5f);
            }
            return o;
        }

        /// <summary>
        /// Trims away everything where <paramref name="cut"/> is positive, leaving a crisp edge, then folds a hem inwards along it
        /// so thin cloth looks like it has thickness.
        /// </summary>
        public MeshData Clip(Func<Vector3, float> cut, float hem)
        {
            var c = new float[v.Count];
            System.Threading.Tasks.Parallel.For(0, c.Length, i => c[i] = cut(v[i]));
            // Vertices that almost touch the cut move onto it, so the edge isn't made of slivers.
            for (int i = 0; i < t.Count; i++)
            {
                int a = t[i], b = t[i % 3 == 2 ? i - 2 : i + 1];
                if (c[a] == 0 || c[b] == 0 || c[a] < 0 == c[b] < 0) continue;
                float x = c[a] / (c[a] - c[b]);
                if (x < 0.2f) { v[a] = Vector3.LerpUnclamped(v[a], v[b], x); c[a] = 0; } else if (x > 0.8f) { v[b] = Vector3.LerpUnclamped(v[a], v[b], x); c[b] = 0; }
            }
            var o = new MeshData();
            var kept = new int[v.Count];
            for (int i = 0; i < kept.Length; i++) kept[i] = -1;
            var split = new Dictionary<long, int>();
            int Keep(int i)
            {
                if (kept[i] < 0) { kept[i] = o.v.Count; o.v.Add(v[i]); o.n.Add(n[i]); }
                return kept[i];
            }
            int Split(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (c[a] == 0) key = -1 - a; else if (c[b] == 0) key = -1 - b;       // already on the cut: one vertex for all its edges
                if (split.TryGetValue(key, out var idx)) return idx;
                if (key < 0) { int on = (int)(-1 - key); idx = split[key] = o.v.Count; o.v.Add(v[on]); o.n.Add(n[on]); return idx; }
                Vector3 pa = v[a], pb = v[b];
                float ta = 0, tb = 1, ca = c[a], cb = c[b], t = ca / (ca - cb);
                for (int k = 0; k < 4; k++)
                {
                    float x = cut(Vector3.LerpUnclamped(pa, pb, t));
                    if (x < 0 == ca < 0) { ta = t; ca = x; } else { tb = t; cb = x; }
                    t = Mathf.Abs(ca - cb) < 1e-9f ? ta : ta + (tb - ta) * ca / (ca - cb);
                }
                idx = split[key] = o.v.Count;
                o.v.Add(Vector3.LerpUnclamped(pa, pb, t)); o.n.Add(Vector3.LerpUnclamped(n[a], n[b], t).normalized);
                return idx;
            }
            var edges = new List<(int, int)>();
            for (int i = 0; i < t.Count; i += 3)
            {
                int inside = 0;
                for (int k = 0; k < 3; k++) if (c[t[i + k]] < 0) inside++;
                if (inside == 0) continue;
                if (inside == 3) { for (int k = 0; k < 3; k++) o.t.Add(Keep(t[i + k])); continue; }
                int first = 0;
                while ((c[t[i + first]] < 0) != (inside == 1)) first++;          // the odd one out
                int a = t[i + first], b = t[i + (first + 1) % 3], d = t[i + (first + 2) % 3];
                int ab = Split(a, b), ad = Split(a, d);
                if (inside == 1) { o.t.Add(Keep(a)); o.t.Add(ab); o.t.Add(ad); edges.Add((ab, ad)); }
                else
                {
                    int kb = Keep(b), kd = Keep(d);
                    o.t.Add(ab); o.t.Add(kb); o.t.Add(kd);
                    if (ab != ad) { o.t.Add(ab); o.t.Add(kd); o.t.Add(ad); edges.Add((ad, ab)); }
                }
            }
            if (hem > 0)
            {
                // Each edge a->b has the kept surface on its left; the hem folds down behind it, shaded as one smooth band.
                var facing = new Dictionary<int, Vector3>();
                foreach (var (a, b) in edges)
                {
                    var f = Vector3.Cross(o.v[b] - o.v[a] + o.n[a] * hem, o.n[a] * hem);
                    facing[a] = (facing.TryGetValue(a, out var x) ? x : Vector3.zero) + f; facing[b] = (facing.TryGetValue(b, out x) ? x : Vector3.zero) + f;
                }
                var strip = new Dictionary<int, int>();
                int Fold(int a)
                {
                    if (strip.TryGetValue(a, out var i)) return i;
                    strip[a] = i = o.v.Count;
                    var f = facing[a].sqrMagnitude > 1e-18f ? facing[a].normalized : o.n[a];
                    o.v.Add(o.v[a]); o.n.Add((f + o.n[a]).normalized);
                    o.v.Add(o.v[a] - o.n[a] * hem); o.n.Add(f);
                    return i;
                }
                foreach (var (a, b) in edges)
                {
                    int i = Fold(a), j = Fold(b);
                    o.t.Add(i); o.t.Add(i + 1); o.t.Add(j); o.t.Add(j); o.t.Add(i + 1); o.t.Add(j + 1);
                }
            }
            v = o.v; n = o.n; t = o.t;
            uv = new List<Vector2>(new Vector2[v.Count]);
            return this;
        }

        /// <summary>Adds an inward-facing copy of the surface below a height, for skirts and coats seen from underneath.</summary>
        public MeshData Lining(float belowY, float depth)
        {
            int count = v.Count, tris = t.Count;
            for (int i = 0; i < count; i++) { v.Add(v[i] - n[i] * depth); n.Add(-n[i]); uv.Add(Vector2.zero); }
            for (int i = 0; i < tris; i += 3)
                if (v[t[i]].y < belowY && v[t[i + 1]].y < belowY && v[t[i + 2]].y < belowY) { t.Add(t[i] + count); t.Add(t[i + 2] + count); t.Add(t[i + 1] + count); }
            return this;
        }

        static Vector3 Mul(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
    }
}
