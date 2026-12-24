using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>A rainy city of the future: neon signs, holograms, cars that drive or fly by themselves, and a street with rooms to walk into.</summary>
    public static partial class SetPieces
    {
        const string NeonCategory = "Neon city", Pink = "#FF2E88", Cyan = "#22E4F2", Violet = "#8B5CFF", Lime = "#6BFF7A", Amber = "#FFA62B", Ink = "#0C0E16", Tar = "#1A1D25", Slab = "#39404C";
        /// <summary>How the street is measured out: from its middle to the kerb and to the shop fronts, how deep and how high the shops are.</summary>
        const float Kerb = 4.6f, Fronts = 7.6f, Deep = 8, Storey = 3.3f, Walk = 0.16f;

        sealed partial class B
        {
            /// <summary>A glowing tube along a line of points.</summary>
            public void Tube(string color, float thick, params Vector3[] line) { for (int i = 0; i + 1 < line.Length; i++) Rod("Cylinder", line[i], line[i + 1], thick, color).Glow(2.6f).Ghost().Named("Neon tube"); }

            /// <summary>Glowing words on a dark board between two lit edges. It faces +Z, turned by <paramref name="yaw"/>. Words can be written from top to bottom.</summary>
            public void Sign(string text, Vector3 p, float w, float h, float yaw, string color, string edge = null, bool tall = false)
            {
                var q = MathX.Euler(0, yaw, 0); var turn = V(0, yaw, 0); int longest = 1, lines = 1;
                if (tall) { text = string.Join("\n", text.ToCharArray()); lines = (text.Length + 1) / 2; } else longest = text.Length;
                S("Cube", p, V(w, h, 0.12f), Ink, "Plain", turn).Shiny(0.7f).Named("Sign");
                foreach (var s in Both) S("Cube", p + q * (tall ? V(w / 2 * s, 0, 0.02f) : V(0, h / 2 * s, 0.02f)), tall ? V(0.05f, h, 0.14f) : V(w, 0.05f, 0.14f), edge ?? color, "Plain", turn).Glow(2.6f).Ghost().Named("Neon edge");
                Words(text, p + q * V(0, 0, 0.075f), Mathf.Min(h * 0.84f / (lines * 1.12f), w * 0.86f / (0.62f * longest)), color).rot = turn;
            }

            /// <summary>What wet ground makes of a light nearby: a soft patch of its colour.</summary>
            public void Shine(float x, float y, float z, float w, float d, string color) => S("Flat panel", V(x, y + 0.006f, z), V(w * 1.5f, 0.004f, d * 1.5f), color + "30", "Soft spot").Shiny(0.98f).Glow(0.6f).Ghost().Named("Reflection");

            /// <summary>Ledges, corners and a roof with a low wall round it for a block of floors, and what stands on such roofs.</summary>
            void Crown(float x, float bottom, float z, float w, float high, float d, float turn, string glow)
            {
                float all = (high + 0.05f) / 0.945f;
                S("Building trim", V(x, bottom + all / 2, z), V(w, all, d), Slab, "Concrete").Shiny(0.5f, 0.2f).Named("Roof and ledges");
                S("Rooftop units", V(x, bottom + high + 1.45f, z), V(w * 0.86f, 2.8f, d * 0.8f), "#5B636F", "Metal", V(0, turn, 0)).Shiny(0.5f, 0.4f).Named("Rooftop units");
                S("Flat panel", V(x, bottom + high + 0.2f, z), V(w * 0.94f, 0.01f, d * 0.94f), glow + "70", "Soft spot").Shiny(0.8f).Glow(0.35f).Ghost().Named("Roof lights");
            }

            /// <summary>One shop in a row: floor, walls, roof, the band its sign hangs on and the storeys above.</summary>
            /// <param name="side">1 = the far side of the street, -1 = the near side.</param>
            public void Lot(float from, float to, int side, string wall, string pattern, string floor, string floorPattern, string lights, float high, bool left, bool right)
            {
                float w = to - from, x = (from + to) / 2, z = side * (Fronts + Deep / 2), top = Walk + Storey;
                S("Cube", V(x, Walk / 2, z), V(w, Walk, Deep), floor, floorPattern).Shiny(0.7f).Named("Floor"); S("Cube", V(x, Walk + Storey / 2, side * (Fronts + Deep - 0.1f)), V(w, Storey, 0.2f), wall, pattern).Named("Back wall");
                if (left) S("Cube", V(from + 0.1f, Walk + Storey / 2, z), V(0.2f, Storey, Deep), wall, pattern).Named("Side wall"); if (right) S("Cube", V(to - 0.1f, Walk + Storey / 2, z), V(0.2f, Storey, Deep), wall, pattern).Named("Side wall");
                S("Cube", V(x, top + 0.1f, z), V(w, 0.2f, Deep), Tar, "Concrete").Named("Roof"); S("Cube", V(x, top + 0.2f + high / 2, z + 0.15f * side), V(w - 0.1f, high, Deep - 0.3f), lights, "Window lights").Glow(0.75f).Tiling(20).Shiny(0.6f).Named("Floors above the roof"); Crown(x, top + 0.2f, z + 0.1f * side, w - 0.02f, high, Deep - 0.12f, side > 0 ? 0 : 180, lights);
                S("Cube", V(x, 3.15f, side * (Fronts - 0.1f)), V(w, 1.1f, 0.3f), Tar, "Hull panels").Shiny(0.6f, 0.5f).Named("Shop front");
            }

            /// <summary>Wet glass along a shop front, open where the door is.</summary>
            public void Panes(float from, float to, int side, float door, float wide, string frame)
            {
                float z = side * Fronts;
                foreach (var (a, b) in new[] { (from, door - wide / 2), (door + wide / 2, to) })
                {
                    if (b - a < 0.3f) continue;
                    S("Cube", V((a + b) / 2, 1.5f, z), V(b - a, 2.2f, 0.05f), RainGlass, "Raindrops").Shiny(0.95f).Tiling(0.62f).Named("Window"); S("Cube", V((a + b) / 2, 0.28f, z), V(b - a, 0.24f, 0.2f), Slab, "Metal").Shiny(0.6f, 0.6f).Named("Sill");
                }
                foreach (var s in Both) S("Cube", V(door + wide / 2 * s, 1.4f, z - 0.06f * side), V(0.08f, 2.46f, 0.12f), frame).Glow(2.2f).Named("Door frame");
            }

            /// <summary>A block nobody can go into, with a lit ground floor.</summary>
            public void Block(float from, float to, int side, string shutters, string pattern, string lights, float high)
            {
                float w = to - from, x = (from + to) / 2, z = side * (Fronts + Deep / 2);
                S("Cube", V(x, 1.9f, z), V(w, 3.8f, Deep), shutters, pattern).Shiny(0.5f, 0.3f).Named("Ground floor"); S("Cube", V(x, 3.8f + high / 2, z + 0.1f * side), V(w - 0.1f, high, Deep - 0.2f), lights, "Window lights").Glow(0.75f).Tiling(20).Shiny(0.6f).Named("Floors above the roof"); Crown(x, 3.8f, z + 0.04f * side, w - 0.02f, high, Deep - 0.02f, side > 0 ? 180 : 0, lights);
                S("Shop front frame", V(x, 1.9f + Walk / 2, side * (Fronts - 0.02f)), V(w - 0.04f, 3.8f - Walk, 0.4f), Tar, "Hull panels").Shiny(0.6f, 0.5f).Named("Shop fronts");
            }

            /// <summary>Low and sharp, with light all along it. Without wheels it flies.</summary>
            public void NeonCar(string paint, string light, bool flies)
            {
                S("Rounded cube", V(0, 0.52f, 0), V(1.86f, 0.42f, 4.3f), paint).Shiny(0.92f, 0.5f).Named("Body"); S("Wedge", V(0, 0.8f, 1.35f), V(1.7f, 0.2f, 1.5f), paint, "Plain", V(0, 180, 0)).Shiny(0.92f, 0.5f).Named("Bonnet");
                S("Trapezoid", V(0, 0.95f, -0.35f), V(3.2f, 0.5f, 1.5f), "#10161F", "Plain", V(0, 90, 0)).Shiny(0.98f).Named("Cabin"); S("Rounded cube", V(0, 1.2f, -0.35f), V(1.2f, 0.06f, 1.3f), paint).Shiny(0.92f, 0.5f).Named("Top");
                S("Cube", V(0, 0.62f, 2.14f), V(1.5f, 0.05f, 0.06f), "#E8FBFF").Glow(3).Ghost().Named("Headlights"); S("Cube", V(0, 0.66f, -2.14f), V(1.6f, 0.05f, 0.06f), "#FF2A3C").Glow(3).Ghost().Named("Tail lights");
                foreach (var s in Both) S("Cube", V(0.93f * s, 0.42f, 0), V(0.03f, 0.04f, 3), light).Glow(2.8f).Ghost().Named("Light strip");
                if (flies) foreach (var z in At(1.35f, -1.4f)) { S("Rounded cube", V(0, 0.3f, z), V(2.3f, 0.2f, 0.7f), Slab, "Metal").Shiny(0.7f, 0.7f).Named("Thruster"); S("Cube", V(0, 0.19f, z), V(2.1f, 0.03f, 0.5f), light).Glow(3).Ghost().Named("Thrust"); }
                else foreach (var z in At(1.32f, -1.32f)) { foreach (var s in Both) S("Rounded cylinder", V(0.83f * s, 0.34f, z), V(0.68f, 0.24f, 0.68f), Rubber, "Plain", V(0, 0, 90)).Named("Tyre"); S("Cylinder", V(0, 0.34f, z), V(0.36f, 1.92f, 0.36f), light, "Plain", V(0, 0, 90)).Glow(2).Ghost().Named("Hubs"); }
                S("Cube", V(0, flies ? 0.01f : 0.09f, 0), V(1.7f, 0.02f, 3.9f), light + "50").Glow(1.4f).Ghost().Named("Underglow"); Add(Make.Light(V(0, 0.25f, 0), light, 2.2f, 4.5f)).name = "Underglow light";
            }
        }

        static SceneObject Alone(SceneObject o, string name, CameraMove move, float start) { o.paths = new List<PathDef> { new PathDef { name = name, alone = PropMoves.Loop, move = move, start = start } }; return o; }

        /// <summary>Drives straight on, over and over, passing where it stands. <paramref name="from"/> and <paramref name="to"/> are metres ahead of there.</summary>
        static SceneObject Drives(SceneObject o, float from, float to, float speed, float sway = 0)
        {
            var move = new CameraMove { seconds = (to - from) / speed }; const int n = 13;
            for (int i = 0; i < n; i++) move.moments.Add(new CameraMoment { pos = V(sway * Mathf.Sin(i * 1.7f), sway * Mathf.Sin(i * 1.1f), Mathf.Lerp(from, to, i / (n - 1f))), rot = MathX.Euler(0, 0, sway * 9 * Mathf.Cos(i * 1.7f)), zoom = 1 });
            return Alone(o, "Drives by", move, -from / speed);
        }

        /// <summary>Turns on the spot, over and over.</summary>
        static SceneObject Spins(SceneObject o, float seconds, float bob = 0)
        {
            var move = new CameraMove { seconds = seconds }; const int n = 13;
            for (int i = 0; i < n; i++) move.moments.Add(new CameraMoment { pos = V(0, bob * Mathf.Sin(i * Mathf.PI / 6), 0), rot = MathX.Euler(0, i * 30, 0), zoom = 1 });
            return Alone(o, "Turns", move, 0);
        }

        static void AddNeonParts()
        {
            Piece("Vehicles", "Neon car", b => { b.NeonCar("#1D2030", Pink, false); b.Drivable(18); });
            Piece("Vehicles", "Flying car", b => { b.NeonCar("#C9CED8", Cyan, true); b.Drivable(24); });

            Piece(NeonCategory, "Neon sign", b => { b.at = V(0, 0.02f, 0); foreach (var s in Both) b.S("Cylinder", V(0.9f * s, 0.9f, -0.06f), V(0.06f, 1.8f, 0.06f), Slab, "Metal").Named("Post"); b.Sign("OPEN 24H", V(0, 1.9f, 0), 2.2f, 0.7f, 0, Cyan, Pink); b.Add(Make.Light(V(0, 1.9f, 0.7f), Pink, 2.5f, 6, "", 0.15f)); });
            Piece(NeonCategory, "Tall neon sign", b => { b.S("Cylinder", V(0, 0.4f, 0), V(0.12f, 0.8f, 0.12f), Slab, "Metal").Named("Post"); b.Sign("HOTEL", V(0, 2.5f, 0), 0.8f, 3.6f, 0, Pink, Cyan, true); b.Add(Make.Light(V(0, 2.4f, 0.8f), Pink, 3, 7)); });
            Piece(NeonCategory, "Neon arrow", b => { b.S("Cylinder", V(0, 0.75f, -0.05f), V(0.06f, 1.5f, 0.06f), Slab, "Metal").Named("Post"); b.S("Arrow", V(0, 1.6f, 0), V(1.1f, 0.62f, 0.05f), Ink).Named("Sign"); b.S("Arrow", V(0, 1.6f, 0.02f), V(0.9f, 0.4f, 0.05f), Amber).Glow(2.6f).Ghost().Named("Neon arrow"); b.Add(Make.Light(V(0, 1.6f, 0.5f), Amber, 2, 4, "", 0.35f)); });
            Piece(NeonCategory, "Paper lantern", b => { b.S("Sphere", V(0, 0.2f, 0), V(0.34f, 0.36f, 0.34f), "#FF4A36").Glow(1.5f).Named("Lantern"); foreach (var y in At(0.03f, 0.38f)) b.S("Cylinder", V(0, y, 0), V(0.16f, 0.05f, 0.16f), Ink).Named("Rim"); b.Add(Make.Light(V(0, 0.2f, 0), "#FF6A45", 1.6f, 4)); });
            Piece(NeonCategory, "Puddle", b => { b.S("Flat panel", V(0, 0.004f, 0), V(2.1f, 0.006f, 1.4f), "#0E1420F4", "Soft spot").Shiny(0.99f).Ghost().Named("Puddle"); b.S("Flat panel", V(0.66f, 0.006f, 0.34f), V(1.3f, 0.006f, 1.05f), "#0E1420F4", "Soft spot").Shiny(0.99f).Ghost().Named("Puddle"); b.S("Flat panel", V(0.1f, 0.01f, 0.05f), V(1.2f, 0.004f, 0.6f), Pink + "50", "Soft spot").Shiny(0.99f).Glow(0.6f).Ghost().Named("Reflection"); });
            Piece(NeonCategory, "Hologram koi", b =>
            {
                b.S("Cut cone", V(0, 0.11f, 0), V(0.7f, 0.22f, 0.7f), Slab, "Metal").Shiny(0.7f, 0.7f).Named("Projector"); b.S("Cylinder", V(0, 0.225f, 0), V(0.4f, 0.02f, 0.4f), Cyan).Glow(2.8f).Ghost().Named("Lens"); b.S("Cone", V(0, 0.85f, 0), V(1.5f, 1.25f, 1.5f), Cyan + "0E", "Plain", V(180, 0, 0)).Glow(0.25f).Ghost().Named("Beam");
                // Swims round and round.
                var koi = b.Add(Spins(Make.Group("Koi", V(0, 1.5f, 0)), 14, 0.06f)); string body = "#FF6FAE90", fin = "#7DF3FF80";
                b.S("Egg", V(0.42f, 0, 0), V(0.3f, 1, 0.26f), body, "Plain", V(90, 0, 0), koi.id).Glow(1.3f).Ghost().Named("Body"); b.S("Leaf", V(0.42f, 0.03f, -0.66f), V(0.3f, 0.52f, 0.03f), fin, "Plain", V(-70, 0, 90), koi.id).Glow(1.4f).Ghost().Named("Tail"); b.S("Leaf", V(0.42f, -0.06f, -0.62f), V(0.24f, 0.44f, 0.03f), fin, "Plain", V(-110, 0, 90), koi.id).Glow(1.4f).Ghost().Named("Tail");
                b.S("Leaf", V(0.42f, 0.2f, -0.08f), V(0.36f, 0.24f, 0.03f), fin, "Plain", V(-20, 90, 0), koi.id).Glow(1.4f).Ghost().Named("Fin"); foreach (var s in Both) b.S("Leaf", V(0.42f + 0.18f * s, -0.05f, 0.14f), V(0.16f, 0.34f, 0.03f), fin, "Plain", V(-60, 0, -70 * s), koi.id).Glow(1.4f).Ghost().Named("Fin");
                b.S("Cylinder", V(0.42f, 0.02f, 0.4f), V(0.05f, 0.21f, 0.05f), "#FFFFFF", "Plain", V(0, 0, 90), koi.id).Glow(2).Ghost().Named("Eyes"); b.Add(Make.Light(V(0, 1.4f, 0), Cyan, 2.5f, 6));
            });
            Piece(NeonCategory, "Air conditioner", b => { b.S("Rounded cube", V(0, 0.35f, 0), V(1, 0.7f, 0.42f), "#8C939C", "Metal").Shiny(0.5f, 0.4f).Named("Unit"); b.S("Cylinder", V(-0.16f, 0.37f, 0.205f), V(0.54f, 0.03f, 0.54f), Ink, "Plain", V(90, 0, 0)).Ghost().Named("Fan"); b.S("Gear", V(-0.16f, 0.37f, 0.215f), V(0.46f, 0.46f, 0.02f), Slab).Ghost().Named("Blades"); b.S("Cube", V(0.34f, 0.5f, 0.215f), V(0.12f, 0.03f, 0.01f), Lime).Glow(2).Ghost().Named("Light"); });
            Piece(NeonCategory, "Fire escape", b =>
            {
                foreach (var y in At(3.2f, 6.3f)) { b.S("Cube", V(0, y, 0), V(3, 0.07f, 1.1f), Slab, "Metal").Shiny(0.5f, 0.6f).Named("Landing"); b.S("Railing", V(0, y + 0.5f, 0.52f), V(3, 0.95f, 0.05f), Iron).Shiny(0.5f, 0.6f).Named("Railing"); foreach (var s in Both) b.S("Railing", V(1.48f * s, y + 0.5f, 0), V(1.05f, 0.95f, 0.05f), Iron, "Plain", V(0, 90, 0)).Shiny(0.5f, 0.6f).Named("Railing"); }
                b.S("Ladder", V(-0.9f, 1.62f, 0.42f), V(0.5f, 3.2f, 0.07f), Iron).Shiny(0.5f, 0.6f).Named("Ladder"); b.S("Ladder", V(0.9f, 4.75f, 0), V(0.5f, 3.1f, 0.07f), Iron, "Plain", V(-12, 0, 0)).Shiny(0.5f, 0.6f).Named("Ladder");
            });
            Piece(NeonCategory, "Steam vent", b => { b.S("Cube", V(0, 0.015f, 0), V(0.9f, 0.03f, 0.6f), Iron, "Metal").Shiny(0.6f, 0.7f).Named("Grate"); for (int i = 0; i < 4; i++) b.S("Cube", V(-0.3f + i * 0.2f, 0.032f, 0), V(0.07f, 0.006f, 0.5f), Ink).Ghost().Named("Slot"); var steam = Make.Effect("Smoke", V(0, 0.1f, 0), 0.8f); steam.name = "Steam"; steam.effect.color = C("#D8DCE850"); b.Add(steam); });
            Piece(NeonCategory, "Trash bags", b => { foreach (var (x, z, r, y) in new[] { (0f, 0f, 0.62f, 20f), (0.52f, 0.1f, 0.5f, 70f), (0.2f, 0.42f, 0.44f, 140f) }) b.S("Teardrop", V(x, r * 0.42f, z), V(r, r * 0.9f, r), "#15171C", "Plain", V(0, y, 0)).Shiny(0.8f).Named("Bag"); });
            Piece(NeonCategory, "Neon arcade cabinet", b => Cabinet(b, Violet, Cyan, "PLAY"));
            Piece(NeonCategory, "Robot arm chair", b =>
            {
                b.S("Cylinder", V(0, 0.05f, 0), V(0.9f, 0.1f, 0.9f), Slab, "Metal").Shiny(0.7f, 0.7f).Named("Base"); b.S("Cylinder", V(0, 0.28f, 0), V(0.2f, 0.4f, 0.2f), Steel).Shiny(0.8f, 0.8f).Named("Post"); b.S("Rounded cube", V(0, 0.55f, 0.05f), V(0.62f, 0.16f, 0.7f), "#2B3240", "Fabric").Shiny(0.6f).Named("Seat"); b.S("Rounded cube", V(0, 0.95f, -0.46f), V(0.6f, 0.9f, 0.14f), "#2B3240", "Fabric", V(-28, 0, 0)).Shiny(0.6f).Named("Back");
                b.S("Rounded cube", V(0, 0.42f, 0.62f), V(0.54f, 0.12f, 0.66f), "#2B3240", "Fabric", V(28, 0, 0)).Shiny(0.6f).Named("Leg rest"); foreach (var s in Both) b.S("Rounded cube", V(0.38f * s, 0.74f, 0), V(0.12f, 0.08f, 0.6f), Steel).Shiny(0.8f, 0.8f).Named("Armrest"); b.S("Cylinder", V(0.62f, 1, -0.7f), V(0.16f, 2, 0.16f), Slab, "Metal").Shiny(0.7f, 0.7f).Named("Mast");
                foreach (var (y, far, c) in new[] { (1.95f, 0.05f, Cyan), (1.6f, 0.35f, Pink) }) { Vector3 a = V(0.62f, y, -0.7f), e = V(0.5f - far * 0.6f, y + 0.22f, -0.3f + far), t = V(0.12f, y - 0.42f, -0.1f + far); b.Rod("Rounded cylinder", a, e, 0.09f, "#E2E6EA").Shiny(0.8f, 0.3f).Named("Robot arm"); b.Rod("Rounded cylinder", e, t, 0.07f, "#E2E6EA").Shiny(0.8f, 0.3f).Named("Robot arm"); b.S("Cone", t - V(0, 0.05f, 0), V(0.05f, 0.14f, 0.05f), c, "Plain", V(180, 0, 0)).Glow(2.6f).Named("Tool"); }
            });
            Piece(NeonCategory, "Metal arm on show", b =>
            {
                b.S("Cylinder", V(0, 0.3f, 0), V(0.62f, 0.6f, 0.62f), Slab, "Metal").Shiny(0.7f, 0.6f).Named("Stand"); b.S("Cylinder", V(0, 0.61f, 0), V(0.5f, 0.03f, 0.5f), Cyan).Glow(2.4f).Ghost().Named("Light"); b.S("Cylinder", V(0, 1.2f, 0), V(0.58f, 1.2f, 0.58f), "#BFE8F030").Shiny(0.95f).Named("Glass"); b.S("Cylinder", V(0, 1.84f, 0), V(0.62f, 0.1f, 0.62f), Slab, "Metal").Shiny(0.7f, 0.6f).Named("Lid");
                b.Rod("Rounded cylinder", V(0.03f, 0.68f, 0), V(-0.03f, 1.05f, 0), 0.13f, "#D9DEE4").Shiny(0.85f, 0.7f).Named("Upper arm"); b.S("Sphere", V(-0.03f, 1.09f, 0), V(0.13f, 0.13f, 0.13f), Pink).Glow(1.4f).Named("Elbow"); b.Rod("Rounded cylinder", V(-0.03f, 1.12f, 0), V(0.04f, 1.43f, 0), 0.1f, "#D9DEE4").Shiny(0.85f, 0.7f).Named("Forearm"); b.S("Rounded cube", V(0.05f, 1.5f, 0), V(0.11f, 0.13f, 0.05f), "#D9DEE4").Shiny(0.85f, 0.7f).Named("Hand");
                for (int i = 0; i < 3; i++) b.Rod("Rounded cylinder", V(0.015f + i * 0.036f, 1.55f, 0), V(0.005f + i * 0.05f, 1.67f, 0.01f), 0.028f, "#D9DEE4").Shiny(0.85f, 0.7f).Named("Finger");
            });
            Piece(NeonCategory, "Bowl of noodles", b => { b.S("Bowl", V(0, 0.055f, 0), V(0.24f, 0.11f, 0.24f), "#C2263A").Shiny(0.8f).Named("Bowl"); b.S("Cylinder", V(0, 0.088f, 0), V(0.205f, 0.01f, 0.205f), "#D9943E").Shiny(0.8f).Ghost().Named("Broth"); b.S("Donut", V(-0.02f, 0.096f, 0.01f), V(0.13f, 0.03f, 0.13f), "#F2DFA6").Ghost().Named("Noodles"); b.S("Egg", V(0.055f, 0.1f, -0.03f), V(0.05f, 0.05f, 0.05f), "#FBF6EA").Ghost().Named("Egg"); foreach (var s in Both) b.Rod("Cylinder", V(0.02f + 0.012f * s, 0.1f, 0.02f), V(0.13f + 0.02f * s, 0.19f, 0.1f), 0.008f, DarkWood).Ghost().Named("Chopstick"); b.Wisp(V(0, 0.11f, 0), 0.8f); });

            Piece("Buildings", "Neon skyline", b =>
            {
                // The city beyond a street that runs along X. The middle is left free, 64 by 32 metres. The street goes on for 200 metres each way, to drive on.
                var r = new System.Random(77); float Between(float a, float z) => a + (z - a) * (float)r.NextDouble();
                string[] light = { "#FF7AC0", "#6FE6F2", "#9B8CFF", "#FFC07A", "#7FA8FF" };
                b.S("Cube", V(0, -0.11f, 0), V(440, 0.2f, 440), "#14161D", "Concrete").Tiling(8).Shiny(0.8f).Named("Ground");
                foreach (var s in Both) { b.S("Cube", V(118 * s, 0.03f, 0), V(172, 0.06f, Kerb * 2), "#1B1E26", "Concrete").Shiny(0.92f).Named("Road"); foreach (var z in Both) b.S("Cube", V(118 * s, 0.12f, (Kerb + 0.1f) * z), V(172, 0.05f, 0.1f), z * s > 0 ? Pink : Cyan).Glow(2).Ghost().Named("Kerb light"); }
                // Only the towers along the street are solid: people find their way around everything solid, and that takes longer the further it reaches.
                int n = 0; SceneObject Tower(float x, float z, float w, float d, float tall) => b.S(n++ % 3 == 1 ? "Cube" : "Stepped tower", V(x, tall / 2, z), V(w, tall, d), light[r.Next(light.Length)], "Window lights").Glow(Between(0.6f, 1.2f)).Tiling(Between(16, 30)).Shiny(0.6f).Named("Tower");
                foreach (var s in Both) foreach (var side in Both) for (int i = 0; i < 5; i++) { float w = Between(20, 26), d = Between(16, 24); Tower((44 + i * 29) * s, (Fronts + d / 2) * side, w, d, Between(22, 60) + i * 11); }
                foreach (var side in Both) { for (int i = 0; i < 4; i++) Tower(-39 + i * 26 + Between(-3, 3), (30 + Between(0, 8)) * side, Between(16, 22), 18, Between(38, 82)).Ghost(); for (int i = 0; i < 4; i++) Tower(-90 + i * 60 + Between(-10, 10), Between(76, 110) * side, 30, 30, Between(90, 170)).Ghost(); }
                foreach (var (x, z, tall, c) in new[] { (33.2f, -8.6f, 14f, Cyan), (-33.2f, 8.6f, 18f, Pink), (60.5f, 6.8f, 16f, Amber), (-61, -6.8f, 20f, Violet), (90, -6.8f, 26f, Pink), (-91, 6.8f, 24f, Cyan) }) b.S("Cube", V(x, 8 + tall / 2, z), V(0.5f, tall, 1.6f), c).Glow(2.4f).Ghost().Named("Far sign");
            });
        }

        static void Cabinet(B b, string body, string screen, string title)
        {
            b.S("Cube", V(0, 0.45f, 0), V(0.74f, 0.9f, 0.7f), Ink).Shiny(0.6f).Named("Cabinet"); b.S("Cube", V(0, 1.42f, -0.14f), V(0.74f, 1.04f, 0.42f), Ink).Shiny(0.6f).Named("Cabinet"); foreach (var s in Both) b.S("Cube", V(0.375f * s, 0.97f, 0.075f), V(0.02f, 1.94f, 0.03f), body).Glow(2.4f).Ghost().Named("Light strip");
            b.S("Cube", V(0, 1.32f, 0.075f), V(0.6f, 0.46f, 0.02f), screen, "Window lights").Glow(3).Tiling(0.5f).Ghost().Named("Screen"); b.S("Cube", V(0, 0.93f, 0.17f), V(0.72f, 0.05f, 0.4f), Slab, "Plain", V(12, 0, 0)).Named("Controls"); foreach (var (x, c) in new[] { (-0.18f, Pink), (0.16f, Lime) }) b.S("Sphere", V(x, 0.99f, 0.18f), V(0.06f, 0.06f, 0.06f), c).Glow(1.6f).Ghost().Named("Button");
            b.S("Cube", V(0, 1.76f, 0.1f), V(0.72f, 0.24f, 0.1f), body).Glow(1.7f).Named("Title"); b.Words(title, V(0, 1.76f, 0.155f), 0.15f, "#FFFFFF");
        }
    }
}
