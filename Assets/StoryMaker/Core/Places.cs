using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>How a new scene starts out when it is made from a ready-made place.</summary>
    public sealed class PlaceInfo
    {
        public string piece;
        public Vector3 start; public float yaw;
        public Action<EnvironmentDef> mood;
        public (string piece, Vector3 at)[] backdrop;     // far-off scenery that comes with the new scene
    }

    /// <summary>Whole furnished settings to drop into a scene or to start one from.</summary>
    public static partial class SetPieces
    {
        public const string PlaceCategory = "Places";
        public static readonly List<PlaceInfo> Places = new List<PlaceInfo>();

        sealed partial class B
        {
            const float Ground = 0.1f;

            /// <summary>A floor with walls at the back and sides. The front is left for <see cref="Front"/> or a wall of its own.</summary>
            public void Room(float w, float d, float h, string wall, string pattern, string floor, string floorPattern, string back = "Wall", string left = "Wall", string right = "Wall")
            {
                S("Floor", V(0, Ground / 2, 0), V(w, Ground, d), floor, floorPattern).Named("Floor");
                foreach (var (shape, x, z, len) in new[] { (back, 0f, 0.1f - d / 2, w), (left, 0.11f - w / 2, 0f, d - 0.22f), (right, w / 2 - 0.11f, 0f, d - 0.22f) })
                {
                    var turn = V(0, x == 0 ? 0 : 90, 0);
                    S(shape, V(x, Ground + h / 2, z), V(len, h, 0.2f), wall, pattern, turn);
                    Pane(shape, V(x, Ground + h / 2, z), len, h, turn);
                }
            }

            /// <summary>Glass for the holes of a wall with windows. One sheet does for two windows, as the wall hides the rest of it.</summary>
            public void Pane(string wall, Vector3 pos, float len, float h, Vector3 turn = default)
            {
                if (wall == "Wall with window" || wall == "Wall with two windows") S("Cube", pos + V(0, 0.05f * h, 0), V(len * (wall == "Wall with window" ? 0.42f : 0.74f), 0.42f * h, 0.03f), Glass, "Plain", turn).Shiny(0.95f).Named("Window");
            }

            /// <summary>A store shelf with its own mix of colours.</summary>
            public void Shelf(float x, float z, float yaw, int seed)
            {
                int from = list.Count; var r = new System.Random(seed * 17 + 3);
                P("Store shelf", x, Ground, z, yaw);
                for (int i = from; i < list.Count; i++) if (list[i].name.StartsWith("Row of")) list[i].shape.surface.color = C(Goods[r.Next(Goods.Length)]);
            }

            /// <summary>A shop window along the front with an open doorway. Its two sliding doors are groups, so a story can shut them.</summary>
            public void Front(float w, float z, float h, float doorX, float doorW, string wall, string pattern, string frame, float sill = 0.5f, float top = 2.5f)
            {
                S("Cube", V(0, Ground + (top + h) / 2, z), V(w, h - top, 0.2f), wall, pattern);
                foreach (var (from, to) in new[] { (-w / 2, doorX - doorW / 2), (doorX + doorW / 2, w / 2) })
                {
                    float len = to - from, x = (from + to) / 2;
                    if (len < 0.1f) continue;
                    S("Cube", V(x, Ground + sill / 2, z), V(len, sill, 0.2f), wall, pattern); S("Cube", V(x, Ground + (sill + top) / 2, z), V(len, top - sill, 0.04f), Glass).Shiny(0.95f).Named("Window");
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.4f));
                    for (int i = 0; i <= n; i++) S("Cube", V(Mathf.Clamp(from + len * i / n, from + 0.06f, to - 0.06f), Ground + top / 2, z), V(0.12f, top + 0.02f, 0.23f), frame);
                }
                foreach (var s in Both)
                {
                    var g = Add(Make.Group(s < 0 ? "Left door" : "Right door", V(doorX + s * doorW * 0.7f, Ground + top / 2, z - 0.16f)));
                    S("Cube", V(0, 0, 0), V(doorW / 2, top - 0.06f, 0.03f), Glass, "Plain", default, g.id).Shiny(0.95f); S("Frame", V(0, 0, 0), V(doorW / 2, top - 0.04f, 0.05f), frame, "Plain", default, g.id);
                }
            }

            /// <summary>A flat roof in a group named Roof, which the editor can hide to show the inside.</summary>
            public string FlatRoof(float w, float d, float y, string color, string pattern = "Concrete")
            {
                var g = Add(Make.Group("Roof", V(0, y, 0)));
                S("Cube", V(0, 0.12f, 0), V(w + 0.2f, 0.24f, d + 0.2f), color, pattern, default, g.id);
                foreach (var s in Both) { S("Cube", V(0, 0.32f, (d / 2) * s), V(w + 0.2f, 0.2f, 0.2f), color, pattern, default, g.id); S("Cube", V((w / 2) * s, 0.32f, 0), V(0.2f, 0.2f, d - 0.2f), color, pattern, default, g.id); }
                return g.id;
            }

            /// <summary>Ceiling panels, with the light itself kept outside the roof so it stays when the roof is hidden.</summary>
            public void Lamps(string roof, float y, float[] xs, float[] zs, float power = 5, float range = 9, string color = "#F2F6FF")
            {
                foreach (var x in xs) foreach (var z in zs) { S("Cube", V(x, -0.03f, z), V(1.5f, 0.06f, 0.34f), color, "Plain", default, roof).Glow(1.8f).Ghost(); Add(Make.Light(V(x, y - 0.45f, z), color, power, range)); }
            }

            /// <summary>An inside wall from one corner to another.</summary>
            public SceneObject Divide(string shape, float x0, float z0, float x1, float z1, float h, string color, string pattern = "Plaster", float thick = 0.14f) =>
                S(shape, V((x0 + x1) / 2, Ground + h / 2, (z0 + z1) / 2), V(Mathf.Abs(x1 - x0) + Mathf.Abs(z1 - z0), h, thick), color, pattern, V(0, Mathf.Abs(z1 - z0) > Mathf.Abs(x1 - x0) ? 90 : 0, 0));

            public void Marking(float x, float z, float w, float d, float y = 0.065f, string color = "#F2F0E6") => S("Cube", V(x, y, z), V(w, 0.012f, d), color).Ghost();
        }

        static void Place(string name, Vector3 start, float yaw, Action<EnvironmentDef> mood, Action<B> build) { Piece(PlaceCategory, name, build); Places.Add(new PlaceInfo { piece = name, start = start, yaw = yaw, mood = mood }); }

        static float[] At(params float[] v) => v;
        static Color C(string hex) => Hex.Parse(hex);
        static void Town(EnvironmentDef e) { e.groundPattern = "Concrete"; e.groundColor = C("#9A978F"); e.ambience = "City"; }
        static void Inside(EnvironmentDef e) { Town(e); e.ambience = "Room hum"; }

        static void AddPlaces()
        {
            Place("Subway station", V(2.2f, 1, 4.4f), 205, e => { Inside(e); e.time = 21; }, b =>
            {
                const string tile = "#D9D6C9"; const float w = 22, h = 5.3f;
                // The platform is a metre up, level with the floor of the train.
                b.S("Cube", V(0, 0.5f, 2), V(w - 0.02f, 1, 8.8f), "#8E8A84", "Tiles").Named("Platform"); b.S("Cube", V(0, 0.03f, -4.45f), V(w, 0.06f, 4.1f), "#4A4744", "Dirt"); b.S("Cube", V(0, 1.01f, -2.1f), V(w, 0.03f, 0.4f), "#F2B93B", "Dots").Named("Safety line");
                b.S("Wall", V(0, h / 2, -6.4f), V(w, h, 0.2f), tile, "Tiles"); foreach (var s in Both) { b.S("Wall", V(10.89f * s, h / 2, 0), V(12.78f, h, 0.2f), tile, "Tiles", V(0, 90, 0)); b.S("Cube", V(10.76f * s, 2, -4.4f), V(0.08f, 4, 3.6f), "#0C0D0F").Named("Tunnel"); b.S("Frame", V(10.76f * s, 2.05f, -4.4f), V(4.2f, 4.5f, 0.14f), "#5B5650", "Concrete", V(0, 90, 0)); }
                b.S("Wall", V(-6.25f, h / 2, 6.4f), V(9.5f, h, 0.2f), tile, "Tiles"); b.S("Wall", V(6.25f, h / 2, 6.4f), V(9.5f, h, 0.2f), tile, "Tiles"); b.S("Cube", V(0, 4.4f, 6.4f), V(3, 1.8f, 0.19f), tile, "Tiles"); foreach (var s in Both) b.S("Cube", V(1.52f * s, h / 2, 6.4f), V(0.24f, h, 0.3f), "#3E7F6B", "Tiles"); b.S("Stairs", V(0, 0.5f, 7.39f), V(3, 1, 2), "#8E8A84", "Concrete", V(0, 180, 0)); foreach (var s in Both) b.S("Railing", V(1.55f * s, 1.05f, 7.5f), V(2, 1, 0.06f), Iron, "Plain", V(0, 90, 0));
                b.S("Cube", V(0, 3.9f, 6.55f), V(3.6f, 0.6f, 0.12f), "#2F6B4F").Glow(0.3f); b.Words("SUBWAY", V(0, 3.9f, 6.63f), 0.42f, "#FFFFFF");
                for (int i = 0; i < 3; i++) b.S("Ladder", V(-7.3f + i * 7.3f, 0.1f, -3.75f), V(1.9f, 7.3f, 0.06f), "#5F4029", "Wood", V(90, 90, 0)).Named("Sleepers"); foreach (var s in Both) b.S("Cube", V(0, 0.17f, -3.75f + 0.72f * s), V(w - 0.5f, 0.1f, 0.08f), Steel, "Metal").Shiny(0.7f, 0.8f).Named("Rail");
                b.P("Subway train", -1.5f, 0, -3.78f);
                b.S("Cube", V(0, 4.5f, -6.28f), V(w - 0.4f, 0.8f, 0.04f), "#2F5F8C"); foreach (var x in At(-6, 6)) b.Words("CENTRAL", V(x, 4.5f, -6.25f), 0.5f, "#FFFFFF");
                foreach (var x in At(-8, -2.8f, 2.8f, 8)) { b.S("Cube", V(x, 1 + 2.15f, 0.9f), V(0.5f, 4.3f, 0.5f), "#3E7F6B", "Tiles"); b.S("Cube", V(x, 1.12f, 0.9f), V(0.6f, 0.24f, 0.6f), "#4A4744"); }
                // Ticket hall on this side of the barrier, platform on the other.
                for (int i = 0; i < 5; i++) b.P("Turnstile", -2.2f + i * 1.1f, 1, 2.6f); foreach (var s in Both) for (int i = 0; i < 3; i++) b.S("Railing", V((3.65f + i * 2.8f) * s, 1.55f, 2.6f), V(2.8f, 1.1f, 0.08f), Steel).Shiny(0.6f, 0.6f);
                b.P("Ticket machine", 4, 1, 6, 180); b.P("Ticket machine", 5.2f, 1, 6, 180); b.P("Notice board", 7.6f, 1, 5.9f, 180); b.P("Waiting seats", -5.2f, 1, 5.8f, 180); b.P("Potted plant", -3.4f, 1, 5.8f); b.P("Vending machine", -8.4f, 1, 5.8f, 180);
                b.P("Park bench", -5.4f, 1, 1.5f, 180); b.P("Park bench", 5.4f, 1, 1.5f, 180); b.P("Trash can", 7, 1, 1.5f); b.P("Trash can", -7, 1, 1.5f); b.P("Vending machine", 10.2f, 1, 0, -90);
                var roof = b.FlatRoof(w, 13, h, "#4A4744"); foreach (var x in At(-5.4f, 5.4f)) { b.S("Cube", V(x, -0.9f, 0.2f), V(2.4f, 0.5f, 0.1f), Black, "Plain", default, roof); foreach (var s in Both) b.S("Cube", V(x + s, -0.33f, 0.2f), V(0.04f, 0.66f, 0.04f), Iron, "Plain", default, roof); foreach (var s in Both) { var t = b.Words(s > 0 ? "PLATFORM 1" : "EXIT", V(x, -0.9f, 0.2f + 0.06f * s), 0.26f, "#F2B93B", roof); t.rot = V(0, s > 0 ? 0 : 180, 0); } }
                b.Clock(0, 4.6f, 6.28f, 180); b.Lamps(roof, h, At(-7.5f, 0, 7.5f), At(-0.6f, 4.4f), 6, 11, "#F2F6E8");
            });

            Place("Bus stop with road", V(5.6f, 0.16f, -2.4f), 180, e => { e.ambience = "City"; e.time = 16; }, b =>
            {
                b.S("Cube", V(0, 0.03f, 2.8f), V(24, 0.06f, 7), Road, "Concrete").Named("Road"); b.S("Cube", V(0, 0.08f, -2.4f), V(24, 0.16f, 3.4f), "#B4B0A6", "Tiles").Named("Sidewalk"); b.S("Cube", V(0, 0.09f, -0.62f), V(24, 0.18f, 0.18f), "#8E8A84", "Concrete").Named("Kerb"); b.S("Cube", V(0, 0.06f, -5.4f), V(24, 0.12f, 2.6f), "#6E9A4C", "Grass");
                for (int i = 0; i < 6; i++) b.Marking(-10 + i * 4, 2.8f, 2, 0.14f); b.Marking(0, 6.1f, 24, 0.12f); b.Marking(3.2f, -0.15f, 6, 0.12f, 0.065f, "#F2B93B");
                b.P("Bus stop", 3, 0.16f, -2.6f); b.P("Bus", -5.6f, 0.06f, 0.95f, 90); b.P("Street lamp", -1.2f, 0.16f, -1.2f); b.P("Street lamp", 10.4f, 0.16f, -1.2f); b.P("Trash can", 1, 0.16f, -3); b.P("Park bench", 7.2f, 0.16f, -3.4f); b.P("Notice board", -2.8f, 0.16f, -3.6f); b.P("Mailbox", 9.4f, 0.16f, -3.4f); b.P("Fire hydrant", -9.6f, 0.16f, -1.4f);
                foreach (var x in At(-9.5f, -5, 0.5f, 6, 10.6f)) b.P("Bush", x, 0.1f, -5.2f, x * 40); b.P("Tree", -7.4f, 0.1f, -5.4f); b.P("Tree", 8.4f, 0.1f, -5.6f, 90);
            });

            Place("Gas station", V(0, 0.06f, 7.5f), 180, e => { e.ambience = "City"; e.time = 18.4f; e.groundPattern = "Dirt"; e.groundColor = C("#A08C6A"); }, b =>
            {
                b.S("Cube", V(0, 0.03f, 1), V(20, 0.06f, 17), "#6B6E72", "Concrete").Named("Forecourt"); b.at = V(-1.5f, 0.06f, -4.8f);
                b.Room(9, 5, 3, White, "Plaster", "#C9C4B6", "Tiles"); b.Front(9, 2.4f, 3, 1.6f, 1.8f, White, "Plaster", Red); b.S("Cube", V(0, 3.35f, 2.5f), V(9.2f, 0.6f, 0.2f), Red).Glow(0.2f); b.Words("FOOD MART", V(0, 3.35f, 2.62f), 0.42f, "#FFFFFF");
                b.P("Drinks fridge", -3.7f, 0.1f, -1.95f); b.P("Drinks fridge", -2.5f, 0.1f, -1.95f); b.P("Freezer", -0.6f, 0.1f, -1.85f); b.Shelf(-1.9f, 0.3f, 0, 1); b.S("Cube", V(3.1f, 0.6f, -0.4f), V(0.6f, 1, 2.4f), Red); b.S("Cube", V(3.1f, 1.12f, -0.4f), V(0.72f, 0.05f, 2.5f), "#4A4744", "Marble"); b.P("Cash register", 3.1f, 1.14f, 0.2f, 90); b.P("Coffee machine", 3.1f, 1.14f, -1.1f, -90); b.S("Row of boxes", V(4.15f, 1.6f, -0.4f), V(2, 0.4f, 0.2f), "#E9E2D2", "Plain", V(0, 90, 0)); b.S("Row of boxes", V(4.15f, 2.1f, -0.4f), V(2, 0.4f, 0.2f), Blue, "Plain", V(0, 90, 0));
                var roof = b.FlatRoof(9, 5, 3.1f, "#D5D9DC"); b.Lamps(roof, 3.1f, At(-2, 2), At(0), 5, 8); b.at = default;
                b.S("Cube", V(0, 0.09f, -1.55f), V(12.5f, 0.12f, 1.3f), Grey, "Concrete"); b.P("Freezer", -5.1f, 0.15f, -1.65f); b.P("Trash can", 1.8f, 0.15f, -1.5f); b.P("Cash machine", 3.4f, 0.15f, -1.9f);
                foreach (var x in At(-3, 3)) { b.S("Rounded cube", V(x, 0.12f, 3.6f), V(1.3f, 0.24f, 4.8f), Grey, "Concrete"); foreach (var z in At(2.4f, 4.8f)) b.P("Gas pump", x, 0.22f, z, 90); b.S("Cylinder", V(x, 2.35f, 3.6f), V(0.32f, 4.6f, 0.32f), White).Shiny(0.5f); }
                b.S("Cube", V(0, 4.85f, 3.6f), V(11.5f, 0.5f, 6.4f), White, "Metal").Named("Roof over the pumps"); b.S("Cube", V(0, 4.85f, 3.6f), V(11.6f, 0.22f, 6.5f), Red).Glow(0.3f).Named("Roof stripe"); b.Words("GAS", V(0, 4.85f, 6.9f), 0.42f, "#FFFFFF").Named("Roof sign"); foreach (var x in At(-3, 3)) { b.S("Cube", V(x, 4.58f, 3.6f), V(1.6f, 0.06f, 2.6f), White).Glow(1.8f).Ghost().Named("Roof light"); b.Add(Make.Light(V(x, 4.2f, 3.6f), "#F2F6FF", 7, 10)); }
                foreach (var s in Both) b.S("Cylinder", V(8.6f + 0.7f * s, 2, 7.6f), V(0.16f, 4, 0.16f), Steel).Shiny(0.6f, 0.6f); b.S("Rounded cube", V(8.6f, 4.8f, 7.6f), V(2.2f, 1.1f, 0.3f), Red).Glow(0.4f); b.Words("GAS", V(8.6f, 4.8f, 7.77f), 0.7f, "#FFFFFF"); b.S("Cube", V(8.6f, 3.3f, 7.6f), V(1.9f, 1.7f, 0.2f), Black); b.Words("REG  3.49\nPLUS 3.89\nDSL  4.09", V(8.6f, 3.3f, 7.72f), 0.3f, "#F2B93B");
                b.P("Car", -5, 0.06f, 3.4f); b.P("Traffic cone", 6.6f, 0.06f, 0.4f); b.P("Traffic cone", 7.4f, 0.06f, 0.2f); foreach (var s in Both) b.P("Bush", 9.2f * s, 0, -6.6f, 40 * s);
            });

            Place("Convenience store", V(-2.2f, 0.1f, 2.6f), 180, Inside, b =>
            {
                b.Room(10, 8, 3, "#E9E6DC", "Plaster", "#D5D2C8", "Tiles"); b.Front(10, 3.9f, 3, -2.2f, 1.8f, "#E9E6DC", "Plaster", Iron); b.S("Cube", V(0, 0.05f, 4.8f), V(10.4f, 0.1f, 1.6f), Grey, "Concrete").Named("Step");
                b.S("Cube", V(0, 3.4f, 4.02f), V(10.3f, 0.8f, 0.24f), White).Glow(0.4f); b.S("Cube", V(0, 3.62f, 4.03f), V(10.32f, 0.14f, 0.26f), "#E8702A").Glow(0.5f); b.S("Cube", V(0, 3.14f, 4.03f), V(10.32f, 0.14f, 0.26f), Green).Glow(0.5f); b.Words("CORNER MART", V(-1, 3.38f, 4.17f), 0.4f, "#C93A34"); b.Words("24h", V(4, 3.38f, 4.17f), 0.38f, "#3E7F5A");
                for (int i = 0; i < 5; i++) b.P("Drinks fridge", -4.15f + i * 1.21f, 0.1f, -3.42f); for (int i = 0; i < 4; i++) b.Shelf(i % 2 == 0 ? -2.75f : -0.3f, i < 2 ? -1.4f : 0.75f, 0, i);
                b.S("Cube", V(3, 0.6f, 0.9f), V(0.7f, 1, 3.6f), "#E8702A"); b.S("Cube", V(3, 1.12f, 0.9f), V(0.82f, 0.05f, 3.7f), "#4A4744", "Marble").Shiny(0.7f); b.P("Cash register", 3, 1.14f, 1.4f, 90); b.P("Cash register", 3, 1.14f, 0.2f, 90); b.S("Row of boxes", V(2.86f, 1.23f, 2.25f), V(0.6f, 0.16f, 0.3f), "#F2B93B", "Plain", V(0, -90, 0)).Ghost();
                for (int i = 0; i < 3; i++) { b.S("Cube", V(4.6f, 1.2f + i * 0.45f, 0.9f), V(0.36f, 0.03f, 3.4f), Steel, "Metal"); foreach (var s in Both) b.S(i == 1 ? "Row of bottles" : "Row of boxes", V(4.6f, 1.37f + i * 0.45f, 0.9f + 0.82f * s), V(1.6f, 0.3f, 0.2f), Goods[(i * 2 + (s > 0 ? 1 : 0)) % 8], "Plain", V(0, 90, 0)).Ghost(); }
                b.S("Cube", V(4.35f, 0.5f, -2.6f), V(1, 0.8f, 1.8f), "#8A6A4A", "Wood"); b.S("Cube", V(4.35f, 0.92f, -2.6f), V(1.06f, 0.05f, 1.86f), "#4A4744", "Marble").Shiny(0.7f); b.P("Coffee machine", 4.4f, 0.94f, -3, -90); b.P("Coffee machine", 4.4f, 0.94f, -2.3f, -90);
                b.P("Cash machine", 1.4f, 0.1f, 3.35f, 180); b.P("Freezer", 3.6f, 0.1f, 5, 0); b.P("Trash can", 0.6f, 0.1f, 4.9f); b.P("Vending machine", -4.4f, 0.1f, 4.6f);
                var roof = b.FlatRoof(10, 8, 3.1f, "#8E8A84"); b.Lamps(roof, 3.1f, At(-2.8f, 2.4f), At(-2.3f, 1.6f));
            });

            Place("Supermarket", V(-5.6f, 0.1f, 5.4f), 180, Inside, b =>
            {
                const float w = 20, d = 16;
                b.Room(w, d, 4.2f, "#E4E0D4", "Plaster", "#DAD8D0", "Tiles"); b.Front(w, d / 2 - 0.1f, 4.2f, -5.6f, 2.4f, "#E4E0D4", "Plaster", "#2F6B4F", 0.6f, 2.8f); b.S("Cube", V(0, 0.05f, 9), V(20.4f, 0.1f, 2), Grey, "Concrete").Named("Step"); b.S("Cube", V(0, 4.3f, 8.05f), V(12, 1.3f, 0.3f), Green).Glow(0.25f); b.Words("FRESH MARKET", V(0, 4.3f, 8.22f), 0.8f, "#FFFFFF");
                string[] aisle = { "1  SNACKS", "2  CEREAL", "3  DRINKS" };
                for (int i = 0; i < 3; i++) { float x = -1.6f + i * 3; foreach (var s in Both) b.Shelf(x, -2.375f + 1.225f * s, 90, i * 2 + s); b.S("Cube", V(x + 1.5f, 3.1f, -0.2f), V(1.7f, 0.46f, 0.06f), Red).Named("Aisle sign"); b.Words(aisle[i], V(x + 1.5f, 3.1f, -0.16f), 0.22f, "#FFFFFF"); foreach (var s in Both) b.S("Cube", V(x + 1.5f + 0.7f * s, 3.82f, -0.2f), V(0.02f, 1, 0.02f), Iron).Ghost(); }
                b.P("Fruit stand", -7, 0.1f, -2.02f, 180); b.P("Fruit stand", -7, 0.1f, -0.94f); b.Words("FRUIT & VEGETABLES", V(-9.76f, 3.2f, -2), 0.5f, "#3E7F5A").rot = V(0, 90, 0);
                for (int i = 0; i < 4; i++) b.P("Drinks fridge", -1.8f + i * 1.21f, 0.1f, -7.42f); b.Words("MILK & DRINKS", V(0, 3.2f, -7.76f), 0.5f, "#3F6FB0"); foreach (var z in At(-5, -2.6f, -0.2f)) b.P("Freezer", 8.6f, 0.1f, z, -90); b.Words("FROZEN", V(9.76f, 3.2f, -2.6f), 0.5f, "#5BA9E0").rot = V(0, -90, 0);
                b.S("Cube", V(-6.4f, 0.65f, -6.4f), V(4.6f, 1.1f, 0.8f), WoodCol, "Planks"); b.S("Cube", V(-6.4f, 1.22f, -6.4f), V(4.7f, 0.05f, 0.9f), "#4A4744", "Marble").Shiny(0.7f); b.S("Pile of balls", V(-7.6f, 1.36f, -6.4f), V(1.2f, 0.26f, 0.6f), "#C98A3C").Ghost(); b.S("Pile of balls", V(-5.6f, 1.36f, -6.4f), V(1.2f, 0.26f, 0.6f), "#E3B56A").Ghost(); b.Words("BAKERY", V(-6.4f, 3.2f, -7.76f), 0.5f, "#8A5A3A"); b.S("Row of boxes", V(-6.4f, 1.9f, -7.7f), V(4, 0.5f, 0.2f), "#C98A3C"); b.S("Cube", V(-6.4f, 1.62f, -7.65f), V(4.2f, 0.05f, 0.3f), WoodCol, "Wood");
                for (int i = 0; i < 3; i++) b.P("Checkout", 0.6f + i * 2.3f, 0.1f, 3.6f); for (int i = 0; i < 2; i++) b.P("Shopping cart", -9.2f, 0.1f, 6.6f - i * 0.75f, 180); b.P("Shopping cart", 2.9f, 0.1f, 1.2f, 160); b.P("Cash machine", 7.6f, 0.1f, 7.2f, 180); b.P("Vending machine", 9, 0.1f, 7.2f, 180); b.P("Trash can", -3.4f, 0.1f, 8.8f);
                var roof = b.FlatRoof(w, d, 4.3f, "#8E8A84"); b.Lamps(roof, 4.3f, At(-6.4f, 0, 6.4f), At(-5, 0.4f, 5.2f), 7, 11);
            });

            Place("Hotel", V(1.3f, 0.1f, 3), 200, e => { Inside(e); e.time = 19.5f; }, b =>
            {
                const float w = 18, d = 13, h = 3.2f; const string wall = "#E3D3B4", brick = "#B98A5E";
                b.Room(w, d, h, wall, "Plaster", "#C9BCA6", "Marble"); b.Front(w, 6.4f, h, 0, 2.2f, brick, "Bricks", "#5F4029", 0.6f, 2.6f);
                b.S("Cube", V(0, 0.05f, 7.6f), V(6, 0.1f, 2.2f), Grey, "Concrete").Named("Step"); b.S("Cube", V(0, 0.105f, 6.2f), V(2, 0.03f, 5), Wine, "Carpet").Named("Red carpet"); b.S("Cube", V(0, 3.05f, 7.5f), V(4.4f, 0.24f, 2.2f), Wine); b.S("Cube", V(0, 3.05f, 8.62f), V(4.44f, 0.12f, 0.06f), Gold).Shiny(0.8f, 0.8f); b.Words("HOTEL", V(0, 3.45f, 8.4f), 0.6f, "#F2C94C"); foreach (var s in Both) { b.S("Cylinder", V(2 * s, 1.5f, 8.4f), V(0.12f, 3, 0.12f), Gold).Shiny(0.8f, 0.8f); b.P("Potted plant", 2.9f * s, 0.1f, 7.2f); }
                // Lobby in front, a corridor behind it, and two guest rooms at the back.
                b.Divide("Wall", -8.8f, 0.4f, -1.6f, 0.4f, h, wall); b.Divide("Wall", 1.6f, 0.4f, 8.8f, 0.4f, h, wall); b.S("Cube", V(0, 2.95f, 0.4f), V(3.2f, 0.7f, 0.138f), wall, "Plaster"); foreach (var s in Both) b.S("Cube", V(1.62f * s, 1.4f, 0.4f), V(0.16f, 2.6f, 0.24f), DarkWood, "Wood");
                b.P("Reception desk", -5, 0.1f, 1.9f); b.S("Cube", V(-5, 1.8f, 0.55f), V(2.6f, 1, 0.12f), DarkWood, "Wood"); for (int i = 0; i < 10; i++) b.S("Cube", V(-6 + i % 5 * 0.5f, i < 5 ? 2 : 1.6f, 0.62f), V(0.4f, 0.3f, 0.03f), "#3A2A1E").Ghost(); foreach (var i in new[] { 0, 2, 3, 6, 9 }) b.S("Cube", V(-6 + i % 5 * 0.5f, i < 5 ? 1.97f : 1.57f, 0.645f), V(0.05f, 0.16f, 0.02f), Gold).Shiny(0.8f, 0.8f).Ghost().Named("Room key"); b.Words("RECEPTION", V(-5, 2.62f, 0.5f), 0.26f, "#5F4029"); b.Clock(-2.6f, 2.4f, 0.47f, 0);
                b.P("Elevator", 5.4f, 0.1f, 0.42f); b.P("Sofa", 5.6f, 0.1f, 5.2f, 180); b.P("Armchair", 3.4f, 0.1f, 3.9f, 90); b.P("Armchair", 7.8f, 0.1f, 3.9f, -90); b.S("Rounded cylinder", V(5.6f, 0.45f, 3.8f), V(1, 0.06f, 1), DarkWood, "Wood"); b.S("Cylinder", V(5.6f, 0.27f, 3.8f), V(0.1f, 0.34f, 0.1f), Iron); b.S("Rounded square", V(5.6f, 0.108f, 4), V(4.4f, 3, 0.02f), Wine, "Carpet", V(90, 0, 0)); b.P("Potted plant", 8.3f, 0.1f, 1.2f); b.P("Potted plant", -8.3f, 0.1f, 5.8f); b.P("Floor lamp", 8.2f, 0.1f, 5.6f); b.P("Sofa", -6, 0.1f, 5.4f, 180);
                b.S("Cube", V(0, 0.105f, -0.75f), V(17.5f, 0.03f, 1.6f), Wine, "Carpet"); foreach (var s in Both) b.Divide("Wall with door", 0.07f * s + 4.33f * (s - 1), -1.9f, 0.07f * s + 4.33f * (s + 1), -1.9f, h, wall); b.Divide("Wall", 0, -1.97f, 0, -6.3f, h, wall);
                foreach (var s in Both)
                {
                    // The two rooms mirror each other.
                    b.S("Cube", V(4.4f * s, 0.105f, -4.1f), V(8.6f, 0.02f, 4.2f), "#7C8A94", "Carpet"); b.P("Bed", 2 * s, 0.1f, -5.1f); foreach (var k in Both) b.P("Drawers", (2 + 1.45f * k) * s, 0.1f, -5.95f).scale = V(0.55f, 0.7f, 0.8f); b.P("TV", 2.1f * s, 0.1f, -2.3f, 180); b.P("Wardrobe", 5.9f * s, 0.1f, -2.35f, 180); b.P("Armchair", 5.4f * s, 0.1f, -5.6f, -30 * s); b.Picture(2 * s, 2.1f, -6.27f, 0, 1.3f, 0.7f, s < 0 ? "#7FA9C9" : "#C98A6B");
                    b.Divide("Wall", 6.9f * s, -6.3f, 6.9f * s, -4.6f, h, wall); b.Divide("Wall with door", 6.9f * s, -4.6f, 6.9f * s, -1.97f, h, wall).scale = V(2.63f, h, 0.138f); b.S("Cube", V(7.85f * s, 0.11f, -4.1f), V(1.75f, 0.02f, 4.2f), White, "Tiles"); b.P("Toilet", 7.4f * s, 0.12f, -5.8f); b.P("Bathroom sink", 8.4f * s, 0.12f, -5.9f); b.P("Bathtub", 8.2f * s, 0.12f, -3.1f).scale = V(0.9f, 1, 0.9f);
                    b.Words(s < 0 ? "101" : "102", V(3.4f * s, 1.75f, -1.8f), 0.2f, "#5F4029"); b.Add(Make.Light(V(2.2f * s, 2.7f, -4), "#FFE0B0", 4, 7)); b.Add(Make.Light(V(7.9f * s, 2.7f, -4.2f), "#F2F6FF", 2, 4));
                }
                // Three more floors on top, in the group the editor hides.
                var up = b.Add(Make.Group("Roof", V(0, 3.3f, 0))).id; b.S("Cube", V(0, 4.85f, 0), V(w + 0.1f, 9.5f, d + 0.1f), brick, "Bricks", default, up); for (int f = 0; f < 3; f++) { b.S("Cube", V(0, 0.12f + f * 3.2f, 0), V(w + 0.4f, 0.24f, d + 0.4f), Cream, "Concrete", default, up); for (int i = 0; i < 6; i++) { float x = -7.25f + i * 2.9f, y = 1.75f + f * 3.2f; bool lit = (f * 5 + i * 3) % 4 < 2; b.S("Cube", V(x, y, 6.56f), V(1.3f, 1.7f, 0.06f), lit ? "#FFD98A" : "#4D6A7C", "Plain", default, up).Shiny(0.9f).Glow(lit ? 0.9f : 0).Ghost(); b.S("Window frame", V(x, y, 6.6f), V(1.5f, 1.9f, 0.12f), Cream, "Wood", default, up).Ghost(); } }
                b.S("Cube", V(0, 9.8f, 0), V(w + 0.7f, 0.5f, d + 0.7f), Cream, "Concrete", default, up); b.Words("HOTEL", V(0, 10.9f, 5.8f), 1.8f, "#F2C94C", up);
                b.Lamps(up, 3.3f, At(-5.4f, 0, 5.6f), At(3.4f), 5, 9, "#FFE6C0"); b.Lamps(up, 3.3f, At(-5, 5), At(-0.75f), 2.5f, 7, "#FFE6C0");
            });

            Place("Diner", V(1.6f, 0.1f, 0.95f), 200, e => { Inside(e); e.time = 20; }, b =>
            {
                b.Room(12, 7.6f, 3, "#CFE0DC", "Tiles", "#E9E6DC", "Checker"); b.Front(12, 3.7f, 3, 0, 1.8f, White, "Metal", Steel, 0.8f); b.S("Cube", V(0, 0.05f, 4.5f), V(4, 0.1f, 1.4f), Grey, "Concrete").Named("Step");
                b.S("Cube", V(0, 3.45f, 3.86f), V(12.3f, 0.7f, 0.3f), Red).Shiny(0.6f); foreach (var y in At(3.17f, 3.72f)) b.S("Cube", V(0, y, 3.9f), V(12.34f, 0.08f, 0.32f), "#4FD0E0").Glow(2).Ghost(); b.Words("DINER", V(0, 3.45f, 4.03f), 0.5f, "#FFFFFF");
                b.S("Cube", V(0.6f, 0.58f, -1.4f), V(7.4f, 0.96f, 0.5f), Red); b.S("Cube", V(0.6f, 0.6f, -1.13f), V(7.4f, 0.12f, 0.06f), Steel).Shiny(0.8f, 0.8f); b.S("Cube", V(0.6f, 1.1f, -1.34f), V(7.6f, 0.07f, 0.8f), White).Shiny(0.7f); for (int i = 0; i < 7; i++) b.P("Bar stool", -2.4f + i, 0.1f, -0.55f); b.P("Cash register", -2.6f, 1.13f, -1.36f); for (int i = 0; i < 4; i++) { b.S("Bottle", V(-1.4f + i * 1.6f, 1.23f, -1.4f), V(0.06f, 0.2f, 0.06f), Red).Ghost(); b.S("Bottle", V(-1.31f + i * 1.6f, 1.23f, -1.4f), V(0.06f, 0.2f, 0.06f), "#EBC83A").Ghost(); } b.S("Dome", V(3.6f, 1.25f, -1.36f), V(0.4f, 0.26f, 0.4f), Glass).Shiny(0.95f).Ghost(); b.S("Cylinder", V(3.6f, 1.18f, -1.36f), V(0.3f, 0.08f, 0.3f), "#B5794A").Ghost().Named("Pie");
                b.S("Cube", V(1.6f, 0.55f, -3.4f), V(4, 0.9f, 0.6f), Steel, "Metal").Shiny(0.6f, 0.6f); b.P("Stove", -1.2f, 0.1f, -3.35f); b.P("Fridge", -2.2f, 0.1f, -3.3f); b.P("Coffee machine", 0.4f, 1, -3.4f); b.P("Coffee machine", 1.2f, 1, -3.4f); b.S("Cube", V(1.6f, 2, -3.55f), V(4, 0.05f, 0.3f), Steel); foreach (var s in Both) b.S("Row of cans", V(1.6f + s, 2.12f, -3.55f), V(1.6f, 0.2f, 0.2f), s < 0 ? White : "#8FC1C9").Ghost(); b.Words("TODAY: PIE  2.50", V(1.6f, 2.55f, -3.58f), 0.24f, "#C93A34");
                foreach (var x in At(-4.7f, -2.5f, 2.5f, 4.7f)) b.P("Diner booth", x, 0.1f, 2.6f); b.P("Jukebox", -5.4f, 0.1f, -0.6f, 90); b.Clock(-5.77f, 2.3f, 1.4f, 90); b.Picture(5.77f, 1.9f, 0, -90, 1.4f, 0.8f, "#E8A23A", "Stripes"); b.P("Trash can", -5.3f, 0.1f, -2.6f);
                var roof = b.FlatRoof(12, 7.6f, 3.1f, "#D5D9DC", "Metal"); b.Lamps(roof, 3.1f, At(-3.6f, 0.6f, 4.2f), At(-2.2f, 1.6f), 4, 8, "#FFE6C0");
            });

            Place("Laundromat", V(1.4f, 0.1f, 1.7f), 200, Inside, b =>
            {
                b.Room(9, 7, 3, "#BFD8DE", "Plaster", "#D9DADB", "Tiles"); b.Front(9, 3.4f, 3, 0, 1.8f, "#5B8FA8", "Tiles", White); b.S("Cube", V(0, 3.4f, 3.56f), V(9.2f, 0.7f, 0.24f), "#2F5F8C").Glow(0.3f); b.Words("COIN LAUNDRY", V(0, 3.4f, 3.7f), 0.44f, "#FFFFFF");
                for (int i = 0; i < 9; i++) { float x = -3.04f + i * 0.76f; b.P("Washing machine", x, 0.1f, -2.95f); if (i % 3 != 1) b.P("Washing machine", x, 1, -2.95f); } for (int i = 0; i < 3; i++) b.P("Washing machine", -4, 0.1f, -1.4f + i * 0.76f, 90);
                b.S("Rounded cube", V(0.4f, 0.95f, -0.4f), V(3, 0.06f, 1), White).Shiny(0.6f); foreach (var s in Both) b.S("Cube", V(0.4f + 1.2f * s, 0.5f, -0.4f), V(0.08f, 0.84f, 0.8f), Steel, "Metal"); for (int i = 0; i < 3; i++) b.S("Rounded cube", V(-0.4f + i * 0.01f, 1.02f + i * 0.07f, -0.4f), V(0.5f, 0.07f, 0.4f), Goods[i * 2], "Fabric").Ghost(); b.S("Open box", V(1.2f, 1.12f, -0.4f), V(0.6f, 0.3f, 0.44f), White);
                b.P("Waiting seats", 2.6f, 0.1f, 2.6f, 180); b.P("Waiting seats", -2.6f, 0.1f, 2.6f, 180); b.P("Vending machine", 3.9f, 0.1f, -0.6f, -90); b.P("Notice board", 3.95f, 0.1f, 1.1f, -90); b.P("Potted plant", -4, 0.1f, 2.8f); b.Clock(0, 2.55f, -3.28f, 0);
                var roof = b.FlatRoof(9, 7, 3.1f, "#8E8A84"); b.Lamps(roof, 3.1f, At(-2.2f, 2.2f), At(-1.6f, 1.6f));
            });

            Place("Movie theater", V(-2.2f, 0.1f, 6.6f), 165, e => { Inside(e); e.time = 21; }, b =>
            {
                const float w = 14, h = 5; const string wall = "#5A2A34";
                b.Room(w, 18, h, wall, "Plaster", "#5A3A40", "Carpet"); b.Front(w, 8.9f, h, 0, 2.6f, "#7A3040", "Tiles", Gold, 0.6f, 2.6f); b.S("Cube", V(0, 0.05f, 9.8f), V(14, 0.1f, 1.8f), Grey, "Tiles").Named("Step");
                b.S("Cube", V(0, 3.3f, 9.7f), V(9, 1, 1.6f), Wine); b.S("Cube", V(0, 3.3f, 10.52f), V(8.6f, 0.8f, 0.06f), "#FFF6DC").Glow(0.9f); b.Words("NOW SHOWING: THE LAST LIGHT", V(0, 3.3f, 10.57f), 0.4f, "#1C1C1E"); b.S("Cube", V(0, 4.5f, 9.05f), V(5.2f, 1, 0.3f), Red).Glow(0.6f); b.Words("CINEMA", V(0, 4.5f, 9.22f), 0.85f, "#FFE3AE");
                // Lobby with the snack bar.
                b.Divide("Wall with door", -6.8f, 4, -2.8f, 4, h, wall).scale = V(4, h, 0.2f); b.Divide("Wall", -2.8f, 4, 6.8f, 4, h, wall).scale = V(9.6f, h, 0.2f); b.S("Cube", V(3, 0.6f, 5.6f), V(4.4f, 1, 0.6f), Red); b.S("Cube", V(3, 1.12f, 5.6f), V(4.5f, 0.05f, 0.72f), "#4A4744", "Marble").Shiny(0.7f); b.P("Cash register", 2, 1.14f, 5.6f); b.S("Cube", V(4.2f, 1.5f, 5.6f), V(0.7f, 0.7f, 0.5f), Glass).Shiny(0.95f); b.S("Cube", V(4.2f, 1.9f, 5.6f), V(0.76f, 0.1f, 0.56f), Red); b.S("Pile of balls", V(4.2f, 1.28f, 5.6f), V(0.62f, 0.26f, 0.42f), "#F2DFA0").Ghost().Named("Popcorn"); b.Words("SNACKS", V(3, 3, 4.12f), 0.44f, "#F2C94C"); b.S("Row of cans", V(1.6f, 1.6f, 4.25f), V(1.2f, 0.3f, 0.16f), Red); b.S("Row of boxes", V(3.4f, 1.6f, 4.25f), V(1.6f, 0.3f, 0.2f), "#F2DFA0"); b.S("Cube", V(2.6f, 1.43f, 4.25f), V(3.6f, 0.04f, 0.3f), Steel);
                b.P("Ticket machine", -6.5f, 0.1f, 7.4f, 90); b.P("Potted plant", 6.3f, 0.1f, 8.2f); b.Picture(-0.6f, 1.9f, 4.13f, 0, 1.1f, 1.6f, "#3E5C76"); b.Picture(-2.1f, 1.9f, 4.13f, 0, 1.1f, 1.6f, "#B5654E"); b.Words("SCREEN 1", V(-4.8f, 4.3f, 4.12f), 0.3f, "#F2C94C");
                // The seats step up away from the screen, with an aisle at floor level on the left.
                for (int i = 0; i < 4; i++) { float z = -2.6f + i * 1.5f, y = 0.1f + 0.3f * (i + 1); b.S("Cube", V(1.25f, y / 2, z + (3.9f - z - 0.75f) / 2 - 0.02f), V(11.1f, y, 3.9f - z + 0.71f), "#4A2A30", "Carpet").Named("Step " + (i + 1)); foreach (var x in At(-1.9f, 2.3f)) b.P("Cinema seats", x + 1.05f, y, z + 0.15f, 180); }
                b.S("Cube", V(0, 2.9f, -8.6f), V(10, 3.9f, 0.1f), "#DCE8F2").Glow(1.1f).Named("Screen"); b.S("Frame", V(0, 2.9f, -8.62f), V(12, 4.7f, 0.12f), Black); foreach (var s in Both) for (int i = 0; i < 3; i++) b.S("Cylinder", V((5.65f + i * 0.36f) * s, 2.6f, -8.3f), V(0.38f, 5, 0.3f), Red, "Fabric"); b.S("Cube", V(0, 0.35f, -8.1f), V(12, 0.5f, 1.4f), "#2B2D30", "Wood").Named("Stage"); foreach (var x in At(-6.75f, 6.75f)) for (int i = 0; i < 3; i++) b.S("Half cylinder", V(x, 3, -6 + i * 3.4f), V(0.3f, 0.6f, 0.2f), "#FFD9A0", "Plain", V(0, x < 0 ? 90 : -90, 0)).Glow(1.4f).Ghost();
                b.Add(Make.Light(V(0, 2.9f, -6), "#BFD4F0", 5, 12)); foreach (var s in Both) b.Add(Make.Light(V(5.6f * s, 3.4f, 0), "#FFC27A", 2.5f, 8)); var roof = b.FlatRoof(w, 18, h + 0.1f, "#3A3431"); b.Lamps(roof, h + 0.1f, At(-3.6f, 0.4f, 4.4f), At(6.6f), 11, 11, "#FFE6C0");
            });

            Place("Apartment", V(-1.2f, 0.1f, 2.7f), 215, e => { Inside(e); e.time = 18; }, b =>
            {
                const float w = 11, d = 9, h = 2.9f; const string wall = "#E6DDCB";
                b.Room(w, d, h, wall, "Plaster", WoodCol, "Planks", "Wall with two windows", "Wall with window", "Wall with window"); b.S("Wall with door", V(-1.6f, 0.1f + h / 2, 4.4f), V(4, h, 0.2f), wall, "Plaster"); b.S("Wall", V(-4.55f, 0.1f + h / 2, 4.4f), V(1.9f, h, 0.2f), wall, "Plaster"); b.S("Wall with window", V(2.95f, 0.1f + h / 2, 4.4f), V(5.1f, h, 0.2f), wall, "Plaster");
                // Living room and kitchen in front, bedroom and bathroom behind.
                b.Divide("Wall with door", -5.3f, -0.2f, -1.2f, -0.2f, h, wall); b.Divide("Wall", -1.2f, -0.2f, -1.2f, -4.3f, h, wall); b.Divide("Wall", 1.2f, -0.2f, 1.2f, -4.3f, h, wall); b.Divide("Wall with door", -1.2f, -0.2f, 1.2f, -0.2f, h, wall).scale = V(2.54f, h, 0.138f);
                b.P("Rug", -3.3f, 0.1f, 2); b.P("Sofa", -4.6f, 0.1f, 1.9f, 90); b.P("TV", -0.4f, 0.1f, 1.9f, -90);
                b.P("Floor lamp", -4.9f, 0.1f, 3.6f); b.P("Potted plant", -4.9f, 0.1f, 0.4f); b.S("Rounded cube", V(-3.3f, 0.45f, 1.9f), V(0.6f, 0.06f, 1.1f), DarkWood, "Wood"); foreach (var s in Both) b.S("Cube", V(-3.3f, 0.27f, 1.9f + 0.42f * s), V(0.5f, 0.32f, 0.06f), DarkWood, "Wood");
                b.P("Kitchen sink", 4.2f, 0.1f, -4); b.P("Stove", 2.95f, 0.1f, -4); b.P("Fridge", 2.1f, 0.1f, -3.9f); b.S("Cube", V(5.02f, 0.55f, -2.4f), V(0.62f, 0.9f, 2.4f), "#E4DFD3"); b.S("Cube", V(5.02f, 1.02f, -2.4f), V(0.66f, 0.05f, 2.5f), "#4A4744", "Marble").Shiny(0.7f); b.P("Coffee machine", 5, 1.04f, -3, -90); b.P("Round table", 3.1f, 0.1f, 1.4f); foreach (var (x, z, a) in new[] { (3.1f, 0.5f, 0f), (3.1f, 2.3f, 180f), (2.2f, 1.4f, 90f), (4, 1.4f, -90f) }) b.P("Chair", x, 0.1f, z, a);
                b.P("Bed", -4, 0.1f, -3.1f); b.P("Drawers", -2.3f, 0.1f, -3.95f).scale = V(0.8f, 0.8f, 0.9f); b.P("Wardrobe", -4.7f, 0.1f, -0.6f, 180); b.P("Bathtub", 0.65f, 0.12f, -2.7f).scale = V(0.95f, 1, 0.95f); b.P("Toilet", -0.7f, 0.12f, -3.85f); b.P("Bathroom sink", -0.92f, 0.12f, -2.2f, 90); b.S("Cube", V(0, 0.11f, -2.285f), V(2.27f, 0.02f, 4.04f), White, "Tiles"); b.Picture(-4.6f, 1.8f, -0.1f, 0, 0.8f, 0.9f, "#7FA9C9"); b.Clock(1.27f, 2.2f, -1.6f, 90); b.Pane("Wall with window", V(2.95f, 0.1f + h / 2, 4.4f), 5.1f, h);
                var roof = b.FlatRoof(w, d, h + 0.1f, "#D5D2C8"); foreach (var (x, z, p) in new[] { (-3, 2, 4f), (3.2f, 1.4f, 4f), (3.4f, -2.6f, 3f), (-3.4f, -2.2f, 3f), (0.1f, -2.2f, 2.5f) }) { b.S("Dome", V(x, -0.08f, z), V(0.5f, 0.16f, 0.5f), "#FFF1D6", "Plain", V(180, 0, 0), roof).Glow(1.5f).Ghost(); b.Add(Make.Light(V(x, h - 0.4f, z), "#FFE6C0", p, 7)); }
            });

            AddPenthouse();

            Place("Classroom", V(3.1f, 0.1f, 1), 200, Inside, b =>
            {
                const float w = 10, d = 9, h = 3.2f; const string wall = "#E3E0CE";
                b.Room(w, d, h, wall, "Plaster", WoodCol, "Planks", "Wall", "Wall with two windows"); b.S("Wall", V(-1.8f, 0.1f + h / 2, 4.4f), V(6.4f, h, 0.2f), wall, "Plaster"); b.S("Wall with door", V(3.2f, 0.1f + h / 2, 4.4f), V(3.6f, h, 0.2f), wall, "Plaster");
                b.S("Cube", V(-0.4f, 1.75f, -4.26f), V(4.6f, 1.4f, 0.06f), "#2F5040"); b.S("Frame", V(-0.4f, 1.75f, -4.26f), V(5, 1.68f, 0.1f), WoodCol, "Wood"); b.S("Cube", V(-0.4f, 0.98f, -4.14f), V(4.4f, 0.04f, 0.14f), WoodCol, "Wood"); b.Words("Once upon a time...", V(-0.4f, 1.9f, -4.21f), 0.34f, "#F2F2EE"); b.Clock(3.4f, 2.5f, -4.28f, 0); b.Words("A B C D E F G H I J K L M N O P", V(-0.4f, 2.86f, -4.26f), 0.26f, "#3F6FB0");
                b.P("Desk", -2.8f, 0.1f, -2.9f); b.P("Office chair", -2.8f, 0.1f, -3.7f); b.S("Sphere", V(-2.3f, 1.12f, -2.8f), V(0.3f, 0.3f, 0.3f), "#4E8FB8", "Marble").Ghost().Named("Globe"); b.S("Cylinder", V(-2.3f, 0.9f, -2.8f), V(0.2f, 0.12f, 0.2f), DarkWood).Ghost(); b.S("Sphere", V(-3.3f, 0.92f, -2.75f), V(0.09f, 0.09f, 0.09f), Red).Ghost().Named("Apple");
                for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) b.P("School desk", -3.4f + c * 1.6f, 0.1f, -0.6f + r * 1.55f, 180);
                b.P("Library shelf", 4.55f, 0.1f, -1.6f, 90); b.P("Library shelf", 4.55f, 0.1f, 0.5f, 90); b.P("Potted plant", 4.4f, 0.1f, -3.8f); b.P("Notice board", 3.3f, 0.1f, -4.15f);
                var roof = b.FlatRoof(w, d, h + 0.1f, "#8E8A84"); b.Lamps(roof, h + 0.1f, At(-2.4f, 2.4f), At(-1.8f, 2));
            });

            Place("Library", V(1.5f, 0.1f, 3.2f), 200, Inside, b =>
            {
                const float w = 15, d = 11, h = 3.8f; const string wall = "#D8CDB4";
                b.Room(w, d, h, wall, "Plaster", "#7A5232", "Planks", "Wall with two windows", "Wall with window", "Wall with window"); b.Front(w, d / 2 - 0.1f, h, 0, 2, "#A8683F", "Bricks", DarkWood, 0.7f, 2.7f); b.S("Cube", V(0, 0.05f, 6.1f), V(5, 0.1f, 1.4f), StoneCol, "Stone").Named("Step"); b.Words("PUBLIC LIBRARY", V(0, 3.4f, 5.54f), 0.5f, "#F5E6C0");
                foreach (var z in At(-4.2f, -2.2f)) foreach (var x in At(-6, -3.95f, 3.95f, 6)) b.P("Library shelf", x, 0.1f, z);
                b.S("Cube", V(0, 0.108f, 0.2f), V(2.2f, 0.02f, 10), "#7A3040", "Carpet"); b.P("Reception desk", -4.6f, 0.1f, 2.9f, 90); b.P("Office chair", -5.5f, 0.1f, 2.9f, 90); b.Words("ASK HERE", V(-4.24f, 0.7f, 2.9f), 0.26f, "#F5E6C0").rot = V(0, 90, 0);
                foreach (var x in At(-2.4f, 4)) { b.P("Table", x, 0.1f, 0.2f); foreach (var s in Both) foreach (var k in Both) b.P("Chair", x + 0.4f * k, 0.1f, 0.2f + 0.68f * s, s > 0 ? 180 : 0); b.S("Cylinder", V(x, 1.02f, 0.2f), V(0.05f, 0.36f, 0.05f), Gold).Shiny(0.8f, 0.8f).Ghost(); b.S("Half cylinder", V(x, 1.24f, 0.2f), V(0.24f, 0.46f, 0.12f), "#3E7F5A", "Plain", V(0, 0, 90)).Glow(0.8f).Ghost(); b.S("Row of books", V(x + 0.45f, 0.99f, 0.1f), V(0.4f, 0.26f, 0.2f), "#8C3B3B", "Fabric").Ghost(); }
                b.P("Rug", 4.6f, 0.1f, 3.4f); b.P("Armchair", 3.4f, 0.1f, 3.6f, 90); b.P("Armchair", 6.2f, 0.1f, 3.6f, -90); b.P("Floor lamp", 6.8f, 0.1f, 4.8f); b.P("Potted plant", -6.8f, 0.1f, 4.7f); b.P("Potted plant", 2, 0.1f, -4.6f); b.P("Potted plant", -2, 0.1f, -4.6f); b.Clock(0, 3.2f, -5.28f, 0);
                var roof = b.FlatRoof(w, d, h + 0.1f, "#5B5650"); b.Lamps(roof, h + 0.1f, At(-4.6f, 0, 4.6f), At(-3, 2.4f), 5, 9, "#FFE6C0");
            });

            Place("Office", V(1.6f, 0.1f, 3.2f), 200, Inside, b =>
            {
                const float w = 15, d = 11, h = 3; const string wall = "#D9DADB";
                b.Room(w, d, h, wall, "Plaster", "#6B7680", "Carpet", "Wall with two windows", "Wall with window"); b.Front(w, d / 2 - 0.1f, h, 0, 2, "#8A949C", "Concrete", Iron);
                foreach (var z in At(-3.9f, -0.9f)) for (int i = 0; i < 3; i++) b.P("Cubicle", -6.1f + i * 2.2f, 0.1f, z + 0.2f);
                // Meeting room behind glass on the right.
                foreach (var (x0, z0, x1, z1) in new[] { (2, -5.3f, 2, -1.3f), (2, 0.2f, 7.3f, 0.2f) }) { bool side = x0 == x1; float len = side ? z1 - z0 : x1 - x0; var turn = V(0, side ? 90 : 0, 0); var mid = V((x0 + x1) / 2, 1.5f, (z0 + z1) / 2); b.S("Cube", mid, V(len, 2.8f, 0.04f), Glass, "Plain", turn).Shiny(0.95f); b.S("Cube", V(mid.x, 0.16f, mid.z), V(len, 0.12f, 0.1f), Iron, "Plain", turn); b.S("Cube", V(mid.x, 2.98f, mid.z), V(len, 0.24f, 0.1f), Iron, "Plain", turn); } foreach (var z in At(-1.3f, 0.2f)) b.S("Cube", V(2, 1.6f, z), V(0.12f, 3, 0.12f), Iron); b.S("Cube", V(2, 2.9f, -0.55f), V(0.1f, 0.4f, 1.5f), Iron);
                b.S("Rounded cube", V(4.7f, 0.84f, -2.6f), V(1.3f, 0.06f, 3), "#C9A26A", "Wood"); foreach (var s in Both) b.S("Cube", V(4.7f, 0.46f, -2.6f + 1.1f * s), V(0.8f, 0.72f, 0.08f), Iron); foreach (var s in Both) for (int i = 0; i < 3; i++) b.P("Office chair", 4.7f + 1.05f * s, 0.1f, -3.5f + i * 0.9f, -90 * s); b.P("Whiteboard", 4.7f, 0.1f, -5);
                b.P("Reception desk", 4.6f, 0.1f, 2.6f); b.P("Office chair", 4.6f, 0.1f, 1.8f); b.P("Waiting seats", -4.4f, 0.1f, 4.8f, 180); b.P("Potted plant", -6.8f, 0.1f, 4.7f); b.P("Potted plant", 6.8f, 0.1f, 4.7f); b.P("Copier", -6.6f, 0.1f, 2.9f, 90); b.P("Water cooler", -6.9f, 0.1f, 1.9f, 90); for (int i = 0; i < 3; i++) b.P("Filing cabinet", 0.2f + i * 0.5f, 0.1f, -5.05f); b.Clock(7.27f, 2.2f, 2.6f, -90); b.Words("NORTHWIND & CO", V(0, 2.85f, 5.52f), 0.4f, "#FFFFFF");
                var roof = b.FlatRoof(w, d, h + 0.1f, "#8E8A84"); b.Lamps(roof, h + 0.1f, At(-5, 0, 5), At(-2.8f, 2.6f));
            });

            Place("Hospital", V(-1.7f, 0.1f, 3.2f), 160, Inside, b =>
            {
                const float w = 16, d = 11, h = 3; const string wall = "#DDE8E6";
                b.Room(w, d, h, wall, "Plaster", "#D5DDDC", "Tiles", "Wall with two windows"); b.Front(w, d / 2 - 0.1f, h, 0, 2.4f, White, "Tiles", "#5B8FA8"); b.S("Cube", V(0, 0.05f, 6.2f), V(6, 0.1f, 1.6f), Grey, "Concrete").Named("Step"); b.S("Cube", V(0, 3.05f, 6.1f), V(5, 0.2f, 1.6f), Red); b.Words("EMERGENCY", V(0, 3.05f, 6.92f), 0.2f, "#FFFFFF"); b.S("Cube", V(0, 3.7f, 5.5f), V(7, 0.9f, 0.24f), "#2F5F8C").Glow(0.3f); b.Words("HOSPITAL", V(0.4f, 3.7f, 5.64f), 0.6f, "#FFFFFF"); b.S("Cross", V(-2.6f, 3.7f, 5.64f), V(0.6f, 0.6f, 0.06f), "#FFFFFF").Glow(1);
                // Waiting room in front, ward behind.
                b.Divide("Wall", -7.8f, 0.4f, -1.6f, 0.4f, h, wall); b.Divide("Wall", 1.6f, 0.4f, 7.8f, 0.4f, h, wall); b.S("Cube", V(0, 2.85f, 0.4f), V(3.2f, 0.5f, 0.138f), wall, "Plaster"); b.Words("WARD A", V(0, 2.85f, 0.49f), 0.28f, "#2F5F8C"); foreach (var s in Both) b.S("Cube", V(4.7f * s, 1, 0.48f), V(6.2f, 0.16f, 0.03f), "#5B8FA8").Ghost();
                b.P("Reception desk", 5, 0.1f, 2.3f); b.P("Office chair", 5, 0.1f, 1.4f); foreach (var z in At(2, 4.2f)) b.P("Waiting seats", -5.4f, 0.1f, z, z < 3 ? 0 : 180); b.P("Waiting seats", -7.4f, 0.1f, 3.1f, 90); b.P("Potted plant", -7.3f, 0.1f, 1.1f); b.P("Water cooler", -2.4f, 0.1f, 0.75f); b.P("Vending machine", 7.3f, 0.1f, 4.4f, -90); b.Clock(-4, 2.3f, 0.47f, 0);
                for (int i = 0; i < 4; i++)
                {
                    float x = -6.1f + i * 4.05f; b.P("Hospital bed", x, 0.1f, -4.1f); b.P("Heart monitor", x - 0.95f, 0.1f, -4.7f, 15); b.P("Drip stand", x + 0.85f, 0.1f, -4.8f); b.S("Cylinder", V(x, 2.5f, -2.6f), V(0.03f, 3.4f, 0.03f), Steel, "Plain", V(0, 0, 90)).Ghost().Named("Curtain rail");
                    if (i < 3) for (int k = 0; k < 5; k++) b.S("Cylinder", V(x + 2.02f, 1.4f, -5.1f + k * 0.42f), V(0.12f, 2.1f, 0.44f), "#8FC1C9", "Fabric").Named("Curtain"); if (i % 2 == 0) b.P("Chair", x + 1.3f, 0.1f, -3, -90);
                }
                var roof = b.FlatRoof(w, d, h + 0.1f, "#C4C7CA"); b.Lamps(roof, h + 0.1f, At(-5, 0, 5), At(-2.6f, 2.8f), 6);
            });

            Place("Police station", V(1.7f, 0.1f, 3.2f), 200, Inside, b =>
            {
                const float w = 15, d = 11, h = 3.2f; const string wall = "#C9CCC4";
                b.Room(w, d, h, wall, "Plaster", "#8E9296", "Tiles", "Wall", "Wall with window"); b.Front(w, d / 2 - 0.1f, h, 0, 2, "#8C5A48", "Bricks", "#2F4F8C", 0.8f); b.S("Cube", V(0, 0.05f, 6.1f), V(5, 0.1f, 1.4f), StoneCol, "Concrete").Named("Step"); b.S("Cube", V(0, 3.05f, 5.56f), V(4.6f, 0.62f, 0.16f), "#2F4F8C").Glow(0.3f); b.Words("POLICE", V(0, 3.05f, 5.66f), 0.5f, "#FFFFFF"); foreach (var s in Both) { b.S("Sphere", V(1.35f * s, 2.5f, 5.72f), V(0.3f, 0.3f, 0.3f), "#3F7FE0").Glow(1.8f); b.S("Cube", V(1.35f * s, 2.5f, 5.55f), V(0.06f, 0.06f, 0.24f), Iron); }
                b.S("Cube", V(0, 0.65f, 1.9f), V(5, 1.1f, 0.5f), DarkWood, "Planks"); b.S("Cube", V(0, 1.22f, 1.9f), V(5.2f, 0.06f, 0.7f), "#4A4744", "Marble").Shiny(0.6f); b.P("Computer", -1, 1.25f, 1.9f, 180); b.P("Office chair", -1, 0.1f, 1.1f); b.S("Shield", V(0, 0.68f, 2.17f), V(0.6f, 0.76f, 0.06f), Gold).Shiny(0.7f, 0.8f); b.P("Waiting seats", -5.2f, 0.1f, 4.7f, 180); b.P("Waiting seats", 5.2f, 0.1f, 4.7f, 180); b.P("Notice board", -7.2f, 0.1f, 2.6f, 90); b.Words("WANTED", V(-7.27f, 2.3f, 2.6f), 0.3f, "#C93A34").rot = V(0, 90, 0); b.P("Potted plant", 6.9f, 0.1f, 4.8f);
                foreach (var x in At(-5.4f, -2.6f)) { b.P("Desk", x, 0.1f, -1.6f); b.P("Computer", x, 0.86f, -1.7f, 180); b.P("Office chair", x, 0.1f, -2.5f); b.P("Chair", x, 0.1f, -0.6f, 180); } for (int i = 0; i < 4; i++) b.P("Filing cabinet", -6.9f + i * 0.5f, 0.1f, -5); b.P("Water cooler", -4.6f, 0.1f, -5); b.P("Whiteboard", -2.4f, 0.1f, -5); foreach (var x in At(2.4f, 5.4f)) b.P("Jail cell", x + 0.3f, 0.1f, -3.8f); b.Clock(0, 2.5f, -5.28f, 0); b.P("Police car", -5.4f, 0, 8, 70);
                var roof = b.FlatRoof(w, d, h + 0.1f, "#5B5650"); b.Lamps(roof, h + 0.1f, At(-4.6f, 0.4f, 4.6f), At(-1.4f, 3.4f));
            });

            Place("Playground", V(0, 0.06f, 5), 180, e => { e.ambience = "Birds"; e.time = 15; }, b =>
            {
                b.S("Rounded square", V(0, 0.03f, 0), V(15, 11, 0.06f), "#C98A5A", "Sand", V(90, 0, 0)).Named("Safety surface"); b.P("Swings", -4.6f, 0.05f, -2.8f); b.P("Slide", 0.2f, 0.05f, -2.6f); b.P("Monkey bars", 4.6f, 0.05f, -3.2f); b.P("Seesaw", -4.4f, 0.05f, 1.8f, 15); b.P("Roundabout", 0.2f, 0.05f, 2); b.P("Sandbox", 4.6f, 0.05f, 1.6f);
                foreach (var x in At(-6, -2, 2, 6)) b.S("Fence panel", V(x, 0.5f, -6.4f), V(4, 1, 0.1f), White, "Wood"); foreach (var s in Both) foreach (var z in At(-4.4f, -0.4f, 3.6f)) b.S("Fence panel", V(8 * s, 0.5f, z), V(4, 1, 0.1f), White, "Wood", V(0, 90, 0));
                b.P("Park bench", -3, 0, 5.9f, 180); b.P("Park bench", 3, 0, 5.9f, 180); b.P("Trash can", 4.5f, 0, 5.9f); b.P("Tree", -6.8f, 0, -5.2f); b.P("Tree", 6.9f, 0, -5.3f, 120); b.P("Tree", 6.8f, 0, 5, 60); b.P("Bush", -6.9f, 0, 4.8f); b.S("Sphere", V(1.8f, 0.24f, 4), V(0.4f, 0.4f, 0.4f), Red, "Dots").Named("Ball"); b.P("Street lamp", -7.4f, 0, 1.6f);
            });

            Place("City street", V(-2, 0.16f, -2), 150, Town, b =>
            {
                b.S("Cube", V(0, 0.03f, 2.5f), V(36, 0.06f, 7), Road, "Concrete").Named("Road"); foreach (var z in At(-2.9f, 7.3f)) b.S("Cube", V(0, 0.08f, z), V(36, 0.16f, z < 0 ? 3.8f : 2.6f), "#B4B0A6", "Tiles").Named("Sidewalk"); b.S("Cube", V(0, 0.08f, -9), V(36, 0.16f, 8.4f), "#A9A59C", "Concrete"); for (int i = 0; i < 9; i++) { float x = -16.4f + i * 4.1f; if (Mathf.Abs(x - 4) > 2.4f) b.Marking(x, 2.5f, 2, 0.14f); } for (int i = 0; i < 6; i++) b.Marking(4, -0.35f + i * 1.14f, 3, 0.55f);
                b.P("Town house", -13.5f, 0.16f, -8); b.P("Shop", -6.4f, 0.16f, -7.4f); b.P("Apartments", 2.6f, 0.16f, -8.6f); b.P("Office tower", 13, 0.16f, -10); b.P("Traffic light", 6.2f, 0.16f, -1.4f, -90); b.P("Traffic light", 1.8f, 0.16f, 6.4f, 90);
                b.P("Car", -9, 0.06f, 0.5f, 90); b.P("Taxi", 12.5f, 0.06f, 4.6f, -90); b.P("Police car", -3, 0.06f, 4.6f, -90); foreach (var x in At(-16, -8, 9, 16)) b.P("Street lamp", x, 0.16f, -1.5f); foreach (var x in At(-12, -4, 12)) b.P("Tree", x, 0.16f, 7.6f, x * 30); b.P("Park bench", -8, 0.16f, 7.7f, 180); b.P("Park bench", 8.5f, 0.16f, 7.7f, 180); b.P("Bus stop", -12, 0.16f, -2.8f); b.P("Trash can", -9.6f, 0.16f, -2.6f); b.P("Mailbox", -2.6f, 0.16f, -1.6f); b.P("Fire hydrant", 8, 0.16f, -1.5f); b.P("Cash machine", 8.2f, 0.16f, -4.4f);
            });

            Place("Shooting range", V(0, 0.1f, -2), 0, e => { e.time = 10.5f; e.ambience = "Birds"; }, b =>
            {
                // The firing line, under a roof.
                b.S("Cube", V(0, 0.05f, -2.9f), V(15, 0.1f, 8), Grey, "Concrete").Named("Floor"); foreach (var x in At(-7.2f, 7.2f)) foreach (var z in At(-6.7f, 0.9f)) b.S("Cube", V(x, 1.45f, z), V(0.16f, 2.7f, 0.16f), DarkWood, "Wood").Named("Post");
                b.S("Cube", V(0, 2.95f, -2.9f), V(15.8f, 0.14f, 8.8f), "#7D8791", "Metal", V(-3, 0, 0)).Named("Roof"); b.S("Cube", V(0, 0.95f, -6.8f), V(14.6f, 1.7f, 0.1f), WoodCol, "Planks").Named("Back wall"); foreach (var x in At(-4.6f, 4.6f)) b.Add(Make.Light(V(x, 2.6f, -2.6f), "#FFE9C4", 3, 9));
                b.S("Cube", V(-0.9f, 0.5f, 0.45f), V(12.2f, 0.8f, 0.5f), WoodCol, "Planks").Named("Counter"); b.S("Cube", V(-0.9f, 0.93f, 0.45f), V(12.4f, 0.06f, 0.66f), DarkWood, "Wood").Named("Counter top"); foreach (var x in At(-4.95f, -2.95f, -0.95f, 1.05f, 3.05f)) b.S("Cube", V(x, 1.26f, 0.6f), V(0.05f, 0.6f, 0.4f), DarkWood, "Wood").Named("Divider");
                var guns = new[] { "Pistol", "Revolver", "Submachine gun", "Rifle", "Shotgun", "Sniper rifle" }; for (int i = 0; i < guns.Length; i++) b.Take(guns[i], -5.9f + i * 2, 0.96f, 0.4f);
                // Everything else on two tables behind.
                foreach (var s in Both) { b.S("Cube", V(4.4f * s, 0.82f, -6.3f), V(5, 0.06f, 0.8f), WoodCol, "Wood").Named("Table"); foreach (var x in At(-2.3f, 2.3f)) b.S("Cube", V(4.4f * s + x, 0.45f, -6.3f), V(0.08f, 0.7f, 0.7f), DarkWood, "Wood").Named("Table leg"); }
                b.Take("Sword", -6.2f, 0.85f, -6.3f, 70); b.Take("Battle axe", -4.9f, 0.85f, -6.3f, 70); b.Take("Baseball bat", -3.7f, 0.85f, -6.3f, 70); b.Take("Knife", -2.5f, 0.85f, -6.3f, 70);
                b.Take("Bow", 2.7f, 0.85f, -6.3f, 60); b.Take("Ray gun", 3.9f, 0.85f, -6.3f); b.Take("Grenade", 5, 0.85f, -6.3f); b.Take("Rocket launcher", 6.2f, 0.85f, -6.3f, 60); b.P("First aid kit", 7, 0.1f, -2.4f, -90);
                b.S("Cube", V(0, 3.75f, 1.5f), V(6.4f, 0.8f, 0.12f), "#3B4A3A", "Wood").Named("Sign"); foreach (var s in Both) b.S("Cube", V(2.6f * s, 3.25f, 1.45f), V(0.1f, 0.7f, 0.08f), DarkWood, "Wood").Named("Sign post"); foreach (var s in Both) b.Words("SHOOTING RANGE", V(0, 3.75f, 1.5f + 0.07f * s), 0.46f, "#F4E9C8").rot = V(0, s > 0 ? 0 : 180, 0);
                // Lanes with targets further and further away, and a bank behind them.
                b.S("Cube", V(0, 0.01f, 14), V(15, 0.03f, 25), "#C2AE85", "Sand").Named("Range"); for (int i = 0; i < 7; i++) b.Marking(-5.95f + i * 2, 13, 0.06f, 22, 0.032f); for (int i = 0; i < 6; i++) b.P("Practice target", -4.95f + i * 2, 0.02f, new[] { 7f, 10, 13, 16, 19, 23 }[i], 180);
                b.S("Triangle", V(0, 1.2f, 27.6f), V(4, 2.4f, 18), "#8B7A55", "Dirt", V(0, 90, 0)).Named("Bank"); foreach (var s in Both) for (int i = 0; i < 6; i++) b.S("Fence panel", V(8.4f * s, 0.6f, 3.2f + i * 4), V(4, 1.2f, 0.1f), WoodCol, "Wood", V(0, 90, 0));
                foreach (var (x, z) in new[] { (6.6f, 15.5f), (7, 16.5f), (-6.6f, 20) }) b.P("Explosive barrel", x, 0.02f, z); b.P("Sandbags", 7, 0.02f, 9); b.P("Sandbags", -7, 0.02f, 12);
                for (int i = 0; i < 3; i++) { var box = b.S("Cube", V(6.3f + (i % 2) * 0.62f, 0.32f + (i / 2) * 0.6f, 12.4f), V(0.6f, 0.6f, 0.6f), WoodCol, "Planks", V(0, i * 9, 0)); box.shape.physics = true; box.shape.mass = 6; box.Named("Loose crate"); }
            });
        }
    }
}
