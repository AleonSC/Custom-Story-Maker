using System;
using UnityEngine;

namespace StoryMaker
{
    public static class PoseNames
    {
        /// <summary>Animations authors can pick. Order is the order shown in menus.</summary>
        public static readonly string[] All =
        {
            "Idle", "Talk", "Wave", "Nod", "Shake head", "Point", "Shrug", "Think", "Clap", "Cheer", "Laugh", "Cry", "Angry", "Scared", "Bow", "Salute",
            "Hands on hips", "Arms crossed", "Hands up", "Reach out", "Pick up", "Push", "Punch", "Dance", "Dance 2", "Jump for joy",
            "Sit", "Sit on floor", "Kneel", "Lean", "Lie down", "Fall down", "Sleep", "Walk", "Run", "Sneak", Smoking.Standing, Smoking.Leaning
        };
        /// <summary>Animations that hold a position instead of looping back to idle.</summary>
        public static bool IsHeld(string n) => n == "Sit" || n == "Sit on floor" || n == "Kneel" || n == "Lie down" || n == "Sleep" || n == "Fall down" || n == "Lean" || n == Smoking.Leaning || n == "Hands on hips" || n == "Arms crossed";
        public static bool Exists(string n) => Array.IndexOf(All, n) >= 0;
        /// <summary>Played by the fighting itself, so not offered in menus.</summary>
        public static readonly string[] Fights = { "Aim", "Guard", "On guard", "Swing right", "Swing left", "Chop", "Stab", "Jab right", "Jab left", "Throw", "Reload", "Hurt" };
        public static bool IsFight(string n) => n != null && Array.IndexOf(Fights, n) >= 0;
    }

    /// <summary>Joint angles in degrees. Zero = standing straight with arms hanging down.</summary>
    public sealed class BodyPose
    {
        public readonly Vector3[] rot = new Vector3[Skeleton.Count];
        public Vector3 hips;              // offset as a fraction of hip height

        public void Clear() { Array.Clear(rot, 0, rot.Length); hips = Vector3.zero; }

        /// <summary>side: -1 left, 1 right. forward/outward raise the arm, twist turns it, elbow bends it.</summary>
        public void Arm(int side, float forward, float outward, float elbow, float twist = 0, float wrist = 0)
        {
            int a = side < 0 ? (int)Bone.UpperArmL : (int)Bone.UpperArmR;
            rot[a] = new Vector3(-forward, twist * side, outward * side);
            rot[a + 1] = new Vector3(-elbow, 0, 0);
            rot[a + 2] = new Vector3(-wrist, 0, 0);
        }
        public void Leg(int side, float forward, float knee, float outward = 0, float foot = 0)
        {
            int l = side < 0 ? (int)Bone.ThighL : (int)Bone.ThighR;
            rot[l] = new Vector3(-forward, 0, outward * side);
            rot[l + 1] = new Vector3(knee, 0, 0);
            rot[l + 2] = new Vector3(foot, 0, Mathf.Abs(outward) < 9 ? -outward * side : 0);                    // the sole stays flat
        }
        public ref Vector3 this[Bone b] => ref rot[(int)b];
    }

    /// <summary>All character animation, as functions of time.</summary>
    public static class PoseLibrary
    {
        static float Sin(float x) => Mathf.Sin(x);
        static float Pulse(float t, float period) => 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * t / period);
        static Vector3 E(float x, float y = 0, float z = 0) => new Vector3(x, y, z);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <param name="phase">For walking and running: distance-driven step cycle, in radians.</param>
        public static void Evaluate(string anim, float t, float phase, BodyPose p)
        {
            p.Clear();
            Stand(t, p);
            switch (anim)
            {
                case "Walk": Stride(phase, 26, 38, 22, 4, 0.012f, p); break;
                case "Run":
                    Stride(phase, 44, 82, 42, 12, 0.03f, p);
                    p.Arm(-1, 42 * Sin(phase) + 4, 8, 85); p.Arm(1, -42 * Sin(phase) + 4, 8, 85);
                    break;
                case "Sneak":
                    Stride(phase, 26, 30, 10, 22, 0.01f, p);
                    foreach (int s in new[] { -1, 1 }) { p[s < 0 ? Bone.ThighL : Bone.ThighR].x -= 34; p[s < 0 ? Bone.CalfL : Bone.CalfR].x += 52; p.Arm(s, 28 + 8 * s * Sin(phase), 14, 70); }
                    p.hips.y = -0.17f; p[Bone.Head] = E(-18);
                    break;
                case "Fall": // in the air
                    p.Leg(-1, 30, 45); p.Leg(1, 5, 25); p.Arm(-1, 20, 55, 30); p.Arm(1, 20, 55, 30); break;

                case "Talk":
                {
                    float a = Sin(t * 2.1f), b = Sin(t * 3.3f + 1);
                    p.Arm(1, 26 + 10 * a, 10 + 5 * b, 62 + 18 * b, -12); p.Arm(-1, 14 + 8 * b, 8, 38 + 16 * a, -8);
                    p[Bone.Head] = E(2 + 3 * Sin(t * 4.1f), 5 * Sin(t * 1.3f), 2 * a); p[Bone.Chest].y = 3 * a;
                    break;
                }
                case "Wave": p.Arm(1, 10, 138 + 4 * Sin(t * 7), 32 + 22 * Sin(t * 9), 60); p[Bone.ForearmR] = E(-20, 0, 26 * Sin(t * 9)); p[Bone.Head].z = -5; p[Bone.Chest].z = 3; break;
                case "Nod": p[Bone.Head] = E(5 + 13 * Sin(t * 7)); break;
                case "Shake head": p[Bone.Head] = E(4, 26 * Sin(t * 7)); break;
                case "Point": p.Arm(1, 86 + 1.5f * Sin(t * 2), 4, 4); p[Bone.Chest].y = -12; p[Bone.Head].y = 8; break;
                case "Shrug":
                {
                    float k = Pulse(Mathf.Min(t, 1.6f), 1.6f);
                    foreach (int s in new[] { -1, 1 }) p.Arm(s, 18 * k, 10 + 24 * k, 75 * k, -55 * k);
                    p[Bone.Head] = E(-4 * k, 0, 10 * k); p.hips.y -= 0.004f * k;
                    break;
                }
                case "Think": p.Arm(1, 34, 26, 146, -56); p[Bone.HandR] = E(14, -20, 17); p.Arm(-1, 9, 18, 90, -68); p[Bone.HandL] = E(16, -22, 21); p[Bone.Head] = E(8 + 2 * Sin(t), 10 + 4 * Sin(t * 0.7f), 5); break;
                case "Clap": { float k = Pulse(t, 0.42f); foreach (int s in new[] { -1, 1 }) p.Arm(s, 48, 4, 72, -14 - 26 * (1 - k)); p[Bone.Head].x = 3; break; }
                case "Cheer":
                {
                    float k = Pulse(t, 0.55f);
                    p.Arm(-1, 20, 150 + 8 * k, 25 - 15 * k); p.Arm(1, 20, 150 + 8 * k, 25 - 15 * k); p.hips.y = 0.05f * k; p[Bone.Head] = E(-14);
                    p.Leg(-1, 8 * (1 - k), 16 * (1 - k), 4); p.Leg(1, 8 * (1 - k), 16 * (1 - k), 4);
                    break;
                }
                case "Laugh":
                {
                    float k = Pulse(t, 0.3f);
                    p[Bone.Spine] = E(10 + 3 * k); p[Bone.Chest] = E(6 + 3 * k); p[Bone.Head] = E(-12 + 4 * k);
                    p.Arm(1, 34, -8, 98, -50); p.Arm(-1, 30, -8, 104, -54);
                    break;
                }
                case "Cry":
                {
                    float k = Sin(t * 9) * 1.6f;
                    p[Bone.Spine] = E(10); p[Bone.Chest] = E(14 + k); p[Bone.Head] = E(26 + k);
                    p.Arm(1, 72, -10, 134, -30); p.Arm(-1, 72, -10, 134, -30);
                    break;
                }
                case "Angry":
                    p[Bone.Chest] = E(10); p[Bone.Head] = E(-4, 5 * Sin(t * 5)); p.Arm(-1, -8, 22, 34 + 4 * Sin(t * 16)); p.Arm(1, 58 + 14 * Sin(t * 7), 6, 74); p.Leg(-1, 6, 4, 8); p.Leg(1, -4, 4, 8); break;
                case "Scared":
                {
                    float k = Sin(t * 24) * 1.2f;
                    p.hips.y = -0.06f; p.Leg(-1, 20, 38, 3); p.Leg(1, 20, 38, 3); p[Bone.Spine] = E(12 + k); p[Bone.Head] = E(-6, 14 * Sin(t * 1.7f) + k);
                    p.Arm(-1, 52, -4, 122, -36 + k); p.Arm(1, 52, -4, 122, -36 + k);
                    break;
                }
                case "Bow": { float k = Pulse(Mathf.Min(t, 2.2f), 2.2f); p[Bone.Hips] = E(22 * k); p[Bone.Spine] = E(22 * k); p[Bone.Head] = E(14 * k); p.Leg(-1, 22 * k, 0); p.Leg(1, 22 * k, 0); p.Arm(1, 30 * k, -8 * k, 85 * k, -50 * k); break; }
                case "Salute": p.Arm(1, 26, 74, 134, 20); p[Bone.Chest] = E(-4); break;
                case "Hands on hips": foreach (int s in new[] { -1, 1 }) { p.Arm(s, -45, 8, 91, -20); p[s < 0 ? Bone.HandL : Bone.HandR] = E(-21, 8 * s, 0); } p[Bone.Chest] = E(-3); break;
                case "Arms crossed": p.Arm(1, 21, 25, 93, -71); p[Bone.HandR] = E(8, 16, -22); p.Arm(-1, 11, 26, 92, -80); p[Bone.HandL] = E(2, -14, 11); p[Bone.Head].x = 2; break;
                case "Hands up": foreach (int s in new[] { -1, 1 }) p.Arm(s, 4, 96, 88 + 2 * Sin(t * 3), 88); p[Bone.Head].x = -4; break;
                case "Reach out": p.Arm(1, 80 + 3 * Sin(t * 2), 2, 12, 0, 12); p[Bone.Chest] = E(8, -10); break;
                case "Pick up":
                {
                    float k = Pulse(Mathf.Min(t, 1.6f), 1.6f);
                    p.hips.y = -0.34f * k; p.hips.z = -0.08f * k; p.Leg(-1, 78 * k, 104 * k, 0, -26 * k); p.Leg(1, 58 * k, 104 * k, 0, 24 * k);
                    p[Bone.Spine] = E(28 * k); p[Bone.Chest] = E(18 * k); p.Arm(1, 62 * k, 0, 8 + 10 * k); p.Arm(-1, 34 * k, 6, 50 * k);
                    break;
                }
                case "Push": { float k = Sin(t * 3); p[Bone.Hips] = E(16); p[Bone.Head] = E(-14); p.Leg(-1, 34, 26, 0, 8); p.Leg(1, -14, 12, 0, 18); p.hips.y = -0.07f; foreach (int s in new[] { -1, 1 }) p.Arm(s, 92, 2, 14 + 6 * k, 0, 50); break; }
                case "Punch":
                {
                    float c = t % 0.9f, k = c < 0.15f ? c / 0.15f : Mathf.Max(0, 1 - (c - 0.15f) / 0.5f);
                    p[Bone.Chest] = E(6, -34 * k + 12); p.Arm(1, 60 + 28 * k, 6, 115 - 108 * k); p.Arm(-1, 58, 2, 122, -14); p.Leg(-1, 18, 16); p.Leg(1, -14, 12, 0, 6); p.hips.y = -0.03f;
                    break;
                }
                // ---- Fighting. The arms that hold a weapon are placed afterwards by the character's view. ----
                case "Aim": Ready(p); p[Bone.Chest] = E(3, -14); p[Bone.Head] = E(2, 12, 3); p.Arm(1, 80, 4, 14); p.Arm(-1, 62, -12, 40, -20); break;
                case "Guard": Ready(p); p[Bone.Chest] = E(6, -16); p[Bone.Head] = E(0, 14); p.Arm(1, 44, 4, 112, -14); p.Arm(-1, 62, 0, 104, -14); break;
                case "On guard": Ready(p); p[Bone.Chest] = E(4, -10); p[Bone.Head] = E(0, 9); p.Arm(1, 34, 10, 64); p.Arm(-1, 14, 16, 46, -14); break;
                case "Swing right": Swing(t, 1, p); break;
                case "Swing left": Swing(t, -1, p); break;
                case "Chop":
                {
                    float up = MathX.Smooth(0f, 0.13f, t), down = MathX.Smooth(0.14f, 0.26f, t), back = MathX.Smooth(0.36f, 0.6f, t), lift = up * (1 - down);
                    Ready(p); down *= 1 - back;
                    p[Bone.Spine] = E(-10 * lift + 16 * down); p[Bone.Chest] = E(-8 * lift + 16 * down, -10 * lift + 10 * down); p[Bone.Head] = E(6 * lift - 14 * down);
                    p.Arm(1, 60 + 105 * lift - 6 * down, 8, 70 - 6 * lift - 52 * down); p.Arm(-1, 40, 8, 80);
                    break;
                }
                case "Stab":
                {
                    float wind = MathX.Smooth(0f, 0.1f, t), go = MathX.Smooth(0.1f, 0.19f, t) * (1 - MathX.Smooth(0.28f, 0.5f, t)); wind *= 1 - MathX.Smooth(0.1f, 0.19f, t);
                    Ready(p); p[Bone.Chest] = E(4 + 10 * go, 22 * wind - 34 * go); p[Bone.Head] = E(-4 * go, -16 * wind + 26 * go); p.hips.z = 0.05f * go; p.Leg(-1, 16 + 16 * go, 14 + 10 * go);
                    p.Arm(1, 34 - 40 * wind + 54 * go, 8, 88 + 20 * wind - 82 * go, 0, 40 * go); p.Arm(-1, 36 - 30 * go, 10, 84 - 20 * go);
                    break;
                }
                case "Jab right": Jab(t, 1, p); break;
                case "Jab left": Jab(t, -1, p); break;
                case "Throw":
                {
                    float wind = MathX.Smooth(0f, 0.2f, t), go = MathX.Smooth(0.22f, 0.36f, t), back = MathX.Smooth(0.5f, 0.75f, t); wind *= 1 - go; go *= 1 - back;
                    Ready(p); p[Bone.Chest] = E(-8 * wind + 16 * go, 34 * wind - 26 * go); p[Bone.Head] = E(0, -26 * wind + 20 * go);
                    p.Arm(1, 20 + 60 * wind + 50 * go, 8 + 66 * wind + 6 * go, 40 + 64 * wind - 26 * go); p.Arm(-1, 30 + 44 * wind - 30 * go, 10, 40 - 24 * wind);
                    break;
                }
                case "Reload": Ready(p); p[Bone.Head] = E(16, -6); p[Bone.Chest] = E(5); p.Arm(1, 44, 2, 78, -12); p.Arm(-1, 40 - 14 * Pulse(t, 0.7f), 0, 92 - 26 * Pulse(t, 0.7f), -34); break;
                case "Hurt":
                {
                    float k = MathX.Smooth(0f, 0.06f, t) * (1 - MathX.Smooth(0.1f, 0.42f, t));
                    p[Bone.Spine] = E(12 * k); p[Bone.Chest] = E(12 * k, 16 * k); p[Bone.Head] = E(14 * k, -12 * k, 8 * k); p.hips.y -= 0.03f * k; p.hips.z = -0.05f * k; p.Leg(-1, 14 * k, 18 * k); p.Leg(1, -4 * k, 12 * k);
                    p.Arm(1, 40 * k, 10 + 10 * k, 12 + 70 * k, -30 * k); p.Arm(-1, 30 * k, 10 + 10 * k, 12 + 78 * k, -30 * k);
                    break;
                }

                case "Dance":
                {
                    float b = t * 2 * Mathf.PI * 1.05f, s1 = Sin(b), c1 = Mathf.Abs(Sin(b));
                    p.hips = E(0.05f * s1, -0.035f * c1); p[Bone.Hips] = E(0, 10 * s1, 6 * s1); p[Bone.Chest] = E(0, -16 * s1, -7 * s1); p[Bone.Head] = E(6 * c1, 8 * s1);
                    p.Leg(-1, 14 * c1 + 8 * s1, 26 * c1, 5); p.Leg(1, 14 * c1 - 8 * s1, 26 * c1, 5);
                    p.Arm(-1, 40 + 34 * s1, 24, 86); p.Arm(1, 40 - 34 * s1, 24, 86);
                    break;
                }
                case "Dance 2":
                {
                    float b = t * 2 * Mathf.PI * 0.9f, s1 = Sin(b), s2 = Sin(b * 2);
                    p.hips = E(0.04f * s1, -0.03f - 0.02f * s2); p[Bone.Hips] = E(0, 22 * s1); p[Bone.Chest] = E(4, -26 * s1); p.Leg(-1, 14 + 10 * s2, 28, 8); p.Leg(1, 14 - 10 * s2, 28, 8);
                    p.Arm(1, 12, 110 + 34 * s1, 30); p.Arm(-1, 12, 110 - 34 * s1, 30); p[Bone.Head] = E(0, 12 * s1, 6 * s2);
                    break;
                }
                case "Jump for joy":
                {
                    float c = (t % 0.8f) / 0.8f, up = Mathf.Max(0, Sin(c * Mathf.PI * 1.5f - 0.6f)), crouch = Mathf.Max(0, 1 - up * 3);
                    p.hips.y = 0.32f * up - 0.08f * crouch; p.Arm(-1, 10, 150 * Mathf.Min(1, up * 2) + 16, 20); p.Arm(1, 10, 150 * Mathf.Min(1, up * 2) + 16, 20);
                    p.Leg(-1, 24 * crouch + 26 * up, 46 * crouch + 70 * up, 0, 20 * up); p.Leg(1, 24 * crouch, 46 * crouch + 40 * up, 0, 20 * up);
                    break;
                }

                case "Sit": p.hips.y = -0.42f; p.Leg(-1, 88, 86, 5); p.Leg(1, 88, 86, 5); foreach (int s in new[] { -1, 1 }) { p.Arm(s, -16, 35, 68, -73); p[s < 0 ? Bone.HandL : Bone.HandR] = E(41, -21 * s, 27 * s); } break;
                case "Sit on floor": p.hips.y = -0.86f; p[Bone.Spine] = E(12); p.Leg(-1, 98, 128, 38); p.Leg(1, 98, 128, 38); p.Arm(-1, 38, 14, 34); p.Arm(1, 38, 14, 34); break;
                case "Kneel": p.hips.y = -0.44f; p.Leg(-1, 88, 92, 0, 0); p.Leg(1, 0, 92, 0, 50); p.Arm(-1, 4, 32, 51, -60); p[Bone.HandL] = E(28, 21, -24); p.Arm(1, 6, 8, 20); p[Bone.Head].x = 10; break;
                case "Lean": p[Bone.Hips] = E(-9); p[Bone.Head] = E(10); p.Leg(-1, 6, 4, 0); p.Leg(1, 34, 52, 0, 10); p.Arm(1, 21, 25, 93, -71); p[Bone.HandR] = E(8, 16, -22); p.Arm(-1, 11, 26, 92, -80); p[Bone.HandL] = E(2, -14, 11); break;
                // The right arm is put exactly where the cigarette needs it afterwards.
                case Smoking.Standing: case Smoking.Leaning:
                {
                    float up = Smoking.Lift(t), draw = Smoking.Draw(t), blow = Smoking.Breathe(t);
                    // Hips and shoulders against the wall, one foot well out in front of it and the other flat on it.
                    if (anim == Smoking.Leaning) { p[Bone.Hips] = E(-5); p.hips = V(0, -0.0055f, -0.165f); p.Leg(-1, 9, 5, 2); p.Leg(1, 41, 108, 3, 24); p.Arm(-1, 14, 2, 88, -78); p.Arm(1, 18 + 22 * up, 4, 118, -20 - 14 * up); }
                    else { p[Bone.Hips] = E(0, 0, 3); p.hips = E(0.02f, -0.006f); p.Leg(-1, -2, 3, 4); p.Leg(1, 12, 16, 7, 2); p[Bone.Spine] = E(0, 0, -3); p.Arm(-1, 3, 7, 18, 8); p.Arm(1, 12 + 28 * up, 8, 24 + 96 * up, -10 - 24 * up); }
                    p[Bone.Chest] = E(-1 - 3 * draw + 2 * blow, -4 * up); p[Bone.Head] = E((anim == Smoking.Leaning ? 8 : 1) + 4 * up - 11 * blow, 10 - 6 * up + 3 * Sin(t * 0.37f) * (1 - up));
                    break;
                }
                case "Lie down": Lie(p); break;
                case "Sleep": Lie(p); p[Bone.Chest].x = 1.6f * Sin(t * 1.4f); p[Bone.Head] = E(6, 28); p.Arm(1, 24, 8, 86, -56); break;
                case "Fall down":
                {
                    float k = MathX.Ease("Bounce", Mathf.Clamp01(t / 0.9f));
                    var up = new BodyPose(); Stand(t, up); Lie(p);
                    for (int i = 0; i < Skeleton.Count; i++) p.rot[i] = Vector3.Lerp(up.rot[i], p.rot[i], k);
                    p.hips = Vector3.Lerp(up.hips, p.hips, k); p.Arm(-1, 10, 60 * k + 6, 20); p.Arm(1, -10, 48 * k + 6, 30); p.Leg(1, 14 * k, 30 * k, 8 * k);
                    break;
                }
            }
        }

        /// <summary>Feet apart, knees soft.</summary>
        static void Ready(BodyPose p) { p.Leg(-1, 16, 14, 3); p.Leg(1, -12, 12, 5, 4); p.hips.y = -0.025f; }

        /// <summary>A sideways cut that starts on one side and ends on the other.</summary>
        static void Swing(float t, int from, BodyPose p)
        {
            float wind = MathX.Smooth(0f, 0.1f, t), go = MathX.Smooth(0.1f, 0.24f, t), back = MathX.Smooth(0.34f, 0.58f, t);
            float turn = from * (46 * wind * (1 - go) - 44 * go * (1 - back)), reach = go * (1 - back);
            Ready(p);
            p[Bone.Spine] = E(4, turn * 0.35f); p[Bone.Chest] = E(6, turn * 0.65f); p[Bone.Head] = E(0, -turn * 0.75f);
            // Outward turns the straight arm round the body, so it sweeps instead of pumping.
            float side = from * (1 - 2 * go);
            p[Bone.UpperArmR] = E(-(66 + 10 * reach), Mathf.Lerp(0, 52 * side, Mathf.Max(wind, go) * (1 - back)), 0); p[Bone.ForearmR] = E(-(74 - 58 * Pulse(Mathf.Clamp(t - 0.06f, 0, 0.3f), 0.3f) - 10 * wind) ); p[Bone.HandR] = E(-10, 0, 0);
            p.Arm(-1, 34 - 18 * reach, 14 + 14 * reach, 76 - 20 * reach);
        }

        static void Jab(float t, int side, BodyPose p)
        {
            float k = MathX.Smooth(0.03f, 0.11f, t) * (1 - MathX.Smooth(0.15f, 0.34f, t));
            Evaluate("Guard", t, 0, p);
            p[Bone.Chest] = E(6 + 4 * k, side > 0 ? -16 - 26 * k : -16 + 44 * k); p[Bone.Head] = E(0, side > 0 ? 14 + 24 * k : 14 - 40 * k);
            p.Arm(side, side > 0 ? 44 + 42 * k : 62 + 26 * k, 4 - 6 * k, side > 0 ? 112 - 106 * k : 104 - 98 * k, -14 + 14 * k);
        }

        static void Stand(float t, BodyPose p)
        {
            float b = Sin(t * 1.5f);
            p[Bone.Chest] = E(-1 + 0.8f * b); p[Bone.Head] = E(1 - 0.6f * b, 2.5f * Sin(t * 0.43f)); p[Bone.Spine] = E(1);
            p.Arm(-1, 1 + b, 10 + 0.6f * b, 12, -6); p.Arm(1, 1 + b, 10 + 0.6f * b, 12, -6);
            p.Leg(-1, 0, 1, 0.3f); p.Leg(1, 0, 1, 0.3f);
        }

        static void Lie(BodyPose p)
        {
            p[Bone.Hips] = E(-90); p.hips.y = -0.885f; p[Bone.Spine] = E(0); p[Bone.Chest] = E(0); p[Bone.Head] = E(4);
            p.Leg(-1, 0, 2, 5, 25); p.Leg(1, 0, 2, 5, 25); p.Arm(-1, 2, 16, 12); p.Arm(1, 2, 16, 12);
        }

        static void Stride(float ph, float swing, float lift, float arms, float lean, float bob, BodyPose p)
        {
            foreach (int s in new[] { -1, 1 })
            {
                float a = ph + (s > 0 ? 0 : Mathf.PI), f = Sin(a);
                float bend = Mathf.Max(0, Mathf.Cos(a + 0.35f));                 // knee lifts while the leg swings forward
                p.Leg(s, swing * f + 0.22f * lift * bend, 5 + lift * bend, -2, 10 * Mathf.Max(0, -f) - 14 * Mathf.Max(0, f) * (1 - bend));
                p.Arm(s, -arms * f, 7, 14 + 0.5f * arms * Mathf.Max(0, -f), -4);
            }
            p.hips.y = bob * Mathf.Cos(2 * ph) - bob;
            p[Bone.Hips] = E(lean, -5 * Sin(ph)); p[Bone.Chest] = E(1, 9 * Sin(ph)); p[Bone.Head] = E(-lean * 0.8f, -4 * Sin(ph));
        }
    }

}
