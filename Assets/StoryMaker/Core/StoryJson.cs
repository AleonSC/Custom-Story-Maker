using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Saving, loading, cloning and sharing stories.</summary>
    public static class StoryJson
    {
        const string CodePrefix = "STORY1:";
        const int MaxCodeBytes = 64 * 1024 * 1024;

        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            TypeNameHandling = TypeNameHandling.None,
            MaxDepth = 256,
            Culture = System.Globalization.CultureInfo.InvariantCulture,
            Converters = { new VectorConverter(), new ColorConverter(), new MomentConverter(), new StringEnumConverter() }
        };

        public static string ToJson(object o, bool pretty = false) =>
            JsonConvert.SerializeObject(o, pretty ? Formatting.Indented : Formatting.None, Settings);

        public static T FromJson<T>(string json) => JsonConvert.DeserializeObject<T>(json, Settings);

        public static T Clone<T>(T o) => FromJson<T>(ToJson(o));

        public static Story LoadStory(string json)
        {
            var s = FromJson<Story>(json) ?? throw new InvalidDataException("This file doesn't contain a story.");
            if (s.format > Story.CurrentFormat) throw new InvalidDataException("This story was made with a newer version of Story Maker.");
            Repair(s);
            return s;
        }

        /// <summary>Fills in anything missing so hand-edited or old files still open.</summary>
        public static void Repair(Story s)
        {
            if (string.IsNullOrEmpty(s.id)) s.id = Ids.New();
            s.title = string.IsNullOrEmpty(s.title) ? "Untitled Story" : s.title;
            s.player = s.player ?? new PlayerDef();
            s.scenes = s.scenes ?? new List<StoryScene>();
            s.characters = s.characters ?? new List<CharacterDef>();
            s.variables = s.variables ?? new List<VariableDef>();
            s.items = s.items ?? new List<ItemDef>();
            s.pieces = s.pieces ?? new List<PieceDef>();
            s.scenes.RemoveAll(x => x == null);
            if (s.scenes.Count == 0) s.scenes.Add(new StoryScene { name = "Scene 1" });
            if (s.Scene(s.startScene) == null) s.startScene = s.scenes[0].id;
            foreach (var c in s.characters)
            {
                c.sliders = c.sliders ?? new Dictionary<string, float>();
                c.colors = c.colors ?? new Dictionary<string, Color>();
                c.styles = c.styles ?? new Dictionary<string, string>();
                c.parts = c.parts ?? new List<AttachmentDef>();
            }
            foreach (var sc in s.scenes)
            {
                sc.env = sc.env ?? new EnvironmentDef();
                var land = sc.env.terrain;
                if (land != null)
                {
                    land.paints = land.paints ?? new List<GroundPaint>(); land.paints.RemoveAll(p => p == null); land.heights = land.heights ?? ""; land.painted = land.painted ?? "";
                    if (land.paints.Count > Land.MaxPaints) { land.paints.RemoveRange(Land.MaxPaints, land.paints.Count - Land.MaxPaints); land.painted = ""; }
                }
                sc.objects = sc.objects ?? new List<SceneObject>();
                RepairObjects(sc.objects);
            }
            foreach (var p in s.pieces)
            {
                p.objects = p.objects ?? new List<SceneObject>();
                RepairObjects(p.objects);
            }
        }

        static void RepairObjects(List<SceneObject> list)
        {
            list.RemoveAll(o => o == null);
            var ids = new Dictionary<string, SceneObject>();
            foreach (var o in list)
            {
                if (string.IsNullOrEmpty(o.id) || ids.ContainsKey(o.id)) o.id = Ids.New();
                ids[o.id] = o;
                if (o.paths != null)
                {
                    o.paths.RemoveAll(p => p == null || (p.move = CameraMoves.Repair(p.move)) == null);
                    foreach (var p in o.paths) { if (string.IsNullOrEmpty(p.id)) p.id = Ids.New(); if (string.IsNullOrEmpty(p.name)) p.name = "Move"; p.alone = p.alone ?? ""; }
                    if (o.paths.Count == 0 || !PropMoves.CanRecord(o)) o.paths = null;
                }
                if (o.drive != null) { if (o.kind != ObjKind.Group && o.kind != ObjKind.Shape) o.drive = null; else { o.drive.speed = Mathf.Clamp(o.drive.speed, 1f, 60f); o.drive.sound = o.drive.sound ?? ""; } }
                switch (o.kind)
                {
                    case ObjKind.Shape: o.shape = o.shape ?? new ShapeDef(); o.shape.surface = o.shape.surface ?? new SurfaceDef(); break;
                    case ObjKind.Character: o.actor = o.actor ?? new ActorDef(); o.actor.patrol = o.actor.patrol ?? new List<string>(); break;
                    case ObjKind.Trigger:
                        o.trigger = o.trigger ?? new TriggerDef();
                        o.trigger.actions = o.trigger.actions ?? new List<StoryAction>();
                        o.trigger.conditions = o.trigger.conditions ?? new List<Condition>();
                        break;
                    case ObjKind.Light: o.light = o.light ?? new LightDef(); break;
                    case ObjKind.Marker: o.marker = o.marker ?? new MarkerDef(); break;
                    case ObjKind.Camera: o.camera = o.camera ?? new CameraDef(); o.camera.move = CameraMoves.Repair(o.camera.move); break;
                    case ObjKind.Sound: o.sound = o.sound ?? new SoundDef(); break;
                    case ObjKind.Text: o.text = o.text ?? new TextDef(); break;
                    case ObjKind.Effect: o.effect = o.effect ?? new EffectDef(); break;
                }
            }
            // Break missing or circular parents.
            foreach (var o in list)
            {
                if (string.IsNullOrEmpty(o.parent)) { o.parent = ""; continue; }
                var p = o; int steps = 0;
                while (p != null && !string.IsNullOrEmpty(p.parent) && steps++ <= list.Count)
                    if (!ids.TryGetValue(p.parent, out p)) break;
                if (p == null || steps > list.Count) o.parent = "";
            }
        }

        // ---- Copying objects (paste, duplicate, set pieces, runtime clones) ----

        /// <summary>Deep-copies objects, gives them fresh ids and re-points references between them.</summary>
        public static List<SceneObject> CopyObjects(List<SceneObject> source, out Dictionary<string, string> map)
        {
            var copy = Clone(source);
            var ids = new Dictionary<string, string>();
            foreach (var o in copy) ids[o.id] = Ids.New();
            string Map(string v) => v != null && ids.TryGetValue(v, out var n) ? n : v;
            foreach (var o in copy)
            {
                o.id = ids[o.id];
                o.parent = !string.IsNullOrEmpty(o.parent) ? (ids.TryGetValue(o.parent, out var p) ? p : "") : "";
                if (o.actor != null) for (int i = 0; i < o.actor.patrol.Count; i++) o.actor.patrol[i] = Map(o.actor.patrol[i]);
                if (o.trigger == null) continue;
                o.trigger.activatorId = Map(o.trigger.activatorId);
                foreach (var c in o.trigger.conditions) c.target = Map(c.target);
                ActionCatalog.Walk(o.trigger.actions, a =>
                {
                    a.id = Ids.New();
                    foreach (var k in new List<string>(a.args.Keys)) a.args[k] = Map(a.args[k]);
                    if (a.conditions != null) foreach (var c in a.conditions) c.target = Map(c.target);
                    if (a.choices == null) return;
                    foreach (var c in a.choices)
                    {
                        c.id = Ids.New();
                        c.runTrigger = Map(c.runTrigger);
                        foreach (var cc in c.conditions) cc.target = Map(cc.target);
                    }
                });
            }
            map = ids;
            return copy;
        }

        // ---- Share codes: a whole story as one line of text ----

        public static string ToShareCode(Story s)
        {
            var raw = Encoding.UTF8.GetBytes(ToJson(s));
            using (var ms = new MemoryStream())
            {
                using (var gz = new GZipStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) gz.Write(raw, 0, raw.Length);
                return CodePrefix + Convert.ToBase64String(ms.ToArray());
            }
        }

        public static Story FromShareCode(string code)
        {
            code = (code ?? "").Trim();
            if (code.StartsWith("{")) return LoadStory(code);
            if (!code.StartsWith(CodePrefix)) throw new InvalidDataException("That isn't a story code.");
            byte[] data;
            try { data = Convert.FromBase64String(code.Substring(CodePrefix.Length)); }
            catch (FormatException) { throw new InvalidDataException("That story code is damaged or incomplete."); }
            using (var gz = new GZipStream(new MemoryStream(data), CompressionMode.Decompress))
            using (var o = new MemoryStream())
            {
                var buf = new byte[81920];
                int n;
                while ((n = gz.Read(buf, 0, buf.Length)) > 0)
                {
                    o.Write(buf, 0, n);
                    if (o.Length > MaxCodeBytes) throw new InvalidDataException("That story code is too large.");
                }
                return LoadStory(Encoding.UTF8.GetString(o.ToArray()));
            }
        }

        // ---- Converters ----

        sealed class VectorConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(Vector3);
            public override void WriteJson(JsonWriter w, object value, JsonSerializer s)
            {
                var v = (Vector3)value;
                w.WriteStartArray();
                for (int i = 0; i < 3; i++) w.WriteValue(Math.Round(v[i], 4) + 0.0);     // + 0 turns -0 into 0
                w.WriteEndArray();
            }
            public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer s)
            {
                var a = JToken.Load(r) as JArray;
                return a != null && a.Count == 3 ? new Vector3((float)a[0], (float)a[1], (float)a[2]) : Vector3.zero;
            }
        }

        /// <summary>A recorded move has hundreds of these, so each is just eight numbers.</summary>
        sealed class MomentConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(CameraMoment);
            public override void WriteJson(JsonWriter w, object value, JsonSerializer s)
            {
                var m = (CameraMoment)value;
                w.WriteStartArray();
                foreach (var f in new[] { m.pos.x, m.pos.y, m.pos.z }) w.WriteValue(Math.Round(f, 4) + 0.0);
                foreach (var f in new[] { m.rot.x, m.rot.y, m.rot.z, m.rot.w }) w.WriteValue(Math.Round(f, 5) + 0.0);
                w.WriteValue(Math.Round(m.zoom, 4));
                w.WriteEndArray();
            }
            public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer s)
            {
                var a = JToken.Load(r) as JArray;
                if (a == null || a.Count != 8) return new CameraMoment { rot = Quaternion.identity, zoom = 1f };
                return new CameraMoment { pos = new Vector3((float)a[0], (float)a[1], (float)a[2]), rot = new Quaternion((float)a[3], (float)a[4], (float)a[5], (float)a[6]), zoom = (float)a[7] };
            }
        }

        sealed class ColorConverter : JsonConverter
        {
            public override bool CanConvert(Type t) => t == typeof(Color);
            public override void WriteJson(JsonWriter w, object value, JsonSerializer s) => w.WriteValue(Hex.Of((Color)value));
            public override object ReadJson(JsonReader r, Type t, object existing, JsonSerializer s) => Hex.Parse(r.Value as string, Color.white);
        }
    }
}
