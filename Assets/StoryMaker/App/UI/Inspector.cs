using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>The right-hand panel: properties of whatever is selected, or of the scene when nothing is.</summary>
    public sealed class Inspector
    {
        public readonly VisualElement root;
        readonly EditorModel model;
        readonly IEditorHost host;
        readonly ActionEditor actions;
        VisualElement pos, rot, scale;
        string shownId;

        public Inspector(EditorModel model, IEditorHost host)
        {
            this.model = model; this.host = host;
            root = Ui.Box("panel right");
            actions = new ActionEditor(model, host);
        }

        void Touch(string key) => model.Touch(shownId + "." + key);

        public void Refresh()
        {
            var before = root.Q<ScrollView>(); var offset = before != null ? before.scrollOffset : Vector2.zero; var was = shownId;
            root.Clear();
            pos = rot = scale = null;
            var o = model.Primary;
            shownId = o?.id ?? (host.Tools.land.on ? "land:" : "scene:") + model.scene.id;
            if (model.selection.Count > 1) Many();
            else if (o != null) One(o);
            else if (host.Tools.land.on && model.scene.env.terrain != null) Land();
            else Scene();
            if (was == shownId) Ui.KeepScroll(root.Q<ScrollView>(), offset);
        }

        public void Tick() { }

        public void RefreshTransform()
        {
            var o = model.Primary;
            if (o == null || pos == null) return;
            Ui.Refresh(pos, o.pos); Ui.Refresh(rot, o.rot);
            if (scale != null) Ui.Refresh(scale, o.scale);
        }

        // ---- Several objects ----

        void Many()
        {
            var body = Ui.Scroll("inspect");
            root.Add(Ui.Box("inspect-head", new Icon("group", 18), Ui.Text(model.selection.Count + " objects", "inspect-title after-icon")));
            root.Add(body);
            body.Add(Ui.Box("button-grid", Ui.Btn("Group", "group", () => model.GroupSelection(), null, "Ctrl+G"), Ui.Btn("Save as set piece", "save", SavePiece), Ui.Btn("Duplicate", "copy", () => model.DuplicateSelection(), null, "Ctrl+D"), Ui.Btn("Delete", "trash", () => model.DeleteSelection(), "danger-text")));
            var shapes = model.WithChildren(model.SelectedRoots()).FindAll(x => x.shape != null);
            if (shapes.Count == 0) return;
            body.Add(Ui.Section("Look (all " + shapes.Count + " shapes)", "cube", out var s));
            var f = shapes[0].shape.surface;
            s.Add(Ui.ColorRow("Colour", f.color, c => { foreach (var x in shapes) x.shape.surface.color = c; model.Touch("many.color"); }));
            s.Add(Ui.DropRow("Pattern", f.pattern, Opt.List(TextureGen.Names), v => { foreach (var x in shapes) x.shape.surface.pattern = v; model.Touch("many.pattern"); }));
        }

        void SavePiece() => Popups.Ask("Save as set piece", "Name", model.Primary?.name ?? "Set piece", "Save", n => { model.SavePiece(n); Popups.Toast(n + " is now under Add > Set pieces", "save"); });

        // ---- One object ----

        static string KindName(SceneObject o) => o.kind == ObjKind.Shape ? o.shape.shape : o.kind == ObjKind.Marker && o.marker.playerStart ? "Player start" : o.kind.ToString();

        void One(SceneObject o)
        {
            var name = Ui.Input(o.name, v => { o.name = v; Touch("name"); });
            name.RegisterCallback<FocusOutEvent>(_ => { if (o.name.Trim().Length == 0) o.name = KindName(o); });
            VisualElement more = null;
            more = Ui.IconBtn("dots", () => Popups.Commands(more,
                ("target", "Focus camera on it", host.Frame), ("copy", "Duplicate", () => model.DuplicateSelection()), ("group", o.kind == ObjKind.Group ? "Ungroup" : "Group", () => { if (o.kind == ObjKind.Group) model.UngroupSelection(); else model.GroupSelection(); }),
                ("save", "Save as set piece", SavePiece), ("trash", "Delete", () => model.DeleteSelection())), null, "ghost");
            root.Add(Ui.Box("inspect-head", new Icon(EditorScreen.IconOf(o), 18), name, more));
            var body = Ui.Scroll("inspect");
            root.Add(body);

            if (o.trigger != null) { Trigger(o, body); }
            if (o.actor != null) Actor(o, body);
            if (o.shape != null) Shape(o, body);
            if (o.light != null) Light(o, body);
            if (o.camera != null) Camera(o, body);
            if (o.sound != null) Sound(o, body);
            if (o.text != null)
            {
                body.Add(Ui.Section("Text", "text", out var s));
                s.Add(Ui.TextRow("Words", o.text.text, v => { o.text.text = v; Touch("text"); }, true));
                s.Add(Ui.ColorRow("Colour", o.text.color, c => { o.text.color = c; Touch("tcolor"); }));
                s.Add(Ui.SliderRow("Size", o.text.size, 0.05f, 4, v => { o.text.size = v; Touch("tsize"); }));
            }
            if (o.effect != null)
            {
                body.Add(Ui.Section("Effect", "spark", out var s));
                s.Add(Ui.DropRow("Effect", o.effect.effect, Opt.List(ActionCatalog.Effects), v => { o.effect.effect = v; Touch("fx"); }));
                s.Add(Ui.ColorRow("Tint", o.effect.color, c => { o.effect.color = c; Touch("fxcolor"); }));
                s.Add(Ui.SliderRow("Size", o.effect.size, 0.1f, 8, v => { o.effect.size = v; Touch("fxsize"); }));
            }
            if (o.marker != null)
            {
                body.Add(Ui.Section("Marker", "pin", out var s));
                s.Add(Ui.ToggleRow("Player start", o.marker.playerStart, v => { o.marker.playerStart = v; Touch("start"); }, "The player begins at the first start marker."));
                s.Add(Ui.ColorRow("Colour", o.marker.color, c => { o.marker.color = c; Touch("mcolor"); }));
            }
            if (o.kind == ObjKind.Group || o.kind == ObjKind.Shape) Drive(o, body);
            if (PropMoves.CanRecord(o)) Moves(o, body);
            Place(o, body);
        }

        /// <summary>Whether the player can get in and drive it themselves.</summary>
        void Drive(SceneObject o, VisualElement body)
        {
            body.Add(Ui.Section("Driving", "wheel", out var s, o.drive == null));
            s.Add(Ui.ToggleRow("Player can drive it", o.drive != null, v => model.Edit("drive", () => o.drive = v ? new DriveDef() : null, Change.Structure), "They press E next to it to get in, and E to get out. It drives towards its blue arrow."));
            if (o.drive == null) return;
            s.Add(Ui.SliderRow("Top speed (km/h)", o.drive.speed * 3.6f, 10, 200, v => { o.drive.speed = v / 3.6f; Touch("drivespeed"); }, 60));
            s.Add(Ui.Field("Motor", ArgFields.SoundPicker(host, o.drive.sound, true, v => { o.drive.sound = v; Touch("drivesound"); })));
            s.Add(Ui.Text("Steps can start it with \"Get in or out of a car\", and triggers can ask whether the player is driving.", "dim wrap"));
        }

        void Place(SceneObject o, VisualElement body)
        {
            body.Add(Ui.Section("Position", "move", out var s, o.trigger != null));
            pos = Ui.Vector(o.pos, v => { o.pos = v; Touch("pos"); }, 0.1f); s.Add(Ui.Field("Move", pos));
            rot = Ui.Vector(o.rot, v => { o.rot = v; Touch("rot"); }, 5f); s.Add(Ui.Field("Turn", rot));
            bool sizable = o.kind == ObjKind.Shape || o.kind == ObjKind.Group || o.kind == ObjKind.Character || o.kind == ObjKind.Trigger;
            if (sizable) { scale = Ui.Vector(o.scale, v => { o.scale = v; Touch("scale"); }, 0.1f); s.Add(Ui.Field("Size", scale)); }
            if (model.scene.env.ground && model.scene.env.terrain != null && string.IsNullOrEmpty(o.parent) && (o.kind == ObjKind.Group || o.kind == ObjKind.Shape)) s.Add(Ui.Btn("Level the ground under it", "level", host.LevelLand, "mini"));
            var parents = new List<Opt> { new Opt("", "Nothing") };
            foreach (var x in model.scene.objects) if (!model.IsInside(x, o.id) && x.kind != ObjKind.Trigger) parents.Add(new Opt(x.id, x.name, x.kind == ObjKind.Group ? "Groups" : x.kind + "s", EditorScreen.IconOf(x)));
            parents.Sort(1, parents.Count - 1, Comparer<Opt>.Create((a, b) => { int c = (a.group == "Groups" ? 0 : 1).CompareTo(b.group == "Groups" ? 0 : 1); if (c == 0) c = string.CompareOrdinal(a.group, b.group); return c != 0 ? c : string.CompareOrdinal(a.label, b.label); }));
            s.Add(Ui.DropRow("Moves with", o.parent ?? "", parents, v => model.SetParent(o, v), "Attach it to another object so they move together."));
            s.Add(Ui.ToggleRow("Starts hidden", o.hidden, v => model.Edit("hidden", () => o.hidden = v, Change.Structure), "Hidden until a trigger makes it appear."));
        }

        void Shape(SceneObject o, VisualElement body)
        {
            var d = o.shape; var f = d.surface;
            body.Add(Ui.Section("Look", "cube", out var s));
            var shapes = new List<Opt>();
            foreach (var x in ShapeLibrary.All) shapes.Add(new Opt(x.name, x.name, x.category));
            s.Add(Ui.DropRow("Shape", d.shape, shapes, v => { d.shape = v; Touch("shape"); }));
            s.Add(Ui.ColorRow("Colour", f.color, c => { f.color = c; Touch("color"); }, true));
            s.Add(Ui.DropRow("Pattern", f.pattern, Opt.List(TextureGen.Names), v => { f.pattern = v; Touch("pattern"); }));
            s.Add(Ui.SliderRow("Pattern size", f.tiling, 0.1f, 5, v => { f.tiling = v; Touch("tiling"); }, 1));
            s.Add(Ui.SliderRow("Shine", f.smooth, 0, 1, v => { f.smooth = v; Touch("smooth"); }, 0.25f));
            s.Add(Ui.SliderRow("Metal", f.metallic, 0, 1, v => { f.metallic = v; Touch("metal"); }, 0));
            s.Add(Ui.SliderRow("Glow", f.glow, 0, 5, v => { f.glow = v; Touch("glow"); }, 0));
            body.Add(Ui.Section("Physics", "magnet", out var p, true));
            p.Add(Ui.ToggleRow("Solid", d.solid, v => { d.solid = v; Touch("solid"); }, "Off = people walk through it."));
            p.Add(Ui.ToggleRow("Falls and rolls", d.physics, v => { d.physics = v; Touch("physics"); }));
            p.Add(Ui.SliderRow("Weight (kg)", d.mass, 0.1f, 100, v => { d.mass = v; Touch("mass"); }, 1));
        }

        void Actor(SceneObject o, VisualElement body)
        {
            var a = o.actor;
            body.Add(Ui.Section("Character", "person", out var s));
            var cast = new List<Opt>();
            foreach (var c in model.story.characters) cast.Add(new Opt(c.id, c.name, null, "person"));
            var face = Ui.Box("portrait");
            EditorScreen.Picture(face, "person:" + a.design, model.story);
            s.Add(Ui.Box("person-card", face, Ui.Col(Ui.Dropdown(a.design, cast, v => { a.design = v; model.Edit("design", () => { }, Change.Structure); }), Ui.Btn("Edit this character", "edit", () => host.OpenCharacter(a.design)))));
            s.Add(Ui.DropRow("Expression", a.expression, Opt.List(ActionCatalog.Expressions), v => { a.expression = v; Touch("face"); }));
            s.Add(Ui.DropRow("Animation", a.anim, Opt.List(PoseNames.All), v => { a.anim = v; Touch("anim"); }));
            s.Add(Ui.DropRow("Behaviour", a.behaviour, Opt.List(ActionCatalog.Behaviours), v => { a.behaviour = v; model.Edit("behaviour", () => { }, Change.Structure); }, "What they do while the player explores."));
            if (a.behaviour == "Patrol") Patrol(o, s);

            body.Add(Ui.Section("Fighting", "sword", out var f));
            f.Add(Ui.DropRow("In a fight", a.fight, Opt.List(Fighting.Attitudes), v => model.Edit("fight", () => a.fight = v, Change.Structure), AttitudeHelp(a.fight)));
            f.Add(Ui.Field("Weapon", ArgFields.WeaponPicker(model, host, a.weapon, "Fists", v => { a.weapon = v; Touch("weapon"); })));
            f.Add(Ui.SliderRow("Health", a.health, 1, 1000, v => { a.health = v; Touch("health"); }, 100));
            f.Add(Ui.ToggleRow("Can't be hurt", a.safe, v => { a.safe = v; Touch("safe"); }, "For people your story needs. Steps can still take their health."));
            f.Add(Ui.DropRow("When defeated", a.defeat, Opt.List(Fighting.Defeats), v => { a.defeat = v; Touch("defeat"); }));
            if (a.fight == "Ignore it" || a.fight == "Run away") return;
            f.Add(Ui.SliderRow("Skill", a.skill, 0, 1, v => { a.skill = v; Touch("skill"); }, 0.5f, "How fast they react and how well they aim."));
            if (a.fight != "Fight back") f.Add(Ui.SliderRow("Notices from (m)", a.sight, 2, 60, v => { a.sight = v; Touch("sight"); }, 14));
        }

        static string AttitudeHelp(string fight) => fight == "Attack on sight" ? "An enemy: goes for the player and anyone who helps them." : fight == "Help the player" ? "A friend: goes for enemies." : fight == "Fight back" ? "Leaves everyone alone until someone hurts them." : fight == "Run away" ? "Runs when they are hurt, or see someone else get hurt." : "Carries on as if nothing happened.";

        void Patrol(SceneObject o, VisualElement s)
        {
            var a = o.actor;
            s.Add(Ui.Text("Walks between these points:", "dim"));
            for (int i = 0; i < a.patrol.Count; i++)
            {
                int k = i;
                s.Add(Ui.Box("list-row", new Icon("pin", 14), Ui.Text(model.scene.Find(a.patrol[k])?.name ?? "(missing)", "grow after-icon"), Ui.IconBtn("close", () => model.Edit("patrol", () => a.patrol.RemoveAt(k), Change.Structure), null, "tiny")));
            }
            s.Add(Ui.Btn("Add a point", "plus", () => host.BeginPick("a marker to walk to", x => x.kind == ObjKind.Marker, x => { model.Select(o.id); model.Edit("patrol", () => a.patrol.Add(x.id), Change.Structure); }), "wide"));
        }

        void Light(SceneObject o, VisualElement body)
        {
            var l = o.light;
            body.Add(Ui.Section("Light", "bulb", out var s));
            s.Add(Ui.ColorRow("Colour", l.color, c => { l.color = c; Touch("lcolor"); }));
            s.Add(Ui.SliderRow("Brightness", l.intensity, 0, 20, v => { l.intensity = v; Touch("intensity"); }));
            s.Add(Ui.SliderRow("Reach (m)", l.range, 1, 60, v => { l.range = v; Touch("range"); }));
            s.Add(Ui.ToggleRow("Spotlight", l.spot, v => { l.spot = v; model.Edit("spot", () => { }, Change.Structure); }));
            if (l.spot) s.Add(Ui.SliderRow("Cone", l.angle, 5, 160, v => { l.angle = v; Touch("angle"); }));
            s.Add(Ui.SliderRow("Flicker", l.flicker, 0, 1, v => { l.flicker = v; Touch("flicker"); }, 0));
            s.Add(Ui.ToggleRow("Casts shadows", l.shadows, v => { l.shadows = v; Touch("shadows"); }));
        }

        void Camera(SceneObject o, VisualElement body)
        {
            body.Add(Ui.Section("Camera shot", "camera", out var s));
            s.Add(Ui.SliderRow("Field of view", o.camera.fov, 15, 100, v => { o.camera.fov = v; Touch("fov"); }, 50));
            s.Add(Ui.Box("button-grid", Ui.Btn("Look through it", "eye", () => host.LookThrough(o.id)), Ui.Btn("Set from my view", "target", () => host.AimFromView(o.id), null, "Moves this camera to where you are looking from now")));
            s.Add(Ui.Text("Use it with the \"Camera shot\" step.", "dim wrap"));

            var move = o.camera.move;
            body.Add(Ui.Section("Recorded movement", "film", out var m));
            if (move == null)
            {
                m.Add(Ui.Text("Fly this camera yourself. How you move, turn and zoom is saved on it.", "dim wrap small-gap"));
                m.Add(Ui.Btn("Take control and record", "record", () => host.RecordMove(o.id), "wide primary-line"));
                return;
            }
            m.Add(Ui.NumberRow("Length (s)", move.seconds, v => { move.seconds = v; Touch("movelength"); }, 0.1f, 0.1f, CameraMoves.MaxSeconds * 10f, "Longer is slower."));
            m.Add(Ui.Box("button-grid", Ui.Btn("Watch", "play", () => host.WatchMove(o.id)), Ui.Btn("Record again", "record", () => host.RecordMove(o.id)), Ui.Btn("Remove", "trash", () => model.Edit("remove move", () => o.camera.move = null, Change.Structure), "danger-text")));
            m.Add(Ui.Text("Use it with the \"Camera move\" step. Moving the camera moves the whole path.", "dim wrap"));
        }

        static readonly List<Opt> Alone = new List<Opt> { new Opt("", "From a step"), new Opt(PropMoves.Loop, "By itself, looping"), new Opt(PropMoves.Both, "By itself, back and forth") };

        /// <summary>What was recorded by driving or flying this object.</summary>
        void Moves(SceneObject o, VisualElement body)
        {
            void Rebuild(string key, Action a) => model.Edit(key, a, Change.Structure);
            body.Add(Ui.Section("Recorded movement", "film", out var s));
            bool any = o.paths != null;
            if (!any) s.Add(Ui.Text("Move it yourself, and it does the same in the story: from a step, or as a loop.", "dim wrap small-gap"));
            else foreach (var path in o.paths)
            {
                var p = path; VisualElement more = null;
                more = Ui.IconBtn("dots", () => Popups.Commands(more, ("record", "Drive it again", () => host.RecordMove(o.id, false, p.id)), ("record", "Fly it again", () => host.RecordMove(o.id, true, p.id)),
                    ("trash", "Delete", () => Rebuild("remove move", () => { o.paths.Remove(p); if (o.paths.Count == 0) o.paths = null; }))), null, "tiny");
                var card = Ui.Box("choice", Ui.Box("choice-head", Ui.IconBtn("play", () => host.WatchMove(o.id, p.id), "Watch it here", "tiny"), Ui.Input(p.name, v => { p.name = v; Touch("movename" + p.id); }), more),
                    Ui.DropRow("Plays", p.alone, Alone, v => Rebuild("move plays", () => { if (v != "") foreach (var x in o.paths) x.alone = ""; p.alone = v; })),
                    Ui.NumberRow("Length (s)", p.move.seconds, v => { p.move.seconds = v; Touch("movelength" + p.id); }, 0.1f, 0.1f, CameraMoves.MaxSeconds * 10f, "Longer is slower."));
                if (p.alone != "") card.Add(Ui.SliderRow("Head start (s)", p.start, 0f, p.move.seconds, v => { p.start = v; Touch("movestart" + p.id); }, 0f, "Where along the way it begins. Give copies different ones and they follow each other."));
                if (p.alone == PropMoves.Loop && !CameraMoves.Joined(p.move)) card.Add(Ui.Text("It jumps back to the start each time, because it ends somewhere else.", "dim wrap"));
                s.Add(card);
            }
            s.Add(Ui.Box("button-grid", Ui.Btn(any ? "Drive another" : "Drive it", "record", () => host.RecordMove(o.id, false), any ? null : "primary-line", "Along the ground, steering like a car"), Ui.Btn(any ? "Fly another" : "Fly it", "record", () => host.RecordMove(o.id, true), any ? null : "primary-line", "Anywhere, turning it with the mouse")));
            if (any) s.Add(Ui.Text("Steps play it with \"Recorded move\".", "dim wrap"));
        }

        void Sound(SceneObject o, VisualElement body)
        {
            var d = o.sound;
            body.Add(Ui.Section("Sound", "sound", out var s));
            s.Add(Ui.Field("Sound", ArgFields.SoundPicker(host, d.sound, true, v => { d.sound = v; Touch("sound"); })));
            s.Add(Ui.SliderRow("Volume", d.volume, 0, 1, v => { d.volume = v; Touch("volume"); }));
            s.Add(Ui.SliderRow("Heard within (m)", d.radius, 1, 80, v => { d.radius = v; Touch("radius"); }));
            s.Add(Ui.ToggleRow("Repeats", d.loop, v => { d.loop = v; Touch("loop"); }));
            s.Add(Ui.ToggleRow("Plays by itself", d.autoplay, v => { d.autoplay = v; Touch("autoplay"); }));
        }

        // ---- Triggers ----

        public static readonly string[] WhenNames = { "Someone walks in", "Someone walks out", "Player presses E", "Scene starts", "Timer", "Conditions become true", "Only when called", "Someone is hurt", "Someone is defeated", "Something hits it", "Someone attacks" };

        void Trigger(SceneObject o, VisualElement body)
        {
            var t = o.trigger;
            void Rebuild(string key, Action a) => model.Edit(key, a, Change.Structure);
            body.Add(Ui.Section("When", "bolt", out var s));
            var when = new List<Opt>();
            for (int i = 0; i < WhenNames.Length; i++) when.Add(new Opt(((TriggerWhen)i).ToString(), WhenNames[i]));
            s.Add(Ui.DropRow("Runs when", t.when.ToString(), when, v => Rebuild("when", () => t.when = (TriggerWhen)Enum.Parse(typeof(TriggerWhen), v))));
            if (t.HasWho)
            {
                s.Add(Ui.DropRow(t.when == TriggerWhen.AreaHit ? "Hit by" : "Who", t.activator.ToString(), new List<Opt> { new Opt("Player", "The player"), new Opt("AnyCharacter", "Any other character"), new Opt("SpecificCharacter", "One character") }, v => Rebuild("who", () => t.activator = (TriggerActivator)Enum.Parse(typeof(TriggerActivator), v))));
                if (t.activator == TriggerActivator.SpecificCharacter)
                {
                    var people = new List<Opt>();
                    foreach (var x in model.scene.objects) if (x.actor != null) people.Add(new Opt(x.id, x.name, null, "person"));
                    s.Add(Ui.DropRow("Character", t.activatorId, people, v => { t.activatorId = v; Touch("whoid"); }));
                }
            }
            if (t.when == TriggerWhen.Interact) s.Add(Ui.TextRow("Prompt", t.prompt, v => { t.prompt = v; Touch("prompt"); }, false, "Shown next to the E key."));
            if (t.when == TriggerWhen.Timer) s.Add(Ui.NumberRow("After (seconds)", t.timer, v => { t.timer = v; Touch("timer"); }, 0.5f, 0.1f, 3600));
            if (t.when == TriggerWhen.AreaHit) s.Add(Ui.Text("Shots, swings, thrown things and explosions that reach the area. Put it around whatever can be hit.", "dim wrap"));
            if (t.HasArea) s.Add(Ui.DropRow("Area shape", t.volume.ToString(), Opt.List(Enum.GetNames(typeof(VolumeShape))), v => { t.volume = (VolumeShape)Enum.Parse(typeof(VolumeShape), v); Touch("volume"); }));
            s.Add(Ui.ToggleRow("Only once", t.once, v => Rebuild("once", () => { t.once = v; if (v) t.again = false; })));
            if (!t.once && t.when == TriggerWhen.PlayerEnters) s.Add(Ui.ToggleRow("Repeats inside", t.again, v => Rebuild("again", () => { t.again = v; if (v && t.cooldown < 0.1f) t.cooldown = 1; }), "Runs again after every cooldown for as long as they stay, like standing in fire."));
            if (!t.once) s.Add(Ui.NumberRow("Cooldown (s)", t.cooldown, v => { t.cooldown = v; Touch("cooldown"); }, 0.5f, 0, 600));
            s.Add(Ui.ToggleRow("On at the start", t.enabled, v => { t.enabled = v; Touch("enabled"); }, "Other triggers can switch it on later."));
            s.Add(Ui.ColorRow("Colour in editor", t.color, c => { t.color = c; Touch("tcol"); }));

            body.Add(Ui.Section("Only if", "branch", out var cond, t.conditions.Count == 0));
            ConditionEditor.Fill(cond, t.conditions, () => t.any, v => t.any = v, model, host, o.id);

            body.Add(Ui.Section("Then do this", "play", out var steps, false, Ui.Btn("Test", "play", () => host.TestTrigger(o.id), "mini", "Plays the scene and runs this trigger straight away")));
            actions.Show(o, steps);
        }

        // ---- Ground ----

        void Bare(VisualElement g)
        {
            var e = model.scene.env; Land before = null;
            g.Add(Ui.DropRow("Pattern", e.groundPattern, Opt.List(TextureGen.Names), v => { e.groundPattern = v; Touch("gpattern"); }));
            g.Add(Ui.ColorRow("Colour", e.groundColor, c => { e.groundColor = c; Touch("gcolor"); }));
            g.Add(Ui.SliderRow("Size (m)", e.groundSize, 10, 400, v =>
            {
                // Hills keep their place. What gets cut off comes back while the slider is still being tried out.
                if (e.terrain == null) e.groundSize = v; else { before = before ?? StoryMaker.Land.From(e); before.Resized(v).Store(e); }
                Touch("gsize");
            }));
        }

        static readonly (LandTool tool, string icon, string name, string tip)[] landTools =
        {
            (LandTool.Raise, "up", "Raise", "Hold Shift to lower"), (LandTool.Lower, "down", "Lower", "Hold Shift to raise"), (LandTool.Smooth, "wave", "Smooth", "Softens edges. Ctrl does this with any tool"), (LandTool.Flatten, "level", "Flatten", "Brings everything to the height where you start"),
            (LandTool.Roughen, "rough", "Roughen", "Adds bumps"), (LandTool.Ramp, "ramp", "Slope", "Drag from the bottom to the top for an even way up"), (LandTool.Paint, "brush", "Paint", "Hold Shift to rub out"),
        };

        void Land()
        {
            var e = model.scene.env; var t = e.terrain; var brush = host.Tools.land;
            void Rebuild(string key, Action a) => model.Edit(key, a, Change.Structure);
            root.Add(Ui.Box("inspect-head", new Icon("hills", 18), Ui.Text("Shape the land", "inspect-title after-icon"), Ui.Gap(), Ui.Btn("Done", "check", () => host.ShapeLand(false), "mini", "Back to moving objects (Esc)")));
            var body = Ui.Scroll("inspect"); root.Add(body);

            body.Add(Ui.Section("Brush", "brush", out var s));
            var tools = Ui.Box("button-grid");
            foreach (var x in landTools) tools.Add(Ui.Btn(x.name, x.icon, () => { brush.tool = x.tool; host.Tools.Notify(); }, brush.tool == x.tool ? "on" : null, x.tip));
            s.Add(tools);
            s.Add(Ui.SliderRow("Size (m)", brush.reach, 1, 40, v => brush.reach = v, 6));
            s.Add(Ui.SliderRow("Strength", brush.strength, 0.05f, 1, v => brush.strength = v, 0.5f));
            if (brush.tool == LandTool.Paint)
            {
                void Row(int i, string name, Color c)
                {
                    var chip = Ui.Box("swatch"); chip.style.backgroundColor = c; chip.pickingMode = PickingMode.Ignore;
                    var row = Ui.Box("paint-row" + (brush.paint == i ? " on" : ""), chip, Ui.Text(name)); Ui.OnClick(row, () => { brush.paint = i; host.Tools.Notify(); }); s.Add(row);
                }
                Row(-1, "Bare ground", e.groundColor);
                for (int i = 0; i < t.paints.Count; i++) Row(i, t.paints[i].pattern, t.paints[i].color);
                if (t.paints.Count < StoryMaker.Land.MaxPaints) s.Add(Ui.Btn("Add a paint", "plus", () => { brush.paint = t.paints.Count; Rebuild("add paint", () => StoryMaker.Land.AddPaint(e, new GroundPaint { pattern = "Gravel", color = Hex.Parse("#9A958C") })); }, "mini"));
                int at = brush.paint;
                if (at >= 0 && at < t.paints.Count)
                {
                    var p = t.paints[at];
                    s.Add(Ui.DropRow("Pattern", p.pattern, Opt.List(TextureGen.Names), v => Rebuild("paint pattern", () => p.pattern = v)));
                    s.Add(Ui.ColorRow("Colour", p.color, c => { p.color = c; Touch("paint" + at); }));
                    s.Add(Ui.Btn("Remove this paint", "trash", () => { brush.paint = -1; Rebuild("remove paint", () => StoryMaker.Land.RemovePaint(e, at)); }, "mini danger-text"));
                }
            }

            body.Add(Ui.Section("Ready-made land", "dice", out var made));
            var kinds = Ui.Box("button-grid");
            foreach (var k in StoryMaker.Land.Shapes) kinds.Add(Ui.Btn(k, null, () => host.MakeLand(k), null, "Replaces the shape and the paint of the ground. Click again for a different one"));
            made.Add(kinds);

            body.Add(Ui.Section("Water", "water", out var w));
            w.Add(Ui.ToggleRow("Water", t.water, v => Rebuild("water", () => t.water = v), "Fills everything below its height. People can wade through it."));
            if (t.water)
            {
                w.Add(Ui.SliderRow("Height (m)", t.waterHeight, -10, 10, v => { t.waterHeight = v; Touch("waterheight"); }));
                w.Add(Ui.ColorRow("Colour", t.waterColor, c => { t.waterColor = c; Touch("watercolor"); }, true));
            }
            body.Add(Ui.Section("Steep slopes", "ramp", out var c2));
            c2.Add(Ui.ToggleRow("Turn to rock", t.cliffs, v => Rebuild("cliffs", () => t.cliffs = v)));
            if (t.cliffs)
            {
                c2.Add(Ui.DropRow("Pattern", t.cliffPattern, Opt.List(TextureGen.Names), v => { t.cliffPattern = v; Touch("cliffpattern"); }));
                c2.Add(Ui.ColorRow("Colour", t.cliffColor, c => { t.cliffColor = c; Touch("cliffcolor"); }));
            }
            body.Add(Ui.Section("Bare ground", "map", out var g)); Bare(g);
            body.Add(Ui.Section("Things on the ground", "cube", out var on));
            on.Add(Ui.ToggleRow("Move with it", brush.carry, v => brush.carry = v, "Objects go up and down with the ground they stand on."));
            on.Add(Ui.ToggleRow("Level under buildings", brush.level, v => brush.level = v, "Makes a flat spot when you add something wide."));
            body.Add(Ui.Btn("Back to flat ground", "trash", () => { host.ShapeLand(false); model.Edit("remove land", () => e.terrain = null, Change.Structure); }, "wide danger-text"));
        }

        // ---- Scene ----

        void Scene()
        {
            var sc = model.scene; var e = sc.env;
            root.Add(Ui.Box("inspect-head", new Icon("sun", 18), Ui.Text(sc.name, "inspect-title after-icon")));
            var body = Ui.Scroll("inspect");
            root.Add(body);
            body.Add(Ui.Section("Sky and weather", "sun", out var s));
            bool space = e.sky == "Space";
            s.Add(Ui.DropRow("Sky", e.sky, Opt.List(SkyLight.Skies), v => { model.Edit("sky", () => e.sky = v); Refresh(); }));
            if (space)
            {
                s.Add(Ui.DropRow("Planet", e.planet, Opt.List(SkyLight.Planets), v => { model.Edit("planet", () => e.planet = v); Refresh(); }));
                if (e.planet != "None")
                {
                    s.Add(Ui.SliderRow("Planet size", e.planetSize, 2, 140, v => { e.planetSize = v; Touch("planetsize"); }, 24));
                    s.Add(Ui.SliderRow("Planet direction", e.planetYaw, -180, 180, v => { e.planetYaw = v; Touch("planetyaw"); }));
                    s.Add(Ui.SliderRow("Planet height", e.planetHeight, -90, 90, v => { e.planetHeight = v; Touch("planetheight"); }));
                }
            }
            s.Add(Ui.SliderRow("Time of day", e.time, 0, 24, v => { e.time = v; Touch("time"); }, 14, null, 0.25f));
            s.Add(Ui.SliderRow("Sun direction", e.sunYaw, -180, 180, v => { e.sunYaw = v; Touch("yaw"); }));
            s.Add(Ui.ColorRow("Sky tint", e.skyTint, c => { e.skyTint = c; Touch("sky"); }));
            if (!space) s.Add(Ui.SliderRow("Clouds", e.clouds, 0, 1, v => { e.clouds = v; Touch("clouds"); }));
            s.Add(Ui.DropRow("Weather", e.weather, Opt.List(ActionCatalog.Weathers), v => { e.weather = v; Touch("weather"); }));
            s.Add(Ui.SliderRow("Fog", e.fog, 0, 1, v => { e.fog = v; Touch("fog"); }, 0));
            s.Add(Ui.ColorRow("Fog colour", e.fogColor, c => { e.fogColor = c; Touch("fogcolor"); }));
            body.Add(Ui.Section("Ground", "map", out var g));
            g.Add(Ui.Btn(e.terrain == null ? "Shape the land" : "Shape and paint the land", "hills", () => host.ShapeLand(true), "wide primary-line", "Hills, valleys, water and painted ground (L)"));
            g.Add(Ui.ToggleRow("Ground", e.ground, v => { e.ground = v; Touch("ground"); }));
            Bare(g);
            g.Add(Ui.SliderRow("Gravity", e.gravity, 0.05f, 2, v => { e.gravity = v; Touch("gravity"); }, 1));
            body.Add(Ui.Section("Sound", "sound", out var a));
            a.Add(Ui.Field("Music", ArgFields.MusicPicker(host, e.music, SynthAudio.Music, v => { e.music = v; Touch("music"); })));
            a.Add(Ui.Field("Background", ArgFields.MusicPicker(host, e.ambience, SynthAudio.Ambience, v => { e.ambience = v; Touch("ambience"); })));
            body.Add(Ui.Text("Click something in the scene to edit it, or add something from the left.", "dim wrap pad"));
        }
    }
}
