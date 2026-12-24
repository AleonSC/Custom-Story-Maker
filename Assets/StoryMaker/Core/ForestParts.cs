using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Woodland: trees, undergrowth, water and rock, and a forest with a camp and a cabin to start a scene from.</summary>
    public static partial class SetPieces
    {
        const string PineGreen = "#3E6B45", PineLight = "#4B7D53", Moss = "#6C8F3E", FernGreen = "#5B8F45", Birch = "#E8E4DA", TrunkCol = "#6B4C34", Earth = "#7A6242", Boulder = "#85837F";

        sealed partial class B
        {
            /// <summary>Leafy clumps, each a position, a size and a colour.</summary>
            public void Crown(params (float x, float y, float z, float size, string color)[] clumps)
            {
                int i = 0; foreach (var (x, y, z, size, color) in clumps) S("Rock", V(x, y, z), V(size, size * 0.86f, size), color, "Leaves", V(0, i++ * 67, 0)).Ghost().Named("Leaves");
            }

            /// <summary>Blades or fronds that lean out in every direction.</summary>
            public void Tuft(Vector3 at, int count, float length, float width, float lean, string light, string dark, float seed = 0)
            {
                for (int i = 0; i < count; i++)
                {
                    float yaw = i * 360f / count + seed * 47 + (i % 3) * 9, tilt = lean * (0.55f + 0.45f * ((i * 5 + 2) % 4) / 3f), len = length * (0.75f + 0.25f * ((i * 3 + 1) % 5) / 4f);
                    S("Leaf", at + MathX.Euler(0, yaw, 0) * V(0, Mathf.Cos(tilt * MathX.Deg), Mathf.Sin(tilt * MathX.Deg)) * (len / 2), V(width, len, width * 0.16f), i % 2 == 0 ? light : dark, "Plain", V(tilt, yaw, 0)).Ghost().Named("Leaf");
                }
            }

            public void Roots(float spread, float thick, string color, int count = 5, float turn = 15)
            {
                for (int i = 0; i < count; i++) { float a = (i * 360f / count + turn) * MathX.Deg; Rod("Cone", V(Mathf.Sin(a) * spread * 0.25f, thick, Mathf.Cos(a) * spread * 0.25f), V(Mathf.Sin(a) * spread, 0.01f, Mathf.Cos(a) * spread), thick * 1.3f, color, "Bark").Named("Root"); }
            }

            /// <summary>A strip of running water between two points, with stones along both banks.</summary>
            public void Brook(Vector3 from, Vector3 to, float width, int seed, bool stones = true)
            {
                var r = new System.Random(seed); float F() => (float)r.NextDouble();
                Vector3 way = (to - from).normalized, side = V(way.z, 0, -way.x); float len = (to - from).magnitude, yaw = Mathf.Atan2(way.x, way.z) / MathX.Deg;
                S("Cube", (from + to) / 2 + V(0, 0.02f, 0), V(width, 0.05f, len + 0.5f), "#3E7C8E", "Water", V(0, yaw, 0)).Shiny(0.95f).Tiling(2).Ghost().Named("Water");
                if (!stones) return;
                int n = Mathf.RoundToInt(len / 1.7f);
                foreach (var s in Both) for (int i = 0; i < n; i++) { float size = 0.5f + 0.5f * F(); S("Rock", from + way * ((i + 0.3f + 0.4f * F()) * len / n) + side * (s * (width / 2 + 0.1f * F())) + V(0, size * 0.12f, 0), V(size * 1.3f, size * 0.6f, size), i % 3 == 0 ? Moss : i % 2 == 0 ? Boulder : "#9A9893", i % 3 == 0 ? "Grass" : "Stone", V(0, 360 * F(), 0)).Named("Bank stone"); }
            }
        }

        static void AddForestParts()
        {
            Piece("Nature", "Oak tree", b =>
            {
                b.Rod("Cut cone", V(0, 0, 0), V(0, 3.4f, 0), 1.25f, TrunkCol, "Bark").Named("Trunk"); b.Roots(1.15f, 0.34f, TrunkCol, 6);
                foreach (var (x, y, z, t) in new[] { (1.7f, 4.4f, 0.4f, 0.4f), (-1.6f, 4.6f, -0.5f, 0.42f), (0.3f, 4.8f, -1.5f, 0.34f), (-0.2f, 4.5f, 1.6f, 0.34f) }) b.Rod("Cut cone", V(x * 0.06f, 2.6f, z * 0.06f), V(x, y, z), t, TrunkCol, "Bark").Named("Bough");
                b.Crown((0, 6.1f, 0, 4.2f, Leaf), (2, 5, 0.5f, 3, "#547F38"), (-2, 5.2f, -0.6f, 3.1f, "#6C9A46"), (0.4f, 5.1f, -2, 2.9f, "#547F38"), (-0.3f, 4.9f, 2, 2.9f, "#6C9A46"), (1.3f, 6.4f, -1, 2.4f, "#6C9A46"), (-1.1f, 6.7f, 0.9f, 2.4f, Leaf));
            });
            Piece("Nature", "Birch tree", b =>
            {
                b.Rod("Cut cone", V(0, 0, 0), V(0.12f, 5.6f, 0), 0.3f, Birch, "Plaster").Named("Trunk"); b.Rod("Cut cone", V(0.05f, 2.7f, 0), V(0.8f, 4.3f, 0.2f), 0.13f, Birch, "Plaster").Named("Bough"); b.Rod("Cut cone", V(0.06f, 3.1f, 0), V(-0.7f, 4.6f, -0.2f), 0.12f, Birch, "Plaster").Named("Bough");
                for (int i = 0; i < 5; i++) { float y = 0.5f + i * 0.62f, w = 0.3f * (1 - 0.72f * y / 5.6f) + 0.012f; b.S("Sliced cylinder", V(0.021f * y, y, 0), V(w, 0.05f + 0.03f * (i % 2), w), "#3A3632", "Plain", V(0, i * 130, 0)).Ghost().Named("Bark mark"); }
                b.Crown((0.1f, 5.6f, 0, 2.1f, "#8FB04E"), (0.8f, 4.7f, 0.2f, 1.6f, "#7FA244"), (-0.7f, 4.9f, -0.2f, 1.6f, "#9CBB5A"), (0.1f, 4.6f, 0.7f, 1.4f, "#7FA244"), (0, 6.6f, 0, 1.4f, "#9CBB5A"));
            });
            Piece("Nature", "Tall pine", b =>
            {
                b.Rod("Cut cone", V(0, 0, 0), V(0, 11.5f, 0), 0.62f, TrunkCol, "Bark").Named("Trunk"); b.Roots(0.7f, 0.2f, TrunkCol, 4);
                for (int i = 0; i < 5; i++) { float s = 3.9f - i * 0.66f; b.S("Cone", V(0, 4.9f + i * 1.75f, 0), V(s, 2.9f, s), i % 2 == 0 ? PineGreen : PineLight, "Leaves", V(0, i * 40, 0)).Ghost().Named("Branches"); }
            });
            Piece("Nature", "Autumn tree", b =>
            {
                b.Rod("Cut cone", V(0, 0, 0), V(0, 2.6f, 0), 0.5f, TrunkCol, "Bark").Named("Trunk"); b.Rod("Cut cone", V(0, 1.7f, 0), V(0.8f, 2.8f, 0.2f), 0.18f, TrunkCol, "Bark").Named("Bough"); b.Rod("Cut cone", V(0, 1.9f, 0), V(-0.7f, 3, -0.2f), 0.18f, TrunkCol, "Bark").Named("Bough");
                b.Crown((0, 3.7f, 0, 2.6f, "#D9822B"), (0.9f, 3.1f, 0.3f, 1.8f, "#C4552A"), (-0.9f, 3.2f, -0.3f, 1.8f, "#E0A83A"), (0, 3, 0.9f, 1.6f, "#D9822B"), (0.1f, 4.6f, -0.2f, 1.6f, "#E0A83A"));
                for (int i = 0; i < 7; i++) { float a = i * 51 * MathX.Deg, d = 0.7f + 0.22f * (i % 4); b.S("Leaf", V(Mathf.Sin(a) * d, 0.012f, Mathf.Cos(a) * d), V(0.16f, 0.22f, 0.012f), i % 2 == 0 ? "#C4552A" : "#E0A83A", "Plain", V(88, i * 73, 0)).Ghost().Named("Fallen leaf"); }
            });
            Piece("Nature", "Willow tree", b =>
            {
                b.Rod("Cut cone", V(0, 0, 0), V(0.2f, 3, 0), 0.8f, TrunkCol, "Bark").Named("Trunk"); b.Roots(0.9f, 0.24f, TrunkCol); b.Crown((0.2f, 4, 0, 3.4f, "#7C9A48"), (0.9f, 3.7f, 0.6f, 2.2f, "#8CAA54"), (-0.7f, 3.8f, -0.5f, 2.2f, "#6F8C40"));
                for (int i = 0; i < 16; i++) { float a = i * 22.5f * MathX.Deg, d = 1.05f + 0.28f * (i % 3), len = 2.3f + 0.5f * (i * 7 % 4) / 3f, top = 4.35f - 0.2f * (i % 3); b.S("Leaf", V(0.2f + Mathf.Sin(a) * d, top - len / 2, Mathf.Cos(a) * d), V(0.62f, len, 0.06f), i % 2 == 0 ? "#8CAA54" : "#7C9A48", "Leaves", V(180, i * 22.5f, 0)).Ghost().Named("Hanging branch"); }
            });
            // Few parts each, for planting by the dozen.
            Piece("Nature", "Simple pine", b => { b.S("Cylinder", V(0, 0.9f, 0), V(0.42f, 1.8f, 0.42f), TrunkCol, "Bark").Named("Trunk"); b.S("Cone", V(0, 3.7f, 0), V(3.6f, 4.8f, 3.6f), PineGreen, "Leaves").Ghost().Named("Branches"); b.S("Cone", V(0, 6.2f, 0), V(2.5f, 4.2f, 2.5f), PineLight, "Leaves").Ghost().Named("Branches"); });
            Piece("Nature", "Simple tree", b => { b.Rod("Cut cone", V(0, 0, 0), V(0, 3, 0), 0.5f, TrunkCol, "Bark").Named("Trunk"); b.Crown((0, 4.4f, 0, 3.7f, Leaf), (0.7f, 3.5f, 0.6f, 2.4f, "#6C9A46")); });
            Piece("Nature", "Sapling", b => { b.Rod("Cut cone", V(0, 0, 0), V(0.05f, 1.3f, 0), 0.07f, TrunkCol, "Bark").Named("Trunk"); b.Crown((0.05f, 1.35f, 0, 0.62f, "#7FA244"), (0.2f, 1.1f, 0.1f, 0.42f, Leaf), (-0.12f, 1.1f, -0.08f, 0.42f, "#6C9A46")); });
            Piece("Nature", "Fern", b => { b.Tuft(default, 11, 0.85f, 0.2f, 66, FernGreen, "#4A7A3A"); b.Tuft(default, 4, 0.6f, 0.15f, 26, "#6FA552", FernGreen, 1); });
            Piece("Nature", "Tall grass", b => { b.Tuft(default, 9, 0.62f, 0.05f, 30, "#7FA048", "#6A8C3C"); b.Tuft(V(0.22f, 0, 0.1f), 6, 0.5f, 0.045f, 34, "#8FAE56", "#6A8C3C", 2); });
            Piece("Nature", "Reeds", b => { b.Tuft(default, 8, 1.3f, 0.05f, 16, "#7C9444", "#667F38"); foreach (var (x, z, h) in new[] { (0.08f, 0.05f, 1.45f), (-0.12f, 0.1f, 1.25f), (0.02f, -0.14f, 1.6f), (0.2f, -0.05f, 1.15f) }) { b.S("Cylinder", V(x, h / 2, z), V(0.018f, h, 0.018f), "#667F38").Ghost().Named("Stalk"); b.S("Capsule", V(x, h, z), V(0.06f, 0.24f, 0.06f), TrunkCol, "Carpet").Ghost().Named("Head"); } });
            Piece("Nature", "Berry bush", b => { b.Crown((0, 0.32f, 0, 1.2f, "#4C7A34"), (0.5f, 0.24f, 0.2f, 0.8f, Leaf), (-0.45f, 0.32f, 0.15f, 0.8f, "#547F38")); for (int i = 0; i < 14; i++) { float a = i * 137.5f * MathX.Deg, up = 0.15f + 0.6f * (i * 5 % 14) / 14f, d = 0.6f * Mathf.Sqrt(1 - (up - 0.3f) * (up - 0.3f) * 1.5f); b.S("Sphere", V(Mathf.Sin(a) * d, 0.12f + up, Mathf.Cos(a) * d * 0.9f), V(0.08f, 0.08f, 0.08f), i % 4 == 0 ? "#7A2A5C" : "#C7283C").Shiny(0.8f).Ghost().Named("Berry"); } });
            Piece("Nature", "Mossy boulder", b => { b.S("Rock", V(0, 0.75f, 0), V(2.6f, 2, 2.2f), Boulder, "Stone").Named("Boulder"); b.S("Rock", V(0.1f, 1.28f, -0.05f), V(2, 1.1f, 1.7f), Moss, "Grass", V(0, 25, 0)).Ghost().Named("Moss"); b.S("Rock", V(1.4f, 0.28f, 0.7f), V(0.9f, 0.7f, 0.8f), "#9A9893", "Stone", V(0, 70, 0)).Named("Boulder"); b.S("Rock", V(-1.2f, 0.1f, 0.85f), V(0.8f, 0.4f, 0.6f), Moss, "Grass", V(0, 120, 0)).Ghost().Named("Moss"); });
            Piece("Nature", "Hollow log", b => { b.S("Tube", V(0, 0.45f, 0), V(0.95f, 2.8f, 0.95f), TrunkCol, "Bark", V(0, 0, 90)).Named("Log"); b.S("Rock", V(0.2f, 0.88f, 0), V(1.7f, 0.2f, 0.6f), Moss, "Grass").Ghost().Named("Moss"); b.Rod("Cut cone", V(-0.6f, 0.7f, 0.2f), V(-0.8f, 1.35f, 0.5f), 0.2f, TrunkCol, "Bark").Named("Branch"); b.Tuft(V(1.1f, 0, 0.55f), 6, 0.45f, 0.12f, 50, FernGreen, "#4A7A3A"); });
            Piece("Nature", "Log bench", b => { b.S("Half cylinder", V(0, 0.44f, 0), V(0.5f, 1.8f, 0.25f), "#8A6040", "Bark", V(90, 90, 0)).Named("Seat"); b.S("Cube", V(0, 0.445f, 0), V(1.78f, 0.02f, 0.46f), "#D2AE7C", "Wood").Named("Seat top"); foreach (var s in Both) b.S("Cylinder", V(0.6f * s, 0.15f, 0), V(0.32f, 0.3f, 0.32f), TrunkCol, "Bark").Named("Leg"); });
            Piece("Nature", "Firewood stack", b =>
            {
                for (int row = 0; row < 3; row++) for (int i = 0; i < 6 - row % 2; i++) { float x = -0.72f + i * 0.288f + row % 2 * 0.144f, y = 0.145f + row * 0.25f; b.S("Cylinder", V(x, y, 0), V(0.285f, 0.8f, 0.285f), (i + row) % 2 == 0 ? TrunkCol : "#7D5638", "Bark", V(90, 0, 0)).Named("Log"); b.S("Cylinder", V(x, y, 0), V(0.23f, 0.81f, 0.23f), "#D2AE7C", "Wood", V(90, 0, 0)).Ghost().Named("Cut end"); }
                foreach (var s in Both) b.S("Cube", V(0.9f * s, 0.5f, 0), V(0.08f, 1, 0.5f), DarkWood, "Wood").Named("Post");
            });
            Piece("Nature", "Stepping stones", b => { for (int i = 0; i < 6; i++) b.S("Rock", V(i % 2 == 0 ? 0.16f : -0.16f, 0.07f, -2 + i * 0.8f), V(0.8f, 0.24f, 0.66f), i % 2 == 0 ? Boulder : "#9A9893", "Stone", V(0, i * 70, 0)).Named("Stone"); });
            Piece("Nature", "Dirt path", b => { for (int i = 0; i < 5; i++) b.S("Cylinder", V(0.18f * Mathf.Sin(i * 1.7f), 0.008f + 0.001f * i, -2.4f + i * 1.2f), V(1.9f, 0.016f, 2.2f), Earth, "Dirt", V(0, i * 37, 0)).Ghost().Named("Path"); });
            Piece("Nature", "Stream", b => b.Brook(V(0, 0, -4), V(0, 0, 4), 2.4f, 3));
            Piece("Nature", "Cliff", b =>
            {
                var r = new System.Random(8); float F() => (float)r.NextDouble();
                for (int i = 0; i < 7; i++) { float h = 4.4f + 2.2f * F(); b.S("Rock", V(-4.8f + i * 1.6f, h * 0.36f, -0.4f + 0.7f * F()), V(3, h, 3), i % 2 == 0 ? Boulder : "#78766F", "Stone", V(0, 70 * i, 0)).Named("Rock face"); }
                for (int i = 0; i < 5; i++) { b.S("Rock", V(-4 + i * 2, 0.3f, 1.5f + 0.5f * F()), V(1.3f, 0.9f, 1.1f), "#9A9893", "Stone", V(0, 90 * F(), 0)).Named("Boulder"); if (i % 2 == 0) b.S("Rock", V(-4 + i * 2, 4.3f, -0.2f), V(2.6f, 1, 2), Moss, "Grass", V(0, 60 * i, 0)).Ghost().Named("Moss"); }
            });
            Piece("Nature", "Waterfall", b =>
            {
                foreach (var s in Both) { b.S("Rock", V(2.5f * s, 1.9f, -0.6f), V(3.6f, 5.6f, 3), Boulder, "Stone", V(0, 40 * s, 0)).Named("Rock face"); b.S("Rock", V(3.9f * s, 1.2f, -0.2f), V(2.8f, 3.6f, 2.8f), "#78766F", "Stone", V(0, 80 * s, 0)).Named("Rock face"); b.S("Rock", V(2.6f * s, 4.3f, -0.5f), V(2.4f, 0.9f, 2), Moss, "Grass").Ghost().Named("Moss"); b.S("Rock", V(1.7f * s, 0.3f, 2), V(1.2f, 0.9f, 1), "#9A9893", "Stone", V(0, 50 * s, 0)).Named("Boulder"); }
                b.S("Rock", V(0, 1.6f, -1.6f), V(4.2f, 5, 2.6f), "#6E6C66", "Stone").Named("Rock face"); b.S("Cube", V(0, 4.06f, -0.7f), V(1.7f, 0.12f, 1.8f), "#7FB8CC", "Water").Shiny(0.95f).Ghost().Named("Water"); b.S("Cube", V(0, 2.05f, 0.24f), V(1.7f, 4.1f, 0.1f), "#A9D6E6D0", "Water", V(-2, 0, 0)).Shiny(0.9f).Glow(0.25f).Ghost().Named("Falling water"); b.S("Cube", V(0.12f, 2.05f, 0.31f), V(1.1f, 4.1f, 0.06f), "#DDF1F8B0", "Water", V(-2, 0, 0)).Shiny(0.9f).Glow(0.35f).Ghost().Named("Falling water");
                b.S("Cylinder", V(0, 0.03f, 1.7f), V(4.4f, 0.06f, 3.8f), "#3E7C8E", "Water").Shiny(0.95f).Ghost().Named("Pool"); for (int i = 0; i < 8; i++) { float a = (-80 + i * 160f / 7) * MathX.Deg; b.S("Rock", V(Mathf.Sin(a) * 2.25f, 0.1f, 1.75f + Mathf.Cos(a) * 1.9f), V(0.7f, 0.45f, 0.6f), i % 2 == 0 ? "#9A9893" : Boulder, "Stone", V(0, i * 53, 0)).Named("Bank stone"); }
                var mist = Make.Effect("Smoke", V(0, 0.15f, 0.6f), 0.9f); mist.name = "Mist"; mist.effect.color = C("#FFFFFF50"); b.Add(mist); var s2 = Make.Obj(ObjKind.Sound, "Rushing water", V(0, 1, 1)); s2.sound = new SoundDef { sound = "Rain" }; b.Add(s2);
            });
            Piece("Nature", "Cave", b =>
            {
                // A way in that ends in the dark. The hollow is deep enough to stand in.
                b.S("Cube", V(0, 1.2f, -3.1f), V(3, 2.6f, 0.2f), "#0B0B0D").Named("Darkness"); b.S("Cube", V(0, 0.01f, -1), V(3, 0.04f, 4.2f), "#3E382F", "Dirt").Named("Floor");
                foreach (var s in Both) { b.S("Rock", V(2.6f * s, 1.3f, 0.4f), V(2.6f, 3.8f, 2.8f), Boulder, "Stone", V(0, 50 * s, 0)).Named("Rock"); b.S("Rock", V(2.5f * s, 1.4f, -1.9f), V(2.8f, 4, 3), "#6E6C66", "Stone", V(0, 110 * s, 0)).Named("Rock"); b.S("Rock", V(3.6f * s, 0.4f, 1.5f), V(1.5f, 1.2f, 1.3f), "#9A9893", "Stone", V(0, 80 * s, 0)).Named("Boulder"); }
                b.S("Rock", V(0, 3.4f, 0.1f), V(5.4f, 2, 2.8f), "#78766F", "Stone").Named("Rock above"); b.S("Rock", V(0.2f, 3.5f, -2), V(5.6f, 2.4f, 3.4f), Boulder, "Stone", V(0, 30, 0)).Named("Rock above"); b.S("Rock", V(0, 4.15f, -0.8f), V(5, 1.1f, 3.6f), Moss, "Grass").Ghost().Named("Moss");
                foreach (var (x, l) in new[] { (-0.7f, 0.5f), (0.1f, 0.34f), (0.8f, 0.6f) }) b.S("Cone", V(x, 2.62f - l / 2, 0.3f), V(0.22f, l, 0.22f), "#6E6C66", "Stone", V(180, 0, 0)).Ghost().Named("Stalactite"); b.Tuft(V(1.75f, 0, 1.9f), 7, 0.6f, 0.15f, 60, FernGreen, "#4A7A3A");
            });
            Piece("Nature", "Grassy hill", b => { b.S("Dome", V(0, 1, 0), V(12, 2.2f, 10), "#6E9A4C", "Grass").Tiling(3).Named("Hill"); b.S("Dome", V(4.2f, 0.5f, 1.8f), V(7, 1.2f, 6), "#739F50", "Grass").Tiling(2).Named("Hill"); b.S("Rock", V(-2.4f, 1.75f, 1.6f), V(0.9f, 0.7f, 0.8f), Boulder, "Stone").Named("Rock"); });
            Piece("Nature", "Beehive", b => { b.Rod("Cut cone", V(0, 0, 0), V(0, 2.4f, 0), 0.4f, TrunkCol, "Bark").Named("Trunk"); b.Rod("Cut cone", V(0, 2, 0), V(1.1f, 2.4f, 0), 0.2f, TrunkCol, "Bark").Named("Branch"); for (int i = 0; i < 5; i++) { float w = new[] { 0.24f, 0.4f, 0.46f, 0.4f, 0.24f }[i]; b.S("Donut", V(0.75f, 1.62f + i * 0.13f, 0), V(w, 0.2f, w), i % 2 == 0 ? "#D9A441" : "#C8923A", "Carpet").Named("Hive"); } b.S("Sphere", V(0.75f, 1.88f, 0), V(0.36f, 0.62f, 0.36f), "#D9A441", "Carpet").Named("Hive"); b.S("Cylinder", V(0.75f, 1.74f, 0.2f), V(0.09f, 0.06f, 0.09f), Char, "Plain", V(90, 0, 0)).Ghost().Named("Way in"); foreach (var (x, y, z) in new[] { (0.5f, 1.9f, 0.4f), (1.1f, 1.7f, 0.3f), (0.8f, 2.2f, 0.45f), (0.95f, 1.45f, 0.35f) }) b.S("Egg", V(x, y, z), V(0.03f, 0.05f, 0.03f), "#F2C230", "Stripes", V(90, x * 200, 0)).Ghost().Named("Bee"); });
            Piece("Nature", "Bird house", b => { b.S("Cylinder", V(0, 0.8f, 0), V(0.07f, 1.6f, 0.07f), DarkWood, "Wood").Named("Post"); b.S("Cube", V(0, 1.72f, 0), V(0.3f, 0.3f, 0.28f), "#A9653C", "Planks").Tiling(0.4f).Named("Box"); b.S("Gable roof", V(0, 1.95f, 0), V(0.46f, 0.17f, 0.4f), "#3E5C76", "Shingles").Tiling(0.3f).Named("Top"); b.S("Cylinder", V(0, 1.76f, 0.141f), V(0.09f, 0.01f, 0.09f), Char, "Plain", V(90, 0, 0)).Ghost().Named("Way in"); b.S("Cylinder", V(0, 1.66f, 0.18f), V(0.015f, 0.08f, 0.015f), WoodCol, "Wood", V(90, 0, 0)).Ghost().Named("Perch"); });
            Piece("Structures", "Stick shelter", b =>
            {
                foreach (var s in Both) b.Rod("Cylinder", V(1.3f * s, 0, 0.9f), V(1.3f * s, 1.55f, 0.9f), 0.1f, TrunkCol, "Bark").Named("Post"); b.Rod("Cylinder", V(-1.6f, 1.55f, 0.9f), V(1.6f, 1.55f, 0.9f), 0.09f, TrunkCol, "Bark").Named("Beam");
                for (int i = 0; i < 12; i++) { float x = -1.45f + i * 0.264f; b.Rod("Cylinder", V(x, 1.66f, 1), V(x + 0.05f * (i % 3 - 1), 0, -0.9f), 0.09f, i % 2 == 0 ? "#7D5638" : TrunkCol, "Bark").Named("Stick"); } for (int i = 0; i < 6; i++) b.S("Rock", V(-1.2f + i % 3 * 1.2f, 0.62f + i / 3 * 0.62f, -0.34f + i / 3 * 0.72f), V(1.5f, 0.24f, 0.9f), i % 2 == 0 ? "#547F38" : Leaf, "Leaves", V(-40, i * 5, 0)).Ghost().Named("Leaves"); b.S("Rounded cube", V(0, 0.05f, 0.2f), V(2.2f, 0.1f, 1), "#B59A5C", "Carpet").Ghost().Named("Bed of straw");
            });
            Piece("Nature", "Distant woods", b =>
            {
                // A thick ring of simple trees with room for a scene in the middle. Too far off to walk up to.
                var r = new System.Random(31); float F() => (float)r.NextDouble();
                for (int i = 0; i < 14; i++) { float a = i * 360f / 14, h = 9 + 4 * F(); b.S("Rock", V(Mathf.Sin(a * MathX.Deg) * 56, h * 0.35f, Mathf.Cos(a * MathX.Deg) * 56), V(30, h, 9), i % 2 == 0 ? "#355C3C" : "#2F5236", "Leaves", V(0, a, 0)).Tiling(4).Ghost().Named("Far woods"); }
                for (int i = 0; i < 62; i++)
                {
                    float a = (i * 137.508f) * MathX.Deg, far = 28 + 21 * Mathf.Sqrt(F()), k = 0.95f + 0.6f * F(); var at = V(Mathf.Sin(a) * far, 0, Mathf.Cos(a) * far);
                    if (i % 5 == 3) { b.S("Cylinder", at + V(0, 1.6f * k, 0), V(0.5f, 3.2f * k, 0.5f), TrunkCol, "Bark").Named("Trunk"); b.S("Rock", at + V(0, 5 * k, 0), V(5, 5, 5) * k, i % 2 == 0 ? "#547F38" : "#4C7A34", "Leaves", V(0, 360 * F(), 0)).Ghost().Named("Leaves"); }
                    else { b.S("Cone", at + V(0, 3.4f * k, 0), V(4.6f, 6.8f, 4.6f) * k, i % 2 == 0 ? "#355C3C" : PineGreen, "Leaves").Ghost().Named("Branches"); b.S("Cone", at + V(0, 7.2f * k, 0), V(3.1f, 5.4f, 3.1f) * k, i % 2 == 0 ? PineGreen : PineLight, "Leaves").Ghost().Named("Branches"); }
                }
            });
        }

        static void AddForest()
        {
            Place("Forest", V(0.4f, 0, 15.5f), 180, e => { e.time = 9.6f; e.sunYaw = -48; e.fog = 0.14f; e.fogColor = C("#C3D0BE"); e.clouds = 0.35f; e.groundColor = C("#5F7F3E"); e.ambience = "Birds"; }, b =>
            {
                // A path from the edge of the woods, past a camp and over a stream to a cabin.
                Vector2[] path = { new Vector2(1.6f, 26), new Vector2(1.2f, 22), new Vector2(0.4f, 18.4f), new Vector2(0.2f, 15), new Vector2(0.9f, 11.8f), new Vector2(1.8f, 8.6f), new Vector2(2, 5.4f), new Vector2(1.2f, 2.2f), new Vector2(0.2f, -0.6f), new Vector2(0, -11.6f), new Vector2(0.6f, -14) };
                for (int i = 0; i < path.Length; i++) b.S("Cylinder", V(path[i].x, 0.006f + 0.0015f * i, path[i].y), V(2.3f + 0.4f * (i % 3), 0.012f, 4.6f), i % 2 == 0 ? Earth : "#816A49", "Dirt", V(0, i == 0 ? 6 : Mathf.Atan2(path[i].x - path[i - 1].x, path[i].y - path[i - 1].y) / MathX.Deg, 0)).Ghost().Named("Path");
                b.S("Cylinder", V(-4.6f, 0.005f, 4.6f), V(8.4f, 0.01f, 7.6f), "#816A49", "Dirt").Ghost().Named("Trodden ground");
                b.Brook(V(-24, 0, -3.4f), V(-9, 0, -6.6f), 2.5f, 5); b.Brook(V(-9, 0.003f, -6.6f), V(8, 0.003f, -6), 2.5f, 6, false); b.Brook(V(8, 0, -6), V(24, 0, -8.8f), 2.5f, 7);
                foreach (var (x, z, s, a) in new[] { (-7.4f, -5.2f, 0.9f, 20f), (-5, -7.7f, 1.1f, 80f), (-2.7f, -5.1f, 0.8f, 140f), (-3.4f, -7.5f, 0.7f, 10f), (2.6f, -4.8f, 1, 200f), (3, -7.5f, 0.8f, 60f), (5.2f, -7.4f, 1.1f, 110f), (6.2f, -4.8f, 0.9f, 170f) }) b.S("Rock", V(x, s * 0.14f, z), V(s * 1.3f, s * 0.62f, s), a > 100 ? Boulder : "#9A9893", "Stone", V(0, a, 0)).Named("Bank stone");
                b.P("Bridge", 0, 0, -6.2f);

                // Camp
                b.P("Campfire", -4.4f, 0, 4.4f); b.P("Tent", -7.6f, 0, 6.6f, 125); b.P("Log bench", -4.2f, 0, 2.4f); b.P("Log bench", -2.3f, 0, 4.8f, 90); for (int i = 0; i < 6; i++) b.S("Cylinder", V(-7.3f + (i < 3 ? i : i < 5 ? i - 2.5f : 1) * 0.29f, 0.14f + (i < 3 ? 0 : i < 5 ? 0.25f : 0.5f), 1.9f), V(0.28f, 0.8f, 0.28f), i % 2 == 0 ? TrunkCol : "#7D5638", "Bark", V(90, 0, 0)).Named("Firewood"); b.P("Lantern", -5.9f, 0, 6.6f);
                // Cabin, and a tower to see it all from
                b.P("Log cabin", 1.2f, 0, -18.4f); b.P("Lookout tower", -13, 0, -15.6f, 25); b.P("Fallen log", 7.6f, 0, 10.6f, 35); var sign = b.P("Signpost", 2.9f, 0, 13, 0); foreach (var o in b.list) if (o.parent == sign.id && o.text != null) o.text.text = "Cabin";
                b.P("Mossy boulder", 9.4f, 0, 2.4f, 40);

                // Trees and undergrowth fill what is left, clear of everything above.
                var r = new System.Random(77); float F() => (float)r.NextDouble();
                var taken = new List<Vector3> { V(-4.8f, 4.6f, 4.9f), V(-7.6f, 6.6f, 2.6f), V(1.2f, -17.8f, 5.6f), V(-13, -15.6f, 3.6f), V(9.4f, 2.4f, 2.2f), V(7.6f, 10.6f, 1.9f), V(2.9f, 13, 1.1f), V(3.2f, 23.4f, 2.6f) };   // x, z, radius
                foreach (var p in path) taken.Add(V(p.x, p.y, 2.1f)); foreach (var z in At(-3, -6, -9)) taken.Add(V(0, z, 2.2f));
                bool Free(float x, float z, float size)
                {
                    float brook = x < -9 ? Mathf.Lerp(-3.4f, -6.6f, (x + 24) / 15) : x < 8 ? Mathf.Lerp(-6.6f, -6, (x + 9) / 17) : Mathf.Lerp(-6, -8.8f, (x - 8) / 16);
                    if (Mathf.Abs(z - brook) < 1.7f + size) return false;
                    foreach (var t in taken) if ((x - t.x) * (x - t.x) + (z - t.y) * (z - t.y) < (t.z + size) * (t.z + size)) return false;
                    taken.Add(V(x, z, size)); return true;
                }
                void Scatter(int count, float size, params string[] pieces)
                {
                    for (int tries = 0, done = 0; done < count && tries < 900; tries++) { float a = F() * Mathf.PI * 2, d = 26 * Mathf.Sqrt(F()), x = Mathf.Sin(a) * d, z = Mathf.Cos(a) * d; if (!Free(x, z, size)) continue; float k = 0.85f + 0.4f * F(); b.P(pieces[done++ % pieces.Length], x, 0, z, F() * 360).scale = V(k, k, k); }
                }
                Scatter(2, 2.6f, "Oak tree"); Scatter(37, 1.5f, "Simple pine", "Simple pine", "Simple tree", "Simple pine"); Scatter(5, 0.5f, "Bush");
            });
            Places[Places.Count - 1].backdrop = new[] { ("Distant woods", Vector3.zero) };
        }
    }
}
