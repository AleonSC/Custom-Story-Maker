using UnityEngine;

namespace StoryMaker
{
    /// <summary>The furniture of shops, offices, stations and streets. The ready-made places are put together from these.</summary>
    public static partial class SetPieces
    {
        static readonly string[] Goods = { "#C93A34", "#E8A23A", "#3F6FB0", "#5E8C3E", "#E9E2D2", "#7A4B8C", "#E07A8A", "#2F8C8C" };
        const string White = "#F2F2EE", Black = "#1C1C1E", Red = "#C93A34", Blue = "#3F6FB0", Green = "#3E7F5A", Cream = "#E9E2D2", Grey = "#A9A59C", Road = "#54575C", Wine = "#8E2F3A";

        static SceneObject Named(this SceneObject o, string name) { o.name = name; return o; }

        sealed partial class B
        {
            /// <summary>Puts another set piece inside this one.</summary>
            public SceneObject P(string piece, float x, float y, float z, float yaw = 0)
            {
                var l = Build(piece);
                l[0].pos = V(x, y, z) + at; l[0].rot = V(0, yaw, 0); l[0].parent = root;
                list.AddRange(l);
                return l[0];
            }

            /// <summary>A weapon lying there to be picked up.</summary>
            public void Take(string weapon, float x, float y, float z, float yaw = 0) { var l = PickUp(weapon); l[0].pos = V(x, y, z) + at; l[0].rot = V(0, yaw, 0); l[0].parent = root; list.AddRange(l); }

            /// <summary>A shelf-full of one product, standing on <paramref name="p"/>.</summary>
            public void Stock(Vector3 p, float length, float depth, System.Random r, int side = 1, string parent = null)
            {
                int kind = r.Next(3); float h = kind == 0 ? 0.2f + 0.1f * (float)r.NextDouble() : kind == 1 ? 0.24f : 0.29f, d = kind == 0 ? depth : length / 8;
                S(kind == 0 ? "Row of boxes" : kind == 1 ? "Row of cans" : "Row of bottles", p + V(0, h / 2, (depth - d) / 2 * side), V(length, h, d), Goods[r.Next(Goods.Length)], "Plain", V(0, side > 0 ? 0 : 180, 0), parent).Shiny(0.5f).Ghost();
            }

            public void Clock(float x, float y, float z, float yaw)
            {
                var g = Add(Make.Group("Clock", V(x, y, z), V(0, yaw, 0)));
                S("Cylinder", V(0, 0, 0.02f), V(0.42f, 0.04f, 0.42f), Black, "Plain", V(90, 0, 0), g.id); S("Cylinder", V(0, 0, 0.035f), V(0.37f, 0.03f, 0.37f), White, "Plain", V(90, 0, 0), g.id);
                S("Cube", V(0.035f, 0.04f, 0.055f), V(0.02f, 0.11f, 0.01f), Black, "Plain", V(0, 0, -40), g.id).Ghost().Named("Hour hand"); S("Cube", V(-0.03f, 0.055f, 0.06f), V(0.015f, 0.15f, 0.01f), Black, "Plain", V(0, 0, 28), g.id).Ghost().Named("Minute hand");
            }

            public void Picture(float x, float y, float z, float yaw, float w, float h, string color, string pattern = "Plain")
            {
                S("Frame", V(x, y, z), V(w, h, 0.05f), DarkWood, "Wood", V(0, yaw, 0)).Ghost(); S("Cube", V(x, y, z), V(w * 0.9f, h * 0.9f, 0.03f), color, pattern, V(0, yaw, 0)).Ghost();
            }
        }

        static void AddIndoorParts()
        {
            // ---- School and office ----
            Piece("School & office", "School desk", b =>
            {
                b.S("Rounded cube", V(0, 0.72f, 0.2f), V(0.72f, 0.04f, 0.5f), WoodCol, "Wood"); b.S("Cube", V(0, 0.64f, 0.2f), V(0.62f, 0.12f, 0.42f), Steel, "Metal");
                foreach (var s in Both) { b.S("Cube", V(0.32f * s, 0.32f, 0.2f), V(0.04f, 0.64f, 0.06f), Iron); b.S("Cube", V(0.32f * s, 0.02f, 0.2f), V(0.05f, 0.04f, 0.48f), Iron); }
                b.S("Rounded cube", V(0, 0.45f, -0.42f), V(0.42f, 0.04f, 0.4f), Blue); b.S("Rounded cube", V(0, 0.76f, -0.63f), V(0.42f, 0.28f, 0.03f), Blue); foreach (var s in Both) { b.S("Cube", V(0.18f * s, 0.45f, -0.63f), V(0.03f, 0.9f, 0.03f), Iron); b.S("Cube", V(0.18f * s, 0.22f, -0.26f), V(0.03f, 0.44f, 0.03f), Iron); }
            });
            Piece("School & office", "Office chair", b =>
            {
                b.S("Rounded cube", V(0, 0.47f, 0), V(0.5f, 0.09f, 0.48f), "#33373D", "Fabric"); b.S("Rounded cube", V(0, 0.82f, -0.25f), V(0.46f, 0.52f, 0.08f), "#33373D", "Fabric", V(-8, 0, 0)); b.S("Cube", V(0, 0.52f, -0.24f), V(0.08f, 0.2f, 0.04f), Iron);
                b.S("Cylinder", V(0, 0.24f, 0), V(0.06f, 0.4f, 0.06f), Steel).Shiny(0.8f, 0.8f); b.S("Star", V(0, 0.03f, 0), V(0.66f, 0.66f, 0.05f), Iron, "Plain", V(90, 0, 0));
            });
            Piece("School & office", "Computer", b =>
            {
                b.S("Rounded square", V(0, 0.01f, -0.08f), V(0.24f, 0.18f, 0.02f), Black, "Plain", V(90, 0, 0)); b.S("Cube", V(0, 0.12f, -0.1f), V(0.05f, 0.22f, 0.03f), Black); b.S("Rounded square", V(0, 0.35f, -0.07f), V(0.6f, 0.36f, 0.03f), Black).Shiny(0.6f);
                b.S("Cube", V(0, 0.35f, -0.054f), V(0.56f, 0.32f, 0.004f), "#7FB4DE").Glow(0.7f).Ghost().Named("Screen"); b.S("Cube", V(0, 0.012f, 0.16f), V(0.44f, 0.022f, 0.14f), "#2B2D30"); b.S("Egg", V(0.31f, 0.015f, 0.16f), V(0.06f, 0.1f, 0.03f), "#2B2D30", "Plain", V(90, 0, 0)).Ghost();
            });
            Piece("School & office", "Cubicle", b =>
            {
                const string panel = "#8FA0B0";
                b.S("Cube", V(0, 0.7f, -0.96f), V(2, 1.4f, 0.06f), panel, "Fabric"); foreach (var s in Both) b.S("Cube", V(0.97f * s, 0.7f, -0.15f), V(0.06f, 1.4f, 1.56f), panel, "Fabric");
                b.S("Cube", V(0, 0.73f, -0.58f), V(1.88f, 0.04f, 0.7f), "#D9D2C4", "Wood"); b.S("Cube", V(0.7f, 0.35f, -0.58f), V(0.42f, 0.7f, 0.6f), Steel, "Metal"); b.S("Cube", V(0, 1.12f, -0.92f), V(0.7f, 0.4f, 0.02f), "#B58A5A", "Carpet").Ghost(); b.S("Cube", V(-0.15f, 1.14f, -0.905f), V(0.14f, 0.18f, 0.01f), White, "Plain", V(0, 0, 5)).Ghost(); b.S("Cube", V(0.14f, 1.1f, -0.905f), V(0.18f, 0.13f, 0.01f), "#F2D77A", "Plain", V(0, 0, -4)).Ghost();
                b.P("Computer", -0.1f, 0.75f, -0.62f); b.P("Office chair", -0.1f, 0, 0.12f, 180);
            });
            Piece("School & office", "Whiteboard", b =>
            {
                b.S("Cube", V(0, 1.45f, 0), V(2.2f, 1.2f, 0.04f), White).Shiny(0.8f); b.S("Frame", V(0, 1.45f, 0), V(2.4f, 1.36f, 0.06f), Steel, "Metal"); b.S("Cube", V(0, 0.79f, 0.07f), V(1.6f, 0.03f, 0.1f), Steel, "Metal");
                foreach (var s in Both) { b.S("Cube", V(1.12f * s, 0.5f, 0), V(0.05f, 0.92f, 0.05f), Steel, "Metal"); b.S("Cube", V(1.12f * s, 0.04f, 0), V(0.06f, 0.07f, 0.6f), Iron); }
                string[] ink = { Red, Blue, Green }; for (int i = 0; i < 3; i++) { b.S("Cube", V(-0.35f + i * 0.2f, 0.815f, 0.08f), V(0.13f, 0.02f, 0.02f), ink[i]).Ghost(); b.S("Cube", V(-0.35f - i * 0.12f, 1.78f - i * 0.2f, 0.024f), V(1.2f - i * 0.24f, 0.025f, 0.006f), ink[i]).Ghost(); }
            });
            Piece("School & office", "Notice board", b =>
            {
                foreach (var s in Both) b.S("Cube", V(0.78f * s, 0.95f, 0), V(0.07f, 1.9f, 0.07f), DarkWood, "Wood"); b.S("Cube", V(0, 1.4f, 0), V(1.5f, 0.95f, 0.04f), "#B58A5A", "Carpet"); b.S("Cube", V(0, 1.91f, 0), V(1.8f, 0.07f, 0.2f), DarkWood, "Wood");
                var r = new System.Random(3); string[] paper = { White, "#F2D77A", "#A9D0E8", "#F0B7A8" }; for (int i = 0; i < 6; i++) b.S("Cube", V(-0.48f + i % 3 * 0.48f, 1.6f - i / 3 * 0.42f, 0.026f), V(0.24f + 0.12f * (float)r.NextDouble(), 0.3f, 0.01f), paper[i % 4], "Plain", V(0, 0, -5 + r.Next(10))).Ghost();
            });
            Piece("School & office", "Filing cabinet", b =>
            {
                b.S("Cube", V(0, 0.67f, -0.01f), V(0.48f, 1.34f, 0.6f), "#8A949C", "Metal"); for (int i = 0; i < 4; i++) { b.S("Cube", V(0, 0.18f + i * 0.325f, 0.295f), V(0.44f, 0.3f, 0.02f), "#A3ADB5"); b.S("Cube", V(0, 0.22f + i * 0.325f, 0.32f), V(0.16f, 0.025f, 0.03f), Steel).Shiny(0.8f, 0.8f).Ghost(); }
            });
            Piece("School & office", "Copier", b =>
            {
                b.S("Rounded cube", V(0, 0.48f, 0), V(0.9f, 0.94f, 0.62f), "#D9DADB"); b.S("Cube", V(0, 0.96f, -0.02f), V(0.86f, 0.05f, 0.56f), "#3A3D42").Shiny(0.6f); b.S("Cube", V(0, 1.03f, -0.05f), V(0.84f, 0.09f, 0.5f), "#C4C7CA"); b.S("Cube", V(0.3f, 1, 0.3f), V(0.22f, 0.02f, 0.12f), "#7FD0A0", "Plain", V(20, 0, 0)).Glow(0.8f).Ghost();
                for (int i = 0; i < 2; i++) b.S("Cube", V(0, 0.2f + i * 0.24f, 0.31f), V(0.76f, 0.2f, 0.02f), "#BFC3C6"); b.S("Cube", V(-0.55f, 0.72f, 0), V(0.3f, 0.02f, 0.4f), "#BFC3C6", "Plain", V(0, 0, -12)); b.S("Cube", V(-0.55f, 0.74f, 0), V(0.22f, 0.02f, 0.3f), White, "Plain", V(0, 0, -12)).Ghost();
            });
            Piece("School & office", "Water cooler", b =>
            {
                b.S("Rounded cube", V(0, 0.5f, 0), V(0.36f, 1, 0.36f), White); b.S("Cube", V(0, 0.76f, 0.17f), V(0.26f, 0.24f, 0.03f), "#5A646C"); b.S("Cylinder", V(0, 1.02f, 0), V(0.2f, 0.06f, 0.2f), White); b.S("Rounded cylinder", V(0, 1.24f, 0), V(0.29f, 0.4f, 0.29f), "#8CC8ECB0").Shiny(0.9f);
                foreach (var s in Both) b.S("Cube", V(0.06f * s, 0.82f, 0.2f), V(0.04f, 0.05f, 0.05f), s < 0 ? Blue : Red).Ghost();
            });
            Piece("School & office", "Library shelf", b =>
            {
                var r = new System.Random(9); string[] spines = { "#8C3B3B", "#3B5B8C", "#3F7A4B", "#B58A3A", "#6B4A86", "#C7BFA8", "#4A4744" };
                b.S("Cube", V(0, 1, 0), V(1.94f, 1.96f, 0.03f), DarkWood, "Wood"); foreach (var s in Both) b.S("Cube", V(0.99f * s, 1, 0), V(0.05f, 2, 0.6f), WoodCol, "Wood"); b.S("Cube", V(0, 2, 0), V(2.08f, 0.05f, 0.66f), WoodCol, "Wood"); b.S("Cube", V(0, 0.05f, 0), V(1.94f, 0.1f, 0.58f), DarkWood, "Wood");
                for (int i = 0; i < 4; i++) { if (i > 0) b.S("Cube", V(0, 0.08f + i * 0.47f, 0), V(1.94f, 0.03f, 0.58f), WoodCol, "Wood"); foreach (var side in Both) foreach (var k in Both) b.S("Row of books", V(0.48f * k, 0.26f + i * 0.47f, 0.15f * side), V(0.92f, 0.31f + 0.05f * (float)r.NextDouble(), 0.22f), spines[r.Next(spines.Length)], "Fabric", V(0, side > 0 ? 0 : 180, 0)).Ghost(); }
            });
            Piece("School & office", "Reception desk", b =>
            {
                b.S("Cube", V(0, 0.52f, 0.28f), V(2.6f, 1.04f, 0.12f), WoodCol, "Planks"); b.S("Cube", V(0, 1.06f, 0.24f), V(2.7f, 0.05f, 0.36f), "#4A4744", "Marble").Shiny(0.7f); b.S("Cube", V(0, 0.74f, -0.1f), V(2.5f, 0.04f, 0.66f), "#D9D2C4", "Wood"); foreach (var s in Both) b.S("Cube", V(1.25f * s, 0.52f, -0.08f), V(0.1f, 1.04f, 0.7f), WoodCol, "Planks");
                b.P("Computer", 0.55f, 0.76f, -0.05f, 180); b.S("Dome", V(-0.7f, 1.115f, 0.24f), V(0.13f, 0.06f, 0.13f), Gold).Shiny(0.9f, 0.9f).Named("Desk bell"); b.S("Cylinder", V(-0.7f, 1.155f, 0.24f), V(0.02f, 0.03f, 0.02f), Iron).Ghost();
            });
            Piece("School & office", "Potted plant", b =>
            {
                b.S("Cut cone", V(0, 0.22f, 0), V(0.46f, 0.44f, 0.46f), "#B0614A", "Plain", V(180, 0, 0)); b.S("Cylinder", V(0, 0.41f, 0), V(0.4f, 0.03f, 0.4f), "#4A3A2C", "Dirt");
                for (int i = 0; i < 9; i++) { var q = MathX.Euler(0, i * 40, 0); float lean = i % 3 == 0 ? 14 : i % 3 == 1 ? 34 : 52, len = 0.95f - lean * 0.006f; b.S("Leaf", V(0, 0.42f, 0) + q * V(0, Mathf.Cos(lean * MathX.Deg) * len / 2, Mathf.Sin(lean * MathX.Deg) * len / 2), V(0.26f, len, 0.04f), i % 2 == 0 ? Leaf : "#4C7A34", "Plain", V(lean, i * 40, 0)).Ghost(); }
            });

            // ---- Shops ----
            Piece("Shop", "Store shelf", b =>
            {
                b.S("Cube", V(0, 0.07f, 0), V(2.4f, 0.14f, 0.9f), Iron); b.S("Cube", V(0, 0.93f, 0), V(2.4f, 1.6f, 0.04f), Cream); foreach (var s in Both) b.S("Cube", V(1.215f * s, 0.87f, 0), V(0.03f, 1.74f, 0.92f), Green);
                var r = new System.Random(11);
                for (int i = 0; i < 4; i++) foreach (var s in Both) { float y = 0.14f + i * 0.42f; if (i > 0) b.S("Cube", V(0, y - 0.015f, 0.235f * s), V(2.4f, 0.03f, 0.43f), Steel, "Metal"); foreach (var k in Both) b.Stock(V(0.6f * k, y, 0.24f * s), 1.14f, 0.32f, r, s); }
            });
            Piece("Shop", "Drinks fridge", b =>
            {
                b.S("Cube", V(0, 1.05f, -0.32f), V(1.2f, 2.1f, 0.06f), White).Glow(0.35f); foreach (var s in Both) b.S("Cube", V(0.575f * s, 1.05f, 0), V(0.05f, 2.1f, 0.7f), Iron); b.S("Cube", V(0, 0.1f, 0), V(1.1f, 0.2f, 0.7f), Iron); b.S("Cube", V(0, 1.98f, 0), V(1.1f, 0.24f, 0.7f), Iron); b.S("Cube", V(0, 1.98f, 0.36f), V(1.16f, 0.22f, 0.03f), "#5BA9E0").Glow(1.2f).Ghost();
                var r = new System.Random(2); for (int i = 0; i < 4; i++) { float y = 0.2f + i * 0.41f; if (i > 0) b.S("Cube", V(0, y - 0.01f, -0.03f), V(1.1f, 0.02f, 0.5f), Steel); b.S(i == 1 ? "Row of cans" : "Row of bottles", V(0, y + 0.16f, 0.1f), V(1.04f, 0.31f, 0.13f), Goods[(i * 3 + 1) % 8]).Shiny(0.8f).Ghost(); b.S(i == 2 ? "Row of cans" : "Row of bottles", V(0, y + 0.16f, -0.1f), V(1.04f, 0.31f, 0.13f), Goods[(i * 5 + 2) % 8]).Shiny(0.8f).Ghost(); }
                foreach (var s in Both) { b.S("Cube", V(0.275f * s, 1.03f, 0.34f), V(0.54f, 1.64f, 0.02f), "#CFE6F040").Shiny(0.95f); b.S("Frame", V(0.275f * s, 1.03f, 0.34f), V(0.54f, 1.66f, 0.035f), "#3A3D42"); b.S("Cube", V(0.05f * s, 1.05f, 0.38f), V(0.02f, 0.5f, 0.03f), Steel).Shiny(0.8f, 0.9f).Ghost(); }
            });
            Piece("Shop", "Freezer", b =>
            {
                b.S("Cube", V(0, 0.06f, 0), V(1.9f, 0.12f, 0.8f), Iron); b.S("Open box", V(0, 0.48f, 0), V(2, 0.76f, 0.9f), White).Shiny(0.7f); b.S("Cube", V(0, 0.6f, 0.452f), V(2, 0.16f, 0.02f), "#5BA9E0").Ghost();
                for (int i = 0; i < 4; i++) b.S("Row of boxes", V(-0.45f + i % 2 * 0.9f, 0.62f, i < 2 ? 0.18f : -0.18f), V(0.84f, 0.2f, 0.32f), Goods[(i * 3 + 2) % 8]).Ghost(); b.S("Cube", V(0, 0.87f, 0), V(1.96f, 0.02f, 0.86f), "#CFE6F040").Shiny(0.95f); b.S("Cube", V(0, 0.885f, 0), V(0.04f, 0.03f, 0.88f), Steel).Shiny(0.8f, 0.8f);
            });
            Piece("Shop", "Fruit stand", b =>
            {
                string[] fruit = { "#D8452E", "#F0982E", "#7FB03A", "#EBC83A", "#8E2F4A", "#4C8C3E" };
                b.S("Cube", V(0, 0.3f, -0.05f), V(2.1f, 0.6f, 1), WoodCol, "Planks"); b.S("Wedge", V(0, 0.78f, -0.05f), V(2.1f, 0.36f, 1), WoodCol, "Planks", V(0, 180, 0));
                for (int i = 0; i < 6; i++) { var g = b.Add(Make.Group("Crate of fruit", V(-0.68f + i % 3 * 0.68f, i < 3 ? 0.74f : 0.92f, i < 3 ? 0.22f : -0.27f), V(20, 0, 0))); b.S("Open box", V(0, 0.07f, 0), V(0.64f, 0.18f, 0.48f), "#C9A26A", "Wood", default, g.id); b.S("Pile of balls", V(0, 0.14f, 0), V(0.56f, 0.2f, 0.4f), fruit[i], "Plain", default, g.id).Shiny(0.6f).Ghost(); }
            });
            Piece("Shop", "Cash register", b =>
            {
                b.S("Cube", V(0, 0.06f, 0), V(0.42f, 0.12f, 0.4f), "#3A3D42"); b.S("Cube", V(0, 0.16f, 0.02f), V(0.38f, 0.06f, 0.3f), "#4C5057", "Plain", V(-14, 0, 0)); b.S("Cube", V(0, 0.33f, -0.12f), V(0.34f, 0.24f, 0.04f), Black, "Plain", V(10, 0, 0)).Shiny(0.6f); b.S("Cube", V(0, 0.33f, -0.095f), V(0.3f, 0.2f, 0.01f), "#7FD0A0", "Plain", V(10, 0, 0)).Glow(0.8f).Ghost().Named("Screen"); b.S("Cube", V(0, 0.07f, 0.205f), V(0.12f, 0.02f, 0.02f), Steel).Ghost();
            });
            Piece("Shop", "Checkout", b =>
            {
                b.S("Cube", V(0, 0.42f, 0), V(0.75f, 0.84f, 2.6f), "#D5D9DC", "Metal"); b.S("Cube", V(0, 0.4f, 0), V(0.77f, 0.24f, 2.62f), Red); b.S("Cube", V(0, 0.86f, 0.55f), V(0.56f, 0.05f, 1.4f), "#26282B"); b.S("Cube", V(0, 0.86f, -0.75f), V(0.72f, 0.05f, 1), Steel, "Metal").Shiny(0.7f, 0.6f); b.S("Cube", V(0, 0.9f, -0.3f), V(0.3f, 0.03f, 0.24f), Black).Shiny(0.9f);
                b.P("Cash register", 0.24f, 0.88f, -0.55f, 90); b.S("Cube", V(-0.3f, 1.5f, -1.15f), V(0.05f, 1.3f, 0.05f), Steel); b.S("Rounded cube", V(-0.3f, 2.25f, -1.15f), V(0.4f, 0.36f, 0.14f), "#7BDCA4").Glow(1).Named("Lane light"); b.S("Row of boxes", V(0, 0.97f, 0.7f), V(0.7f, 0.18f, 0.2f), "#E8A23A", "Plain", V(0, 80, 0)).Ghost();
            });
            Piece("Shop", "Shopping cart", b =>
            {
                b.S("Cube", V(0, 0.5f, 0.05f), V(0.46f, 0.02f, 0.76f), Steel, "Metal"); foreach (var s in Both) { b.S("Gate bars", V(0.24f * s, 0.7f, 0.05f), V(0.8f, 0.4f, 0.02f), Steel, "Plain", V(0, 90, 0)).Shiny(0.7f, 0.7f); b.S("Gate bars", V(0, 0.7f, 0.05f + 0.39f * s), V(0.48f, 0.4f, 0.02f), Steel).Shiny(0.7f, 0.7f); b.Rod("Cylinder", V(0.2f * s, 0.1f, 0.42f), V(0.22f * s, 0.94f, -0.5f), 0.03f, Steel); b.Rod("Cylinder", V(0.21f * s, 0.12f, -0.36f), V(0.21f * s, 0.5f, -0.1f), 0.03f, Steel); foreach (var k in Both) b.S("Cylinder", V(0.2f * s, 0.06f, 0.4f * k), V(0.12f, 0.03f, 0.12f), Black, "Plain", V(0, 0, 90)); }
                b.S("Cylinder", V(0, 0.94f, -0.5f), V(0.05f, 0.5f, 0.05f), Red, "Plain", V(0, 0, 90)); b.S("Cube", V(0, 0.14f, 0), V(0.4f, 0.02f, 0.76f), Steel);
            });
            Piece("Shop", "Vending machine", b =>
            {
                b.S("Rounded cube", V(0, 0.96f, 0), V(1, 1.92f, 0.8f), Red).Shiny(0.6f, 0.2f); b.S("Cube", V(-0.12f, 1.12f, 0.385f), V(0.64f, 1.3f, 0.04f), "#22262C").Glow(0.05f); for (int i = 0; i < 4; i++) { b.S(i % 2 == 0 ? "Row of cans" : "Row of boxes", V(-0.12f, 0.66f + i * 0.31f, 0.43f), V(0.56f, 0.2f, 0.06f), Goods[(i * 3 + 1) % 8]).Glow(0.25f).Ghost(); }
                b.S("Cube", V(-0.12f, 1.12f, 0.47f), V(0.66f, 1.32f, 0.02f), "#CFE6F040").Shiny(0.95f).Ghost(); b.S("Cube", V(0.34f, 1.3f, 0.4f), V(0.16f, 0.3f, 0.03f), "#D5D9DC"); b.S("Cube", V(0.34f, 1.38f, 0.42f), V(0.12f, 0.06f, 0.01f), "#7FD0A0").Glow(1).Ghost(); b.S("Cube", V(-0.12f, 0.26f, 0.4f), V(0.6f, 0.2f, 0.03f), Black); b.S("Cube", V(0, 1.84f, 0.4f), V(0.86f, 0.1f, 0.02f), White).Glow(0.8f).Ghost();
            });
            Piece("Shop", "Cash machine", b =>
            {
                b.S("Rounded cube", V(0, 0.75f, 0), V(0.66f, 1.5f, 0.6f), "#2F5F8C").Shiny(0.5f, 0.2f); b.S("Cube", V(0, 1.62f, 0.06f), V(0.7f, 0.26f, 0.5f), "#7FC4F0").Glow(0.8f); b.Words("CASH", V(0, 1.62f, 0.32f), 0.18f, "#FFFFFF"); b.S("Cube", V(0, 1.24f, 0.295f), V(0.42f, 0.32f, 0.02f), "#9CD0F0").Glow(0.7f).Named("Screen"); b.S("Cube", V(0, 0.98f, 0.33f), V(0.46f, 0.04f, 0.2f), "#C4C7CA", "Plain", V(14, 0, 0)); b.S("Cube", V(0, 0.8f, 0.3f), V(0.36f, 0.05f, 0.02f), Black).Ghost();
            });
            Piece("Shop", "Coffee machine", b =>
            {
                b.S("Rounded cube", V(0, 0.27f, -0.06f), V(0.5f, 0.54f, 0.34f), "#2B2D30").Shiny(0.7f); b.S("Cube", V(0, 0.03f, 0.1f), V(0.5f, 0.06f, 0.3f), Steel, "Metal"); b.S("Cube", V(0, 0.46f, 0.1f), V(0.46f, 0.12f, 0.16f), Steel).Shiny(0.7f, 0.7f); foreach (var s in Both) { b.S("Cylinder", V(0.11f * s, 0.38f, 0.12f), V(0.04f, 0.06f, 0.04f), Iron).Ghost(); b.S("Cut cone", V(0.11f * s, 0.11f, 0.12f), V(0.09f, 0.1f, 0.09f), White, "Plain", V(180, 0, 0)).Ghost(); } b.S("Cube", V(0.14f, 0.47f, 0.185f), V(0.06f, 0.03f, 0.01f), Red).Glow(1).Ghost();
            });
            Piece("Shop", "Washing machine", b =>
            {
                b.S("Cube", V(0, 0.45f, 0), V(0.7f, 0.9f, 0.68f), "#E4E7E9").Shiny(0.6f); b.S("Cylinder", V(0, 0.42f, 0.345f), V(0.46f, 0.05f, 0.46f), Steel, "Plain", V(90, 0, 0)).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0, 0.42f, 0.365f), V(0.36f, 0.04f, 0.36f), "#3E5566", "Plain", V(90, 0, 0)).Shiny(0.95f).Named("Door"); b.S("Cube", V(0, 0.8f, 0.345f), V(0.64f, 0.12f, 0.02f), "#3A4650"); b.S("Cylinder", V(0.2f, 0.8f, 0.36f), V(0.08f, 0.03f, 0.08f), White, "Plain", V(90, 0, 0)).Ghost(); b.S("Cube", V(-0.15f, 0.8f, 0.357f), V(0.18f, 0.05f, 0.01f), "#7FD0A0").Glow(1).Ghost();
            });

            // ---- Public places ----
            Piece("Public places", "Diner booth", b =>
            {
                foreach (var s in Both) { b.S("Rounded cube", V(0.72f * s, 0.32f, 0), V(0.5f, 0.3f, 1.2f), Red, "Fabric").Shiny(0.5f); b.S("Rounded cube", V(0.96f * s, 0.72f, 0), V(0.16f, 0.96f, 1.2f), Red, "Fabric").Shiny(0.5f); b.S("Cube", V(0.78f * s, 0.09f, 0), V(0.44f, 0.18f, 1.14f), Iron); b.S("Cube", V(0.96f * s, 1.21f, 0), V(0.17f, 0.03f, 1.2f), Steel).Shiny(0.8f, 0.8f); }
                b.S("Rounded cube", V(0, 0.74f, 0), V(0.72f, 0.05f, 1.14f), White).Shiny(0.7f); b.S("Cylinder", V(0, 0.37f, 0), V(0.1f, 0.7f, 0.1f), Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0, 0.02f, 0), V(0.46f, 0.04f, 0.46f), Steel).Shiny(0.8f, 0.8f); b.S("Bottle", V(0.1f, 0.86f, -0.44f), V(0.06f, 0.19f, 0.06f), Red).Ghost(); b.S("Bottle", V(-0.02f, 0.86f, -0.46f), V(0.06f, 0.19f, 0.06f), "#EBC83A").Ghost();
            });
            Piece("Public places", "Bar stool", b => { b.S("Rounded cylinder", V(0, 0.72f, 0), V(0.38f, 0.1f, 0.38f), Red).Shiny(0.5f); b.S("Cylinder", V(0, 0.66f, 0), V(0.39f, 0.03f, 0.39f), Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0, 0.34f, 0), V(0.07f, 0.64f, 0.07f), Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0, 0.02f, 0), V(0.4f, 0.04f, 0.4f), Steel).Shiny(0.8f, 0.8f); b.S("Ring", V(0, 0.26f, 0), V(0.32f, 0.025f, 0.32f), Steel).Shiny(0.8f, 0.8f).Ghost(); });
            Piece("Public places", "Jukebox", b =>
            {
                b.S("Cube", V(0, 0.55f, 0), V(0.86f, 1.1f, 0.56f), DarkWood, "Wood"); b.S("Half circle", V(0, 1.3f, 0), V(0.86f, 0.42f, 0.56f), DarkWood, "Wood"); b.S("Half ring", V(0, 1.31f, 0.28f), V(0.84f, 0.42f, 0.07f), "#F2A23A").Glow(1.8f).Ghost(); foreach (var s in Both) b.S("Cylinder", V(0.385f * s, 0.6f, 0.28f), V(0.07f, 1, 0.07f), s < 0 ? "#E0508C" : "#4FB8E0").Glow(1.8f).Ghost();
                b.S("Half circle", V(0, 1.27f, 0.28f), V(0.62f, 0.28f, 0.03f), "#FFE3AE").Glow(1); b.S("Cube", V(0, 1.02f, 0.29f), V(0.62f, 0.18f, 0.04f), "#2B2D30"); for (int i = 0; i < 6; i++) b.S("Cube", V(-0.22f + i * 0.088f, 1.02f, 0.315f), V(0.05f, 0.05f, 0.02f), i % 2 == 0 ? White : Red).Glow(0.6f).Ghost(); b.S("Cube", V(0, 0.52f, 0.285f), V(0.6f, 0.66f, 0.03f), "#8C6A2E", "Stripes");
            });
            Piece("Public places", "Cinema seats", b =>
            {
                for (int i = 0; i < 5; i++) { float x = -1.24f + i * 0.62f; b.S("Rounded cube", V(x, 0.42f, 0.04f), V(0.52f, 0.14f, 0.5f), Wine, "Fabric"); b.S("Rounded cube", V(x, 0.78f, -0.26f), V(0.54f, 0.8f, 0.14f), Wine, "Fabric", V(-9, 0, 0)); }
                for (int i = 0; i < 6; i++) b.S("Cube", V(-1.55f + i * 0.62f, 0.31f, -0.02f), V(0.07f, 0.62f, 0.52f), "#2B2D30");
            });
            Piece("Public places", "Waiting seats", b =>
            {
                for (int i = 0; i < 3; i++) { float x = -0.56f + i * 0.56f; b.S("Rounded cube", V(x, 0.44f, 0.02f), V(0.5f, 0.05f, 0.46f), Blue); b.S("Rounded cube", V(x, 0.72f, -0.23f), V(0.5f, 0.42f, 0.05f), Blue, "Plain", V(-10, 0, 0)); }
                b.S("Cube", V(0, 0.38f, 0), V(1.6f, 0.06f, 0.08f), Steel, "Metal"); foreach (var s in Both) { b.S("Cube", V(0.6f * s, 0.2f, 0), V(0.05f, 0.36f, 0.05f), Steel, "Metal"); b.S("Cube", V(0.6f * s, 0.02f, 0), V(0.06f, 0.04f, 0.5f), Steel, "Metal"); }
            });
            Piece("Public places", "Turnstile", b =>
            {
                b.S("Rounded cube", V(0, 0.5f, 0), V(0.24f, 1, 1.3f), Steel, "Metal").Shiny(0.6f, 0.6f); b.S("Cube", V(0, 1.005f, 0), V(0.2f, 0.02f, 1.24f), "#2B2D30"); b.S("Cube", V(0, 1.03f, 0.45f), V(0.14f, 0.03f, 0.18f), "#5BA9E0").Glow(1).Ghost().Named("Card reader"); b.S("Arrow", V(0, 0.75f, 0.655f), V(0.14f, 0.14f, 0.02f), "#7BDCA4").Glow(1.4f).Ghost().Named("Arrow light");
                var gate = b.Add(Make.Group("Gate", V(0.13f, 0.62f, -0.1f))); b.S("Rounded square", V(0.02f, 0, 0.26f), V(0.5f, 0.6f, 0.03f), "#E8757580", "Plain", V(0, 90, 0), gate.id).Shiny(0.9f);   // turn it by 90 to shut the way
            });
            Piece("Public places", "Ticket machine", b =>
            {
                b.S("Rounded cube", V(0, 0.95f, 0), V(0.9f, 1.9f, 0.5f), "#2F5F8C").Shiny(0.5f, 0.2f); b.S("Cube", V(-0.1f, 1.35f, 0.25f), V(0.5f, 0.4f, 0.02f), "#9CD0F0").Glow(0.8f).Named("Screen"); b.S("Cube", V(0.3f, 1.35f, 0.25f), V(0.14f, 0.3f, 0.03f), "#C4C7CA"); b.S("Cube", V(0.3f, 1.05f, 0.25f), V(0.16f, 0.05f, 0.03f), Black); b.S("Cube", V(-0.1f, 0.7f, 0.25f), V(0.4f, 0.16f, 0.03f), Black); b.S("Cube", V(0, 1.75f, 0.25f), V(0.84f, 0.2f, 0.02f), "#F2B93B").Glow(0.6f); b.Words("TICKETS", V(0, 1.75f, 0.27f), 0.14f, "#1C1C1E");
            });
            Piece("Public places", "Elevator", b =>
            {
                const string shell = "#6B6F75";
                b.S("Cube", V(0, 0.04f, -0.8f), V(2, 0.08f, 1.8f), "#4A4744", "Tiles"); b.S("Cube", V(0, 1.3f, -1.66f), V(2, 2.44f, 0.08f), WoodCol, "Wood"); foreach (var s in Both) b.S("Cube", V(0.96f * s, 1.3f, -0.8f), V(0.08f, 2.44f, 1.66f), WoodCol, "Wood"); b.S("Cube", V(0, 2.56f, -0.8f), V(2, 0.08f, 1.8f), shell).Named("Ceiling"); b.S("Cube", V(0, 2.5f, -0.8f), V(1, 0.05f, 0.7f), White).Glow(1.4f).Ghost(); b.Add(Make.Light(V(0, 2.3f, -0.8f), "#FFF1D6", 2, 4));
                foreach (var s in Both) { b.S("Cube", V(0.86f * s, 1.3f, 0.08f), V(0.36f, 2.6f, 0.12f), Steel, "Metal").Shiny(0.6f, 0.6f); var door = b.Add(Make.Group(s < 0 ? "Left door" : "Right door", V(0.34f * s, 1.16f, 0.02f))); b.S("Cube", V(0, 0, 0), V(0.68f, 2.16f, 0.05f), "#B4B9BE", "Metal", default, door.id).Shiny(0.7f, 0.7f); }
                b.S("Cube", V(0, 2.42f, 0.08f), V(1.38f, 0.36f, 0.12f), Steel, "Metal").Shiny(0.6f, 0.6f); b.S("Cube", V(0, 2.42f, 0.145f), V(0.36f, 0.16f, 0.02f), Black); b.Words("1", V(0, 2.42f, 0.16f), 0.14f, "#F2A23A"); b.S("Cylinder", V(0.86f, 1.15f, 0.15f), V(0.08f, 0.03f, 0.08f), "#F2A23A", "Plain", V(90, 0, 0)).Glow(1.2f).Ghost().Named("Call button");
            });
            Piece("Public places", "Hospital bed", b =>
            {
                b.S("Cube", V(0, 0.42f, 0), V(0.92f, 0.08f, 2), Steel, "Metal"); b.S("Rounded cube", V(0, 0.55f, 0), V(0.88f, 0.18f, 1.94f), "#DDE8EE", "Fabric"); b.S("Rounded cube", V(0, 0.6f, 0.36f), V(0.94f, 0.14f, 1.2f), "#8FC1C9", "Fabric"); b.S("Rounded cube", V(0, 0.68f, -0.72f), V(0.62f, 0.12f, 0.36f), "#FFFFFF", "Fabric");
                foreach (var s in Both) { b.S("Rounded square", V(0, 0.72f, 1.02f * s), V(0.94f, s < 0 ? 0.8f : 0.6f, 0.05f), White); b.S("Railing", V(0.48f * s, 0.72f, -0.3f), V(0.8f, 0.3f, 0.03f), Steel, "Plain", V(0, 90, 0)); foreach (var k in Both) { b.S("Cube", V(0.38f * s, 0.24f, 0.8f * k), V(0.05f, 0.3f, 0.05f), Steel, "Metal"); b.S("Cylinder", V(0.38f * s, 0.06f, 0.8f * k), V(0.12f, 0.05f, 0.12f), Black, "Plain", V(0, 0, 90)); } }
            });
            Piece("Public places", "Drip stand", b => { b.S("Star", V(0, 0.02f, 0), V(0.56f, 0.56f, 0.04f), Steel, "Metal", V(90, 0, 0)); b.S("Cylinder", V(0, 0.98f, 0), V(0.035f, 1.9f, 0.035f), Steel).Shiny(0.8f, 0.8f); b.S("Cube", V(0, 1.9f, 0), V(0.36f, 0.025f, 0.025f), Steel); b.S("Rounded cube", V(0.15f, 1.68f, 0), V(0.16f, 0.3f, 0.06f), "#CFE6F0B0").Shiny(0.8f).Ghost(); b.Rod("Cylinder", V(0.15f, 1.53f, 0), V(0.05f, 0.9f, 0.04f), 0.012f, White).Ghost(); b.S("Cube", V(0, 1.2f, 0.06f), V(0.16f, 0.2f, 0.1f), Blue); });
            Piece("Public places", "Heart monitor", b =>
            {
                b.S("Star", V(0, 0.02f, 0), V(0.56f, 0.56f, 0.04f), Steel, "Metal", V(90, 0, 0)); b.S("Cylinder", V(0, 0.6f, 0), V(0.05f, 1.1f, 0.05f), Steel).Shiny(0.8f, 0.8f); b.S("Rounded cube", V(0, 1.32f, 0), V(0.52f, 0.42f, 0.16f), White); b.S("Cube", V(-0.02f, 1.34f, 0.08f), V(0.42f, 0.3f, 0.01f), "#101A1E").Named("Screen");
                float[] beat = { 0, 0, 0.1f, -0.07f, 0, 0 }; for (int i = 0; i < 5; i++) b.Rod("Cube", V(-0.2f + i * 0.072f, 1.35f + beat[i], 0.088f), V(-0.128f + i * 0.072f, 1.35f + beat[i + 1], 0.088f), 0.012f, "#5BE08A").Glow(2.5f).Ghost(); for (int i = 0; i < 3; i++) b.S("Cylinder", V(-0.12f + i * 0.12f, 1.15f, 0.085f), V(0.04f, 0.02f, 0.04f), i == 0 ? Red : "#8A949C", "Plain", V(90, 0, 0)).Ghost();
            });
            Piece("Public places", "Jail cell", b =>
            {
                b.S("Cube", V(0, 0.03f, 0), V(2.8f, 0.06f, 3), Grey, "Concrete"); b.S("Cube", V(0, 1.4f, -1.44f), V(2.8f, 2.7f, 0.12f), "#8E8A84", "Bricks"); foreach (var s in Both) b.S("Cube", V(1.34f * s, 1.4f, 0), V(0.12f, 2.7f, 2.78f), "#8E8A84", "Bricks");
                b.S("Gate bars", V(-0.72f, 1.4f, 1.4f), V(1.12f, 2.7f, 0.08f), Iron).Shiny(0.5f, 0.6f); b.S("Cube", V(0.52f, 2.6f, 1.4f), V(1.5f, 0.3f, 0.08f), Iron); var door = b.Add(Make.Group("Cell door", V(1.24f, 1.24f, 1.4f), V(0, 70, 0))); b.S("Gate bars", V(-0.66f, 0, 0), V(1.32f, 2.36f, 0.06f), Iron, "Plain", default, door.id).Shiny(0.5f, 0.6f); b.S("Cube", V(-1.2f, -0.1f, 0), V(0.16f, 0.24f, 0.12f), Steel, "Metal", default, door.id);
                b.S("Cube", V(-0.86f, 0.42f, -0.4f), V(0.8f, 0.08f, 1.9f), Iron, "Metal"); b.S("Rounded cube", V(-0.86f, 0.51f, -0.4f), V(0.74f, 0.12f, 1.84f), "#6B6A52", "Fabric"); b.S("Rounded cube", V(-0.86f, 0.6f, -1.1f), V(0.5f, 0.1f, 0.3f), Cream, "Fabric"); foreach (var z in new[] { -1.2f, 0.4f }) b.S("Cube", V(-0.86f, 0.22f, z), V(0.7f, 0.34f, 0.06f), Iron); b.P("Toilet", 0.7f, 0.06f, -1);
            });
        }

        // ---- Outdoors ----

        static void Saloon(B b, string color)
        {
            b.S("Rounded cube", V(0, 0.62f, 0), V(1.8f, 0.62f, 4.1f), color).Shiny(0.85f, 0.3f); b.S("Trapezoid", V(0, 1.18f, -0.2f), V(2.5f, 0.6f, 1.55f), "#22303C", "Plain", V(0, 90, 0)).Shiny(0.95f); b.S("Rounded cube", V(0, 1.47f, -0.2f), V(1.5f, 0.09f, 1.4f), color).Shiny(0.85f, 0.3f);
            foreach (var x in new[] { -0.86f, 0.86f }) foreach (var z in new[] { -1.25f, 1.25f }) { b.S("Cylinder", V(x, 0.36f, z), V(0.72f, 0.26f, 0.72f), Black, "Plain", V(0, 0, 90)); b.S("Cylinder", V(x * 1.12f, 0.36f, z), V(0.4f, 0.09f, 0.4f), Steel, "Plain", V(0, 0, 90)).Shiny(0.8f, 0.8f); }
            foreach (var x in new[] { -0.6f, 0.6f }) { b.S("Cylinder", V(x, 0.68f, 2.04f), V(0.26f, 0.06f, 0.26f), "#FFF6DC", "Plain", V(90, 0, 0)).Glow(1.5f); b.S("Cube", V(x, 0.7f, -2.04f), V(0.34f, 0.13f, 0.05f), "#E03A30").Glow(0.8f); }
        }

        static void AddOutdoorParts()
        {
            Piece("Street", "Gas pump", b =>
            {
                b.S("Cube", V(0, 0.08f, 0), V(0.9f, 0.16f, 0.7f), Grey, "Concrete"); b.S("Rounded cube", V(0, 0.86f, 0), V(0.72f, 1.44f, 0.5f), White).Shiny(0.6f); b.S("Cube", V(0, 1.72f, 0), V(0.8f, 0.3f, 0.56f), Red).Glow(0.25f);
                foreach (var s in Both)
                {
                    b.S("Cube", V(-0.06f, 1.24f, 0.25f * s), V(0.44f, 0.3f, 0.02f), "#22303C"); b.S("Cube", V(-0.06f, 1.28f, 0.262f * s), V(0.36f, 0.09f, 0.01f), "#F2B93B").Glow(1).Ghost(); b.S("Cube", V(0, 0.62f, 0.25f * s), V(0.6f, 0.5f, 0.02f), Red);
                    b.S("Cube", V(0.4f * s, 1.08f, 0), V(0.1f, 0.3f, 0.12f), Black); b.Rod("Cylinder", V(0.46f * s, 1.16f, 0.06f), V(0.46f * s, 1.02f, 0.2f), 0.05f, "#3A3D42").Ghost().Named("Nozzle"); b.S("Half ring", V(0.44f * s, 0.62f, -0.02f), V(0.5f, 0.8f, 0.05f), Black, "Plain", V(180, 90, 0)).Ghost();
                }
            });

            // ---- Vehicles ----
            Piece("Vehicles", "Car", b => Saloon(b, "#B8433A"));
            Piece("Vehicles", "Taxi", b => { Saloon(b, "#F2B93B"); b.S("Rounded cube", V(0, 1.6f, -0.2f), V(0.56f, 0.2f, 0.22f), White).Glow(1); b.Words("TAXI", V(0, 1.6f, -0.08f), 0.16f, "#1C1C1E"); foreach (var s in Both) b.S("Cube", V(0.9f * s, 0.62f, 0), V(0.02f, 0.12f, 3), "#1C1C1E", "Checker").Ghost(); });
            Piece("Vehicles", "Police car", b =>
            {
                Saloon(b, "#EDEDE8"); foreach (var s in Both) { b.S("Cube", V(0.9f * s, 0.62f, 0), V(0.02f, 0.2f, 3), "#2F4F8C").Ghost(); b.Words("POLICE", V(0.92f * s, 0.63f, 0), 0.2f, "#FFFFFF").rot = V(0, 90 * s, 0); b.S("Rounded cube", V(0.3f * s, 1.58f, -0.2f), V(0.56f, 0.14f, 0.26f), s < 0 ? "#E03A30" : "#3F7FE0").Glow(1.6f).Named(s < 0 ? "Red light" : "Blue light"); }
            });
            Piece("Vehicles", "Bus", b =>
            {
                const string body = "#2F7F6B"; const float floor = 0.32f;
                b.S("Cube", V(0, 0.24f, 0), V(2.48f, 0.16f, 8.9f), "#3A3D42", "Metal"); b.S("Cube", V(0, floor - 0.01f, 0), V(2.4f, 0.03f, 8.8f), "#6B6F75", "Dots");
                b.S("Cube", V(-1.2f, 0.78f, 0), V(0.1f, 0.94f, 9), body).Shiny(0.7f); b.S("Cube", V(-1.2f, 1.8f, 0), V(0.04f, 1.12f, 8.8f), "#9FC4D480").Shiny(0.95f);
                // The doorways are on the right, behind the driver's window and in the middle.
                foreach (var (from, to) in new[] { (-4.5f, -0.7f), (0.6f, 3.1f), (4.2f, 4.5f) }) { b.S("Cube", V(1.2f, 0.78f, (from + to) / 2), V(0.1f, 0.94f, to - from), body).Shiny(0.7f); b.S("Cube", V(1.2f, 1.8f, (from + to) / 2), V(0.04f, 1.12f, to - from), "#9FC4D480").Shiny(0.95f); foreach (var z in new[] { from, to }) b.S("Cube", V(1.2f, 1.6f, Mathf.Clamp(z, -4.44f, 4.44f)), V(0.12f, 2, 0.1f), "#2B2D30"); }
                foreach (var z in new[] { -4.44f, -1.5f, 1.5f, 4.44f }) b.S("Cube", V(-1.2f, 1.8f, z), V(0.12f, 1.16f, 0.1f), "#2B2D30"); foreach (var s in Both) b.S("Cube", V(1.2f * s, 2.58f, 0), V(0.1f, 0.48f, 9), body).Shiny(0.7f);
                foreach (var s in Both) { b.S("Cube", V(0, 0.78f, 4.46f * s), V(2.5f, 0.94f, 0.1f), body).Shiny(0.7f); b.S("Cube", V(0, 1.8f, 4.46f * s), V(2.4f, 1.12f, 0.04f), "#9FC4D480").Shiny(0.95f); b.S("Cube", V(0, 2.58f, 4.46f * s), V(2.5f, 0.48f, 0.1f), body).Shiny(0.7f); foreach (var x in Both) b.S("Cylinder", V(0.95f * x, 0.7f, 4.51f * s), V(0.24f, 0.05f, 0.24f), s > 0 ? "#FFF6DC" : "#E03A30", "Plain", V(90, 0, 0)).Glow(1.4f).Ghost(); }
                b.S("Cube", V(0, 2.58f, 4.52f), V(1.7f, 0.34f, 0.03f), Black); b.Words("12  CENTRAL", V(0, 2.58f, 4.545f), 0.24f, "#F2A23A"); var roof = b.Add(Make.Group("Roof", V(0, 2.88f, 0))); b.S("Rounded cube", V(0, 0, 0), V(2.5f, 0.2f, 9), "#E9ECEC", "Plain", default, roof.id); b.S("Cube", V(0, 0.16f, -2.4f), V(1.4f, 0.2f, 1.8f), "#D5D9DC", "Metal", default, roof.id);
                foreach (var x in Both) foreach (var z in new[] { -2.7f, 2.2f }) { b.S("Cylinder", V(1.14f * x, 0.46f, z), V(0.92f, 0.28f, 0.92f), Black, "Plain", V(0, 0, 90)); b.S("Cylinder", V(1.28f * x, 0.46f, z), V(0.5f, 0.05f, 0.5f), Steel, "Plain", V(0, 0, 90)).Shiny(0.8f, 0.8f).Ghost(); }
                for (int i = 0; i < 8; i++) { float z = i < 5 ? 2.2f - i * 1.4f : -1.2f - (i - 5) * 1.3f, x = i < 5 ? -0.78f : 0.78f; b.S("Rounded cube", V(x, floor + 0.3f, z), V(0.72f, 0.36f, 0.44f), Blue, "Fabric"); b.S("Rounded cube", V(x, floor + 0.72f, z - 0.24f), V(0.72f, 0.72f, 0.1f), Blue, "Fabric"); }
                b.S("Rounded cube", V(-0.7f, floor + 0.3f, 3.5f), V(0.5f, 0.5f, 0.46f), Black, "Fabric"); b.S("Rounded cube", V(-0.7f, floor + 0.8f, 3.25f), V(0.5f, 0.7f, 0.1f), Black, "Fabric"); b.S("Donut", V(-0.7f, floor + 0.86f, 3.98f), V(0.46f, 0.12f, 0.46f), Black, "Plain", V(40, 0, 0)).Ghost(); b.S("Cube", V(-0.6f, floor + 0.45f, 4.25f), V(1.1f, 0.7f, 0.3f), "#2B2D30");
                foreach (var z in new[] { 2.9f, 0.7f, -0.6f }) b.S("Cylinder", V(0.42f, 1.55f, z), V(0.04f, 2.46f, 0.04f), "#F2B93B").Shiny(0.7f); b.Add(Make.Light(V(0, 2.5f, 0.5f), "#FFF1D6", 2, 6));
            });
            Piece("Vehicles", "Subway train", b =>
            {
                const string body = "#C8CCD0"; const float floor = 1;
                b.S("Cube", V(0, 0.7f, 0), V(11.4f, 0.4f, 2), "#2B2D30", "Metal"); b.S("Cube", V(0, floor - 0.05f, 0), V(12, 0.1f, 2.6f), "#6B6F75", "Dots"); foreach (var s in Both) foreach (var k in Both) b.S("Cylinder", V(4 * s + 0.8f * k, 0.4f, 0), V(0.8f, 1.7f, 0.8f), "#3A3D42", "Metal", V(90, 0, 0));
                // The side with the doorways faces the platform.
                b.S("Cube", V(0, 1.42f, -1.26f), V(12, 0.84f, 0.08f), body, "Metal").Shiny(0.6f, 0.5f); b.S("Cube", V(0, 2.36f, -1.26f), V(11.9f, 1.06f, 0.03f), "#9FC4D480").Shiny(0.95f); b.S("Cube", V(0, 1.5f, -1.305f), V(12, 0.2f, 0.02f), Red).Ghost(); for (int i = 0; i < 5; i++) b.S("Cube", V(-5.92f + i * 2.96f, 2.36f, -1.26f), V(0.14f, 1.08f, 0.1f), body, "Metal");
                foreach (var (from, to) in new[] { (-6f, -4.7f), (-3.3f, -0.7f), (0.7f, 3.3f), (4.7f, 6f) }) { float x = (from + to) / 2, w = to - from; b.S("Cube", V(x, 1.42f, 1.26f), V(w, 0.84f, 0.08f), body, "Metal").Shiny(0.6f, 0.5f); b.S("Cube", V(x, 2.36f, 1.26f), V(w, 1.06f, 0.03f), "#9FC4D480").Shiny(0.95f); b.S("Cube", V(x, 1.5f, 1.305f), V(w - 0.2f, 0.2f, 0.02f), Red).Ghost(); foreach (var k in new[] { from + 0.06f, to - 0.06f }) b.S("Cube", V(k, 1.94f, 1.26f), V(0.12f, 1.9f, 0.1f), "#8A949C", "Metal"); }
                foreach (var s in Both) { b.S("Cube", V(0, 3.12f, 1.26f * s), V(12, 0.48f, 0.08f), body, "Metal").Shiny(0.6f, 0.5f); b.S("Cube", V(5.96f * s, 1.42f, 0), V(0.08f, 0.84f, 2.6f), body, "Metal").Shiny(0.6f, 0.5f); b.S("Cube", V(5.96f * s, 2.36f, 0), V(0.03f, 1.06f, 2.5f), "#9FC4D480").Shiny(0.95f); b.S("Cube", V(5.96f * s, 3.12f, 0), V(0.08f, 0.48f, 2.6f), body, "Metal").Shiny(0.6f, 0.5f); foreach (var k in Both) b.S("Cylinder", V(6.02f * s, 1.3f, 0.9f * k), V(0.24f, 0.05f, 0.24f), s > 0 ? "#FFF6DC" : "#E03A30", "Plain", V(0, 0, 90)).Glow(1.6f).Ghost(); }
                var roof = b.Add(Make.Group("Roof", V(0, 3.34f, 0))); b.S("Half circle", V(0, 0.16f, 0), V(2.64f, 0.34f, 12), "#A3ADB5", "Metal", V(0, 90, 0), roof.id); b.S("Cube", V(0, -0.02f, 0), V(11, 0.04f, 0.26f), White, "Plain", default, roof.id).Glow(1.6f).Ghost(); foreach (var s in Both) b.Add(Make.Light(V(3 * s, 3, 0), "#F2F6FF", 3, 7));
                foreach (var (x, z, w) in new[] { (-2f, -1f, 6.6f), (3.6f, -1f, 3.4f), (-2f, 1f, 2.3f), (2f, 1f, 2.3f) }) { b.S("Rounded cube", V(x, floor + 0.42f, z), V(w, 0.1f, 0.46f), Blue, "Fabric"); b.S("Cube", V(x, floor + 0.2f, z * 1.12f), V(w, 0.38f, 0.2f), "#8A949C"); b.S("Rounded cube", V(x, floor + 0.7f, z * 1.17f), V(w, 0.44f, 0.08f), Blue, "Fabric"); }
                foreach (var x in new[] { -4f, 0, 4f }) b.S("Cylinder", V(x, floor + 1.17f, 0), V(0.04f, 2.34f, 0.04f), "#F2B93B").Shiny(0.7f);
            });

            // ---- Playground ----
            Piece("Playground", "Swings", b =>
            {
                foreach (var s in Both) foreach (var k in Both) b.Rod("Cylinder", V(1.75f * s, 0, 0.85f * k), V(1.6f * s, 2.42f, 0), 0.09f, Red).Shiny(0.6f); b.S("Cylinder", V(0, 2.42f, 0), V(0.1f, 3.4f, 0.1f), "#F2B93B", "Plain", V(0, 0, 90)).Shiny(0.6f);
                foreach (var s in Both) { var g = b.Add(Make.Group("Swing", V(0.72f * s, 2.42f, 0))); b.S("Rounded cube", V(0, -1.92f, 0), V(0.52f, 0.05f, 0.24f), Black, "Plain", default, g.id); foreach (var k in Both) b.S("Cylinder", V(0.24f * k, -0.96f, 0), V(0.02f, 1.92f, 0.02f), Steel, "Plain", default, g.id).Ghost(); }
            });
            Piece("Playground", "Slide", b =>
            {
                b.S("Cube", V(0, 1.6f, -1.1f), V(0.9f, 0.08f, 0.9f), Blue); foreach (var x in Both) foreach (var z in new[] { -1.5f, -0.7f }) b.S("Cylinder", V(0.4f * x, 1.25f, z), V(0.08f, 2.5f, 0.08f), "#F2B93B").Shiny(0.6f); foreach (var s in Both) b.S("Railing", V(0.42f * s, 2.02f, -1.1f), V(0.8f, 0.76f, 0.05f), "#F2B93B", "Plain", V(0, 90, 0)); b.S("Pyramid", V(0, 2.75f, -1.1f), V(1.2f, 0.5f, 1.2f), Red);
                b.S("Ladder", V(0, 0.82f, -1.78f), V(0.7f, 1.78f, 0.08f), "#F2B93B", "Plain", V(18, 0, 0)); b.Rod("Cube", V(0, 1.6f, -0.66f), V(0, 0.32f, 1.3f), 0.06f, Red).scale = V(0.66f, 2.342f, 0.05f); b.S("Cube", V(0, 0.3f, 1.6f), V(0.66f, 0.05f, 0.7f), Red); b.S("Cube", V(0, 0.14f, 1.85f), V(0.5f, 0.28f, 0.08f), "#F2B93B");
                foreach (var s in Both) { b.Rod("Cube", V(0.35f * s, 1.72f, -0.62f), V(0.35f * s, 0.42f, 1.34f), 0.06f, Red).scale = V(0.05f, 2.36f, 0.2f); b.S("Cube", V(0.35f * s, 0.38f, 1.62f), V(0.05f, 0.18f, 0.72f), Red); }
            });
            Piece("Playground", "Seesaw", b =>
            {
                b.S("Triangle", V(0, 0.24f, 0), V(0.6f, 0.48f, 0.3f), "#F2B93B"); var g = b.Add(Make.Group("Plank", V(0, 0.52f, 0), V(0, 0, 9))); b.S("Rounded cube", V(0, 0, 0), V(3, 0.07f, 0.28f), Red, "Plain", default, g.id); foreach (var s in Both) { b.S("Half ring", V(0.95f * s, 0.12f, 0), V(0.26f, 0.22f, 0.04f), Steel, "Plain", V(0, 90, 0), g.id).Ghost(); b.S("Rounded cube", V(1.28f * s, 0.05f, 0), V(0.36f, 0.05f, 0.34f), Blue, "Plain", default, g.id); }
            });
            Piece("Playground", "Roundabout", b =>
            {
                b.S("Cylinder", V(0, 0.07f, 0), V(0.4f, 0.14f, 0.4f), Iron); var g = b.Add(Make.Group("Turning part", V(0, 0.2f, 0))); b.S("Cylinder", V(0, 0, 0), V(2, 0.1f, 2), Blue, "Dots", default, g.id); b.S("Cylinder", V(0, 0.4f, 0), V(0.12f, 0.8f, 0.12f), Steel, "Plain", default, g.id).Shiny(0.7f, 0.7f); b.S("Ring", V(0, 0.8f, 0), V(0.5f, 0.05f, 0.5f), "#F2B93B", "Plain", default, g.id);
                for (int i = 0; i < 4; i++) b.S("Half ring", MathX.Euler(0, i * 90, 0) * V(0, 0.4f, 0.62f), V(0.62f, 0.72f, 0.05f), i % 2 == 0 ? Red : "#F2B93B", "Plain", V(0, i * 90 + 90, 0), g.id).Shiny(0.6f);
            });
            Piece("Playground", "Sandbox", b =>
            {
                b.S("Open box", V(0, 0.15f, 0), V(2.6f, 0.3f, 2.6f), WoodCol, "Planks"); b.S("Cube", V(0, 0.11f, 0), V(2.3f, 0.16f, 2.3f), "#E3C98F", "Sand"); foreach (var s in Both) b.S("Cube", V(1.22f * s, 0.32f, 0), V(0.3f, 0.05f, 2.6f), WoodCol, "Wood");
                b.S("Cone", V(0.4f, 0.32f, -0.4f), V(0.7f, 0.3f, 0.7f), "#E3C98F", "Sand"); b.S("Cut cone", V(-0.5f, 0.3f, 0.3f), V(0.26f, 0.24f, 0.26f), Red, "Plain", V(180, 0, 0)).Ghost(); b.S("Cut cone", V(-0.45f, 0.28f, -0.5f), V(0.24f, 0.2f, 0.24f), "#E3C98F", "Sand"); b.Rod("Cylinder", V(-0.1f, 0.2f, 0.6f), V(0.18f, 0.24f, 0.4f), 0.03f, "#F2B93B").Ghost(); b.S("Leaf", V(0.26f, 0.22f, 0.34f), V(0.14f, 0.22f, 0.03f), Blue, "Plain", V(80, 125, 0)).Ghost();
            });
            Piece("Playground", "Monkey bars", b =>
            {
                foreach (var s in Both) { foreach (var k in Both) b.S("Cylinder", V(1.6f * s, 1.05f, 0.45f * k), V(0.08f, 2.1f, 0.08f), Blue).Shiny(0.6f); b.S("Ladder", V(1.6f * s, 0.9f, 0), V(0.9f, 1.8f, 0.05f), "#F2B93B", "Plain", V(0, 90, 0)); } b.S("Ladder", V(0, 2.1f, 0), V(0.98f, 3.3f, 0.06f), Red, "Plain", V(90, 90, 0));
            });
        }
    }
}
