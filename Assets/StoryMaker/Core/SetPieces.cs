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
    public static class SetPieces
    {
        public static readonly List<PieceInfo> All = new List<PieceInfo>();
        const string WoodCol = "#9A6B42", DarkWood = "#5F4029", Leaf = "#5E8C3E";

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static List<SceneObject> Build(string name)
        {
            var info = All.Find(p => p.name == name) ?? throw new ArgumentException("Unknown set piece " + name);
            return info.build();
        }

        /// <summary>Adds a set piece to a scene and returns its root group.</summary>
        public static SceneObject AddTo(List<SceneObject> scene, string piece, Vector3 pos, float yaw = 0, float scale = 1, string rename = null)
        {
            var objs = Build(piece);
            objs[0].pos = pos; objs[0].rot = V(0, yaw, 0); objs[0].scale = V(scale, scale, scale);
            if (rename != null) objs[0].name = rename;
            scene.AddRange(objs);
            return objs[0];
        }

        sealed class B
        {
            public readonly List<SceneObject> list = new List<SceneObject>();
            readonly string root;
            public B(string name) { var g = Make.Group(name); list.Add(g); root = g.id; }
            public SceneObject S(string shape, Vector3 pos, Vector3 size, string color, string pattern = "Plain", Vector3 rot = default, string parent = null)
            {
                var o = Make.Shape(shape, pos, size, color, pattern, rot, parent ?? root);
                list.Add(o);
                return o;
            }
            public SceneObject Add(SceneObject o) { if (string.IsNullOrEmpty(o.parent)) o.parent = root; list.Add(o); return o; }
        }

        static void Piece(string category, string name, Action<B> build) =>
            All.Add(new PieceInfo { name = name, category = category, build = () => { var b = new B(name); build(b); return b.list; } });

        static SetPieces()
        {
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

            // ---- Building ----
            Piece("Buildings", "Door", b =>
            {
                // The root sits on the hinge, so rotating the whole piece by 90 on Y swings the door open.
                b.S("Cube", V(0.5f, 1.02f, 0), V(1, 2.04f, 0.08f), "#8A5A3A", "Planks").Tiling(0.9f);
                foreach (var y in new[] { 0.35f, 1.65f }) b.S("Cube", V(0.42f, y, 0), V(0.8f, 0.07f, 0.1f), "#2C2A2A").Shiny(0.5f, 0.7f).Ghost();
                foreach (var z in new[] { -0.08f, 0.08f }) b.S("Sphere", V(0.88f, 1, z), V(0.08f, 0.08f, 0.08f), "#D8B04A").Shiny(0.8f, 0.9f).Ghost();
            });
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
            Piece("Buildings", "Fence", b => { for (int i = 0; i < 3; i++) b.S("Fence panel", V(-2 + i * 2, 0.5f, 0), V(2, 1, 0.12f), WoodCol, "Wood"); });
            Piece("Buildings", "Bridge", b =>
            {
                b.S("Cube", V(0, 0.6f, 0), V(2.2f, 0.16f, 5), WoodCol, "Planks"); b.S("Ramp", V(0, 0.34f, -3.4f), V(2.2f, 0.68f, 1.8f), WoodCol, "Planks"); b.S("Ramp", V(0, 0.34f, 3.4f), V(2.2f, 0.68f, 1.8f), WoodCol, "Planks", V(0, 180, 0));
                foreach (var x in new[] { -1.05f, 1.05f }) { b.S("Cube", V(x, 1.5f, 0), V(0.09f, 0.09f, 5), DarkWood, "Wood"); for (int i = -2; i <= 2; i++) b.S("Cube", V(x, 1.05f, i * 1.2f), V(0.1f, 0.9f, 0.1f), DarkWood, "Wood"); }
            });
            Piece("Buildings", "Well", b =>
            {
                b.S("Tube", V(0, 0.45f, 0), V(1.7f, 0.9f, 1.7f), "#8E8A84", "Cobblestone"); b.S("Cylinder", V(0, 0.35f, 0), V(1.32f, 0.02f, 1.32f), "#2E5A78", "Water").Shiny(0.95f);
                foreach (var x in new[] { -0.78f, 0.78f }) b.S("Cube", V(x, 1.4f, 0), V(0.1f, 1.7f, 0.1f), DarkWood, "Wood");
                b.S("Gable roof", V(0, 2.5f, 0), V(1.4f, 0.6f, 2), "#8C4A3A", "Shingles", V(0, 90, 0)); b.S("Cylinder", V(0, 1.85f, 0), V(0.12f, 1.5f, 0.12f), WoodCol, "Wood", V(0, 0, 90));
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
            Piece("Nature", "Bush", b => { b.S("Rock", V(0, 0.4f, 0), V(1.3f, 0.95f, 1.2f), Leaf, "Leaves").Ghost(); b.S("Rock", V(0.5f, 0.3f, 0.2f), V(0.85f, 0.7f, 0.8f), "#6C9A46", "Leaves", V(0, 60, 0)).Ghost(); });
            Piece("Nature", "Rocks", b => { b.S("Rock", V(0, 0.45f, 0), V(1.6f, 1.1f, 1.3f), "#8E8C88", "Stone"); b.S("Rock", V(0.95f, 0.25f, 0.4f), V(0.8f, 0.6f, 0.7f), "#9A9893", "Stone", V(0, 70, 0)); b.S("Rock", V(-0.7f, 0.15f, 0.7f), V(0.5f, 0.38f, 0.5f), "#85837F", "Stone", V(0, 130, 0)); });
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
            Piece("Props", "Car", b =>
            {
                b.S("Rounded cube", V(0, 0.62f, 0), V(1.8f, 0.62f, 4.1f), "#B8433A").Shiny(0.85f, 0.3f); b.S("Trapezoid", V(0, 1.18f, -0.2f), V(2.5f, 0.6f, 1.55f), "#22303C", "Plain", V(0, 90, 0)).Shiny(0.95f); b.S("Rounded cube", V(0, 1.47f, -0.2f), V(1.5f, 0.09f, 1.4f), "#B8433A").Shiny(0.85f, 0.3f);
                foreach (var x in new[] { -0.86f, 0.86f }) foreach (var z in new[] { -1.25f, 1.25f }) { b.S("Cylinder", V(x, 0.36f, z), V(0.72f, 0.26f, 0.72f), "#1C1C1E", "Plain", V(0, 0, 90)); b.S("Cylinder", V(x * 1.12f, 0.36f, z), V(0.4f, 0.09f, 0.4f), "#C8CCD0", "Plain", V(0, 0, 90)).Shiny(0.8f, 0.8f); }
                foreach (var x in new[] { -0.6f, 0.6f }) { b.S("Cylinder", V(x, 0.68f, 2.04f), V(0.26f, 0.06f, 0.26f), "#FFF6DC", "Plain", V(90, 0, 0)).Glow(1.5f); b.S("Cube", V(x, 0.7f, -2.04f), V(0.34f, 0.13f, 0.05f), "#E03A30").Glow(0.8f); }
            });
            Piece("Props", "Gravestone", b => { b.S("Cube", V(0, 0.45f, 0), V(0.7f, 0.9f, 0.16f), "#8E8C88", "Stone"); b.S("Cylinder", V(0, 0.9f, 0), V(0.7f, 0.16f, 0.7f), "#8E8C88", "Stone", V(90, 0, 0)); b.S("Cube", V(0, 0.05f, 0.05f), V(0.9f, 0.12f, 0.4f), "#7E7C78", "Stone"); });
        }
    }
}
