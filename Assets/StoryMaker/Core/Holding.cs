using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// Where weapons go in the hands and where the hands go. Everything is in the character's own space before its scale:
    /// feet at the origin, facing +Z. A weapon points along its +X with +Y up.
    /// </summary>
    public static class Holding
    {
        /// <summary>Where a weapon is: its grip, the way it points and which way up it is.</summary>
        public struct Frame
        {
            public Vector3 grip, dir, up;
            public Frame(Vector3 grip, Vector3 dir, Vector3 up)
            {
                this.grip = grip; this.dir = dir.normalized;
                up -= this.dir * Vector3.Dot(up, this.dir);
                if (up.sqrMagnitude < 1e-6f) up = Vector3.Cross(this.dir, Vector3.right);
                this.up = up.normalized;
            }
            public Quaternion Rotation => MathX.Axes(dir, up, Vector3.Cross(dir, up));
            public static Frame Lerp(Frame a, Frame b, float k) => new Frame(Vector3.Lerp(a.grip, b.grip, k), Vector3.Lerp(a.dir, b.dir, k), Vector3.Lerp(a.up, b.up, k));
        }

        public struct Hands { public ArmReach.Bend right, left; public Quaternion rightHand, leftHand; public bool useLeft; }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static bool IsLong(WeaponKind k) => k.hold == Hold.Long;
        /// <summary>Weapons that are pointed at things, rather than swung.</summary>
        public static bool Points(Hold h) => h == Hold.Pistol || h == Hold.Long || h == Hold.Bow || h == Hold.Staff;

        /// <summary>How a weapon is turned in the right hand, whose fingers point along its own -Y and whose thumb is on the +Z side.</summary>
        public static Quaternion InHand(Hold h)
        {
            if (h != Hold.Blade && h != Hold.Staff && h != Hold.Fists) return MathX.Axes(V(0, -1, 0), V(0, 0, 1), V(-1, 0, 0));
            // A handle runs across the palm. Blades lean forward a little, so they don't stick straight out when the arm hangs down.
            float a = h == Hold.Blade ? 38 * MathX.Deg : 0, s = Mathf.Sin(a), c = Mathf.Cos(a);
            return MathX.Axes(V(0, -s, c), V(0, c, s), V(-1, 0, 0));
        }

        /// <summary>Where the weapon's own origin goes in the right hand bone's space.</summary>
        public static Vector3 Origin(WeaponKind k, Vector3 palm, float size) => palm - InHand(k.hold) * (k.grip * size);

        /// <summary>Walking around with it. Only for weapons that need more than an arm hanging down.</summary>
        public static bool Carry(Hold h, Vector3 right, Vector3 left, float reach, out Frame f)
        {
            var mid = (right + left) / 2;
            switch (h)
            {
                case Hold.Long: f = new Frame(mid + V(0.1f, -0.3f, 0.2f) * reach, V(-0.62f, -0.42f, 0.66f), V(0, 1, 0.35f)); return true;
                case Hold.Staff: f = new Frame(right + V(0.1f, -0.3f, 0.25f) * reach, V(0.03f, 1, 0.12f), V(0, 0, -1)); return true;
                default: f = default; return false;
            }
        }

        /// <summary>Pointing it at something, seen from a third person.</summary>
        public static Frame Aim(Hold h, Vector3 right, Vector3 left, Vector3 dir, float reach)
        {
            var side = Vector3.Cross(Vector3.up, dir); side = side.sqrMagnitude < 1e-4f ? Vector3.right : side.normalized;
            var up = Vector3.Cross(dir, side); var mid = (right + left) / 2;
            switch (h)
            {
                case Hold.Long: return new Frame(Vector3.Lerp(mid, right, 0.72f) + (dir * 0.3f + up * 0.05f) * reach, dir, up);
                case Hold.Bow: return new Frame(Vector3.Lerp(mid, right, 0.55f) + (dir * 0.46f + up * 0.1f) * reach, dir, up);
                case Hold.Staff: { var lean = (dir + up * 0.75f).normalized; return new Frame(right + (dir * 0.42f - side * 0.04f - up * 0.02f) * reach, lean, -dir); }
                default: return new Frame(Vector3.Lerp(mid, right, 0.3f) + (dir * 0.46f + up * 0.13f) * reach, dir, up);
            }
        }

        /// <summary>An attack where the weapon leads and the arm follows. False for the ones that are only a pose.</summary>
        /// <param name="weight">How much of it to use, so it eases in and out of the pose.</param>
        public static bool Strike(string name, Vector3 right, Vector3 left, Vector3 dir, float reach, float t, out Frame f, out float weight)
        {
            weight = 1;
            if (name == "Stab")
            {
                float wind = MathX.Smooth(0f, 0.1f, t) * (1 - MathX.Smooth(0.1f, 0.19f, t)), go = MathX.Smooth(0.1f, 0.19f, t) * (1 - MathX.Smooth(0.28f, 0.5f, t));
                f = new Frame(right + V(0.02f, -0.14f + 0.06f * go, 0) * reach + dir * ((0.2f - 0.16f * wind + 0.28f * go) * reach), dir, Vector3.up);
                weight = MathX.Smooth(0f, 0.06f, t) * (1 - MathX.Smooth(0.36f, 0.52f, t));
                return true;
            }
            if (name == "Swing right" || name == "Swing left")
            {
                float go = MathX.Smooth(0.09f, 0.25f, t); bool fromRight = name == "Swing right";
                float arm = fromRight ? Mathf.Lerp(82, -52, go) : Mathf.Lerp(-58, 70, go), blade = arm + (fromRight ? 40 - 80 * go : -36 + 72 * go);
                Vector3 To(float a, float y) => V(Mathf.Sin(a * MathX.Deg), y, Mathf.Cos(a * MathX.Deg));
                f = new Frame(Vector3.Lerp((right + left) / 2, right, 0.6f) + (To(arm, -0.32f + 0.1f * Mathf.Sin(go * 3.1f)) * 0.44f + V(0, 0.02f, 0)) * reach, To(blade, 0.34f - 0.4f * go) + V(0, dir.y * go, 0), Vector3.up);
                weight = MathX.Smooth(0f, 0.09f, t) * (1 - MathX.Smooth(0.36f, 0.58f, t));
                return true;
            }
            f = default;
            return false;
        }

        // ---- First person: the same, but measured from the eyes with +Z straight ahead ----

        static float Beat(float t, float from, float to) => MathX.Smooth(from, to, t);

        /// <param name="strike">The attack being made, or null.</param>
        /// <param name="kick">0-1, just after a shot.</param>
        public static Frame View(WeaponKind k, string strike, float t, float kick)
        {
            Frame rest;
            switch (k.hold)
            {
                case Hold.Pistol: rest = new Frame(V(0.11f, -0.17f, 0.42f), V(-0.045f, 0.02f, 1), Vector3.up); break;
                case Hold.Long: rest = new Frame(V(0.14f, -0.24f, 0.3f), V(-0.06f, 0.03f, 1), Vector3.up); break;
                case Hold.Bow: rest = new Frame(V(0.08f, -0.13f, 0.46f), V(-0.02f, 0, 1), V(0.28f, 1, 0)); break;
                case Hold.Staff: rest = new Frame(V(0.25f, -0.3f, 0.42f), V(-0.16f, 1, 0.45f), V(0, 0, -1)); break;
                case Hold.Thrown: rest = new Frame(V(0.2f, -0.21f, 0.38f), V(0, 0.3f, 1), Vector3.up); break;
                case Hold.Fists: rest = new Frame(V(0.17f, -0.23f, 0.33f), V(-0.2f, 1, 0.3f), V(0, 0, -1)); break;
                default: rest = new Frame(V(0.24f, -0.25f, 0.4f), V(-0.22f, 1, 0.55f), V(0, 0.3f, -1)); break;
            }
            if (kick > 0) { rest.grip += V(0, 0.018f, -0.05f) * kick; rest = new Frame(rest.grip, rest.dir + Vector3.up * (0.13f * kick), rest.up); }
            Frame a, b; float back;
            switch (strike)
            {
                case "Swing right": a = new Frame(V(0.34f, -0.1f, 0.34f), V(0.85f, 0.75f, 0.1f), V(0.5f, -0.4f, -0.6f)); b = new Frame(V(-0.2f, -0.24f, 0.42f), V(-0.95f, -0.12f, 0.5f), V(0.4f, 0.3f, -0.6f)); back = 0.34f; break;
                case "Swing left": a = new Frame(V(-0.16f, -0.1f, 0.36f), V(-0.9f, 0.7f, 0.15f), V(-0.5f, -0.4f, -0.6f)); b = new Frame(V(0.3f, -0.24f, 0.42f), V(0.95f, -0.12f, 0.5f), V(-0.4f, 0.3f, -0.6f)); back = 0.34f; break;
                case "Chop": a = new Frame(V(0.18f, 0.02f, 0.3f), V(0.1f, 0.9f, -0.35f), V(0, -0.3f, -1)); b = new Frame(V(0.08f, -0.26f, 0.48f), V(-0.12f, -0.2f, 1), V(0, 1, 0.2f)); back = 0.36f; break;
                case "Stab": a = new Frame(V(0.2f, -0.2f, 0.24f), V(-0.1f, 0.04f, 1), Vector3.up); b = new Frame(V(0.08f, -0.13f, 0.54f), V(-0.04f, 0, 1), Vector3.up); back = 0.28f; break;
                case "Jab right": a = new Frame(V(0.19f, -0.2f, 0.27f), V(-0.2f, 1, 0.1f), V(0, 0, -1)); b = new Frame(V(0.04f, -0.08f, 0.6f), V(-0.95f, 0.35f, 0), V(0, 0, -1)); back = 0.15f; break;
                case "Throw": a = new Frame(V(0.27f, 0.06f, 0.2f), V(0, 1, -0.2f), V(0, 0, -1)); b = new Frame(V(0.05f, -0.16f, 0.56f), V(0, -0.2f, 1), Vector3.up); back = 0.48f; break;
                case "Reload": { float dip = Beat(t, 0, 0.18f) * (1 - Beat(t, 0.62f, 0.85f)); return Frame.Lerp(rest, new Frame(rest.grip + V(-0.03f, -0.07f, -0.05f), V(-0.45f, 0.5f, 1), V(-0.5f, 1, 0)), dip); }
                default: return rest;
            }
            float hit = strike == "Throw" ? 0.24f : strike == "Jab right" ? 0.03f : 0.1f, over = strike == "Throw" ? 0.12f : strike == "Stab" || strike == "Jab right" ? 0.08f : 0.14f;
            var f = Frame.Lerp(rest, a, Beat(t, 0, hit));
            f = Frame.Lerp(f, b, Beat(t, hit, hit + over));
            return Frame.Lerp(f, rest, Beat(t, back, back + 0.24f));
        }

        /// <summary>Where the empty left fist is in first person.</summary>
        public static Vector3 LeftFist(string strike, float t)
        {
            var at = V(-0.17f, -0.23f, 0.34f);
            return strike == "Jab left" ? Vector3.Lerp(at, V(-0.03f, -0.08f, 0.6f), Beat(t, 0.03f, 0.11f) * (1 - Beat(t, 0.15f, 0.34f))) : at;
        }

        // ---- Hands ----

        /// <summary>Bends both arms so the hands are where the weapon needs them.</summary>
        /// <param name="palm">From <see cref="CharacterBuilder.Palm"/>.</param>
        /// <param name="right">The shoulders.</param>
        public static Hands Reach(WeaponKind k, Frame f, float size, Vector3 palm, Vector3 right, Vector3 left, float upper, float lower, bool twoHands)
        {
            var h = new Hands();
            var turn = f.Rotation;
            h.rightHand = turn * MathX.Inverse(InHand(k.hold));
            h.right = ArmReach.Solve(right, f.grip - h.rightHand * palm, V(k.hold == Hold.Bow ? 0.9f : 0.5f, -1, -0.25f), upper, lower);
            h.useLeft = twoHands && (k.hold == Hold.Pistol || k.hold == Hold.Long || k.hold == Hold.Bow);
            if (!h.useLeft) return h;
            var side = Vector3.Cross(f.dir, f.up);                          // to the left of the weapon
            var mirrored = V(-palm.x, palm.y, palm.z);
            Vector3 at = f.grip + turn * ((k.support - k.grip) * size), x, y;
            if (k.hold == Hold.Long) { x = (f.up * 0.9f - side * 0.35f).normalized; y = -(f.dir * 0.72f - side * 0.68f); }
            else { x = -side; y = -(f.dir - (k.hold == Hold.Pistol ? f.up * 0.25f : Vector3.zero)); }
            y = (y - x * Vector3.Dot(x, y)).normalized;
            h.leftHand = MathX.Axes(x, y, Vector3.Cross(x, y));
            h.left = ArmReach.Solve(left, at - h.leftHand * mirrored, k.hold == Hold.Bow ? V(-1, -0.15f, -0.4f) : V(-0.55f, -1, -0.1f), upper, lower);
            return h;
        }

        /// <summary>An empty fist held out in front.</summary>
        public static ArmReach.Bend Fist(Vector3 shoulder, Vector3 at, int side, float upper, float lower, Vector3 palm, out Quaternion hand)
        {
            var y = -(at - shoulder - Vector3.up * 0.1f).normalized; var x = Vector3.Cross(Vector3.up, -y).normalized;
            hand = MathX.Axes(x, y, Vector3.Cross(x, y)) * MathX.Euler(0, side < 0 ? 60 : -60, 0);
            return ArmReach.Solve(shoulder, at - hand * V(palm.x * -side * -1, palm.y, palm.z), V(0.5f * side, -1, -0.2f), upper, lower);
        }
    }
}
