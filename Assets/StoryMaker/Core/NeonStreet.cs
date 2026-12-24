using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// A street in the rain at night, in a city of the future. Along it are a noodle bar, an arcade, a bar and a robot doctor to walk into,
    /// and an alley where someone leans on the wall and smokes. Cars drive past and fly over. The street runs along X.
    /// </summary>
    public static partial class SetPieces
    {
        static void AddNeonStreet()
        {
            Place("Neon street", V(0, Walk, -6.4f), 0, e =>
            {
                e.time = 23; e.weather = "Rain"; e.clouds = 0.95f; e.fog = 0.32f; e.fogColor = C("#E2B8FF"); e.skyTint = C("#B9A6FF"); e.groundPattern = "Concrete"; e.groundColor = C("#1B1D25"); e.music = "Mystery"; e.ambience = "Rain";
            }, b =>
            {
                // ---- The street, wet and shining ----
                for (int i = 0; i < 4; i++) b.S("Cube", V(-24 + i * 16, 0.03f, 0), V(16, 0.06f, Kerb * 2), "#1B1E26", "Concrete").Shiny(0.94f).Named("Road");
                foreach (var s in Both) { foreach (var x in Both) b.S("Cube", V(16 * x, Walk / 2, (Kerb + Fronts) / 2 * s), V(32, Walk, Fronts - Kerb), "#2B2F3A", "Tiles").Shiny(0.85f).Named("Sidewalk"); b.S("Cube", V(0, 0.12f, (Kerb - 0.02f) * s), V(64, 0.04f, 0.06f), s > 0 ? Pink : Cyan).Glow(2).Ghost().Named("Kerb light"); }
                foreach (var x in At(-28, -20, -12, -5.5f, 5.5f, 12, 20, 28)) b.Marking(x, 0, 3, 0.14f, 0.065f, "#C9B24A"); for (int i = 0; i < 6; i++) b.Marking(0, -3.75f + i * 1.5f, 3.4f, 0.6f, 0.065f, "#8F95A3");
                foreach (var (x, z, w, d, c) in new[] { (-16.5f, 3.3f, 7f, 2.6f, Amber), (-7, 3.3f, 7, 2.8f, Violet), (7.6f, 3.3f, 8, 2.8f, Pink), (-7.5f, -3.3f, 7, 2.6f, Cyan), (3, -3.3f, 6, 2.4f, Violet) }) b.Shine(x, 0.066f, z, w, d, c);

                // ---- Buildings: four to walk into, the rest shut ----
                b.Lot(-21, -12, 1, "#6B2F2A", "Planks", "#4A3A36", "Tiles", "#FFB27A", 13, true, true); b.Lot(-12, -2.1f, 1, "#241A44", "Plaster", "#34205C", "Carpet", "#A79AFF", 24, false, true); b.Lot(2.1f, 13, 1, "#2C2140", "Bricks", "#3A2922", "Planks", "#FF8AC8", 17, false, true); b.Lot(-12, -3, -1, "#274048", "Tiles", "#B4C2C6", "Tiles", "#7FE6F0", 20, true, true);
                b.Block(-32, -21, 1, "#2A2E38", "Stripes", "#7FA8FF", 26); b.Block(13, 32, 1, "#2D2A36", "Stripes", "#6FE6F2", 30); b.Block(-32, -12, -1, "#2A2E38", "Stripes", "#FF9AD0", 15); b.Block(-3, 9, -1, "#1F2230", "Hull panels", "#B9A6FF", 28); b.Block(9, 32, -1, "#2D2A36", "Stripes", "#FFC07A", 18);

                // ---- Noodle bar, open to the street ----
                b.S("Cube", V(-17.9f, 0.66f, 8.3f), V(5.6f, 1, 0.5f), DarkWood, "Planks").Named("Counter"); b.S("Cube", V(-17.9f, 1.19f, 8.15f), V(5.8f, 0.06f, 0.85f), "#8A4B2E", "Wood").Shiny(0.7f).Named("Counter top"); b.S("Cube", V(-17.9f, 1.13f, 7.72f), V(5.7f, 0.03f, 0.03f), Amber).Glow(2.6f).Ghost().Named("Neon tube");
                foreach (var x in At(-20.1f, -18.6f, -17.1f, -15.6f)) { b.S("Rounded cylinder", V(x, 0.84f, 7.1f), V(0.4f, 0.12f, 0.4f), Red).Shiny(0.6f).Named("Stool"); b.S("Cylinder", V(x, 0.48f, 7.1f), V(0.08f, 0.64f, 0.08f), Steel).Shiny(0.8f, 0.8f).Named("Stool leg"); b.S("Sphere", V(x + 0.6f, 2.32f, 6), V(0.36f, 0.4f, 0.36f), "#FF4A36").Glow(1.6f).Ghost().Named("Lantern"); }
                b.S("Cube", V(-17.9f, 2.62f, 6.75f), V(6.4f, 0.06f, 1.9f), "#A3222E", "Stripes", V(-9, 0, 0)).Named("Awning roof"); b.Add(Make.Light(V(-17.8f, 2.1f, 6.4f), "#FF7A4A", 7, 8));
                b.S("Cube", V(-18.2f, 0.61f, 10.8f), V(5, 0.9f, 0.7f), Steel, "Metal").Shiny(0.7f, 0.7f).Named("Stove"); b.S("Cube", V(-18.2f, 2.55f, 10.8f), V(5, 0.5f, 0.9f), Steel, "Metal").Shiny(0.7f, 0.7f).Named("Hood"); foreach (var x in At(-19.5f, -17.3f)) { b.S("Cylinder", V(x, 1.24f, 10.8f), V(0.5f, 0.36f, 0.5f), "#9AA2AA", "Metal").Shiny(0.8f, 0.8f).Named("Pot"); b.Add(Make.Effect("Smoke", V(x, 1.42f, 10.8f), 0.35f)).name = "Steam"; }
                b.Sign("RAMEN  UDON  GYOZA", V(-18.2f, 2.55f, 10.3f), 4.6f, 0.42f, 180, Amber, Red); b.P("Bowl of noodles", -18.6f, 1.22f, 8.1f, 30); b.Add(ReadyPeople.Make("Noodle cook", V(-17.4f, Walk, 9.4f), 180));
                foreach (var x in At(-19.2f, -15.6f)) { b.S("Rounded cube", V(x, 0.88f, 13.6f), V(1.5f, 0.06f, 0.8f), "#8A4B2E", "Wood").Shiny(0.6f).Named("Table"); b.S("Cylinder", V(x, 0.51f, 13.6f), V(0.1f, 0.7f, 0.1f), Iron).Named("Table leg"); foreach (var s in Both) b.S("Rounded cube", V(x, 0.38f, 13.6f + 0.8f * s), V(1.5f, 0.44f, 0.4f), Red, "Fabric").Shiny(0.5f).Named("Bench"); }
                b.Add(Make.Light(V(-17.5f, 2.9f, 9.4f), "#FFC98A", 8, 8)); b.Add(Make.Light(V(-17.2f, 2.9f, 13.6f), "#FFA06A", 6, 7));

                // ---- Arcade ----
                b.Panes(-12, -2.1f, 1, -7, 1.9f, Violet);
                void Cab(float x, float z, float yaw, string body, string screen, string title) { int from = b.list.Count; b.P("Neon arcade cabinet", x, Walk, z, yaw); for (int i = from; i < b.list.Count; i++) { var o = b.list[i]; if (o.text != null) o.text.text = title; if (o.name == "Light strip" || o.name == "Title") o.shape.surface.color = C(body); if (o.name == "Screen") o.shape.surface.color = C(screen); } }
                Cab(-10.6f, 15, 180, Pink, Cyan, "ASTRO"); Cab(-9.2f, 15, 180, Cyan, Lime, "SNAKE"); Cab(-7.8f, 15, 180, Violet, Amber, "RACER"); Cab(-6.4f, 15, 180, Lime, Pink, "DUEL");
                b.S("Cube", V(-3.4f, 0.61f, 14.3f), V(1.1f, 0.9f, 1.1f), Pink).Shiny(0.7f).Named("Claw machine"); b.S("Cube", V(-3.4f, 1.61f, 14.3f), V(1.06f, 1.1f, 1.06f), "#BFE8F030").Shiny(0.95f).Named("Glass"); b.S("Cube", V(-3.4f, 2.26f, 14.3f), V(1.1f, 0.2f, 1.1f), Amber).Glow(1.8f).Named("Claw machine"); b.Rod("Cylinder", V(-3.4f, 2.16f, 14.3f), V(-3.4f, 1.8f, 14.3f), 0.03f, Steel).Named("Claw"); foreach (var (x, z, c) in new[] { (-3.6f, 14.1f, Lime), (-3.2f, 14.2f, Violet), (-3.5f, 14.55f, "#FFD0E0") }) b.S("Sphere", V(x, 1.2f, z), V(0.32f, 0.3f, 0.32f), c, "Carpet").Named("Prize");
                b.Tube(Cyan, 0.05f, V(-11.6f, 3.3f, 8.6f), V(-9.3f, 3.3f, 13.8f), V(-7, 3.3f, 8.6f), V(-4.7f, 3.3f, 13.8f), V(-2.5f, 3.3f, 8.6f)); b.Sign("INSERT COIN", V(-8.5f, 2.75f, 15.32f), 3.6f, 0.6f, 180, Pink, Cyan); b.Add(Make.Light(V(-9.4f, 2.8f, 11.4f), Pink, 8, 8)); b.Add(Make.Light(V(-4.8f, 2.8f, 11.4f), Cyan, 7, 8));

                // ---- Bar, with a side door to the alley ----
                b.Panes(2.1f, 13, 1, 5.2f, 1.7f, Pink); foreach (var (z0, z1) in new[] { (7.6f, 12.2f), (13.4f, 15.6f) }) b.S("Cube", V(2.2f, Walk + Storey / 2, (z0 + z1) / 2), V(0.2f, Storey, z1 - z0), "#2C2140", "Bricks").Named("Side wall"); b.S("Cube", V(2.2f, 2.93f, 12.8f), V(0.2f, 1.06f, 1.2f), "#2C2140", "Bricks").Named("Side wall");
                b.S("Cube", V(10.9f, 0.7f, 11.6f), V(0.5f, 1.08f, 5), "#1D1628", "Hull panels").Shiny(0.7f).Named("Counter"); b.S("Cube", V(10.8f, 1.27f, 11.6f), V(0.85f, 0.06f, 5.2f), "#2A2233").Shiny(0.95f).Named("Counter top"); b.S("Cube", V(10.36f, 1.2f, 11.6f), V(0.03f, 0.03f, 5.1f), Cyan).Glow(2.8f).Ghost().Named("Neon tube");
                b.S("Cube", V(12.74f, 1.95f, 11.6f), V(0.06f, 1.5f, 4.6f), Violet).Glow(0.9f).Named("Lit wall"); foreach (var y in At(1.4f, 2.05f)) { b.S("Cube", V(12.56f, y, 11.6f), V(0.3f, 0.03f, 4.6f), Glass).Shiny(0.95f).Named("Shelf"); foreach (var s in Both) b.S("Row of bottles", V(12.56f, y + 0.18f, 11.6f + 1.15f * s), V(2.1f, 0.34f, 0.14f), s * (y - 1.7f) > 0 ? "#3FB58A" : "#C77A3A", "Plain", V(0, 90, 0)).Shiny(0.9f).Ghost().Named("Bottles"); }
                foreach (var z in At(9.8f, 11, 12.2f, 13.4f)) { b.S("Rounded cylinder", V(9.9f, 0.9f, z), V(0.42f, 0.12f, 0.42f), Violet).Shiny(0.6f).Named("Stool"); b.S("Cylinder", V(9.9f, 0.5f, z), V(0.08f, 0.7f, 0.08f), Steel).Shiny(0.8f, 0.8f).Named("Stool leg"); } foreach (var z in At(10.4f, 12.9f)) b.S("Goblet", V(10.75f, 1.4f, z), V(0.09f, 0.2f, 0.09f), z < 11 ? Pink : Lime).Shiny(0.9f).Glow(0.8f).Ghost().Named("Drink"); b.Add(ReadyPeople.Make("Bartender", V(11.8f, Walk, 11.3f), -90));
                foreach (var x in At(4.4f, 7.7f)) { b.S("Rounded cube", V(x, 0.4f, 15.05f), V(2.4f, 0.48f, 0.7f), "#5A1F4A", "Fabric").Shiny(0.6f).Named("Seat"); b.S("Rounded cube", V(x, 0.95f, 15.32f), V(2.4f, 0.75f, 0.18f), "#5A1F4A", "Fabric").Shiny(0.6f).Named("Seat back"); b.S("Cylinder", V(x, 0.8f, 14.1f), V(0.8f, 0.05f, 0.8f), Ink).Shiny(0.95f).Named("Table"); b.S("Cylinder", V(x, 0.46f, 14.1f), V(0.09f, 0.62f, 0.09f), Steel).Shiny(0.8f, 0.8f).Named("Table leg"); }
                b.P("Hologram koi", 6.4f, Walk, 11.2f); b.Sign("AFTERGLOW", V(6.05f, 2.6f, 15.32f), 4.4f, 0.8f, 180, Pink, Violet); b.Add(Make.Light(V(10.6f, 2.9f, 11.6f), "#B08CFF", 8, 8)); b.Add(Make.Light(V(5.6f, 2.9f, 13.6f), Pink, 7, 7));

                // ---- The robot doctor ----
                b.Panes(-12, -3, -1, -5, 1.7f, Cyan); b.P("Robot arm chair", -8, Walk, -12.4f, 20); b.P("Metal arm on show", -10.9f, Walk, -8.7f); b.S("Ring", V(-8, 2.7f, -12.1f), V(1, 0.4f, 1), "#E8FBFF").Glow(2.4f).Named("Lamp"); b.Rod("Cylinder", V(-8, 3.46f, -12.6f), V(-8, 2.72f, -12.58f), 0.05f, Steel).Named("Lamp arm");
                b.S("Cube", V(-4.2f, 0.66f, -12.2f), V(0.7f, 1, 2.6f), "#E2E8EA", "Hull panels").Shiny(0.7f).Named("Desk"); b.Display(V(-4.2f, 1.45f, -12.2f), 0.9f, 0.55f, V(0, -90, 0), Lime); foreach (var x in At(-10.2f, -6.6f)) b.Display(V(x, 1.9f, -15.34f), 1.5f, 1, default, x < -8 ? Cyan : Pink);
                foreach (var y in At(1.3f, 1.95f)) { b.S("Cube", V(-11.62f, y, -12.6f), V(0.4f, 0.04f, 3), Steel).Shiny(0.8f, 0.8f).Named("Shelf"); b.S("Row of boxes", V(-11.62f, y + 0.17f, -12.6f), V(2.8f, 0.3f, 0.3f), y < 1.5f ? "#5F7F94" : "#A8B4BC", "Plain", V(0, 90, 0)).Named("Spare parts"); } b.Add(Make.Light(V(-7.6f, 2.9f, -11.4f), "#C8F4FF", 9, 9));

                // ---- Fronts ----
                float sign = Fronts - 0.32f; b.Sign("NOODLES", V(-16.5f, 3.15f, sign), 5, 0.86f, 180, Amber, Red); b.Sign("ARCADE", V(-7, 3.15f, sign), 5, 0.86f, 180, Cyan, Pink); b.Sign("AFTERGLOW", V(7.6f, 3.15f, sign), 6, 0.86f, 180, Pink, Violet); b.Sign("CHROME DOC", V(-7.5f, 3.15f, -sign), 6, 0.86f, 0, Cyan, Lime); b.Sign("SLEEP BOX", V(3, 3.15f, -sign), 5.4f, 0.86f, 0, Violet, Pink);
                // Tall ones stick out over the sidewalk, to be read from both ends of the street.
                foreach (var (text, x, z, y, h, c, e) in new[] { ("RAMEN", -21.2f, 1, 7.4f, 5f, Amber, Red), ("GAME", -2.6f, 1, 7.6f, 4.4f, Lime, Violet), ("HOTEL", 8.8f, -1, 8, 5.4f, Pink, Cyan) }) { b.Sign(text, V(x, y, (Fronts - 0.65f) * z), 1, h, 90, c, e, true); var back = b.list[b.list.Count - 1]; b.Words(back.text.text, V(x - 0.075f, y, (Fronts - 0.65f) * z), back.text.size, c).rot = V(0, -90, 0); }
                b.S("Cube", V(18.5f, 8.5f, Fronts - 0.05f), V(9, 5, 0.3f), Ink).Named("Screen"); b.S("Cube", V(18.5f, 8.5f, Fronts - 0.22f), V(8.6f, 4.6f, 0.04f), "#7A1F6A", "Hull panels").Glow(0.9f).Ghost().Named("Advert"); b.S("Cylinder", V(20.6f, 8.9f, Fronts - 0.26f), V(2.8f, 0.04f, 2.8f), Amber, "Plain", V(90, 0, 0)).Glow(1.8f).Ghost().Named("Advert"); b.Words("LIVE\nTWICE", V(16.4f, 8.5f, Fronts - 0.3f), 1.2f, "#FFFFFF").rot = V(0, 180, 0); b.Add(Make.Light(V(18.5f, 7, 4.6f), Pink, 5, 12));
                b.S("Cube", V(3, 1.45f, -Fronts + 0.03f), V(2, 2.5f, 0.1f), "#CFC4FF").Glow(1.3f).Named("Hotel door"); foreach (var x in At(-1.4f, 0.4f, 5.6f, 7.4f)) b.S("Rounded square", V(x, 1.7f, -Fronts + 0.03f), V(1.2f, 1.1f, 0.1f), x < 1 ? Amber : Cyan).Glow(1.1f).Named("Capsule window");
                foreach (var (x, z, c) in new[] { (-26.5f, 1, Cyan), (17, 1, Pink), (26, 1, Lime), (-22, -1, Violet), (-16.5f, -1, Amber), (15, -1, Cyan), (25, -1, Pink) }) b.S("Cube", V(x, 2.95f, (Fronts - 0.28f) * z), V(4, 0.1f, 0.1f), c).Glow(2.4f).Ghost().Named("Neon tube");
                foreach (var (x, s) in new[] { (-25.5f, -1), (-10, 1), (13.4f, -1), (24.5f, 1) }) { b.S("Cylinder", V(x, 2.7f, (Kerb + 0.35f) * s), V(0.12f, 5.1f, 0.12f), Slab, "Metal").Shiny(0.6f, 0.6f).Named("Lamp post"); b.S("Cube", V(x, 5.25f, (Kerb - 0.4f) * s), V(0.16f, 0.08f, 1.8f), "#DDEBFF").Glow(2.6f).Named("Lamp"); b.Add(Make.Light(V(x, 4.9f, (Kerb - 0.7f) * s), "#A9C4FF", 5, 11)); }
                foreach (var (x, y0, y1) in new[] { (-20f, 7.5f, 9f), (-3.5f, 10, 8), (11, 7, 9.5f) }) { var mid = V(x + 0.6f, Mathf.Min(y0, y1) - 0.9f, 0); b.Rod("Cylinder", V(x, y0, -Fronts), mid, 0.05f, Ink).Ghost().Named("Cable"); b.Rod("Cylinder", mid, V(x + 1.4f, y1, Fronts), 0.05f, Ink).Ghost().Named("Cable"); }
                b.P("Puddle", 3.6f, Walk, 5.9f, 20); b.P("Puddle", -4.4f, Walk, -6.2f, 160);

                // ---- The alley ----
                b.S("Cube", V(0, Walk / 2, 14.1f), V(4.2f, Walk, 13), "#23262F", "Concrete").Shiny(0.9f).Named("Alley"); foreach (var s in Both) b.S("Cube", V(5.1f * s, 5.5f, 18.1f), V(6, 11, 5), "#33293A", "Bricks").Named("Back of a building"); foreach (var s in Both) b.S("Flat roof", V(5.1f * s, 11.4f, 18.1f), V(6.2f, 1, 5.2f), Slab, "Concrete").Named("Back roof"); b.S("Cube", V(0, 2.5f, 20.5f), V(4.2f, 5, 0.3f), "#3A2F3C", "Bricks").Named("End wall"); b.Words("WAKE UP", V(0.05f, 3.35f, 20.33f), 0.78f, Lime).rot = V(0, 180, 6);
                b.P("Fire escape", -1.54f, Walk, 11.7f, 90); b.P("Dumpster", 1.4f, Walk, 17.4f, -90); b.P("Trash bags", -1.5f, Walk, 19.4f, 40); b.P("Steam vent", 0.2f, Walk, 15.4f); b.P("Puddle", 0.4f, Walk, 9.4f, 75); b.P("Air conditioner", 1.88f, 3.9f, 9.6f, -90); b.P("Air conditioner", 1.88f, 5.1f, 11.2f, -90);
                foreach (var (x, z) in new[] { (-1.98f, 14.6f), (1.98f, 14.8f), (1.98f, 8.2f) }) b.Rod("Cylinder", V(x, Walk, z), V(x, 9, z), 0.16f, "#5A4A44", "Metal").Shiny(0.6f, 0.6f).Named("Pipe");
                b.Sign("BAR", V(2.02f, 2.95f, 12.8f), 1.5f, 0.62f, -90, Pink, Cyan); b.Add(Make.Light(V(1.2f, 2.7f, 12.8f), Pink, 6, 8, "", 0.1f)); foreach (var s in Both) b.S("Cube", V(2.08f, 1.26f, 12.8f + 0.62f * s), V(0.08f, 2.2f, 0.05f), Cyan).Glow(2.2f).Ghost().Named("Door frame");
                // Its walls: a back door, posters, wires, lit windows by the fire escape, and lanterns on a line across.
                b.S("Cube", V(-2.07f, 1.26f, 13.35f), V(0.08f, 2.2f, 1), "#5A4668", "Metal").Shiny(0.6f, 0.5f).Named("Back door"); b.S("Sphere", V(-2.01f, 1.2f, 13.72f), V(0.07f, 0.07f, 0.07f), Steel).Shiny(0.9f, 0.9f).Ghost().Named("Handle"); b.Sign("EXIT", V(-2.03f, 2.62f, 13.35f), 0.8f, 0.3f, 90, "#FF4A4A", "#FF4A4A");
                foreach (var (y, z, c, turn) in new[] { (1.75f, 8.15f, "#B01F5E", 2f), (1.62f, 8.84f, "#15707A", -3f), (2.62f, 8.5f, "#8A5A1C", 1f) }) b.S("Cube", V(-2.085f, y, z), V(0.02f, 0.86f, 0.6f), c, "Hull panels", V(turn, 0, 0)).Tiling(1.3f).Glow(0.12f).Ghost().Named("Poster"); b.Words("NO\nSLEEP", V(-2.07f, 1.75f, 8.15f), 0.2f, Ink).rot = V(0, 90, 2);
                b.S("Rounded cube", V(-2.01f, 1.55f, 9.45f), V(0.18f, 0.7f, 0.44f), "#6B7480", "Metal").Shiny(0.6f, 0.6f).Named("Fuse box"); b.Rod("Cylinder", V(-2.04f, 1.88f, 9.45f), V(-2.04f, 3.4f, 9.45f), 0.05f, Iron).Ghost().Named("Wire"); b.S("Cube", V(-2.0f, 1.66f, 9.6f), V(0.17f, 0.04f, 0.04f), Lime).Glow(3).Ghost().Named("Fuse light");
                foreach (var (x, y, z, c) in new[] { (-2.12f, 4.35f, 11, "#FFC98A"), (-2.12f, 4.35f, 12.4f, "#7DE6F2"), (-2.12f, 7.45f, 11.7f, "#FF9AD0"), (2.12f, 4.6f, 13.4f, "#FFC98A") }) { b.S("Cube", V(x, y, z), V(0.06f, 1.3f, 0.95f), c).Glow(0.8f).Ghost().Named("Lit window"); b.S("Window frame", V(x * 0.99f, y, z), V(1.1f, 1.45f, 0.14f), Slab, "Metal", V(0, 90, 0)).Ghost().Named("Window frame"); }
                b.S("Cube", V(2.05f, 2.35f, 10.3f), V(0.1f, 0.5f, 0.9f), Steel, "Stripes").Tiling(0.25f).Shiny(0.6f, 0.6f).Named("Air vent"); b.Words("GHOSTS\nWELCOME", V(2.08f, 1.9f, 15.75f), 0.27f, Violet).rot = V(0, -90, -4);
                foreach (var (y, z, c) in new[] { (4.5f, 8.7f, "#FF4A36"), (5.1f, 14.2f, Amber) }) { b.Rod("Cylinder", V(-2.1f, y, z), V(0, y - 0.35f, z + 0.1f), 0.03f, Ink).Ghost().Named("Line"); b.Rod("Cylinder", V(0, y - 0.35f, z + 0.1f), V(2.1f, y, z + 0.2f), 0.03f, Ink).Ghost().Named("Line"); foreach (var s in Both) b.S("Sphere", V(0.85f * s, y - 0.42f, z + 0.1f), V(0.32f, 0.36f, 0.32f), c).Glow(1.5f).Ghost().Named("Lantern"); }
                b.S("Cube", V(0.1f, Walk + 0.002f, 14), V(0.16f, 0.006f, 12.4f), Ink, "Metal").Shiny(0.9f, 0.6f).Ghost().Named("Drain"); b.Shine(-0.95f, Walk, 10.5f, 1.8f, 2.4f, "#FFC27A"); b.Shine(1.05f, Walk, 12.8f, 1.7f, 2.2f, Pink);
                // She leans on the wall under a lamp, out of the rain below the fire escape.
                b.S("Rounded cube", V(-1.97f, 2.75f, 10.6f), V(0.12f, 0.12f, 0.5f), "#FFD9A0").Glow(2.6f).Named("Wall lamp"); b.Add(Make.Light(V(-1.5f, 2.6f, 10.6f), "#FFC27A", 5, 6, "", 0.12f)); var she = ReadyPeople.Make("Nyx", V(-1.8f, Walk, 10.6f), 90); she.name = "Woman smoking"; b.Add(she);
                b.Butt(V(-1.2f, Walk, 10.2f), 40); b.Butt(V(-1.35f, Walk, 10.95f), 200);

                // ---- Traffic ----
                Drives(b.P("Neon car", -14, 0.06f, -1.7f, 90), -100, 128, 11).name = "Car driving by"; var other = b.P("Neon car", 24, 0.06f, 1.7f, -90); Drives(other, -90, 138, 13).name = "Car driving by"; int first = b.list.IndexOf(other); for (int i = first; i < b.list.Count; i++) { var o = b.list[i]; if (o.light != null) o.light.color = C(Amber); else if (o.shape != null && (o.name == "Light strip" || o.name == "Hubs" || o.name == "Underglow")) { float a = o.shape.surface.color.a; var c = C(Amber); c.a = a; o.shape.surface.color = c; } }
                b.P("Neon car", 10.5f, 0.06f, -3.5f, 90).name = "Parked car"; Drives(b.P("Flying car", -8, 12.5f, 1.6f, 90), -120, 140, 17, 0.5f).name = "Car flying by"; Drives(b.P("Flying car", 16, 16, -2, -90), -110, 150, 21, 0.6f).name = "Car flying by";
                var music = Make.Obj(ObjKind.Sound, "City hum", V(0, 3, 0)); music.sound = new SoundDef { sound = "City", volume = 0.35f, radius = 40 }; b.Add(music);
            });
            Places[Places.Count - 1].backdrop = new[] { ("Neon skyline", Vector3.zero) };
        }
    }
}
