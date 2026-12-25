using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Short helpers for building scenes in code.</summary>
    public static class Make
    {
        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static SceneObject Obj(ObjKind kind, string name, Vector3 pos, Vector3 rot = default, string parent = "") =>
            new SceneObject { kind = kind, name = name, pos = pos, rot = rot, parent = parent };

        public static SceneObject Shape(string shape, Vector3 pos, Vector3 scale, string color, string pattern = "Plain", Vector3 rot = default, string parent = "", string name = null)
        {
            var o = Obj(ObjKind.Shape, name ?? shape, pos, rot, parent);
            o.scale = scale;
            o.shape = new ShapeDef { shape = shape };
            o.shape.surface.color = Hex.Parse(color);
            o.shape.surface.pattern = pattern;
            return o;
        }

        public static SceneObject Glow(this SceneObject o, float glow) { o.shape.surface.glow = glow; return o; }
        public static SceneObject Shiny(this SceneObject o, float smooth, float metal = 0) { o.shape.surface.smooth = smooth; o.shape.surface.metallic = metal; return o; }
        public static SceneObject Tiling(this SceneObject o, float t) { o.shape.surface.tiling = t; return o; }
        public static SceneObject Ghost(this SceneObject o) { o.shape.solid = false; return o; }
        public static SceneObject Hidden(this SceneObject o) { o.hidden = true; return o; }

        public static SceneObject Light(Vector3 pos, string color, float intensity, float range, string parent = "", float flicker = 0) =>
            new SceneObject { kind = ObjKind.Light, name = "Light", pos = pos, parent = parent, light = new LightDef { color = Hex.Parse(color), intensity = intensity, range = range, flicker = flicker } };

        public static SceneObject Effect(string effect, Vector3 pos, float size, string parent = "") =>
            new SceneObject { kind = ObjKind.Effect, name = effect, pos = pos, parent = parent, effect = new EffectDef { effect = effect, size = size } };

        public static SceneObject Group(string name, Vector3 pos = default, Vector3 rot = default, string parent = "") => Obj(ObjKind.Group, name, pos, rot, parent);

        public static SceneObject Trigger(string name, TriggerWhen when, Vector3 pos, Vector3 size, params StoryAction[] actions)
        {
            var o = Obj(ObjKind.Trigger, name, pos);
            o.scale = size;
            o.trigger = new TriggerDef { when = when, actions = new List<StoryAction>(actions) };
            return o;
        }

        public static StoryAction Cutscene(params StoryAction[] steps) { var a = Do("cutscene"); a.then.AddRange(steps); return a; }

        public static StoryAction Do(string type, params string[] keyValues)
        {
            var a = ActionCatalog.Create(type);
            for (int i = 0; i + 1 < keyValues.Length; i += 2) a.args[keyValues[i]] = keyValues[i + 1];
            return a;
        }

        public static StoryAction Say(string who, string text, params Choice[] choices)
        {
            var a = Do("dialogue", "who", who, "text", text);
            a.choices.AddRange(choices);
            return a;
        }
        public static StoryAction With(this StoryAction a, string key, string value) => a.Set(key, value);
        public static Choice Choice(string text, params StoryAction[] actions) => new Choice { text = text, actions = new List<StoryAction>(actions) };
        public static StoryAction If(Condition c, StoryAction[] then, StoryAction[] other = null)
        {
            var a = Do("if");
            a.conditions = new List<Condition> { c };
            a.then = new List<StoryAction>(then);
            a.other = new List<StoryAction>(other ?? new StoryAction[0]);
            return a;
        }
        public static Condition Is(string variable, string value, CondOp op = CondOp.Equals) => new Condition { kind = CondKind.Variable, target = variable, value = value, op = op };
        public static Condition Has(string item) => new Condition { kind = CondKind.HasItem, target = item, value = "yes" };
    }

    public sealed class PieceInfo { public string name, category; public Func<List<SceneObject>> build; }

    /// <summary>Ready-made props built from the same shapes authors use, so every one can be taken apart and changed.</summary>
    public static partial class SetPieces
    {
        public static readonly List<PieceInfo> All = new List<PieceInfo>();
        const string WoodCol = "#9A6B42", DarkWood = "#5F4029", Leaf = "#5E8C3E", StoneCol = "#8E8A84", Iron = "#2E3236", Steel = "#C8CCD0", Gold = "#D8B04A", Glass = "#BFE3F06E";
        static readonly int[] Both = { -1, 1 };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static List<SceneObject> Build(string name)
        {
            var info = All.Find(p => p.name == name) ?? throw new ArgumentException("Unknown set piece " + name);
            return info.build();
        }

        /// <summary>Roofs and ceilings go by their name, so the editor can leave them out to show the rooms below.</summary>
        public static bool IsRoof(SceneObject o) => o.name.IndexOf("roof", System.StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Adds a set piece to a scene and returns its root group.</summary>
        public static SceneObject AddTo(List<SceneObject> scene, string piece, Vector3 pos, float yaw = 0, float scale = 1, string rename = null)
        {
            var objs = Build(piece);
            objs[0].pos = pos; objs[0].rot = V(0, yaw, 0); objs[0].scale = V(scale, scale, scale);
            if (rename != null) objs[0].name = rename;
            scene.AddRange(objs);
            return objs[0];
        }

        sealed partial class B
        {
            public readonly List<SceneObject> list = new List<SceneObject>();
            readonly string root;
            /// <summary>Lets the player get in and drive the whole piece.</summary>
            public void Drivable(float speed) => list[0].drive = new DriveDef { speed = speed };
            /// <summary>Where the next parts are measured from.</summary>
            public Vector3 at;
            public B(string name) { var g = Make.Group(name); list.Add(g); root = g.id; }
            public SceneObject S(string shape, Vector3 pos, Vector3 size, string color, string pattern = "Plain", Vector3 rot = default, string parent = null)
            {
                var o = Make.Shape(shape, parent == null ? pos + at : pos, size, color, pattern, rot, parent ?? root);
                list.Add(o);
                return o;
            }
            /// <summary>A long part that runs from one point to another.</summary>
            public SceneObject Rod(string shape, Vector3 from, Vector3 to, float thick, string color, string pattern = "Plain", string parent = null)
            {
                var d = to - from; float len = d.magnitude;
                var turn = V(Mathf.Acos(Mathf.Clamp(d.y / len, -1, 1)) / MathX.Deg, Mathf.Atan2(d.x, d.z) / MathX.Deg, 0);
                return S(shape, (from + to) * 0.5f, V(thick, len, thick), color, pattern, turn, parent);
            }
            public void Legs(float x, float z, float height, float thick, string color)
            {
                foreach (var a in Both) foreach (var c in Both) S("Cube", V(x * a, height / 2, z * c), V(thick, height, thick), color, "Wood");
            }
            /// <summary>Four walls standing on <paramref name="y"/>, each named after a wall shape. The front faces +Z.</summary>
            public void Walls(float w, float d, float y, float h, string color, string pattern, string front, string back, string sides)
            {
                S(front, V(0, y + h / 2, d / 2 - 0.1f), V(w, h, 0.2f), color, pattern); S(back, V(0, y + h / 2, 0.1f - d / 2), V(w, h, 0.2f), color, pattern);
                // The sides sit a hair inside the corners, so the faces never flicker against each other.
                foreach (var s in Both) S(sides, V((w / 2 - 0.11f) * s, y + h / 2, 0), V(d - 0.22f, h, 0.2f), color, pattern, V(0, 90, 0));
            }

            /// <summary>A pitched roof with closed ends in a group of its own, so a story can lift it off. The ridge runs along X, or along Z when turned.</summary>
            public void Roof(float along, float span, float y, float rise, string color, string wall, string wallPattern, bool turned = false, float over = 0.4f, string pattern = "Shingles")
            {
                var g = Add(Make.Group("Roof", V(0, y, 0), V(0, turned ? 90 : 0, 0)));
                const float thick = 0.14f; float a = Mathf.Atan2(rise, span / 2), length = Mathf.Sqrt(rise * rise + span * span / 4) + over, extra = thick * Mathf.Tan(a);
                foreach (var s in Both)
                {
                    float down = (length - extra) / 2;
                    S("Cube", V(0, rise - Mathf.Sin(a) * down + Mathf.Cos(a) * thick / 2, s * (Mathf.Cos(a) * down + Mathf.Sin(a) * thick / 2)), V(along + over * 2, thick, length + extra), color, pattern, V(a / MathX.Deg * s, 0, 0), g.id);
                    S("Gable end", V((along / 2 - 0.1f) * s, rise / 2 - 0.02f, 0), V(span, rise, 0.196f), wall, wallPattern, V(0, 90, 0), g.id);
                }
            }
            public SceneObject Words(string text, Vector3 pos, float size, string color, string parent = "")
            {
                var t = Make.Obj(ObjKind.Text, "Sign text", pos, default, parent); t.text = new TextDef { text = text, size = size, color = Hex.Parse(color) };
                return Add(t);
            }
            public SceneObject Add(SceneObject o)
            {
                if (string.IsNullOrEmpty(o.parent)) { o.parent = root; o.pos += at; }
                // "Disappear" with nothing named means the whole piece.
                if (o.trigger != null) ActionCatalog.Walk(o.trigger.actions, a => { if (a.type == "hide" && a.Str("what") == "") a.args["what"] = root; });
                list.Add(o); return o;
            }
        }

        static void Piece(string category, string name, Action<B> build) =>
            All.Add(new PieceInfo { name = name, category = category, build = () => { var b = new B(name); build(b); return b.list; } });

        static SetPieces()
        {
            AddPlaces(); AddSpacePlaces(); AddForest(); AddNeonStreet(); AddHauntedHouse(); AddWeapons();

            // ---- Furniture ----
            Piece("Furniture", "Table", b =>
            {
                b.S("Rounded cube", V(0, 0.74f, 0), V(1.6f, 0.08f, 0.9f), WoodCol, "Wood");
                foreach (var x in new[] { -0.7f, 0.7f }) foreach (var z in new[] { -0.36f, 0.36f }) b.S("Cube", V(x, 0.35f, z), V(0.08f, 0.7f, 0.08f), DarkWood, "Wood");
            });
            Piece("Furniture", "Chair", b =>
            {
                b.S("Rounded cube", V(0, 0.46f, 0), V(0.48f, 0.07f, 0.48f), WoodCol, "Wood");
                foreach (var x in new[] { -0.2f, 0.2f }) { b.S("Cube", V(x, 0.22f, 0.2f), V(0.05f, 0.44f, 0.05f), DarkWood, "Wood"); b.S("Cube", V(x, 0.5f, -0.21f), V(0.05f, 1, 0.05f), DarkWood, "Wood"); }
                b.S("Rounded cube", V(0, 0.84f, -0.21f), V(0.46f, 0.3f, 0.04f), WoodCol, "Wood");
            });
            Piece("Furniture", "Sofa", b =>
            {
                b.Legs(0.92f, 0.36f, 0.12f, 0.07f, DarkWood);
                b.S("Rounded cube", V(0, 0.26f, 0), V(2, 0.36f, 0.9f), "#6E7F96", "Fabric"); b.S("Rounded cube", V(0, 0.66f, -0.36f), V(2, 0.7f, 0.24f), "#6E7F96", "Fabric", V(-8, 0, 0));
                foreach (var s in new[] { -1, 1 }) { b.S("Rounded cube", V(0.98f * s, 0.42f, 0), V(0.22f, 0.6f, 0.92f), "#65758B", "Fabric"); b.S("Rounded cube", V(0.45f * s, 0.49f, 0.06f), V(0.86f, 0.16f, 0.72f), "#7D8EA5", "Fabric"); }
            });
            Piece("Furniture", "Bed", b =>
            {
                b.S("Cube", V(0, 0.22f, 0), V(1.5f, 0.2f, 2.1f), DarkWood, "Wood"); b.S("Rounded cube", V(0, 0.42f, 0), V(1.42f, 0.24f, 2), "#EFEBE1", "Fabric");
                b.S("Rounded cube", V(0, 0.46f, 0.3f), V(1.5f, 0.24f, 1.42f), "#7A4B55", "Fabric"); b.S("Rounded cube", V(0, 0.6f, -0.76f), V(1.1f, 0.16f, 0.4f), "#FFFFFF", "Fabric");
                b.S("Cube", V(0, 0.55f, -1.07f), V(1.5f, 1.1f, 0.08f), DarkWood, "Wood"); b.S("Cube", V(0, 0.3f, 1.07f), V(1.5f, 0.6f, 0.08f), DarkWood, "Wood");
            });
            Piece("Furniture", "Bookshelf", b =>
            {
                b.S("Cube", V(0, 1, -0.17f), V(1.2f, 2, 0.04f), DarkWood, "Wood");
                foreach (var x in new[] { -0.58f, 0.58f }) b.S("Cube", V(x, 1, 0), V(0.05f, 2, 0.38f), WoodCol, "Wood");
                string[] cols = { "#8C3B3B", "#3B5B8C", "#3F7A4B", "#B58A3A", "#6B4A86", "#C7BFA8" };
                var r = new System.Random(4);
                for (int i = 0; i < 5; i++)
                {
                    b.S("Cube", V(0, 0.04f + i * 0.48f, 0), V(1.2f, 0.05f, 0.38f), WoodCol, "Wood");
                    if (i == 4) break;
                    for (float x = -0.5f; x < 0.44f;) { float w = 0.05f + 0.06f * (float)r.NextDouble(), h = 0.26f + 0.12f * (float)r.NextDouble(); b.S("Cube", V(x + w / 2, 0.07f + i * 0.48f + h / 2, 0.02f), V(w * 0.94f, h, 0.24f), cols[r.Next(cols.Length)], "Fabric").Ghost(); x += w; if (r.Next(7) == 0) x += 0.12f; }
                }
            });
            Piece("Furniture", "Floor lamp", b =>
            {
                b.S("Cylinder", V(0, 0.02f, 0), V(0.34f, 0.04f, 0.34f), "#2E2E33").Shiny(0.6f, 0.6f); b.S("Cylinder", V(0, 0.75f, 0), V(0.035f, 1.5f, 0.035f), "#2E2E33").Shiny(0.6f, 0.6f);
                b.S("Tube", V(0, 1.55f, 0), V(0.42f, 0.32f, 0.42f), "#FFE6B8", "Fabric").Glow(1.2f).Ghost(); b.Add(Make.Light(V(0, 1.6f, 0), "#FFD9A0", 3, 7));
            });
            Piece("Furniture", "Fireplace", b =>
            {
                foreach (var x in new[] { -0.75f, 0.75f }) b.S("Cube", V(x, 0.6f, 0), V(0.4f, 1.2f, 0.6f), "#9A8F86", "Bricks");
                b.S("Cube", V(0, 0.6f, -0.24f), V(1.2f, 1.2f, 0.12f), "#3A3431", "Bricks"); b.S("Cube", V(0, 1.4f, 0), V(1.9f, 0.4f, 0.6f), "#9A8F86", "Bricks"); b.S("Cube", V(0, 1.64f, 0.04f), V(2.1f, 0.1f, 0.74f), DarkWood, "Wood"); b.S("Cube", V(0, 2.4f, -0.05f), V(1.2f, 1.45f, 0.48f), "#9A8F86", "Bricks");
                b.S("Cylinder", V(-0.1f, 0.1f, 0.02f), V(0.13f, 0.6f, 0.13f), DarkWood, "Bark", V(0, 20, 90)); b.S("Cylinder", V(0.08f, 0.16f, 0.06f), V(0.12f, 0.55f, 0.12f), DarkWood, "Bark", V(0, -25, 90));
                b.Add(Make.Effect("Fire", V(0, 0.18f, 0.03f), 0.7f)); b.Add(Make.Light(V(0, 0.5f, 0.35f), "#FF9A4A", 4, 6, "", 0.6f));
            });
            Piece("Furniture", "Round table", b =>
            {
                b.S("Rounded cylinder", V(0, 0.74f, 0), V(1.2f, 0.07f, 1.2f), WoodCol, "Wood"); b.S("Cylinder", V(0, 0.38f, 0), V(0.12f, 0.68f, 0.12f), DarkWood, "Wood"); b.S("Rounded cylinder", V(0, 0.03f, 0), V(0.62f, 0.06f, 0.62f), DarkWood, "Wood"); b.S("Cut cone", V(0, 0.12f, 0), V(0.3f, 0.14f, 0.3f), DarkWood, "Wood");
            });
            Piece("Furniture", "Stool", b =>
            {
                b.S("Rounded cylinder", V(0, 0.5f, 0), V(0.4f, 0.07f, 0.4f), WoodCol, "Wood");
                foreach (var x in Both) foreach (var z in Both) b.Rod("Cylinder", V(0.17f * x, 0, 0.17f * z), V(0.11f * x, 0.48f, 0.11f * z), 0.045f, DarkWood, "Wood");
                b.S("Ring", V(0, 0.2f, 0), V(0.46f, 0.03f, 0.46f), DarkWood, "Wood");
            });
            Piece("Furniture", "Armchair", b =>
            {
                b.S("Rounded cube", V(0, 0.26f, 0), V(0.95f, 0.36f, 0.86f), "#8A4B3C", "Fabric"); b.S("Rounded cube", V(0, 0.7f, -0.34f), V(0.95f, 0.84f, 0.24f), "#8A4B3C", "Fabric", V(-8, 0, 0)); b.S("Rounded cube", V(0, 0.48f, 0.06f), V(0.62f, 0.18f, 0.7f), "#A05C4A", "Fabric");
                foreach (var s in Both) b.S("Rounded cube", V(0.42f * s, 0.42f, 0.02f), V(0.2f, 0.58f, 0.86f), "#7E4336", "Fabric");
                foreach (var x in Both) foreach (var z in Both) b.S("Cut cone", V(0.38f * x, 0.05f, 0.34f * z), V(0.08f, 0.1f, 0.08f), DarkWood, "Wood", V(180, 0, 0));
            });
            Piece("Furniture", "Desk", b =>
            {
                b.S("Cube", V(0, 0.745f, 0), V(1.5f, 0.05f, 0.7f), WoodCol, "Wood"); b.S("Cube", V(0.49f, 0.36f, 0), V(0.44f, 0.72f, 0.62f), DarkWood, "Wood"); b.S("Cube", V(-0.69f, 0.36f, 0), V(0.05f, 0.72f, 0.62f), DarkWood, "Wood"); b.S("Cube", V(-0.2f, 0.5f, -0.29f), V(0.94f, 0.4f, 0.03f), DarkWood, "Wood");
                for (int i = 0; i < 3; i++) { b.S("Cube", V(0.49f, 0.15f + i * 0.22f, 0.32f), V(0.38f, 0.19f, 0.03f), WoodCol, "Wood"); b.S("Sphere", V(0.49f, 0.15f + i * 0.22f, 0.35f), V(0.04f, 0.04f, 0.04f), Gold).Shiny(0.8f, 0.9f).Ghost(); }
            });
            Piece("Furniture", "Drawers", b =>
            {
                b.S("Cube", V(0, 0.5f, 0), V(1, 0.84f, 0.48f), WoodCol, "Wood"); b.S("Cube", V(0, 0.945f, 0.01f), V(1.08f, 0.05f, 0.54f), DarkWood, "Wood"); b.Legs(0.45f, 0.19f, 0.08f, 0.07f, DarkWood);
                for (int i = 0; i < 3; i++) { b.S("Cube", V(0, 0.22f + i * 0.275f, 0.245f), V(0.9f, 0.24f, 0.03f), "#A9784D", "Wood"); foreach (var s in Both) b.S("Sphere", V(0.24f * s, 0.22f + i * 0.275f, 0.275f), V(0.05f, 0.05f, 0.05f), Gold).Shiny(0.8f, 0.9f).Ghost(); }
            });
            Piece("Furniture", "Wardrobe", b =>
            {
                b.S("Cube", V(0, 1.06f, 0), V(1.3f, 2, 0.58f), DarkWood, "Wood"); b.S("Cube", V(0, 2.1f, 0.01f), V(1.42f, 0.09f, 0.68f), WoodCol, "Wood"); b.S("Cube", V(0, 0.04f, 0.01f), V(1.36f, 0.08f, 0.62f), WoodCol, "Wood");
                foreach (var s in Both)
                {
                    b.S("Cube", V(0.315f * s, 1.08f, 0.3f), V(0.6f, 1.86f, 0.03f), WoodCol, "Wood"); foreach (var y in new[] { 0.62f, 1.54f }) b.S("Cube", V(0.315f * s, y, 0.32f), V(0.42f, 0.74f, 0.02f), "#A9784D", "Wood");
                    b.S("Sphere", V(0.06f * s, 1.08f, 0.345f), V(0.05f, 0.05f, 0.05f), Gold).Shiny(0.8f, 0.9f).Ghost();
                }
            });
            Piece("Furniture", "Rug", b => { b.S("Rounded square", V(0, 0.008f, 0), V(2.6f, 1.7f, 0.016f), "#8C3B3B", "Carpet", V(90, 0, 0)).Ghost(); b.S("Rounded square", V(0, 0.012f, 0), V(2.3f, 1.4f, 0.016f), "#D9C08A", "Carpet", V(90, 0, 0)).Ghost(); b.S("Rounded square", V(0, 0.016f, 0), V(2.1f, 1.2f, 0.016f), "#A34A46", "Carpet", V(90, 0, 0)).Ghost(); b.S("Diamond", V(0, 0.02f, 0), V(1.3f, 0.8f, 0.016f), "#D9C08A", "Carpet", V(90, 0, 0)).Ghost(); });
            Piece("Furniture", "TV", b =>
            {
                b.S("Cube", V(0, 0.27f, 0), V(1.6f, 0.4f, 0.42f), DarkWood, "Wood"); b.Legs(0.72f, 0.15f, 0.08f, 0.06f, Iron); foreach (var s in Both) b.S("Cube", V(0.39f * s, 0.27f, 0.215f), V(0.74f, 0.32f, 0.02f), WoodCol, "Wood");
                b.S("Cube", V(0, 0.485f, 0), V(0.5f, 0.03f, 0.24f), "#1C1C1E").Shiny(0.6f); b.S("Cube", V(0, 0.54f, -0.02f), V(0.1f, 0.12f, 0.05f), "#1C1C1E"); b.S("Cube", V(0, 0.96f, 0), V(1.36f, 0.78f, 0.05f), "#1C1C1E").Shiny(0.6f); b.S("Cube", V(0, 0.965f, 0.026f), V(1.29f, 0.71f, 0.01f), "#4E86B8").Shiny(0.95f).Glow(0.7f);
            });

            // ---- Kitchen and bathroom ----
            Piece("Kitchen & bath", "Kitchen sink", b =>
            {
                b.S("Cube", V(0, 0.05f, -0.03f), V(1.8f, 0.1f, 0.52f), Iron); b.S("Cube", V(0, 0.4f, 0), V(1.8f, 0.6f, 0.6f), "#E4DFD3");
                // The worktop is four pieces, so the basin is a real hole.
                foreach (var (x, z, w, d) in new[] { (-0.4f, 0f, 1f, 0.6f), (0.8f, 0f, 0.2f, 0.6f), (0.4f, 0.25f, 0.6f, 0.1f), (0.4f, -0.225f, 0.6f, 0.15f) }) b.S("Cube", V(x, 0.785f, z), V(w, 0.17f, d), "#E4DFD3");
                foreach (var (x, z, w, d) in new[] { (-0.4f, 0f, 1f, 0.64f), (0.8f, 0f, 0.2f, 0.64f), (0.4f, 0.26f, 0.6f, 0.12f), (0.4f, -0.235f, 0.6f, 0.17f) }) b.S("Cube", V(x, 0.895f, z), V(w, 0.05f, d), "#4A4744", "Marble").Shiny(0.7f);
                b.S("Open box", V(0.4f, 0.81f, 0.025f), V(0.6f, 0.2f, 0.35f), Steel).Shiny(0.8f, 0.8f); b.S("Cylinder", V(0.4f, 1, -0.22f), V(0.035f, 0.18f, 0.035f), Steel).Shiny(0.9f, 0.9f); b.S("Half ring", V(0.4f, 1.13f, -0.14f), V(0.2f, 0.1f, 0.035f), Steel, "Plain", V(0, 90, 0)).Shiny(0.9f, 0.9f);
                for (int i = 0; i < 3; i++) { b.S("Cube", V(-0.6f + i * 0.6f, 0.44f, 0.305f), V(0.56f, 0.62f, 0.02f), "#F2EEE4"); b.S("Cube", V(-0.6f + i * 0.6f, 0.69f, 0.325f), V(0.18f, 0.02f, 0.02f), Steel).Shiny(0.8f, 0.9f).Ghost(); }
            });
            Piece("Kitchen & bath", "Stove", b =>
            {
                b.S("Cube", V(0, 0.45f, 0), V(0.7f, 0.9f, 0.62f), "#E9E9E6").Shiny(0.7f); b.S("Cube", V(0, 0.91f, 0), V(0.72f, 0.03f, 0.64f), "#1F1F22").Shiny(0.85f); b.S("Cube", V(0, 1.02f, -0.29f), V(0.7f, 0.22f, 0.05f), "#E9E9E6").Shiny(0.7f);
                foreach (var x in Both) foreach (var z in Both) b.S("Ring", V(0.17f * x, 0.93f, 0.15f * z), V(0.22f, 0.02f, 0.22f), "#C8452E").Glow(0.4f).Ghost();
                b.S("Rounded square", V(0, 0.4f, 0.315f), V(0.5f, 0.36f, 0.02f), "#1F1F22").Shiny(0.9f); b.S("Cube", V(0, 0.65f, 0.35f), V(0.56f, 0.03f, 0.03f), Steel).Shiny(0.8f, 0.9f).Ghost();
                for (int i = 0; i < 4; i++) b.S("Cylinder", V(-0.24f + i * 0.16f, 0.79f, 0.325f), V(0.07f, 0.04f, 0.07f), "#3A3D42", "Plain", V(90, 0, 0)).Ghost();
            });
            Piece("Kitchen & bath", "Fridge", b =>
            {
                b.S("Cube", V(0, 0.95f, -0.04f), V(0.78f, 1.82f, 0.62f), "#D5D9DC").Shiny(0.7f, 0.3f); b.S("Cube", V(0, 0.03f, -0.04f), V(0.74f, 0.06f, 0.56f), Iron);
                b.S("Cube", V(0, 0.63f, 0.3f), V(0.78f, 1.14f, 0.06f), "#E4E8EA").Shiny(0.7f, 0.3f); b.S("Cube", V(0, 1.54f, 0.3f), V(0.78f, 0.64f, 0.06f), "#E4E8EA").Shiny(0.7f, 0.3f);
                b.S("Cube", V(-0.31f, 0.88f, 0.36f), V(0.035f, 0.46f, 0.05f), Steel).Shiny(0.9f, 0.9f); b.S("Cube", V(-0.31f, 1.44f, 0.36f), V(0.035f, 0.34f, 0.05f), Steel).Shiny(0.9f, 0.9f);
            });
            Piece("Kitchen & bath", "Bathtub", b =>
            {
                b.S("Bowl", V(0, 0.36f, 0), V(0.86f, 0.52f, 1.75f), "#F7F7F4").Shiny(0.85f); b.S("Cylinder", V(0, 0.48f, 0), V(0.76f, 0.02f, 1.55f), "#7FB9D6", "Water").Shiny(0.95f).Ghost();
                foreach (var x in Both) foreach (var z in Both) b.Rod("Cut cone", V(0.19f * x, 0, 0.45f * z), V(0.17f * x, 0.18f, 0.42f * z), 0.1f, Gold).Shiny(0.8f, 0.9f);
                b.S("Cylinder", V(0, 0.36f, -0.95f), V(0.04f, 0.72f, 0.04f), Gold).Shiny(0.8f, 0.9f); b.S("Half ring", V(0, 0.77f, -0.83f), V(0.28f, 0.14f, 0.04f), Gold, "Plain", V(0, 90, 0)).Shiny(0.8f, 0.9f);
            });
            Piece("Kitchen & bath", "Toilet", b =>
            {
                b.S("Cut cone", V(0, 0.12f, 0.02f), V(0.34f, 0.24f, 0.48f), "#F7F7F4").Shiny(0.85f); b.S("Bowl", V(0, 0.28f, 0.08f), V(0.4f, 0.26f, 0.52f), "#F7F7F4").Shiny(0.85f); b.S("Cylinder", V(0, 0.32f, 0.08f), V(0.3f, 0.02f, 0.4f), "#A8CFE0", "Water").Shiny(0.95f).Ghost(); b.S("Donut", V(0, 0.42f, 0.08f), V(0.42f, 0.04f, 0.54f), "#FFFFFF").Shiny(0.8f);
                b.S("Rounded cube", V(0, 0.58f, -0.27f), V(0.44f, 0.44f, 0.2f), "#F7F7F4").Shiny(0.85f); b.S("Rounded cube", V(0, 0.81f, -0.27f), V(0.47f, 0.05f, 0.23f), "#FFFFFF").Shiny(0.85f); b.S("Rounded cylinder", V(0, 0.64f, -0.15f), V(0.38f, 0.04f, 0.42f), "#FFFFFF", "Plain", V(82, 0, 0)).Shiny(0.8f); b.S("Cube", V(-0.15f, 0.7f, -0.16f), V(0.08f, 0.02f, 0.03f), Steel).Shiny(0.9f, 0.9f).Ghost();
            });
            Piece("Kitchen & bath", "Bathroom sink", b =>
            {
                b.S("Cut cone", V(0, 0.36f, 0), V(0.28f, 0.72f, 0.26f), "#F7F7F4").Shiny(0.85f); b.S("Bowl", V(0, 0.77f, 0), V(0.6f, 0.2f, 0.46f), "#F7F7F4").Shiny(0.85f); b.S("Rounded cube", V(0, 0.84f, -0.22f), V(0.5f, 0.07f, 0.12f), "#F7F7F4").Shiny(0.85f);
                b.S("Cylinder", V(0, 0.93f, -0.21f), V(0.03f, 0.12f, 0.03f), Steel).Shiny(0.9f, 0.9f); b.S("Half ring", V(0, 1.01f, -0.14f), V(0.16f, 0.07f, 0.03f), Steel, "Plain", V(0, 90, 0)).Shiny(0.9f, 0.9f); foreach (var s in Both) b.S("Sphere", V(0.1f * s, 0.9f, -0.21f), V(0.05f, 0.05f, 0.05f), Steel).Shiny(0.9f, 0.9f).Ghost();
            });

            AddIndoorParts();

            // ---- Buildings ----
            Piece("Buildings", "Cottage", b =>
            {
                const string wall = "#E8DFCB";
                b.S("Floor", V(0, 0.05f, 0), V(6, 0.1f, 5), WoodCol, "Planks"); b.S("Wall with door", V(0, 1.45f, 2.5f), V(6, 2.8f, 0.2f), wall, "Plaster"); b.S("Wall", V(0, 1.45f, -2.5f), V(6, 2.8f, 0.2f), wall, "Plaster");
                foreach (var s in new[] { -1, 1 }) { b.S("Wall with window", V(3 * s, 1.45f, 0), V(5.2f, 2.8f, 0.2f), wall, "Plaster", V(0, 90, 0)); b.S("Gable end", V(3 * s, 3.65f, 0), V(5, 1.6f, 0.18f), wall, "Plaster", V(0, 90, 0)); b.S("Cube", V(0, 3.72f, 1.42f * s), V(6.8f, 0.14f, 3.5f), "#8C4A3A", "Shingles", V(32.6f * s, 0, 0)); }
                b.S("Cube", V(-1.8f, 4.5f, -1), V(0.6f, 1.9f, 0.6f), "#9A6A5A", "Bricks");
                foreach (var x in new[] { -3f, 3f }) foreach (var z in new[] { -2.5f, 2.5f }) b.S("Cube", V(x, 1.45f, z), V(0.28f, 2.9f, 0.28f), DarkWood, "Wood");
            });
            Piece("Buildings", "Lighthouse", b =>
            {
                b.S("Cylinder", V(0, 0.2f, 0), V(6.4f, 0.4f, 6.4f), "#8E8A84", "Stone");
                for (int i = 0; i < 5; i++) b.S("Cylinder", V(0, 1.4f + i * 2, 0), V(4.4f - i * 0.3f, 2.02f, 4.4f - i * 0.3f), i % 2 == 0 ? "#F2EEE4" : "#B8433A", "Plaster");
                b.S("Cylinder", V(0, 10.5f, 0), V(4.2f, 0.2f, 4.2f), "#3A3D42").Shiny(0.4f, 0.4f); b.S("Tube", V(0, 11, 0), V(4.2f, 0.06f, 4.2f), "#3A3D42"); b.S("Cylinder", V(0, 11.4f, 0), V(2, 1.7f, 2), "#BFE3F0").Shiny(0.9f).Glow(0.2f); b.S("Cone", V(0, 12.9f, 0), V(2.8f, 1.3f, 2.8f), "#B8433A", "Shingles");
                b.S("Cube", V(0, 1.45f, 2.15f), V(1.5f, 2.3f, 0.35f), "#6E6A64", "Stone");
            });
            Piece("Buildings", "Modern house", b =>
            {
                const string wall = "#F1EEE8", dark = "#3A3D42", glass = "#8FC1D9";
                b.S("Floor", V(0, 0.05f, 0), V(8.6f, 0.1f, 6.6f), "#B9B4AA", "Concrete"); b.S("Wall with door", V(-2, 1.5f, 3), V(4, 2.8f, 0.2f), wall, "Plaster"); b.S("Wall with two windows", V(2, 1.5f, 3), V(4, 2.8f, 0.2f), wall, "Plaster"); b.S("Wall with two windows", V(0, 1.5f, -3), V(8, 2.8f, 0.2f), wall, "Plaster");
                foreach (var s in Both) b.S("Wall with window", V(3.89f * s, 1.5f, 0), V(5.98f, 2.8f, 0.2f), wall, "Plaster", V(0, 90, 0));
                foreach (var x in new[] { 1.04f, 2.96f }) b.S("Window frame", V(x, 1.64f, 3), V(1.04f, 1.2f, 0.26f), dark);
                var top = b.Add(Make.Group("Roof")).id; b.S("Cube", V(0, 3, 0.2f), V(8.8f, 0.24f, 7.2f), dark, "Plain", default, top); b.S("Cube", V(-1.4f, 4.3f, -0.6f), V(4.8f, 2.4f, 4.4f), "#A9784D", "Planks", default, top); b.S("Cube", V(-1.4f, 5.6f, -0.5f), V(5.4f, 0.22f, 5), dark, "Plain", default, top);
                foreach (var x in new[] { -2.6f, -0.2f }) { b.S("Window frame", V(x, 4.35f, 1.62f), V(1.7f, 1.4f, 0.1f), dark, "Plain", default, top); b.S("Cube", V(x, 4.35f, 1.6f), V(1.6f, 1.3f, 0.04f), glass, "Plain", default, top).Shiny(0.95f).Glow(0.15f); }
                b.S("Railing", V(2.65f, 3.6f, 3.65f), V(3.3f, 0.96f, 0.08f), dark, "Plain", default, top); b.S("Railing", V(4.3f, 3.6f, 0.2f), V(6.9f, 0.96f, 0.08f), dark, "Plain", V(0, 90, 0), top);
            });
            Piece("Buildings", "Shop", b =>
            {
                const string wall = "#C9776A";
                b.S("Floor", V(0, 0.05f, 0), V(6, 0.1f, 5), "#B9B4AA", "Tiles"); b.S("Wall with door", V(-1.2f, 1.6f, 2.4f), V(3.6f, 3, 0.2f), wall, "Bricks"); b.S("Wall with window", V(1.8f, 1.6f, 2.4f), V(2.4f, 3, 0.2f), wall, "Bricks"); b.S("Wall", V(0, 1.6f, -2.4f), V(6, 3, 0.2f), wall, "Bricks"); b.S("Cube", V(1.8f, 1.67f, 2.4f), V(0.98f, 1.22f, 0.03f), Glass).Shiny(0.95f);
                foreach (var s in Both) b.S("Wall", V(2.89f * s, 1.6f, 0), V(4.78f, 3, 0.2f), wall, "Bricks", V(0, 90, 0));
                b.S("Cube", V(0, 3.2f, 0), V(6, 0.2f, 5), "#5B5650", "Concrete").Named("Roof"); b.S("Cube", V(0, 3.6f, 2.45f), V(6.1f, 0.8f, 0.16f), "#2F4A3C"); b.Words("SHOP", V(0, 3.6f, 2.55f), 0.5f, "#F5E6C0");
                b.S("Cube", V(0, 2.72f, 3), V(5.8f, 0.06f, 1.25f), "#E8E2D2", "Stripes", V(20, 0, 0)); b.S("Cube", V(1.8f, 0.45f, 2.75f), V(1.8f, 0.5f, 0.4f), DarkWood, "Planks");
                for (int i = 0; i < 5; i++) b.S("Rock", V(1.1f + i * 0.35f, 0.8f, 2.75f), V(0.4f, 0.36f, 0.36f), i % 2 == 0 ? Leaf : "#C65A6A", "Leaves", V(0, i * 70, 0)).Ghost();
            });
            Piece("Buildings", "Windmill", b =>
            {
                b.S("Cylinder", V(0, 0.2f, 0), V(5, 0.4f, 5), StoneCol, "Stone"); b.S("Cut cone", V(0, 3.9f, 0), V(4.4f, 7, 4.4f), "#EDE6D6", "Plaster"); b.S("Cylinder", V(0, 7.3f, 0), V(2.9f, 0.25f, 2.9f), DarkWood, "Wood"); b.S("Cone", V(0, 8.2f, 0), V(3, 1.6f, 3), "#8C4A3A", "Shingles");
                b.S("Cube", V(0, 1.45f, 2.02f), V(1.2f, 2.1f, 0.5f), DarkWood, "Planks"); b.S("Window frame", V(0, 4.3f, 1.72f), V(0.8f, 0.9f, 0.16f), DarkWood, "Wood", V(-10, 0, 0));
                b.S("Cylinder", V(0, 6.6f, 1.7f), V(0.3f, 1.4f, 0.3f), DarkWood, "Wood", V(90, 0, 0));
                var hub = b.Add(Make.Group("Sails", V(0, 6.6f, 2.45f), V(0, 0, 12))); b.S("Sphere", V(0, 0, 0), V(0.55f, 0.55f, 0.4f), DarkWood, "Wood", default, hub.id);
                for (int i = 0; i < 4; i++) { var arm = b.Add(Make.Group("Sail", V(0, 0, 0), V(0, 0, i * 90), hub.id)); b.S("Cube", V(0, 1.9f, 0), V(0.12f, 3.8f, 0.1f), DarkWood, "Wood", default, arm.id); b.S("Gate bars", V(0.42f, 2.3f, 0), V(0.8f, 2.8f, 0.06f), WoodCol, "Wood", default, arm.id); b.S("Cube", V(0.42f, 2.3f, -0.04f), V(0.78f, 2.76f, 0.02f), "#F2ECDC", "Fabric", default, arm.id); }
            });
            Piece("Buildings", "Town house", b =>
            {
                const string wall = "#B5654E", trim = "#F2EEE4";
                b.S("Floor", V(0, 0.05f, 0), V(7, 0.1f, 6), WoodCol, "Planks");
                b.S("Wall with door", V(-1.6f, 1.55f, 2.9f), V(3.8f, 2.9f, 0.2f), wall, "Bricks"); b.S("Wall with window", V(1.9f, 1.55f, 2.9f), V(3.2f, 2.9f, 0.2f), wall, "Bricks"); b.S("Wall with two windows", V(0, 1.55f, -2.9f), V(7, 2.9f, 0.2f), wall, "Bricks"); foreach (var s in Both) b.S("Wall", V(3.39f * s, 1.55f, 0), V(5.78f, 2.9f, 0.2f), wall, "Bricks", V(0, 90, 0));
                // The upstairs floor leaves a gap over the stairs.
                b.S("Stairs", V(-2.75f, 1.6f, 0.1f), V(1, 3, 3.9f), WoodCol, "Planks"); b.S("Cube", V(0.6f, 3, 0), V(5.7f, 0.2f, 5.98f), WoodCol, "Planks"); b.S("Cube", V(-2.87f, 3, -2.42f), V(1.24f, 0.2f, 1.14f), WoodCol, "Planks"); b.S("Cube", V(-2.87f, 3, 2.52f), V(1.24f, 0.2f, 0.94f), WoodCol, "Planks"); b.S("Railing", V(-2.2f, 3.55f, -0.4f), V(2.9f, 0.9f, 0.06f), trim, "Wood", V(0, 90, 0));
                b.Walls(7, 6, 3.1f, 2.7f, trim, "Plaster", "Wall with two windows", "Wall with two windows", "Wall with window"); b.S("Cube", V(0, 3.05f, 2.98f), V(7.1f, 0.16f, 0.14f), trim, "Wood");
                b.S("Window frame", V(1.9f, 1.7f, 2.9f), V(1.36f, 1.24f, 0.28f), trim, "Wood"); foreach (var s in Both) b.S("Window frame", V(1.68f * s, 4.59f, 2.9f), V(1.76f, 1.16f, 0.28f), "#4A5A64", "Wood");
                b.Roof(7, 6, 5.8f, 2.2f, "#4B4F58", trim, "Plaster"); b.S("Cube", V(2.2f, 7.9f, -1.2f), V(0.7f, 2, 0.7f), wall, "Bricks"); b.S("Cube", V(2.2f, 8.95f, -1.2f), V(0.86f, 0.12f, 0.86f), "#5B5650", "Concrete");
                b.S("Cube", V(-1.6f, 0.05f, 3.4f), V(1.7f, 0.1f, 0.8f), StoneCol, "Stone"); b.S("Gable roof", V(-1.6f, 2.72f, 3.35f), V(1.8f, 0.5f, 0.9f), "#4B4F58", "Shingles"); foreach (var s in Both) b.S("Cube", V(-1.6f + 0.75f * s, 1.28f, 3.7f), V(0.1f, 2.4f, 0.1f), trim, "Wood");
            });
            Piece("Buildings", "Log cabin", b =>
            {
                b.S("Floor", V(0, 0.05f, 0.7f), V(6.2f, 0.1f, 6.6f), WoodCol, "Planks");
                for (int i = 0; i < 7; i++)
                {
                    float y = 0.24f + i * 0.38f; string c = i % 2 == 0 ? "#8A6040" : "#7D5638";
                    foreach (var s in Both) b.S("Cylinder", V(2.8f * s, i == 6 ? y : y + 0.19f, 0), V(0.42f, i == 6 ? 5 : 5.6f, 0.42f), c, "Bark", V(90, 0, 0)); b.S("Cylinder", V(0, y, -2.4f), V(0.42f, 6.3f, 0.42f), c, "Bark", V(0, 0, 90));
                    if (i == 6) b.S("Cylinder", V(0, y, 2.4f), V(0.42f, 6.3f, 0.42f), c, "Bark", V(0, 0, 90)); else foreach (var s in Both) b.S("Cylinder", V(1.875f * s, y, 2.4f), V(0.42f, 2.55f, 0.42f), c, "Bark", V(0, 0, 90));
                }
                b.Roof(5.8f, 5, 2.75f, 1.9f, "#5B6B4A", "#8A6040", "Planks", false, 0.6f); b.S("Cube", V(0, 2.72f, 3.4f), V(6.4f, 0.1f, 2), "#5B6B4A", "Shingles", V(12, 0, 0)); foreach (var x in new[] { -2.9f, -0.95f, 0.95f, 2.9f }) b.S("Cylinder", V(x, 1.33f, 3.85f), V(0.18f, 2.5f, 0.18f), "#7D5638", "Bark");
                b.S("Cube", V(3.35f, 2.3f, -0.4f), V(0.8f, 4.6f, 1.1f), StoneCol, "Cobblestone"); b.S("Cube", V(3.35f, 4.7f, -0.4f), V(0.95f, 0.2f, 1.25f), "#7E7A74", "Stone"); foreach (var s in Both) b.S("Railing", V(1.92f * s, 0.55f, 3.85f), V(1.8f, 0.9f, 0.08f), "#7D5638", "Wood");
            });
            Piece("Buildings", "Barn", b =>
            {
                const string red = "#9C3B30", trim = "#F2EEE4";
                b.S("Floor", V(0, 0.04f, 0), V(8, 0.08f, 10), "#8A7350", "Dirt"); b.Walls(8, 10, 0.08f, 3.5f, red, "Planks", "Wall with wide door", "Wall", "Wall with two windows"); b.Roof(10, 8, 3.58f, 2.8f, "#4F4A46", red, "Planks", true, 0.5f);
                foreach (var s in Both)
                {
                    var door = b.Add(Make.Group(s < 0 ? "Left door" : "Right door", V(2.42f * s, 0.12f, 5.06f), V(0, 100 * s, 0))); float mid = -1.18f * s;
                    b.S("Cube", V(mid, 1.35f, 0), V(2.34f, 2.7f, 0.08f), red, "Planks", default, door.id); foreach (var y in new[] { 0.1f, 2.6f }) b.S("Cube", V(mid, y, 0), V(2.34f, 0.18f, 0.13f), trim, "Wood", default, door.id); foreach (var e in Both) b.Rod("Cube", V(mid - 1.05f * e, 0.15f, 0), V(mid + 1.05f * e, 2.55f, 0), 0.12f, trim, "Wood", door.id);
                    b.S("Cube", V(2.5f * s, 1.5f, 5.02f), V(0.2f, 2.86f, 0.1f), trim, "Wood");
                }
                b.S("Cube", V(0, 2.95f, 5.02f), V(5.2f, 0.2f, 0.1f), trim, "Wood"); b.S("Cube", V(0, 4.6f, 5), V(1.3f, 1.3f, 0.1f), trim, "Wood"); b.S("Cube", V(0, 4.6f, 5.03f), V(1.1f, 1.1f, 0.1f), "#4A2A22", "Planks");
                foreach (var (x, y, z) in new[] { (-2.8f, 0.45f, -3.6f), (-1.5f, 0.45f, -3.7f), (-2.2f, 1.17f, -3.6f) }) b.S("Rounded cube", V(x, y, z), V(1.2f, 0.74f, 0.8f), "#D9B65A", "Carpet");
            });
            Piece("Buildings", "Church", b =>
            {
                const string wall = "#EFEBE1", roof = "#4B5563";
                b.S("Floor", V(0, 0.1f, 0), V(7.4f, 0.2f, 12.4f), StoneCol, "Tiles"); b.S("Cube", V(0, 0.05f, 6.7f), V(3, 0.1f, 1.2f), StoneCol, "Stone"); b.S("Wall with pointed arch", V(0, 2.2f, 5.9f), V(7, 4, 0.2f), wall, "Plaster"); b.S("Wall with round window", V(0, 2.2f, -5.9f), V(7, 4, 0.2f), wall, "Plaster"); b.S("Cylinder", V(0, 2.4f, -5.9f), V(2.3f, 0.04f, 1.78f), "#7FA6E8B0", "Checker", V(90, 0, 0)).Glow(0.6f);
                foreach (var s in Both)
                {
                    foreach (var z in Both) b.S("Wall with two windows", V(3.39f * s, 2.2f, 2.89f * z), V(5.8f, 4, 0.2f), wall, "Plaster", V(0, 90, 0)); for (int i = -1; i <= 1; i++) b.S("Cube", V(3.6f * s, 1.7f, i * 2.9f), V(0.4f, 3, 0.5f), StoneCol, "Stone");
                    for (int i = 0; i < 3; i++) { b.S("Cube", V(1.75f * s, 0.62f, 2.4f - i * 1.8f), V(2, 0.07f, 0.45f), WoodCol, "Wood"); b.S("Cube", V(1.75f * s, 0.75f, 2.65f - i * 1.8f), V(2, 1, 0.07f), WoodCol, "Wood"); }
                }
                b.S("Cube", V(0, 0.7f, -4.4f), V(1.8f, 1, 0.8f), "#E4DFD3", "Marble"); b.Roof(12, 7, 4.2f, 3.2f, roof, wall, "Plaster", true);
                var top = b.Add(Make.Group("Bell tower", V(0, 6.4f, 4.6f))); b.S("Cube", V(0, 0.6f, 0), V(2, 2.4f, 2), wall, "Plaster", default, top.id); foreach (var x in Both) foreach (var z in Both) b.S("Cube", V(0.85f * x, 2.5f, 0.85f * z), V(0.26f, 1.4f, 0.26f), wall, "Plaster", default, top.id);
                b.S("Bell", V(0, 2.65f, 0), V(0.9f, 0.95f, 0.9f), Gold, "Metal", default, top.id).Shiny(0.8f, 0.9f); b.S("Cube", V(0, 3.25f, 0), V(2.2f, 0.16f, 2.2f), wall, "Plaster", default, top.id); b.S("Pyramid", V(0, 4.8f, 0), V(2.2f, 3, 2.2f), roof, "Shingles", default, top.id); b.S("Cube", V(0, 6.65f, 0), V(0.1f, 1, 0.1f), Gold, "Plain", default, top.id).Shiny(0.8f, 0.9f); b.S("Cube", V(0, 6.8f, 0), V(0.56f, 0.1f, 0.1f), Gold, "Plain", default, top.id).Shiny(0.8f, 0.9f);
            });
            Piece("Buildings", "School", b =>
            {
                const string wall = "#C98F5A", trim = "#F2EEE4";
                b.S("Floor", V(0, 0.05f, 0), V(14, 0.1f, 8), "#C9C2B2", "Tiles"); foreach (var s in Both) { b.S("Wall with two windows", V(4.7f * s, 1.8f, 3.9f), V(4.6f, 3.4f, 0.2f), wall, "Bricks"); b.S("Wall with two windows", V(3.5f * s, 1.8f, -3.9f), V(7, 3.4f, 0.2f), wall, "Bricks"); b.S("Wall with window", V(6.89f * s, 1.8f, 0), V(7.78f, 3.4f, 0.2f), wall, "Bricks", V(0, 90, 0)); foreach (var x in Both) b.S("Window frame", V(4.7f * s + 1.104f * x, 1.97f, 3.9f), V(1.18f, 1.44f, 0.28f), trim, "Wood"); }
                b.S("Wall with wide door", V(0, 1.8f, 3.9f), V(4.8f, 3.4f, 0.2f), wall, "Bricks"); b.S("Cube", V(0, 3.6f, 0), V(14.4f, 0.24f, 8.4f), trim, "Concrete").Named("Roof"); foreach (var s in Both) b.S("Cube", V(0, 3.95f, 4 * s), V(14.2f, 0.5f, 0.2f), wall, "Bricks"); foreach (var s in Both) b.S("Cube", V(7 * s, 3.95f, 0), V(0.2f, 0.5f, 7.8f), wall, "Bricks");
                b.S("Front steps", V(0, 0.05f, 5.75f), V(4.6f, 0.1f, 0.9f), StoneCol, "Concrete", V(0, 180, 0)); b.S("Cube", V(0, 0.05f, 4.65f), V(4.6f, 0.1f, 1.3f), StoneCol, "Concrete"); foreach (var x in new[] { -1.95f, 1.95f }) b.S("Pillar", V(x, 1.8f, 5), V(0.42f, 3.4f, 0.42f), trim, "Marble"); b.S("Cube", V(0, 3.66f, 4.7f), V(4.8f, 0.36f, 1.4f), trim, "Marble"); b.S("Gable roof", V(0, 4.44f, 4.7f), V(5, 1.2f, 1.4f), trim, "Marble");
                b.S("Cylinder", V(0, 4.3f, 5.42f), V(0.66f, 0.06f, 0.66f), "#FFFFFF", "Plain", V(90, 0, 0)); b.S("Cube", V(0, 4.38f, 5.46f), V(0.04f, 0.2f, 0.02f), Iron).Ghost(); b.S("Cube", V(0.1f, 4.3f, 5.46f), V(0.24f, 0.04f, 0.02f), Iron).Ghost(); b.Words("SCHOOL", V(0, 3.66f, 5.42f), 0.3f, "#2F3A44");
            });
            Piece("Buildings", "Garage", b =>
            {
                const string wall = "#D8D3C6";
                b.S("Floor", V(0, 0.04f, 0), V(5, 0.08f, 6.4f), "#A9A59C", "Concrete"); b.Walls(5, 6.4f, 0.08f, 2.9f, wall, "Planks", "Wall with wide door", "Wall", "Wall with window"); b.Roof(6.4f, 5, 2.98f, 1.3f, "#5B5650", wall, "Planks", true);
                var door = b.Add(Make.Group("Rolling door", V(0, 2.14f, 3.02f))); for (int i = 0; i < 2; i++) b.S("Cube", V(0, 0.09f + i * 0.4f, 0), V(3.04f, 0.37f, 0.07f), "#F2EEE4", "Metal", default, door.id);
                b.S("Cube", V(0, 0.9f, -2.6f), V(3, 0.08f, 0.7f), WoodCol, "Wood"); foreach (var s in Both) b.S("Cube", V(1.4f * s, 0.47f, -2.6f), V(0.1f, 0.78f, 0.6f), DarkWood, "Wood"); b.S("Rounded cube", V(-0.8f, 1.06f, -2.6f), V(0.5f, 0.24f, 0.26f), "#C93A34").Shiny(0.6f); for (int i = 0; i < 3; i++) b.S("Donut", V(1.75f, 0.2f + i * 0.24f, -1.9f), V(0.7f, 0.24f, 0.7f), "#1C1C1E");
            });
            Piece("Buildings", "Apartments", b =>
            {
                const string wall = "#A9674F", trim = "#E9E2D2";
                b.S("Cube", V(0, 6.3f, 0), V(10, 12.6f, 7), wall, "Bricks"); b.S("Cube", V(0, 0.4f, 0), V(10.2f, 0.8f, 7.2f), "#7E7A74", "Stone"); b.S("Cube", V(0, 12.75f, 0), V(10.4f, 0.4f, 7.4f), trim, "Concrete"); b.S("Cube", V(2.6f, 13.7f, -1.2f), V(2.4f, 1.7f, 2.4f), trim, "Concrete");
                for (int f = 0; f < 4; f++) for (int i = 0; i < 4; i++)
                {
                    float x = -3.75f + i * 2.5f, y = 2.05f + f * 3; bool lit = (f * 5 + i * 3) % 4 == 0, porch = f > 0 && (i == 1 || i == 2);
                    foreach (var s in Both) { if (s > 0 && f == 0 && i == 1) continue; b.S("Cube", V(x, y, 3.51f * s), V(1.3f, 1.6f, 0.06f), lit ? "#FFD98A" : "#5D7F94").Shiny(0.9f).Glow(lit ? 0.9f : 0).Ghost(); }
                    if (f > 0 || i != 1) b.S("Window frame", V(x, y, 3.55f), V(1.5f, 1.8f, 0.12f), trim, "Wood").Ghost();
                    if (porch) { b.S("Cube", V(x, y - 1.05f, 4.1f), V(2, 0.14f, 1.2f), trim, "Concrete"); b.S("Railing", V(x, y - 0.5f, 4.66f), V(2, 0.96f, 0.07f), Iron); }
                }
                b.S("Cube", V(-1.25f, 1.25f, 3.6f), V(1.6f, 2.5f, 0.2f), trim, "Concrete"); b.S("Cube", V(-1.25f, 1.15f, 3.7f), V(1.2f, 2.3f, 0.06f), "#3B2E28", "Planks"); b.S("Cube", V(-1.25f, 2.75f, 4.2f), V(2.2f, 0.12f, 1.4f), "#4F6B57"); b.S("Cube", V(-1.25f, 0.06f, 4.2f), V(2, 0.12f, 1.2f), StoneCol, "Concrete");
            });
            Piece("Buildings", "Office tower", b =>
            {
                b.S("Cube", V(0, 0.1f, 0), V(10, 0.2f, 10), StoneCol, "Tiles"); b.S("Cube", V(0, 1.9f, 0), V(7, 3.4f, 7), "#8FC1D9").Shiny(0.95f, 0.3f); foreach (var x in Both) foreach (var z in Both) b.S("Cube", V(3.75f * x, 14, 3.75f * z), V(0.6f, 27.6f, 0.6f), Iron, "Metal").Shiny(0.6f, 0.5f);
                b.S("Cube", V(0, 15.7f, 0), V(7.7f, 24.2f, 7.7f), "#5C8FB3").Shiny(0.95f, 0.5f); for (int i = 0; i < 9; i++) b.S("Cube", V(0, 3.7f + i * 3, 0), V(8, 0.45f, 8), "#D5D9DC", "Concrete"); b.S("Cube", V(0, 28, 0), V(8.4f, 0.6f, 8.4f), Iron);
                foreach (var s in Both) for (int i = -1; i <= 1; i++) { b.S("Cube", V(i * 1.9f, 15.7f, 3.87f * s), V(0.14f, 24.2f, 0.14f), "#D5D9DC").Ghost(); b.S("Cube", V(3.87f * s, 15.7f, i * 1.9f), V(0.14f, 24.2f, 0.14f), "#D5D9DC").Ghost(); }
                b.S("Cube", V(0, 1.4f, 3.55f), V(2.4f, 2.4f, 0.1f), "#22303C").Shiny(0.95f); b.S("Cube", V(0, 1.4f, 3.61f), V(0.06f, 2.4f, 0.04f), Steel); b.S("Cube", V(0, 2.85f, 4.4f), V(3.6f, 0.14f, 1.8f), Iron); b.S("Cube", V(-1.6f, 29, -1), V(3, 1.4f, 2.6f), "#A9A59C", "Metal"); b.S("Cylinder", V(2, 31, 1.6f), V(0.14f, 5.6f, 0.14f), Steel).Shiny(0.7f, 0.8f); b.S("Sphere", V(2, 33.9f, 1.6f), V(0.3f, 0.3f, 0.3f), "#E03A30").Glow(3);
            });
            Piece("Buildings", "Greenhouse", b =>
            {
                const string frame = "#F2F4F2"; float a = Mathf.Atan2(1.1f, 2) / MathX.Deg;
                b.S("Floor", V(0, 0.04f, 0), V(4, 0.08f, 6), "#A9A59C", "Tiles"); foreach (var x in new[] { -1.95f, 1.95f }) foreach (var z in new[] { -2.95f, 0, 2.95f }) b.S("Cube", V(x, 1.15f, z), V(0.1f, 2.3f, 0.1f), frame);
                foreach (var s in Both)
                {
                    b.S("Cube", V(1.95f * s, 1.15f, 0), V(0.03f, 2.2f, 5.8f), Glass).Shiny(0.95f); b.S("Cube", V(1.95f * s, 2.3f, 0), V(0.1f, 0.1f, 6), frame); b.S("Cube", V(1.95f * s, 0.9f, 0), V(0.07f, 0.06f, 5.9f), frame);
                    b.S("Cube", V(1 * s, 2.85f, 0), V(2.28f, 0.03f, 6), Glass, "Plain", V(0, 0, -a * s)).Shiny(0.95f); for (int i = -2; i <= 2; i++) b.S("Cube", V(1 * s, 2.87f, i * 1.475f), V(2.3f, 0.06f, 0.06f), frame, "Plain", V(0, 0, -a * s));
                    b.S("Triangle", V(0, 2.84f, 2.95f * s), V(3.9f, 1.08f, 0.03f), Glass).Shiny(0.95f); b.S("Cube", V(0, 2.3f, 2.95f * s), V(3.9f, 0.1f, 0.1f), frame);
                    b.S("Cube", V(1.35f * s, 1.15f, 2.95f), V(1.1f, 2.2f, 0.03f), Glass).Shiny(0.95f); b.S("Cube", V(0.78f * s, 1.15f, 2.95f), V(0.08f, 2.3f, 0.08f), frame);
                    b.S("Open box", V(1.3f * s, 0.38f, -0.4f), V(0.9f, 0.6f, 4.6f), WoodCol, "Planks"); b.S("Cube", V(1.3f * s, 0.55f, -0.4f), V(0.8f, 0.1f, 4.2f), "#5A4028", "Dirt"); for (int i = 0; i < 5; i++) { b.S("Rock", V(1.3f * s, 0.85f, -2.2f + i * 0.9f), V(0.6f, 0.65f, 0.6f), i % 2 == 0 ? Leaf : "#6C9A46", "Leaves", V(0, i * 60, 0)).Ghost(); b.S("Sphere", V((1.3f - 0.22f) * s, 0.95f, -2.1f + i * 0.9f), V(0.13f, 0.13f, 0.13f), s < 0 ? "#D9432F" : "#E8C547").Ghost(); }
                }
                b.S("Cube", V(0, 3.4f, 0), V(0.1f, 0.1f, 6), frame); b.S("Cube", V(0, 1.15f, -2.95f), V(3.8f, 2.2f, 0.03f), Glass).Shiny(0.95f);
            });
            Piece("Buildings", "Treehouse", b =>
            {
                b.Rod("Cut cone", V(0, 0, -2.5f), V(0, 7, -2.5f), 1.6f, "#7A5A3E", "Bark"); for (int i = 0; i < 5; i++) { float a = (i * 72 + 36) * MathX.Deg; b.Rod("Cone", V(Mathf.Sin(a) * 0.5f, 0.5f, Mathf.Cos(a) * 0.5f - 2.5f), V(Mathf.Sin(a) * 1.4f, 0.02f, Mathf.Cos(a) * 1.4f - 2.5f), 0.55f, "#7A5A3E", "Bark"); }
                b.S("Cube", V(0, 2.9f, 0), V(5, 0.2f, 5), WoodCol, "Planks"); foreach (var x in Both) { b.Rod("Cylinder", V(0.3f * x, 1.3f, -2.2f), V(1.9f * x, 2.8f, -0.6f), 0.2f, DarkWood, "Bark"); b.S("Cylinder", V(2.25f * x, 1.4f, 2.2f), V(0.24f, 2.8f, 0.24f), DarkWood, "Bark"); }
                var hut = b.Add(Make.Group("Hut", V(0, 3, -0.45f))); b.S("Wall with door", V(0, 1.4f, 1.4f), V(3.6f, 2.8f, 0.14f), "#B98A5A", "Planks", default, hut.id); b.S("Wall", V(0, 1.4f, -1.4f), V(3.6f, 2.8f, 0.14f), "#B98A5A", "Planks", default, hut.id); b.S("Cube", V(0, 2.08f, 1.42f), V(1.24f, 0.12f, 0.2f), DarkWood, "Wood", default, hut.id);
                foreach (var s in Both) { b.S("Wall with window", V(1.72f * s, 1.4f, 0), V(2.66f, 2.8f, 0.14f), "#B98A5A", "Planks", V(0, 90, 0), hut.id); b.S("Cube", V(0, 3.38f, 0.95f * s), V(4.3f, 0.12f, 2.2f), "#8C4A3A", "Shingles", V(32 * s, 0, 0), hut.id).Named("Roof"); b.S("Gable end", V(1.72f * s, 3.25f, 0), V(2.8f, 0.9f, 0.12f), "#B98A5A", "Planks", V(0, 90, 0), hut.id); b.S("Cube", V(0.56f * s, 1.01f, 1.42f), V(0.12f, 2.02f, 0.2f), DarkWood, "Wood", default, hut.id); }
                b.S("Stairs", V(-1.7f, 1.5f, 4.35f), V(1.1f, 3, 3.7f), WoodCol, "Planks", V(0, 180, 0)); b.S("Railing", V(0.68f, 3.45f, 2.44f), V(3.6f, 0.9f, 0.08f), DarkWood, "Wood"); foreach (var s in Both) b.S("Railing", V(2.44f * s, 3.45f, 0), V(4.9f, 0.9f, 0.08f), DarkWood, "Wood", V(0, 90, 0));
                foreach (var (x, y, z, s, c) in new[] { (0f, 8.4f, -2.4f, 4.8f, Leaf), (1.9f, 7.4f, -2.7f, 3f, "#6C9A46"), (-1.9f, 7.5f, -2f, 3.2f, "#547F38"), (0.4f, 7.6f, -0.6f, 2.8f, "#6C9A46"), (0f, 7.3f, -4.2f, 3f, "#547F38") }) b.S("Rock", V(x, y, z), V(s, s * 0.75f, s), c, "Leaves").Ghost();
            });
            Piece("Buildings", "Round hut", b =>
            {
                b.S("Cylinder", V(0, 0.05f, 0), V(5.6f, 0.1f, 5.6f), "#A88A5E", "Dirt"); for (int i = 0; i < 22; i++) { if (i == 0 || i == 1 || i == 21) continue; float a = i * 360f / 22 * MathX.Deg; b.S("Cylinder", V(Mathf.Sin(a) * 2.4f, 1.2f, Mathf.Cos(a) * 2.4f), V(0.72f, 2.4f, 0.4f), i % 2 == 0 ? "#C9A877" : "#BD9A68", "Plaster", V(0, i * 360f / 22, 0)); }
                b.S("Cone", V(0, 3.55f, 0), V(6.8f, 2.5f, 6.8f), "#C7A552", "Carpet").Named("Roof"); b.S("Cone", V(0, 4.5f, 0), V(2.6f, 1.2f, 2.6f), "#B5923F", "Carpet").Named("Roof top"); foreach (var s in Both) b.S("Cylinder", V(1.12f * s, 1.2f, 2.35f), V(0.2f, 2.4f, 0.2f), DarkWood, "Bark"); b.S("Cylinder", V(0, 2.3f, 2.4f), V(0.2f, 2.6f, 0.2f), DarkWood, "Bark", V(0, 0, 90));
                b.S("Rounded cylinder", V(-1.2f, 0.25f, -1.1f), V(1, 0.3f, 1), "#8C3B3B", "Carpet"); b.S("Vase", V(1.4f, 0.45f, -1), V(0.5f, 0.7f, 0.5f), "#B8643C", "Plain");
            });
            Piece("Buildings", "Temple", b =>
            {
                const string rock = "#E4DCC8";
                for (int i = 0; i < 3; i++) b.S("Cube", V(0, 0.14f + i * 0.28f, 0), V(11.2f - i * 0.8f, 0.28f, 15.2f - i * 0.8f), rock, "Stone");
                foreach (var s in Both) { for (int i = 0; i < 6; i++) b.S("Fluted pillar", V(4.1f * s, 3.04f, -6.1f + i * 2.44f), V(0.95f, 4.4f, 0.95f), rock, "Marble"); foreach (var x in Both) b.S("Fluted pillar", V(1.45f * x, 3.04f, 6.1f * s), V(0.95f, 4.4f, 0.95f), rock, "Marble"); }
                b.S("Cube", V(0, 5.6f, 0), V(9.6f, 0.72f, 13.6f), rock, "Marble").Named("Roof beam"); b.S("Gable roof", V(0, 6.86f, 0), V(10.2f, 1.8f, 14.2f), "#C98F5A", "Shingles"); foreach (var s in Both) b.S("Triangle", V(0, 6.76f, 7.08f * s), V(8.6f, 1.4f, 0.1f), rock, "Marble").Named("Roof end");
                b.S("Wall with wide door", V(0, 3.04f, 3.6f), V(5.4f, 4.4f, 0.3f), rock, "Marble"); b.S("Wall", V(0, 3.04f, -3.9f), V(5.4f, 4.4f, 0.3f), rock, "Marble"); foreach (var s in Both) b.S("Wall", V(2.54f * s, 3.04f, -0.15f), V(7.18f, 4.4f, 0.3f), rock, "Marble", V(0, 90, 0));
                b.S("Cube", V(0, 1.24f, -2.6f), V(1.6f, 0.8f, 1), "#C4BDAD", "Marble"); b.S("Bowl", V(0, 1.82f, -2.6f), V(0.9f, 0.36f, 0.9f), Gold).Shiny(0.8f, 0.9f); b.Add(Make.Effect("Fire", V(0, 1.86f, -2.6f), 0.7f)); b.Add(Make.Light(V(0, 2.8f, -2.2f), "#FF9A4A", 4, 9, "", 0.5f));
            });

            // ---- Castle ----
            Piece("Castle", "Castle tower", b =>
            {
                b.S("Cut cone", V(0, 0.5f, 0), V(5.4f, 1, 5.4f), "#7E7A74", "Stone"); b.S("Cylinder", V(0, 3.9f, 0), V(4, 7.2f, 4), StoneCol, "Bricks"); b.S("Cylinder", V(0, 7.7f, 0), V(4.8f, 0.7f, 4.8f), "#7E7A74", "Stone");
                for (int i = 0; i < 10; i++) { float a = i * 36 * MathX.Deg; b.S("Cube", V(Mathf.Sin(a) * 2.18f, 8.4f, Mathf.Cos(a) * 2.18f), V(0.75f, 0.8f, 0.38f), StoneCol, "Stone", V(0, i * 36, 0)); }
                b.S("Wall with pointed arch", V(0, 1.3f, 2.1f), V(3, 2.6f, 0.9f), "#7E7A74", "Stone"); b.S("Cube", V(0, 1.05f, 2.05f), V(1, 2.1f, 0.3f), DarkWood, "Planks");
                for (int i = 0; i < 4; i++) { float a = (i * 90 + 45) * MathX.Deg; b.S("Cube", V(Mathf.Sin(a) * 1.96f, 4.6f, Mathf.Cos(a) * 1.96f), V(0.18f, 1.1f, 0.14f), "#26231F", "Plain", V(0, i * 90 + 45, 0)).Ghost(); }
                b.S("Cylinder", V(0, 9.4f, 0), V(0.08f, 2.8f, 0.08f), DarkWood, "Wood"); b.S("Waving flag", V(0.62f, 10.35f, 0), V(1.2f, 0.75f, 0.24f), "#A5342E", "Fabric").Ghost();
            });
            Piece("Castle", "Castle wall", b => { b.S("Cube", V(0, 2, 0), V(6, 4, 1.4f), StoneCol, "Bricks"); b.S("Cube", V(0, 0.25f, 0), V(6, 0.5f, 1.8f), "#7E7A74", "Stone"); b.S("Battlements", V(0, 4.57f, 0.55f), V(6, 1.2f, 0.34f), StoneCol, "Bricks"); b.S("Cube", V(0, 4.17f, -0.62f), V(6, 0.4f, 0.2f), StoneCol, "Bricks"); });
            Piece("Castle", "Castle gate", b =>
            {
                b.S("Wall with pointed arch", V(0, 2.75f, 0), V(7, 5.5f, 1.6f), StoneCol, "Bricks"); b.S("Battlements", V(0, 6, 0.6f), V(5, 1.1f, 0.34f), StoneCol, "Bricks"); b.S("Battlements", V(0, 6, -0.6f), V(5, 1.1f, 0.34f), StoneCol, "Bricks");
                var bars = b.S("Gate bars", V(0, 3.75f, 0), V(2.3f, 2.4f, 0.14f), Iron, "Metal"); bars.name = "Portcullis"; bars.Shiny(0.5f, 0.8f);
                foreach (var s in Both)
                {
                    b.S("Cylinder", V(3.4f * s, 3.4f, 0), V(2.8f, 6.8f, 2.8f), StoneCol, "Bricks"); b.S("Cylinder", V(3.4f * s, 6.95f, 0), V(3.3f, 0.5f, 3.3f), "#7E7A74", "Stone"); b.S("Cone", V(3.4f * s, 8.4f, 0), V(3.4f, 2.4f, 3.4f), "#4A5A78", "Shingles");
                    b.S("Banner", V(1.72f * s, 3.7f, 0.84f), V(0.7f, 1.9f, 0.04f), "#A5342E", "Fabric").Ghost(); b.S("Cube", V(3.4f * s, 4.4f, 1.38f), V(0.18f, 1, 0.12f), "#26231F").Ghost();
                }
            });
            Piece("Castle", "Castle keep", b =>
            {
                b.S("Floor", V(0, 0.1f, 0), V(11, 0.2f, 11), "#7E7A74", "Cobblestone"); b.Walls(10, 10, 0.2f, 7, StoneCol, "Bricks", "Wall with pointed arch", "Wall with two windows", "Wall with two windows"); b.S("Cube", V(0, 7.3f, 0), V(10.3f, 0.3f, 10.3f), "#7E7A74", "Stone");
                for (int i = 0; i < 4; i++) { float a = i * 90 * MathX.Deg; b.S("Battlements", V(Mathf.Sin(a) * 4.98f, 7.95f, Mathf.Cos(a) * 4.98f), V(8.4f, 1.1f, 0.34f), StoneCol, "Bricks", V(0, i * 90, 0)); }
                foreach (var x in Both) foreach (var z in Both) { b.S("Cylinder", V(4.9f * x, 4.7f, 4.9f * z), V(2.4f, 9.4f, 2.4f), StoneCol, "Bricks"); b.S("Cylinder", V(4.9f * x, 9.5f, 4.9f * z), V(2.9f, 0.4f, 2.9f), "#7E7A74", "Stone"); b.S("Cone", V(4.9f * x, 11, 4.9f * z), V(3, 2.6f, 3), "#4A5A78", "Shingles"); }
                foreach (var s in Both) { b.S("Banner", V(2.5f * s, 4.4f, 5.04f), V(1, 2.8f, 0.05f), "#A5342E", "Fabric").Ghost(); b.S("Pillar", V(2.2f * s, 3.65f, 0), V(0.7f, 7, 0.7f), "#9A9893", "Stone"); }
                b.S("Cube", V(0, 0.22f, 0.6f), V(1.8f, 0.05f, 8), "#8E2F3A", "Carpet"); b.S("Cube", V(0, 0.35f, -3.9f), V(4, 0.3f, 1.8f), "#9A9893", "Stone");
            });

            // ---- Structures ----
            Piece("Structures", "Door", b =>
            {
                // The root sits on the hinge, so rotating the whole piece by 90 on Y swings the door open.
                b.S("Cube", V(0.5f, 1.02f, 0), V(1, 2.04f, 0.08f), "#8A5A3A", "Planks").Tiling(0.9f);
                foreach (var y in new[] { 0.35f, 1.65f }) b.S("Cube", V(0.42f, y, 0), V(0.8f, 0.07f, 0.1f), "#2C2A2A").Shiny(0.5f, 0.7f).Ghost();
                foreach (var z in new[] { -0.08f, 0.08f }) b.S("Sphere", V(0.88f, 1, z), V(0.08f, 0.08f, 0.08f), "#D8B04A").Shiny(0.8f, 0.9f).Ghost();
            });
            Piece("Structures", "Fence", b => { for (int i = 0; i < 3; i++) b.S("Fence panel", V(-2 + i * 2, 0.5f, 0), V(2, 1, 0.12f), WoodCol, "Wood"); });
            Piece("Structures", "Bridge", b =>
            {
                b.S("Cube", V(0, 0.6f, 0), V(2.2f, 0.16f, 5), WoodCol, "Planks"); b.S("Ramp", V(0, 0.34f, -3.4f), V(2.2f, 0.68f, 1.8f), WoodCol, "Planks"); b.S("Ramp", V(0, 0.34f, 3.4f), V(2.2f, 0.68f, 1.8f), WoodCol, "Planks", V(0, 180, 0));
                foreach (var x in new[] { -1.05f, 1.05f }) { b.S("Cube", V(x, 1.5f, 0), V(0.09f, 0.09f, 5), DarkWood, "Wood"); for (int i = -2; i <= 2; i++) b.S("Cube", V(x, 1.05f, i * 1.2f), V(0.1f, 0.9f, 0.1f), DarkWood, "Wood"); }
            });
            Piece("Structures", "Well", b =>
            {
                b.S("Tube", V(0, 0.45f, 0), V(1.7f, 0.9f, 1.7f), "#8E8A84", "Cobblestone"); b.S("Cylinder", V(0, 0.35f, 0), V(1.32f, 0.02f, 1.32f), "#2E5A78", "Water").Shiny(0.95f);
                foreach (var x in new[] { -0.78f, 0.78f }) b.S("Cube", V(x, 1.4f, 0), V(0.1f, 1.7f, 0.1f), DarkWood, "Wood");
                b.S("Gable roof", V(0, 2.5f, 0), V(1.4f, 0.6f, 2), "#8C4A3A", "Shingles", V(0, 90, 0)); b.S("Cylinder", V(0, 1.85f, 0), V(0.12f, 1.5f, 0.12f), WoodCol, "Wood", V(0, 0, 90));
            });
            Piece("Structures", "Tent", b =>
            {
                const string cloth = "#C98A3C";
                foreach (var s in Both) { b.S("Cube", V(0.65f * s, 0.86f, 0), V(0.05f, 2.16f, 3), cloth, "Fabric", V(0, 0, 37.4f * s)); b.S("Cylinder", V(1.55f * s, 0.06f, 1.3f), V(0.04f, 0.26f, 0.04f), DarkWood, "Wood", V(0, 0, -20 * s)); b.S("Cylinder", V(1.55f * s, 0.06f, -1.3f), V(0.04f, 0.26f, 0.04f), DarkWood, "Wood", V(0, 0, -20 * s)); }
                b.S("Triangle", V(0, 0.84f, -1.46f), V(2.56f, 1.68f, 0.04f), "#B87B32", "Fabric"); b.S("Flat panel", V(0, 0.015f, 0), V(2.5f, 0.03f, 2.96f), "#6B6A52", "Fabric"); b.S("Cylinder", V(0, 0.86f, 1.42f), V(0.05f, 1.72f, 0.05f), DarkWood, "Wood"); b.S("Cylinder", V(0, 1.7f, 0), V(0.05f, 3.1f, 0.05f), DarkWood, "Wood", V(90, 0, 0));
                b.S("Rounded cube", V(-0.55f, 0.12f, -0.2f), V(0.6f, 0.16f, 1.9f), "#4F6A8C", "Fabric"); b.S("Rounded cube", V(-0.55f, 0.2f, -0.95f), V(0.5f, 0.12f, 0.3f), "#E7E2D6", "Fabric");
            });
            Piece("Structures", "Gazebo", b =>
            {
                b.S("Octagon", V(0, 0.15f, 0), V(4.4f, 4.4f, 0.3f), "#D9D2C2", "Planks", V(90, 0, 0)); b.S("Front steps", V(0, 0.15f, 2.35f), V(1.4f, 0.3f, 0.7f), "#D9D2C2", "Planks", V(0, 180, 0));
                for (int i = 0; i < 8; i++)
                {
                    float a = (i * 45 + 22.5f) * MathX.Deg, c = i * 45 * MathX.Deg; b.S("Pillar", V(Mathf.Sin(a) * 2, 1.5f, Mathf.Cos(a) * 2), V(0.22f, 2.4f, 0.22f), "#F4F1EA", "Wood");
                    if (i != 0) b.S("Railing", V(Mathf.Sin(c) * 1.85f, 0.7f, Mathf.Cos(c) * 1.85f), V(1.42f, 0.8f, 0.07f), "#F4F1EA", "Wood", V(0, i * 45, 0));
                }
                b.S("Octagon", V(0, 2.76f, 0), V(4.6f, 4.6f, 0.14f), "#F4F1EA", "Wood", V(90, 0, 0)); b.S("Cone", V(0, 3.5f, 0), V(4.8f, 1.4f, 4.8f), "#4F7A78", "Shingles"); b.S("Sphere", V(0, 4.25f, 0), V(0.24f, 0.3f, 0.24f), Gold).Shiny(0.8f, 0.9f);
            });
            Piece("Structures", "Market stall", b =>
            {
                b.S("Cube", V(0, 0.45f, 0.35f), V(2.4f, 0.9f, 0.7f), WoodCol, "Planks"); b.S("Cube", V(0, 0.93f, 0.35f), V(2.6f, 0.06f, 0.86f), DarkWood, "Wood");
                foreach (var x in Both) { b.S("Cube", V(1.22f * x, 1.25f, 0.62f), V(0.08f, 2.5f, 0.08f), DarkWood, "Wood"); b.S("Cube", V(1.22f * x, 1.4f, -0.7f), V(0.08f, 2.8f, 0.08f), DarkWood, "Wood"); }
                b.S("Cube", V(0, 2.62f, 0.05f), V(2.9f, 0.06f, 2), "#D9534F", "Stripes", V(13, 0, 0));
                string[] fruit = { "#C93A34", "#E59A2F", "#7FA63A" };
                for (int k = 0; k < 3; k++) { float x = -0.8f + k * 0.8f; b.S("Open box", V(x, 1.04f, 0.38f), V(0.66f, 0.16f, 0.5f), WoodCol, "Wood"); for (int i = 0; i < 6; i++) b.S("Sphere", V(x - 0.18f + i % 3 * 0.18f, 1.1f, 0.28f + i / 3 * 0.19f), V(0.17f, 0.17f, 0.17f), fruit[k]).Shiny(0.6f).Ghost(); }
            });
            Piece("Structures", "Dock", b =>
            {
                b.S("Cube", V(0, 0.6f, 0), V(2, 0.12f, 6), "#8E7355", "Planks");
                foreach (var x in Both) for (int i = -1; i <= 1; i++) { b.S("Cylinder", V(1.02f * x, 0.55f, i * 2.7f), V(0.24f, 1.5f, 0.24f), DarkWood, "Bark"); b.S("Donut", V(1.02f * x, 1.08f, i * 2.7f), V(0.38f, 0.12f, 0.38f), "#CDB98C", "Fabric").Ghost(); }
                b.S("Ramp", V(0, 0.33f, -3.7f), V(2, 0.66f, 1.4f), "#8E7355", "Planks");
            });
            Piece("Structures", "Ruins", b =>
            {
                b.S("Floor", V(0, 0.1f, 0), V(6, 0.2f, 4.4f), "#A8A294", "Cobblestone"); b.S("Arch", V(0, 1.75f, -1.7f), V(3.2f, 3.1f, 0.6f), "#B5AE9E", "Stone");
                foreach (var (x, z, h) in new[] { (-2.5f, -1.7f, 3.4f), (2.5f, -1.7f, 2f), (-2.5f, 1.6f, 1.2f), (2.5f, 1.6f, 2.8f) }) { b.S("Fluted pillar", V(x, 0.2f + h / 2, z), V(0.72f, h, 0.72f), "#C4BDAD", "Stone"); if (h < 2.5f) b.S("Rock", V(x, 0.24f + h, z), V(0.62f, 0.34f, 0.62f), "#B5AE9E", "Stone", V(0, x * 40, 0)); }
                b.S("Fluted pillar", V(0.5f, 0.52f, 0.9f), V(0.68f, 2.4f, 0.68f), "#C4BDAD", "Stone", V(90, 68, 0)); b.S("Cube", V(-1.3f, 0.36f, 0.7f), V(0.7f, 0.4f, 0.5f), "#B5AE9E", "Stone", V(0, 28, 9)); b.S("Rock", V(1.9f, 0.3f, 0.3f), V(0.6f, 0.4f, 0.5f), "#A8A294", "Stone");
                b.S("Rock", V(-2.3f, 0.35f, 0.2f), V(0.9f, 0.6f, 0.8f), Leaf, "Leaves").Ghost(); b.S("Rock", V(1.2f, 0.3f, -1.5f), V(0.7f, 0.5f, 0.7f), "#6C9A46", "Leaves", V(0, 50, 0)).Ghost();
            });
            Piece("Structures", "Water tower", b =>
            {
                foreach (var x in Both) foreach (var z in Both) b.Rod("Cube", V(1.7f * x, 0, 1.7f * z), V(1.2f * x, 5.4f, 1.2f * z), 0.2f, DarkWood, "Wood");
                foreach (var s in Both) foreach (var e in Both) { b.Rod("Cube", V(1.6f * e, 0.8f, 1.62f * s), V(-1.28f * e, 4.6f, 1.28f * s), 0.09f, WoodCol, "Wood"); b.Rod("Cube", V(1.62f * s, 0.8f, 1.6f * e), V(1.28f * s, 4.6f, -1.28f * e), 0.09f, WoodCol, "Wood"); }
                b.S("Cylinder", V(0, 5.45f, 0), V(4, 0.2f, 4), DarkWood, "Planks"); b.S("Cylinder", V(0, 7.05f, 0), V(3.4f, 3, 3.4f), "#A9784D", "Planks"); foreach (var y in new[] { 5.9f, 7.05f, 8.2f }) b.S("Cylinder", V(0, y, 0), V(3.46f, 0.1f, 3.46f), Iron).Shiny(0.5f, 0.6f); b.S("Cone", V(0, 9.2f, 0), V(3.9f, 1.3f, 3.9f), "#5B5650", "Shingles");
                b.S("Ladder", V(0, 2.75f, 1.95f), V(0.55f, 5.6f, 0.08f), WoodCol, "Wood", V(0, 180, 0)); b.S("Cylinder", V(0, 2.7f, 0), V(0.24f, 5.4f, 0.24f), Iron, "Metal");
            });

            // ---- Nature ----
            Piece("Nature", "Tree", b =>
            {
                b.S("Cylinder", V(0, 1.1f, 0), V(0.42f, 2.2f, 0.42f), "#7A5A3E", "Bark");
                foreach (var (x, y, z, s, c) in new[] { (0f, 3.1f, 0f, 2.6f, Leaf), (0.8f, 2.7f, 0.3f, 1.7f, "#6C9A46"), (-0.75f, 2.8f, -0.3f, 1.8f, "#547F38"), (0.1f, 3.9f, -0.2f, 1.7f, "#6C9A46"), (-0.1f, 2.7f, 0.8f, 1.5f, Leaf) })
                    b.S("Rock", V(x, y, z), V(s, s * 0.95f, s), c, "Leaves").Ghost();
            });
            Piece("Nature", "Pine tree", b =>
            {
                b.S("Cylinder", V(0, 0.5f, 0), V(0.36f, 1, 0.36f), "#6B4C34", "Bark");
                for (int i = 0; i < 4; i++) { float s = 2.5f - i * 0.52f; b.S("Cone", V(0, 1.5f + i * 0.95f, 0), V(s, 1.7f, s), i % 2 == 0 ? "#3E6B45" : "#467750", "Leaves").Ghost(); }
            });
            Piece("Nature", "Bush", b => { b.S("Rock", V(0, 0.3f, 0), V(1.3f, 0.95f, 1.2f), Leaf, "Leaves").Ghost(); b.S("Rock", V(0.5f, 0.2f, 0.2f), V(0.85f, 0.7f, 0.8f), "#6C9A46", "Leaves", V(0, 60, 0)).Ghost(); });
            Piece("Nature", "Rocks", b => { b.S("Rock", V(0, 0.36f, 0), V(1.6f, 1.1f, 1.3f), "#8E8C88", "Stone"); b.S("Rock", V(0.95f, 0.2f, 0.4f), V(0.8f, 0.6f, 0.7f), "#9A9893", "Stone", V(0, 70, 0)); b.S("Rock", V(-0.7f, 0.12f, 0.7f), V(0.5f, 0.38f, 0.5f), "#85837F", "Stone", V(0, 130, 0)); });
            Piece("Nature", "Flowers", b =>
            {
                var r = new System.Random(9); string[] cols = { "#E8C547", "#D9534F", "#B57EDC", "#F2F2F2" };
                for (int i = 0; i < 9; i++) { float x = (float)r.NextDouble() * 1.2f - 0.6f, z = (float)r.NextDouble() * 1.2f - 0.6f, h = 0.2f + 0.16f * (float)r.NextDouble(); b.S("Cylinder", V(x, h / 2, z), V(0.02f, h, 0.02f), Leaf).Ghost(); b.S("Sphere", V(x, h, z), V(0.1f, 0.05f, 0.1f), cols[i % 4]).Ghost(); }
            });
            Piece("Nature", "Campfire", b =>
            {
                for (int i = 0; i < 9; i++) { float a = i * 40 * MathX.Deg; b.S("Rock", V(Mathf.Cos(a) * 0.55f, 0.08f, Mathf.Sin(a) * 0.55f), V(0.28f, 0.22f, 0.24f), "#85837F", "Stone", V(0, i * 57, 0)); }
                for (int i = 0; i < 3; i++) b.S("Cylinder", V(0, 0.16f, 0), V(0.12f, 0.8f, 0.12f), DarkWood, "Bark", V(0, i * 60, 78));
                b.Add(Make.Effect("Fire", V(0, 0.2f, 0), 1)); b.Add(Make.Light(V(0, 0.8f, 0), "#FF9A4A", 5, 9, "", 0.6f));
            });
            Piece("Nature", "Palm tree", b =>
            {
                var at = V(0, 0, 0);
                for (int i = 0; i < 6; i++) { var next = V(0.028f * (i + 1) * (i + 1), 0.7f * (i + 1), 0); b.Rod("Cut cone", next, at, 0.4f - i * 0.03f, i % 2 == 0 ? "#9C7A55" : "#8C6C4A", "Bark"); at = next; }
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40 * MathX.Deg; bool high = i % 2 == 0; var o = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                    var leaf = b.Rod("Leaf", at - o * 0.1f, at + o * (high ? 1.6f : 1.75f) + Vector3.up * (high ? 0.25f : -0.6f), 0.62f, high ? "#6C9A46" : Leaf, "Leaves").Ghost(); leaf.scale.z = 0.04f;
                }
                for (int i = 0; i < 3; i++) b.S("Sphere", at + V(Mathf.Sin(i * 2.1f) * 0.2f, -0.14f, Mathf.Cos(i * 2.1f) * 0.2f), V(0.24f, 0.26f, 0.24f), "#5A4028", "Bark").Ghost();
            });
            Piece("Nature", "Dead tree", b =>
            {
                const string bark = "#6E6259";
                b.Rod("Cut cone", V(0, 0, 0), V(0.05f, 2.2f, 0), 0.6f, bark, "Bark");
                foreach (var (x, y, z, x2, y2, z2, t) in new[] { (0.05f, 1.9f, 0f, 0.55f, 3.3f, 0.1f, 0.24f), (0.03f, 1.7f, 0f, -0.75f, 2.7f, -0.2f, 0.2f), (0.04f, 2.1f, 0f, -0.1f, 3.5f, 0.35f, 0.18f), (0.02f, 1.35f, 0f, 0.7f, 2f, -0.45f, 0.15f), (0.4f, 2.9f, 0.07f, 1.1f, 3.4f, 0.3f, 0.1f), (-0.5f, 2.38f, -0.13f, -0.7f, 3.3f, 0.15f, 0.1f), (-0.55f, 2.45f, -0.15f, -1.3f, 2.75f, -0.4f, 0.09f), (0.5f, 3.15f, 0.08f, 0.35f, 3.9f, -0.2f, 0.09f) })
                    b.Rod("Cut cone", V(x, y, z), V(x2, y2, z2), t, bark, "Bark");
                for (int i = 0; i < 5; i++) { float a = i * 72 * MathX.Deg; b.Rod("Cone", V(Mathf.Sin(a) * 0.12f, 0.2f, Mathf.Cos(a) * 0.12f), V(Mathf.Sin(a) * 0.62f, 0.01f, Mathf.Cos(a) * 0.62f), 0.2f, bark, "Bark"); }
            });
            Piece("Nature", "Cactus", b =>
            {
                const string green = "#4F8A52";
                b.S("Capsule", V(0, 1.05f, 0), V(0.5f, 2.3f, 0.5f), green, "Stripes").Tiling(0.4f);
                foreach (var (s, y, h) in new[] { (-1, 0.95f, 0.95f), (1, 1.3f, 0.75f) }) { b.Rod("Cylinder", V(0.15f * s, y, 0), V(0.56f * s, y, 0), 0.24f, green); b.S("Sphere", V(0.56f * s, y, 0), V(0.25f, 0.25f, 0.25f), green); b.S("Capsule", V(0.56f * s, y + h / 2 - 0.08f, 0), V(0.27f, h + 0.1f, 0.27f), green, "Stripes").Tiling(0.4f); }
                b.S("Flower", V(0.04f, 2.2f, 0.03f), V(0.26f, 0.26f, 0.08f), "#E86A8A", "Plain", V(80, 0, 0)).Ghost(); b.S("Rock", V(0.5f, 0.08f, 0.35f), V(0.35f, 0.24f, 0.3f), "#B79A72", "Stone");
            });
            Piece("Nature", "Mushrooms", b =>
            {
                foreach (var (x, z, h, c) in new[] { (0f, 0f, 0.7f, "#C8402F"), (0.42f, 0.2f, 0.42f, "#D6573F"), (-0.34f, 0.28f, 0.3f, "#C8402F") })
                {
                    b.S("Cut cone", V(x, h * 0.35f, z), V(h * 0.42f, h * 0.7f, h * 0.42f), "#F0E8D6"); b.S("Dome", V(x, h * 0.84f, z), V(h * 1.1f, h * 0.5f, h * 1.1f), c).Shiny(0.6f);
                    for (int i = 0; i < 6; i++) { float a = (i * 60 + 20) * MathX.Deg, up = i % 2 == 0 ? 0.62f : 0.3f, r = Mathf.Sqrt(1 - up * up) * 0.55f; b.S("Sphere", V(x + Mathf.Sin(a) * r * h, h * (0.59f + up * 0.5f), z + Mathf.Cos(a) * r * h), V(h * 0.15f, h * 0.1f, h * 0.15f), "#FFF8EA").Ghost(); }
                }
            });
            Piece("Nature", "Fallen log", b =>
            {
                b.S("Cylinder", V(0, 0.27f, 0), V(0.56f, 2.6f, 0.56f), "#6B4C34", "Bark", V(0, 0, 90)); foreach (var s in Both) b.S("Cylinder", V(1.3f * s, 0.27f, 0), V(0.48f, 0.04f, 0.48f), "#D2AE7C", "Wood", V(0, 0, 90));
                b.Rod("Cut cone", V(0.5f, 0.4f, 0.05f), V(0.75f, 0.85f, 0.2f), 0.2f, "#6B4C34", "Bark"); foreach (var (x, z) in new[] { (-0.7f, 0.1f), (-0.45f, -0.08f), (-0.9f, -0.1f) }) { b.S("Cylinder", V(x, 0.58f, z), V(0.04f, 0.12f, 0.04f), "#F0E8D6").Ghost(); b.S("Dome", V(x, 0.66f, z), V(0.16f, 0.07f, 0.16f), "#C9935A").Ghost(); }
                b.S("Rock", V(0.1f, 0.52f, 0), V(0.9f, 0.14f, 0.36f), "#6C9A46", "Leaves").Ghost();
            });
            Piece("Nature", "Tree stump", b =>
            {
                b.S("Cylinder", V(0, 0.24f, 0), V(0.72f, 0.48f, 0.72f), "#6B4C34", "Bark"); b.S("Cylinder", V(0, 0.485f, 0), V(0.64f, 0.02f, 0.64f), "#D2AE7C", "Wood"); foreach (var r in new[] { 0.46f, 0.26f }) b.S("Ring", V(0, 0.493f, 0), V(r, 0.02f, r), "#A9784D").Ghost();
                for (int i = 0; i < 5; i++) { float a = (i * 72 + 15) * MathX.Deg; b.Rod("Cone", V(Mathf.Sin(a) * 0.22f, 0.2f, Mathf.Cos(a) * 0.22f), V(Mathf.Sin(a) * 0.68f, 0.01f, Mathf.Cos(a) * 0.68f), 0.24f, "#6B4C34", "Bark"); }
            });
            Piece("Nature", "Pond", b =>
            {
                b.S("Cylinder", V(0, 0.03f, 0), V(3.7f, 0.06f, 2.9f), "#3E7C9A", "Water").Shiny(0.95f).Ghost();
                for (int i = 0; i < 17; i++) { float a = i * 360f / 17 * MathX.Deg, s = 0.42f + 0.2f * ((i * 7) % 5) / 5f; b.S("Rock", V(Mathf.Cos(a) * 1.88f, 0.1f, Mathf.Sin(a) * 1.48f), V(s * 1.3f, s * 0.8f, s), i % 3 == 0 ? "#9A9893" : "#85837F", "Stone", V(0, i * 53, 0)); }
                foreach (var (x, z, r, t) in new[] { (-0.6f, 0.4f, 0.5f, 20f), (0.1f, 0.75f, 0.36f, 140f), (0.75f, -0.3f, 0.46f, 250f) }) b.S("Sliced cylinder", V(x, 0.07f, z), V(r, 0.02f, r), "#5E8C3E", "Plain", V(0, t, 0)).Ghost();
                b.S("Flower", V(-0.6f, 0.13f, 0.4f), V(0.26f, 0.26f, 0.09f), "#F3B6CC", "Plain", V(90, 0, 0)).Ghost(); for (int i = 0; i < 5; i++) { float x = 1.05f + i % 3 * 0.14f, z = -0.7f + i * 0.09f, h = 0.8f + i % 2 * 0.25f; b.S("Cylinder", V(x, h / 2, z), V(0.025f, h, 0.025f), Leaf).Ghost(); b.S("Capsule", V(x, h, z), V(0.07f, 0.24f, 0.07f), "#6B4C34").Ghost(); }
            });
            Piece("Nature", "Snowman", b =>
            {
                const string snow = "#F4F7FA", coal = "#26262A";
                foreach (var (y, d) in new[] { (0.42f, 0.95f), (1.05f, 0.7f), (1.56f, 0.5f) }) b.S("Sphere", V(0, y, 0), V(d, d * 0.94f, d), snow, "Snow");
                foreach (var s in Both) { b.S("Sphere", V(0.09f * s, 1.64f, 0.215f), V(0.05f, 0.05f, 0.05f), coal).Ghost(); b.Rod("Cylinder", V(0.3f * s, 1.12f, 0), V(0.85f * s, 1.42f, 0.1f), 0.035f, DarkWood, "Bark").Ghost(); b.Rod("Cylinder", V(0.68f * s, 1.33f, 0.07f), V(0.76f * s, 1.52f, 0.1f), 0.025f, DarkWood, "Bark").Ghost(); }
                b.S("Cone", V(0, 1.56f, 0.36f), V(0.08f, 0.26f, 0.08f), "#E8842E", "Plain", V(90, 0, 0)).Ghost(); for (int i = 0; i < 3; i++) b.S("Sphere", V(0, 0.9f + i * 0.16f, 0.32f + (i == 1 ? 0.025f : 0)), V(0.055f, 0.055f, 0.055f), coal).Ghost();
                b.S("Donut", V(0, 1.35f, 0), V(0.54f, 0.13f, 0.54f), "#B8433A", "Fabric"); b.S("Cube", V(0.14f, 1.16f, 0.34f), V(0.11f, 0.38f, 0.04f), "#B8433A", "Fabric", V(-10, 12, 0)).Ghost(); b.S("Cylinder", V(0, 1.77f, 0), V(0.52f, 0.03f, 0.52f), coal, "Fabric"); b.S("Cylinder", V(0, 1.93f, 0), V(0.34f, 0.32f, 0.34f), coal, "Fabric"); b.S("Cylinder", V(0, 1.82f, 0), V(0.35f, 0.06f, 0.35f), "#B8433A", "Fabric");
            });

            // ---- Props ----
            Piece("Props", "Crate", b =>
            {
                b.S("Cube", V(0, 0.45f, 0), V(0.84f, 0.84f, 0.84f), WoodCol, "Planks").Tiling(0.7f);
                foreach (var x in new[] { -0.41f, 0.41f }) foreach (var y in new[] { 0.04f, 0.86f }) { b.S("Cube", V(x, y, 0), V(0.09f, 0.09f, 0.92f), DarkWood, "Wood"); b.S("Cube", V(0, y, x), V(0.92f, 0.09f, 0.09f), DarkWood, "Wood"); }
                foreach (var x in new[] { -0.41f, 0.41f }) foreach (var z in new[] { -0.41f, 0.41f }) b.S("Cube", V(x, 0.45f, z), V(0.09f, 0.82f, 0.09f), DarkWood, "Wood");
            });
            Piece("Props", "Barrel", b => { b.S("Cylinder", V(0, 0.5f, 0), V(0.62f, 1, 0.62f), WoodCol, "Planks").Tiling(0.6f); foreach (var y in new[] { 0.2f, 0.5f, 0.8f }) b.S("Cylinder", V(0, y, 0), V(0.66f, 0.05f, 0.66f), "#4A4A50").Shiny(0.5f, 0.7f); });
            Piece("Props", "Treasure chest", b =>
            {
                b.S("Cube", V(0, 0.25f, 0), V(0.9f, 0.5f, 0.55f), WoodCol, "Planks").Tiling(0.6f); b.S("Half cylinder", V(0, 0.64f, 0), V(0.56f, 0.9f, 0.28f), WoodCol, "Planks", V(-90, 90, 0)).Tiling(0.6f);
                b.S("Cube", V(0, 0.5f, 0), V(0.94f, 0.05f, 0.6f), "#D8B04A").Shiny(0.7f, 0.9f); b.S("Cube", V(0, 0.46f, 0.29f), V(0.14f, 0.18f, 0.05f), "#D8B04A").Shiny(0.7f, 0.9f);
            });
            Piece("Props", "Signpost", b =>
            {
                b.S("Cube", V(0, 0.8f, 0), V(0.1f, 1.6f, 0.1f), DarkWood, "Wood"); b.S("Cube", V(0, 1.35f, 0.07f), V(1.1f, 0.42f, 0.05f), WoodCol, "Wood");
                var t = Make.Obj(ObjKind.Text, "Sign text", V(0, 1.35f, 0.1f)); t.text = new TextDef { text = "Sign", size = 0.22f, color = Hex.Parse("#2B1D12") }; b.Add(t);
            });
            Piece("Props", "Street lamp", b =>
            {
                b.S("Cylinder", V(0, 0.15f, 0), V(0.4f, 0.3f, 0.4f), "#2E3236").Shiny(0.5f, 0.5f); b.S("Cylinder", V(0, 1.8f, 0), V(0.1f, 3.4f, 0.1f), "#2E3236").Shiny(0.5f, 0.5f);
                b.S("Cube", V(0, 3.7f, 0), V(0.3f, 0.4f, 0.3f), "#FFE3AE").Glow(2.5f); b.S("Pyramid", V(0, 4, 0), V(0.46f, 0.22f, 0.46f), "#2E3236"); b.Add(Make.Light(V(0, 3.4f, 0), "#FFD9A0", 6, 11));
            });
            Piece("Props", "Lantern", b => { b.S("Cylinder", V(0, 0.03f, 0), V(0.2f, 0.05f, 0.2f), "#3A332C").Shiny(0.5f, 0.6f); b.S("Cylinder", V(0, 0.17f, 0), V(0.15f, 0.24f, 0.15f), "#FFD890").Glow(2.5f); b.S("Cone", V(0, 0.34f, 0), V(0.22f, 0.12f, 0.22f), "#3A332C").Shiny(0.5f, 0.6f); b.Add(Make.Light(V(0, 0.35f, 0), "#FFC27A", 2.5f, 6, "", 0.3f)); });
            Piece("Props", "Gravestone", b => { b.S("Cube", V(0, 0.45f, 0), V(0.7f, 0.9f, 0.16f), "#8E8C88", "Stone"); b.S("Cylinder", V(0, 0.9f, 0), V(0.7f, 0.16f, 0.7f), "#8E8C88", "Stone", V(90, 0, 0)); b.S("Cube", V(0, 0.05f, 0.05f), V(0.9f, 0.12f, 0.4f), "#7E7C78", "Stone"); });
            Piece("Props", "Rowing boat", b =>
            {
                b.S("Boat hull", V(0, 0.3f, 0), V(1.4f, 0.6f, 3.4f), "#A9653C", "Planks"); foreach (var z in new[] { -0.65f, 0.35f }) b.S("Cube", V(0, 0.36f, z), V(1.14f, 0.05f, 0.28f), WoodCol, "Wood");
                foreach (var s in Both) { b.Rod("Cylinder", V(0.35f * s, 0.62f, -0.1f), V(1.5f * s, 0.18f, -0.55f), 0.05f, "#D2AE7C", "Wood"); var blade = b.Rod("Rounded cube", V(1.38f * s, 0.226f, -0.503f), V(1.85f * s, 0.045f, -0.687f), 0.2f, "#D2AE7C", "Wood"); blade.scale.z = 0.04f; }
            });
            Piece("Props", "Cart", b =>
            {
                b.S("Cube", V(0, 0.72f, 0), V(1.3f, 0.08f, 2), WoodCol, "Planks"); foreach (var s in Both) { b.S("Cube", V(0.62f * s, 0.95f, 0), V(0.06f, 0.4f, 2), WoodCol, "Planks"); b.Rod("Cube", V(0.45f * s, 0.7f, 0.9f), V(0.36f * s, 0.62f, 2.5f), 0.08f, DarkWood, "Wood"); }
                b.S("Cube", V(0, 0.95f, -0.98f), V(1.3f, 0.4f, 0.06f), WoodCol, "Planks"); b.S("Cube", V(0, 0.95f, 0.98f), V(1.3f, 0.4f, 0.06f), WoodCol, "Planks"); b.S("Cylinder", V(0, 0.55f, 0), V(0.1f, 1.7f, 0.1f), DarkWood, "Wood", V(0, 0, 90)); b.S("Cube", V(0, 0.625f, 2.42f), V(0.8f, 0.07f, 0.07f), DarkWood, "Wood"); b.S("Cylinder", V(0, 0.33f, 1.5f), V(0.07f, 0.66f, 0.07f), DarkWood, "Wood");
                foreach (var s in Both) { b.S("Tube", V(0.8f * s, 0.55f, 0), V(1.1f, 0.09f, 1.1f), DarkWood, "Wood", V(0, 0, 90)); b.S("Cylinder", V(0.8f * s, 0.55f, 0), V(0.22f, 0.16f, 0.22f), DarkWood, "Wood", V(0, 0, 90)); for (int i = 0; i < 4; i++) b.S("Cube", V(0.8f * s, 0.55f, 0), V(0.05f, 0.9f, 0.06f), WoodCol, "Wood", V(i * 45, 0, 0)); }
                b.S("Rock", V(0, 1.05f, 0), V(1.2f, 0.8f, 1.9f), "#D9B65A", "Carpet").Ghost();
            });
            Piece("Props", "Hay bale", b => { b.S("Rounded cylinder", V(0, 0.6f, 0), V(1.2f, 1.3f, 1.2f), "#D9B65A", "Carpet", V(0, 0, 90)); foreach (var x in new[] { -0.36f, 0, 0.36f }) b.S("Ring", V(x, 0.6f, 0), V(1.23f, 0.04f, 1.23f), "#A9853A", "Plain", V(0, 0, 90)).Ghost(); });
            Piece("Props", "Picnic table", b =>
            {
                b.S("Cube", V(0, 0.75f, 0), V(1.9f, 0.06f, 0.8f), WoodCol, "Planks"); foreach (var s in Both) { b.S("Cube", V(0, 0.45f, 0.72f * s), V(1.9f, 0.05f, 0.28f), WoodCol, "Planks"); b.S("Cube", V(0.68f * s, 0.4f, 0), V(0.07f, 0.08f, 1.6f), DarkWood, "Wood"); foreach (var z in Both) b.Rod("Cube", V(0.68f * s, 0, 0.62f * z), V(0.68f * s, 0.73f, 0.24f * z), 0.08f, DarkWood, "Wood"); }
                b.S("Diamond", V(0, 0.785f, 0), V(1.3f, 0.78f, 0.012f), "#D9534F", "Checker", V(90, 0, 0)).Ghost(); b.S("Bowl", V(0.15f, 0.85f, 0), V(0.34f, 0.13f, 0.34f), "#EFEBE1"); foreach (var (x, z, c) in new[] { (0.08f, 0.03f, "#C93A34"), (0.2f, 0.06f, "#E59A2F"), (0.16f, -0.07f, "#7FA63A") }) b.S("Sphere", V(x, 0.9f, z), V(0.12f, 0.12f, 0.12f), c).Ghost();
            });
            Piece("Props", "Flagpole", b => { b.S("Cut cone", V(0, 0.15f, 0), V(0.7f, 0.3f, 0.7f), StoneCol, "Concrete"); b.S("Cylinder", V(0, 2.8f, 0), V(0.08f, 5.2f, 0.08f), Steel).Shiny(0.7f, 0.8f); b.S("Sphere", V(0, 5.45f, 0), V(0.16f, 0.16f, 0.16f), Gold).Shiny(0.8f, 0.9f); b.S("Waving flag", V(0.84f, 4.75f, 0), V(1.6f, 1, 0.3f), "#3F6FB0", "Fabric").Ghost(); });
            Piece("Props", "Fountain", b =>
            {
                b.S("Tube", V(0, 0.28f, 0), V(3.4f, 0.56f, 3.4f), "#B9B4AA", "Stone"); b.S("Cylinder", V(0, 0.22f, 0), V(2.7f, 0.4f, 2.7f), "#5AA3C4", "Water").Shiny(0.95f); b.S("Ring", V(0, 0.57f, 0), V(3.5f, 0.14f, 3.5f), "#CFCABF", "Stone");
                b.S("Pillar", V(0, 0.85f, 0), V(0.6f, 1.2f, 0.6f), "#CFCABF", "Stone"); b.S("Bowl", V(0, 1.55f, 0), V(1.6f, 0.4f, 1.6f), "#CFCABF", "Stone"); b.S("Cylinder", V(0, 1.68f, 0), V(1.42f, 0.03f, 1.42f), "#5AA3C4", "Water").Shiny(0.95f); b.S("Vase", V(0, 1.9f, 0), V(0.3f, 0.5f, 0.3f), "#CFCABF", "Stone");
                b.Add(Make.Effect("Fountain", V(0, 2.1f, 0), 0.7f));
            });

            // ---- Street ----
            Piece("Street", "Park bench", b =>
            {
                for (int i = 0; i < 4; i++) b.S("Cube", V(0, 0.45f, -0.15f + i * 0.12f), V(1.6f, 0.04f, 0.1f), WoodCol, "Wood"); for (int i = 0; i < 3; i++) b.S("Cube", V(0, 0.62f + i * 0.14f, -0.25f - i * 0.03f), V(1.6f, 0.11f, 0.035f), WoodCol, "Wood", V(-12, 0, 0));
                foreach (var s in Both) { b.S("Cube", V(0.66f * s, 0.41f, 0), V(0.05f, 0.04f, 0.5f), Iron); b.S("Cube", V(0.66f * s, 0.2f, 0.2f), V(0.05f, 0.4f, 0.05f), Iron); b.Rod("Cube", V(0.66f * s, 0, -0.2f), V(0.66f * s, 0.97f, -0.35f), 0.05f, Iron); b.S("Half ring", V(0.74f * s, 0.56f, 0.02f), V(0.5f, 0.22f, 0.05f), Iron, "Plain", V(0, 90, 0)); }
            });
            Piece("Street", "Trash can", b =>
            {
                b.S("Cut cone", V(0, 0.42f, 0), V(0.6f, 0.84f, 0.6f), "#4F6B57", "Metal", V(180, 0, 0));
                b.S("Cylinder", V(0, 0.86f, 0), V(0.62f, 0.06f, 0.62f), Iron); b.S("Dome", V(0, 0.98f, 0), V(0.58f, 0.2f, 0.58f), "#4F6B57", "Metal"); b.S("Half ring", V(0, 1.1f, 0), V(0.2f, 0.08f, 0.04f), Iron).Ghost();
            });
            Piece("Street", "Mailbox", b => { b.S("Cube", V(0, 0.5f, 0), V(0.1f, 1, 0.1f), DarkWood, "Wood"); b.S("Cube", V(0, 1.09f, 0), V(0.26f, 0.18f, 0.5f), "#3F6FB0").Shiny(0.6f, 0.4f); b.S("Half circle", V(0, 1.245f, 0), V(0.26f, 0.13f, 0.5f), "#3F6FB0").Shiny(0.6f, 0.4f); b.S("Cube", V(0.145f, 1.2f, -0.05f), V(0.02f, 0.26f, 0.03f), "#C93A34").Ghost(); b.S("Cube", V(0.145f, 1.3f, 0.02f), V(0.02f, 0.08f, 0.14f), "#C93A34").Ghost(); b.S("Cube", V(0, 1.12f, 0.255f), V(0.06f, 0.02f, 0.02f), Steel).Ghost(); });
            Piece("Street", "Fire hydrant", b =>
            {
                const string red = "#C93A34";
                b.S("Cylinder", V(0, 0.04f, 0), V(0.4f, 0.08f, 0.4f), red).Shiny(0.6f, 0.2f); b.S("Cylinder", V(0, 0.34f, 0), V(0.26f, 0.6f, 0.26f), red).Shiny(0.6f, 0.2f); b.S("Cylinder", V(0, 0.62f, 0), V(0.34f, 0.05f, 0.34f), red).Shiny(0.6f, 0.2f); b.S("Dome", V(0, 0.7f, 0), V(0.28f, 0.13f, 0.28f), red).Shiny(0.6f, 0.2f); b.S("Hexagon", V(0, 0.79f, 0), V(0.09f, 0.09f, 0.07f), Steel, "Plain", V(90, 0, 0)).Shiny(0.7f, 0.8f);
                b.S("Cylinder", V(0, 0.45f, 0), V(0.14f, 0.44f, 0.14f), red, "Plain", V(0, 0, 90)).Shiny(0.6f, 0.2f); foreach (var s in Both) b.S("Cylinder", V(0.23f * s, 0.45f, 0), V(0.17f, 0.04f, 0.17f), Steel, "Plain", V(0, 0, 90)).Shiny(0.7f, 0.8f); b.S("Cylinder", V(0, 0.42f, 0.15f), V(0.19f, 0.08f, 0.19f), Steel, "Plain", V(90, 0, 0)).Shiny(0.7f, 0.8f);
            });
            Piece("Street", "Traffic cone", b => { b.S("Rounded cube", V(0, 0.025f, 0), V(0.42f, 0.05f, 0.42f), "#E8702A"); b.S("Cut cone", V(0, 0.36f, 0), V(0.3f, 0.64f, 0.3f), "#E8702A"); b.S("Cut cone", V(0, 0.36f, 0), V(0.262f, 0.2f, 0.262f), "#F7F4EC").Ghost(); });
            Piece("Street", "Traffic light", b =>
            {
                b.S("Cylinder", V(0, 0.1f, 0), V(0.4f, 0.2f, 0.4f), Iron); b.S("Cylinder", V(0, 1.6f, 0), V(0.12f, 3.2f, 0.12f), Iron).Shiny(0.5f, 0.5f); b.S("Rounded cube", V(0, 3.3f, 0.1f), V(0.42f, 1.15f, 0.3f), "#2B2D30");
                string[] on = { "#3FBF5A", "#F2B93B", "#E03A30" }, called = { "Green light", "Amber light", "Red light" };
                for (int i = 0; i < 3; i++) { var l = b.S("Cylinder", V(0, 2.96f + i * 0.34f, 0.25f), V(0.26f, 0.04f, 0.26f), on[i], "Plain", V(90, 0, 0)).Glow(i == 0 ? 2 : 0.1f).Ghost(); l.name = called[i]; b.S("Curved roof", V(0, 3.05f + i * 0.34f, 0.295f), V(0.34f, 0.17f, 0.1f), "#2B2D30").Ghost(); }
            });
            Piece("Street", "Bus stop", b =>
            {
                b.S("Cube", V(0, 0.05f, 0), V(3, 0.1f, 1.5f), "#A9A59C", "Concrete"); foreach (var x in Both) { foreach (var z in new[] { -0.62f, 0.5f }) b.S("Cube", V(1.36f * x, 1.3f, z), V(0.08f, 2.4f, 0.08f), Iron); b.S("Cube", V(1.36f * x, 1.35f, -0.06f), V(0.03f, 1.7f, 1), Glass).Shiny(0.95f); }
                b.S("Cube", V(0, 1.35f, -0.62f), V(2.6f, 1.7f, 0.03f), Glass).Shiny(0.95f); b.S("Cube", V(0, 2.55f, -0.02f), V(3.1f, 0.1f, 1.6f), "#3F6FB0"); b.S("Cube", V(0, 0.55f, -0.36f), V(2, 0.06f, 0.36f), WoodCol, "Planks"); foreach (var x in Both) b.S("Cube", V(0.85f * x, 0.32f, -0.36f), V(0.06f, 0.44f, 0.3f), Iron);
                b.S("Cylinder", V(1.8f, 1.35f, 0.45f), V(0.06f, 2.7f, 0.06f), Steel).Shiny(0.7f, 0.8f); b.S("Rounded square", V(1.8f, 2.5f, 0.5f), V(0.6f, 0.6f, 0.05f), "#3F6FB0"); b.Words("BUS", V(1.8f, 2.5f, 0.535f), 0.2f, "#FFFFFF");
            });

            AddOutdoorParts(); AddSpaceParts(); AddCityParts(); AddForestParts(); AddTownParts(); AddEverydayParts(); AddSmokingParts(); AddNeonParts(); AddHorrorParts();

            // ---- Fantasy ----
            Piece("Fantasy", "Throne", b =>
            {
                b.S("Cube", V(0, 0.1f, 0.1f), V(1.7f, 0.2f, 1.6f), StoneCol, "Marble"); b.S("Cube", V(0, 0.42f, 0), V(1, 0.44f, 0.8f), Gold).Shiny(0.7f, 0.8f); b.S("Rounded cube", V(0, 0.68f, 0.03f), V(0.8f, 0.14f, 0.72f), "#8E2F3A", "Fabric"); b.S("Cube", V(0, 1.4f, -0.36f), V(1, 1.8f, 0.12f), Gold).Shiny(0.7f, 0.8f); b.S("Rounded cube", V(0, 1.4f, -0.29f), V(0.74f, 1.3f, 0.1f), "#8E2F3A", "Fabric"); b.S("Triangle", V(0, 2.5f, -0.36f), V(1, 0.4f, 0.12f), Gold).Shiny(0.7f, 0.8f); b.S("Gem", V(0, 2.45f, -0.29f), V(0.18f, 0.24f, 0.12f), "#3FA7C9").Shiny(0.95f).Glow(0.5f);
                foreach (var s in Both) { b.S("Cube", V(0.46f * s, 0.98f, 0.02f), V(0.12f, 0.1f, 0.76f), Gold).Shiny(0.7f, 0.8f); b.S("Pillar", V(0.46f * s, 0.78f, 0.34f), V(0.12f, 0.36f, 0.12f), Gold).Shiny(0.7f, 0.8f); b.S("Sphere", V(0.46f * s, 1.02f, 0.4f), V(0.17f, 0.17f, 0.17f), Gold).Shiny(0.8f, 0.9f); b.S("Cone", V(0.46f * s, 2.45f, -0.36f), V(0.14f, 0.36f, 0.14f), Gold).Shiny(0.7f, 0.8f); }
            });
            Piece("Fantasy", "Statue", b =>
            {
                const string rock = "#A9A59C";
                b.S("Cube", V(0, 0.1f, 0), V(1.2f, 0.2f, 1.2f), "#8E8A84", "Stone"); b.S("Cube", V(0, 0.6f, 0), V(0.9f, 0.8f, 0.9f), rock, "Stone"); b.S("Cube", V(0, 1.05f, 0), V(1.05f, 0.1f, 1.05f), "#8E8A84", "Stone");
                foreach (var s in Both) b.S("Rounded cylinder", V(0.13f * s, 1.5f, 0), V(0.24f, 0.86f, 0.26f), rock, "Stone"); b.S("Cut cone", V(0, 2.2f, 0), V(0.62f, 1.2f, 0.4f), rock, "Stone", V(180, 0, 0)); b.S("Sphere", V(0, 2.98f, 0), V(0.32f, 0.38f, 0.34f), rock, "Stone"); b.S("Cone", V(0, 3.2f, 0), V(0.34f, 0.24f, 0.36f), "#8E8A84", "Stone");
                foreach (var s in Both) { b.S("Sphere", V(0.31f * s, 2.66f, 0), V(0.28f, 0.28f, 0.3f), rock, "Stone"); b.Rod("Capsule", V(0.34f * s, 2.72f, 0), V(0.4f * s, 2.12f, 0.05f), 0.19f, rock, "Stone"); b.Rod("Capsule", V(0.4f * s, 2.2f, 0.03f), V(0.07f * s, 2.1f, 0.36f), 0.16f, rock, "Stone"); }
                b.S("Blade", V(0, 1.62f, 0.38f), V(0.14f, 1.02f, 0.05f), "#8E8A84", "Stone", V(180, 0, 0)); b.S("Cube", V(0, 2.13f, 0.38f), V(0.44f, 0.07f, 0.08f), "#8E8A84", "Stone"); b.S("Cylinder", V(0, 2.27f, 0.38f), V(0.07f, 0.26f, 0.07f), "#8E8A84", "Stone");
            });
            Piece("Fantasy", "Sword in stone", b =>
            {
                b.S("Rock", V(0, 0.36f, 0), V(1.7f, 1, 1.4f), "#85837F", "Stone"); b.S("Rock", V(0.75f, 0.15f, 0.35f), V(0.6f, 0.42f, 0.5f), "#9A9893", "Stone", V(0, 80, 0));
                var sword = b.Add(Make.Group("Sword", V(0, 0.75f, 0), V(0, 0, 6))); b.S("Blade", V(0, 0.32f, 0), V(0.13f, 1.1f, 0.035f), "#DDE3E8", "Plain", V(180, 0, 0), sword.id).Shiny(0.95f, 0.9f); b.S("Rounded cube", V(0, 0.9f, 0), V(0.44f, 0.07f, 0.08f), Gold, "Plain", default, sword.id).Shiny(0.8f, 0.9f); b.S("Cylinder", V(0, 1.05f, 0), V(0.055f, 0.26f, 0.055f), "#5A2E2A", "Fabric", default, sword.id); b.S("Sphere", V(0, 1.21f, 0), V(0.1f, 0.1f, 0.1f), "#B8433A", "Plain", default, sword.id).Shiny(0.9f).Glow(0.4f);
                b.Add(Make.Effect("Sparkles", V(0, 1.3f, 0), 0.6f));
            });
            Piece("Fantasy", "Portal", b =>
            {
                b.S("Cylinder", V(0, 0.1f, 0), V(3, 0.2f, 1.6f), "#6A6678", "Stone"); b.S("Tube", V(0, 1.3f, 0), V(2.9f, 0.5f, 2.9f), "#6A6678", "Stone", V(90, 0, 0));
                b.S("Cylinder", V(0, 1.3f, 0), V(2.3f, 0.05f, 2.3f), "#7B4FE0", "Marble", V(90, 0, 0)).Glow(1.8f).Ghost(); for (int i = 0; i < 8; i++) { float a = i * 45 * MathX.Deg; b.S("Gem", V(Mathf.Sin(a) * 1.28f, 1.3f + Mathf.Cos(a) * 1.28f, 0.27f), V(0.16f, 0.24f, 0.12f), "#5FD7F0", "Plain", V(0, 0, -i * 45)).Glow(1.5f).Ghost(); }
                b.Add(Make.Effect("Magic", V(0, 1.1f, 0.1f), 1)); b.Add(Make.Light(V(0, 1.4f, 0.8f), "#9A7BFF", 4, 7, "", 0.2f));
            });
            Piece("Fantasy", "Crystals", b =>
            {
                b.S("Rock", V(0, 0.14f, 0), V(1.6f, 0.5f, 1.3f), "#5B5968", "Stone");
                foreach (var (x, z, h, tx, tz, c) in new[] { (0f, 0f, 1.5f, 4f, -5f, "#6FC7F2"), (0.36f, 0.1f, 1f, 8f, -24f, "#8E7BF0"), (-0.34f, 0.12f, 0.9f, 10f, 26f, "#5FE0D0"), (0.1f, 0.38f, 0.6f, 34f, -8f, "#6FC7F2"), (-0.1f, -0.36f, 0.75f, -28f, 6f, "#8E7BF0") }) b.S("Crystal", V(x, 0.15f + h * 0.42f, z), V(h * 0.3f, h, h * 0.3f), c, "Plain", V(tx, 0, tz)).Shiny(0.95f).Glow(0.7f);
                b.Add(Make.Light(V(0, 1, 0.6f), "#8FD0FF", 2.5f, 5));
            });
            Piece("Fantasy", "Cauldron", b =>
            {
                b.S("Bowl", V(0, 0.5f, 0), V(1, 0.68f, 1), "#26262A", "Metal").Shiny(0.5f, 0.6f); b.S("Ring", V(0, 0.84f, 0), V(1.06f, 0.09f, 1.06f), "#26262A", "Metal").Shiny(0.5f, 0.6f); b.S("Cylinder", V(0, 0.72f, 0), V(0.88f, 0.03f, 0.88f), "#6FD14B").Glow(1.2f);
                foreach (var (x, z, r) in new[] { (0.18f, 0.12f, 0.16f), (-0.2f, 0.05f, 0.22f), (0.02f, -0.22f, 0.13f) }) b.S("Sphere", V(x, 0.74f, z), V(r, r, r), "#9BEA6E").Glow(1).Ghost();
                for (int i = 0; i < 3; i++) { float a = i * 120 * MathX.Deg; b.S("Cylinder", V(Mathf.Sin(a) * 0.24f, 0.1f, Mathf.Cos(a) * 0.24f), V(0.09f, 0.24f, 0.09f), "#26262A"); b.Rod("Cylinder", V(Mathf.Sin(a + 0.6f) * 0.55f, 0.05f, Mathf.Cos(a + 0.6f) * 0.55f), V(0, 0.09f, 0), 0.11f, DarkWood, "Bark"); }
                b.Add(Make.Effect("Smoke", V(0, 0.9f, 0), 0.5f)); b.Add(Make.Light(V(0, 1.1f, 0), "#8CF06A", 2, 4, "", 0.3f));
            });
            Piece("Fantasy", "Potions", b =>
            {
                b.S("Cube", V(0, 0.03f, 0), V(0.8f, 0.06f, 0.36f), DarkWood, "Wood");
                foreach (var (x, z, shape, w, h, c) in new[] { (-0.26f, 0f, "Bottle", 0.16f, 0.36f, "#C93A6A"), (-0.02f, 0.03f, "Vase", 0.2f, 0.3f, "#4FA3E0"), (0.24f, 0f, "Bottle", 0.18f, 0.28f, "#6FD14B") }) { b.S(shape, V(x, 0.06f + h / 2, z), V(w, h, w), c).Shiny(0.95f).Glow(0.5f); b.S("Cut cone", V(x, 0.075f + h, z), V(w * 0.36f, 0.05f, w * 0.36f), "#B98A56", "Wood", V(180, 0, 0)).Ghost(); }
            });
            Piece("Fantasy", "Candles", b =>
            {
                foreach (var (x, z, h) in new[] { (0f, 0f, 0.34f), (0.13f, 0.07f, 0.22f), (-0.11f, 0.09f, 0.15f) }) { b.S("Rounded cylinder", V(x, h / 2, z), V(0.1f, h, 0.1f), "#F2E8CF"); b.S("Cylinder", V(x, h + 0.015f, z), V(0.01f, 0.04f, 0.01f), Iron).Ghost(); b.S("Teardrop", V(x, h + 0.065f, z), V(0.035f, 0.08f, 0.035f), "#FFB54A").Glow(3).Ghost(); }
                b.S("Cylinder", V(0, 0.005f, 0.04f), V(0.42f, 0.02f, 0.34f), "#E4D8B8").Ghost(); b.Add(Make.Light(V(0, 0.55f, 0.05f), "#FFB866", 2, 4, "", 0.5f));
            });
        }
    }
}
