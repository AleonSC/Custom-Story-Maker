using System;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Everything for stories off the Earth: the parts, a space station and a base on the moon.</summary>
    public static partial class SetPieces
    {
        const string Hull = "#E3E7EA", HullDark = "#8A939C", Accent = "#E8803A", Screen = "#5FD7F0", Dust = "#A5A39E", Foil = "#D9A441", Cells = "#1E3A78";

        sealed partial class B
        {
            /// <summary>A lit screen facing the way <paramref name="rot"/> turns it, with a few lines on it.</summary>
            public void Display(Vector3 p, float w, float h, Vector3 rot, string color = Screen, string parent = null)
            {
                S("Rounded cube", p, V(w, h, 0.05f), Black, "Plain", rot, parent); var q = MathX.Euler(rot.x, rot.y, rot.z);
                S("Cube", p + q * V(0, 0, 0.025f), V(w * 0.9f, h * 0.86f, 0.012f), "#10303C", "Plain", rot, parent).Glow(0.7f).Ghost();
                for (int i = 0; i < 3; i++) S("Cube", p + q * V((i - 1) * 0.08f * w, h * (0.24f - 0.22f * i), 0.034f), V(w * (0.7f - 0.16f * i), h * 0.07f, 0.006f), color, "Plain", rot, parent).Glow(1.6f).Ghost();
            }

            /// <summary>One wall of a many-sided room. <paramref name="kind"/>: wall, door, port (a round window), view (a big window) or glass.</summary>
            void Side(string kind, Vector3 c, float yaw, float len, float h, string color, string pattern)
            {
                var q = MathX.Euler(0, yaw, 0); var turn = V(0, yaw, 0); Vector3 At3(float x, float y) => c + q * V(x, y, 0);
                switch (kind)
                {
                    case "door":
                        const float w = 1.8f, top = 2.3f; float side = (len - w) / 2;
                        foreach (var s in Both) { S("Cube", At3((w + side) / 2 * s, h / 2), V(side, h, 0.2f), color, pattern, turn); S("Cube", At3((w / 2 - 0.02f) * s, top / 2), V(0.1f, top, 0.26f), Accent, "Plain", turn).Named("Door frame"); }
                        S("Cube", At3(0, (top + h) / 2), V(w, h - top, 0.2f), color, pattern, turn); S("Cube", At3(0, top), V(w + 0.06f, 0.1f, 0.26f), Accent, "Plain", turn).Named("Door frame");
                        break;
                    case "port":
                        S("Wall with round window", At3(0, h / 2), V(len, h, 0.2f), color, pattern, turn); S("Cube", At3(0, h / 2), V(len * 0.6f, h * 0.6f, 0.03f), Glass, "Plain", turn).Shiny(0.95f).Named("Window");
                        break;
                    case "view":
                        S("Cube", At3(0, 0.35f), V(len, 0.7f, 0.2f), color, pattern, turn); S("Cube", At3(0, h - 0.15f), V(len, 0.3f, 0.2f), color, pattern, turn); S("Cube", At3(0, (h + 0.4f) / 2), V(len, h - 1, 0.03f), Glass, "Plain", turn).Shiny(0.95f).Named("Window");
                        break;
                    case "glass":
                        S("Cube", At3(0, 0.25f), V(len, 0.5f, 0.16f), color, pattern, turn); S("Cube", At3(0, (h + 0.5f) / 2), V(len, h - 0.5f, 0.03f), Glass, "Plain", turn).Shiny(0.95f).Named("Window"); S("Cube", At3(0, h - 0.04f), V(len, 0.08f, 0.1f), color, "Plain", turn);
                        break;
                    default: S("Cube", At3(0, h / 2), V(len, h, 0.2f), color, pattern, turn).Named("Wall"); break;
                }
            }

            /// <summary>A room with equal sides around <paramref name="c"/>, the first facing +Z and the rest going clockwise. <paramref name="r"/> is from the middle to a wall.</summary>
            public void Ring(Vector3 c, float r, float h, string color, string pattern, string rib, params string[] sides)
            {
                int n = sides.Length; float half = Mathf.PI / n, len = 2 * r * Mathf.Tan(half);
                for (int i = 0; i < n; i++)
                {
                    float a = 2 * half * i, b = a + half;
                    Side(sides[i], c + V(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r), a / MathX.Deg, len, h, color, pattern);
                    S("Cylinder", c + V(Mathf.Sin(b), 0, Mathf.Cos(b)) * (r / Mathf.Cos(half)) + V(0, h / 2, 0), V(0.3f, h + 0.02f, 0.3f), rib).Named("Rib");
                }
            }

            /// <summary>An eight-sided plate lying flat, <paramref name="r"/> from the middle to an edge.</summary>
            public SceneObject Plate(Vector3 c, float r, float thick, string color, string pattern, string parent = null) => S("Octagon", c, V(r / 0.4619f, r / 0.4619f, thick), color, pattern, V(90, 0, 0), parent);

            /// <summary>A short passage between two rooms, along X or Z.</summary>
            public void Tunnel(Vector3 c, float len, bool alongX, string roof)
            {
                var turn = V(0, alongX ? 90 : 0, 0); var q = MathX.Euler(0, turn.y, 0); const float h = 2.4f;
                S("Cube", c + V(0, 0.05f, 0), V(2, 0.1f, len), HullDark, "Hull panels", turn).Named("Floor"); foreach (var s in Both) { S("Cube", c + q * V(1.02f * s, 0.1f + h / 2, 0), V(0.16f, h, len), Hull, "Hull panels", turn).Named("Wall"); S("Cube", c + q * V(0.93f * s, 0.16f, 0), V(0.03f, 0.05f, len), Screen, "Plain", turn).Glow(1.8f).Ghost().Named("Floor light"); }
                S("Cube", c + V(0, h + 0.18f - 3.3f, 0), V(2.2f, 0.16f, len), Hull, "Hull panels", turn, roof);
            }
        }

        static void AddSpaceParts()
        {
            Piece("Space", "Control console", b =>
            {
                b.S("Cube", V(0, 0.36f, -0.05f), V(2, 0.72f, 0.6f), HullDark, "Hull panels"); b.S("Cube", V(0, 0.83f, 0.08f), V(2.06f, 0.06f, 0.85f), Hull, "Plain", V(12, 0, 0)).Shiny(0.5f); b.S("Cube", V(0, 0.45f, 0.27f), V(1.8f, 0.05f, 0.03f), Accent).Glow(0.6f).Ghost();
                b.Display(V(0, 1.24f, -0.24f), 0.9f, 0.56f, V(-10, 0, 0)); foreach (var s in Both) b.Display(V(0.8f * s, 1.2f, -0.14f), 0.62f, 0.46f, V(-10, -24 * s, 0), s < 0 ? "#7BE08A" : "#F2B93B"); b.S("Cube", V(0, 0.9f, -0.27f), V(1.6f, 0.2f, 0.08f), Iron);
                var tilt = MathX.Euler(12, 0, 0); foreach (var x in Both) for (int i = 0; i < 2; i++) b.S("Row of boxes", V(0, 0.83f, 0.08f) + tilt * V(0.7f * x, 0.035f, 0.02f + i * 0.15f), V(0.5f, 0.09f, 0.05f), new[] { "#E8463A", "#F2B93B", "#7BE08A", Screen }[x + 1 + i], "Plain", V(-78, 0, 0)).Glow(0.8f).Ghost().Named("Buttons");
                b.S("Cube", V(0, 0.83f, 0.08f) + tilt * V(0, 0.035f, 0.1f), V(0.8f, 0.02f, 0.26f), Black, "Checker", V(12, 0, 0)).Ghost().Named("Keyboard"); b.Add(Make.Light(V(0, 1.3f, 0.5f), Screen, 1.2f, 3));
            });
            Piece("Space", "Hologram table", b =>
            {
                b.S("Cut cone", V(0, 0.4f, 0), V(1, 0.8f, 1), HullDark, "Metal", V(180, 0, 0)); b.S("Octagon", V(0, 0.84f, 0), V(1.9f, 1.9f, 0.1f), Hull, "Plain", V(90, 0, 0)).Shiny(0.6f); b.S("Cylinder", V(0, 0.9f, 0), V(1.2f, 0.03f, 1.2f), "#10303C").Glow(0.8f); b.S("Ring", V(0, 0.92f, 0), V(1.36f, 0.06f, 1.36f), Screen).Glow(2.2f).Ghost();
                b.S("Low-poly ball", V(0, 1.55f, 0), V(0.7f, 0.7f, 0.7f), "#5FD7F070").Glow(1.4f).Ghost().Named("Hologram"); b.S("Ring", V(0, 1.55f, 0), V(1.15f, 0.03f, 1.15f), Screen, "Plain", V(18, 0, 12)).Glow(1.6f).Ghost().Named("Orbit"); b.S("Sphere", V(0.53f, 1.44f, -0.14f), V(0.09f, 0.09f, 0.09f), "#F2B93B").Glow(1.6f).Ghost(); b.Add(Make.Light(V(0, 1.7f, 0), Screen, 2.5f, 5));
            });
            Piece("Space", "Sleeping pod", b =>
            {
                b.S("Rounded cube", V(0, 0.3f, 0), V(1.1f, 0.6f, 2.2f), Hull).Shiny(0.6f); b.S("Cube", V(0, 0.1f, 0), V(1.14f, 0.08f, 2.1f), Accent); b.S("Rounded cube", V(0, 0.62f, 0.04f), V(0.86f, 0.14f, 1.9f), "#5B7FA8", "Fabric").Named("Mattress"); b.S("Rounded cube", V(0, 0.73f, -0.68f), V(0.6f, 0.13f, 0.36f), White, "Fabric").Named("Pillow");
                b.S("Curved roof", V(0, 0.96f, -0.62f), V(1.1f, 0.76f, 0.96f), Hull).Shiny(0.6f).Named("Hood"); b.S("Half circle", V(0, 0.96f, -1.06f), V(1.06f, 0.74f, 0.08f), Hull).Shiny(0.6f); b.S("Cube", V(0, 1.24f, -0.6f), V(0.5f, 0.02f, 0.06f), "#FFE6C0").Glow(2).Ghost(); b.Display(V(0.35f, 1.02f, -1f), 0.26f, 0.18f, V(0, 0, 0));
            });
            Piece("Space", "Suit locker", b =>
            {
                b.S("Cube", V(0, 1.1f, -0.32f), V(1.1f, 2.2f, 0.06f), HullDark, "Hull panels"); foreach (var s in Both) b.S("Cube", V(0.53f * s, 1.1f, 0), V(0.06f, 2.2f, 0.7f), Hull, "Hull panels"); b.S("Cube", V(0, 2.2f, 0), V(1.12f, 0.08f, 0.72f), Hull); b.S("Cube", V(0, 0.05f, 0), V(1.12f, 0.1f, 0.72f), Hull); b.S("Cube", V(0, 2.14f, 0.1f), V(0.8f, 0.03f, 0.08f), White).Glow(2.2f).Ghost();
                var g = b.Add(Make.Group("Space suit", V(0, 0.1f, 0.02f))).id;
                b.S("Rounded cube", V(0, 1.12f, 0), V(0.46f, 0.6f, 0.3f), White, "Fabric", default, g); b.S("Rounded cube", V(0, 1.14f, -0.2f), V(0.4f, 0.56f, 0.16f), Hull, "Plain", default, g).Named("Backpack"); b.S("Cube", V(0, 1.16f, 0.16f), V(0.24f, 0.16f, 0.05f), HullDark, "Plain", default, g); foreach (var s in Both) b.S("Cube", V(0.05f * s, 1.18f, 0.19f), V(0.05f, 0.05f, 0.01f), s < 0 ? Red : Screen, "Plain", default, g).Glow(1).Ghost();
                b.S("Sphere", V(0, 1.6f, 0), V(0.36f, 0.38f, 0.36f), White, "Plain", default, g).Shiny(0.7f).Named("Helmet"); b.S("Sphere", V(0, 1.6f, 0.05f), V(0.3f, 0.28f, 0.3f), Foil, "Plain", default, g).Shiny(0.95f, 0.8f).Named("Visor"); b.S("Donut", V(0, 1.42f, 0), V(0.32f, 0.08f, 0.32f), HullDark, "Plain", default, g).Shiny(0.7f, 0.7f);
                foreach (var s in Both)
                {
                    b.Rod("Capsule", V(0.25f * s, 1.38f, 0), V(0.31f * s, 0.78f, 0.02f), 0.17f, White, "Fabric", g).Named("Arm"); b.S("Sphere", V(0.31f * s, 0.74f, 0.03f), V(0.13f, 0.16f, 0.13f), HullDark, "Plain", default, g).Named("Glove");
                    b.Rod("Capsule", V(0.12f * s, 0.94f, 0), V(0.13f * s, 0.12f, 0), 0.22f, White, "Fabric", g).Named("Leg"); b.S("Rounded cube", V(0.13f * s, 0.07f, 0.04f), V(0.19f, 0.14f, 0.32f), HullDark, "Plain", default, g).Named("Boot"); b.S("Cube", V(0.29f * s, 1.12f, 0.01f), V(0.19f, 0.05f, 0.18f), Accent, "Plain", V(0, 0, 6 * s), g).Named("Stripe");
                }
            });
            Piece("Space", "Plant grower", b =>
            {
                foreach (var x in Both) foreach (var z in Both) b.S("Cube", V(0.97f * x, 1, 0.27f * z), V(0.06f, 2, 0.06f), Hull); string[] leaf = { Leaf, "#6C9A46", "#4F8A5B" };
                for (int f = 0; f < 2; f++)
                {
                    float y = 0.35f + f * 0.92f; b.S("Open box", V(0, y, 0), V(1.94f, 0.22f, 0.6f), Hull).Shiny(0.5f); b.S("Cube", V(0, y + 0.05f, 0), V(1.8f, 0.06f, 0.5f), "#3E2F24", "Dirt"); b.S("Cube", V(0, y + 0.78f, 0), V(1.94f, 0.05f, 0.5f), HullDark); b.S("Cube", V(0, y + 0.75f, 0), V(1.7f, 0.03f, 0.1f), "#FF7BD0").Glow(2.4f).Ghost().Named("Grow light");
                    for (int i = 0; i < 4; i++) { float x = -0.69f + i * 0.46f, s = 0.36f + 0.06f * ((i * 5 + f) % 3); b.S("Rock", V(x, y + 0.08f + s / 2, i % 2 * 0.1f - 0.05f), V(s, s * 1.1f, s), leaf[(i + f) % 3], "Leaves", V(0, i * 70, 0)).Tiling(0.4f).Ghost().Named("Plant"); if (i % 3 == f) b.S("Sphere", V(x + 0.07f, y + 0.1f + s * 0.7f, 0.14f), V(0.07f, 0.07f, 0.07f), f == 0 ? Red : "#F2B93B").Ghost().Named("Fruit"); }
                }
                b.Add(Make.Light(V(0, 1, 0.5f), "#FF8AD6", 1.1f, 3.5f));
            });
            Piece("Space", "Airlock hatch", b =>
            {
                foreach (var s in Both) b.S("Cube", V(1.15f * s, 1.3f, 0), V(0.5f, 2.6f, 0.4f), Hull, "Hull panels"); b.S("Cube", V(0, 2.5f, 0), V(1.8f, 0.4f, 0.4f), Hull, "Hull panels"); b.S("Cube", V(0, 0.05f, 0), V(1.8f, 0.1f, 0.4f), HullDark, "Metal"); for (int i = 0; i < 7; i++) b.S("Parallelogram", V(-0.78f + i * 0.26f, 2.5f, 0.205f), V(0.2f, 0.16f, 0.02f), i % 2 == 0 ? "#F2C230" : Black).Ghost();
                var d = b.Add(Make.Group("Hatch", V(0, 1.2f, 0))).id; b.S("Rounded cube", V(0, 0, 0), V(1.8f, 2.2f, 0.22f), HullDark, "Metal", default, d).Shiny(0.6f, 0.4f); foreach (var s in Both) { b.S("Ring", V(0, -0.15f, 0.13f * s), V(0.56f, 0.09f, 0.56f), Accent, "Plain", V(90, 0, 0), d).Ghost().Named("Wheel"); foreach (var a in Both) b.S("Cube", V(0, -0.15f, 0.13f * s), V(0.5f, 0.05f, 0.04f), Accent, "Plain", V(0, 0, 45 * a), d).Ghost(); b.S("Cylinder", V(0, 0.6f, 0.02f * s), V(0.5f, 0.24f, 0.5f), "#10303C", "Plain", V(90, 0, 0), d).Shiny(0.95f).Named("Window"); b.S("Donut", V(0, 0.6f, 0.1f * s), V(0.62f, 0.1f, 0.62f), Steel, "Plain", V(90, 0, 0), d).Shiny(0.7f, 0.7f); }
                foreach (var s in Both) b.S("Dome", V(1.15f * s, 2.2f, 0.22f), V(0.16f, 0.08f, 0.16f), s < 0 ? "#E8463A" : "#7BE08A", "Plain", V(90, 0, 0)).Glow(2).Ghost().Named(s < 0 ? "Red light" : "Green light"); b.Display(V(1.15f, 1.35f, 0.21f), 0.3f, 0.24f, default);
            });
            Piece("Space", "Supply crate", b =>
            {
                b.S("Rounded cube", V(0, 0.45f, 0), V(1.2f, 0.9f, 0.9f), "#D5DADF", "Hull panels").Shiny(0.4f); foreach (var s in Both) { b.S("Cube", V(0.42f * s, 0.45f, 0), V(0.1f, 0.94f, 0.94f), HullDark); b.S("Cube", V(0, 0.68f, 0.455f * s), V(0.7f, 0.07f, 0.02f), Accent).Ghost(); b.S("Cube", V(0.61f * s, 0.6f, 0), V(0.04f, 0.06f, 0.34f), Black).Named("Handle"); } b.S("Cube", V(0.16f, 0.45f, 0.46f), V(0.2f, 0.12f, 0.01f), Screen).Glow(1.2f).Ghost();
            });
            Piece("Space", "Fuel tanks", b =>
            {
                b.S("Cube", V(0, 0.08f, 0), V(3, 0.16f, 1.5f), HullDark, "Metal"); foreach (var s in Both) { b.S("Capsule", V(0.75f * s, 1.32f, 0), V(1.2f, 2.4f, 1.2f), White).Shiny(0.7f); b.S("Cylinder", V(0.75f * s, 1.32f, 0), V(1.22f, 0.2f, 1.22f), s < 0 ? Accent : Blue); foreach (var a in Both) b.Rod("Cylinder", V(0.75f * s + 0.46f * a, 0.1f, 0.4f), V(0.75f * s + 0.4f * a, 1, 0.3f), 0.08f, Iron); b.S("Cylinder", V(0.75f * s, 2.62f, 0), V(0.16f, 0.24f, 0.16f), Steel).Shiny(0.8f, 0.8f); }
                b.Rod("Cylinder", V(-0.75f, 2.68f, 0), V(0.75f, 2.68f, 0), 0.09f, Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0, 1.1f, 0.4f), V(0.3f, 0.06f, 0.3f), White, "Plain", V(90, 0, 0)); b.Rod("Cylinder", V(0, 0.1f, 0.36f), V(0, 2.68f, 0.02f), 0.07f, Steel).Shiny(0.8f, 0.8f);
            });
            Piece("Space", "Solar panel", b =>
            {
                b.S("Cylinder", V(0, 0.06f, 0), V(1, 0.12f, 1), HullDark, "Metal"); b.S("Cylinder", V(0, 0.9f, 0), V(0.14f, 1.7f, 0.14f), Steel).Shiny(0.7f, 0.7f); var g = b.Add(Make.Group("Panel", V(0, 1.75f, 0), V(38, 0, 0))).id;
                b.S("Cube", V(0, 0, 0), V(3.7f, 0.07f, 2.1f), Steel, "Plain", default, g).Shiny(0.6f, 0.6f); foreach (var x in Both) for (int i = 0; i < 2; i++) b.S("Cube", V(0.93f * x, 0.04f, -0.5f + i), V(1.76f, 0.03f, 0.94f), Cells, "Tiles", default, g).Shiny(0.92f, 0.4f).Ghost().Named("Cells"); b.S("Cylinder", V(0, -0.08f, 0), V(0.12f, 3, 0.12f), Iron, "Plain", V(0, 0, 90), g);
            });
            Piece("Space", "Satellite dish", b =>
            {
                for (int i = 0; i < 3; i++) { float a = i * 120 * MathX.Deg; b.Rod("Cylinder", V(Mathf.Sin(a) * 0.8f, 0.02f, Mathf.Cos(a) * 0.8f), V(0, 1.15f, 0), 0.08f, Steel).Shiny(0.6f, 0.6f); b.S("Cylinder", V(Mathf.Sin(a) * 0.8f, 0.03f, Mathf.Cos(a) * 0.8f), V(0.3f, 0.06f, 0.3f), HullDark); }
                b.S("Cylinder", V(0, 1.2f, 0), V(0.3f, 0.3f, 0.3f), HullDark); var g = b.Add(Make.Group("Dish", V(0, 1.35f, 0), V(42, 20, 0))).id; b.S("Bowl", V(0, 0.42f, 0), V(2.6f, 0.7f, 2.6f), White, "Plain", default, g).Shiny(0.5f); for (int i = 0; i < 3; i++) { float a = (i * 120 + 60) * MathX.Deg; b.Rod("Cylinder", V(Mathf.Sin(a) * 1.05f, 0.68f, Mathf.Cos(a) * 1.05f), V(0, 1.5f, 0), 0.035f, Steel, "Plain", g).Ghost(); }
                b.S("Cone", V(0, 1.45f, 0), V(0.22f, 0.3f, 0.22f), Accent, "Plain", V(180, 0, 0), g); b.S("Sphere", V(0, 1.64f, 0), V(0.1f, 0.1f, 0.1f), "#E8463A", "Plain", default, g).Glow(2).Ghost();
            });
            Piece("Space", "Space flag", b =>
            {
                // There is no wind up here, so a rod along the top holds the flag out.
                b.S("Cylinder", V(0, 1.2f, 0), V(0.05f, 2.4f, 0.05f), Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0.6f, 2.36f, 0), V(0.035f, 1.24f, 0.035f), Steel, "Plain", V(0, 0, 90)).Shiny(0.8f, 0.8f); b.S("Waving flag", V(0.62f, 1.96f, 0), V(1.16f, 0.76f, 0.08f), "#2F5F8C", "Fabric").Ghost(); foreach (var s in Both) b.S("Star", V(0.62f, 1.96f, 0.07f * s), V(0.4f, 0.4f, 0.02f), "#F2C94C").Ghost(); b.S("Rock", V(0, 0.05f, 0), V(0.4f, 0.16f, 0.36f), Dust, "Moon dust").Ghost();
            });
            Piece("Space", "Moon rocks", b =>
            {
                b.S("Rock", V(0, 0.45f, 0), V(1.7f, 1.1f, 1.4f), Dust, "Moon dust", V(0, 20, 4)); b.S("Rock", V(1.15f, 0.22f, 0.5f), V(0.8f, 0.55f, 0.7f), "#97958F", "Moon dust", V(0, 80, 0)); b.S("Rock", V(-0.95f, 0.18f, 0.7f), V(0.7f, 0.45f, 0.6f), "#B4B2AC", "Moon dust", V(0, 140, 0)); b.S("Rock", V(0.4f, 0.1f, 1.15f), V(0.4f, 0.26f, 0.36f), "#8F8D88", "Moon dust", V(0, 200, 0)); b.S("Rock", V(-0.4f, 0.07f, 1.5f), V(0.24f, 0.18f, 0.22f), Dust, "Moon dust");
            });
            Piece("Space", "Moon crater", b =>
            {
                b.S("Crater", V(0, 0.2f, 0), V(5, 0.5f, 5), Dust, "Moon dust"); for (int i = 0; i < 6; i++) { float a = (i * 63 + 10) * MathX.Deg, r = 2.1f + 0.5f * (i % 3); b.S("Rock", V(Mathf.Sin(a) * r, 0.16f, Mathf.Cos(a) * r), V(0.3f + 0.08f * (i % 3), 0.26f, 0.3f), "#97958F", "Moon dust", V(0, i * 50, 0)); }
            });
            Piece("Space", "Moon hills", b =>
            {
                // Scenery for the skyline: a wide ring with room for a base in the middle.
                var r = new System.Random(4); float F() => (float)r.NextDouble();
                for (int i = 0; i < 15; i++)
                {
                    float a = (i * 24 + 8 * F()) * MathX.Deg, far = 48 + 26 * F(), w = 22 + 22 * F(), h = 3.5f + 7 * F(); string shape = i % 5 == 4 ? "Crater" : i % 3 == 0 ? "Rock" : "Dome";
                    if (shape == "Crater") h *= 0.6f;
                    b.S(shape, V(Mathf.Sin(a) * far, h / 2 - 0.3f, Mathf.Cos(a) * far), V(w, h, w * (0.7f + 0.3f * F())), i % 2 == 0 ? Dust : "#99978F", "Moon dust", V(0, 360 * F(), 0)).Tiling(9).Named("Hill");
                }
            });
            Piece("Space", "Moon rover", b =>
            {
                b.S("Rounded cube", V(0, 0.62f, 0), V(1.3f, 0.16f, 2.9f), Steel, "Metal").Shiny(0.5f, 0.5f); foreach (var x in Both) foreach (var z in Both) { var w = b.Add(Make.Group("Wheel", V(0.86f * x, 0.42f, 1.05f * z))).id; b.S("Donut", V(0, 0, 0), V(0.84f, 0.36f, 0.84f), "#6B7076", "Fabric", V(0, 0, 90), w); b.S("Flower", V(0, 0, 0), V(0.52f, 0.52f, 0.16f), Accent, "Plain", V(0, 90, 0), w); b.Rod("Cylinder", V(0.5f * x, 0.6f, 1.05f * z), V(0.8f * x, 0.42f, 1.05f * z), 0.09f, Iron); b.S("Curved roof", V(0.86f * x, 0.78f, 1.05f * z), V(0.98f, 0.26f, 0.42f), Hull, "Plain", V(0, 90, 0)).Named("Mudguard"); }
                foreach (var s in Both) { b.S("Rounded cube", V(0.32f * s, 0.86f, -0.18f), V(0.5f, 0.1f, 0.5f), "#C7B58A", "Fabric").Named("Seat"); b.S("Rounded cube", V(0.32f * s, 1.16f, -0.45f), V(0.5f, 0.58f, 0.08f), "#C7B58A", "Fabric", V(-8, 0, 0)).Named("Seat back"); b.S("Sphere", V(0.45f * s, 0.8f, 1.42f), V(0.2f, 0.2f, 0.14f), "#FFF3D0").Glow(1.5f).Named("Headlight"); }
                b.S("Cube", V(0, 0.98f, 0.62f), V(0.7f, 0.42f, 0.16f), HullDark, "Plain", V(-18, 0, 0)); b.Display(V(0, 1.08f, 0.52f), 0.44f, 0.22f, V(-18, 180, 0)); b.Rod("Cylinder", V(0, 0.7f, 0.2f), V(0, 1.05f, 0.3f), 0.05f, Black).Named("Stick"); b.S("Rounded cube", V(0, 0.95f, -1.02f), V(1.1f, 0.5f, 0.66f), Foil, "Fabric").Shiny(0.8f, 0.7f).Named("Tool box");
                b.S("Cylinder", V(0.5f, 1.25f, 1.05f), V(0.05f, 1.2f, 0.05f), Steel); b.S("Bowl", V(0.5f, 1.95f, 1.05f), V(0.9f, 0.26f, 0.9f), Foil, "Plain", V(24, 0, 0)).Shiny(0.7f, 0.6f).Named("Dish"); b.Rod("Cylinder", V(-0.55f, 0.7f, -1.3f), V(-0.55f, 2.1f, -1.38f), 0.03f, Steel).Named("Aerial");
            });
            Piece("Space", "Moon lander", b =>
            {
                b.S("Octagon", V(0, 1.75f, 0), V(3.6f, 3.6f, 1.3f), Foil, "Fabric", V(90, 0, 0)).Shiny(0.8f, 0.75f).Named("Landing stage"); b.S("Octagon", V(0, 2.43f, 0), V(3.7f, 3.7f, 0.1f), HullDark, "Metal", V(90, 0, 0)); b.S("Cut cone", V(0, 0.82f, 0), V(1.3f, 0.66f, 1.3f), Iron, "Metal").Shiny(0.5f, 0.6f).Named("Engine");
                for (int i = 0; i < 4; i++)
                {
                    var q = MathX.Euler(0, i * 90, 0); b.Rod("Cylinder", q * V(0, 2.2f, 1.6f), q * V(0, 0.12f, 2.9f), 0.16f, Foil).Shiny(0.8f, 0.7f).Named("Leg"); foreach (var s in Both) b.Rod("Cylinder", q * V(0.65f * s, 1.25f, 1.6f), q * V(0, 0.55f, 2.63f), 0.09f, Steel).Named("Strut"); b.S("Rounded cylinder", q * V(0, 0.08f, 2.92f), V(0.9f, 0.16f, 0.9f), Steel, "Metal").Shiny(0.5f, 0.5f).Named("Foot");
                }
                b.S("Ladder", V(0, 1.3f, 2.44f), V(0.5f, 2.4f, 0.06f), Steel, "Plain", V(-32, 0, 0)); b.S("Cube", V(0, 2.52f, 1.95f), V(1, 0.08f, 0.8f), Steel, "Metal").Named("Porch");
                b.S("Rounded cube", V(0, 3.5f, 0), V(2.5f, 2, 2.1f), "#C9CED3", "Hull panels").Shiny(0.5f, 0.3f).Named("Cabin"); foreach (var s in Both) { b.S("Cylinder", V(1.2f * s, 3.4f, -0.1f), V(1.3f, 0.9f, 1.3f), Foil, "Fabric", V(0, 0, 90)).Shiny(0.8f, 0.75f).Named("Tank"); b.S("Triangle", V(0.72f * s, 3.95f, 1.07f), V(0.6f, 0.5f, 0.04f), "#10303C", "Plain", V(0, 0, 180)).Shiny(0.95f).Named("Window"); b.S("Cone", V(1.05f * s, 4.3f, 0.95f), V(0.26f, 0.3f, 0.26f), Iron, "Plain", V(-60, 0, 0)).Named("Thruster"); }
                b.S("Rounded cube", V(0, 3.1f, 1.08f), V(0.86f, 0.96f, 0.08f), HullDark, "Metal").Named("Hatch"); b.S("Cylinder", V(0, 4.6f, 0), V(1, 0.3f, 1), HullDark, "Metal"); b.S("Cylinder", V(0.8f, 4.8f, -0.5f), V(0.06f, 0.7f, 0.06f), Steel); b.S("Bowl", V(0.8f, 5.25f, -0.4f), V(0.8f, 0.24f, 0.8f), White, "Plain", V(50, 0, 0)).Named("Dish"); b.Rod("Cylinder", V(-0.8f, 4.5f, -0.6f), V(-0.95f, 5.7f, -0.7f), 0.03f, Steel).Named("Aerial");
            });
            Piece("Space", "Rocket", b =>
            {
                b.S("Cylinder", V(0, 0.2f, 0), V(5, 0.4f, 5), Grey, "Concrete").Named("Launch pad"); foreach (var s in Both) b.S("Cut cone", V(0.55f * s, 1.05f, 0), V(0.9f, 0.9f, 0.9f), Iron, "Metal").Shiny(0.6f, 0.7f).Named("Engine");
                b.S("Cylinder", V(0, 5.6f, 0), V(2.4f, 8.4f, 2.4f), White, "Hull panels").Shiny(0.6f).Named("Body"); b.S("Cylinder", V(0, 1.75f, 0), V(2.46f, 0.7f, 2.46f), Red).Shiny(0.6f); b.S("Cylinder", V(0, 8.9f, 0), V(2.46f, 0.5f, 2.46f), Red).Shiny(0.6f); b.S("Dome", V(0, 11.4f, 0), V(2.4f, 3.2f, 2.4f), Red).Shiny(0.6f).Named("Nose"); b.S("Cylinder", V(0, 13.3f, 0), V(0.08f, 0.8f, 0.08f), Steel);
                for (int i = 0; i < 4; i++) { var q = MathX.Euler(0, 45 + i * 90, 0); b.S("Trapezoid", q * V(0, 1.85f, 1.65f), V(2.9f, 1.3f, 0.12f), Red, "Plain", V(-90, 45 + i * 90, 90)).Shiny(0.6f).Named("Fin"); } foreach (var y in At(6, 7.6f)) { b.S("Cylinder", V(0, y, 1.14f), V(0.7f, 0.2f, 0.7f), "#10303C", "Plain", V(90, 0, 0)).Shiny(0.95f).Named("Window"); b.S("Donut", V(0, y, 1.2f), V(0.92f, 0.14f, 0.92f), Steel, "Plain", V(90, 0, 0)).Shiny(0.8f, 0.8f); } b.S("Rounded cube", V(0, 3.6f, 1.16f), V(0.95f, 1.8f, 0.14f), HullDark, "Metal").Named("Hatch"); b.S("Ladder", V(0, 1.55f, 1.4f), V(0.6f, 2.4f, 0.08f), Steel);
            });
            Piece("Space", "Satellite", b =>
            {
                b.S("Cube", V(0, 1.2f, 0), V(1.2f, 1.5f, 1.2f), Foil, "Fabric").Shiny(0.85f, 0.75f); b.S("Cube", V(0, 0.3f, 0), V(0.8f, 0.3f, 0.8f), HullDark, "Metal"); b.S("Cone", V(0, 0.08f, 0), V(0.5f, 0.2f, 0.5f), Iron, "Metal");
                foreach (var s in Both) { b.S("Cylinder", V(1 * s, 1.2f, 0), V(0.1f, 0.9f, 0.1f), Steel, "Plain", V(0, 0, 90)); b.S("Cube", V(2.75f * s, 1.2f, 0), V(2.7f, 1.1f, 0.06f), Steel); foreach (var f in Both) b.S("Cube", V(2.75f * s, 1.2f, 0.04f * f), V(2.6f, 1, 0.03f), Cells, "Tiles").Shiny(0.92f, 0.4f).Ghost().Named("Cells"); }
                b.S("Bowl", V(0, 2.2f, 0), V(1.5f, 0.45f, 1.5f), White).Shiny(0.5f); b.S("Cylinder", V(0, 2.4f, 0), V(0.05f, 0.7f, 0.05f), Steel); b.S("Sphere", V(0, 2.78f, 0), V(0.14f, 0.14f, 0.14f), "#E8463A").Glow(2); b.S("Cylinder", V(0, 1.4f, 0.62f), V(0.5f, 0.1f, 0.5f), Black, "Plain", V(90, 0, 0)).Shiny(0.95f).Named("Lens");
            });
            Piece("Space", "Robot", b =>
            {
                foreach (var s in Both) { b.S("Rounded cube", V(0.32f * s, 0.2f, 0), V(0.22f, 0.4f, 0.8f), "#3A3D42", "Stripes").Named("Track"); b.Rod("Capsule", V(0.38f * s, 0.98f, 0), V(0.46f * s, 0.62f, 0.22f), 0.11f, HullDark).Named("Arm"); b.S("Half ring", V(0.47f * s, 0.55f, 0.32f), V(0.16f, 0.1f, 0.05f), Accent, "Plain", V(120, 0, 0)).Named("Hand"); }
                b.S("Rounded cube", V(0, 0.72f, 0), V(0.62f, 0.72f, 0.5f), Hull).Shiny(0.6f).Named("Body"); b.Display(V(0, 0.78f, 0.25f), 0.36f, 0.26f, default, "#7BE08A"); b.S("Cylinder", V(0, 1.12f, 0), V(0.2f, 0.12f, 0.2f), HullDark);
                var g = b.Add(Make.Group("Head", V(0, 1.18f, 0))).id; b.S("Dome", V(0, 0.19f, 0), V(0.6f, 0.4f, 0.54f), Hull, "Plain", default, g).Shiny(0.7f); b.S("Capsule", V(0, 0.16f, 0.2f), V(0.17f, 0.38f, 0.16f), Black, "Plain", V(0, 0, 90), g).Shiny(0.9f); foreach (var s in Both) b.S("Sphere", V(0.09f * s, 0.16f, 0.265f), V(0.08f, 0.08f, 0.05f), Screen, "Plain", default, g).Glow(2.4f).Ghost().Named("Eye"); b.S("Cylinder", V(0, 0.46f, 0), V(0.025f, 0.2f, 0.025f), Iron, "Plain", default, g); b.S("Sphere", V(0, 0.58f, 0), V(0.08f, 0.08f, 0.08f), Accent, "Plain", default, g).Glow(1.6f);
            });
            Piece("Space", "Flying saucer", b =>
            {
                b.S("Rounded cylinder", V(0, 1.9f, 0), V(6, 0.5f, 6), "#AEB7BF", "Hull panels").Shiny(0.8f, 0.7f); b.S("Dome", V(0, 2.4f, 0), V(4, 0.7f, 4), "#AEB7BF", "Hull panels").Shiny(0.8f, 0.7f); b.S("Cut cone", V(0, 1.45f, 0), V(4.2f, 0.6f, 4.2f), HullDark, "Metal", V(180, 0, 0)).Shiny(0.6f, 0.6f); b.S("Dome", V(0, 3.3f, 0), V(2.1f, 1.3f, 2.1f), "#9BE8B06E").Shiny(0.95f).Named("Cockpit"); b.S("Donut", V(0, 2.72f, 0), V(2.3f, 0.2f, 2.3f), Steel).Shiny(0.8f, 0.8f);
                for (int i = 0; i < 12; i++) { float a = i * 30 * MathX.Deg; b.S("Sphere", V(Mathf.Sin(a) * 2.98f, 1.9f, Mathf.Cos(a) * 2.98f), V(0.24f, 0.24f, 0.24f), i % 3 == 0 ? "#7BE08A" : i % 3 == 1 ? "#F2B93B" : "#FF7BD0").Glow(2.4f).Ghost().Named("Light bulb"); }
                for (int i = 0; i < 3; i++) { float a = (i * 120 + 60) * MathX.Deg; b.Rod("Cylinder", V(Mathf.Sin(a) * 1.5f, 1.5f, Mathf.Cos(a) * 1.5f), V(Mathf.Sin(a) * 2.2f, 0.1f, Mathf.Cos(a) * 2.2f), 0.14f, Steel).Shiny(0.7f, 0.7f).Named("Leg"); b.S("Cylinder", V(Mathf.Sin(a) * 2.2f, 0.05f, Mathf.Cos(a) * 2.2f), V(0.6f, 0.1f, 0.6f), HullDark).Named("Foot"); }
                b.S("Cylinder", V(0, 1.12f, 0), V(1.5f, 0.08f, 1.5f), "#B8FFD0").Glow(2.2f).Ghost().Named("Beam"); b.Add(Make.Light(V(0, 0.9f, 0), "#9BFFC0", 4, 7)); b.S("Capsule", V(0, 2.98f, 0), V(0.34f, 0.6f, 0.3f), "#7BC47F").Named("Pilot"); foreach (var s in Both) b.S("Egg", V(0.08f * s, 3.1f, 0.13f), V(0.09f, 0.13f, 0.05f), Black, "Plain", V(0, 0, 20 * s)).Shiny(0.9f).Ghost().Named("Eye");
            });
        }

        static void AddSpacePlaces()
        {
            Place("Space station", V(0, 0.1f, -9.3f), 180, e =>
            {
                e.sky = "Space"; e.planet = "Earth"; e.planetSize = 78; e.planetYaw = -172; e.planetHeight = -9; e.time = 7.6f; e.sunYaw = -72; e.ground = false; e.ambience = "Spaceship";
            }, b =>
            {
                const float h = 3.2f; Vector3 bridge = V(0, 0.1f, -9.4f), crew = V(-8.6f, 0.1f, 0), garden = V(8.6f, 0.1f, 0), hub = V(0, 0.1f, 0);
                // Eight-sided modules joined by short passages. Every way out into space is shut.
                foreach (var (c, r) in new[] { (hub, 4.2f), (bridge, 3.8f), (crew, 3f), (garden, 3f) }) { b.Plate(c + V(0, -0.05f, 0), r + 0.1f, 0.1f, "#B9C0C7", "Hull panels").Named("Floor"); b.S("Ring", c + V(0, 0.01f, 0), V(r * 1.5f, 0.04f, r * 1.5f), "#3C93AE").Glow(0.35f).Ghost().Named("Floor marking"); }
                b.Ring(hub, 4.2f, h, Hull, "Hull panels", HullDark, "door", "port", "door", "port", "door", "port", "door", "port");
                b.Ring(bridge, 3.8f, h, Hull, "Hull panels", HullDark, "door", "wall", "view", "view", "view", "view", "view", "wall");
                b.Ring(crew, 3f, h, Hull, "Hull panels", HullDark, "wall", "wall", "door", "wall", "wall", "wall", "port", "wall"); b.Ring(garden, 3f, h, Hull, "Hull panels", HullDark, "port", "wall", "wall", "wall", "port", "wall", "door", "wall");
                var roof = b.Add(Make.Group("Roof", V(0, 3.3f, 0))).id; foreach (var (c, r) in new[] { (hub, 4.2f), (bridge, 3.8f), (crew, 3f), (garden, 3f) }) { b.Plate(V(c.x, 0.1f, c.z), r + 0.15f, 0.2f, Hull, "Hull panels", roof); b.Plate(V(c.x, 0.3f, c.z), r * 0.7f, 0.2f, HullDark, "Hull panels", roof); }
                b.Tunnel(V(0, 0, -4.9f), 1.36f, false, roof); foreach (var s in Both) b.Tunnel(V(4.9f * s, 0, 0), 1.36f, true, roof);
                b.S("Bowl", V(2, 0.95f, 1.8f), V(2.4f, 0.7f, 2.4f), White, "Plain", V(-30, 30, 0), roof).Named("Dish"); b.S("Cylinder", V(2, 0.6f, 1.8f), V(0.2f, 0.6f, 0.2f), Steel, "Plain", default, roof); b.S("Cylinder", V(-2, 1.6f, 1.4f), V(0.08f, 2.4f, 0.08f), Steel, "Plain", default, roof).Named("Aerial"); b.S("Sphere", V(-2, 2.85f, 1.4f), V(0.16f, 0.16f, 0.16f), "#E8463A", "Plain", default, roof).Glow(2.4f);

                // Airlock
                b.S("Cube", V(0, 0.05f, 5.8f), V(2.9f, 0.1f, 3.1f), HullDark, "Hull panels").Named("Floor"); foreach (var s in Both) b.S("Cube", V(1.4f * s, 1.4f, 5.75f), V(0.2f, 2.6f, 2.9f), Hull, "Hull panels").Named("Wall"); b.S("Cube", V(0, -0.5f, 5.8f), V(3.1f, 0.2f, 3.1f), Hull, "Hull panels", default, roof); b.P("Airlock hatch", 0, 0.1f, 7.2f, 180); b.P("Suit locker", -0.75f, 0.1f, 6.1f, 90); b.P("Suit locker", -0.75f, 0.1f, 4.95f, 90); b.S("Cube", V(1.22f, 1.35f, 5.7f), V(0.06f, 0.06f, 2.2f), "#F2C230").Named("Handrail"); b.Add(Make.Light(V(0.3f, 2.3f, 5.8f), "#FFB08A", 3, 5));

                // Bridge
                b.P("Control console", 0, 0.1f, -12.55f); b.P("Office chair", 0, 0.1f, -11.6f, 180); foreach (var s in Both) { b.P("Control console", 2.25f * s, 0.1f, -11.6f, -45 * s); b.P("Office chair", 1.6f * s, 0.1f, -10.95f, 180 - 45 * s); }
                // Common room
                b.P("Hologram table", 0, 0.1f, 0); b.P("Sofa", -2.35f, 0.1f, -2.35f, 45); b.P("Vending machine", 2.6f, 0.1f, -2.6f, -45); b.P("Robot", 2.4f, 0.1f, 2.4f, -135); b.P("Potted plant", -2.55f, 0.1f, 2.55f);
                foreach (var s in Both) b.Display(V(1.35f * s + 0.02f * s, 1.75f, -4.05f), 0.6f, 0.8f, default, s < 0 ? "#7BE08A" : Screen);
                // Crew cabin
                b.P("Sleeping pod", -8.6f, 0.1f, -1.75f); b.P("Sleeping pod", -10.35f, 0.1f, 1.4f, 90); b.P("Sleeping pod", -8.2f, 0.1f, 1.75f, 180); b.P("Supply crate", -10.35f, 0.1f, -1.35f, 58);
                // Garden and lab
                b.P("Plant grower", 7.9f, 0.1f, -2.35f); b.P("Plant grower", 10.35f, 0.1f, -1.3f, -65); b.P("Plant grower", 10.35f, 0.1f, 1.3f, -115); b.P("Desk", 8.3f, 0.1f, 2.4f, 180); b.P("Computer", 8.5f, 0.85f, 2.4f, 180); b.P("Stool", 8.3f, 0.1f, 1.6f);
                // Solar wings
                foreach (var s in Both) { b.S("Cylinder", V(8.6f * s, 1.6f, -9.4f), V(0.24f, 9.4f, 0.24f), Steel, "Metal", V(0, 0, 90)).Shiny(0.6f, 0.6f).Named("Mast"); foreach (var z in Both) { b.S("Cube", V(9 * s, 1.6f, -9.4f + 1.75f * z), V(7.6f, 0.06f, 3), Steel, "Metal", V(-14, 0, 0)).Shiny(0.6f, 0.6f).Named("Wing"); for (int i = 0; i < 3; i++) b.S("Cube", V((6.5f + i * 2.5f) * s, 1.64f, -9.4f + 1.75f * z), V(2.4f, 0.04f, 2.84f), Cells, "Tiles", V(-14, 0, 0)).Shiny(0.92f, 0.4f).Ghost().Named("Cells"); } }
                b.Lamps(roof, 3.3f, At(0), At(-11.2f, -8.4f), 3, 7); b.Lamps(roof, 3.3f, At(-2, 2), At(0), 4.5f, 8); b.Lamps(roof, 3.3f, At(-8.6f), At(0), 4, 7, "#FFE6C0"); b.Lamps(roof, 3.3f, At(8.6f), At(0), 4, 7);
            });

            Place("Moon base", V(1.6f, 0, 9.2f), 196, e =>
            {
                e.sky = "Space"; e.planet = "Earth"; e.planetSize = 12; e.planetYaw = -148; e.planetHeight = 11; e.time = 7.3f; e.sunYaw = -68; e.groundPattern = "Moon dust"; e.groundColor = C(Dust); e.groundSize = 260; e.gravity = 0.25f; e.ambience = "Deep space";
            }, b =>
            {
                Vector3 home = V(0, 0.1f, -3), garden = V(9.4f, 0.1f, -3); const float h = 2.6f;
                foreach (var (c, r) in new[] { (home, 4.6f), (garden, 3.2f) }) { b.S("Cylinder", c + V(0, -0.05f, 0), V(r * 2.14f, 0.1f, r * 2.14f), "#B9C0C7", "Hull panels").Named("Floor"); b.S("Rounded cylinder", c + V(0, -0.06f, 0), V(r * 2.5f, 0.09f, r * 2.5f), Dust, "Moon dust").Named("Moon dust"); }
                b.Ring(home, 4.6f, h, Hull, "Hull panels", HullDark, "door", "port", "wall", "door", "wall", "wall", "port", "wall", "wall", "wall", "wall", "port"); b.Ring(garden, 3.2f, h, Hull, "Plain", Hull, "glass", "glass", "glass", "glass", "glass", "glass", "glass", "glass", "glass", "door", "glass", "glass");
                var roof = b.Add(Make.Group("Roof", V(0, 2.7f, 0))).id; b.S("Hollow dome", V(0, 1.3f, -3), V(9.9f, 2.6f, 9.9f), Hull, "Hull panels", default, roof).Shiny(0.4f); b.S("Hollow dome", V(9.4f, 1.1f, -3), V(6.9f, 2.2f, 6.9f), Glass, "Plain", default, roof).Shiny(0.95f); foreach (var a in At(0, 60, 120)) b.S("Half ring", V(9.4f, 1.13f, -3), V(6.98f, 2.26f, 0.14f), Hull, "Plain", V(0, a + 15, 0), roof).Named("Rib"); b.S("Cylinder", V(0, 2.75f, -3), V(1.6f, 0.5f, 1.6f), HullDark, "Metal", default, roof); b.S("Sphere", V(0, 3.1f, -3), V(0.3f, 0.3f, 0.3f), "#E8463A", "Plain", default, roof).Glow(2.4f).Named("Beacon");
                b.S("Cube", V(5.4f, 0.05f, -3), V(1.6f, 0.1f, 2), HullDark, "Hull panels").Named("Floor"); foreach (var s in Both) b.S("Cube", V(5.4f, 1.3f, -3 + 1.02f * s), V(1.5f, 2.4f, 0.16f), Hull, "Hull panels").Named("Wall"); b.S("Cube", V(5.4f, -0.12f, -3), V(1.5f, 0.16f, 2.2f), Hull, "Hull panels", default, roof);
                // Way in
                b.S("Cube", V(0, 0.05f, 2.75f), V(2.9f, 0.1f, 2.4f), HullDark, "Hull panels").Named("Floor"); foreach (var s in Both) b.S("Cube", V(1.4f * s, 1.4f, 2.6f), V(0.2f, 2.6f, 1.9f), Hull, "Hull panels").Named("Wall"); b.S("Cube", V(0, 0.1f, 2.6f), V(3.1f, 0.2f, 2.1f), Hull, "Hull panels", default, roof); b.S("Rounded cube", V(0, 2.98f, 3.72f), V(2.5f, 0.5f, 0.1f), "#2B3138").Named("Sign"); b.Words("MOON BASE", V(0, 2.98f, 3.78f), 0.32f, "#FFFFFF"); b.Add(Make.Light(V(0, 2.2f, 2.6f), "#FFE6C0", 3, 5));
                foreach (var s in Both) b.S("Cube", V(1.15f * s, 1.4f, 3.65f), V(0.5f, 2.6f, 0.4f), Hull, "Hull panels").Named("Hatch frame"); b.S("Cube", V(0, 2.6f, 3.65f), V(1.8f, 0.2f, 0.4f), Hull).Named("Hatch frame"); foreach (var s in Both) b.S("Dome", V(1.15f * s, 2.3f, 3.87f), V(0.16f, 0.08f, 0.16f), "#7BE08A", "Plain", V(90, 0, 0)).Glow(2).Ghost(); var door = b.Add(Make.Group("Outer hatch", V(-1.75f, 1.4f, 4.02f))).id; b.S("Rounded cube", V(0, 0, 0), V(1.8f, 2.3f, 0.2f), HullDark, "Metal", default, door).Shiny(0.6f, 0.4f); b.S("Ring", V(0, -0.1f, 0.12f), V(0.56f, 0.09f, 0.56f), Accent, "Plain", V(90, 0, 0), door).Ghost().Named("Wheel");
                // Inside
                b.P("Control console", -2.9f, 0.1f, -4.7f, 60); b.P("Office chair", -2.1f, 0.1f, -4.25f, -120); b.P("Sleeping pod", 1.3f, 0.1f, -6); b.P("Sleeping pod", -0.4f, 0.1f, -6.1f); b.P("Round table", 0, 0.1f, -2.6f); b.P("Stool", 0.95f, 0.1f, -2.3f); b.P("Stool", -0.95f, 0.1f, -2.8f); b.P("Suit locker", 2.6f, 0.1f, 0.35f, -145); b.P("Suit locker", -2.6f, 0.1f, 0.35f, 145); b.P("Supply crate", -3.6f, 0.1f, -1.6f, 80); b.P("Robot", 3.2f, 0.1f, -5.2f, -45);
                b.S("Cylinder", V(0, 2.35f, -3), V(2.2f, 0.1f, 2.2f), White, "Plain", default, roof).Glow(1.8f).Ghost().Named("Ceiling light"); b.S("Cylinder", V(0, 2.5f, -3), V(0.1f, 0.3f, 0.1f), Steel, "Plain", default, roof); foreach (var s in Both) b.Add(Make.Light(V(1.6f * s, 2.9f, -3), "#FFF1DC", 5, 8)); b.Add(Make.Light(V(9.4f, 2.6f, -3), "#FFF1DC", 3, 6));
                // Greenhouse
                b.P("Plant grower", 9.4f, 0.1f, -5.3f); b.P("Plant grower", 11.4f, 0.1f, -4.1f, -60); b.P("Plant grower", 11.4f, 0.1f, -1.9f, -120); b.P("Plant grower", 9.4f, 0.1f, -0.7f, 180); b.P("Potted plant", 9.4f, 0.1f, -3);
                // Outside
                b.P("Moon lander", -9.2f, 0, 1.6f, 25); b.P("Space flag", -5.4f, 0, 5.8f, -10); b.P("Moon rover", 6.6f, 0, 4.6f, -35); b.P("Fuel tanks", -7.6f, 0, -6.4f, 40); b.P("Satellite dish", 5.6f, 0, -9); foreach (var x in At(-11.4f, -6.8f, -2.2f)) b.P("Solar panel", x, 0, -10.6f); b.P("Supply crate", 2.7f, 0, 3.6f, 12);
                b.P("Moon crater", 11.6f, 0, 8.6f); b.P("Moon crater", -3, 0, 12, 60); b.P("Moon rocks", 12.6f, 0, 2, 30); b.P("Moon rocks", -12.4f, 0, 8, 120); b.P("Moon rocks", 9.8f, 0, -10, 200);
            });
            Places[Places.Count - 1].backdrop = new[] { ("Moon hills", Vector3.zero) };
        }
    }
}
