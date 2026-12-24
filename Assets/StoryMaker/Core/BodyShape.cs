using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// The anatomy. Trunk, arms, legs and face are drawn by their outlines from real proportions (a figure about seven and a half heads tall),
    /// then muscles, bones and folds go on top. Clothes only follow the outlines, so they hang over the muscles instead of clinging to them.
    /// </summary>
    public sealed partial class CharacterBuilder
    {
        readonly BlobGroup trunk = new BlobGroup(0.045f), arm = new BlobGroup(0.02f), leg = new BlobGroup(0.03f), foot = new BlobGroup(0.025f), toes = new BlobGroup(0.004f), toeBox = new BlobGroup(0.02f), hand = new BlobGroup(0.009f), bridge = new BlobGroup(0.05f), hang = new BlobGroup(0.04f);
        readonly BlobGroup torsoFlesh = new BlobGroup(0.02f), limbFlesh = new BlobGroup(0.018f);           // muscles and bones, only on bare skin
        readonly Creases torsoLines = new Creases(), limbLines = new Creases();
        static readonly int[] Sides = { -1, 1 };

        /// <summary>Reads a table of outlines, with every number changed the way the sliders ask.</summary>
        static float[,] Rows(float[,] t, float lift, System.Func<float, Vector4> grow)
        {
            int n = t.GetLength(0); var o = new float[n, 5];
            for (int i = 0; i < n; i++)
            {
                var g = grow(t[i, 0]); bool even = t.GetLength(1) == 4;                       // trunk rows are the same on both sides
                o[i, 0] = t[i, 0] + lift; o[i, 1] = t[i, 1] * g.x; o[i, 2] = (even ? t[i, 1] : t[i, 2]) * g.y; o[i, 3] = t[i, even ? 2 : 3] * g.z; o[i, 4] = t[i, even ? 3 : 4] * g.w;
            }
            return o;
        }

        // Height above the hip bone, half width, front, back.
        static readonly float[,] MaleTrunk =
        {
            { -0.115f, 0.060f, 0.040f, 0.060f }, { -0.080f, 0.110f, 0.066f, 0.088f }, { -0.035f, 0.148f, 0.088f, 0.099f }, { 0.015f, 0.158f, 0.096f, 0.095f }, { 0.065f, 0.151f, 0.098f, 0.084f }, { 0.115f, 0.1395f, 0.097f, 0.077f },
            { 0.165f, 0.1415f, 0.099f, 0.079f }, { 0.215f, 0.151f, 0.104f, 0.090f }, { 0.270f, 0.161f, 0.110f, 0.104f }, { 0.325f, 0.172f, 0.112f, 0.115f }, { 0.375f, 0.164f, 0.102f, 0.118f }, { 0.420f, 0.142f, 0.081f, 0.110f },
            { 0.455f, 0.106f, 0.060f, 0.096f }, { 0.490f, 0.072f, 0.045f, 0.080f },
        };
        // The female figure is measured from an artist's anatomical figure: waist high and narrow, hips widest at the top of the thigh, level collarbones.
        static readonly float[,] FemaleTrunk =
        {
            { -0.115f, 0.060f, 0.040f, 0.060f }, { -0.080f, 0.114f, 0.062f, 0.086f }, { -0.040f, 0.151f, 0.083f, 0.099f }, { 0.005f, 0.1595f, 0.091f, 0.098f }, { 0.050f, 0.159f, 0.090f, 0.085f }, { 0.095f, 0.144f, 0.085f, 0.072f },
            { 0.140f, 0.123f, 0.082f, 0.068f }, { 0.185f, 0.120f, 0.083f, 0.073f }, { 0.235f, 0.130f, 0.087f, 0.085f }, { 0.285f, 0.142f, 0.089f, 0.095f }, { 0.335f, 0.145f, 0.084f, 0.099f }, { 0.380f, 0.138f, 0.071f, 0.094f },
            { 0.425f, 0.112f, 0.054f, 0.082f }, { 0.460f, 0.066f, 0.042f, 0.067f },
        };
        // How far down the arm (upper arm 0-1, forearm 1-2), then outer, inner, front, back.
        static readonly float[,] Arms =
        {
            { 0.00f, 0.0480f, 0.0470f, 0.0490f, 0.0490f }, { 0.18f, 0.0500f, 0.0440f, 0.0475f, 0.0500f }, { 0.36f, 0.0455f, 0.0440f, 0.0480f, 0.0500f }, { 0.55f, 0.0420f, 0.0440f, 0.0500f, 0.0480f }, { 0.75f, 0.0395f, 0.0425f, 0.0470f, 0.0440f }, { 0.92f, 0.0385f, 0.0395f, 0.0390f, 0.0400f },
            { 1.04f, 0.0420f, 0.0400f, 0.0385f, 0.0395f }, { 1.18f, 0.0455f, 0.0400f, 0.0410f, 0.0385f }, { 1.36f, 0.0425f, 0.0370f, 0.0400f, 0.0365f }, { 1.58f, 0.0325f, 0.0295f, 0.0345f, 0.0315f }, { 1.80f, 0.0235f, 0.0220f, 0.0295f, 0.0275f }, { 2.00f, 0.0205f, 0.0195f, 0.0285f, 0.0270f },
        };
        static readonly float[,] FemaleArms =
        {
            { 0.00f, 0.0420f, 0.0400f, 0.0400f, 0.0410f }, { 0.18f, 0.0435f, 0.0390f, 0.0385f, 0.0410f }, { 0.36f, 0.0400f, 0.0390f, 0.0390f, 0.0410f }, { 0.55f, 0.0375f, 0.0385f, 0.0395f, 0.0390f }, { 0.75f, 0.0375f, 0.0385f, 0.0375f, 0.0365f }, { 0.92f, 0.0445f, 0.0400f, 0.0335f, 0.0345f },
            { 1.04f, 0.0505f, 0.0415f, 0.0335f, 0.0345f }, { 1.18f, 0.0520f, 0.0410f, 0.0350f, 0.0335f }, { 1.36f, 0.0445f, 0.0365f, 0.0350f, 0.0330f }, { 1.58f, 0.0290f, 0.0275f, 0.0325f, 0.0305f }, { 1.80f, 0.0210f, 0.0205f, 0.0295f, 0.0280f }, { 2.00f, 0.0185f, 0.0180f, 0.0280f, 0.0270f },
        };
        // How far down the leg (thigh 0-1, shin 1-2), then outer, inner, front, back.
        static readonly float[,] Legs =
        {
            { 0.00f, 0.0700f, 0.0600f, 0.0700f, 0.0740f }, { 0.16f, 0.0800f, 0.0740f, 0.0820f, 0.0830f }, { 0.34f, 0.0800f, 0.0750f, 0.0850f, 0.0810f }, { 0.54f, 0.0725f, 0.0670f, 0.0800f, 0.0720f }, { 0.74f, 0.0630f, 0.0590f, 0.0690f, 0.0630f }, { 0.90f, 0.0555f, 0.0560f, 0.0590f, 0.0560f },
            { 1.01f, 0.0515f, 0.0520f, 0.0560f, 0.0510f }, { 1.10f, 0.0500f, 0.0500f, 0.0500f, 0.0530f }, { 1.22f, 0.0575f, 0.0540f, 0.0450f, 0.0660f }, { 1.36f, 0.0590f, 0.0570f, 0.0420f, 0.0720f }, { 1.52f, 0.0495f, 0.0505f, 0.0385f, 0.0630f }, { 1.70f, 0.0355f, 0.0365f, 0.0325f, 0.0440f },
            { 1.86f, 0.0275f, 0.0285f, 0.0290f, 0.0340f }, { 2.00f, 0.0280f, 0.0290f, 0.0320f, 0.0350f },
        };
        static readonly float[,] FemaleLegs =
        {
            { 0.00f, 0.0850f, 0.0630f, 0.0735f, 0.0777f }, { 0.16f, 0.0990f, 0.0777f, 0.0861f, 0.0872f }, { 0.34f, 0.0915f, 0.0800f, 0.0893f, 0.0851f }, { 0.44f, 0.0820f, 0.0735f, 0.0875f, 0.0800f }, { 0.54f, 0.0735f, 0.0690f, 0.0830f, 0.0750f }, { 0.64f, 0.0660f, 0.0680f, 0.0775f, 0.0700f },
            { 0.74f, 0.0590f, 0.0690f, 0.0715f, 0.0650f }, { 0.84f, 0.0550f, 0.0695f, 0.0665f, 0.0605f }, { 0.94f, 0.0545f, 0.0605f, 0.0605f, 0.0550f }, { 1.04f, 0.0590f, 0.0480f, 0.0540f, 0.0510f }, { 1.16f, 0.0650f, 0.0430f, 0.0455f, 0.0580f }, { 1.27f, 0.0690f, 0.0465f, 0.0420f, 0.0660f },
            { 1.39f, 0.0650f, 0.0480f, 0.0395f, 0.0660f }, { 1.50f, 0.0565f, 0.0410f, 0.0375f, 0.0595f }, { 1.62f, 0.0465f, 0.0355f, 0.0345f, 0.0490f }, { 1.74f, 0.0375f, 0.0330f, 0.0310f, 0.0390f }, { 1.86f, 0.0290f, 0.0305f, 0.0285f, 0.0325f }, { 2.00f, 0.0290f, 0.0310f, 0.0310f, 0.0335f },
        };

        void Sculpt()
        {
            float fat = Mathf.Max(0, S("build")), thin = Mathf.Max(0, -S("build")), mus = Mathf.Max(0, S("muscle")), weak = Mathf.Max(0, -S("muscle")), belly = Mathf.Max(0, S("belly"));
            float tone = Mathf.Clamp((female ? 0.55f : 0.55f) + 0.80f * mus - 0.4f * weak + 0.12f * thin - 0.7f * fat - 0.25f * belly, 0.05f, 1.4f);     // how clearly the muscles show

            hipY = 0.93f * M("legLength", 0.12f);
            kneeY = AnkleY + (hipY - AnkleY) * (female ? 0.465f : 0.505f);
            hipsY = hipY + 0.045f;
            spineY = hipsY + 0.105f; chestY = spineY + 0.165f;
            neckY = chestY + (female ? 0.220f : 0.240f);
            headY = neckY + 0.082f * M("neckLength", 0.4f);
            headScale = (female ? 1.05f : 1.045f) * M("headSize", 0.22f);
            shoulderX = (female ? 0.152f : 0.178f) * M("shoulders", 0.17f) + mus * 0.012f + fat * 0.012f;
            hipX = (female ? 0.092f : 0.091f) * M("hips", 0.12f) + fat * 0.012f;
            float shoulderY = neckY - (female ? 0.050f : 0.064f);
            shoulderR = V(shoulderX, shoulderY, -0.012f);
            armDir = armRot * Vector3.down;
            float armL = M("armLength", 0.16f);
            elbow = 0.285f * armL; wrist = elbow + 0.250f * armL;

            // Bones
            var bp = model.bindPos;
            for (int i = 0; i < Skeleton.Count; i++) model.bindRot[i] = Quaternion.identity;
            bp[(int)Bone.Hips] = V(0, hipsY, 0); bp[(int)Bone.Spine] = V(0, spineY, 0); bp[(int)Bone.Chest] = V(0, chestY, 0);
            bp[(int)Bone.Neck] = V(0, neckY, -0.020f); bp[(int)Bone.Head] = V(0, headY, 0);
            foreach (int s in Sides)
            {
                int a = s < 0 ? (int)Bone.UpperArmL : (int)Bone.UpperArmR, l = s < 0 ? (int)Bone.ThighL : (int)Bone.ThighR;
                Vector3 Side(Vector3 v) => s < 0 ? Mir(v) : v;
                bp[a] = Side(shoulderR); bp[a + 1] = Side(shoulderR + armDir * elbow); bp[a + 2] = Side(shoulderR + armDir * wrist);
                for (int i = 0; i < 3; i++) model.bindRot[a + i] = MathX.Euler(0, 0, 45 * s);
                bp[l] = V(hipX * s, hipY, 0); bp[l + 1] = V(hipX * s, kneeY, 0.002f); bp[l + 2] = V(hipX * s, AnkleY, -0.012f);
                Seg(a, bp[a], bp[a + 1]); Seg(a + 1, bp[a + 1], bp[a + 2]); Seg(a + 2, bp[a + 2], bp[a + 2] + Side(armDir) * 0.15f);
                Seg(l, bp[l] + V(0, -0.03f, 0), bp[l + 1]); Seg(l + 1, bp[l + 1], bp[l + 2]); Seg(l + 2, bp[l + 2], V(hipX * s, 0.03f, 0.15f));
            }
            Seg((int)Bone.Hips, V(0, hipY, 0), V(0, spineY - 0.03f, 0)); Seg((int)Bone.Spine, V(0, spineY, 0), V(0, chestY - 0.03f, 0));
            Seg((int)Bone.Chest, V(0, chestY, 0), V(0, neckY - 0.06f, 0)); Seg((int)Bone.Neck, V(0, neckY - 0.01f, -0.02f), V(0, headY - 0.01f, -0.006f));
            Seg((int)Bone.Head, V(0, headY + 0.055f, 0.01f), V(0, headY + 0.15f, 0));
            model.hipHeight = hipsY;
            model.scale = (female ? 0.94f : 1f) * M("height", 0.17f);
            model.height = (headY + 0.2275f * headScale) * model.scale;

            // ---- Trunk ----

            float hipK = M("hips", 0.17f) * (1 + 0.22f * fat - 0.08f * thin), waistK = M("waist", 0.2f) * (1 + 0.36f * fat - 0.1f * thin), chestK = M("chest", female ? 0.04f : 0.09f) * (1 + 0.17f * fat - 0.08f * thin + 0.08f * mus - 0.04f * weak), topK = M("shoulders", 0.14f) * (1 + 0.1f * fat + 0.04f * mus);
            float round = 1 + 0.3f * fat - 0.1f * thin, chestD = (1 + 0.16f * fat - 0.08f * thin + 0.07f * mus) * M("chest", female ? 0.03f : 0.07f);
            float hipW = (female ? 0.170f : 0.163f) * hipK, waistW = (female ? 0.121f : 0.1435f) * waistK, chestW = (female ? 0.139f : 0.169f) * chestK;
            float Mix(float y, float hips, float waist, float chest, float top) => MathX.Lerp(MathX.Lerp(MathX.Lerp(hips, waist, MathX.Smooth(0.01f, 0.11f, y)), chest, MathX.Smooth(0.17f, 0.29f, y)), top, MathX.Smooth(0.33f, 0.43f, y));
            trunk.Add(Blob.Loft(V(0, hipsY, 0), Quaternion.identity, 0.03f, 0.03f, female ? 0.45f : 0.6f, Rows(female ? FemaleTrunk : MaleTrunk, 0, y =>
            {
                float w = Mix(y, hipK, waistK, chestK, topK), front = Mix(y, round, round, chestD, 1), back = Mix(y, 1 + 0.2f * fat - 0.1f * thin, 1 + 0.2f * fat - 0.06f * thin, chestD, 1 + 0.12f * fat);
                return new Vector4(w, w, front, back);
            })));
            if (belly + fat > 0.01f) trunk.Add(Blob.Ellipsoid(V(0, spineY + 0.005f, 0.030f + 0.05f * belly + 0.012f * fat), V(waistW * 0.9f, 0.125f, 0.078f + 0.055f * belly + 0.03f * fat)), 0.07f);
            foreach (int s in Sides)
            {
                float seat = 1 + 0.14f * fat - 0.08f * thin + 0.05f * mus;
                trunk.Add(Blob.Ellipsoid(V(0.074f * hipK * s, hipY - 0.026f, -0.050f), V(0.078f, 0.083f, female ? 0.074f : 0.070f) * seat, V(0, 0, 10 * s)), 0.025f);
                if (female)
                {
                    float c = M("chest", 0.2f) * (1 + 0.1f * fat - 0.05f * thin);
                    trunk.Add(Blob.Ellipsoid(V(0.072f * s, chestY + 0.066f, 0.050f), V(0.058f, 0.057f, 0.058f) * c, V(0, 14 * s, 0)), 0.014f);
                    trunk.Add(Blob.Ellipsoid(V(0.070f * s, chestY + 0.108f, 0.044f), V(0.050f, 0.062f, 0.034f) * c, V(-18, 10 * s, 0)), 0.04f);
                    hang.Add(Blob.Cone(V(0, chestY + 0.060f, 0.050f * c), V(0.062f * s, chestY + 0.058f, 0.052f * c), 0.048f * c, 0.052f * c));                    // cloth hangs from the chest to the ribs
                    hang.Add(Blob.Cone(V(0.050f * s, chestY + 0.050f, 0.050f * c), V(0.045f * s, chestY - 0.055f, 0.026f), 0.050f * c, 0.054f));
                }
                else trunk.Add(Blob.Ellipsoid(V(0.076f * s, chestY + 0.082f, 0.072f), V(0.083f, 0.056f, 0.038f) * (1 + 0.16f * mus - 0.06f * weak), V(-10, 20 * s, -8 * s)), 0.03f);
                // From the neck out to the shoulder. Cloth stretches straight across the hollows there.
                bridge.Add(Blob.Cone(V(0.030f * s, neckY - 0.020f, -0.014f), V(shoulderX * 0.90f * s, shoulderY - 0.004f, -0.012f), female ? 0.046f : 0.052f, female ? 0.040f : 0.046f));
                if (female) trunk.Add(Blob.Cone(V(0.030f * s, neckY - 0.034f, -0.010f), V(shoulderX * 0.84f * s, shoulderY - 0.014f, -0.010f), 0.040f, 0.037f), 0.035f);
                trunk.Add(Blob.Cone(V(0.024f * s, neckY + 0.045f, -0.036f), V(shoulderX * 0.86f * s, shoulderY + (female ? 0.023f : 0.018f), -0.020f), (female ? 0.018f : 0.026f) + 0.010f * mus, (female ? 0.025f : 0.031f) + 0.008f * mus), 0.035f);
            }
            float nr = (female ? 0.0505f : 0.0565f) * M("neckSize", 0.2f) * (1 + 0.16f * fat + 0.12f * mus - 0.04f * thin);
            trunk.Add(Blob.Cone(V(0, neckY - 0.045f, -0.030f), V(0, headY + 0.05f, -0.010f), nr * 1.10f, nr * 0.98f), 0.03f);

            // Bones and muscles that show under the skin.
            float cut = tone, topY = neckY - 0.020f, out_ = shoulderX;
            torsoLines.Draw(0.015f, 0.0065f * Mathf.Min(1, 0.5f + cut * 0.6f), V(0, neckY - 0.075f, -0.115f), V(0, chestY, -0.100f), V(0, spineY, -0.078f), V(0, hipsY + 0.02f, -0.092f));   // spine
            torsoLines.Draw(0.013f, 0.0042f * cut, V(out_ * 0.36f, neckY - 0.085f, -0.120f), V(out_ * 0.38f, chestY + 0.075f, -0.125f), V(out_ * 0.52f, chestY + 0.030f, -0.112f), V(out_ * 0.74f, chestY + 0.070f, -0.095f));     // shoulder blade
            if (!female)
            {
                torsoLines.Draw(0.0075f, -0.0045f - 0.002f * thin + 0.0025f * fat, V(0.020f, topY - 0.004f, 0.048f), V(out_ * 0.42f, topY + 0.004f, 0.050f), V(out_ * 0.74f, topY + 0.013f, 0.022f), V(out_ * 0.98f, topY + 0.012f, -0.004f));      // collarbone
                torsoLines.Draw(0.013f, 0.0045f + 0.002f * thin - 0.002f * fat, V(0.045f, topY + 0.024f, 0.030f), V(out_ * 0.62f, topY + 0.032f, 0.010f));                       // hollow above it
                torsoLines.Draw(0.010f, 0.006f, V(0, topY + 0.004f, 0.045f), V(0, topY + 0.012f, 0.035f));                                                     // notch
                torsoLines.Draw(0.0085f, -0.0045f * (0.6f + 0.5f * cut), V(0.014f, topY + 0.002f, 0.040f), V(0.040f, neckY + 0.055f, 0.020f), V(0.054f, headY + 0.050f, -0.018f));     // the long neck muscle
                torsoLines.Draw(0.011f, 0.004f * cut, V(waistW * 0.98f, hipsY + 0.052f, 0.030f), V(waistW * 0.72f, hipsY + 0.005f, 0.080f), V(waistW * 0.40f, hipsY - 0.050f, 0.095f));      // groin
                torsoLines.Draw(0.016f, 0.0032f * cut, V(0, chestY + 0.012f, 0.110f), V(0.045f, chestY - 0.030f, 0.105f), V(waistW * 0.72f, chestY - 0.085f, 0.075f));     // edge of the ribs
                torsoLines.Draw(0.012f, 0.0040f * cut, V(0, chestY - 0.01f, 0.107f), V(0, spineY + 0.015f, 0.098f), V(0, hipsY + 0.030f, 0.098f));                       // down the middle
                torsoLines.Draw(0.0070f, 0.0055f, V(0, spineY - 0.017f, 0.098f), V(0, spineY - 0.021f, 0.098f));                                                      // navel
            }
            if (!female || mus > 0.2f)
            {
                float six = female ? cut * 0.6f : cut;
                torsoLines.Draw(0.015f, 0.0036f * six, V(0.066f, chestY - 0.035f, 0.098f), V(0.062f, spineY + 0.02f, 0.090f), V(0.048f, hipsY + 0.03f, 0.090f));
                foreach (float y in new[] { -0.050f, -0.098f, -0.146f }) torsoLines.Draw(0.0095f, 0.0028f * six, V(0.012f, chestY + y, 0.105f), V(0.046f, chestY + y + 0.004f, 0.095f));
            }
            if (!female)
            {
                torsoLines.Draw(0.011f, 0.0060f * (0.4f + cut), V(0, neckY - 0.045f, 0.075f), V(0, chestY + 0.030f, 0.118f));                                  // between the chest muscles
                torsoLines.Draw(0.010f, 0.0050f * cut, V(0.016f, chestY + 0.024f, 0.115f), V(0.080f, chestY + 0.026f, 0.110f), V(chestW * 0.86f, chestY + 0.062f, 0.070f));    // and under them
                torsoFlesh.Add(Blob.Ellipsoid(V(0, headY - 0.026f, 0.034f), V(0.011f, 0.017f, 0.012f)), 0.018f);
            }
            for (int i = 0; i < 3; i++) torsoLines.Draw(0.008f, 0.0024f * Mathf.Max(0, cut - 0.35f), V(chestW * 0.90f, chestY + 0.035f - i * 0.036f, 0.020f), V(chestW * 0.72f, chestY + 0.012f - i * 0.036f, 0.070f));     // down the ribs

            // ---- Arms, along the bind direction ----

            var arms = female ? FemaleArms : Arms; var legs = female ? FemaleLegs : Legs;                       // hers are full size, his are scaled
            float armK = (female ? 0.80f : 0.99f) * M("armSize", 0.26f) * (1 + 0.24f * fat - 0.12f * thin - 0.05f * weak);
            float ar = 0.044f * armK;
            float Down(float t) => t < 1 ? t * elbow : elbow + (t - 1) * (wrist - elbow);
            var armRows = new float[arms.GetLength(0), 5];
            for (int i = 0; i < arms.GetLength(0); i++)
            {
                int n = arms.GetLength(0) - 1 - i; float t = arms[n, 0], up = MathX.Smooth(0.95f, 0.55f, t) * MathX.Smooth(0.0f, 0.4f, t), low = MathX.Smooth(1.0f, 1.2f, t) * MathX.Smooth(1.8f, 1.4f, t);
                float thick = (female ? armK / 0.80f : armK) * (1 - 0.12f * MathX.Smooth(1.6f, 2f, t) * (armK / (female ? 0.80f : 0.99f) - 1)), big = 1 + 0.18f * mus * up + 0.13f * mus * low;
                armRows[i, 0] = -Down(t); armRows[i, 1] = arms[n, 1] * thick * big; armRows[i, 2] = arms[n, 2] * thick * big; armRows[i, 3] = arms[n, 3] * thick * big; armRows[i, 4] = arms[n, 4] * thick * big;
            }
            Vector3 At(float along, float x = 0, float z = 0) => shoulderR + armRot * V(x, -along, z);
            arm.Add(Blob.Loft(shoulderR, armRot, 0.012f, ar, 0.25f, armRows));
            float cap = armK * (1 + 0.14f * mus);
            arm.Add(Blob.Ellipsoid(At(0.036f, 0.009f, 0), V(0.047f * cap, 0.082f, 0.055f * cap), V(0, 0, 45)), 0.022f);        // shoulder muscle
            float lump = 0.5f + 0.5f * cut;
            limbFlesh.Add(Blob.Ellipsoid(At(elbow * 0.56f, -0.004f, 0.018f * armK), V(0.030f, 0.072f, 0.030f + 0.004f * lump) * armK * (1 + 0.16f * mus), V(0, 0, 45)), 0.016f);                       // biceps
            limbFlesh.Add(Blob.Ellipsoid(At(elbow * 0.45f, 0.010f, -0.019f * armK), V(0.030f, 0.080f, 0.0305f + 0.003f * lump) * armK * (1 + 0.14f * mus), V(0, 0, 45)), 0.016f);                      // triceps
            limbFlesh.Add(Blob.Ellipsoid(At(elbow + 0.052f, 0.017f * armK, 0.010f), V(0.026f, 0.072f, 0.026f) * armK * (1 + 0.10f * mus), V(0, 0, 45)), 0.016f);
            limbFlesh.Add(Blob.Ellipsoid(At(elbow + 0.002f, 0.006f, -0.030f * armK), V(0.013f, 0.017f, 0.012f) * armK, V(0, 0, 45)), 0.014f);                                                          // point of the elbow
            limbFlesh.Add(Blob.Ball(At(wrist - 0.014f, 0.014f, -0.018f), 0.0085f), 0.012f);
            limbLines.Draw(0.010f, 0.0042f * cut, At(0.075f, 0.040f, 0.036f), At(elbow * 0.42f, 0.046f, 0.002f), At(0.075f, 0.040f, -0.038f));                      // under the shoulder muscle
            limbLines.Draw(0.009f, 0.0034f * cut, At(elbow * 0.35f, -0.004f, 0.050f * armK), At(elbow * 0.35f, 0.040f * armK, 0.004f), At(elbow * 0.86f, 0.040f * armK, 0.004f));
            limbLines.Draw(0.010f, female ? 0.0012f : 0.0026f, At(elbow - 0.004f, -0.022f, 0.036f * armK), At(elbow - 0.004f, 0.022f, 0.036f * armK));                                                // crook of the arm

            float hs = HandSize;
            HandShape(hand, hs, ar);

            // ---- Legs (right side) ----

            float legK = (female ? 1.0f : 0.985f) * M("legSize", 0.2f) * (1 + 0.26f * fat - 0.1f * thin - 0.03f * weak);
            float Leg(float t) => t < 1 ? hipY - t * (hipY - kneeY) : kneeY - (t - 1) * (kneeY - AnkleY);
            var legRows = new float[legs.GetLength(0), 5];
            for (int i = 0; i < legs.GetLength(0); i++)
            {
                int n = legs.GetLength(0) - 1 - i; float t = legs[n, 0], thigh = MathX.Smooth(0.95f, 0.5f, t), shin = MathX.Smooth(1.05f, 1.25f, t) * MathX.Smooth(1.8f, 1.5f, t), ankle = MathX.Smooth(1.5f, 1.9f, t);
                float k = MathX.Lerp(legK, 0.5f + 0.5f * legK, ankle) * (1 + 0.07f * mus * (thigh + shin));
                legRows[i, 0] = Leg(t); for (int c = 1; c < 5; c++) legRows[i, c] = legs[n, c] * k;
            }
            leg.Add(Blob.Loft(V(hipX, 0, -0.004f), Quaternion.identity, 0.012f, 0.05f, 0.2f, legRows));
            float kn = legK, thighL = hipY - kneeY;
            limbFlesh.Add(Blob.Ellipsoid(V(hipX, kneeY + 0.010f, 0.0395f * kn), V(0.0225f, 0.028f, 0.0150f) * kn), 0.024f);                                                          // kneecap
            limbFlesh.Add(Blob.Ellipsoid(V(hipX, kneeY - 0.050f, 0.0330f * kn), V(0.012f, 0.020f, 0.012f) * kn), 0.024f);
            limbFlesh.Add(Blob.Ellipsoid(V(hipX - 0.026f * kn, kneeY + 0.070f, 0.024f * kn), V(0.026f, 0.046f, 0.030f) * kn * (1 + 0.1f * mus)), 0.02f);                               // inner thigh muscle, low
            limbFlesh.Add(Blob.Ellipsoid(V(hipX + 0.032f * kn, kneeY + 0.095f, 0.024f * kn), V(0.024f, 0.055f, 0.030f) * kn * (1 + 0.1f * mus)), 0.02f);                               // outer one, higher
            limbFlesh.Add(Blob.Ellipsoid(V(hipX - 0.021f * kn, kneeY - 0.135f, -0.034f * kn), V(0.026f, 0.076f, 0.0265f) * kn * (1 + 0.12f * mus)), 0.018f);                            // two halves of the calf
            limbFlesh.Add(Blob.Ellipsoid(V(hipX + 0.022f * kn, kneeY - 0.118f, -0.032f * kn), V(0.025f, 0.070f, 0.026f) * kn * (1 + 0.12f * mus)), 0.018f);
            limbFlesh.Add(Blob.Ball(V(hipX - 0.0235f, AnkleY + 0.012f, -0.006f), 0.0115f), 0.014f); limbFlesh.Add(Blob.Ball(V(hipX + 0.0245f, AnkleY + 0.002f, -0.014f), 0.0115f), 0.014f);                 // ankle bones
            if (!female)
            {
                limbLines.Draw(0.010f, 0.0020f * (0.5f + 0.5f * cut), V(hipX - 0.030f * kn, kneeY + 0.026f, 0.042f * kn), V(hipX - 0.030f * kn, kneeY - 0.018f, 0.040f * kn)); limbLines.Draw(0.010f, 0.0020f * (0.5f + 0.5f * cut), V(hipX + 0.030f * kn, kneeY + 0.028f, 0.042f * kn), V(hipX + 0.030f * kn, kneeY - 0.018f, 0.040f * kn));
                limbLines.Draw(0.013f, 0.0034f * cut, V(hipX + 0.004f, kneeY + thighL * 0.62f, 0.086f * kn), V(hipX + 0.006f, kneeY + 0.10f, 0.070f * kn));                                          // down the front of the thigh
                limbLines.Draw(0.013f, 0.0040f * cut, V(hipX + 0.078f * kn, kneeY + thighL * 0.72f, -0.012f), V(hipX + 0.060f * kn, kneeY + 0.06f, -0.018f));                                         // and the outside
            }
            limbLines.Draw(0.011f, 0.0036f * (0.4f + 0.6f * cut), V(hipX - 0.024f * kn, kneeY + 0.004f, -0.052f * kn), V(hipX + 0.024f * kn, kneeY + 0.004f, -0.052f * kn));                             // back of the knee
            limbLines.Draw(0.009f, 0.0032f * cut, V(hipX, kneeY - 0.06f, -0.062f * kn), V(hipX, kneeY - 0.165f, -0.070f * kn), V(hipX - 0.024f, kneeY - 0.205f, -0.050f * kn));                             // between the calves
            if (!female) limbLines.Draw(0.007f, -0.0022f, V(hipX - 0.004f, kneeY - 0.07f, 0.045f * kn), V(hipX - 0.004f, AnkleY + 0.08f, 0.034f * kn));                                                       // shin bone
            limbLines.Draw(0.009f, 0.0024f, V(hipX - 0.022f, AnkleY + 0.055f, -0.030f), V(hipX - 0.024f, AnkleY + 0.005f, -0.034f)); limbLines.Draw(0.009f, 0.0024f, V(hipX + 0.022f, AnkleY + 0.055f, -0.030f), V(hipX + 0.024f, AnkleY - 0.005f, -0.036f));   // beside the tendon

            if (female) Planes(tone, thin, fat, legK, thighL);

            FootShape(M("footSize", 0.22f) * (female ? 0.91f : 1f));
            Head();

            // Joints blend by how close each bone's flesh is, so the radii have to follow the sliders too.
            void Girth(Bone b, float r) { segR[(int)b] = r; segR[(int)Skeleton.Mirror(b)] = r; }
            Girth(Bone.Hips, hipW * 0.62f); Girth(Bone.Spine, waistW * 0.70f); Girth(Bone.Chest, chestW * 0.70f); Girth(Bone.Neck, nr); Girth(Bone.Head, 0.078f * headScale);
            Girth(Bone.UpperArmR, ar * 1.06f); Girth(Bone.ForearmR, ar * 0.84f); Girth(Bone.HandR, 0.03f * hs);
            Girth(Bone.ThighR, 0.072f * legK); Girth(Bone.CalfR, 0.050f * legK); Girth(Bone.FootR, 0.04f * M("footSize", 0.22f));
            foreach (var x in new[] { hand, foot, toes, face, ear, nose }) x.Close();
        }

        /// <summary>The planes artists look for on a figure seen from the front, each laid on the surface wherever the sliders put it.</summary>
        void Planes(float cut, float thin, float fat, float legK, float thighL)
        {
            Vector3 On(float x, float y)
            {
                float z = 0.26f; var at = V(x, y, z);
                for (int i = 0; i < 48; i++) { at.z = z; float d = Mathf.Min(trunk.Eval(at), y < hipY + 0.03f ? leg.Eval(at) : 9); if (d < 0.0004f || z < -0.05f) break; z -= Mathf.Max(0.0006f, d * 0.8f); }
                return at;
            }
            // A smooth curve through these points, touching the surface all the way.
            Vector3[] Along(params float[] xy)
            {
                const int step = 5; int n = xy.Length / 2; var o = new Vector3[(n - 1) * step + 1];
                float At(int i, int c) => xy[2 * Mathf.Clamp(i, 0, n - 1) + c];
                for (int k = 0; k < o.Length; k++)
                {
                    int i = Mathf.Min(k / step, n - 2); float t = k / (float)step - i;
                    float C(int c) { float a = At(i - 1, c), b = At(i, c), d = At(i + 1, c), e = At(i + 2, c); return b + 0.5f * t * (d - a + t * (2 * a - 5 * b + 4 * d - e + t * (3 * (b - d) + e - a))); }
                    o[k] = On(C(0), C(1));
                }
                return o;
            }
            float w = shoulderX / 0.152f, hip = hipX / 0.092f, wa = M("waist", 0.2f), flat = Mathf.Max(0, 1 - 0.6f * fat);

            // Collarbones, level and turning up at the ends, the notch between them and the long muscles of the neck.
            torsoLines.Draw(0.0070f, -0.0042f - 0.002f * thin + 0.0025f * fat, Along(0.022f, neckY - 0.006f, 0.062f * w, neckY - 0.002f, 0.108f * w, neckY + 0.004f, 0.138f * w, neckY + 0.008f));
            torsoLines.Fade(0.0110f, 0.0050f + 0.002f * thin - 0.002f * fat, Along(0.052f, neckY + 0.013f, 0.090f * w, neckY + 0.018f));
            torsoLines.Draw(0.0100f, 0.0075f, On(0, neckY - 0.012f), On(0, neckY + 0.002f));
            torsoLines.Draw(0.0080f, -0.0050f * (0.6f + 0.5f * cut), On(0.014f, neckY - 0.002f), On(0.032f, neckY + 0.040f), V(0.052f, headY + 0.045f, -0.012f));
            // The arch of the ribs, with the belly set in below it.
            torsoLines.Fade(0.0120f, 0.0125f * cut * flat, Along(-0.030f * wa, chestY - 0.022f, 0, chestY - 0.012f, 0.030f * wa, chestY - 0.022f, 0.052f * wa, chestY - 0.052f, 0.066f * wa, chestY - 0.095f, 0.074f * wa, chestY - 0.135f));
            torsoLines.Fade(0.0080f, -0.0036f * cut * flat, Along(-0.040f * wa, chestY + 0.002f, 0, chestY + 0.012f, 0.040f * wa, chestY + 0.002f, 0.068f * wa, chestY - 0.034f, 0.084f * wa, chestY - 0.085f));
            torsoLines.Fade(0.0110f, 0.0024f * cut * flat, Along(0, chestY - 0.030f, 0, spineY + 0.030f));
            // The long flat muscle of the belly, rounder below the navel.
            torsoLines.Fade(0.0120f, 0.0065f * cut * flat, Along(0.060f * wa, spineY + 0.030f, 0.056f * wa, spineY - 0.015f, 0.043f * wa, spineY - 0.055f, 0.020f, spineY - 0.088f, 0, spineY - 0.094f, -0.020f, spineY - 0.088f));
            torsoLines.Draw(0.0062f, 0.0085f, On(0, spineY + 0.010f), On(0, spineY + 0.002f));
            // Hip bone to groin.
            torsoLines.Fade(0.0090f, -0.0022f * cut * flat, Along(0.140f * hip, hipsY + 0.030f, 0.116f * hip, hipsY + 0.004f));
            torsoLines.Fade(0.0100f, 0.0085f * cut, Along(0.140f * hip, hipsY - 0.008f, 0.112f * hip, hipsY - 0.024f, 0.082f * hip, hipsY - 0.050f, 0.056f * hip, hipsY - 0.080f, 0.036f * hip, hipsY - 0.104f));

            // The thigh has a flat front between two edges that close in on the knee. Then the box of the knee, and the shin.
            float K(float up) => kneeY + thighL * up; float S(float down) => kneeY - (kneeY - AnkleY) * down; float k = legK;
            limbLines.Fade(0.0110f, -0.0034f * cut, Along(hipX + 0.066f * k, K(0.80f), hipX + 0.055f * k, K(0.52f), hipX + 0.040f * k, K(0.26f), hipX + 0.024f * k, K(0.085f)));
            limbLines.Fade(0.0110f, -0.0034f * cut, Along(hipX - 0.006f * k, K(0.78f), hipX - 0.016f * k, K(0.50f), hipX - 0.024f * k, K(0.26f), hipX - 0.022f * k, K(0.085f)));
            limbLines.Fade(0.0090f, 0.0018f, Along(hipX - 0.020f * k, K(0.070f), hipX, K(0.062f), hipX + 0.022f * k, K(0.070f)));
            limbLines.Fade(0.0095f, 0.0020f, Along(hipX - 0.030f * k, K(0.060f), hipX - 0.029f * k, K(-0.050f))); limbLines.Fade(0.0095f, 0.0020f, Along(hipX + 0.030f * k, K(0.060f), hipX + 0.030f * k, K(-0.050f)));
            limbLines.Fade(0.0085f, 0.0014f, Along(hipX - 0.016f * k, S(0.085f), hipX + 0.016f * k, S(0.085f)));
            limbLines.Fade(0.0075f, -0.0034f, Along(hipX - 0.006f * k, S(0.16f), hipX - 0.012f * k, S(0.50f), hipX - 0.012f * k, S(0.85f)));
            limbLines.Fade(0.0095f, -0.0022f * cut, Along(hipX + 0.034f * k, S(0.12f), hipX + 0.034f * k, S(0.42f), hipX + 0.016f * k, S(0.85f)));
        }

        void Seg(int i, Vector3 a, Vector3 b) { segA[i] = a; segB[i] = b; }

        // ---- Hands and feet ----

        // Fingers from the first to the little one: where they start across the palm, how long and how thick they are.
        static readonly float[] FingerZ = { 0.0285f, 0.0096f, -0.0093f, -0.0268f }, FingerL = { 0.073f, 0.081f, 0.075f, 0.059f }, FingerR = { 0.0092f, 0.0094f, 0.0090f, 0.0080f }, KnuckleY = { -0.088f, -0.092f, -0.089f, -0.082f };

        /// <param name="curl">How far the fingers bend, 1 = as in a hand at rest.</param>
        void HandShape(BlobGroup hand, float hs, float ar, float curl = 1)
        {
            Vector3 H(float x, float y, float z) => shoulderR + armRot * V(x * hs, -wrist + y * hs, z * hs);
            Palmed(hand, H, hs, ar);
            for (int i = 0; i < 4; i++)
            {
                // Three bones each, bending a little more towards the little finger, as a hand at rest does.
                float z = FingerZ[i], l = FingerL[i], r = FingerR[i] * hs, bend = (9 + 3.5f * i) * curl, a = 0; Vector3 p = V(-0.002f, KnuckleY[i], z);
                for (int j = 0; j < 3; j++)
                {
                    a += j == 0 ? bend * 0.6f : bend; float len = l * (j == 0 ? 0.46f : j == 1 ? 0.30f : 0.24f), spread = z * 0.3f;
                    var q = p + V(-Mathf.Sin(a * MathX.Deg) * len, -Mathf.Cos(a * MathX.Deg) * len, spread * len);
                    hand.Add(Blob.Cone(H(p.x, p.y, p.z), H(q.x, q.y, q.z), r * (1 - 0.07f * j), r * (0.93f - 0.075f * j)), 0.002f);
                    p = q;
                }
                hand.Add(Blob.Ball(H(0.0030f, KnuckleY[i] - 0.001f, z), r * 0.92f), 0.007f);
            }
            hand.Add(Blob.Cone(H(-0.006f, -0.026f, 0.026f), H(-0.018f, -0.060f, 0.046f), 0.0145f * hs, 0.0112f * hs), 0.016f);
            hand.Add(Blob.Cone(H(-0.018f, -0.060f, 0.046f), H(-0.026f, -0.088f, 0.051f), 0.0110f * hs, 0.0098f * hs), 0.003f);
            hand.Add(Blob.Cone(H(-0.026f, -0.088f, 0.051f), H(-0.033f, -0.106f, 0.049f), 0.0098f * hs, 0.0080f * hs), 0.002f);
        }

        /// <summary>Wrist and palm, shared by the open hand and the fist.</summary>
        void Palmed(BlobGroup g, System.Func<float, float, float, Vector3> H, float hs, float ar)
        {
            var turn = V(0, 0, 45);
            g.Add(Blob.Loft(shoulderR + armRot * V(0, -wrist, 0), armRot, 0.012f * hs, 0.02f, 0.5f, new[,]
            {
                { -0.092f * hs, 0.0130f * hs, 0.0125f * hs, 0.0390f * hs, 0.0365f * hs }, { -0.070f * hs, 0.0148f * hs, 0.0145f * hs, 0.0400f * hs, 0.0375f * hs }, { -0.040f * hs, 0.0170f * hs, 0.0170f * hs, 0.0365f * hs, 0.0350f * hs },
                { -0.012f * hs, 0.0192f * hs, 0.0185f * hs, 0.0305f * hs, 0.0300f * hs }, { 0.012f, ar * 0.43f, ar * 0.40f, ar * 0.60f, ar * 0.57f }, { 0.040f, ar * 0.25f, ar * 0.25f, ar * 0.40f, ar * 0.40f },
            }));
            g.Add(Blob.Ellipsoid(H(-0.012f, -0.042f, 0.022f), V(0.0145f, 0.032f, 0.0165f) * hs, turn), 0.014f);          // ball of the thumb
            g.Add(Blob.Ellipsoid(H(-0.010f, -0.048f, -0.022f), V(0.0120f, 0.034f, 0.0130f) * hs, turn), 0.014f);
        }

        void FootShape(float fs)
        {
            Vector3 F(float x, float y, float z) => V(hipX + x * fs + z * fs * 0.06f, y * fs, z * fs);
            float ankle = AnkleY / fs;
            foot.Add(Blob.Cone(F(0, ankle - 0.010f, -0.010f), F(0, 0.046f, -0.012f), 0.0245f, 0.0315f * fs));
            foot.Add(Blob.Ellipsoid(F(0, 0.033f, -0.040f), V(0.0305f, 0.0345f, 0.0355f) * fs), 0.035f);                                                  // heel
            foot.Add(Blob.Cone(F(-0.002f, 0.064f, 0.018f), F(-0.004f, 0.034f, 0.095f), 0.0310f * fs, 0.0250f * fs), 0.03f);                                // instep
            foot.Add(Blob.Ellipsoid(F(0.018f, 0.022f, 0.045f), V(0.0250f, 0.0230f, 0.0600f) * fs));                                                     // outer edge
            foot.Add(Blob.Ellipsoid(F(0.000f, 0.0225f, 0.112f), V(0.0450f, 0.0215f, 0.0360f) * fs));                                                    // ball
            foot.Carve(Blob.Ellipsoid(F(-0.042f, 0.000f, 0.040f), V(0.0260f, 0.0160f, 0.0420f) * fs), 0.016f);                                             // arch
            toeBox.Add(Blob.Ellipsoid(F(-0.002f, 0.0230f, 0.140f), V(0.0430f, 0.0240f, 0.0560f) * fs));
            toes.Add(Blob.Cone(F(-0.0265f, 0.0190f, 0.128f), F(-0.0245f, 0.0165f, 0.170f), 0.0145f * fs, 0.0130f * fs));
            float[] x = { -0.0050f, 0.0105f, 0.0245f, 0.0370f }, tip = { 0.175f, 0.168f, 0.157f, 0.143f }, r = { 0.0098f, 0.0092f, 0.0088f, 0.0084f };
            for (int i = 0; i < 4; i++)
            {
                toes.Add(Blob.Cone(F(x[i], 0.0220f, 0.118f - 0.006f * i), F(x[i], 0.0185f, tip[i] - 0.016f), r[i] * fs, r[i] * 0.88f * fs));
                toes.Add(Blob.Cone(F(x[i], 0.0185f, tip[i] - 0.016f), F(x[i], 0.0110f, tip[i] - 0.004f), r[i] * 0.92f * fs, r[i] * 0.86f * fs));
            }
        }

        // ---- Head ----

        // Head blobs live in head space: origin at the head bone, before headScale.
        readonly BlobGroup head = new BlobGroup(0.02f), face = new BlobGroup(0.018f), nose = new BlobGroup(0.008f), ear = new BlobGroup(0.004f);
        readonly Creases faceLines = new Creases();
        float eyeX, eyeY, eyeR, eyeTilt, noseY, mouthY, jawLow; Vector3 eyeC; Quaternion eyeTurn;

        // Height, half width, front, back.
        static readonly float[,] MaleFace =
        {
            { -0.002f, 0.0330f, 0.0720f, 0.030f }, { 0.006f, 0.0395f, 0.0785f, 0.030f }, { 0.016f, 0.0445f, 0.0808f, 0.030f }, { 0.028f, 0.0495f, 0.0822f, 0.030f }, { 0.040f, 0.0540f, 0.0834f, 0.032f }, { 0.052f, 0.0578f, 0.0842f, 0.036f }, { 0.066f, 0.0610f, 0.0846f, 0.042f },
            { 0.080f, 0.0635f, 0.0844f, 0.052f }, { 0.094f, 0.0652f, 0.0842f, 0.062f }, { 0.108f, 0.0662f, 0.0844f, 0.070f }, { 0.122f, 0.0664f, 0.0846f, 0.075f }, { 0.136f, 0.0654f, 0.0828f, 0.075f }, { 0.150f, 0.0600f, 0.0750f, 0.070f },
        };
        static readonly float[,] FemaleFace =
        {
            { 0.000f, 0.0235f, 0.0700f, 0.030f }, { 0.007f, 0.0315f, 0.0770f, 0.030f }, { 0.016f, 0.0405f, 0.0790f, 0.030f }, { 0.028f, 0.0480f, 0.0800f, 0.030f }, { 0.040f, 0.0533f, 0.0812f, 0.032f }, { 0.052f, 0.0575f, 0.0824f, 0.036f }, { 0.066f, 0.0615f, 0.0835f, 0.042f },
            { 0.080f, 0.0645f, 0.0842f, 0.052f }, { 0.094f, 0.0658f, 0.0842f, 0.062f }, { 0.108f, 0.0662f, 0.0842f, 0.070f }, { 0.122f, 0.0664f, 0.0846f, 0.075f }, { 0.136f, 0.0655f, 0.0835f, 0.075f }, { 0.150f, 0.0605f, 0.0765f, 0.070f },
        };

        void Head()
        {
            float fw = M("faceWidth", 0.11f), jaw = M("jaw", 0.18f) , fat = Mathf.Max(0, S("build")), thin = Mathf.Max(0, -S("build")), chin = S("chin");
            skullC = V(0, 0.1305f, -0.0150f); skullR = V(0.0760f * MathX.Lerp(1, fw, 0.6f), 0.0970f, 0.0970f);
            eyeX = 0.0335f * fw * M("eyeSpacing", 0.13f); eyeY = 0.1060f + 0.010f * S("eyeHeight");
            eyeR = (female ? 0.0174f : 0.0168f) * M("eyeSize", 0.20f); eyeTilt = 10f * S("eyeTilt") + (female ? 4f : 2f);
            eyeX += 0.6f * Mathf.Max(0, eyeR - 0.0180f);                                    // bigger eyes sit further apart
            noseY = 0.0615f + 0.008f * S("noseHeight"); mouthY = 0.0375f + 0.007f * S("mouthHeight");

            // Proportions of an artist's head: eyes halfway up and one eye apart, high cheekbones, a straight nose, full lips. Wrinkles only come with a very thin build.
            face.Add(Blob.Loft(Vector3.zero, Quaternion.identity, 0.012f, 0.045f, 0.22f, Rows(female ? FemaleFace : MaleFace, 0, y =>
            {
                float low = MathX.Smooth(0.075f, 0.02f, y), w = fw * MathX.Lerp(1, jaw * (1 + 0.12f * fat - 0.04f * thin), low), f = 1 + 0.045f * chin * MathX.Smooth(0.03f, 0.005f, y);
                return new Vector4(w, w, f, 1);
            })));
            head.Add(Blob.Ellipsoid(skullC, skullR));
            if (Style("hat") == "None" || Style("hat") == "Headband" || Style("hat") == "Crown") foreach (int s in Sides) head.Add(Blob.Ellipsoid(V(skullR.x * 0.46f * s, 0.1720f, -0.0100f), V(0.0330f, 0.0420f, 0.0640f), V(0, 0, 14 * s)), 0.030f);                       // the skull is boxier than an egg
            foreach (int s in Sides)
            {
                if (!female) face.Add(Blob.Ellipsoid(V(0.0440f * fw * jaw * s, 0.0340f, 0.0140f), V(0.0100f, 0.0230f, 0.0220f) * (1 + 0.1f * fat), V(-12, 0, -4 * s)), 0.022f);           // corner of the jaw
                face.Add(Blob.Ellipsoid(V(0.0405f * fw * s, 0.0785f, 0.0490f), V(0.0185f, 0.0175f, 0.0190f) * (1 + 0.20f * S("cheeks") + 0.12f * fat - 0.05f * thin), V(0, 32 * s, 8 * s)), 0.034f);      // cheek
                face.Add(Blob.Ellipsoid(V(0.0310f * fw * s, 0.0470f, 0.0440f), V(0.0160f, 0.0240f, 0.0220f) * (female ? 0.92f : 1f) * (1 + 0.24f * fat - 0.16f * thin), V(0, 30 * s, 0)), 0.030f);
                face.Add(Blob.Ellipsoid(V(0.0190f * s, 0.0225f, 0.0620f), V(0.0130f, 0.0150f, 0.0130f), V(0, 25 * s, 0)), 0.026f);                                              // beside the chin
                face.Add(Blob.Cone(V(0.0140f * s, 0.1215f, 0.0785f), V(0.0410f * fw * s, 0.1245f, 0.0620f), female ? 0.0045f : 0.0068f, female ? 0.0045f : 0.0064f), 0.020f);              // brow bone
            }
            face.Add(Blob.Ellipsoid(V(0, 0.0105f + 0.002f * chin, 0.0690f + 0.004f * chin), V((female ? 0.0165f : 0.0210f) * jaw, 0.0115f, 0.0145f)), 0.024f);                                      // chin
            face.Add(Blob.Ellipsoid(V(0, mouthY + 0.0010f, 0.0735f), V(0.0240f, 0.0135f, 0.0125f)), 0.016f);                                                                             // the lips stand on this
            jawLow = 0.0005f - 0.005f * chin;

            // The eyeball sits just behind the face, and the lids are part of the skin around it.
            float z0 = 0.12f; for (int i = 0; i < 60; i++) { float d = face.Eval(V(eyeX, eyeY, z0)); if (d < 0.0002f) break; z0 -= Mathf.Max(0.0004f, d * 0.8f); }
            eyeC = V(eyeX, eyeY, z0 - eyeR * 0.985f); eyeTurn = MathX.Euler(0, 0, -eyeTilt);

            float ns = M("noseSize", 0.22f) * (female ? 0.86f : 1f), nw = M("noseWidth", 0.32f) * ns, tip = (female ? 0.0985f : 0.1015f) + 0.008f * S("noseLength") + 0.004f * S("noseSize");
            nose.Add(Blob.Cone(V(0, eyeY + 0.006f, 0.0755f), V(0, noseY + 0.0110f, tip - 0.0085f), 0.0046f * ns, 0.0060f * ns), 0.007f);                                                     // bridge
            nose.Add(Blob.Ball(V(0, noseY + 0.0055f, tip - 0.0088f), (female ? 0.0078f : 0.0090f) * ns), 0.009f);                                                                 // tip
            foreach (int s in Sides) nose.Add(Blob.Ellipsoid(V((female ? 0.0080f : 0.0088f) * nw * s, noseY + 0.0032f, tip - 0.0155f), V(0.0056f, 0.0056f, 0.0085f) * ns, V(-8, -14 * s, 0)), 0.007f);
            faceLines.Draw(0.0030f, 0.0020f, V(0.0046f * nw, noseY - 0.0025f, tip - 0.0095f), V(0.0064f * nw, noseY - 0.0025f, tip - 0.0150f));                                               // nostrils

            // The ear is a shell with a raised rim, a hollow and a lobe, set a little back from the middle of the head.
            float es = M("earSize", 0.32f), pt = Mathf.Max(0, S("earPoint"));
            var set = MathX.Euler(0, -24, 0) * MathX.Euler(-10, 0, -8); var at = V(skullR.x - 0.0035f, 0.0920f, -0.0120f);
            Vector3 E(float x, float y, float z) => at + set * (V(x, y, z) * es);
            Vector3 tilt = V(-10, -24, -8);
            ear.Add(Blob.Ellipsoid(E(0.0030f, 0.0060f, -0.0020f), V(0.0062f, 0.0270f, 0.0170f) * es, tilt));
            ear.Add(Blob.Ellipsoid(E(0.0025f, -0.0205f, 0.0030f), V(0.0048f, 0.0095f, 0.0080f) * es, tilt), 0.008f);                                                             // lobe
            ear.Carve(Blob.Ellipsoid(E(0.0115f, 0.0085f, 0.0000f), V(0.0072f, 0.0215f, 0.0115f) * es, tilt), 0.003f);
            ear.Carve(Blob.Ellipsoid(E(0.0075f, -0.0040f, 0.0045f), V(0.0068f, 0.0085f, 0.0065f) * es, tilt), 0.004f);
            ear.Add(Blob.Cone(E(0.0035f, 0.0175f, -0.0010f), E(0.0040f, -0.0080f, -0.0075f), 0.0030f * es, 0.0032f * es), 0.004f);                                               // inner ridge
            ear.Add(Blob.Ellipsoid(E(0.0050f, -0.0030f, 0.0135f), V(0.0035f, 0.0060f, 0.0035f) * es, tilt), 0.004f);
            if (pt > 0.02f) ear.Add(Blob.Cone(E(0.0040f, 0.0220f, -0.0060f), E(0.0080f + 0.014f * pt, 0.0320f + 0.045f * pt, -0.0180f - 0.014f * pt), 0.0085f * es, 0.0025f), 0.010f);

            // Planes of the face: the cheekbone turns under towards the mouth, the forehead turns at the temples, the lids sit under the brow.
            Vector3 On(float x, float y) { float z = 0.13f; for (int i = 0; i < 60; i++) { float d = Mathf.Min(face.Eval(V(x, y, z)), head.Eval(V(x, y, z))); if (d < 0.0002f || z < -0.02f) break; z -= Mathf.Max(0.0004f, d * 0.8f); } return V(x, y, z); }
            float bone = (female ? 1f : 1.15f) * (1 - 0.6f * fat + 0.5f * thin) * (1 + 0.4f * S("cheeks"));
            faceLines.Draw(0.0080f, -0.0009f * bone, On(0.0600f * fw, 0.0860f), On(0.0470f * fw, 0.0770f), On(0.0330f * fw, 0.0720f));
            faceLines.Draw(0.0110f, 0.0007f * bone, On(0.0560f * fw, 0.0640f), On(0.0430f * fw, 0.0530f), On(0.0350f * fw, 0.0400f));
            faceLines.Draw(0.0090f, -0.0012f, On(0.0440f * fw, 0.1290f), On(0.0440f * fw, 0.1550f), On(0.0370f * fw, 0.1800f));
            faceLines.Draw(0.0060f, 0.0014f, On(0.0150f, eyeY + 0.0100f), On(0.0200f, eyeY + 0.0150f), On(0.0420f, eyeY + 0.0145f));
            float old = Mathf.Max(0, thin - 0.3f);
            if (old > 0) faceLines.Draw(0.0060f, 0.0014f * old, V(0.0165f * nw, noseY + 0.004f, 0.0860f), V(0.0255f, mouthY + 0.012f, 0.0800f), V(0.0290f, mouthY - 0.002f, 0.0740f));                      // from the nose to the mouth
            if (thin > 0) faceLines.Draw(0.0160f, 0.0028f * thin, V(0.0540f * fw, 0.0620f, 0.0380f), V(0.0460f * fw, 0.0460f, 0.0480f));                                        // hollow of the cheek
            faceLines.Draw(0.0030f, 0.0007f, V(0, noseY - 0.0085f, 0.0880f), V(0, mouthY + 0.0085f, 0.0890f));                                                               // under the nose
            faceLines.Draw(0.0070f, 0.0009f, V(-0.0100f, mouthY - 0.0145f, 0.0825f), V(0.0100f, mouthY - 0.0145f, 0.0825f));                                                    // under the lip
        }

        float HeadLocal(Vector3 q)
        {
            var r = R(q);
            // The jaw line climbs from the chin back to the ear.
            float d = Sdf.Both(face.Eval(q), (jawLow + 0.30f * (0.075f - q.z) + 0.0016f * Mathf.Abs(q.x) / 0.05f - q.y) * 0.96f, 0.017f);
            d = nose.Into(Sdf.Union(d, head.Eval(q), 0.010f), q, 0.006f);
            // Round the eye the skin is a ball just outside the eyeball, which dips behind it where the lids part.
            var e = r - eyeC; float far = e.magnitude;
            if (far < eyeR * 2 && far > 1e-4f)
            {
                e = eyeTurn * e; float up = Mathf.Atan2(e.y, Mathf.Max(1e-4f, e.z)) * 57.29578f, across = Mathf.Abs(e.x) / far;
                float almond = 1 - 0.80f * MathX.Smooth(0.45f, 0.97f, across), within = Mathf.Min(Mathf.Min(35f * almond - up, up + 25f * almond) / 9f, (0.955f - across) / 0.09f);
                float outer = MathX.Smooth(0.94f, 1.0f, e.x / far), part = MathX.Smooth(-0.35f, 0.65f, within), ball = eyeR * (MathX.Lerp(1.115f, 0.90f, part) - 0.5f * MathX.Smooth(0.10f, -0.45f, e.z / far) - 0.22f * outer);
                d = Sdf.Cut(d, far - eyeR * (MathX.Lerp(1.0f, 1.16f + 0.16f * MathX.Smooth(-0.25f, -0.55f, e.x / far), MathX.Smooth(-0.8f, 0.2f, within)) - 0.22f * outer), 0.008f);
                d = Sdf.Union(d, far - ball, MathX.Lerp(0.0075f, 0.0012f, part));
            }
            return faceLines.On(d, r);
        }
        float HeadF(Vector3 p) => HeadLocal((p - V(0, headY, 0)) / headScale) * headScale;

        /// <summary>Keeps big thighs from melting into each other, so the legs can still move apart.</summary>
        float Apart(float d, Vector3 r, float half)
        {
            float gap = MathX.Lerp(half, -0.06f, MathX.Smooth(hipY - 0.115f, hipY - 0.065f, r.y)) - r.x;
            return gap < d - 0.012f ? d : Sdf.Both(d, gap, 0.012f);
        }

        // The body is symmetric, so limbs are only modelled on the right and points on the left are mirrored.
        static Vector3 R(Vector3 p) => p.x < 0 ? new Vector3(-p.x, p.y, p.z) : p;

        float SkinF(Vector3 p)
        {
            var r = R(p);
            float t = torsoLines.On(torsoFlesh.Into(trunk.Eval(p), r, 0.018f), r);
            float limb = hand.Into(arm.Eval(r), r, 0.008f), low = leg.Eval(r);
            if (Mathf.Min(limb, low) < 0.05f) { limb = limbFlesh.Into(limb, r, 0.014f); low = limbFlesh.Into(low, r, 0.014f); }
            low = Apart(low, r, 0.012f);
            if (!foot.Far(r, low, 0.02f)) low = Sdf.Both(Sdf.Union(Sdf.Union(low, foot.Eval(r), 0.018f), toes.Eval(r), 0.006f), -r.y, 0.006f);
            limb = limbLines.On(limb, r); low = limbLines.On(low, r);
            float d = Mathf.Min(Sdf.Union(t, limb, 0.030f), Sdf.Union(t, low, 0.040f));
            return p.y > headY - 0.10f ? Sdf.Union(d, HeadF(p), 0.012f) : d;
        }
    }
}
