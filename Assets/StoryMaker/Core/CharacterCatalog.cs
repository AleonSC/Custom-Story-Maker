using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    public sealed class SliderInfo { public string key, label, tab; }
    public sealed class StyleInfo { public string key, label, tab, color; public string[] options; }

    /// <summary>Everything that can be customised on a character. The creator screen is generated from these lists.</summary>
    public static class CharacterCatalog
    {
        public static readonly string[] Tabs = { "Body", "Face", "Hair", "Clothes", "Parts" };

        // All sliders run from -1 to 1, with 0 = the base body.
        public static readonly SliderInfo[] Sliders =
        {
            S("Body", "height", "Height"), S("Body", "build", "Weight"), S("Body", "muscle", "Muscle"), S("Body", "belly", "Belly"),
            S("Body", "shoulders", "Shoulders"), S("Body", "chest", "Chest"), S("Body", "waist", "Waist"), S("Body", "hips", "Hips"),
            S("Body", "armLength", "Arm length"), S("Body", "armSize", "Arm size"), S("Body", "legLength", "Leg length"), S("Body", "legSize", "Leg size"),
            S("Body", "handSize", "Hand size"), S("Body", "footSize", "Foot size"), S("Body", "neckLength", "Neck length"), S("Body", "neckSize", "Neck size"), S("Body", "headSize", "Head size"),

            S("Face", "faceWidth", "Face width"), S("Face", "jaw", "Jaw width"), S("Face", "chin", "Chin"), S("Face", "cheeks", "Cheeks"),
            S("Face", "eyeSize", "Eye size"), S("Face", "eyeSpacing", "Eye spacing"), S("Face", "eyeHeight", "Eye height"), S("Face", "eyeTilt", "Eye tilt"), S("Face", "lashes", "Lashes"),
            S("Face", "browHeight", "Brow height"), S("Face", "browSize", "Brow thickness"), S("Face", "browAngle", "Brow angle"),
            S("Face", "noseSize", "Nose size"), S("Face", "noseWidth", "Nose width"), S("Face", "noseLength", "Nose length"), S("Face", "noseHeight", "Nose height"),
            S("Face", "mouthWidth", "Mouth width"), S("Face", "mouthHeight", "Mouth height"), S("Face", "lips", "Lip fullness"),
            S("Face", "earSize", "Ear size"), S("Face", "earPoint", "Pointy ears"),

            S("Hair", "hairVolume", "Hair volume"), S("Hair", "hairLength", "Hair length"),
            S("Clothes", "sleeves", "Sleeve length"), S("Clothes", "hem", "Top length"), S("Clothes", "legs", "Bottoms length"), S("Clothes", "fit", "Looseness"),
        };

        public static readonly StyleInfo[] Styles =
        {
            St("Hair", "hair", "Hairstyle", "hair", "Short", "Buzz cut", "Side part", "Spiky", "Mohawk", "Curly", "Afro", "Bob", "Long", "Wavy", "Ponytail", "Pigtails", "Bun", "Bald"),
            St("Hair", "beard", "Facial hair", "hair", "None", "Moustache", "Goatee", "Full beard", "Long beard"),
            St("Clothes", "top", "Top", "top", "T-shirt", "Long sleeve", "Tank top", "Hoodie", "Jacket", "Coat", "Dress", "Robe", "None"),
            St("Clothes", "bottom", "Bottoms", "bottom", "Trousers", "Shorts", "Skirt", "Long skirt", "None"),
            St("Clothes", "shoes", "Shoes", "shoes", "Shoes", "Boots", "Barefoot"),
            St("Clothes", "hat", "Hat", "hat", "None", "Cap", "Beanie", "Top hat", "Cowboy hat", "Witch hat", "Crown", "Headband", "Space helmet"),
            St("Clothes", "glasses", "Glasses", "glasses", "None", "Glasses", "Sunglasses", "Eyepatch"),
        };

        public static readonly (string key, string label, string tab)[] Colors =
        {
            ("skin", "Skin", "Body"), ("eyes", "Eyes", "Face"), ("lips", "Lips", "Face"), ("hair", "Hair", "Hair"),
            ("top", "Top", "Clothes"), ("trim", "Undershirt / trim", "Clothes"), ("bottom", "Bottoms", "Clothes"), ("shoes", "Shoes", "Clothes"), ("hat", "Hat", "Clothes"), ("glasses", "Glasses", "Clothes"),
        };

        public static readonly string[] SkinTones = { "#FBE3D3", "#F3CDB2", "#E8B894", "#D9A07A", "#C0835A", "#A0683F", "#7E4C2C", "#5B3520", "#3E2417", "#8FBF7F", "#7FA8D9", "#B79AD9" };
        public static readonly string[] HairTones = { "#1C1614", "#3B2417", "#5E3A1F", "#8A5A2B", "#B98545", "#E0BE7A", "#F2E3B8", "#A63E1E", "#8C8C90", "#E9E9EC", "#D94F8A", "#3E7BD6", "#3FA66B", "#7B4FC4" };

        static SliderInfo S(string tab, string key, string label) => new SliderInfo { tab = tab, key = key, label = label };
        static StyleInfo St(string tab, string key, string label, string color, params string[] options) => new StyleInfo { tab = tab, key = key, label = label, color = color, options = options };

        public static float Slider(CharacterDef c, string key) => c.sliders.TryGetValue(key, out var v) ? Mathf.Clamp(v, -1.5f, 1.5f) : 0f;
        public static string Style(CharacterDef c, string key)
        {
            var info = Array.Find(Styles, s => s.key == key);
            return c.styles.TryGetValue(key, out var v) && Array.IndexOf(info.options, v) >= 0 ? v : info.options[0];
        }

        /// <summary>Whether a style, clothing colour or clothing slider shows on this character. Dresses and robes hide what's under them.</summary>
        public static bool Wears(CharacterDef c, string key)
        {
            string top = Style(c, "top");
            switch (key)
            {
                case "trim": return top == "Jacket" || top == "Coat" || top == "Hoodie";
                case "bottom": return top != "Dress" && top != "Robe" && Style(c, "bottom") != "None";
                case "shoes": return Style(c, "shoes") != "Barefoot";
                case "sleeves": case "hem": return top != "None";
                case "legs": return Wears(c, "bottom");
                case "fit": return top != "None" || Wears(c, "bottom");
                case "top": case "hat": case "glasses": case "beard": return Style(c, key) != "None";
                default: return true;
            }
        }

        /// <summary>Takes everything off, leaving the plain body to dress with shapes.</summary>
        public static void Undress(CharacterDef c) { c.styles["top"] = c.styles["bottom"] = c.styles["hat"] = "None"; c.styles["shoes"] = "Barefoot"; TakeOffPack(c); }

        const string SuitPart = "Space suit ";
        static void TakeOffPack(CharacterDef c) => c.parts.RemoveAll(p => p.name.StartsWith(SuitPart));

        /// <summary>A white suit, boots and helmet, with a life support pack made of shapes.</summary>
        public static void SpaceSuit(CharacterDef c)
        {
            c.styles["top"] = "Long sleeve"; c.styles["bottom"] = "Trousers"; c.styles["shoes"] = "Boots"; c.styles["hat"] = "Space helmet"; c.styles["glasses"] = "None";
            c.colors["top"] = c.colors["bottom"] = Hex.Parse("#E8EAEC"); c.colors["trim"] = Hex.Parse("#E8803A"); c.colors["shoes"] = Hex.Parse("#6F777F"); c.colors["hat"] = Hex.Parse("#F2F4F6");
            c.sliders["fit"] = 1;
            TakeOffPack(c);
            void Add(string name, string shape, string bone, Vector3 pos, Vector3 size, string color, float glow = 0, bool mirror = false, Vector3 rot = default)
            {
                var a = new AttachmentDef { name = SuitPart + name, shape = shape, bone = bone, pos = pos, scale = size, rot = rot, mirror = mirror };
                a.surface.color = Hex.Parse(color); a.surface.glow = glow; a.surface.smooth = 0.5f; c.parts.Add(a);
            }
            Add("pack", "Rounded cube", "Chest", new Vector3(0, 0.04f, -0.21f), new Vector3(0.34f, 0.48f, 0.17f), "#D5DADF");
            Add("pack stripe", "Cube", "Chest", new Vector3(0, 0.15f, -0.297f), new Vector3(0.26f, 0.03f, 0.006f), "#E8803A");
            Add("chest unit", "Rounded cube", "Chest", new Vector3(0, 0.02f, 0.15f), new Vector3(0.18f, 0.11f, 0.06f), "#8A939C");
            Add("glove", "Capsule", "Left hand", new Vector3(0, -0.075f, 0.005f), new Vector3(0.105f, 0.21f, 0.12f), "#6F777F", 0, true);
            Add("arm band", "Cylinder", "Left upper arm", new Vector3(0, -0.12f, 0), new Vector3(0.135f, 0.03f, 0.135f), "#E8803A", 0, true);
            Add("light", "Cube", "Chest", new Vector3(0.045f, 0.035f, 0.183f), new Vector3(0.03f, 0.02f, 0.006f), "#5FD7F0", 1.6f);
            Add("warning light", "Cube", "Chest", new Vector3(-0.045f, 0.035f, 0.183f), new Vector3(0.03f, 0.02f, 0.006f), "#E8463A", 1.6f);
        }

        public static Color Color(CharacterDef c, string key) => c.colors.TryGetValue(key, out var v) ? v : DefaultColor(key);

        static Color DefaultColor(string key)
        {
            switch (key)
            {
                case "skin": return Hex.Parse("#E8B894");
                case "eyes": return Hex.Parse("#5A7FA8");
                case "lips": return Hex.Parse("#C4806F");
                case "hair": return Hex.Parse("#3B2417");
                case "top": return Hex.Parse("#4E7CA8");
                case "trim": return Hex.Parse("#EDE8DE");
                case "bottom": return Hex.Parse("#3D4456");
                case "shoes": return Hex.Parse("#3A2E28");
                case "hat": return Hex.Parse("#8C3B3B");
                case "glasses": return Hex.Parse("#22242A");
                default: return UnityEngine.Color.gray;
            }
        }

        // ---- Starting points ----

        public static CharacterDef BaseMale(string name = "Base Male")
        {
            var c = new CharacterDef { name = name, body = "Male", voice = 0.8f };
            c.styles["hair"] = "Short"; c.styles["top"] = "T-shirt"; c.styles["bottom"] = "Trousers";
            return Fill(c);
        }

        public static CharacterDef BaseFemale(string name = "Base Female")
        {
            var c = new CharacterDef { name = name, body = "Female", voice = 1.25f };
            c.styles["hair"] = "Bob"; c.styles["top"] = "T-shirt"; c.styles["bottom"] = "Trousers";
            c.colors["hair"] = Hex.Parse("#5E3A1F"); c.colors["top"] = Hex.Parse("#A85D6B"); c.colors["eyes"] = Hex.Parse("#5F8A5B"); c.colors["lips"] = Hex.Parse("#C2675F");
            c.sliders["lashes"] = 0.6f;
            return Fill(c);
        }

        static CharacterDef Fill(CharacterDef c)
        {
            foreach (var x in Colors) if (!c.colors.ContainsKey(x.key)) c.colors[x.key] = DefaultColor(x.key);
            foreach (var s in Styles) if (!c.styles.ContainsKey(s.key)) c.styles[s.key] = s.options[0];
            return c;
        }

        /// <summary>Shuffles looks but keeps the name, base body and attached parts.</summary>
        public static void Randomise(CharacterDef c, System.Random rng)
        {
            float G() => (float)(rng.NextDouble() + rng.NextDouble() - 1.0);
            foreach (var s in Sliders) c.sliders[s.key] = (float)Math.Round(G() * (s.key == "height" || s.tab == "Clothes" || s.key == "headSize" ? 0.4f : 0.7f), 2);
            c.sliders["earPoint"] = 0; c.sliders["belly"] = Mathf.Max(0, c.sliders["belly"]);
            c.sliders["lashes"] = c.body == "Female" ? 0.6f : 0;
            string Pick(string[] a) => a[rng.Next(a.Length)];
            foreach (var s in Styles) c.styles[s.key] = Pick(s.options);
            if (c.body == "Female") c.styles["beard"] = "None";
            if (rng.NextDouble() < 0.6) c.styles["beard"] = "None";
            if (rng.NextDouble() < 0.7) c.styles["hat"] = "None";
            if (rng.NextDouble() < 0.7) c.styles["glasses"] = "None";
            if (c.styles["top"] == "None") c.styles["top"] = "T-shirt";
            if (c.styles["bottom"] == "None") c.styles["bottom"] = "Trousers";
            if (c.styles["shoes"] == "Barefoot") c.styles["shoes"] = "Shoes";
            c.colors["skin"] = Hex.Parse(SkinTones[rng.Next(9)]);
            c.colors["hair"] = Hex.Parse(HairTones[rng.Next(10)]);
            c.colors["lips"] = UnityEngine.Color.Lerp(c.colors["skin"], Hex.Parse("#A8403E"), 0.4f);
            c.colors["shoes"] = UnityEngine.Color.HSVToRGB((float)rng.NextDouble(), 0.3f * (float)rng.NextDouble(), 0.12f + 0.3f * (float)rng.NextDouble());
            foreach (var k in new[] { "top", "trim", "bottom", "hat" })
                c.colors[k] = UnityEngine.Color.HSVToRGB((float)rng.NextDouble(), 0.15f + 0.45f * (float)rng.NextDouble(), 0.2f + 0.65f * (float)rng.NextDouble());
            c.colors["eyes"] = UnityEngine.Color.HSVToRGB(0.06f + 0.55f * (float)rng.NextDouble(), 0.35f + 0.3f * (float)rng.NextDouble(), 0.3f + 0.35f * (float)rng.NextDouble());
        }
    }
}
