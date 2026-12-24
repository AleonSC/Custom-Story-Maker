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
    public sealed class CharacterBuilder
    {
        readonly CharacterDef def;
        readonly float detail;
        readonly bool female;
        readonly CharacterModel model = new CharacterModel();

        // Landmarks
        float hipY, spineY, chestY, neckY, headY, headScale;
        float shoulderX, hipX, elbow, wrist;
        Vector3 shoulderR, armDir;
        const float KneeY = 0.5f, AnkleY = 0.08f;
        float kneeY;
        readonly BlobGroup trunk = new BlobGroup(0.055f), arm = new BlobGroup(0.03f), leg = new BlobGroup(0.035f), foot = new BlobGroup(0.03f), hand = new BlobGroup(0.012f), head = new BlobGroup(0.024f), nose = new BlobGroup(0.009f);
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

        void Sculpt()
        {
            float fat = Mathf.Max(0, S("build")), thin = Mathf.Max(0, -S("build")), mus = Mathf.Max(0, S("muscle")), belly = Mathf.Max(0, S("belly"));
            float girth = 1 + 0.38f * fat - 0.14f * thin;

            hipY = 0.93f * M("legLength", 0.12f);
            kneeY = AnkleY + (hipY - AnkleY) * 0.51f;
            float hipsY = hipY + 0.045f;
            spineY = hipsY + 0.105f; chestY = spineY + 0.165f;
            neckY = chestY + (female ? 0.215f : 0.235f);
            headY = neckY + 0.085f * M("neckLength", 0.4f);
            headScale = (female ? 1.09f : 1.1f) * M("headSize", 0.22f);
            shoulderX = (female ? 0.138f : 0.166f) * M("shoulders", 0.2f) + mus * 0.018f + fat * 0.014f;
            hipX = (female ? 0.093f : 0.092f) * M("hips", 0.12f) + fat * 0.012f;
            float shoulderY = neckY - 0.076f;
            shoulderR = V(shoulderX, shoulderY, -0.008f);
            armDir = armRot * Vector3.down;
            float armL = M("armLength", 0.16f);
            elbow = 0.27f * armL; wrist = elbow + 0.245f * armL;

            // Bones
            var bp = model.bindPos;
            for (int i = 0; i < Skeleton.Count; i++) model.bindRot[i] = Quaternion.identity;
            bp[(int)Bone.Hips] = V(0, hipsY, 0); bp[(int)Bone.Spine] = V(0, spineY, 0); bp[(int)Bone.Chest] = V(0, chestY, 0);
            bp[(int)Bone.Neck] = V(0, neckY, -0.012f); bp[(int)Bone.Head] = V(0, headY, 0);
            foreach (int s in new[] { -1, 1 })
            {
                int a = s < 0 ? (int)Bone.UpperArmL : (int)Bone.UpperArmR, l = s < 0 ? (int)Bone.ThighL : (int)Bone.ThighR;
                Vector3 Side(Vector3 v) => s < 0 ? Mir(v) : v;
                bp[a] = Side(shoulderR); bp[a + 1] = Side(shoulderR + armDir * elbow); bp[a + 2] = Side(shoulderR + armDir * wrist);
                for (int i = 0; i < 3; i++) model.bindRot[a + i] = MathX.Euler(0, 0, 45 * s);
                bp[l] = V(hipX * s, hipY, 0); bp[l + 1] = V(hipX * s, kneeY, 0.008f); bp[l + 2] = V(hipX * s, AnkleY, -0.012f);
                Seg(a, bp[a], bp[a + 1]); Seg(a + 1, bp[a + 1], bp[a + 2]); Seg(a + 2, bp[a + 2], bp[a + 2] + Side(armDir) * 0.15f);
                Seg(l, bp[l] + V(0, -0.03f, 0), bp[l + 1]); Seg(l + 1, bp[l + 1], bp[l + 2]); Seg(l + 2, bp[l + 2], V(hipX * s, 0.03f, 0.15f));
            }
            Seg((int)Bone.Hips, V(0, hipY, 0), V(0, spineY - 0.03f, 0)); Seg((int)Bone.Spine, V(0, spineY, 0), V(0, chestY - 0.03f, 0));
            Seg((int)Bone.Chest, V(0, chestY, 0), V(0, neckY - 0.06f, 0)); Seg((int)Bone.Neck, V(0, neckY - 0.01f, -0.01f), V(0, headY - 0.02f, 0));
            Seg((int)Bone.Head, V(0, headY + 0.05f, 0.01f), V(0, headY + 0.15f, 0));
            model.hipHeight = hipsY;
            model.scale = (female ? 0.94f : 1f) * M("height", 0.17f);
            model.height = (headY + 0.232f * headScale) * model.scale;

            // Trunk
            float chestW = (female ? 0.134f : 0.158f) * M("chest", female ? 0.06f : 0.13f) * (1 + 0.2f * fat - 0.1f * thin + 0.09f * mus);
            float waistW = (female ? 0.108f : 0.130f) * M("waist", 0.22f) * girth;
            float hipW = (female ? 0.158f : 0.146f) * M("hips", 0.2f) * (1 + 0.25f * fat - 0.1f * thin);
            float depth = 1 + 0.3f * fat - 0.12f * thin;
            trunk.Add(Blob.Ellipsoid(V(0, hipsY - 0.01f, -0.004f), V(hipW, 0.118f, 0.108f * depth)));
            trunk.Add(Blob.Ellipsoid(V(0, spineY + 0.055f, 0.002f), V(waistW, 0.14f, 0.088f * girth)));
            trunk.Add(Blob.Ellipsoid(V(0, chestY + 0.075f, -0.006f), V(chestW, 0.165f, (female ? 0.102f : 0.114f) * (1 + 0.16f * fat - 0.08f * thin))));
            if (belly + fat > 0.01f) trunk.Add(Blob.Ellipsoid(V(0, spineY + 0.015f, 0.035f + 0.05f * belly), V(waistW * 0.92f, 0.12f, 0.075f + 0.06f * belly + 0.03f * fat)));
            foreach (int s in new[] { -1, 1 })
            {
                trunk.Add(Blob.Ellipsoid(V(0.068f * s, hipY - 0.005f, -0.048f), V(0.078f, 0.082f, 0.072f) * (1 + 0.15f * fat)));
                if (female) trunk.Add(Blob.Ellipsoid(V(0.062f * s, chestY + 0.07f, 0.058f), V(0.062f, 0.064f, 0.056f) * M("chest", 0.2f) * (1 + 0.1f * fat)));
                else trunk.Add(Blob.Ellipsoid(V(0.066f * s, chestY + 0.092f, 0.055f), V(0.075f, 0.06f, 0.05f) * (1 + 0.12f * mus)));
                trunk.Add(Blob.Cone(V(0.03f * s, neckY + 0.03f, -0.02f), V(shoulderX * 0.82f * s, shoulderY + 0.012f, -0.012f), 0.030f + 0.012f * mus, 0.034f + 0.01f * mus));
            }
            float nr = (female ? 0.042f : 0.052f) * M("neckSize", 0.22f) * (1 + 0.14f * fat + 0.1f * mus);
            trunk.Add(Blob.Cone(V(0, neckY - 0.03f, -0.012f), V(0, headY + 0.03f, -0.004f), nr * 1.08f, nr));

            // Arms, along the bind direction
            float ar = (female ? 0.036f : 0.044f) * M("armSize", 0.3f) * (1 + 0.28f * fat - 0.14f * thin);
            Vector3 At(float along, float x = 0, float z = 0) => shoulderR + armRot * V(x, -along, z);
            arm.Add(Blob.Limb(At(0.01f), At(elbow), ar * 1.04f, ar * 0.9f, 0.003f + 0.012f * mus));
            arm.Add(Blob.Ball(At(0.03f, 0.002f), ar * 1.10f + 0.008f * mus));
            arm.Add(Blob.Limb(At(elbow), At(wrist), ar * 0.93f, ar * 0.62f, 0.006f + 0.004f * mus));
            float hs = M("handSize", 0.3f) * (female ? 0.92f : 1.02f);
            Vector3 Hand(float x, float y, float z) => At(wrist - y * hs, x * hs, z * hs);
            hand.Add(Blob.Cone(At(wrist - 0.05f), At(wrist + 0.01f), ar * 0.7f, ar * 0.6f));
            hand.Add(Blob.Ellipsoid(Hand(0, -0.048f, 0), V(0.0165f, 0.047f, 0.037f) * hs, V(0, 0, 45)));
            float[] fz = { 0.026f, 0.0088f, -0.0088f, -0.0255f }, fl = { 0.068f, 0.076f, 0.07f, 0.054f };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = Hand(0, -0.078f, fz[i] * 0.94f), b = Hand(-0.006f, -0.078f - fl[i] * 0.55f, fz[i] * 1.04f), c = Hand(-0.018f, -0.078f - fl[i], fz[i] * 1.02f);
                hand.Add(Blob.Cone(a, b, 0.0092f * hs, 0.0086f * hs)); hand.Add(Blob.Cone(b, c, 0.0086f * hs, 0.0072f * hs));
            }
            hand.Add(Blob.Cone(Hand(-0.004f, -0.022f, 0.024f), Hand(-0.012f, -0.056f, 0.047f), 0.0125f * hs, 0.0105f * hs));
            hand.Add(Blob.Cone(Hand(-0.012f, -0.056f, 0.047f), Hand(-0.02f, -0.083f, 0.05f), 0.0105f * hs, 0.0085f * hs));

            // Legs (right side)
            float lr = M("legSize", 0.25f) * (1 + 0.3f * fat - 0.13f * thin);
            leg.Add(Blob.Limb(V(hipX, hipY - 0.03f, -0.006f), V(hipX, kneeY, 0.004f), (female ? 0.079f : 0.077f) * lr, 0.052f * lr, 0.004f + 0.01f * mus));
            leg.Add(Blob.Limb(V(hipX, kneeY, 0.004f), V(hipX, AnkleY, -0.012f), 0.05f * lr, 0.034f * (0.6f + 0.4f * lr), 0.002f));
            leg.Add(Blob.Ellipsoid(V(hipX, kneeY - 0.12f, -0.026f), V(0.042f, 0.1f, 0.036f) * lr * (1 + 0.15f * mus)));
            float fs = M("footSize", 0.25f) * (female ? 0.92f : 1f);
            foot.Add(Blob.Cone(V(hipX, AnkleY + 0.03f, -0.012f), V(hipX, 0.045f, -0.008f), 0.034f, 0.036f * fs));
            foot.Add(Blob.Ellipsoid(V(hipX, 0.033f, -0.03f * fs), V(0.034f, 0.036f, 0.04f) * fs));
            foot.Add(Blob.Cone(V(hipX, 0.055f, 0.01f), V(hipX + 0.008f, 0.026f, 0.135f * fs), 0.036f * fs, 0.026f * fs));
            foot.Add(Blob.Ellipsoid(V(hipX + 0.006f, 0.022f, 0.125f * fs), V(0.044f, 0.024f, 0.05f) * fs));

            Head();

            // Joints blend by how close each bone's flesh is, so the radii have to follow the sliders too.
            void Girth(Bone b, float r) { segR[(int)b] = r; segR[(int)Skeleton.Mirror(b)] = r; }
            Girth(Bone.Hips, hipW * 0.68f); Girth(Bone.Spine, waistW * 0.77f); Girth(Bone.Chest, chestW * 0.73f); Girth(Bone.Neck, nr); Girth(Bone.Head, 0.085f * headScale);
            Girth(Bone.UpperArmR, ar * 1.02f); Girth(Bone.ForearmR, ar * 0.82f); Girth(Bone.HandR, 0.03f * hs);
            Girth(Bone.ThighR, 0.07f * lr); Girth(Bone.CalfR, 0.05f * lr); Girth(Bone.FootR, 0.04f * fs);
            foreach (var x in new[] { hand, foot, head, nose }) x.Close();
        }

        void Seg(int i, Vector3 a, Vector3 b) { segA[i] = a; segB[i] = b; }

        // Head blobs live in head space: origin at the head bone, before headScale.
        float eyeX, eyeY, noseY, mouthY;

        void Head()
        {
            float fw = M("faceWidth", 0.12f), jaw = M("jaw", 0.22f) * (female ? 0.9f : 1f), fat = Mathf.Max(0, S("build"));
            skullC = V(0, 0.128f, -0.014f); skullR = V(0.0775f * fw, 0.102f, 0.096f);
            eyeX = 0.0315f * fw * M("eyeSpacing", 0.17f); eyeY = 0.104f + 0.010f * S("eyeHeight");
            noseY = 0.066f + 0.008f * S("noseHeight"); mouthY = 0.036f + 0.007f * S("mouthHeight");
            head.Add(Blob.Ellipsoid(skullC, skullR));
            head.Add(Blob.Ellipsoid(V(0, 0.072f, 0.024f), V(0.0605f * fw * MathX.Lerp(1, jaw, 0.4f), 0.082f, 0.066f)));
            head.Add(Blob.Ellipsoid(V(0, 0.025f, 0.022f), V(0.049f * jaw * (1 + 0.16f * fat), 0.030f, 0.05f)));
            float chin = S("chin");
            head.Add(Blob.Ellipsoid(V(0, 0.0f - 0.006f * chin, 0.056f + 0.008f * chin), V((female ? 0.020f : 0.025f) * jaw, 0.018f + 0.004f * chin, 0.018f)));
            foreach (int s in new[] { -1, 1 })
            {
                head.Add(Blob.Ellipsoid(V(0.036f * fw * s, 0.070f, 0.055f), V(0.026f, 0.022f, 0.024f) * (1 + 0.3f * S("cheeks") + 0.12f * fat)));
                float es = M("earSize", 0.35f), pt = Mathf.Max(0, S("earPoint"));
                head.Add(Blob.Ellipsoid(V(0.0775f * fw * s, 0.094f + 0.006f * pt, -0.006f), V(0.009f, 0.0265f, 0.0165f) * es, V(8, -22 * s, -10 * s)));
                if (pt > 0.02f) head.Add(Blob.Cone(V(0.081f * fw * s, 0.105f, -0.012f), V((0.088f + 0.022f * pt) * s, 0.125f + 0.05f * pt * es, -0.03f - 0.012f * pt), 0.012f * es, 0.003f));
            }
            head.Add(Blob.Cone(V(-0.026f, 0.121f, 0.066f), V(0.026f, 0.121f, 0.066f), female ? 0.012f : 0.0155f, female ? 0.012f : 0.0155f));
            float ns = M("noseSize", 0.25f), tip = 0.099f + 0.010f * S("noseLength") + 0.004f * S("noseSize");
            nose.Add(Blob.Cone(V(0, eyeY + 0.006f, 0.0765f), V(0, noseY + 0.0055f, tip - 0.001f), 0.0058f * ns, (female ? 0.0074f : 0.0086f) * ns));
            foreach (int s in new[] { -1, 1 }) nose.Add(Blob.Ellipsoid(V(0.0078f * s * M("noseWidth", 0.45f) * ns, noseY + 0.0005f, 0.0875f), V(0.0062f, 0.0056f, 0.0085f) * ns));
            head.Add(Blob.Ellipsoid(V(0, mouthY, 0.078f), V(0.024f, 0.013f, 0.0125f)));
        }

        float HeadLocal(Vector3 q)
        {
            float d = Sdf.Union(head.Eval(q), nose.Eval(q), 0.009f);
            // Eye sockets
            var e = V(Mathf.Abs(q.x) - eyeX, q.y - eyeY, q.z - 0.0905f);
            return Sdf.Cut(d, e.magnitude - 0.0165f, 0.016f);
        }
        float HeadF(Vector3 p) => HeadLocal((p - V(0, headY, 0)) / headScale) * headScale;

        /// <summary>Keeps big thighs from melting into each other, so the legs can still move apart.</summary>
        float Apart(float d, Vector3 r, float half)
        {
            float gap = MathX.Lerp(half, -0.06f, MathX.Smooth(hipY - 0.13f, hipY - 0.07f, r.y)) - r.x;
            return gap < d - 0.012f ? d : Sdf.Both(d, gap, 0.012f);
        }

        // The body is symmetric, so limbs are only modelled on the right and points on the left are mirrored.
        static Vector3 R(Vector3 p) => p.x < 0 ? new Vector3(-p.x, p.y, p.z) : p;

        float SkinF(Vector3 p)
        {
            var r = R(p);
            float t = trunk.Eval(p);
            float limb = hand.Into(arm.Eval(r), r, 0.02f), low = Apart(leg.Eval(r), r, 0.012f);
            if (!foot.Far(r, low, 0.02f)) low = Sdf.Union(low, Mathf.Max(foot.Eval(r), -r.y), 0.02f);
            float d = Mathf.Min(Sdf.Union(t, limb, 0.034f), Sdf.Union(t, low, 0.045f));
            return p.y > headY - 0.12f ? Sdf.Union(d, HeadF(p), 0.028f) : d;
        }

        float NeckCut => headY - 0.04f;                 // where the body's mesh hands over to the head's finer one

        void Body()
        {
            float g = 0.0125f * detail, reach = Reach();
            var cover = Coverage();
            // Everything but the hands, and minus anything well inside clothing.
            var body = Sdf.Mesh(p => Mathf.Abs(p.x) > shoulderX + 0.15f ? Mathf.Max(SkinF(p), Vector3.Dot(R(p) - shoulderR, armDir) - wrist - 0.004f) : SkinF(p), V(-reach, -0.03f, -0.24f), V(reach, NeckCut + 0.033f, 0.3f), g);
            Cull(body, p => cover(p) < -0.007f);
            AddPart("Body", "skin", body, 0.35f);
        }

        void HeadSkin()
        {
            var m = Sdf.Mesh(SkinF, V(-0.15f * headScale, NeckCut - 0.03f, -0.15f * headScale), V(0.15f * headScale, headY + 0.27f * headScale, 0.16f * headScale), 0.0075f * detail);
            AddPart("Head", "skin", m, 0.35f);
        }

        void Hands() => AddPart("Hands", "skin", Mirrored(HandMesh(hand)), 0.35f);

        MeshData HandMesh(BlobGroup shape)
        {
            // Meshed in arm space so the grid lines up with the fingers.
            Vector3 origin = shoulderR + armDir * wrist;
            var h = Sdf.Mesh(q => Sdf.Union(arm.Eval(origin + armRot * q), shape.Eval(origin + armRot * q), 0.02f), V(-0.08f, -0.24f, -0.075f), V(0.05f, 0.016f, 0.09f), 0.0056f * detail);
            for (int i = 0; i < h.v.Count; i++) { h.v[i] = origin + armRot * h.v[i]; h.n[i] = armRot * h.n[i]; }
            return h;
        }

        /// <summary>Where something held sits in the right hand bone's space, before the character's own scale.</summary>
        public static Vector3 Palm(CharacterDef d) { var b = new CharacterBuilder(d, 1f); return V(-0.026f, -0.066f, 0.002f) * b.HandSize; }
        /// <summary>Where a cigarette's filter sits between the first two fingers of the right hand, in the hand bone's space.</summary>
        public static Vector3 Fingers(CharacterDef d) { var b = new CharacterBuilder(d, 1f); return V(-0.034f, -0.112f, 0.0172f) * b.HandSize; }
        float HandSize => M("handSize", 0.3f) * (female ? 0.92f : 1.02f);

        /// <summary>A replacement for the "Hands" part with one or both hands closed around something.</summary>
        public static SkinPart Grip(CharacterDef d, bool right, bool left, float detail = 1f)
        {
            var b = new CharacterBuilder(d, detail);
            b.Sculpt();
            var fist = b.Fist();
            var m = new MeshData();
            void Add(MeshData h, bool mirror)
            {
                int n = m.v.Count;
                for (int i = 0; i < h.v.Count; i++) { m.v.Add(mirror ? Mir(h.v[i]) : h.v[i]); m.n.Add(mirror ? Mir(h.n[i]) : h.n[i]); m.uv.Add(h.uv[i]); }
                for (int i = 0; i < h.t.Count; i += 3) { m.t.Add(h.t[i] + n); m.t.Add(h.t[mirror ? i + 2 : i + 1] + n); m.t.Add(h.t[mirror ? i + 1 : i + 2] + n); }
            }
            var open = right && left ? null : b.HandMesh(b.hand); var shut = b.HandMesh(fist);
            Add(right ? shut : open, false); Add(left ? shut : open, true);
            b.AddPart("Hands", "skin", m, 0.35f);
            return b.model.parts[0];
        }

        /// <summary>The hand with its fingers curled around a handle that runs along the hand's own Z.</summary>
        BlobGroup Fist()
        {
            float hs = HandSize, ar = segR[(int)Bone.UpperArmR] / 1.02f;
            var g = new BlobGroup(0.009f);
            Vector3 At(float x, float y, float z) => shoulderR + armRot * V(x * hs, -wrist + y * hs, z * hs);
            g.Add(Blob.Cone(shoulderR + armRot * V(0, 0.05f - wrist, 0), shoulderR + armRot * V(0, -0.01f - wrist, 0), ar * 0.7f, ar * 0.6f));
            g.Add(Blob.Ellipsoid(At(0.001f, -0.05f, 0), V(0.0175f, 0.046f, 0.038f) * hs, V(0, 0, 45)));
            float[] fz = { 0.028f, 0.0095f, -0.0095f, -0.0275f }, size = { 1f, 1.04f, 1f, 0.92f };
            for (int i = 0; i < 4; i++)
            {
                // Knuckle, along the front, back towards the palm, and the tip tucked in.
                float z = fz[i], r = 0.0098f * hs * size[i];
                Vector3 a = At(0.002f, -0.082f, z), b = At(-0.026f, -0.1f, z), c = At(-0.052f, -0.079f, z), d = At(-0.045f, -0.052f, z);
                g.Add(Blob.Cone(a, b, r * 1.04f, r)); g.Add(Blob.Cone(b, c, r, r * 0.96f)); g.Add(Blob.Cone(c, d, r * 0.96f, r * 0.85f));
            }
            // The thumb closes over the fingers from the other side.
            g.Add(Blob.Cone(At(-0.004f, -0.024f, 0.024f), At(-0.03f, -0.042f, 0.047f), 0.0128f * hs, 0.0112f * hs));
            g.Add(Blob.Cone(At(-0.03f, -0.042f, 0.047f), At(-0.055f, -0.066f, 0.04f), 0.0112f * hs, 0.0092f * hs));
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
            var m = Sdf.Mesh(s.field, V(hipX - 0.09f, -0.02f, -0.12f), V(hipX + 0.1f, s.maxY + 0.03f, 0.27f), 0.0105f * detail).Clip(s.cut, Hem);
            AddPart("Shoes", "shoes", Mirrored(m), 0.4f);
        }

        void Wear(string name, string slot, Garment w, float reach)
        {
            var m = Sdf.Mesh(w.field, V(-reach, w.minY - 0.04f, -0.4f), V(reach, w.maxY + 0.04f, 0.42f), 0.0125f * detail).Clip(w.cut, w.skirt ? 0.01f : Hem);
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
            float th = 0.009f, sleeve = Sleeve(def, style), hem = hipY + 0.03f, drape = 0.044f, collar = 0.077f, open = 0, skirtTo = 0, flare = 0;
            switch (style)
            {
                case "Tank top": th = 0.007f; collar = 0.084f; break;
                case "Hoodie": th = 0.02f; hem = hipY - 0.02f; drape = 0.055f; collar = 0.066f; break;
                case "Jacket": th = 0.02f; hem = hipY - 0.01f; open = 0.018f; break;
                case "Coat": th = 0.022f; open = 0.016f; skirtTo = kneeY + 0.05f; flare = 0.06f; break;
                case "Dress": skirtTo = kneeY + 0.02f; flare = 0.16f; collar = 0.082f; break;
                case "Robe": th = 0.02f; skirtTo = AnkleY + 0.03f; flare = 0.12f; break;
                case "Inner": th = 0.006f; break;
            }
            if (style != "Inner")
            {
                if (skirtTo > 0) skirtTo = Mathf.Clamp(skirtTo - 0.3f * S("hem"), 0.04f, hipY - 0.12f); else hem -= 0.12f * S("hem");
                th += Loose + 0.003f;
            }
            float sleeveAt = sleeve * wrist, sleeveTh = th * (sleeve > 0.6f ? 0.75f : 0.95f), neckTop = neckY + 0.065f, vDepth = chestY + 0.02f;
            var neckC = V(0, neckY + 0.032f, 0.012f);
            var flared = skirtTo > 0 ? SkirtField(spineY + 0.05f, skirtTo - 0.03f, flare, th) : null;
            Func<Vector3, float> skirt = null; if (flared != null) skirt = p => flared(p) + 12f * Sq(Mathf.Max(0, p.y - spineY + 0.01f));    // sinks under the bodice above the waist
            float hemF = skirtTo > 0 ? skirtTo : hem;
            bool legsUnder = hem < hipY;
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
                    if (overLegs) d = Sdf.Union(d, below.legs(R(p)) - 0.005f, 0.045f); else if (over) d = Sdf.Union(d, below.field(p) - 0.004f, 0.012f);
                    if (legsUnder) d = Sdf.Union(d, leg.Eval(R(p)) - th, 0.05f);
                    if (sleeve > 0) d = Sdf.Union(d, arm.Eval(R(p)) - sleeveTh, drape);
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
                    float c = Mathf.Max(hemF - p.y, Mathf.Max(p.y - neckTop, collar - (p - neckC).magnitude));
                    if (sleeve > 0) { if (arm.Eval(r) < trunk.Eval(p)) c = Mathf.Max(c, Vector3.Dot(r - shoulderR, armDir) - sleeveAt); }
                    else c = Mathf.Max(c, 0.064f - (r - shoulderR - V(0.026f, 0.004f, 0)).magnitude);
                    if (inner) c = Mathf.Max(c, Mathf.Abs(p.x) - 0.1f);          // only its front ever shows; the rest would poke out at the armpits
                    if (open > 0 && p.z > 0) c = Sdf.Both(c, open + 0.045f * MathX.Smooth(vDepth, neckY, p.y) - Mathf.Abs(p.x), 0.02f);      // open front with a V at the neck
                    return c;
                }
            };
        }

        static float Sq(float x) => x * x;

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
                float fold = 1 + 0.045f * below * Mathf.Cos(Mathf.Atan2(p.x, p.z) * 9);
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
            float th = 0.008f + Loose, legTh = 0.010f + 0.010f * (style == "Shorts" ? 1.2f : 0.6f) + 1.6f * Loose;
            Func<Vector3, float> legs = r => Apart(Mathf.Min(leg.Eval(r), Straight(r)) - legTh * (0.3f + 0.7f * MathX.Smooth(hipY - 0.05f, kneeY, r.y)), r, 0.0085f);
            return new Garment { minY = cut, maxY = waist, legs = legs, cut = p => Mathf.Max(cut - p.y, p.y - waist), field = p => Sdf.Union(trunk.Eval(p) - th, legs(R(p)), 0.04f) };
        }

        /// <summary>Trouser legs fall straighter than the calf does.</summary>
        float Straight(Vector3 r)
        {
            if (r.y > kneeY + 0.02f) return 1f;
            float x = r.x - hipX, z = r.z + 0.01f;
            return Mathf.Max(Mathf.Sqrt(x * x + z * z) - 0.047f, r.y - kneeY);
        }

        Garment Shoes(string style)
        {
            bool boots = style == "Boots";
            float top = boots ? AnkleY + (kneeY - AnkleY) * 0.55f : AnkleY + 0.012f, th = boots ? 0.013f : 0.0105f;
            return new Garment
            {
                minY = 0, maxY = top, cut = p => p.y - top + (boots ? 0 : 0.12f * p.z),
                field = p =>
                {
                    var r = R(p);
                    float d = Sdf.Union(foot.Eval(r), boots ? Mathf.Min(leg.Eval(r), Straight(r)) : leg.Eval(r), 0.02f);
                    d -= th + 0.004f * MathX.Smooth(0.03f, 0.0f, r.y);          // slightly wider sole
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
            f.eyeR = 0.0172f * M("eyeSize", 0.28f) * (female ? 1.06f : 1f);
            f.eye = V(eyeX, eyeY, FrontZ(eyeX, eyeY) - f.eyeR * 0.60f);
            f.eyeTilt = 10f * S("eyeTilt") + (female ? 4f : 0f);
            f.lash = 0.5f + 0.5f * S("lashes");
            f.mouthY = mouthY; f.mouthW = 0.0215f * M("mouthWidth", 0.3f); f.lip = (female ? 0.0046f : 0.0034f) * M("lips", 0.6f);
            f.surfX = 0.042f; f.surfY0 = mouthY - 0.03f; f.surfY1 = mouthY + 0.024f;
            f.surface = new float[FaceModel.SurfNx * FaceModel.SurfNy];
            for (int j = 0; j < FaceModel.SurfNy; j++)
                for (int i = 0; i < FaceModel.SurfNx; i++)
                    f.surface[i + FaceModel.SurfNx * j] = FrontZ(f.surfX * i / (FaceModel.SurfNx - 1), MathX.Lerp(f.surfY0, f.surfY1, j / (float)(FaceModel.SurfNy - 1)));

            // Brow: a soft tapered strip lying on the forehead.
            float by = eyeY + f.eyeR * 1.05f + 0.0065f + 0.006f * S("browHeight"), bt = (female ? 0.0026f : 0.0038f) * M("browSize", 0.6f), bw = 0.0195f;
            f.browPos = V(eyeX + 0.001f, by, FrontZ(eyeX, by));
            f.browAngle = 9f * S("browAngle");
            f.brow = new MeshData();
            const int seg = 10, ring = 8;
            Vector3 P(int i, int k)
            {
                float t = i / (float)seg, x = MathX.Lerp(-bw, bw, t), a = 2 * Mathf.PI * k / ring;
                float arch = 0.0042f * Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) - 0.0025f * t, thick = bt * Mathf.Sqrt(Mathf.Max(0.02f, Mathf.Sin(Mathf.Clamp01(0.12f + 0.88f * t) * Mathf.PI))) * (1.15f - 0.45f * t);
                float y = arch + Mathf.Sin(a) * thick;
                return V(x, y, FrontZ(f.browPos.x + x, by + arch) - f.browPos.z + 0.0012f + Mathf.Cos(a) * thick * 0.75f);
            }
            for (int i = 0; i < seg; i++) for (int k = 0; k < ring; k++) f.brow.Quad(P(i, k), P(i + 1, k), P(i + 1, k + 1), P(i, k + 1));
            for (int k = 1; k + 1 < ring; k++) { f.brow.Tri(P(0, 0), P(0, k), P(0, k + 1)); f.brow.Tri(P(seg, 0), P(seg, k + 1), P(seg, k)); }
            f.brow.Outward().Smooth(180);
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

        void HairPart(string style, float vol, float len, bool hat)
        {
            var extra = new BlobGroup(0.022f);
            float off = 0.012f * vol, strands = 0.0022f, freq = 15, lineY = 0.176f, back = 0.035f, slope = 0.62f;
            Vector3 lo = V(-0.14f, -0.02f, -0.17f), hi = V(0.14f, 0.27f, 0.12f);
            bool sides = false;       // hair that hangs in front of the ears
            switch (style)
            {
                case "Buzz cut": off = 0.0042f; strands = 0; break;
                case "Short": off = 0.0125f * vol; extra.Add(Blob.Ellipsoid(V(0, 0.205f, 0.02f), V(0.062f, 0.026f * vol, 0.072f))); break;
                case "Side part":
                    off = 0.011f * vol;
                    extra.Add(Blob.Ellipsoid(V(0.018f, 0.212f, 0.028f), V(0.064f, 0.024f * vol, 0.066f), V(6, 0, -12)));
                    extra.Add(Blob.Cone(V(-0.034f, 0.208f, 0.062f), V(0.06f, 0.19f, 0.066f), 0.013f * vol, 0.017f * vol));
                    break;
                case "Spiky":
                    off = 0.009f;
                    for (int i = 0; i < 26; i++)
                    {
                        float a = i * 2.39996f, y = 1 - i / 25f * 0.95f, r = Mathf.Sqrt(Mathf.Max(0, 1 - y * y));
                        var n = V(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                        if (n.z > 0.55f && n.y < 0.45f) continue;
                        var b = skullC + V(n.x * skullR.x, n.y * skullR.y, n.z * skullR.z);
                        extra.Add(Blob.Cone(b, b + (n + V(0, 0.35f, 0.1f)).normalized * 0.05f * vol * (1 + 0.5f * len), 0.017f, 0.003f));
                    }
                    extra.k = 0.012f; hi.y = 0.32f; lo.z = -0.2f; strands = 0;
                    break;
                case "Mohawk":
                    off = 0.0035f; strands = 0; extra.k = 0.014f; hi.y = 0.34f; lo.z = -0.2f;
                    for (int i = 0; i < 9; i++)
                    {
                        float a = MathX.Lerp(62, -48, i / 8f) * MathX.Deg;
                        var n = V(0, Mathf.Cos(a), Mathf.Sin(a)); var b = skullC + V(0, n.y * skullR.y, n.z * skullR.z);
                        extra.Add(Blob.Cone(b, b + (n + V(0, 0.15f, 0)).normalized * 0.062f * vol * (1 + 0.5f * len), 0.017f, 0.006f));
                    }
                    break;
                case "Curly": off = 0.022f * vol; strands = 0; lo = V(-0.16f, -0.02f, -0.19f); hi = V(0.16f, 0.3f, 0.14f); lineY = 0.17f; back = 0.02f; break;
                case "Afro": off = 0.06f * vol; strands = 0; lo = V(-0.24f, -0.03f, -0.26f); hi = V(0.24f, 0.37f, 0.18f); lineY = 0.172f; back = 0.03f; slope = 0.45f; break;
                case "Bob":
                    off = 0.016f * vol; back = -0.01f - 0.03f * len; sides = true;
                    extra.Add(Blob.Ellipsoid(V(0, 0.07f, -0.05f), V(0.088f * (0.9f + 0.1f * vol), 0.085f + 0.03f * len, 0.062f)));
                    foreach (int s in new[] { -1, 1 }) extra.Add(Blob.Cone(V(0.068f * s, 0.15f, 0.028f), V(0.074f * s, 0.015f - 0.03f * len, 0.022f), 0.02f * vol, 0.017f * vol));
                    lo.y = -0.08f; break;
                case "Long": case "Wavy":
                {
                    off = 0.015f * vol; sides = true;
                    float bottom = -0.13f - 0.13f * len; back = bottom;
                    extra.Add(Blob.Cone(V(0, 0.09f, -0.055f), V(0, bottom + 0.03f, -0.085f), 0.07f, 0.05f));
                    foreach (int s in new[] { -1, 1 })
                    {
                        extra.Add(Blob.Cone(V(0.066f * s, 0.155f, 0.026f), V(0.078f * s, 0.02f, -0.004f), 0.019f * vol, 0.02f * vol));
                        extra.Add(Blob.Cone(V(0.05f * s, 0.05f, -0.055f), V(0.062f * s, bottom + 0.03f, -0.07f), 0.04f * vol, 0.032f * vol));
                    }
                    strands = style == "Wavy" ? 0.004f : 0.0026f; lo = V(-0.16f, bottom - 0.03f, -0.19f);
                    break;
                }
                case "Ponytail":
                {
                    off = 0.0095f * vol; float drop = 0.14f + 0.09f * len;
                    extra.Add(Blob.Ball(V(0, 0.172f, -0.118f), 0.02f));
                    extra.Add(Blob.Cone(V(0, 0.172f, -0.12f), V(0, 0.12f, -0.158f), 0.018f, 0.028f * vol));
                    extra.Add(Blob.Cone(V(0, 0.12f, -0.158f), V(0, 0.12f - drop, -0.15f), 0.028f * vol, 0.009f));
                    lo = V(-0.13f, 0.12f - drop - 0.03f, -0.22f); break;
                }
                case "Pigtails":
                    off = 0.0095f * vol; lo = V(-0.2f, -0.12f - 0.08f * len, -0.17f); hi.x = 0.2f;
                    foreach (int s in new[] { -1, 1 })
                    {
                        extra.Add(Blob.Ball(V(0.088f * s, 0.15f, -0.04f), 0.017f));
                        extra.Add(Blob.Cone(V(0.09f * s, 0.15f, -0.04f), V(0.128f * s, 0.09f, -0.045f), 0.016f, 0.026f * vol));
                        extra.Add(Blob.Cone(V(0.128f * s, 0.09f, -0.045f), V(0.118f * s, -0.06f - 0.08f * len, -0.03f), 0.026f * vol, 0.008f));
                    }
                    break;
                case "Bun":
                    off = 0.0095f * vol; extra.Add(Blob.Ball(V(0, 0.222f, -0.082f), 0.036f * vol)); lo.z = -0.18f; hi.y = 0.31f; break;
            }
            float floor = back;
            var nf = V(0, -slope, 1).normalized;
            var h0 = V(0, lineY, skullC.z + Mathf.Sqrt(Mathf.Max(0, 1 - Sq((lineY - skullC.y) / skullR.y))) * skullR.z);
            bool curly = style == "Curly" || style == "Afro", bangs = style == "Bob";
            float lump = style == "Afro" ? 0.008f : 0.0085f, lf = style == "Afro" ? 42 : 48;
            if (hat) { hi.y = Mathf.Min(hi.y, 0.27f); }

            Func<Vector3, float> field = q =>
            {
                float cap = Skull(q, off);
                // Hairline: everything in front of a slanted plane is face.
                float line = Vector3.Dot(q - h0, nf) + 0.010f * Mathf.Cos(q.x * 60) * (bangs ? 0 : 1);
                if (bangs) line = Mathf.Max(line - 0.02f, 0.142f + 0.006f * Mathf.Cos(q.x * 190) - q.y - (q.z < 0.03f ? 1f : 0f));
                cap = Sdf.Both(cap, line, 0.012f);
                cap = Sdf.Both(cap, floor * 0.6f + 0.012f - q.y, 0.01f);
                float ear = Mathf.Max((V((Mathf.Abs(q.x) - skullR.x - 0.004f) * 0.6f, q.y - 0.090f, q.z + 0.002f)).magnitude - 0.032f, 0);
                if (!sides && !curly) cap = Sdf.Cut(cap, V((Mathf.Abs(q.x) - skullR.x) * 0.5f, (q.y - 0.088f) * 0.85f, q.z - 0.004f).magnitude - 0.030f, 0.01f);
                float d = Sdf.Union(cap, extra.Eval(q), extra.k);
                if (sides)   // keep the face clear
                    d = Sdf.Cut(d, V(q.x / 0.066f, (q.y - 0.06f) / 0.105f, (q.z - 0.085f) / 0.075f).magnitude * 0.066f - 0.066f, 0.008f);
                if (sides && bangs) d = Sdf.Union(d, Mathf.Max(Skull(q, off + 0.002f), Mathf.Max(0.142f + 0.004f * Mathf.Cos(q.x * 190) - q.y, 0.02f - q.z)), 0.006f);
                if (strands > 0)
                {
                    float a = Mathf.Atan2(q.x, -(q.z - 0.05f));
                    float wave = style == "Wavy" ? 1.6f * Mathf.Sin(q.y * 42 + Mathf.Abs(q.x) * 20) : 0.35f * Mathf.Sin(q.y * 30);
                    d += strands * Mathf.Sin(a * freq + wave);
                }
                if (curly) d -= lump * (2 * MathX.Noise(q.x * lf + 9, q.y * lf + 3, q.z * lf + 5) - 0.8f);
                if (hat) d = Sdf.Both(d, q.y - 0.158f - 0.25f * -q.z, 0.004f);       // squash hair under a hat
                return d;
            };
            AddHead("Hair", "hair", field, lo, hi, style == "Afro" ? 0.0095f : 0.0072f, 0.35f);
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
                    float d = skin(q) - th;
                    float topLine = goatee ? mouthY - 0.004f : mouthY + 0.004f + 22f * q.x * q.x * (Mathf.Abs(q.x) > 0.02f ? 1.1f : 0.5f);
                    d = Sdf.Both(d, q.y - Mathf.Min(topLine, 0.088f), 0.006f);
                    if (goatee) d = Sdf.Both(d, Mathf.Abs(q.x) - 0.019f, 0.006f);
                    d = Sdf.Both(d, 0.004f - q.z + (goatee ? 0.03f : 0), 0.008f);
                    d = Sdf.Cut(d, V(q.x / 1.5f, q.y - mouthY, (q.z - 0.09f) * 0.4f).magnitude - 0.0125f, 0.004f);
                    if (longB) d = Sdf.Union(d, Blob.Cone(V(0, -0.005f, 0.055f), V(0, -0.115f, 0.062f), 0.034f, 0.010f).Eval(q), 0.02f);
                    d += 0.0012f * Mathf.Sin(q.x * 420 + 3 * Mathf.Sin(q.y * 60));
                    return Sdf.Union(d, stache(q), 0.006f);
                };
                if (longB) lo.y = -0.15f;
            }
            AddHead("Beard", "hair", f, lo, hi, 0.0062f, 0.3f);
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
            Func<Vector3, float> f; Vector3 lo = V(-0.16f, 0.1f, -0.18f), hi = V(0.16f, 0.3f, 0.2f); float cell = 0.0072f; string slot = "hat"; float smooth = 0.15f, metal = 0;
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
                        float brim = Mathf.Max(V(q.x / 0.072f, 0, (q.z - 0.085f) / 0.078f).magnitude * 0.072f - 0.072f, Mathf.Abs(q.y - baseY - 0.004f + 5f * q.x * q.x + 0.12f * (q.z - 0.08f)) - 0.0035f);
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
                    lo = V(-0.21f, 0.1f, -0.22f); hi = V(0.21f, baseY + crown + 0.06f, 0.2f); cell = 0.0072f;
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
                    smooth = 0.75f; metal = 0.6f; hi.y = 0.28f; cell = 0.0065f; break;
                case "Space helmet":
                    // A round shell, open at the face, with a thick rim and a collar that locks onto the suit.
                    f = q =>
                    {
                        float ball = (q - V(0, 0.118f, -0.004f)).magnitude - 0.162f, face = (Mathf.Pow(Mathf.Pow(Mathf.Abs(q.x) / 0.108f, 3) + Mathf.Pow(Mathf.Abs(q.y - 0.112f) / 0.083f, 3), 1 / 3f) - 1) * 0.08f;
                        float d = Mathf.Max(Mathf.Max(Mathf.Abs(ball) - 0.0065f, -0.03f - q.y), Mathf.Min(q.z, -face));
                        if (q.z > 0) d = Sdf.Union(d, V(face, ball, 0).magnitude - 0.0095f, 0.004f);
                        return Sdf.Union(d, V(V(q.x, 0, q.z + 0.006f).magnitude - 0.108f, (q.y + 0.036f) * 0.8f, 0).magnitude - 0.019f, 0.006f);
                    };
                    lo = V(-0.185f, -0.075f, -0.185f); hi = V(0.185f, 0.3f, 0.185f); smooth = 0.75f; break;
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
            float ey = eyeY - 0.001f, fz = FrontZ(0, eyeY) + 0.0045f, side = skullR.x + 0.007f, r = 0.0205f * M("eyeSize", 0.12f), ex = Mathf.Max(eyeX, r + 0.004f);
            bool patch = g == "Eyepatch", sun = g == "Sunglasses";
            Func<Vector3, float> f = q =>
            {
                if (patch)
                {
                    float z0 = FrontZ(0, eyeY) + 0.002f;
                    float eye = V((q.x - ex) / 1.1f, q.y - ey, (q.z - z0 + 14f * Sq(q.x)) * 2.4f).magnitude - r * 0.95f;
                    float strap = Mathf.Max(Mathf.Abs(Skull(q, 0.014f)) - 0.003f, Mathf.Abs(q.y - ey - 0.012f - 0.35f * (q.x - ex)) - 0.0035f);
                    return Mathf.Min(eye, q.z > 0.075f && Mathf.Abs(q.x) < 0.06f ? Mathf.Max(strap, 0.0f) + 0.004f * 0 : strap);
                }
                float x = Mathf.Abs(q.x), bend = fz - 4.5f * x * x, dz = q.z - bend;
                float ring = Mathf.Pow(Mathf.Pow(Mathf.Abs(x - ex) / 1.12f, 2.6f) + Mathf.Pow(Mathf.Abs(q.y - ey), 2.6f), 1 / 2.6f) - r;
                float d = sun ? Mathf.Max(ring, Mathf.Abs(dz) - 0.0016f) : V(ring, dz, 0).magnitude - 0.0019f;
                if (sun) d = Mathf.Min(d, V(ring, dz, 0).magnitude - 0.0022f);
                float bridge = Mathf.Max(V(q.y - ey - 0.005f, dz, 0).magnitude - 0.002f, x - (ex - r * 1.05f));
                float hinge = fz - 4.5f * Sq(ex + r), t = Mathf.Clamp01((hinge - q.z) / (hinge + 0.012f));
                float temple = Mathf.Max(V(x - MathX.Lerp(ex + r * 1.08f, side, Mathf.Sqrt(t)), q.y - ey - 0.005f, 0).magnitude - 0.002f, Mathf.Max(q.z - hinge, -0.012f - q.z));
                return Mathf.Min(d, Mathf.Min(bridge, temple));
            };
            AddHead("Glasses", "glasses", f, V(-0.11f, 0.05f, patch ? -0.14f : -0.03f), V(0.11f, 0.17f, 0.125f), 0.0032f, 0.8f, sun ? 0.2f : 0.1f);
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
            m.weights = new BoneWeight[m.v.Count];
            System.Threading.Tasks.Parallel.For(0, m.v.Count, i =>
            {
                var p = m.v[i];
                bool cloth = skirt && p.y < hipY + 0.13f && Mathf.Abs(p.x) < hipX + 0.3f && !OnArm(p);
                m.weights[i] = !cloth ? Weigh(p) : p.y < hipY + 0.03f ? SkirtWeight(p) : Settle(Weigh(p), MathX.Smooth(hipY + 0.13f, hipY + 0.03f, p.y));
            });
            if (m.t.Count > 0) lock (model.parts) model.parts.Add(new SkinPart { name = name, slot = slot, mesh = m, smooth = smooth });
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
