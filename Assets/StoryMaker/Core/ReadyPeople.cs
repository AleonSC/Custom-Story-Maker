using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// People who come with a ready-made place, or can be added by themselves. An object asks for one with "@person:Nyx" as its design,
    /// and gets one of the story's own characters by that name when it is added.
    /// </summary>
    public static class ReadyPeople
    {
        public const string New = "@person:";
        static Color C(string hex) => Hex.Parse(hex);

        public static readonly (string name, string anim, Func<CharacterDef> make)[] All =
        {
            ("Nyx", Smoking.Leaning, () =>
            {
                var d = CharacterCatalog.BaseFemale("Nyx");
                Look(d, "Bob", "Coat", "Trousers", "Boots", "#C2185B", "#1B1D27", "#23252F", "#111217"); d.colors["lips"] = C("#7A1238"); d.colors["eyes"] = C("#3FE0E8"); d.colors["skin"] = C("#E3B596"); d.nameColor = C("#FF5CB0");
                d.sliders["height"] = 0.25f; d.sliders["legLength"] = 0.25f; d.sliders["lashes"] = 0.9f; d.sliders["cheeks"] = 0.2f; d.voice = 1.12f;
                Part(d, "Collar light", "Ring", "Neck", V(0, 0.030f, 0.006f), V(12, 0, 0), V(0.112f, 0.010f, 0.112f), "#29E6F0", 2.2f); d.colors["trim"] = C("#2C3340");
                Part(d, "Implant", "Rounded cube", "Head", V(0.0585f, 0.0800f, 0.0560f), V(0, -38, 0), V(0.008f, 0.007f, 0.024f), "#29E6F0", 2.4f);
                return d;
            }),
            ("Noodle cook", "Idle", () =>
            {
                var d = CharacterCatalog.BaseMale("Noodle cook");
                Look(d, "Bun", "T-shirt", "Trousers", "Shoes", "#1D1A1C", "#EDE7DA", "#2B2E38", "#17181C"); d.styles["hat"] = "Headband"; d.colors["hat"] = C("#D92B3A"); d.styles["beard"] = "Goatee"; d.colors["skin"] = C("#C98F63"); d.nameColor = C("#FFB45E");
                d.sliders["build"] = 0.3f; d.sliders["belly"] = 0.25f;
                Part(d, "Apron", "Rounded cube", "Hips", V(0, 0.02f, 0.182f), V(-4, 0, 0), V(0.34f, 0.42f, 0.012f), "#B3202E", 0);
                return d;
            }),
            ("Bartender", "Idle", () =>
            {
                var d = CharacterCatalog.BaseFemale("Bartender");
                Look(d, "Mohawk", "Tank top", "Trousers", "Boots", "#38E08C", "#2A1F3D", "#1C1D24", "#101114"); d.colors["skin"] = C("#8D5A3C"); d.colors["lips"] = C("#8A3B4A"); d.colors["eyes"] = C("#FFB03A"); d.nameColor = C("#38E08C"); d.sliders["muscle"] = 0.4f;
                Part(d, "Metal arm", "Rounded cylinder", "Left forearm", V(0, -0.12f, 0), default, V(0.085f, 0.24f, 0.085f), "#A8B0BC", 0).metallic = 0.9f; Part(d, "Arm light", "Ring", "Left forearm", V(0, -0.06f, 0), default, V(0.1f, 0.03f, 0.1f), "#38E08C", 2);
                return d;
            }),
            ("Pale woman", "Idle", () =>
            {
                // Too tall, too thin, arms too long, and eyes with nothing in them.
                var d = CharacterCatalog.BaseFemale("Pale woman");
                Look(d, "Long", "Robe", "None", "Barefoot", "#0E0D10", "#94938A", "#94938A", "#111111"); d.colors["skin"] = C("#A9B2B0"); d.colors["lips"] = C("#3A2A2E"); d.colors["eyes"] = C("#E8ECEC"); d.nameColor = C("#B9C8CC"); d.voice = 0.62f;
                foreach (var (key, value) in new[] { ("height", 0.9f), ("build", -0.9f), ("armLength", 1f), ("handSize", 0.7f), ("neckLength", 0.7f), ("neckSize", -0.5f), ("shoulders", -0.4f), ("chest", -0.9f), ("waist", -0.8f), ("hips", -0.9f), ("belly", -0.8f), ("legLength", 0.7f), ("armSize", -0.6f), ("fit", -0.7f), ("cheeks", -0.9f), ("jaw", -0.6f), ("eyeSize", 0.6f), ("mouthWidth", 0.8f), ("browSize", -1f), ("lashes", 0f), ("hairLength", 1f), ("hairVolume", 0.3f), ("sleeves", 0.6f) }) d.sliders[key] = value;
                foreach (var s in new[] { -1f, 1f })
                {
                    Part(d, "Hollow eye", "Sphere", "Head", V(0.033f * s, 0.106f, 0.079f), V(0, 14 * s, 0), V(0.05f, 0.04f, 0.028f), "#0B0808", 0).smooth = 0; Part(d, "Glint", "Sphere", "Head", V(0.032f * s, 0.104f, 0.0935f), default, V(0.007f, 0.007f, 0.003f), "#E8F2F2", 1.2f);
                    foreach (var (x, y, z, w, h, a) in new[] { (0.052f, 0.015f, 0.09f, 0.026f, 0.4f, 1f), (0.068f, -0.03f, 0.082f, 0.034f, 0.46f, 3f), (0.086f, -0.05f, 0.062f, 0.04f, 0.52f, 5f) }) Part(d, "Hair in her face", "Capsule", "Head", V(x * s, y, z), V(-3, 0, a * s), V(w, h, 0.024f), "#0E0D10", 0).smooth = 0.4f;
                }
                Part(d, "Long hair", "Dust sheet", "Chest", V(0, 0.02f, -0.095f), V(4, 0, 0), V(0.21f, 0.72f, 0.08f), "#0E0D10", 0).smooth = 0.4f;
                return d;
            }),
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static void Look(CharacterDef d, string hair, string top, string bottom, string shoes, string hairColor, string topColor, string bottomColor, string shoeColor)
        {
            d.styles["hair"] = hair; d.styles["top"] = top; d.styles["bottom"] = bottom; d.styles["shoes"] = shoes;
            d.colors["hair"] = C(hairColor); d.colors["top"] = C(topColor); d.colors["bottom"] = C(bottomColor); d.colors["shoes"] = C(shoeColor);
        }

        static SurfaceDef Part(CharacterDef d, string name, string shape, string bone, Vector3 pos, Vector3 rot, Vector3 scale, string color, float glow)
        {
            var a = new AttachmentDef { name = name, shape = shape, bone = bone, pos = pos, rot = rot, scale = scale };
            a.surface.color = C(color); a.surface.glow = glow; a.surface.smooth = 0.7f;
            d.parts.Add(a);
            return a.surface;
        }

        /// <summary>The design behind "@person:…", for pictures. Null for anything else.</summary>
        public static CharacterDef Find(string design)
        {
            if (design == null || !design.StartsWith(New)) return null;
            foreach (var p in All) if (p.name == design.Substring(New.Length)) return p.make();
            return null;
        }

        public static SceneObject Make(string name, Vector3 pos, float yaw, string anim = null)
        {
            var p = Array.Find(All, x => x.name == name);
            var o = StoryMaker.Make.Obj(ObjKind.Character, name, pos, V(0, yaw, 0));
            o.actor = new ActorDef { design = New + name, anim = anim ?? p.anim };
            return o;
        }

        /// <summary>Gives new objects a character from the story, which gets one if it had none by that name.</summary>
        public static void Resolve(Story story, SceneObject o)
        {
            var made = Find(o.actor?.design);
            if (made == null) return;
            var own = story.characters.Find(c => c.name == made.name);
            if (own == null) story.characters.Add(own = made);
            o.actor.design = own.id;
        }
    }
}
