using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>High-rise living: a penthouse with a balcony, what goes in it, and the city around it.</summary>
    public static partial class SetPieces
    {
        const string RainGlass = "#C9DCE880", Dark = "#26292E", Brass = "#C9A15A", Linen = "#D8D3C8", Deck = "#7A5A40";

        sealed partial class B
        {
            /// <summary>A window from floor to ceiling, wet with rain, between two points on the floor.</summary>
            public void Glazing(Vector3 a, Vector3 b, float h, string frame = Dark)
            {
                float len = (b - a).magnitude; var mid = (a + b) / 2; var turn = V(0, Mathf.Abs(b.z - a.z) > Mathf.Abs(b.x - a.x) ? 90 : 0, 0);
                S("Cube", mid + V(0, h / 2, 0), V(len, h, 0.04f), RainGlass, "Raindrops", turn).Shiny(0.95f).Tiling(0.62f).Named("Window");
                foreach (var y in At(0.05f, h - 0.05f)) S("Cube", mid + V(0, y, 0), V(len, 0.1f, 0.12f), frame, "Plain", turn).Shiny(0.6f, 0.5f).Named("Window frame");
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.3f));
                for (int i = 0; i <= n; i++) S("Cube", Vector3.Lerp(a, b, i / (float)n) + V(0, h / 2, 0), V(0.07f, h, 0.13f), frame, "Plain", turn).Shiny(0.6f, 0.5f).Named("Window frame");
            }

            /// <summary>An inside wall with a doorway of a fixed width. A "Wall with door" shape stretches its hole along with the wall.</summary>
            public void Doorway(Vector2 a, Vector2 b, float from, float width, float h, string color)
            {
                var way = (b - a).normalized; Vector2 l = a + way * from, r = l + way * width; const float tall = 2.15f;
                Divide("Wall", a.x, a.y, l.x, l.y, h, color); Divide("Wall", r.x, r.y, b.x, b.y, h, color);
                S("Cube", V((l.x + r.x) / 2, Ground + (tall + h) / 2, (l.y + r.y) / 2), V(width, h - tall, 0.14f), color, "Plaster", V(0, Mathf.Abs(way.y) > 0.5f ? 90 : 0, 0)).Named("Wall");
                foreach (var e in new[] { l, r }) S("Cube", V(e.x, Ground + tall / 2, e.y), V(0.09f, tall, 0.19f), DarkWood, "Wood", V(0, Mathf.Abs(way.y) > 0.5f ? 90 : 0, 0)).Named("Door frame"); S("Cube", V((l.x + r.x) / 2, Ground + tall, (l.y + r.y) / 2), V(width + 0.09f, 0.09f, 0.18f), DarkWood, "Wood", V(0, Mathf.Abs(way.y) > 0.5f ? 90 : 0, 0)).Named("Door frame");
            }

            /// <summary>A glass balcony rail between two points on the floor.</summary>
            public void GlassRail(Vector3 a, Vector3 b, float h = 1.15f)
            {
                float len = (b - a).magnitude; var mid = (a + b) / 2; var turn = V(0, Mathf.Abs(b.z - a.z) > Mathf.Abs(b.x - a.x) ? 90 : 0, 0);
                S("Cube", mid + V(0, h / 2, 0), V(len, h - 0.1f, 0.03f), RainGlass, "Raindrops", turn).Shiny(0.95f).Tiling(0.62f).Named("Glass"); S("Cube", mid + V(0, h, 0), V(len + 0.06f, 0.05f, 0.08f), Steel, "Plain", turn).Shiny(0.8f, 0.8f).Named("Handrail");
                int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.1f));
                for (int i = 0; i <= n; i++) S("Cube", Vector3.Lerp(a, b, i / (float)n) + V(0, h / 2, 0), V(0.05f, h, 0.05f), Steel).Shiny(0.8f, 0.8f).Named("Post");
            }
        }

        static void AddCityParts()
        {
            Piece("Furniture", "Corner sofa", b =>
            {
                b.S("Rounded cube", V(0, 0.25f, 0), V(3, 0.3f, 0.95f), Linen, "Fabric"); b.S("Rounded cube", V(-1.02f, 0.25f, 0.9f), V(0.96f, 0.3f, 1), Linen, "Fabric"); b.S("Rounded cube", V(0, 0.62f, -0.37f), V(3, 0.56f, 0.24f), Linen, "Fabric"); foreach (var s in Both) b.S("Rounded cube", V(1.4f * s, 0.5f, s < 0 ? 0.45f : 0), V(0.22f, 0.44f, s < 0 ? 1.88f : 0.95f), Linen, "Fabric");
                b.S("Rounded cube", V(-0.83f, 0.45f, 0.5f), V(0.92f, 0.16f, 1.72f), "#E4E0D6", "Fabric"); foreach (var x in At(0.1f, 0.88f)) b.S("Rounded cube", V(x + 0.03f, 0.45f, 0.1f), V(0.8f, 0.16f, 0.76f), "#E4E0D6", "Fabric");
                foreach (var (x, c, a) in new[] { (-0.95f, "#3E5C76", 14f), (0.95f, "#B0764A", -10f), (0.62f, "#3E5C76", 12f) }) b.S("Rounded cube", V(x, 0.7f, -0.16f), V(0.44f, 0.42f, 0.14f), c, "Fabric", V(-16, a, 0)).Ghost();
                foreach (var x in At(-1.35f, 1.35f)) foreach (var z in At(-0.38f, x < 0 ? 1.28f : 0.38f)) b.S("Cylinder", V(x, 0.055f, z), V(0.05f, 0.11f, 0.05f), Dark);
            });
            Piece("Furniture", "Coffee table", b =>
            {
                b.S("Rounded cube", V(0, 0.4f, 0), V(1.3f, 0.04f, 0.75f), "#BFD8E29A").Shiny(0.95f); foreach (var s in Both) b.S("Frame", V(0.5f * s, 0.19f, 0), V(0.62f, 0.38f, 0.05f), Brass, "Plain", V(0, 90, 0)).Shiny(0.8f, 0.9f);
                b.S("Cube", V(-0.3f, 0.44f, 0.05f), V(0.34f, 0.04f, 0.25f), "#8E2F3A", "Plain", V(0, 12, 0)); b.S("Cube", V(-0.29f, 0.475f, 0.05f), V(0.28f, 0.03f, 0.21f), "#E9E2D2", "Plain", V(0, -6, 0)); b.S("Vase", V(0.32f, 0.55f, -0.08f), V(0.15f, 0.26f, 0.15f), "#2F4A5C").Shiny(0.85f);
            });
            Piece("Furniture", "Modern fireplace", b =>
            {
                // A chimney breast of dark stone with a long, low fire and a screen above it.
                b.S("Cube", V(0, 0.23f, 0), V(2.6f, 0.46f, 0.5f), "#4B4E54", "Marble").Shiny(0.7f); b.S("Cube", V(0, 1.95f, 0), V(2.6f, 1.9f, 0.5f), "#4B4E54", "Marble").Shiny(0.7f); foreach (var s in Both) b.S("Cube", V(1.12f * s, 0.73f, 0), V(0.36f, 0.54f, 0.5f), "#4B4E54", "Marble").Shiny(0.7f); b.S("Cube", V(0, 0.73f, -0.2f), V(1.9f, 0.54f, 0.08f), Black);
                b.S("Cube", V(0, 0.48f, 0.02f), V(1.7f, 0.04f, 0.2f), "#FF8A3A").Glow(2.2f).Ghost().Named("Embers"); foreach (var x in At(-0.55f, 0, 0.55f)) b.Add(Make.Effect("Fire", V(x, 0.49f, 0.02f), 0.34f)); b.Add(Make.Light(V(0, 0.75f, 0.5f), "#FF9A4A", 4, 6, "", 0.5f));
                b.S("Cube", V(0, 1.85f, 0.27f), V(1.9f, 1.08f, 0.05f), Black).Shiny(0.8f).Named("TV"); b.S("Cube", V(0, 1.85f, 0.297f), V(1.83f, 1.01f, 0.01f), "#16202B").Shiny(0.95f).Named("Screen");
            });
            Piece("Furniture", "Grand piano", b =>
            {
                const string black = "#141416";
                // The body has a straight side on the left and curves in on the right. The lid hinges on the straight side.
                void Outline(float y, float high, float grow, string color, string parent, float dx)
                {
                    var l = new List<SceneObject> { b.S("Cube", V(dx, y, 0.42f), V(1.5f + grow, high, 0.5f + grow), color, "Plain", default, parent), b.S("Cube", V(-0.2f + dx, y, -0.25f), V(1.1f + grow, high, 0.9f), color, "Plain", default, parent), b.S("Cylinder", V(0.33f + dx, y, 0.1f), V(0.84f + grow, high, 0.84f + grow), color, "Plain", default, parent), b.S("Cylinder", V(-0.2f + dx, y, -0.7f), V(1.1f + grow, high, 1.1f + grow), color, "Plain", default, parent) };
                    foreach (var o in l) o.Shiny(0.92f);
                }
                Outline(0.78f, 0.3f, 0, black, null, 0); Outline(0.935f, 0.012f, -0.1f, "#B98A3C", null, 0);
                var lid = b.Add(Make.Group("Lid", V(-0.76f, 0.95f, 0), V(0, 0, 32))); Outline(0.012f, 0.024f, 0.02f, black, lid.id, 0.76f); b.Rod("Cylinder", V(0.52f, 0.93f, 0.02f), V(0.36f, 1.62f, 0.02f), 0.025f, black);
                b.S("Cube", V(0, 0.68f, 0.78f), V(1.5f, 0.08f, 0.24f), black).Shiny(0.92f); foreach (var s in Both) b.S("Cube", V(0.71f * s, 0.77f, 0.78f), V(0.08f, 0.12f, 0.24f), black).Shiny(0.92f); b.S("Cube", V(0, 0.73f, 0.78f), V(1.32f, 0.03f, 0.2f), "#F7F5EE").Shiny(0.7f).Named("Keys"); for (int i = 0; i < 10; i++) b.S("Cube", V(-0.58f + i * 0.129f, 0.755f, 0.74f), V(0.05f, 0.03f, 0.12f), black).Ghost().Named("Black key");
                b.S("Cube", V(0, 1.05f, 0.5f), V(0.8f, 0.26f, 0.02f), black, "Plain", V(-18, 0, 0)).Shiny(0.92f).Named("Music stand"); foreach (var (x, z) in new[] { (-0.62f, 0.5f), (0.62f, 0.5f), (-0.2f, -0.85f) }) { b.S("Cut cone", V(x, 0.35f, z), V(0.13f, 0.6f, 0.13f), black, "Plain", V(180, 0, 0)).Shiny(0.92f); b.S("Sphere", V(x, 0.04f, z), V(0.08f, 0.08f, 0.08f), Brass).Shiny(0.8f, 0.9f); }
                b.S("Rounded cube", V(0, 0.48f, 1.35f), V(0.8f, 0.1f, 0.36f), "#2A2522", "Fabric").Named("Bench"); foreach (var x in Both) b.S("Cube", V(0.34f * x, 0.22f, 1.35f), V(0.06f, 0.44f, 0.3f), black).Shiny(0.9f);
            });
            Piece("Kitchen & bath", "Kitchen island", b =>
            {
                b.S("Cube", V(0, 0.05f, -0.1f), V(2.3f, 0.1f, 0.6f), Dark); b.S("Cube", V(0, 0.48f, -0.1f), V(2.4f, 0.78f, 0.66f), "#4A3A2E", "Wood"); b.S("Cube", V(0, 0.9f, 0), V(2.6f, 0.07f, 1), "#EFEDE8", "Marble").Shiny(0.8f); foreach (var s in Both) b.S("Cube", V(1.265f * s, 0.435f, 0), V(0.07f, 0.87f, 1), "#EFEDE8", "Marble").Shiny(0.8f);
                b.S("Bowl", V(0.55f, 0.99f, 0), V(0.42f, 0.13f, 0.42f), Brass).Shiny(0.7f, 0.8f); foreach (var (x, z, c) in new[] { (0.47f, 0.04f, "#C93A34"), (0.63f, 0.05f, "#7FA63A"), (0.55f, -0.08f, "#E8A23A") }) b.S("Sphere", V(x, 1.04f, z), V(0.13f, 0.13f, 0.13f), c).Shiny(0.5f).Ghost();
                b.S("Bottle", V(-0.6f, 1.09f, -0.12f), V(0.09f, 0.32f, 0.09f), "#23402E").Shiny(0.9f);
            });
            Piece("Furniture", "Sun lounger", b =>
            {
                b.S("Rounded cube", V(0, 0.3f, 0.3f), V(0.7f, 0.07f, 1.3f), DarkWood, "Wood"); b.S("Rounded cube", V(0, 0.37f, 0.3f), V(0.64f, 0.1f, 1.26f), "#E9E6DF", "Fabric"); b.S("Rounded cube", V(0, 0.56f, -0.62f), V(0.7f, 0.07f, 0.8f), DarkWood, "Wood", V(40, 0, 0)); b.S("Rounded cube", V(0, 0.62f, -0.57f), V(0.64f, 0.1f, 0.76f), "#E9E6DF", "Fabric", V(40, 0, 0)); b.S("Rounded cube", V(0, 0.82f, -0.75f), V(0.5f, 0.1f, 0.22f), "#3E5C76", "Fabric", V(40, 0, 0)).Ghost();
                foreach (var x in Both) foreach (var z in At(-0.6f, 0.85f)) b.S("Cube", V(0.3f * x, 0.14f, z), V(0.06f, 0.28f, 0.06f), DarkWood, "Wood");
            });
            Piece("Furniture", "Hot tub", b =>
            {
                foreach (var s in Both) { b.S("Cube", V(0, 0.4f, 0.98f * s), V(2.2f, 0.8f, 0.24f), Deck, "Planks"); b.S("Cube", V(0.98f * s, 0.4f, 0), V(0.24f, 0.8f, 1.72f), Deck, "Planks"); b.S("Cube", V(0, 0.83f, 0.96f * s), V(2.3f, 0.06f, 0.36f), "#E4E6E8").Shiny(0.7f); b.S("Cube", V(0.96f * s, 0.83f, 0), V(0.36f, 0.06f, 1.56f), "#E4E6E8").Shiny(0.7f); }
                b.S("Cube", V(0, 0.2f, 0), V(1.72f, 0.4f, 1.72f), "#D5EEF5").Glow(0.25f); b.S("Cube", V(0, 0.7f, 0), V(1.72f, 0.02f, 1.72f), "#4FC3E0B0", "Water").Glow(0.5f).Shiny(0.95f).Ghost().Named("Water"); b.Add(Make.Light(V(0, 1, 0), "#6FE0FF", 3, 5)); foreach (var i in At(0, 1)) b.S("Cube", V(0, 0.12f + 0.12f * i, 1.55f - 0.22f * i), V(0.9f, 0.24f + 0.24f * i, 0.24f), Deck, "Planks").Named("Step");
                var steam = Make.Effect("Smoke", V(0, 0.75f, 0), 0.7f); steam.name = "Steam"; steam.effect.color = C("#FFFFFF40"); b.Add(steam);
            });
            Piece("Structures", "Glass railing", b => b.GlassRail(V(-1, 0, 0), V(1, 0, 0)));
            Piece("Structures", "Balcony", b =>
            {
                // The back edge goes against a wall.
                b.S("Cube", V(0, 0.08f, 0), V(4, 0.16f, 1.8f), "#C9C6BE", "Concrete").Named("Floor"); b.S("Cube", V(0, 0.17f, 0), V(3.9f, 0.03f, 1.7f), Deck, "Planks").Named("Deck"); foreach (var x in At(-1.5f, 1.5f)) b.S("Wedge", V(x, -0.15f, -0.4f), V(0.2f, 0.3f, 1), "#C9C6BE", "Concrete", V(0, 0, 180)).Named("Bracket");
                b.GlassRail(V(-1.95f, 0.16f, 0.85f), V(1.95f, 0.16f, 0.85f)); foreach (var s in Both) b.GlassRail(V(1.95f * s, 0.16f, -0.9f), V(1.95f * s, 0.16f, 0.85f));
            });

            Piece("Buildings", "High-rise", b =>
            {
                b.S("Cube", V(0, 0.1f, 0.4f), V(19, 0.2f, 14), StoneCol, "Tiles"); b.S("Cube", V(0, 2.6f, 0), V(14.6f, 5, 9.4f), "#FFE2B0").Glow(0.7f).Shiny(0.9f).Named("Lobby"); foreach (var x in At(-7.6f, -3.8f, 3.8f, 7.6f)) foreach (var z in Both) b.S("Cube", V(x, 2.6f, 4.9f * z), V(0.7f, 5, 0.7f), "#8A8E94", "Concrete");
                b.S("Cube", V(0, 1.6f, 4.75f), V(3.2f, 2.8f, 0.12f), "#1E2A35").Shiny(0.95f).Named("Doors"); b.S("Cube", V(0, 1.6f, 4.83f), V(0.07f, 2.8f, 0.05f), Steel).Shiny(0.8f, 0.8f); b.S("Cube", V(0, 3.3f, 5.9f), V(5, 0.2f, 2.4f), Dark).Named("Canopy");
                b.S("Cube", V(0, 47, 0), V(15.6f, 84, 10.4f), "#FFE0AE", "Window lights").Glow(1.1f).Shiny(0.75f).Tiling(28).Named("Tower"); foreach (var x in Both) foreach (var z in Both) b.S("Cube", V(7.85f * x, 47, 5.25f * z), V(0.5f, 84.1f, 0.5f), "#6B7078", "Metal"); foreach (var y in At(5.1f, 33, 61, 89.5f)) b.S("Cube", V(0, y, 0), V(16.4f, 1, 11.2f), "#6B7078", "Concrete");
            });
            Piece("Buildings", "City skyline", b =>
            {
                // City blocks on a grid of streets, with room for a building of your own in the middle. All of it is too far off to walk on.
                const float block = 34; var r = new System.Random(20); float Between(float a, float z) => a + (z - a) * (float)r.NextDouble();
                string[] light = { "#FFC878", "#FFDCA0", "#C4D8FF", "#FFB65C", "#FFE8C4" };
                b.S("Cube", V(0, -0.12f, 0), V(420, 0.2f, 420), "#2B2E33", "Concrete").Tiling(8).Ghost().Named("Ground");
                for (int i = -4; i < 4; i++) foreach (var along in new[] { true, false }) { float at = (i + 0.5f) * block; b.S("Cube", along ? V(0, 0.05f, at) : V(at, 0.06f, 0), along ? V(420, 0.1f, 5) : V(5, 0.1f, 420), "#FFB45E", "Window lights").Glow(2).Tiling(26).Ghost().Named("Street lights"); }
                for (int x = -4; x <= 4; x++) for (int z = -4; z <= 4; z++)
                {
                    float away = Mathf.Sqrt(x * x + z * z);
                    if (away < 0.5f || away > 4.2f) continue;
                    float tall = away < 1.6f ? Between(16, 46) : away < 2.9f ? Between(44, 96) : 60 + 92 * Mathf.Pow((float)r.NextDouble(), 1.8f), w = Between(15, 25), d = Between(15, 25);
                    var at = V(x * block + Between(-2, 2), 0, z * block + Between(-2, 2)); string c = light[r.Next(light.Length)];
                    b.S(tall < 104 && (x + z) % 2 != 0 ? "Stepped tower" : "Cube", at + V(0, tall / 2, 0), V(w, tall, d), c, "Window lights").Glow(Between(0.8f, 1.5f)).Tiling(Between(28, 42)).Shiny(0.6f).Ghost().Named("Tower");
                    if (tall < 104) continue;
                    // The tallest get a mast with a red light.
                    b.S("Cut pyramid", at + V(0, tall + 4, 0), V(w * 0.7f, 8, d * 0.7f), "#50555D", "Concrete").Ghost().Named("Tower top"); if (r.Next(3) == 0) { b.S("Cylinder", at + V(0, tall + 16, 0), V(0.6f, 18, 0.6f), Iron).Ghost().Named("Mast"); b.S("Sphere", at + V(0, tall + 25, 0), V(1.8f, 1.8f, 1.8f), "#FF3B30").Glow(4).Ghost().Named("Warning light"); }
                }
            });
        }

        static void AddPenthouse()
        {
            Place("Penthouse", V(-1.3f, 0.1f, 0.3f), 356, e => { e.time = 18.6f; e.weather = "Storm"; e.clouds = 0.9f; e.ground = false; }, b =>
            {
                const float w = 15, d = 10, h = 3; const string wall = "#E6E2DA";
                b.S("Floor", V(0, 0.05f, 0), V(w, 0.1f, d), "#8A6A4E", "Planks").Shiny(0.55f).Named("Floor"); b.S("Wall", V(0, 1.6f, -4.9f), V(w, h, 0.2f), wall, "Plaster"); b.S("Wall", V(-7.4f, 1.6f, 0.1f), V(9.8f, h, 0.2f), wall, "Plaster", V(0, 90, 0));
                // Glass on two sides, with sliding doors out to the balcony.
                b.Glazing(V(7.44f, 0.1f, -4.8f), V(7.44f, 0.1f, 4.94f), h); b.Glazing(V(-7.5f, 0.1f, 4.94f), V(-3.6f, 0.1f, 4.94f), h); b.Glazing(V(-1.2f, 0.1f, 4.94f), V(7.38f, 0.1f, 4.94f), h); b.S("Cube", V(-2.4f, 2.85f, 4.94f), V(2.4f, 0.5f, 0.12f), Dark).Shiny(0.6f, 0.5f).Named("Window frame");
                foreach (var s in Both) { var door = b.Add(Make.Group(s < 0 ? "Left door" : "Right door", V(-2.4f + 1.72f * s, 1.35f, 5.05f))); b.S("Cube", V(0, 0, 0), V(1.2f, 2.46f, 0.03f), RainGlass, "Raindrops", default, door.id).Shiny(0.95f).Tiling(0.62f); b.S("Frame", V(0, 0, 0), V(1.2f, 2.48f, 0.05f), Dark, "Plain", default, door.id).Shiny(0.6f, 0.5f); }

                // Living room on the left, bedroom and bathroom on the right.
                b.Doorway(new Vector2(2.6f, -0.5f), new Vector2(2.6f, 4.86f), 0.55f, 1.1f, h, wall); b.Divide("Wall", 2.6f, -4.8f, 2.6f, -0.5f, h, wall); b.Doorway(new Vector2(2.67f, -0.5f), new Vector2(7.38f, -0.5f), 0.3f, 1.05f, h, wall);
                b.P("Elevator", 1.45f, 0.1f, -3.05f); foreach (var o in b.list) if (o.text != null) o.text.text = "PH"; b.Divide("Wall", 0.34f, -4.8f, 0.34f, -2.96f, h, wall); b.S("Cube", V(1.45f, 2.9f, -3.03f), V(2.16f, 0.4f, 0.16f), wall, "Plaster").Named("Wall");
                b.P("Modern fireplace", -7.05f, 0.1f, 1.7f, 90); b.S("Rounded square", V(-4.5f, 0.108f, 1.7f), V(3.4f, 4, 0.016f), "#6E7780", "Carpet", V(90, 0, 0)).Ghost().Named("Rug"); b.P("Corner sofa", -2.9f, 0.1f, 1.5f, -90); b.P("Coffee table", -4.7f, 0.1f, 1.7f, 90); b.P("Floor lamp", -6.9f, 0.1f, 3.9f); b.P("Potted plant", -6.9f, 0.1f, -0.5f); b.P("Grand piano", 0.9f, 0.1f, 3.1f, 200);
                b.P("Fridge", -6.8f, 0.1f, -4.35f); b.P("Kitchen sink", -5.4f, 0.1f, -4.47f); b.P("Stove", -4.1f, 0.1f, -4.47f); b.S("Cube", V(-2.75f, 0.5f, -4.47f), V(2, 0.8f, 0.6f), "#E4DFD3").Named("Counter"); b.S("Cube", V(-2.75f, 0.925f, -4.47f), V(2, 0.05f, 0.64f), "#4A4744", "Marble").Shiny(0.7f).Named("Worktop"); b.P("Coffee machine", -2.3f, 0.95f, -4.5f);
                b.S("Cube", V(-2.75f, 2.1f, -4.62f), V(2, 0.8f, 0.36f), "#4A3A2E", "Wood").Named("Cupboard"); b.S("Cube", V(-2.75f, 1.68f, -4.6f), V(1.9f, 0.03f, 0.1f), "#FFE6C0").Glow(2).Ghost().Named("Strip light"); b.P("Kitchen island", -4.4f, 0.1f, -2.3f); foreach (var x in At(-5.2f, -4.4f, -3.6f)) b.P("Bar stool", x, 0.1f, -1.55f); b.Picture(-0.95f, 1.9f, -4.78f, 0, 1.5f, 1, "#3E5C76", "Marble");
                // Bedroom
                b.S("Rounded square", V(5.7f, 0.108f, 1.6f), V(3.4f, 2.8f, 0.016f), "#8D8478", "Carpet", V(90, 0, 0)).Ghost().Named("Rug"); b.P("Bed", 5.7f, 0.1f, 0.95f).scale = V(1.25f, 1, 1.2f); foreach (var s in Both) { b.P("Drawers", 5.7f + 1.28f * s, 0.1f, -0.15f).scale = V(0.5f, 0.6f, 0.85f); }
                b.P("Wardrobe", 3.02f, 0.1f, 3, 90); b.P("Armchair", 6.5f, 0.1f, 3.9f, -145); b.P("Floor lamp", 3, 0.1f, 4.4f);
                // Bathroom, with a bath by the window.
                b.S("Cube", V(5.02f, 0.11f, -2.68f), V(4.7f, 0.02f, 4.22f), "#DADDE0", "Tiles").Shiny(0.7f).Named("Bathroom floor"); b.P("Bathtub", 6.6f, 0.12f, -2.7f); b.P("Toilet", 3.2f, 0.12f, -4.35f); foreach (var x in At(4.4f, 5.4f)) b.P("Bathroom sink", x, 0.12f, -4.55f); b.P("Potted plant", 6.9f, 0.12f, -4.3f);

                // Balcony
                b.S("Cube", V(0, 0.04f, 7.1f), V(w, 0.12f, 4.2f), Deck, "Planks").Shiny(0.85f).Named("Balcony"); b.S("Cube", V(0, -0.12f, 7.05f), V(w + 0.1f, 0.22f, 4.3f), "#8A8E94", "Concrete").Named("Balcony slab"); b.GlassRail(V(-7.42f, 0.1f, 9.1f), V(7.42f, 0.1f, 9.1f)); foreach (var s in Both) b.GlassRail(V(7.42f * s, 0.1f, 5.06f), V(7.42f * s, 0.1f, 9.1f));
                b.P("Sun lounger", -5.9f, 0.1f, 7.5f); b.P("Sun lounger", -4.6f, 0.1f, 7.5f); b.P("Hot tub", 5.7f, 0.1f, 7.5f, -90); b.P("Round table", 1.2f, 0.1f, 7.3f); b.P("Stool", 0.4f, 0.1f, 7.8f); b.P("Stool", 2, 0.1f, 7.8f);
                foreach (var x in At(-6.85f, 3)) { b.S("Cube", V(x, 0.35f, 5.5f), V(0.9f, 0.5f, 0.5f), Dark).Named("Planter"); b.P("Bush", x, 0.5f, 5.5f).scale = V(0.55f, 0.55f, 0.45f); }
                foreach (var x in At(-4.2f, -0.6f, 3.6f)) { b.S("Cylinder", V(x, 2.3f, 5.08f), V(0.12f, 0.34f, 0.12f), "#FFDFA8").Glow(2.4f).Ghost().Named("Wall lamp"); b.Add(Make.Light(V(x, 2.3f, 5.5f), "#FFD29A", 2.4f, 6)); }

                // The roof reaches out over the first step of the balcony.
                var roof = b.FlatRoof(w, d, h + 0.1f, "#DAD8D2", "Plaster"); b.S("Cube", V(0, 0.12f, 5.75f), V(w + 0.2f, 0.24f, 1.3f), "#DAD8D2", "Plaster", default, roof); b.S("Cube", V(-3.4f, 0.8f, -2.6f), V(3, 1.2f, 2), "#7A7F86", "Metal", default, roof); b.S("Cylinder", V(3, 1.8f, -3), V(0.12f, 3.4f, 0.12f), Steel, "Plain", default, roof).Named("Aerial");
                foreach (var (x, z, p) in new[] { (-4.4f, -2.4f, 4f), (-4.7f, 1.7f, 2.5f), (0.4f, -1.2f, 3f), (0.6f, 2.9f, 2.5f), (5.2f, 2.2f, 2.5f), (4.9f, -2.7f, 3.5f) }) { b.S("Cylinder", V(x, -0.02f, z), V(0.5f, 0.05f, 0.5f), "#FFE6C0", "Plain", default, roof).Glow(2).Ghost().Named("Ceiling light"); b.Add(Make.Light(V(x, h - 0.45f, z), "#FFDCAE", p, 7)); }
            });
            // Ninety metres up: the rest of the building underneath, and the city around it.
            Places[Places.Count - 1].backdrop = new[] { ("High-rise", V(0, -90.02f, -0.3f)), ("City skyline", V(0, -90, 0)) };
        }
    }
}
