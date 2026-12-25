using UnityEngine;

namespace StoryMaker
{
    /// <summary>Creepy things for scary stories, and the haunted house they come from.</summary>
    public static partial class SetPieces
    {
        const string HorrorCategory = "Horror", Sheet = "#A9A699", Charred = "#1A1413", OldWood = "#4A3628", Bone = "#EFE6DA";

        sealed partial class B
        {
            const float Way = 1.15f, WayTop = 2.2f;

            /// <summary>An inside wall with open doorways, panelled to hip height. It runs along X when both ends have the same z, otherwise along Z.</summary>
            public void Walled(float x0, float z0, float x1, float z1, float h, string color, params float[] doors)
            {
                bool along = Mathf.Abs(z1 - z0) < 0.001f; float at = along ? x0 : z0, end = along ? x1 : z1;
                SceneObject Bit(float from, float to, float y0, float y1, float thick, string c, string pattern, string name)
                {
                    float m = (from + to) / 2, y = Ground + (y0 + y1) / 2;
                    return S("Cube", along ? V(m, y, z0) : V(x0, y, m), V(to - from, y1 - y0, thick), c, pattern, V(0, along ? 0 : 90, 0)).Named(name);
                }
                void Run(float from, float to) { if (to - from < 0.03f) return; Bit(from, to, 0, h, 0.14f, color, "Plaster", "Wall"); Bit(from, to, 0, 0.98f, 0.18f, OldWood, "Planks", "Panelling"); }
                foreach (var d in doors)
                {
                    Run(at, d - Way / 2); Bit(d - Way / 2, d + Way / 2, WayTop, h, 0.14f, color, "Plaster", "Wall"); at = d + Way / 2;
                    S("Door frame", along ? V(d, Ground + 1.15f, z0) : V(x0, Ground + 1.15f, d), V(Way + 0.2f, 2.3f, 0.24f), "#3A2A1F", "Wood", V(0, along ? 0 : 90, 0));
                }
                Run(at, end);
            }

            /// <summary>A small round table to put one thing on.</summary>
            public void Stand(float x, float z, float h) { S("Cylinder", V(x, Ground + h - 0.02f, z), V(0.52f, 0.04f, 0.52f), "#3A2A1F", "Wood").Named("Small table"); S("Pillar", V(x, Ground + h / 2 - 0.02f, z), V(0.34f, h - 0.04f, 0.34f), "#3A2A1F", "Wood").Named("Table leg"); }

            /// <summary>A doorway's door, standing open by this many degrees. The hinge is at the lower end of the doorway.</summary>
            public void Swung(string name, float x, float z, bool along, float open) => Leaf(name, along ? V(x - Way / 2 + 0.04f, Ground, z) : V(x, Ground, z - Way / 2 + 0.04f), Way - 0.08f, WayTop - 0.04f, "#5A4030", open, "Planks", 1, along ? 0 : -90);

            /// <summary>A piece that rocks to and fro when a step gives it the "Sway" motion.</summary>
            public string Rocks(string piece, float x, float y, float z, float yaw)
            {
                var g = Add(Make.Group(piece, V(x, y, z), V(0, yaw + 90, 0))); var p = P(piece, 0, 0, 0); p.pos = default; p.rot = V(0, -90, 0); p.parent = g.id;
                return g.id;
            }
        }

        static void AddHorrorParts()
        {
            Piece(HorrorCategory, "Armchair under a sheet", b => { b.S("Dust sheet", V(0, 0.3f, 0.04f), V(1.08f, 0.6f, 1), Sheet, "Plaster").Named("Sheet"); b.S("Dust sheet", V(0, 0.56f, -0.33f), V(1.04f, 1.12f, 0.42f), Sheet, "Plaster").Named("Sheet"); foreach (var s in Both) b.S("Dust sheet", V(0.43f * s, 0.38f, 0.06f), V(0.32f, 0.76f, 0.94f), Sheet, "Plaster").Named("Sheet"); });
            Piece(HorrorCategory, "Sofa under a sheet", b => { b.S("Dust sheet", V(0, 0.3f, 0.04f), V(2.2f, 0.6f, 1), Sheet, "Plaster").Named("Sheet"); b.S("Dust sheet", V(0, 0.53f, -0.33f), V(2.16f, 1.06f, 0.42f), Sheet, "Plaster").Named("Sheet"); foreach (var s in Both) b.S("Dust sheet", V(0.98f * s, 0.37f, 0.06f), V(0.34f, 0.74f, 0.94f), Sheet, "Plaster").Named("Sheet"); });
            Piece(HorrorCategory, "Boarded window", b =>
            {
                b.Win(0, 0.8f, 0, 1.3f, 1.6f, 0, false, "#5A4636"); foreach (var (y, a, w) in new[] { (0.36f, 6f, 1.6f), (0.82f, -9f, 1.7f), (1.26f, 4f, 1.55f) }) { b.S("Cube", V(0, y, 0.165f), V(w, 0.2f, 0.035f), "#7A5C42", "Planks", V(0, 0, a)).Ghost().Named("Board"); foreach (var s in Both) b.S("Cylinder", V((w / 2 - 0.08f) * s, y + (w / 2 - 0.08f) * s * a * MathX.Deg, 0.185f), V(0.03f, 0.012f, 0.03f), Iron, "Plain", V(90, 0, 0)).Ghost().Named("Nail"); }
            });
            Piece(HorrorCategory, "Cobweb in a corner", b => b.S("Cobweb", V(0, 0.45f, 0), V(0.9f, 0.9f, 0.012f), "#D9DBDC").Ghost());
            Piece(HorrorCategory, "Porcelain doll", b =>
            {
                const string dress = "#7E2F3B", lace = "#EDE4D2", hair = "#241812";
                b.S("Cut cone", V(0, 0.1f, 0.01f), V(0.25f, 0.2f, 0.23f), dress, "Fabric").Named("Dress"); b.S("Cylinder", V(0, 0.022f, 0.01f), V(0.255f, 0.024f, 0.235f), lace, "Fabric").Named("Lace"); b.S("Rounded cylinder", V(0, 0.2f, 0), V(0.12f, 0.12f, 0.1f), dress, "Fabric").Named("Body"); b.S("Cylinder", V(0, 0.258f, 0), V(0.11f, 0.014f, 0.1f), lace, "Fabric").Named("Collar");
                b.S("Sphere", V(0, 0.325f, 0), V(0.13f, 0.14f, 0.125f), Bone).Shiny(0.9f).Named("Head"); b.S("Sphere", V(0, 0.341f, -0.02f), V(0.148f, 0.142f, 0.125f), hair).Shiny(0.5f).Named("Hair"); foreach (var s in Both) b.S("Teardrop", V(0.07f * s, 0.27f, -0.014f), V(0.05f, 0.14f, 0.05f), hair, "Plain", V(0, 0, 8 * s)).Shiny(0.5f).Named("Curl");
                b.S("Sphere", V(0.026f, 0.327f, 0.054f), V(0.026f, 0.028f, 0.016f), "#0C0A0A").Shiny(1).Ghost().Named("Eye"); b.S("Sphere", V(-0.026f, 0.327f, 0.054f), V(0.028f, 0.03f, 0.012f), Charred).Shiny(0).Ghost().Named("Missing eye"); b.S("Sphere", V(0, 0.291f, 0.055f), V(0.024f, 0.012f, 0.012f), "#A83A3E").Ghost().Named("Lips");
                foreach (var (x, y, a) in new[] { (-0.032f, 0.303f, 20f), (-0.03f, 0.353f, -14f) }) b.S("Cube", V(x, y, 0.053f), V(0.003f, 0.024f, 0.01f), "#4A3A34", "Plain", V(0, 0, a)).Ghost().Named("Crack");
                foreach (var s in Both) { b.Rod("Capsule", V(0.055f * s, 0.235f, 0), V(0.1f * s, 0.13f, 0.06f), 0.036f, dress, "Fabric").Named("Sleeve"); b.S("Sphere", V(0.104f * s, 0.12f, 0.066f), V(0.03f, 0.03f, 0.03f), Bone).Shiny(0.9f).Named("Hand"); b.Rod("Capsule", V(0.045f * s, 0.035f, 0.08f), V(0.055f * s, 0.03f, 0.19f), 0.042f, Bone).Shiny(0.8f).Named("Leg"); b.S("Egg", V(0.056f * s, 0.036f, 0.2f), V(0.04f, 0.05f, 0.05f), "#1C1412").Shiny(0.8f).Named("Shoe"); }
            });
            Piece(HorrorCategory, "Rocking horse", b =>
            {
                // It stands along X, so the "Sway" motion rocks it to and fro.
                const string paint = "#A9A296", mane = "#4A3A30", red = "#7E2F3B";
                foreach (var s in Both) { b.S("Half ring", V(0, 0.13f, 0.17f * s), V(1.3f, 0.26f, 0.05f), red, "Wood", V(180, 0, 0)).Named("Rocker"); foreach (var x in Both) b.Rod("Cut cone", V(0.36f * x, 0.1f, 0.17f * s), V(0.2f * x, 0.56f, 0.1f * s), 0.085f, paint, "Wood").Named("Leg"); } 
                b.S("Capsule", V(0, 0.62f, 0), V(0.27f, 0.74f, 0.25f), paint, "Wood", V(0, 0, 90)).Named("Body"); b.Rod("Cut cone", V(0.24f, 0.64f, 0), V(0.44f, 0.98f, 0), 0.22f, paint, "Wood").Named("Neck"); b.S("Egg", V(0.53f, 0.97f, 0), V(0.14f, 0.33f, 0.15f), paint, "Wood", V(0, 0, 62)).Named("Head"); b.S("Sphere", V(0.68f, 0.9f, 0), V(0.1f, 0.1f, 0.11f), "#8A8378").Named("Muzzle");
                foreach (var s in Both) { b.S("Cone", V(0.42f, 1.12f, 0.045f * s), V(0.05f, 0.1f, 0.05f), paint, "Wood").Named("Ear"); b.S("Sphere", V(0.54f, 1.0f, 0.062f * s), V(0.035f, 0.035f, 0.025f), "#0C0A0A").Shiny(1).Ghost().Named("Eye"); }
                foreach (var (x, y) in new[] { (0.21f, 0.84f), (0.28f, 0.97f), (0.35f, 1.08f) }) b.S("Teardrop", V(x, y, 0), V(0.12f, 0.2f, 0.05f), mane, "Fabric", V(0, 0, 118)).Named("Mane"); b.S("Teardrop", V(-0.44f, 0.52f, 0), V(0.11f, 0.4f, 0.1f), mane, "Fabric", V(0, 0, -16)).Named("Tail");
                b.S("Rounded cube", V(-0.02f, 0.755f, 0), V(0.32f, 0.06f, 0.27f), red, "Fabric").Named("Saddle"); b.S("Cylinder", V(0.36f, 0.92f, 0), V(0.03f, 0.36f, 0.03f), DarkWood, "Wood", V(90, 0, 0)).Named("Handle");
            });
            Piece(HorrorCategory, "Wheelchair", b =>
            {
                const string seat = "#3A2E28";
                foreach (var s in Both)
                {
                    b.S("Donut", V(0.31f * s, 0.31f, -0.08f), V(0.62f, 0.05f, 0.62f), Charred, "Plain", V(0, 0, 90)).Named("Tyre"); b.S("Spoked wheel", V(0.31f * s, 0.31f, -0.08f), V(0.58f, 0.08f, 0.58f), Steel, "Metal", V(0, 0, 90)).Shiny(0.6f, 0.7f); b.S("Cylinder", V(0.24f * s, 0.07f, 0.36f), V(0.14f, 0.04f, 0.14f), Charred, "Plain", V(0, 0, 90)).Named("Small wheel");
                    b.Rod("Cylinder", V(0.25f * s, 0.12f, 0.33f), V(0.25f * s, 0.69f, 0.14f), 0.026f, Steel).Shiny(0.6f, 0.7f).Named("Frame"); b.Rod("Cylinder", V(0.25f * s, 0.1f, -0.22f), V(0.25f * s, 0.95f, -0.32f), 0.028f, Steel).Shiny(0.6f, 0.7f).Named("Frame"); b.Rod("Cylinder", V(0.25f * s, 0.94f, -0.31f), V(0.25f * s, 0.93f, -0.46f), 0.035f, Charred).Named("Handle");
                    b.S("Rounded cube", V(0.26f * s, 0.7f, -0.06f), V(0.06f, 0.04f, 0.46f), seat, "Fabric").Named("Armrest"); b.S("Cube", V(0.12f * s, 0.14f, 0.44f), V(0.18f, 0.02f, 0.2f), Steel, "Plain", V(-12, 0, 0)).Shiny(0.6f, 0.7f).Named("Foot plate");
                }
                b.S("Rounded cube", V(0, 0.47f, 0.02f), V(0.5f, 0.06f, 0.46f), seat, "Fabric").Named("Seat"); b.S("Rounded cube", V(0, 0.74f, -0.27f), V(0.48f, 0.46f, 0.04f), seat, "Fabric", V(-6, 0, 0)).Named("Back");
            });
            Piece(HorrorCategory, "Music box", b =>
            {
                b.S("Cube", V(0, 0.05f, 0), V(0.22f, 0.1f, 0.16f), "#6E3F24", "Wood").Shiny(0.7f).Named("Box"); b.S("Cube", V(0, 0.103f, 0), V(0.2f, 0.008f, 0.14f), "#7E2F3B", "Fabric").Named("Lining"); b.S("Cube", V(0, 0.17f, -0.095f), V(0.22f, 0.15f, 0.02f), "#6E3F24", "Wood", V(-14, 0, 0)).Shiny(0.7f).Named("Lid"); b.S("Cube", V(0, 0.17f, -0.083f), V(0.18f, 0.11f, 0.006f), "#C6D9E2", "Plain", V(-14, 0, 0)).Shiny(1, 1).Ghost().Named("Mirror");
                var g = b.Add(Make.Group("Dancer", V(0, 0.107f, 0.01f))).id; b.S("Cylinder", V(0, 0.022f, 0), V(0.008f, 0.044f, 0.008f), Bone, "Plain", default, g).Ghost().Named("Leg"); b.S("Cone", V(0, 0.052f, 0), V(0.062f, 0.024f, 0.062f), "#E8C8CC", "Fabric", default, g).Ghost().Named("Skirt"); b.S("Cylinder", V(0, 0.068f, 0), V(0.014f, 0.026f, 0.014f), "#E8C8CC", "Plain", default, g).Ghost().Named("Body"); b.S("Sphere", V(0, 0.09f, 0), V(0.018f, 0.02f, 0.018f), Bone, "Plain", default, g).Ghost().Named("Head"); b.S("Half ring", V(0, 0.086f, 0), V(0.05f, 0.03f, 0.005f), Bone, "Plain", default, g).Ghost().Named("Arms");
                b.S("Cylinder", V(0.12f, 0.05f, 0), V(0.05f, 0.016f, 0.05f), Gold, "Plain", V(0, 0, 90)).Shiny(0.8f, 0.9f).Ghost().Named("Key");
            });
            Piece(HorrorCategory, "Old portrait", b =>
            {
                b.S("Cube", V(0, 0.5f, 0), V(0.72f, 0.92f, 0.03f), "#231C18").Named("Canvas"); b.S("Frame", V(0, 0.5f, 0.005f), V(0.82f, 1, 0.07f), "#8A6A30", "Wood").Shiny(0.6f, 0.5f).Named("Picture frame"); b.S("Half circle", V(0, 0.19f, 0.019f), V(0.54f, 0.3f, 0.006f), "#0E0C0D").Ghost().Named("Shoulders"); b.S("Egg", V(0, 0.53f, 0.012f), V(0.36f, 0.52f, 0.014f), "#0E0A09").Ghost().Named("Hair");
                b.S("Egg", V(0, 0.5f, 0.018f), V(0.22f, 0.34f, 0.014f), "#BFB4A2", "Plain", V(0, 0, 180)).Ghost().Named("Face"); foreach (var s in Both) { b.S("Sphere", V(0.045f * s, 0.54f, 0.026f), V(0.06f, 0.048f, 0.006f), Charred).Ghost().Named("Eye socket"); b.S("Sphere", V(0.045f * s, 0.54f, 0.03f), V(0.014f, 0.014f, 0.006f), "#F2EBDD").Glow(0.25f).Ghost().Named("Eye"); }
            });
            Piece(HorrorCategory, "Claw marks", b => { for (int i = 0; i < 4; i++) b.S("Diamond", V(-0.2f + i * 0.13f, 0.27f + (i == 1 || i == 2 ? 0.05f : 0), 0.004f), V(0.04f, 0.62f - 0.07f * (i == 3 ? 2 : i == 0 ? 1 : 0), 0.008f), "#100C0A", "Plain", V(0, 0, -13)).Shiny(0).Ghost().Named("Scratch"); });
            Piece(HorrorCategory, "Handprints", b => { foreach (var (x, y, a, w) in new[] { (-0.18f, 0.32f, 8f, -0.17f), (0.13f, 0.4f, -12f, 0.17f), (0.21f, 0.1f, -16f, 0.155f) }) b.S("Handprint", V(x, y, 0.004f), V(Mathf.Abs(w), 0.21f, 0.006f), "#2A1210", "Plain", V(0, w < 0 ? 180 : 0, a)).Shiny(0.2f).Ghost(); });
            Piece(HorrorCategory, "Circle of candles", b =>
            {
                b.S("Ring", V(0, 0.006f, 0), V(2, 0.01f, 2), "#D8D4C8").Ghost().Named("Chalk");
                for (int i = 0; i < 7; i++) { var o = MathX.Euler(0, i * 360f / 7, 0) * V(0, 0, 1); float h = 0.1f + 0.05f * (i * 3 % 4); b.S("Rounded cylinder", V(o.x, h / 2, o.z), V(0.08f, h, 0.08f), "#E8DDC2").Named("Candle"); b.S("Teardrop", V(o.x, h + 0.04f, o.z), V(0.03f, 0.07f, 0.03f), "#FFB54A").Glow(3).Ghost().Named("Flame"); b.S("Cylinder", V(o.x, 0.006f, o.z), V(0.16f, 0.012f, 0.14f), "#D8CCAE").Ghost().Named("Wax"); }
                b.Add(Make.Light(V(0, 0.6f, 0), "#FFA652", 3, 6, "", 0.5f));
            });
            Piece(HorrorCategory, "Iron gate", b =>
            {
                foreach (var s in Both)
                {
                    b.S("Cube", V(1.75f * s, 1.15f, 0), V(0.5f, 2.3f, 0.5f), "#6B6862", "Stone").Named("Post"); b.S("Cube", V(1.75f * s, 2.36f, 0), V(0.64f, 0.12f, 0.64f), "#57544F", "Stone").Named("Cap"); b.S("Sphere", V(1.75f * s, 2.6f, 0), V(0.4f, 0.4f, 0.4f), "#6B6862", "Stone").Named("Ball");
                    var g = b.Add(Make.Group(s < 0 ? "Left gate" : "Right gate", V(1.5f * s, 0, 0), V(0, s < 0 ? 62 : -48, 0))).id; b.S("Gate bars", V(-0.74f * s, 1.15f, 0), V(1.44f, 2.1f, 0.05f), Iron, "Metal", default, g).Named("Bars"); b.S("Ring", V(-1.2f * s, 1.1f, 0.05f), V(0.16f, 0.03f, 0.16f), Iron, "Metal", V(90, 0, 0), g).Ghost().Named("Handle");
                }
            });
            Piece(HorrorCategory, "Twisted tree", b => b.S("Bare tree", V(0, 2.68f, 0), V(3.8f, 5.4f, 3.6f), "#4A423C", "Bark"));
            Piece(HorrorCategory, "Dark woods", b => { b.S("Ring of pines", V(0, 4.6f, 0), V(100, 9.4f, 100), "#1D2B22", "Leaves").Tiling(2).Ghost(); b.S("Ring of pines", V(0, 5.6f, 0), V(118, 11.4f, 118), "#16211C", "Leaves", V(0, 77, 0)).Tiling(2).Ghost(); });
            Piece(HorrorCategory, "Old bookcase", b => { b.S("Bookcase", V(0, 1, 0), V(1.2f, 2, 0.38f), DarkWood, "Wood"); for (int i = 0; i < 4; i++) b.S("Row of books", V(i % 2 == 0 ? -0.05f : 0.04f, 0.205f + i * 0.48f, 0.01f), V(0.96f - 0.12f * (i % 3), 0.31f, 0.24f), new[] { "#5A3A30", "#3A4A44", "#6A5A3A", "#4A3444" }[i], "Fabric", V(0, i == 1 ? 180 : 0, 0)).Named("Books"); });
            Piece(HorrorCategory, "Chandelier", b =>
            {
                // Everything hangs from a group at the top, so "Sway" swings it.
                var g = b.Add(Make.Group("Chandelier arms", V(0, 1.1f, 0))).id; const string brass = "#7A5E2E";
                b.S("Cylinder", V(0, -0.35f, 0), V(0.025f, 0.7f, 0.025f), brass, "Metal", default, g).Ghost().Named("Chain"); b.S("Vase", V(0, -0.86f, 0), V(0.2f, 0.36f, 0.2f), brass, "Metal", default, g).Shiny(0.6f, 0.7f).Ghost().Named("Middle"); b.S("Ring", V(0, -0.82f, 0), V(1.1f, 0.04f, 1.1f), brass, "Metal", default, g).Shiny(0.6f, 0.7f).Ghost().Named("Hoop"); b.S("Sphere", V(0, -1.06f, 0), V(0.08f, 0.08f, 0.08f), brass, "Metal", default, g).Shiny(0.6f, 0.7f).Ghost().Named("Drop");
                for (int i = 0; i < 4; i++) { var o = MathX.Euler(0, i * 90, 0) * V(0, 0, 0.5f); if (i < 2) b.S("Cylinder", V(0, -0.82f, 0), V(0.022f, 1, 0.022f), brass, "Metal", V(90, i * 90, 0), g).Ghost().Named("Arm"); b.S("Rounded cylinder", V(o.x, -0.7f, o.z), V(0.05f, 0.2f, 0.05f), "#E8DDC2", "Plain", default, g).Ghost().Named("Candle"); b.S("Teardrop", V(o.x, -0.56f, o.z), V(0.03f, 0.08f, 0.03f), "#FFB54A", "Plain", default, g).Glow(3).Ghost().Named("Flame"); }
                var l = Make.Light(V(0, -0.6f, 0), "#FFAE62", 4, 8, g, 0.5f); b.list.Add(l);
            });
            Piece(HorrorCategory, "Bare bulb", b => { var g = b.Add(Make.Group("Bulb on a wire", V(0, 1, 0))).id; b.S("Cylinder", V(0, -0.38f, 0), V(0.014f, 0.76f, 0.014f), Black, "Plain", default, g).Ghost().Named("Wire"); b.S("Cylinder", V(0, -0.8f, 0), V(0.05f, 0.09f, 0.05f), Black, "Plain", default, g).Ghost().Named("Socket"); b.S("Teardrop", V(0, -0.91f, 0), V(0.1f, 0.16f, 0.1f), "#FFF0C8", "Plain", V(180, 0, 0), g).Glow(2.6f).Ghost().Named("Bulb"); b.list.Add(Make.Light(V(0, -0.95f, 0), "#FFE7B0", 3, 7, g, 0.35f)); });
            Piece(HorrorCategory, "Wall lamp", b => { b.S("Rounded cube", V(0, 0.14f, 0.015f), V(0.12f, 0.28f, 0.03f), "#7A5E2E", "Metal").Shiny(0.6f, 0.7f).Ghost().Named("Plate"); b.Rod("Cylinder", V(0, 0.12f, 0.03f), V(0, 0.16f, 0.15f), 0.022f, "#7A5E2E", "Metal").Ghost().Named("Arm"); b.S("Bowl", V(0, 0.18f, 0.16f), V(0.12f, 0.06f, 0.12f), "#7A5E2E", "Metal").Shiny(0.6f, 0.7f).Ghost().Named("Cup"); b.S("Egg", V(0, 0.27f, 0.16f), V(0.11f, 0.18f, 0.11f), "#FFD79A").Glow(1.6f).Ghost().Named("Glass"); b.Add(Make.Light(V(0, 0.32f, 0.3f), "#FFB76B", 2.5f, 6, "", 0.4f)); });
            Piece(HorrorCategory, "Broken floorboards", b =>
            {
                b.S("Flat panel", V(0, 0.006f, 0), V(1.15f, 0.01f, 0.86f), "#050404").Shiny(0).Ghost().Named("Hole"); foreach (var (x, z, w, yaw, up) in new[] { (-0.52f, -0.32f, 0.5f, 3f, 5f), (0.44f, -0.34f, 0.62f, -4f, 0f), (-0.4f, -0.1f, 0.66f, -2f, 9f), (0.56f, -0.08f, 0.4f, 5f, 3f), (-0.56f, 0.14f, 0.4f, 6f, 4f), (0.46f, 0.16f, 0.56f, -7f, 12f), (-0.36f, 0.35f, 0.76f, 2f, 2f), (0.54f, 0.36f, 0.42f, -3f, 5f) }) b.S("Cube", V(x, 0.022f + w * 0.5f * up * MathX.Deg, z), V(w, 0.025f, 0.17f), "#5E432F", "Wood", V(0, yaw, x < 0 ? up : -up)).Ghost().Named("Board");
            });
            Piece(HorrorCategory, "Fresh grave", b =>
            {
                b.S("Cube", V(0, 0.5f, -1.1f), V(0.6f, 1, 0.12f), "#8E8C88", "Stone").Named("Stone"); b.S("Cylinder", V(0, 1, -1.1f), V(0.6f, 0.12f, 0.6f), "#8E8C88", "Stone", V(90, 0, 0)).Named("Stone"); b.S("Flat panel", V(0, 0.012f, 0), V(0.86f, 0.012f, 1.8f), "#060504").Shiny(0).Ghost().Named("Hole"); foreach (var (x, z, w, d) in new[] { (-0.5f, 0f, 0.2f, 2.1f), (0.5f, 0f, 0.2f, 2.1f), (0f, 0.98f, 1.1f, 0.2f), (0f, -0.94f, 1.1f, 0.14f) }) b.S("Rounded cube", V(x, 0.03f, z), V(w, 0.1f, d), "#4A3A2C", "Dirt").Named("Edge");
                b.S("Dome", V(1.15f, 0.2f, 0.1f), V(1.1f, 0.44f, 1.7f), "#4A3A2C", "Dirt").Named("Dug-out earth"); b.Rod("Cylinder", V(1.1f, 0.3f, 0.3f), V(1.5f, 1.35f, 0.5f), 0.04f, WoodCol, "Wood").Named("Shovel handle"); b.S("Shield", V(1.05f, 0.24f, 0.27f), V(0.22f, 0.3f, 0.03f), Steel, "Metal", V(12, 20, 20)).Named("Shovel");
            });
        }

        static void AddHauntedHouse()
        {
            Place("Haunted house", V(0, 0, 21.6f), 180, e =>
            {
                e.time = 1; e.weather = "Storm"; e.clouds = 0.9f; e.fog = 0.42f; e.fogColor = C("#8FA0B8"); e.skyTint = C("#93A6C8"); e.groundPattern = "Grass"; e.groundColor = C("#2E3A2A"); e.music = "Mystery"; e.ambience = "Rain";
            }, b =>
            {
                const float h = 3.2f, G = 0.1f; const string outside = "#4B4A52", trim = "#6E6A70", paper = "#5C5A48";

                // ---- Outer walls. The windows at the front and at the end of the corridor are real ones ----
                b.S("Cube", V(0, 0.05f, 0), V(18, G, 13), "#4A3527", "Planks").Named("Floor"); b.S("Cube", V(0, G + h / 2, -6.4f), V(18, h, 0.2f), outside, "Planks").Named("Wall"); b.S("Cube", V(-8.89f, G + h / 2, 0), V(0.2f, h, 12.6f), outside, "Planks").Named("Wall");
                foreach (var s in Both) { b.S("Wall with two windows", V(4.79f * s, G + h / 2, 6.4f), V(8.42f, h, 0.2f), outside, "Planks").Named("Front wall"); b.S("Cube", V(4.79f * s, G + 1.76f, 6.4f), V(6.2f, 1.34f, 0.03f), "#8FA8B850").Shiny(0.95f).Named("Window"); foreach (var x in At(2.77f, 6.81f)) { b.S("Window frame", V(x * s, G + 1.76f, 6.4f), V(2.3f, 1.5f, 0.26f), trim, "Wood").Ghost().Named("Window frame"); b.S("Cube", V(x * s, G + 1.06f, 6.42f), V(2.2f, 0.08f, 0.34f), trim, "Wood").Ghost().Named("Sill"); } }
                b.S("Cube", V(0, G + 2.8f, 6.4f), V(1.16f, 0.8f, 0.2f), outside, "Planks").Named("Wall"); foreach (var s in Both) b.S("Cube", V(0.6f * s, G + 1.24f, 6.4f), V(0.12f, 2.48f, 0.28f), trim, "Wood").Named("Door frame"); b.S("Cube", V(0, G + 2.45f, 6.4f), V(1.3f, 0.12f, 0.28f), trim, "Wood").Named("Door frame"); b.Leaf("Front door", V(-0.54f, G, 6.4f), 1.08f, 2.36f, "#4A2A26", 92);
                b.S("Cube", V(8.89f, G + h / 2, 3.65f), V(0.2f, h, 5.3f), outside, "Planks").Named("Wall"); b.S("Cube", V(8.89f, G + h / 2, -3.65f), V(0.2f, h, 5.3f), outside, "Planks").Named("Wall"); b.S("Wall with window", V(8.89f, G + h / 2, 0), V(2, h, 0.2f), outside, "Planks", V(0, 90, 0)).Named("End wall"); b.S("Cube", V(8.89f, G + 1.76f, 0), V(0.03f, 1.34f, 0.84f), "#8FA8B850").Shiny(0.95f).Named("Window"); b.S("Window frame", V(8.89f, G + 1.76f, 0), V(0.95f, 1.5f, 0.26f), trim, "Wood", V(0, 90, 0)).Ghost().Named("Window frame");
                foreach (var (x, w) in new[] { (-6.2f, 1.2f), (3.1f, 1f), (6.2f, 1.1f) }) b.Win(x, 1.85f, -6.3f, w, 1.5f, 0, false, trim);

                // ---- Inside: a hall, a corridor across the house, and six rooms ----
                b.Walled(-8.79f, 0.9f, -2, 0.9f, h, paper, -7.3f); b.Walled(2, 0.9f, 8.79f, 0.9f, h, paper, 7.3f); b.Walled(-8.79f, -0.9f, 8.79f, -0.9f, h, paper, -5.6f, -1.6f, 2.3f, 6.7f); b.Walled(-2, 0.97f, -2, 6.3f, h, "#4F5244", 4.4f); b.Walled(2, 0.97f, 2, 6.3f, h, "#4F5244", 4.4f);
                b.Walled(-3.2f, -6.3f, -3.2f, -0.97f, h, "#46503F"); b.Walled(0, -6.3f, 0, -0.97f, h, "#7C7A84"); b.Walled(4.6f, -6.3f, 4.6f, -0.97f, h, "#6A4448", -5.1f);
                b.S("Cube", V(0, G + 2.95f, 0.9f), V(4, 0.5f, 0.24f), "#3A2A1F", "Wood").Named("Beam"); foreach (var s in Both) b.S("Cube", V(1.93f * s, G + 1.35f, 0.9f), V(0.2f, 2.7f, 0.26f), "#3A2A1F", "Wood").Named("Post");
                b.Swung("Study door", -5.6f, -0.9f, true, 96); b.Swung("Bathroom door", -1.6f, -0.9f, true, 100); b.Swung("Nursery door", 2.3f, -0.9f, true, 88); b.Swung("Bedroom door", 6.7f, -0.9f, true, 104);
                foreach (var (x, w, c, pattern) in new[] { (-6, 5.5f, "#3F4A3C", "Plaster"), (-1.6f, 3.05f, "#8C938C", "Tiles"), (2.3f, 4.45f, "#6E6C78", "Plaster"), (6.75f, 4.1f, "#5E3A40", "Stripes") }) b.S("Cube", V(x, G + h / 2, -6.29f), V(w, h, 0.03f), c, pattern).Ghost().Named("Wallpaper");
                b.S("Cube", V(-8.78f, G + h / 2, 0), V(0.03f, h, 12.6f), "#4A4A40", "Plaster").Ghost().Named("Wallpaper"); foreach (var (z, w, c) in new[] { (3.65f, 5.3f, "#55583F"), (-3.65f, 5.3f, "#5E3A40") }) b.S("Cube", V(8.78f, G + h / 2, z), V(0.03f, h, w), c, "Plaster").Ghost().Named("Wallpaper"); foreach (var s in Both) b.S("Wall with two windows", V(4.79f * s, G + h / 2, 6.285f), V(8.42f, h, 0.03f), s < 0 ? "#4A4A40" : "#55583F", "Plaster").Ghost().Named("Wallpaper");
                b.S("Cube", V(0, 0.106f, 0), V(17, 0.012f, 1.05f), "#4E1F26", "Carpet").Ghost().Named("Corridor carpet");

                // ---- Hall ----
                int from = b.list.Count; b.P("Grandfather clock", -1.7f, G, 2.1f, 90);
                // It stopped at ten to three.
                foreach (var (name, turn, far) in new[] { ("Hour hand", 85f, 0.053f), ("Minute hand", 300f, 0.075f) }) { var hand = b.list.Find(x => x.name == name && b.list.IndexOf(x) >= from); hand.pos = V(-Mathf.Sin(turn * MathX.Deg) * far, Mathf.Cos(turn * MathX.Deg) * far, hand.pos.z); hand.rot = V(0, 0, turn); }
                b.Stand(1.68f, 2.3f, 0.76f); b.P("Telephone", 1.68f, G + 0.76f, 2.3f, -90); b.P("Chandelier", 0, G + h - 1.1f, 3.7f); b.P("Cobweb in a corner", 1.46f, G + 2.28f, 6.24f, 180);

                // ---- Corridor ----
                foreach (var x in At(-4, 4.4f)) b.P("Wall lamp", x, G + 1.75f, 0.81f, 180); b.P("Old portrait", -3.6f, G + 1.2f, -0.82f); b.P("Wheelchair", -8.2f, G, 0.05f, 82); b.P("Claw marks", 3.45f, G + 1.08f, -0.825f); b.P("Handprints", -0.35f, G + 1.1f, -0.825f).scale = V(1.1f, 1.1f, 1);

                // ---- Living room: the fire is lit ----
                b.P("Fireplace", -8.42f, G, 3.6f, 90); b.Rocks("Rocking chair", -6.5f, G, 3.5f, -80); b.P("Sofa under a sheet", -5.4f, G, 5.65f, 180); b.P("Armchair under a sheet", -3.1f, G, 1.75f, -40); b.Stand(-5.1f, 1.4f, 0.7f); b.P("Gramophone", -5.1f, G + 0.7f, 1.4f); b.P("Old bookcase", -8.5f, G, 5.6f, 90); b.P("Rug", -6.3f, G, 3.6f); b.P("Broken floorboards", -3.6f, G, 3.2f, 24); b.P("Old portrait", -4, G + 1.25f, 1); b.P("Cobweb in a corner", -8.32f, G + 2.28f, 1.05f);

                // ---- Kitchen ----
                b.P("Table", 5.4f, G, 3.7f, 90); b.P("Chair", 6.35f, G, 3.4f, -90); b.P("Chair", 4.45f, G, 3.5f, 90).name = "Kitchen chair"; b.P("Bare bulb", 5.4f, G + h - 1, 3.7f);
                b.S("Cube", V(5.5f, G + 0.43f, 5.97f), V(1.8f, 0.86f, 0.58f), "#6A6E62", "Planks").Named("Cupboard"); b.S("Cube", V(5.5f, G + 0.885f, 5.96f), V(1.86f, 0.05f, 0.64f), "#3A2A1F", "Wood").Named("Worktop"); b.P("Stove", 4.2f, G, 5.95f, 180);  b.P("Cobweb in a corner", 8.32f, G + 2.28f, 6.24f, 180);

                // ---- Study ----
                b.P("Desk", -6.2f, G, -5.75f); b.P("Chair", -6.3f, G, -4.95f, 172); b.P("Letter", -6.2f, G + 0.775f, -5.65f, 14); b.P("Candles", -5.65f, G + 0.775f, -5.8f); b.P("Safe", -8.35f, G, -4.3f, 90); b.P("Old bookcase", -8.5f, G, -2.2f, 90); b.P("Armchair under a sheet", -4, G, -2.1f, -120);

                // ---- Bathroom: somebody left the water in ----
                b.S("Cube", V(-1.6f, 0.107f, -3.65f), V(3, 0.014f, 5.3f), "#8E948E", "Tiles").Shiny(0.6f).Named("Bathroom floor"); from = b.list.Count; b.P("Bathtub", -1.7f, G + 0.01f, -5.75f, 90); b.list.Find(x => x.shape?.surface.pattern == "Water" && b.list.IndexOf(x) >= from).shape.surface.color = C("#1C2422");
                b.P("Porcelain doll", -2.2f, G + 0.46f, -5.75f, 40); b.P("Bathroom sink", -0.42f, G, -3.3f, -90); b.S("Cube", V(-0.1f, G + 1.6f, -3.3f), V(0.02f, 0.9f, 0.66f), "#AFC4CC").Shiny(1, 1).Ghost().Named("Bathroom mirror"); b.S("Frame", V(-0.1f, G + 1.6f, -3.3f), V(0.74f, 0.98f, 0.05f), "#7A5E2E", "Metal", V(0, 90, 0)).Shiny(0.6f, 0.7f).Ghost().Named("Mirror frame");

                // ---- Nursery ----
                b.P("Crib", 1.1f, G, -5.55f); b.P("Rocking horse", 3.75f, G, -2.1f, -140); b.P("Wardrobe", 0.42f, G, -3.1f, 90); b.Stand(2.05f, -5.95f, 0.6f); b.P("Music box", 2.05f, G + 0.6f, -5.95f);
                b.Words("DON'T\nWAKE HER", V(1.22f, G + 2.5f, -6.26f), 0.36f, "#2A1210").rot = V(0, 0, 5); b.Add(Make.Light(V(2.3f, 1.5f, -5.4f), "#7FA2FF", 1.6f, 5, "", 0.15f)).name = "Night light";

                // ---- Her bedroom ----
                b.P("Bed", 7.75f, G, -5.2f); b.Stand(8.4f, -3.6f, 0.62f); b.P("Candles", 8.4f, G + 0.62f, -3.6f); b.P("Standing mirror", 5.15f, G, -3.4f, 90);

                // Everything indoors is old, dark and worn.
                foreach (var o in b.list) if (o.shape != null) foreach (var (bright, old) in new[] { (WoodCol, "#5C4330"), ("#A9784D", "#4F3827"), ("#B08050", "#4F3827"), ("#A8743F", "#4F3827"), ("#E9E9E6", "#35343A"), (White, "#A6A79C"), ("#A8221E", "#17161A"), ("#8E1C18", "#17161A"), (Wine, "#3E1A20"), (Red, "#3E1A20") }) if (o.shape.surface.color.Equals(C(bright))) { o.shape.surface.color = C(old); break; }

                // ---- Roof, with a lit window and no stairs that lead to it ----
                b.Roof(18, 13, G + h, 4.4f, "#26252C", outside, "Planks"); var top = b.Add(Make.Group("Roof and ceiling", V(0, G + h, 0))).id; b.S("Cube", V(0, 0.05f, 0), V(17.9f, 0.1f, 12.9f), "#5A564E", "Plaster", default, top).Named("Ceiling"); b.S("Cube", V(4.6f, 2.15f, 4.2f), V(2, 2.3f, 3), outside, "Planks", default, top).Named("Dormer"); b.S("Gable roof", V(4.6f, 3.75f, 4.25f), V(2.6f, 1, 3.4f), "#26252C", "Shingles", default, top); b.Win(4.6f, 2.25f, 5.7f, 1, 1.5f, 0, true, trim, top); b.S("Cube", V(-8.1f, 3.2f, 3.6f), V(0.9f, 5.6f, 0.9f), "#5A443E", "Bricks", V(0, 0, 2), top).Named("Chimney"); b.Add(Make.Light(V(4.6f, G + h + 2.3f, 6.6f), "#FFB45E", 3, 8, "", 0.2f)).name = "Light in the attic window";
                b.S("Cube", V(0, 0.05f, 7.6f), V(7, G, 2.2f), "#5A5058", "Planks").Named("Porch"); foreach (var x in At(-3.2f, -1.3f, 1.3f, 3.2f)) b.S("Pillar", V(x, 1.5f, 8.5f), V(0.22f, 2.8f, 0.22f), trim, "Wood"); foreach (var s in Both) b.S("Railing", V(2.25f * s, 0.5f, 8.5f), V(1.7f, 0.8f, 0.07f), trim, "Wood"); b.S("Cube", V(0, 3, 7.62f), V(7.4f, 0.14f, 2.7f), "#26252C", "Shingles", V(9, 0, 0)).Named("Porch roof"); b.P("Wall lamp", 1.05f, G + 1.6f, 6.52f);

                // ---- Outside ----
                b.S("Cube", V(0, 0.012f, 14.1f), V(1.7f, 0.024f, 11), "#5A564E", "Cobblestone").Named("Path"); b.S("Cube", V(0, 0.008f, 24.2f), V(60, 0.016f, 4.6f), "#3E362C", "Dirt").Shiny(0.6f).Named("Road"); b.P("Iron gate", 0, 0, 19.6f); foreach (var s in Both) for (int i = 0; i < 4; i++) { float x = (3.4f + i * 2.8f) * s; b.S("Gate bars", V(x, 0.8f, 19.6f), V(2.8f, 1.6f, 0.05f), Iron, "Metal").Named("Fence"); }
                foreach (var (x, z, yaw, k) in new[] { (-5.4f, 11.6f, 20f, 1.1f), (6.8f, 12, 140, 1.25f), (-9.4f, 16.6f, 80, 1.4f), (9.2f, 17, 200, 1.05f), (-12.8f, 3, 10, 1.3f), (13, -2, 100, 1.5f), (-3, -11.5f, 60, 1.4f) }) b.P("Twisted tree", x, 0, z, yaw).scale = V(k, k, k); foreach (var (x, z, yaw) in new[] { (4.2f, 15.6f, -28f), (5.9f, 14.6f, -36) }) b.P("Gravestone", x, 0, z, yaw).rot = V(0, yaw, yaw / 6); b.P("Fresh grave", -4.6f, 0, 15.4f, 64); b.P("Lantern", 1.75f, 0, 20.1f); b.P("Car", 3.6f, 0.01f, 23.9f, 96).name = "Broken-down car";
            });
            Places[Places.Count - 1].backdrop = new[] { ("Dark woods", Vector3.zero) };
        }
    }
}
