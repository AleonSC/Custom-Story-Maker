using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    public enum Bone { Hips, Spine, Chest, Neck, Head, UpperArmL, ForearmL, HandL, UpperArmR, ForearmR, HandR, ThighL, CalfL, FootL, ThighR, CalfR, FootR }

    public static class Skeleton
    {
        public const int Count = 17;
        public static readonly int[] Parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };
        /// <summary>Names shown to authors when attaching parts.</summary>
        public static readonly (string label, Bone bone)[] Labels =
        {
            ("Head", Bone.Head), ("Neck", Bone.Neck), ("Chest", Bone.Chest), ("Waist", Bone.Spine), ("Hips", Bone.Hips),
            ("Left upper arm", Bone.UpperArmL), ("Left forearm", Bone.ForearmL), ("Left hand", Bone.HandL),
            ("Right upper arm", Bone.UpperArmR), ("Right forearm", Bone.ForearmR), ("Right hand", Bone.HandR),
            ("Left thigh", Bone.ThighL), ("Left shin", Bone.CalfL), ("Left foot", Bone.FootL),
            ("Right thigh", Bone.ThighR), ("Right shin", Bone.CalfR), ("Right foot", Bone.FootR),
        };
        public static Bone FromLabel(string label)
        {
            foreach (var l in Labels) if (l.label == label) return l.bone;
            return Bone.Head;
        }
        public static Bone Mirror(Bone b)
        {
            int i = (int)b;
            if (i >= 5 && i <= 7 || i >= 11 && i <= 13) return (Bone)(i + 3);
            if (i >= 8 && i <= 10 || i >= 14 && i <= 16) return (Bone)(i - 3);
            return b;
        }
    }

    /// <summary>A skinned piece of the character. <see cref="slot"/> is the colour it uses.</summary>
    public sealed class SkinPart { public string name, slot; public MeshData mesh; public float smooth = 0.3f, metallic; }

    /// <summary>Where the moving face pieces go, in head-bone space before <see cref="scale"/>.</summary>
    public sealed class FaceModel
    {
        public float scale, eyeR, eyeTilt, lash;
        public Vector3 eye;                          // right eye; the left is mirrored
        public MeshData brow;                        // right brow, relative to browPos
        public Vector3 browPos;
        public float browAngle;
        public float mouthW, lip, mouthY;
        public float[] surface; public float surfX, surfY0, surfY1;
        public const int SurfNx = 13, SurfNy = 9;

        public float Z(float x, float y)
        {
            float u = Mathf.Clamp01(Mathf.Abs(x) / surfX) * (SurfNx - 1), v = Mathf.Clamp01((y - surfY0) / (surfY1 - surfY0)) * (SurfNy - 1);
            int i = Mathf.Min((int)u, SurfNx - 2), j = Mathf.Min((int)v, SurfNy - 2);
            float fu = u - i, fv = v - j;
            float A(int a, int b) => surface[a + SurfNx * b];
            return MathX.Lerp(MathX.Lerp(A(i, j), A(i + 1, j), fu), MathX.Lerp(A(i, j + 1), A(i + 1, j + 1), fu), fv);
        }
    }

    public sealed class CharacterModel
    {
        public float scale = 1f;
        public float height;                         // standing height in metres, after scale
        public float hipHeight;                      // before scale
        public Vector3[] bindPos = new Vector3[Skeleton.Count];
        public Quaternion[] bindRot = new Quaternion[Skeleton.Count];
        public List<SkinPart> parts = new List<SkinPart>();
        public FaceModel face;
    }

    /// <summary>
    /// Sculpts a character from its sliders. Skin, hair and clothes are all distance fields that share the same body,
    /// so clothes always fit whatever shape the body is.
    /// </summary>
    public sealed partial class CharacterBuilder
    {
        readonly CharacterDef def;
        readonly float detail;
        readonly bool female;
        readonly CharacterModel model = new CharacterModel();

        // Landmarks
        float hipY, hipsY, spineY, chestY, neckY, headY, headScale;
        float shoulderX, hipX, elbow, wrist;
        Vector3 shoulderR, armDir;
        const float AnkleY = 0.08f;
        float kneeY;
        Vector3 skullC, skullR;
        readonly Quaternion armRot = MathX.Euler(0, 0, 45), armInv = MathX.Euler(0, 0, -45);

        // Bone segments used for skinning
        readonly Vector3[] segA = new Vector3[Skeleton.Count], segB = new Vector3[Skeleton.Count];
        readonly float[] segR = new float[Skeleton.Count];

        CharacterBuilder(CharacterDef d, float detail) { def = d; this.detail = detail; female = d.body == "Female"; }

        /// <param name="detail">1 = full quality, 2 = half resolution.</param>
        public static CharacterModel Build(CharacterDef d, float detail = 1f)
        {
            var b = new CharacterBuilder(d, detail);
            b.Sculpt();
            System.Threading.Tasks.Parallel.Invoke(b.Body, b.HeadSkin, b.Hands, b.Face, b.TopHalf, b.BottomHalf, b.Undershirt, b.Footwear, b.Hair, b.Hat, b.Glasses);
            b.model.parts.Sort((x, y) => Array.IndexOf(Order, x.name) - Array.IndexOf(Order, y.name));
            return b.model;
        }

        static readonly string[] Order = { "Body", "Head", "Hands", "Bottoms", "Undershirt", "Top", "Shoes", "Hair", "Beard", "Hat", "Glasses" };

        float S(string k) => CharacterCatalog.Slider(def, k);
        float M(string k, float amount) => 1f + S(k) * amount;
        string Style(string k) => CharacterCatalog.Style(def, k);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector3 Mir(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        // ---- Body ----

        float NeckCut => headY - 0.04f;                 // where the body's mesh hands over to the head's finer one

        void Body()
        {
            float g = 0.0105f * detail, reach = Reach();
            var cover = Coverage(); bool barefoot = Style("shoes") == "Barefoot";
            // Everything but the hands, and minus anything well inside clothing.
            var body = Sdf.Mesh(p => Mathf.Abs(p.x) > shoulderX + 0.15f ? Mathf.Max(SkinF(p), Vector3.Dot(R(p) - shoulderR, armDir) - wrist - 0.004f) : SkinF(p), V(-reach, barefoot ? AnkleY + 0.03f : -0.03f, -0.24f), V(reach, NeckCut + 0.014f, 0.3f), g);
            if (barefoot) Join(body, Mirrored(Sdf.Mesh(SkinF, V(hipX - 0.09f, -0.02f, -0.12f), V(hipX + 0.1f, AnkleY + 0.045f, 0.26f), 0.0052f * detail)));
            Cull(body, p => cover(p) < -0.004f);
            AddPart("Body", "skin", body, 0.35f);
        }

        void HeadSkin()
        {
            // The face has a finer mesh than the back of the head, and the ears finer still. The pieces lie on the same surface, so no seam shows.
            const float line = 0.030f; float h = headScale;
            Vector3 At(float x, float y, float z) => V(x * h, headY + y * h, z * h);
            var m = Sdf.Mesh(SkinF, V(-0.15f * h, NeckCut - 0.012f, -0.15f * h), At(0.15f, 0.27f, line + 0.004f), 0.0085f * detail);
            Join(m, Sdf.Mesh(SkinF, V(-0.10f * h, NeckCut - 0.012f, (line - 0.003f) * h), At(0.10f, 0.27f, 0.16f), 0.0038f * detail));
            Finer(m, At(eyeX - 0.031f, eyeY - 0.033f, 0.028f), At(eyeX + 0.034f, eyeY + 0.033f, 0.105f), 0.0023f * detail, 0.0042f * detail);
            SoftenEyes(m);
            var e = Sdf.Mesh(q => ear.Eval(q), V(0.045f, 0.03f, -0.07f), V(0.17f, 0.22f, 0.03f), 0.0026f * detail);
            for (int i = 0; i < e.v.Count; i++) e.v[i] = At(e.v[i].x, e.v[i].y, e.v[i].z);
            Join(m, Mirrored(e));
            AddPart("Head", "skin", m, 0.35f);
        }

        /// <summary>Swaps a box of the mesh, and its mirror image, for the same surface with smaller cells.</summary>
        void Finer(MeshData m, Vector3 lo, Vector3 hi, float cell, float seam)
        {
            bool In(Vector3 v) { float x = Mathf.Abs(v.x); return x > lo.x + seam && x < hi.x - seam && v.y > lo.y + seam && v.y < hi.y - seam && v.z > lo.z + seam && v.z < hi.z - seam; }
            Cull(m, In);
            Join(m, Mirrored(Sdf.Mesh(SkinF, lo, hi, cell)));
        }

        /// <summary>Lights the lids as one round surface with the skin about them, fading softly into the face, so no edge or wrinkle shows.</summary>
        void SoftenEyes(MeshData m)
        {
            int n = m.v.Count; var share = new float[n]; var near = new Vector3[n]; bool any = false;
            for (int i = 0; i < n; i++)
            {
                float side = m.v[i].x < 0 ? -1 : 1; var q = V(m.v[i].x * side, m.v[i].y - headY, m.v[i].z) / headScale - eyeC; float far = q.magnitude / eyeR;
                if (far > 1.62f || q.z < -0.3f * eyeR) continue;
                q.x *= side; float k = MathX.Smooth(1.24f, 1.13f, far) * MathX.Smooth(-0.1f, 0.25f, q.z / (far * eyeR)); m.n[i] = Vector3.Lerp(m.n[i], q.normalized, k).normalized; share[i] = MathX.Smooth(1.62f, 1.45f, far) * (1 - k); any = true;
            }
            for (int pass = 0; any && pass < 40; pass++)
            {
                System.Array.Clear(near, 0, n);
                for (int t = 0; t < m.t.Count; t += 3)
                {
                    int a = m.t[t], b = m.t[t + 1], c = m.t[t + 2]; if (share[a] + share[b] + share[c] <= 0) continue;
                    var all = m.n[a] + m.n[b] + m.n[c]; near[a] += all; near[b] += all; near[c] += all;
                }
                for (int i = 0; i < n; i++) if (share[i] > 0) m.n[i] = Vector3.Lerp(m.n[i], near[i].normalized, share[i]).normalized;
            }
        }

        static void Join(MeshData m, MeshData o)
        {
            int n = m.v.Count;
            m.v.AddRange(o.v); m.n.AddRange(o.n); m.uv.AddRange(o.uv);
            foreach (int i in o.t) m.t.Add(i + n);
        }

        void Hands() => AddPart("Hands", "skin", Mirrored(HandMesh(hand)), 0.35f);

        MeshData HandMesh(BlobGroup shape)
        {
            // Meshed in arm space so the grid lines up with the fingers.
            Vector3 origin = shoulderR + armDir * wrist;
            var h = Sdf.Mesh(q => Sdf.Union(arm.Eval(origin + armRot * q), shape.Eval(origin + armRot * q), 0.008f), V(-0.10f, -0.25f, -0.08f), V(0.05f, 0.016f, 0.095f), 0.0050f * detail);
            for (int i = 0; i < h.v.Count; i++) { h.v[i] = origin + armRot * h.v[i]; h.n[i] = armRot * h.n[i]; }
            return h;
        }

        /// <summary>Where something held sits in the right hand bone's space, before the character's own scale.</summary>
        public static Vector3 Palm(CharacterDef d) { var b = new CharacterBuilder(d, 1f); return V(-0.026f, -0.066f, 0.002f) * b.HandSize; }
        /// <summary>Where a cigarette's filter sits between the first two fingers of the right hand, in the hand bone's space.</summary>
        public static Vector3 Fingers(CharacterDef d) { var b = new CharacterBuilder(d, 1f); return V(-0.0150f, -0.143f, 0.0215f) * b.HandSize; }
        float HandSize => M("handSize", 0.3f) * (female ? 0.92f : 1.02f);

        /// <summary>A replacement for the "Hands" part with one or both hands closed around something.</summary>
        public static SkinPart Grip(CharacterDef d, bool right, bool left, float detail = 1f) => Swapped(d, detail, b => (right ? b.Fist() : null, left ? b.Fist() : null));
        /// <summary>The same with a cigarette between the first two fingers of the right hand and the others curled up. The left hand is cupped.</summary>
        public static SkinPart Smoker(CharacterDef d, float detail = 1f) => Swapped(d, detail, b => (b.Pinch(), b.Cup()));

        /// <param name="shapes">Both hands, each shaped like a right one. Null leaves it open.</param>
        static SkinPart Swapped(CharacterDef d, float detail, Func<CharacterBuilder, (BlobGroup right, BlobGroup left)> shapes)
        {
            var b = new CharacterBuilder(d, detail);
            b.Sculpt();
            var (right, left) = shapes(b);
            var m = new MeshData();
            void Add(MeshData h, bool mirror)
            {
                int n = m.v.Count;
                for (int i = 0; i < h.v.Count; i++) { m.v.Add(mirror ? Mir(h.v[i]) : h.v[i]); m.n.Add(mirror ? Mir(h.n[i]) : h.n[i]); m.uv.Add(h.uv[i]); }
                for (int i = 0; i < h.t.Count; i += 3) { m.t.Add(h.t[i] + n); m.t.Add(h.t[mirror ? i + 2 : i + 1] + n); m.t.Add(h.t[mirror ? i + 1 : i + 2] + n); }
            }
            Add(b.HandMesh(right ?? b.hand), false); Add(b.HandMesh(left ?? b.hand), true);
            b.AddPart("Hands", "skin", m, 0.35f);
            return b.model.parts[0];
        }

        /// <summary>The hand with its fingers curled around a handle that runs along the hand's own Z.</summary>
        BlobGroup Fist()
        {
            float hs = HandSize, ar = segR[(int)Bone.UpperArmR] / 1.06f;
            var g = new BlobGroup(0.009f);
            Vector3 At(float x, float y, float z) => shoulderR + armRot * V(x * hs, -wrist + y * hs, z * hs);
            Palmed(g, At, hs, ar);
            for (int i = 0; i < 4; i++)
            {
                // Knuckle, along the front, back towards the palm, and the tip tucked in.
                float z = FingerZ[i] * 0.97f, r = 0.0098f * hs * FingerR[i] / 0.0092f, k = KnuckleY[i] + 0.004f;
                Vector3 a = At(0.002f, k, z), b = At(-0.030f, k - 0.016f, z), c = At(-0.056f, k + 0.006f, z), d = At(-0.045f, -0.055f, z);
                g.Add(Blob.Cone(a, b, r * 1.04f, r), 0.005f); g.Add(Blob.Cone(b, c, r, r * 0.96f), 0.005f); g.Add(Blob.Cone(c, d, r * 0.96f, r * 0.85f), 0.005f);
                g.Add(Blob.Ball(At(0.0045f, k, z), r * 0.95f), 0.010f);
            }
            // The thumb closes over the fingers from the other side.
            g.Add(Blob.Cone(At(-0.006f, -0.026f, 0.026f), At(-0.032f, -0.046f, 0.048f), 0.0140f * hs, 0.0114f * hs), 0.014f);
            g.Add(Blob.Cone(At(-0.032f, -0.046f, 0.048f), At(-0.058f, -0.070f, 0.040f), 0.0112f * hs, 0.0092f * hs), 0.006f);
            g.Close();
            return g;
        }

        BlobGroup Cup() { var g = new BlobGroup(0.009f); HandShape(g, HandSize, segR[(int)Bone.UpperArmR] / 1.06f, 2.6f); g.Close(); return g; }

        /// <summary>The first two fingers nearly straight with a gap between them, the others curled into the palm.</summary>
        BlobGroup Pinch()
        {
            float hs = HandSize, ar = segR[(int)Bone.UpperArmR] / 1.06f;
            var g = new BlobGroup(0.009f);
            Vector3 At(float x, float y, float z) => shoulderR + armRot * V(x * hs, -wrist + y * hs, z * hs);
            Palmed(g, At, hs, ar);
            for (int i = 0; i < 4; i++)
            {
                float z = FingerZ[i], r = FingerR[i] * hs, l = FingerL[i], k = KnuckleY[i];
                g.Add(Blob.Ball(At(0.0030f, k - 0.001f, z), r * 0.92f), 0.007f);
                if (i < 2)
                {
                    // Bent a little, and apart at the middle joint, where the cigarette is.
                    float a = 0, side = i == 0 ? 0.055f : -0.03f; Vector3 p = V(-0.002f, k, z);
                    for (int j = 0; j < 3; j++)
                    {
                        a += j == 0 ? 4 + 3 * i : 9 + 3 * i; float len = l * (j == 0 ? 0.46f : j == 1 ? 0.30f : 0.24f);
                        var q = p + V(-Mathf.Sin(a * MathX.Deg) * len, -Mathf.Cos(a * MathX.Deg) * len, side * len);
                        g.Add(Blob.Cone(At(p.x, p.y, p.z), At(q.x, q.y, q.z), r * (1 - 0.07f * j), r * (0.93f - 0.075f * j)), 0.002f); p = q;
                    }
                    continue;
                }
                float c = i == 2 ? 0.75f : 1;                                                    // the ring finger is half open
                Vector3 b0 = At(0.001f, k, z), b1 = At(-0.026f * c - 0.004f, k - 0.021f / c, z), b2 = At(-0.050f * c, k - 0.004f - 0.016f * (1 - c) * 4, z), b3 = At(-0.047f * c, k + 0.020f - 0.05f * (1 - c), z);
                g.Add(Blob.Cone(b0, b1, r * 1.02f, r), 0.004f); g.Add(Blob.Cone(b1, b2, r, r * 0.95f), 0.004f); g.Add(Blob.Cone(b2, b3, r * 0.95f, r * 0.84f), 0.004f);
            }
            // The thumb rests against the side of the curled fingers.
            g.Add(Blob.Cone(At(-0.006f, -0.026f, 0.026f), At(-0.026f, -0.054f, 0.042f), 0.0143f * hs, 0.0112f * hs), 0.015f);
            g.Add(Blob.Cone(At(-0.026f, -0.054f, 0.042f), At(-0.042f, -0.078f, 0.036f), 0.0110f * hs, 0.0096f * hs), 0.004f);
            g.Add(Blob.Cone(At(-0.042f, -0.078f, 0.036f), At(-0.052f, -0.094f, 0.024f), 0.0096f * hs, 0.0080f * hs), 0.003f);
            g.Close();
            return g;
        }

        float Reach() => shoulderX + (wrist + 0.02f) * 0.7072f + 0.06f;

        // ---- Clothes ----
        // Each garment is the body's own surface pushed outwards, then trimmed to shape with a cut function (positive = trimmed off).

        const float Hem = 0.02f;
        bool HasTop => Style("top") != "None";
        bool HasBottom => CharacterCatalog.Wears(def, "bottom");
        float Loose => 0.006f * Mathf.Max(-0.5f, S("fit"));

        sealed class Garment
        {
            public Func<Vector3, float> field, cut, legs;
            public float minY, maxY;
            public bool skirt;
            public float Covers(Vector3 p) => Mathf.Max(field(p), cut(p));
        }

        /// <summary>Everything clothes cover, for hiding skin underneath.</summary>
        Func<Vector3, float> Coverage()
        {
            var worn = new List<Garment>();
            if (HasTop) worn.Add(Top(Style("top")));
            if (HasBottom) worn.Add(Bottom(Style("bottom")));
            if (Style("shoes") != "Barefoot") worn.Add(Shoes(Style("shoes")));
            return p => { float d = 1; foreach (var g in worn) d = Mathf.Min(d, g.Covers(p)); return d; };
        }

        void TopHalf() { if (HasTop) Wear("Top", "top", Top(Style("top")), Reach()); }
        void BottomHalf() { if (HasBottom) Wear("Bottoms", "bottom", Bottom(Style("bottom")), 0.42f); }
        void Undershirt() { if (CharacterCatalog.Wears(def, "trim")) Wear("Undershirt", "trim", Top("Inner"), 0.3f); }

        void Footwear()
        {
            if (Style("shoes") == "Barefoot") return;
            var s = Shoes(Style("shoes"));
            var m = Sdf.Mesh(s.field, V(hipX - 0.09f, -0.02f, -0.12f), V(hipX + 0.1f, s.maxY + 0.03f, 0.27f), 0.0088f * detail).Clip(s.cut, Hem);
            AddPart("Shoes", "shoes", Mirrored(m), 0.4f);
        }

        void Wear(string name, string slot, Garment w, float reach)
        {
            var m = Sdf.Mesh(w.field, V(-reach, w.minY - 0.04f, -0.4f), V(reach, w.maxY + 0.04f, 0.42f), 0.0122f * detail).Clip(w.cut, w.skirt ? 0.01f : Hem);
            if (w.skirt) m.Lining(hipY - 0.02f, 0.01f);
            AddPart(name, slot, m, 0.12f, w.skirt);
        }

        /// <summary>How much of the arm a top covers, 0-1.</summary>
        public static float Sleeve(CharacterDef d, string style)
        {
            float s = 0.42f, more = CharacterCatalog.Slider(d, "sleeves");
            switch (style)
            {
                case "None": case "Inner": return 0;
                case "Tank top": s = 0; break;
                case "Dress": s = 0.24f; break;
                case "Long sleeve": s = 0.97f; break;
                case "Hoodie": case "Jacket": s = 0.98f; break;
                case "Coat": s = 0.99f; break;
                case "Robe": s = 1f; break;
            }
            return s <= 0 ? (more > 0.15f ? more : 0) : Mathf.Clamp(s + 0.5f * more, 0.18f, 1.01f);
        }

        Garment Top(string style)
        {
            // thickness, sleeve (fraction of arm), hem height, how softly cloth hangs between arm and body
            float th = 0.009f, sleeve = Sleeve(def, style), hem = hipY + 0.03f, drape = 0.044f, collar = 0, open = 0, skirtTo = 0, flare = 0;
            switch (style)
            {
                case "Tank top": th = 0.007f; collar = 0.034f; break;
                case "Hoodie": th = 0.02f; hem = hipY - 0.02f; drape = 0.055f; collar = -0.010f; break;
                case "Jacket": th = 0.02f; hem = hipY - 0.01f; open = 0.018f; break;
                case "Coat": th = 0.022f; open = 0.016f; skirtTo = kneeY + 0.05f; flare = 0.06f; break;
                case "Dress": skirtTo = kneeY + 0.02f; flare = 0.12f; collar = 0.022f; break;
                case "Robe": th = 0.02f; skirtTo = AnkleY + 0.03f; flare = 0.12f; break;
                case "Inner": th = 0.006f; break;
            }
            if (style != "Inner")
            {
                if (skirtTo > 0) skirtTo = Mathf.Clamp(skirtTo - 0.3f * S("hem"), 0.04f, hipY - 0.12f); else hem -= 0.12f * S("hem");
                th += Loose + 0.003f;
            }
            float sleeveAt = sleeve * wrist, sleeveTh = th * (sleeve > 0.6f ? 0.75f : 0.95f), neckTop = neckY + 0.070f, vDepth = chestY + 0.02f;
            // Cloth stops just short of the neck. At the front a ball takes out a little more, or a lot for a low neck.
            float neckGap = segR[(int)Bone.Neck] + th + (style == "Hoodie" ? -0.004f : 0.011f) + 0.35f * Mathf.Max(0, collar), ballR = (female ? 0.060f : 0.068f) + 0.6f * collar + (style == "Inner" ? 0.008f : 0);
            Vector3 low = V(0, neckY - (style == "Hoodie" ? -0.022f : 0.045f), -0.030f), up = V(0, headY + 0.05f, -0.010f) - low, ball = V(0, neckY - 0.002f - 0.5f * collar, 0.010f + 0.4f * collar);
            float Neckline(Vector3 p) { var q = p - low; float t = Mathf.Clamp01(Vector3.Dot(q, up) / up.sqrMagnitude); return Sdf.Both(neckGap + 0.045f * t - (q - up * t).magnitude, ballR - (p - ball).magnitude, 0.022f); }
            var flared = skirtTo > 0 ? SkirtField(spineY + 0.05f, skirtTo - 0.03f, flare, th) : null;
            Func<Vector3, float> skirt = null; if (flared != null) skirt = p => flared(p) + 12f * Sq(Mathf.Max(0, p.y - spineY + 0.01f));    // sinks under the bodice above the waist
            float hemF = skirtTo > 0 ? skirtTo : hem;
            bool legsUnder = hem < hipY; float soft = 1 + 0.5f * S("fit");
            bool hood = style == "Hoodie", inner = style == "Inner";
            // Tops hang over whatever is worn below them, however wide the hips and thighs get.
            bool over = skirt == null && !inner && HasBottom, overLegs = over && !Style("bottom").Contains("kirt");
            var below = over ? Bottom(Style("bottom")) : null;
            return new Garment
            {
                minY = hemF, maxY = neckTop + 0.02f, skirt = skirt != null,
                field = p =>
                {
                    float d = trunk.Eval(p) - th;
                    if (female && !inner) d = Sdf.Union(d, hang.Eval(p) - th * 0.6f, 0.035f);
                    if (p.y > chestY + 0.08f) { if (!inner) { d = Sdf.Union(d, bridge.Eval(p) - th * 0.5f, 0.014f); d += 0.45f * th * MathX.Smooth(0.11f, 0.05f, Mathf.Abs(p.x)) * MathX.Smooth(neckY - 0.09f, neckY - 0.02f, p.y); } float rim = Neckline(p) / 0.007f; d -= 0.0022f * Mathf.Exp(-rim * rim); }     // with a band round the neck
                    if (overLegs) d = Sdf.Union(d, below.legs(R(p)) - 0.005f, 0.045f); else if (over) d = Sdf.Union(d, below.field(p) - 0.004f, 0.012f);
                    if (legsUnder) d = Sdf.Union(d, leg.Eval(R(p)) - th, 0.05f);
                    if (!inner) d -= TorsoFolds(p) * soft;
                    if (sleeve > 0) { var r = R(p); d = Sdf.Union(d, arm.Eval(r) - sleeveTh - (sleeve > 0.6f ? SleeveFolds(r, sleeveAt) * soft : 0), drape); }
                    if (skirt != null) d = Sdf.Union(d, skirt(p), 0.03f);
                    if (hood)
                    {
                        var q = p - V(0, neckY + 0.008f, -0.02f);              // folded hood resting on the shoulders
                        float ring = Mathf.Sqrt(Sq(Mathf.Sqrt(q.x * q.x * 0.75f + q.z * q.z) - 0.078f) + Sq(q.y - 0.02f + q.z * 0.35f)) - (0.019f + 0.02f * Mathf.Clamp01(-q.z * 10));
                        d = Sdf.Union(d, ring, 0.018f);
                    }
                    return d;
                },
                cut = p =>
                {
                    var r = R(p);
                    float c = Mathf.Max(hemF - p.y, Mathf.Max(p.y - neckTop, Neckline(p)));
                    if (sleeve > 0) { if (arm.Eval(r) < trunk.Eval(p)) c = Mathf.Max(c, Vector3.Dot(r - shoulderR, armDir) - sleeveAt); }
                    else c = Mathf.Max(c, 0.064f - (r - shoulderR - V(0.026f, 0.004f, 0)).magnitude);
                    if (inner) c = Mathf.Max(c, Mathf.Abs(p.x) - 0.1f);          // only its front ever shows; the rest would poke out at the armpits
                    if (open > 0 && p.z > 0) c = Sdf.Both(c, open + 0.045f * MathX.Smooth(vDepth, neckY, p.y) - Mathf.Abs(p.x), 0.02f);      // open front with a V at the neck
                    return c;
                }
            };
        }

        static float Sq(float x) => x * x;

        // ---- Folds in cloth, where a body bends and where cloth gathers. All push outwards, so skin never pokes through. ----

        static float Fold(float along, float wave, float deep) { float s = Mathf.Sin(along * wave); return deep * (0.55f + 0.45f * s) * (0.75f + 0.25f * s); }
        static float Near(float x, float at, float wide) { x = (x - at) / wide; return x > 2.5f || x < -2.5f ? 0 : Mathf.Exp(-x * x); }

        float TorsoFolds(Vector3 p)
        {
            float gather = Near(p.y, spineY - 0.03f, 0.075f);
            if (gather <= 0) return 0;
            return Fold(p.y + 0.35f * Mathf.Abs(p.x) + 0.10f * MathX.Noise(p.x * 9 + 3, p.y * 7 + 1, p.z * 9 + 6), 92, 0.0050f) * gather * (0.45f + 1.1f * MathX.Noise(p.x * 13 + 5, p.y * 11, p.z * 13 + 2));
        }

        float SleeveFolds(Vector3 r, float end)
        {
            var q = armInv * (r - shoulderR); float s = -q.y, turn = Mathf.Atan2(q.x, q.z);
            float f = Fold(s + 0.012f * Mathf.Sin(turn), 118, 0.0060f) * Near(s, elbow, 0.060f) * (0.65f + 0.35f * Mathf.Cos(turn));
            return f + Fold(s + 0.008f * Mathf.Sin(turn * 2 + 1), 150, 0.0055f) * Near(s, end - 0.030f, 0.040f);
        }

        float LegFolds(Vector3 r, float end)
        {
            float turn = Mathf.Atan2(r.x - hipX, r.z);
            float f = Fold(r.y + 0.014f * Mathf.Sin(turn), 105, 0.0055f) * Near(r.y, kneeY - 0.01f, 0.065f) * (0.7f - 0.3f * Mathf.Cos(turn));
            f += Fold(r.y + 0.010f * Mathf.Sin(turn * 2 + 1), 125, 0.0075f) * Near(r.y, end + 0.040f, 0.050f);
            var a = V(r.x - 0.012f, r.y - hipY + 0.075f, 0); float far = a.magnitude;                // out from between the legs
            if (far < 0.2f) f += Fold(Mathf.Atan2(a.y, a.x) * 0.1f, 78, 0.0048f) * Near(far, 0.075f, 0.055f);
            return f;
        }

        Func<Vector3, float> SkirtField(float topY, float hemY, float flare, float th)
        {
            // Measure the body at the waist and hips so skirts fit any build.
            float Edge(Func<float, float> f) { for (float x = 0.02f; x < 0.5f; x += 0.004f) if (f(x) > 0) return x; return 0.2f; }
            float rx0 = Edge(x => trunk.Eval(V(x, topY, 0))), rz0 = Edge(z => trunk.Eval(V(0, topY, z)));
            float hipR = Edge(x => Mathf.Min(trunk.Eval(V(x, hipY - 0.02f, 0)), leg.Eval(V(x, hipY - 0.02f, 0))));
            float len = topY - hemY, hipT = Mathf.Clamp01((topY - hipY + 0.02f) / len);
            return p =>
            {
                float t = Mathf.Clamp01((topY - p.y) / len);
                float toHip = Mathf.Clamp01(t / Mathf.Max(0.05f, hipT)), below = Mathf.Clamp01((t - hipT) / Mathf.Max(0.05f, 1 - hipT));
                toHip = toHip * (2 - toHip);
                below = below * below * (2 - below);                            // eases out from the hips instead of bending there
                float round = Mathf.Atan2(p.x, p.z), fold = 1 + below * (0.062f * Mathf.Cos(round * 9 + 0.5f * Mathf.Sin(round * 2)) + 0.02f * Mathf.Cos(round * 16 + 1));
                float rx = (MathX.Lerp(rx0, hipR + 0.012f, toHip) + flare * below + th) * fold, rz = (MathX.Lerp(rz0, hipR * 0.86f + 0.02f, toHip) + flare * 0.9f * below + th) * fold;
                float d = (Mathf.Sqrt(Sq(p.x / rx) + Sq(p.z / rz)) - 1) * Mathf.Min(rx, rz) * 0.9f;
                return p.y > topY ? d + (p.y - topY) * 0.35f : d;               // fades into whatever is worn above
            };
        }

        Garment Bottom(string style)
        {
            float waist = spineY;
            if (style.Contains("kirt"))
            {
                float to = style == "Skirt" ? kneeY + 0.06f : AnkleY + 0.08f;
                to = Mathf.Clamp(to - 0.25f * S("legs"), 0.04f, hipY - 0.13f);
                return new Garment
                {
                    minY = to, maxY = waist + 0.02f, skirt = true, cut = p => Mathf.Max(to - p.y, p.y - waist - 0.015f),
                    field = SkirtField(waist + 0.03f, to - 0.03f, (style == "Skirt" ? 0.09f : 0.12f) + 0.05f * S("fit"), 0.012f)
                };
            }
            float cut = style == "Shorts" ? kneeY + 0.05f : AnkleY - 0.015f;
            cut = Mathf.Clamp(cut - 0.28f * S("legs"), AnkleY - 0.03f, hipY - 0.12f);
            bool tucked = Style("shoes") == "Boots" && cut < BootTop; if (tucked) cut = Mathf.Max(cut, BootTop - 0.05f);          // tucked in
            float loose = (style == "Shorts" ? 0.7f : 1) * (1 + 0.5f * S("fit")), th = 0.008f + Loose, legTh = 0.010f + 0.010f * (style == "Shorts" ? 1.2f : 0.6f) + 1.6f * Loose;
            Func<Vector3, float> legs = r => Apart(Mathf.Min(leg.Eval(r), Straight(r)) - legTh * (0.3f + 0.7f * MathX.Smooth(hipY - 0.05f, kneeY, r.y)) - LegFolds(r, tucked ? -1 : cut) * loose, r, 0.0085f);
            return new Garment { minY = cut, maxY = waist, legs = legs, cut = p => Mathf.Max(cut - p.y, p.y - waist), field = p => Sdf.Union(trunk.Eval(p) - th, legs(R(p)), 0.04f) };
        }

        /// <summary>Trouser legs fall straighter than the calf does.</summary>
        float Straight(Vector3 r)
        {
            if (r.y > kneeY + 0.03f) return 1f;
            float x = r.x - hipX, down = Mathf.Clamp01((kneeY - r.y) / (kneeY - AnkleY)), wide = segR[(int)Bone.CalfR] * 1.10f, z = r.z + 0.014f - 0.006f * down;
            return Mathf.Max(Mathf.Sqrt(x * x + z * z * 0.92f) - MathX.Lerp(wide, 0.052f, down), r.y - kneeY - 0.02f);
        }

        float BootTop => AnkleY + (kneeY - AnkleY) * 0.55f;

        Garment Shoes(string style)
        {
            bool boots = style == "Boots"; float size = M("footSize", 0.22f) * (female ? 0.91f : 1f);
            float top = boots ? BootTop : AnkleY + 0.012f, th = boots ? 0.013f : 0.0105f;
            var trousers = boots && HasBottom && !Style("bottom").Contains("kirt") ? Bottom(Style("bottom")) : null; if (trousers != null && trousers.minY > top) trousers = null;
            return new Garment
            {
                minY = 0, maxY = top, cut = p => boots ? p.y - top : Mathf.Max(p.y - top, Mathf.Min(p.y - top + 0.035f, (1 - V((Mathf.Abs(p.x) - hipX) / 0.024f, 0, (p.z - 0.005f) / 0.055f).magnitude) * 0.03f)),      // open over the instep
                field = p =>
                {
                    var r = R(p);
                    float d = Sdf.Union(Sdf.Union(foot.Eval(r), toeBox.Eval(r), 0.02f), boots ? leg.Eval(r) - 0.004f : leg.Eval(r), 0.02f);
                    if (trousers != null && r.y > top - 0.09f) d = Sdf.Union(d, trousers.legs(r) + 0.004f + 0.4f * Mathf.Max(0, top - 0.055f - r.y), 0.02f);
                    // A sole with a heel, a seam above it, a toe cap and laces.
                    float z = (r.z - 0.01f) / size, sole = MathX.Smooth(0.024f, 0.019f, r.y), across = Mathf.Abs(r.x - hipX - 0.004f);
                    d -= th + 0.0042f * sole - 0.0022f * Near(r.y, 0.027f, 0.0035f) - 0.0014f * Near(z, 0.112f, 0.005f) * (1 - sole);
                    if (r.y > 0.045f && across < 0.022f && z > 0.060f && z < 0.100f && !boots) d -= 0.0034f * Mathf.Abs(Mathf.Sin(z * 205)) * MathX.Smooth(0.022f, 0.014f, across);
                    if (boots) d -= 0.0040f * Near(r.y, top - 0.010f, 0.010f) + Fold(r.y + 0.2f * r.z, 130, 0.0040f) * Near(r.y, AnkleY + 0.035f, 0.035f);
                    if (r.y < 0.014f) d = Sdf.Cut(d, V(0, r.y + 0.002f, z - 0.035f).magnitude - 0.0135f, 0.004f);      // the arch in front of the heel
                    return Sdf.Both(d, -r.y - 0.006f, 0.004f);
                }
            };
        }

        // ---- Face ----

        float FrontZ(float x, float y)
        {
            float z = 0.16f;
            for (int i = 0; i < 60; i++) { float d = HeadLocal(V(x, y, z)); if (d < 0.0002f) break; z -= Mathf.Max(0.0004f, d * 0.8f); if (z < -0.05f) break; }
            return z;
        }

        void Face()
        {
            var f = new FaceModel { scale = headScale };
            f.eyeR = eyeR;
            f.eye = eyeC;
            f.eyeTilt = eyeTilt;
            f.lash = Mathf.Clamp01((female ? 0.65f : 0.35f) + 0.5f * S("lashes"));
            f.mouthY = mouthY; f.mouthW = (female ? 0.0222f : 0.0240f) * M("mouthWidth", 0.26f); f.lip = (female ? 0.0063f : 0.0046f) * M("lips", 0.5f);
            f.surfX = 0.042f; f.surfY0 = mouthY - 0.03f; f.surfY1 = mouthY + 0.024f;
            f.surface = new float[FaceModel.SurfNx * FaceModel.SurfNy];
            for (int j = 0; j < FaceModel.SurfNy; j++)
                for (int i = 0; i < FaceModel.SurfNx; i++)
                    f.surface[i + FaceModel.SurfNx * j] = FrontZ(f.surfX * i / (FaceModel.SurfNx - 1), MathX.Lerp(f.surfY0, f.surfY1, j / (float)(FaceModel.SurfNy - 1)));

            // Brow: a soft tapered strip lying on the forehead.
            float by = eyeY + eyeR * 0.62f + 0.0090f + 0.006f * S("browHeight"), bt = (female ? 0.0021f : 0.0031f) * M("browSize", 0.6f), bw = 0.0200f;
            f.browPos = V(eyeX + 0.0025f, by, FrontZ(eyeX, by));
            f.browAngle = 9f * S("browAngle");
            f.brow = new MeshData();
            const int seg = 16, ring = 8;
            Vector3 P(int i, int k)
            {
                float t = i / (float)seg, x = MathX.Lerp(-bw, bw, t), a = 2 * Mathf.PI * k / ring;
                float arch = 0.0046f * Mathf.Sin(Mathf.Pow(t, 0.85f) * Mathf.PI) - 0.0022f * t, thick = bt * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(MathX.Lerp(0.004f, 0.996f, t), 0.62f))), 0.55f);
                float y = arch + Mathf.Sin(a) * thick;
                return V(x, y, FrontZ(f.browPos.x + x, by + y) - f.browPos.z + 0.0010f + Mathf.Cos(a) * thick * 0.32f);
            }
            for (int i = 0; i < seg; i++) for (int k = 0; k < ring; k++) f.brow.Quad(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1));
            for (int k = 1; k + 1 < ring; k++) { f.brow.Tri(P(0, 0), P(0, k), P(0, k + 1)); f.brow.Tri(P(seg, 0), P(seg, k + 1), P(seg, k)); }
            f.brow.Outward().Smooth(180);
            for (int i = 0; i < f.brow.n.Count; i++) f.brow.n[i] = V(0, 0.25f, 0.97f);
            model.face = f;
        }

        // ---- Hair ----

        void Hair()
        {
            string style = Style("hair"), beard = Style("beard");
            float vol = 1 + 0.5f * S("hairVolume"), len = S("hairLength");
            bool hat = Style("hat") != "None" && Style("hat") != "Headband" && Style("hat") != "Crown";
            if (style != "Bald") HairPart(style, vol, len, hat);
            if (beard != "None") Beard(beard);
        }

        float Skull(Vector3 q, float off)
        {
            var r = skullR + V(off, off, off);
            var c = q - skullC;
            float k0 = V(c.x / r.x, c.y / r.y, c.z / r.z).magnitude, k1 = V(c.x / (r.x * r.x), c.y / (r.y * r.y), c.z / (r.z * r.z)).magnitude;
            return k1 < 1e-6f ? -r.x : k0 * (k0 - 1) / k1;
        }

        // Where hair starts, by the angle round the head: 0 = forehead, 90 = ear, 180 = nape.
        static readonly float[,] ShortLine = { { 0, 0.187f }, { 24, 0.186f }, { 40, 0.177f }, { 52, 0.158f }, { 62, 0.136f }, { 69, 0.108f }, { 73, 0.090f }, { 78, 0.092f }, { 83, 0.118f }, { 93, 0.124f }, { 101, 0.116f }, { 109, 0.082f }, { 122, 0.046f }, { 142, 0.026f }, { 180, 0.020f } };
        static readonly float[,] HangingLine = { { 0, 0.189f }, { 14, 0.187f }, { 34, 0.176f }, { 48, 0.154f }, { 58, 0.122f }, { 64, 0.080f }, { 69, 0.000f }, { 75, -0.100f }, { 180, -0.100f } };
        static readonly float[,] FringeLine = { { 0, 0.139f }, { 40, 0.138f }, { 52, 0.130f }, { 60, 0.100f }, { 66, 0.030f }, { 72, -0.100f }, { 180, -0.100f } };
        static readonly float[,] PulledLine = { { 0, 0.188f }, { 24, 0.186f }, { 40, 0.176f }, { 54, 0.154f }, { 65, 0.130f }, { 74, 0.112f }, { 82, 0.116f }, { 93, 0.124f }, { 101, 0.116f }, { 109, 0.084f }, { 122, 0.052f }, { 142, 0.036f }, { 180, 0.032f } };

        static float Along(float[,] t, float x, out float slope)
        {
            int n = t.GetLength(0), i = 0; while (i < n - 2 && x > t[i + 1, 0]) i++;
            float w = t[i + 1, 0] - t[i, 0], k = Mathf.Clamp01((x - t[i, 0]) / w); slope = (t[i + 1, 1] - t[i, 1]) / w;
            return MathX.Lerp(t[i, 1], t[i + 1, 1], k);
        }

        static float Ridge(float a) { float s = Mathf.Sin(a); return Mathf.Sqrt(s * s + 0.10f); }

        void HairPart(string style, float vol, float len, bool hat)
        {
            var extra = new BlobGroup(0.018f);
            // How thick it lies at the sides and on top, how deep the gaps between locks are, and which way it is combed.
            float side = 0.009f * vol, top = 0.013f * vol, locks = 0.0022f, tie = 0; string comb = "Crown";
            var line = ShortLine;
            Vector3 lo = V(-0.13f, -0.01f, -0.16f), hi = V(0.13f, 0.275f, 0.13f);
            switch (style)
            {
                case "Buzz cut": side = 0.0032f; top = 0.0042f; locks = 0; break;
                case "Short":
                    side = 0.0085f * vol; top = 0.017f * vol; locks = 0.0030f; comb = "Forward";
                    extra.Add(Blob.Ellipsoid(V(0.008f, 0.207f, 0.040f), V(0.048f, 0.019f * vol, 0.042f), V(18, 0, -6)));
                    break;
                case "Side part":
                    side = 0.0085f * vol; top = 0.014f * vol; locks = 0.0028f; comb = "Side";
                    extra.Add(Blob.Ellipsoid(V(0.022f, 0.206f, 0.030f), V(0.050f, 0.022f * vol, 0.052f), V(12, 0, -20)));
                    extra.Add(Blob.Cone(V(-0.026f, 0.204f, 0.052f), V(0.054f, 0.186f, 0.050f), 0.011f * vol, 0.014f * vol));
                    break;
                case "Spiky":
                    side = 0.008f; top = 0.012f; locks = 0;
                    for (int i = 0; i < 34; i++)
                    {
                        float a = i * 2.39996f, y = 1 - i / 33f * 0.95f, r = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                        var n = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                        if (n.z > 0.45f && n.y < 0.62f || n.y < 0.35f && n.z > -0.2f) continue;
                        var b = skullC + V(n.x * skullR.x, n.y * skullR.y, n.z * skullR.z); var way = (n + V(0, 0.5f, n.y > 0.7f ? 0.45f : -0.1f)).normalized;
                        float l = 0.046f * vol * (1 + 0.5f * len) * (0.8f + 0.4f * MathX.Noise(i * 1.7f, 3.1f, 0.4f));
                        extra.Add(Blob.Cone(b, b + way * l * 0.55f, 0.0165f, 0.0095f)); extra.Add(Blob.Cone(b + way * l * 0.55f, b + way * l + V(0, 0, 0.004f), 0.0095f, 0.0016f));
                    }
                    extra.k = 0.010f; hi.y = 0.32f; lo.z = -0.19f; break;
                case "Mohawk":
                    side = top = 0.0024f; locks = 0; extra.k = 0.010f; hi.y = 0.34f; lo.z = -0.2f;
                    for (int i = 0; i < 13; i++)
                    {
                        float a = MathX.Lerp(56, -58, i / 12f) * MathX.Deg, l = 0.062f * vol * (1 + 0.5f * len) * (0.72f + 0.28f * Mathf.Sin(Mathf.PI * (i + 1) / 13));
                        var n = V(0, Mathf.Cos(a), Mathf.Sin(a)); var b = skullC + V(0, n.y * skullR.y, n.z * skullR.z); var way = (n + V(i % 2 == 0 ? 0.06f : -0.06f, 0.12f, 0)).normalized;
                        extra.Add(Blob.Cone(b, b + way * l * 0.6f, 0.0165f, 0.0125f)); extra.Add(Blob.Cone(b + way * l * 0.6f, b + way * l, 0.0125f, 0.0025f));
                    }
                    break;
                case "Curly": side = 0.016f * vol; top = 0.026f * vol; locks = 0; lo = V(-0.15f, -0.01f, -0.18f); hi = V(0.15f, 0.3f, 0.14f); break;
                case "Afro": side = 0.012f; top = 0.016f; locks = 0; extra.k = 0.03f; extra.Add(Blob.Ellipsoid(V(0, 0.158f, -0.038f), V(0.090f, 0.082f, 0.086f) + V(0.050f, 0.052f, 0.050f) * vol)); lo = V(-0.23f, -0.03f, -0.25f); hi = V(0.23f, 0.37f, 0.17f); break;
                case "Bob":
                {
                    side = 0.014f * vol; top = 0.017f * vol; locks = 0.0026f; line = FringeLine; float end = 0.002f - 0.035f * len;
                    extra.Add(Blob.Loft(V(0, 0, -0.030f), Quaternion.identity, 0.012f, 0.03f, 0.3f, new[,]
                    {
                        { end, 0.066f, 0.066f, 0.030f, 0.066f }, { MathX.Lerp(end, 0.10f, 0.25f), 0.080f + 0.004f * vol, 0.080f + 0.004f * vol, 0.040f, 0.082f }, { MathX.Lerp(end, 0.10f, 0.6f), 0.084f + 0.004f * vol, 0.084f + 0.004f * vol, 0.044f, 0.090f }, { 0.110f, 0.080f, 0.080f, 0.040f, 0.088f },
                    }));
                    foreach (int s in Sides) extra.Add(Blob.Cone(V(0.071f * s, 0.120f, 0.024f), V(0.071f * s, end + 0.012f, 0.026f), 0.0135f * vol, 0.0105f * vol));
                    lo = V(-0.14f, end - 0.03f, -0.16f); break;
                }
                case "Long": case "Wavy":
                {
                    side = 0.013f * vol; top = 0.014f * vol; locks = 0.0026f; line = HangingLine; float end = -0.135f - 0.13f * len, wide = 0.006f * vol + (style == "Wavy" ? 0.008f : 0);
                    extra.Add(Blob.Loft(V(0, 0, -0.045f), Quaternion.identity, 0.018f, 0.03f, 0.35f, new[,]
                    {
                        { end, 0.040f + wide, 0.040f + wide, 0.012f, 0.026f }, { MathX.Lerp(end, 0.06f, 0.25f), 0.066f + wide, 0.066f + wide, 0.030f, 0.044f }, { MathX.Lerp(end, 0.06f, 0.62f), 0.078f + wide, 0.078f + wide, 0.056f, 0.058f }, { 0.050f, 0.081f + wide, 0.081f + wide, 0.066f, 0.071f }, { 0.110f, 0.079f, 0.079f, 0.062f, 0.074f },
                    }));
                    foreach (int s in Sides) { extra.Add(Blob.Cone(V(0.069f * s, 0.130f, 0.024f), V(0.076f * s, 0.030f, 0.020f), 0.0125f * vol, 0.0165f * vol), 0.03f); extra.Add(Blob.Cone(V(0.076f * s, 0.030f, 0.020f), V(0.070f * s, Mathf.Max(end + 0.03f, -0.105f), 0.002f), 0.0165f * vol, 0.0110f), 0.03f); }
                    lo = V(-0.15f, end - 0.04f, -0.17f); break;
                }
                case "Ponytail":
                {
                    side = 0.0070f * vol; top = 0.0085f * vol; locks = 0.0020f; line = PulledLine; comb = "Back"; tie = 0.0165f; float drop = 0.15f + 0.10f * len, w = 0.75f + 0.25f * vol;
                    Vector3 a = V(0, 0.178f, -0.112f), b = V(0, 0.183f, -0.140f), c = V(0, 0.150f, -0.166f), e = V(0, 0.150f - drop * 0.55f, -0.160f), f = V(0, 0.150f - drop, -0.145f);
                    extra.Add(Blob.Cone(a, b, 0.0165f, 0.0190f * w)); extra.Add(Blob.Cone(b, c, 0.0200f * w, 0.0270f * w)); extra.Add(Blob.Cone(c, e, 0.0270f * w, 0.0250f * w)); extra.Add(Blob.Cone(e, f, 0.0250f * w, 0.0030f));
                    lo = V(-0.13f, 0.12f - drop, -0.21f); break;
                }
                case "Pigtails":
                    side = 0.0070f * vol; top = 0.0085f * vol; locks = 0.0020f; line = PulledLine; comb = "Parted"; float down = 0.13f + 0.09f * len; lo = V(-0.19f, 0.10f - down, -0.16f); hi.x = 0.19f;
                    foreach (int s in Sides)
                    {
                        Vector3 a = V(0.078f * s, 0.140f, -0.040f), b = V(0.104f * s, 0.142f, -0.046f), c = V(0.128f * s, 0.110f, -0.044f), e = V(0.128f * s, 0.110f - down * 0.55f, -0.036f), f = V(0.116f * s, 0.110f - down, -0.028f);
                        extra.Add(Blob.Cone(a, b, 0.0145f, 0.0150f)); extra.Add(Blob.Cone(b, c, 0.0150f, 0.0230f * vol)); extra.Add(Blob.Cone(c, e, 0.0230f * vol, 0.0210f * vol)); extra.Add(Blob.Cone(e, f, 0.0210f * vol, 0.0030f));
                    }
                    break;
                case "Bun":
                    side = 0.0070f * vol; top = 0.0085f * vol; locks = 0.0020f; line = PulledLine; comb = "Back";
                    extra.Add(Blob.Ellipsoid(V(0, 0.206f, -0.104f), V(0.037f, 0.034f, 0.033f) * vol, V(-40, 0, 0))); lo.z = -0.19f; hi.y = 0.31f; break;
            }
            bool curly = style == "Curly" || style == "Afro", tail = style == "Ponytail" || style == "Pigtails", hanging = line == HangingLine || line == FringeLine;
            float lump = style == "Afro" ? 0.007f : 0.0105f, lf = style == "Afro" ? 46 : 44;
            if (hat) hi.y = Mathf.Min(hi.y, 0.27f);
            if (hanging) foreach (int s in Sides) extra.Add(Blob.Ellipsoid(V(0.0800f * s, 0.0900f, -0.0180f), V(0.0145f, 0.0420f, 0.0300f)), 0.03f);      // over the ears

            // Locks run along lines of equal "angle", so the number decides which way the hair is combed.
            float Combed(Vector3 q, out float fade)
            {
                fade = 1;
                if (tail && (comb == "Back" ? q.z < -0.128f : Mathf.Abs(q.x) > 0.096f)) { var c = comb == "Back" ? V(q.x, 0, q.z + 0.155f) : V(Mathf.Abs(q.x) - 0.122f, 0, q.z + 0.038f); return Mathf.Atan2(c.x, c.z) * 0.8f; }
                if (comb == "Back") { float up = q.y - 0.112f; fade = MathX.Smooth(0.01f, 0.05f, Mathf.Sqrt(q.x * q.x + up * up)); return Mathf.Atan2(q.x, up); }
                if (comb == "Parted") { fade = MathX.Smooth(0.0f, 0.008f, Mathf.Abs(q.x)); return Mathf.Atan2(q.z + 0.03f, Mathf.Abs(q.x) + 0.02f) + 0.3f; }
                if (comb == "Side") { float f = q.z + 0.02f, u = q.y - 0.10f; fade = MathX.Smooth(0.035f, 0.075f, Mathf.Sqrt(f * f + u * u)); return Mathf.Atan2(f, u) * 1.5f + 1.2f * q.x; }
                float w = (q.y - 0.12f) * 0.37f + (q.z + 0.045f) * 0.93f; fade = MathX.Smooth(0.008f, 0.045f, Mathf.Sqrt(q.x * q.x + w * w));
                float a = Mathf.Atan2(q.x, w);
                return comb == "Forward" ? a + 3.4f * q.x * MathX.Smooth(-0.02f, 0.06f, q.z) + 1.2f * (q.y - 0.15f) : a;
            }

            Func<Vector3, float> field = q =>
            {
                float round = Mathf.Atan2(Mathf.Abs(q.x), q.z + 0.012f) * 57.29578f, start = Along(line, round, out float slope);
                if (line == FringeLine && round < 60) start += 0.0022f * Mathf.Cos(q.x * 190 + 0.8f) + 0.0012f * Mathf.Cos(q.x * 430 + 1);
                else if (locks > 0 && round < 60) start += 0.0014f * Mathf.Cos(q.x * 140 + 0.6f);
                slope *= 57.29578f / 0.08f;
                float inside = (q.y - start) / Mathf.Sqrt(1 + slope * slope);                                   // how far past the hairline
                float skin = HeadLocal(q), thick = MathX.Lerp(side, top, MathX.Smooth(0.12f, 0.205f, q.y));
                float from = line == FringeLine && round < 60 ? 0.55f : 0.16f, crown = (q.y - MathX.Lerp(0.200f, 0.163f, MathX.Smooth(40, 58, round))) * 0.6f, grown = MathX.Lerp(from, 1, MathX.Smooth(0, 0.020f, Mathf.Max(inside, crown)));
                float d = Sdf.Both(skin - thick * grown, -inside, 0.004f);
                d = Sdf.Union(d, extra.Eval(q), extra.k);
                if (hanging)   // keep the face clear
                {
                    d = Sdf.Cut(d, V(q.x / 0.0665f, (q.y - 0.045f) / 0.115f, (q.z - 0.088f) / 0.072f).magnitude * 0.066f - 0.066f, 0.006f);
                    if (line == FringeLine) d = Sdf.Union(d, Mathf.Max(skin - thick * 0.9f + 0.0026f, Mathf.Max(start - q.y, 0.03f - q.z)), 0.004f);
                }
                if (locks > 0 && d < 0.02f)
                {
                    float a = Combed(q, out float fade), wave = (style == "Wavy" ? 0.07f : 0.03f) * Mathf.Sin(q.y * 38 + a * 3), drift = 0.20f * (MathX.Noise(q.x * 26 + 7, q.y * 14 + 3, q.z * 26 + 5) - 0.5f);
                    if (style == "Wavy") d -= 0.0042f * Mathf.Sin(q.y * 95 + 1.8f * Mathf.Sin(a * 3) + 2) * MathX.Smooth(0.17f, 0.09f, q.y);
                    a += wave + drift;
                    // Rounded locks with sharp gaps, big ones and small ones.
                    d -= locks * fade * (0.9f * Ridge(a * 8.5f) + 0.55f * Ridge(a * 21 + 0.7f) - 0.95f);
                }
                if (tie > 0) { float ring = V(V(q.x, q.y - 0.180f, 0).magnitude - tie, q.z + 0.122f, 0).magnitude - 0.0045f; d = Sdf.Cut(d, Mathf.Abs(q.z + 0.122f) - 0.0015f + 6 * Mathf.Max(0, q.y - 0.205f) + 6 * Mathf.Max(0, 0.150f - q.y), 0.004f); d = Mathf.Min(d, ring); }
                if (curly)
                {
                    float n = MathX.Noise(q.x * lf + 9, q.y * lf + 3, q.z * lf + 5), fine = MathX.Noise(q.x * 92 + 1, q.y * 92 + 8, q.z * 92 + 2);
                    d -= lump * (1.5f * n + 0.7f * fine - 0.85f) * (style == "Afro" ? 1 : Mathf.Clamp01(inside / 0.012f + 0.2f));
                    if (style == "Afro") d = Sdf.Cut(d, V(q.x / 0.070f, (q.y - 0.085f) / 0.100f, (q.z - 0.095f) / 0.088f).magnitude * 0.070f - 0.070f, 0.02f);      // open round the face
                }
                if (hat) d = Sdf.Both(d, q.y - 0.158f - 0.25f * -q.z, 0.004f);       // squash hair under a hat
                return d;
            };
            AddHead("Hair", "hair", field, lo, hi, style == "Afro" ? 0.0080f : 0.0055f, 0.35f);
        }

        void Beard(string style)
        {
            Func<Vector3, float> skin = q => HeadLocal(q);
            float mw = 0.022f * M("mouthWidth", 0.3f);
            Func<Vector3, float> f;
            Vector3 lo = V(-0.1f, -0.07f, -0.02f), hi = V(0.1f, 0.12f, 0.14f);
            Func<Vector3, float> stache = q =>
            {
                float x = Mathf.Abs(q.x), y = q.y - (mouthY + 0.0125f - 18f * x * x * (style == "Moustache" ? 0.55f : 1f));
                return V(Mathf.Max(0, x - mw * 1.05f), y, (q.z - FrontZCached(x, mouthY + 0.013f)) * 0.8f).magnitude - 0.0062f;
            };
            if (style == "Moustache") f = stache;
            else
            {
                bool goatee = style == "Goatee", longB = style == "Long beard";
                f = q =>
                {
                    float th = longB ? 0.013f : goatee ? 0.007f : 0.0085f;
                    float topLine = goatee ? mouthY - 0.004f : mouthY + 0.004f + 22f * q.x * q.x * (Mathf.Abs(q.x) > 0.02f ? 1.1f : 0.5f);
                    float inside = Mathf.Min(Mathf.Min(topLine, 0.090f) - q.y, goatee ? 1 : (q.z - 0.002f) * 0.8f);                // thins out towards its edges
                    float d = Sdf.Both(skin(q) - th * MathX.Lerp(0.22f, 1, MathX.Smooth(0, goatee ? 0.008f : 0.020f, inside)), -inside, 0.003f);
                    if (goatee) d = Sdf.Both(d, Mathf.Abs(q.x) - 0.019f, 0.006f);
                    if (goatee) d = Sdf.Both(d, 0.034f - q.z, 0.008f);
                    d = Sdf.Cut(d, V(q.x / 1.5f, q.y - mouthY, (q.z - 0.09f) * 0.4f).magnitude - 0.0125f, 0.004f);
                    if (longB) d = Sdf.Union(d, Blob.Cone(V(0, -0.005f, 0.055f), V(0, -0.115f, 0.062f), 0.034f, 0.010f).Eval(q), 0.02f);
                    d += 0.0012f * Mathf.Sin(q.x * 420 + 3 * Mathf.Sin(q.y * 60));
                    return Sdf.Union(d, stache(q), 0.006f);
                };
                if (longB) lo.y = -0.15f;
            }
            AddHead("Beard", "hair", f, lo, hi, 0.0052f, 0.3f);
        }

        readonly Dictionary<int, float> frontCache = new Dictionary<int, float>();
        float FrontZCached(float x, float y)
        {
            int k = (int)(x * 1000) * 1000 + (int)(y * 1000);
            lock (frontCache) { if (frontCache.TryGetValue(k, out var z)) return z; }
            float v = FrontZ((int)(x * 1000) / 1000f, y);
            lock (frontCache) frontCache[k] = v;
            return v;
        }

        // ---- Hats and glasses (lathe / hand-built shapes on the head bone) ----

        void Hat()
        {
            string h = Style("hat");
            if (h == "None") return;
            float hairOff = Style("hair") == "Bald" || Style("hair") == "Buzz cut" ? 0.004f : 0.012f;
            float rx = skullR.x + hairOff + 0.004f, rz = skullR.z + hairOff + 0.004f, baseY = 0.152f, top = skullC.y + skullR.y + hairOff + 0.005f;
            Func<Vector3, float> f; Vector3 lo = V(-0.16f, 0.1f, -0.18f), hi = V(0.16f, 0.3f, 0.2f); float cell = 0.0060f; string slot = "hat"; float smooth = 0.15f, metal = 0;
            Vector3 Tilt(Vector3 q) { q.y -= -0.12f * (q.z - skullC.z) * -1; return q; }    // hats sit slightly back
            float Oval(Vector3 q, float grow) => (Mathf.Sqrt(Sq(q.x / (rx + grow)) + Sq((q.z - skullC.z) / (rz + grow))) - 1) * (rx + grow);
            float Dome(Vector3 q, float grow) => Skull(q, hairOff + 0.004f + grow);
            switch (h)
            {
                case "Cap":
                    f = q0 =>
                    {
                        var q = Tilt(q0);
                        float d = Mathf.Max(Dome(q, 0.004f), baseY - q.y);
                        float brim = Mathf.Max(V(q.x / 0.072f, 0, (q.z - 0.085f) / 0.078f).magnitude * 0.072f - 0.072f, Mathf.Abs(q.y - baseY - 0.006f + 4.5f * q.x * q.x + 0.12f * (q.z - 0.08f)) / Mathf.Sqrt(1 + 81 * q.x * q.x) - 0.0042f);
                        d = Sdf.Union(d, Mathf.Max(brim, 0.02f - q.z), 0.006f);
                        return Sdf.Union(d, V(q.x, q.y - top - 0.003f, q.z - skullC.z).magnitude - 0.007f, 0.004f);
                    };
                    break;
                case "Beanie":
                    f = q0 =>
                    {
                        var q = Tilt(q0);
                        float d = Mathf.Max(Dome(V(q.x, (q.y - baseY) * 0.86f + baseY, q.z), 0.006f), baseY - 0.012f - q.y) + 0.0014f * Mathf.Cos(Mathf.Atan2(q.x, q.z - skullC.z) * 40);
                        float cuff = Mathf.Max(Mathf.Abs(Dome(V(q.x, baseY + 0.005f, q.z), 0.008f)) - 0.0065f, Mathf.Abs(q.y - baseY - 0.004f) - 0.016f);
                        return Sdf.Union(d, cuff, 0.004f);
                    };
                    hi.y = 0.31f; break;
                case "Top hat": case "Cowboy hat": case "Witch hat":
                {
                    float crown = h == "Top hat" ? 0.145f : h == "Cowboy hat" ? 0.095f : 0.2f, brimR = h == "Top hat" ? 0.045f : h == "Cowboy hat" ? 0.085f : 0.08f;
                    lo = V(-0.21f, 0.1f, -0.22f); hi = V(0.21f, baseY + crown + 0.06f, 0.2f); cell = 0.0064f;
                    f = q0 =>
                    {
                        var q = Tilt(q0);
                        float t = Mathf.Clamp01((q.y - baseY) / crown), grow = 0.004f;
                        if (h == "Top hat") grow += 0.006f * t * t; else if (h == "Cowboy hat") grow -= 0.026f * t * t; else grow = MathX.Lerp(0.004f, -rx + 0.006f, Mathf.Pow(t, 0.75f));
                        var s = h == "Witch hat" ? V(q.x + 0.05f * t * t, q.y, q.z) : q;
                        float topY = baseY + crown - (h == "Cowboy hat" ? 0.03f * Mathf.Exp(-Sq(q.x / 0.022f)) : 0);
                        float d = Sdf.Both(Oval(s, grow) * (h == "Witch hat" ? 0.7f : 1), Mathf.Max(q.y - topY, baseY - 0.004f - q.y), h == "Cowboy hat" ? 0.02f : 0.006f);
                        float by = baseY + (h == "Cowboy hat" ? 4.5f * Sq(Mathf.Max(0, Mathf.Abs(q.x) - 0.06f)) - 0.6f * Sq(q.z) : h == "Witch hat" ? 0.004f * Mathf.Sin(Mathf.Atan2(q.x, q.z) * 3) : 1.6f * Sq(q.x));
                        float steep = h == "Cowboy hat" ? 9f * Mathf.Max(0, Mathf.Abs(q.x) - 0.06f) : 0.3f;
                        float brim = Sdf.Both(Oval(q, brimR), Mathf.Abs(q.y - by) / Mathf.Sqrt(1 + steep * steep) - 0.0058f, 0.004f);
                        return Sdf.Union(d, brim, 0.008f);
                    };
                    break;
                }
                case "Crown":
                    f = q0 =>
                    {
                        var q = Tilt(q0); q.y -= 0.022f;
                        float a = Mathf.Atan2(q.x, q.z - skullC.z), tooth = 0.024f + 0.034f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4)), 1.5f);
                        return Mathf.Max(Mathf.Abs(Oval(q, 0.006f)) - 0.0055f, Mathf.Max(baseY - q.y, q.y - baseY - tooth));
                    };
                    smooth = 0.75f; metal = 0.6f; hi.y = 0.28f; cell = 0.0055f; break;
                case "Space helmet":
                    // A round shell, open at the face, with a thick rim and a collar that locks onto the suit.
                    f = q =>
                    {
                        float ball = (q - V(0, 0.118f, -0.004f)).magnitude - 0.162f, face = (Mathf.Pow(Mathf.Pow(Mathf.Abs(q.x) / 0.108f, 3) + Mathf.Pow(Mathf.Abs(q.y - 0.112f) / 0.083f, 3), 1 / 3f) - 1) * 0.08f;
                        float d = Mathf.Max(Mathf.Max(Mathf.Abs(ball) - 0.0065f, -0.03f - q.y), Mathf.Min(q.z, -face));
                        if (q.z > 0) d = Sdf.Union(d, V(face, ball, 0).magnitude - 0.0095f, 0.004f);
                        return Sdf.Union(d, V(V(q.x, 0, q.z + 0.006f).magnitude - 0.108f, (q.y + 0.036f) * 0.8f, 0).magnitude - 0.019f, 0.006f);
                    };
                    lo = V(-0.185f, -0.075f, -0.185f); hi = V(0.185f, 0.3f, 0.185f); smooth = 0.75f; cell = 0.0072f; break;
                default: // Headband
                    f = q0 => { var q = Tilt(q0); return Mathf.Max(Mathf.Abs(Dome(q, 0.001f)) - 0.005f, Mathf.Abs(q.y - baseY - 0.012f) - 0.011f); };
                    hi.y = 0.22f; break;
            }
            AddHead("Hat", slot, f, lo, hi, cell, smooth, metal);
        }

        void Glasses()
        {
            string g = Style("glasses");
            if (g == "None") return;
            float r = 0.0225f * M("eyeSize", 0.16f), ey = eyeY - 0.002f, ex = Mathf.Max(eyeX + 0.001f, r + 0.004f), side = skullR.x + 0.007f;
            float fz = Mathf.Max(FrontZ(0, eyeY) + 0.0045f, eyeC.z + eyeR * 1.19f + 0.0035f + 4.5f * ex * ex);                       // in front of the lids and lashes
            bool patch = g == "Eyepatch", sun = g == "Sunglasses";
            Func<Vector3, float> f = q =>
            {
                if (patch)
                {
                    float x0 = (q.x - eyeX) / 1.08f, y0 = q.y - ey - 0.001f, outline = Mathf.Sqrt(x0 * x0 + y0 * y0) - 0.0235f * M("eyeSize", 0.2f) + 0.18f * Mathf.Max(0, -y0 - 0.008f);
                    float dome = Sdf.Both(Mathf.Abs((q - eyeC).magnitude - eyeR * 1.30f) - 0.0024f, Mathf.Max(outline, eyeC.z - q.z), 0.002f);
                    float on = MathX.Lerp(Skull(q, 0.0135f), HeadLocal(q) - 0.0020f, MathX.Smooth(0.030f, 0.065f, q.z));             // round the head, close to the skin at the front
                    float strap = Sdf.Both(Mathf.Abs(on) - 0.0024f, Mathf.Abs(q.y - ey - 0.013f + 0.32f * (q.x - eyeX)) * 0.95f - 0.0040f, 0.002f);
                    return Mathf.Min(dome, strap);
                }
                float x = Mathf.Abs(q.x), bend = fz - 4.5f * x * x, dz = q.z - bend;
                float ring = Mathf.Pow(Mathf.Pow(Mathf.Abs(x - ex) / 1.12f, 2.6f) + Mathf.Pow(Mathf.Abs(q.y - ey), 2.6f), 1 / 2.6f) - r;
                float d = sun ? Mathf.Max(ring, Mathf.Abs(dz) - 0.0020f) : V(ring, dz, 0).magnitude - 0.0023f;
                if (sun) d = Mathf.Min(d, V(ring, dz, 0).magnitude - 0.0025f);
                float bridge = Mathf.Max(V(q.y - ey - 0.005f, dz, 0).magnitude - 0.0023f, x - (ex - r * 1.05f));
                float hinge = fz - 4.5f * Sq(ex + r), t = Mathf.Clamp01((hinge - q.z) / (hinge + 0.012f));
                float temple = Mathf.Max(V(x - MathX.Lerp(ex + r * 1.08f, side, Mathf.Sqrt(t)), q.y - ey - 0.005f, 0).magnitude - 0.0023f, Mathf.Max(q.z - hinge, -0.012f - q.z));
                return Mathf.Min(d, Mathf.Min(bridge, temple));
            };
            AddHead("Glasses", "glasses", f, V(-0.11f, 0.05f, patch ? -0.14f : -0.03f), V(0.11f, 0.17f, 0.125f), patch ? 0.0034f : 0.0026f, 0.8f, sun ? 0.2f : 0.1f);
        }

        // ---- Finishing ----

        void AddHead(string name, string slot, Func<Vector3, float> local, Vector3 lo, Vector3 hi, float cell, float smooth, float metallic = 0)
        {
            var m = Sdf.Mesh(local, lo, hi, cell * detail);
            var o = V(0, headY, 0);
            for (int i = 0; i < m.v.Count; i++) m.v[i] = o + m.v[i] * headScale;
            m.weights = new BoneWeight[m.v.Count];
            for (int i = 0; i < m.v.Count; i++)
            {
                // Hair hanging below the neck follows the chest a little so it doesn't swing like a board.
                float down = MathX.Smooth(headY - 0.03f, neckY - 0.08f, m.v[i].y) * 0.75f;
                m.weights[i] = new BoneWeight { boneIndex0 = (int)Bone.Head, weight0 = 1 - down, boneIndex1 = (int)Bone.Chest, weight1 = down };
            }
            if (m.t.Count > 0) lock (model.parts) model.parts.Add(new SkinPart { name = name, slot = slot, mesh = m, smooth = smooth, metallic = metallic });
        }

        void AddPart(string name, string slot, MeshData m, float smooth, bool skirt = false)
        {
            if (slot == "skin") for (int i = 0; i < m.v.Count; i++) m.uv[i] = new Vector2(Flush(m.v[i]), 0.5f);
            m.weights = new BoneWeight[m.v.Count];
            System.Threading.Tasks.Parallel.For(0, m.v.Count, i =>
            {
                var p = m.v[i];
                bool cloth = skirt && p.y < hipY + 0.13f && Mathf.Abs(p.x) < hipX + 0.3f && !OnArm(p);
                m.weights[i] = !cloth ? Weigh(p) : p.y < hipY + 0.03f ? SkirtWeight(p) : Settle(Weigh(p), MathX.Smooth(hipY + 0.13f, hipY + 0.03f, p.y));
            });
            if (m.t.Count > 0) lock (model.parts) model.parts.Add(new SkinPart { name = name, slot = slot, mesh = m, smooth = smooth });
        }

        /// <summary>How rosy the skin is: cheeks, nose, ears, knuckles, elbows, knees and toes.</summary>
        float Flush(Vector3 p)
        {
            var r = R(p); float Spot(Vector3 q, Vector3 at, float wide, float much) { float d = (q - at).sqrMagnitude / (wide * wide); return d > 6 ? 0 : much * Mathf.Exp(-d); }
            if (p.y > headY - 0.02f)
            {
                var q = V(r.x, p.y - headY, p.z) / headScale;
                float ears = 0.40f * MathX.Smooth(skullR.x - 0.004f, skullR.x + 0.012f, q.x) * MathX.Smooth(0.15f, 0.12f, q.y);
                return Mathf.Clamp01(Spot(q, V(0.0430f, 0.0750f, 0.0620f), 0.0200f, female ? 0.42f : 0.30f) + Spot(q, V(0, noseY + 0.004f, 0.0920f), 0.0125f, 0.40f) + Spot(q, V(0, 0.010f, 0.080f), 0.0140f, 0.20f) + ears);
            }
            var a = armInv * (r - shoulderR); float s = -a.y, hand = s - wrist;
            if (Mathf.Abs(a.x) < 0.09f && s > elbow - 0.1f && r.y > hipY - 0.3f) return Mathf.Clamp01(Spot(V(0, s, a.z), V(0, elbow, -0.045f), 0.035f, 0.35f) + 0.30f * MathX.Smooth(0.02f, 0.09f, hand) + 0.25f * MathX.Smooth(0.13f, 0.18f, hand));
            return Mathf.Clamp01(Spot(V(0, r.y, r.z), V(0, kneeY, 0.055f), 0.045f, 0.30f) + (r.y < 0.1f ? 0.40f * MathX.Smooth(0.10f, 0.17f, r.z) + Spot(V(0, r.y, r.z), V(0, 0.03f, -0.07f), 0.03f, 0.3f) : 0));
        }

        bool OnArm(Vector3 p) => arm.Eval(R(p)) < Mathf.Min(trunk.Eval(p), leg.Eval(R(p)));

        /// <summary>Hands part of the weight over to the hips, so a bodice runs into its skirt without a step.</summary>
        static BoneWeight Settle(BoneWeight w, float share)
        {
            const int hips = (int)Bone.Hips;
            w.weight0 *= 1 - share; w.weight1 *= 1 - share; w.weight2 *= 1 - share; w.weight3 *= 1 - share;
            if (w.boneIndex0 == hips) w.weight0 += share;
            else if (w.boneIndex1 == hips) w.weight1 += share;
            else if (w.boneIndex2 == hips) w.weight2 += share;
            else { share += w.weight3; w.boneIndex3 = hips; w.weight3 = share; }
            return w;
        }

        BoneWeight SkirtWeight(Vector3 p)
        {
            float down = MathX.Smooth(hipY + 0.03f, kneeY, p.y) * 0.62f, right = MathX.Smooth(-0.09f, 0.09f, p.x);
            return new BoneWeight { boneIndex0 = (int)Bone.Hips, weight0 = 1 - down, boneIndex1 = (int)Bone.ThighR, weight1 = down * right, boneIndex2 = (int)Bone.ThighL, weight2 = down * (1 - right) };
        }

        BoneWeight Weigh(Vector3 p)
        {
            const int N = Skeleton.Count;
            Span<float> d = stackalloc float[N], pull = stackalloc float[N];
            float least = 10f;
            for (int i = 0; i < N; i++)
            {
                Vector3 ba = segB[i] - segA[i], pa = p - segA[i];
                float t = Mathf.Clamp01(Vector3.Dot(pa, ba) / ba.sqrMagnitude);
                d[i] = (pa - ba * t).magnitude - segR[i];
                if (d[i] < least) least = d[i];
            }
            // A bone pulls when it is close and joined to whichever bone is closest, so legs and arms never drag each other along.
            // "Closest" fades from one bone to the next rather than switching, which would crease the skin along the border.
            for (int j = 0; j < N; j++)
            {
                float own = d[j] - least; if (own > 0.05f) continue;
                own = Mathf.Exp(-own / 0.008f);
                for (int i = 0; i < N; i++) if (d[i] - least < 0.08f && (i == j || Skeleton.Parent[i] == j || Skeleton.Parent[j] == i)) pull[i] += own;
            }
            // Each leg keeps to its own side; only the skin between the hips is shared.
            float share = MathX.Lerp(0.0005f, 0.025f, MathX.Smooth(hipY - 0.12f, hipY - 0.05f, p.y)), right = MathX.Smooth(-share, share, p.x);
            for (int i = 0; i < 3; i++) { pull[(int)Bone.ThighR + i] *= right; pull[(int)Bone.ThighL + i] *= 1 - right; }
            var w = new BoneWeight(); float sum = 0;
            for (int n = 0; n < 4; n++)
            {
                int best = -1; float most = 0;
                for (int i = 0; i < N; i++)
                {
                    if (pull[i] <= 0) continue;
                    float x = pull[i] * Mathf.Max(0, Mathf.Exp(-(d[i] - least) / 0.02f) - 0.018f);
                    if (x > most) { most = x; best = i; }
                }
                if (best < 0) break;
                pull[best] = 0; sum += most;
                if (n == 0) { w.boneIndex0 = best; w.weight0 = most; } else if (n == 1) { w.boneIndex1 = best; w.weight1 = most; } else if (n == 2) { w.boneIndex2 = best; w.weight2 = most; } else { w.boneIndex3 = best; w.weight3 = most; }
            }
            w.weight0 /= sum; w.weight1 /= sum; w.weight2 /= sum; w.weight3 /= sum;
            return w;
        }

        static MeshData Mirrored(MeshData m)
        {
            int n = m.v.Count, tn = m.t.Count;
            for (int i = 0; i < n; i++) { m.v.Add(Mir(m.v[i])); m.n.Add(Mir(m.n[i])); m.uv.Add(m.uv[i]); }
            for (int i = 0; i < tn; i += 3) { m.t.Add(m.t[i] + n); m.t.Add(m.t[i + 2] + n); m.t.Add(m.t[i + 1] + n); }
            return m;
        }

        static void Cull(MeshData m, Func<Vector3, bool> hidden)
        {
            var h = new bool[m.v.Count];
            System.Threading.Tasks.Parallel.For(0, h.Length, i => h[i] = hidden(m.v[i]));
            var map = new int[m.v.Count];
            var o = new MeshData();
            var keep = new bool[m.v.Count];
            for (int i = 0; i < m.t.Count; i += 3)
                if (!(h[m.t[i]] && h[m.t[i + 1]] && h[m.t[i + 2]])) keep[m.t[i]] = keep[m.t[i + 1]] = keep[m.t[i + 2]] = true;
            for (int i = 0; i < keep.Length; i++) if (keep[i]) { map[i] = o.v.Count; o.v.Add(m.v[i]); o.n.Add(m.n[i]); o.uv.Add(m.uv[i]); }
            for (int i = 0; i < m.t.Count; i += 3)
                if (!(h[m.t[i]] && h[m.t[i + 1]] && h[m.t[i + 2]])) { o.t.Add(map[m.t[i]]); o.t.Add(map[m.t[i + 1]]); o.t.Add(map[m.t[i + 2]]); }
            m.v = o.v; m.n = o.n; m.uv = o.uv; m.t = o.t;
        }
    }
}
