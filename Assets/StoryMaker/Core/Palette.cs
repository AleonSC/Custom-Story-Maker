using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static StoryMaker.Make;

namespace StoryMaker
{
    public sealed class PaletteEntry
    {
        public string name, group, hint = "";
        public string icon;                       // drawn icon, or null to use a rendered picture
        public string pictureKey;                 // what to render: "shape:Cube", "piece:Tree", "place:Hotel", "own:<id>", "person:<id>"
        public Func<List<SceneObject>> build;     // the first object is the root, standing on y = 0 at the origin
    }

    /// <summary>Everything the "Add" panel offers.</summary>
    public static class Palette
    {
        public static readonly string[] Tabs = { "Shapes", "Set pieces", "People", "Triggers", "Extras" };

        public static List<PaletteEntry> Entries(string tab, Story story)
        {
            var l = new List<PaletteEntry>();
            switch (tab)
            {
                case "Shapes":
                    foreach (var s in ShapeLibrary.All) l.Add(new PaletteEntry { name = s.name, group = s.category, pictureKey = "shape:" + s.name, build = () => One(NewShape(s.name)) });
                    break;
                case "Set pieces":
                    foreach (var p in story.pieces) l.Add(new PaletteEntry { name = p.name, group = "Saved by you", pictureKey = "own:" + p.id, build = () => StoryJson.CopyObjects(p.objects, out _) });
                    // Every section once, wherever its pieces were added.
                    foreach (var p in SetPieces.All.GroupBy(p => p.category).SelectMany(g => g)) l.Add(p.category == Weapons.Category ? new PaletteEntry { name = p.name, group = "Weapons to pick up", pictureKey = "piece:" + p.name, build = () => SetPieces.PickUp(p.name) } : new PaletteEntry { name = p.name, group = p.category, pictureKey = (p.category == SetPieces.PlaceCategory ? "place:" : "piece:") + p.name, build = p.build });
                    break;
                case "People":
                    foreach (var c in story.characters) l.Add(new PaletteEntry { name = c.name, group = "Your characters", pictureKey = "person:" + c.id, build = () => One(NewPerson(c)) });
                    var cast = story.characters.FindAll(c => c.id != story.player.design); if (cast.Count == 0) cast = story.characters;
                    foreach (var p in ReadyPeople.All)
                    {
                        if (story.characters.Exists(c => c.name == p.name)) continue;
                        var who = p.name;
                        l.Add(new PaletteEntry { name = who == "Nyx" ? "Nyx, smoking" : who, group = "Ready-made people", pictureKey = "person:" + ReadyPeople.New + who, build = () => One(ReadyPeople.Make(who, Vector3.zero, 180)) });
                    }
                    if (cast.Count == 0) break;
                    var one = cast[cast.Count - 1];
                    foreach (var (name, weapon, fight) in new[] { ("Enemy: unarmed", "", "Attack on sight"), ("Enemy: pistol", "Pistol", "Attack on sight"), ("Enemy: rifle", "Rifle", "Attack on sight"), ("Enemy: sword", "Sword", "Attack on sight"), ("Friend: pistol", "Pistol", "Help the player"), ("Friend: sword", "Sword", "Help the player") })
                        l.Add(new PaletteEntry { name = name, group = "Fighters (change their look afterwards)", pictureKey = "person:" + one.id, build = () => One(NewFighter(one, name, weapon, fight)) });
                    break;
                case "Triggers":
                    foreach (var t in Triggers) l.Add(new PaletteEntry { name = t.name, group = t.group, icon = t.icon, hint = t.hint, build = () => One(t.build(story)) });
                    break;
                default:
                    foreach (var x in Extras) l.Add(new PaletteEntry { name = x.name, group = x.group, icon = x.icon, hint = x.hint, build = () => One(x.build()) });
                    break;
            }
            return l;
        }

        static List<SceneObject> One(SceneObject o) => new List<SceneObject> { o };

        public static SceneObject NewShape(string shape)
        {
            var info = ShapeLibrary.Get(shape);
            var o = Shape(shape, Vector3.zero, info.size, "#C9C4BA");
            float low = 0;
            foreach (var p in info.Mesh.v) low = Mathf.Min(low, p.y);
            o.pos.y = -low * info.size.y;
            return o;
        }

        public static SceneObject NewPerson(CharacterDef c)
        {
            var o = Obj(ObjKind.Character, c.name, Vector3.zero, new Vector3(0, 180, 0));
            o.actor = new ActorDef { design = c.id };
            return o;
        }

        static SceneObject NewFighter(CharacterDef c, string name, string weapon, string fight)
        {
            var o = NewPerson(c);
            o.name = name.Split(new[] { " with", "," }, StringSplitOptions.None)[0];
            o.actor.weapon = weapon.Length > 0 ? Weapons.NewItem + weapon : ""; o.actor.fight = fight;
            if (fight == "Help the player") o.actor.behaviour = "Follow player";
            return o;
        }

        sealed class Preset { public string name, group, icon, hint; public Func<Story, SceneObject> build; }
        sealed class Extra { public string name, group, icon, hint; public Func<SceneObject> build; }

        static SceneObject Area(string name, TriggerWhen when, string color, Vector3 size, params StoryAction[] actions)
        {
            var o = Trigger(name, when, new Vector3(0, size.y / 2, 0), size, actions);
            o.trigger.color = Hex.Parse(color);
            return o;
        }
        static SceneObject Point(string name, TriggerWhen when, params StoryAction[] actions) => Area(name, when, "#B79AFF", Vector3.one * 0.8f, actions);

        const string Walk = "#38C6F4", Press = "#FFC24B", Red = "#FF6B5E";
        static readonly Preset[] Triggers =
        {
            new Preset { name = "Walk-in area", group = "Areas", icon = "area", hint = "Runs when the player walks in", build = _ => Area("Walk-in area", TriggerWhen.PlayerEnters, Walk, V(3, 2, 3)) },
            new Preset { name = "Walk-out area", group = "Areas", icon = "exit", hint = "Runs when the player leaves", build = _ => Area("Walk-out area", TriggerWhen.PlayerLeaves, Walk, V(4, 2, 4)) },
            new Preset { name = "Press E area", group = "Areas", icon = "hand", hint = "The player presses E to use it", build = _ => Area("Press E area", TriggerWhen.Interact, Press, V(2, 2, 2)) },
            new Preset { name = "Conversation", group = "Ready-made", icon = "talk", hint = "Dialogue with two choices", build = _ =>
            {
                var o = Area("Conversation", TriggerWhen.Interact, Press, V(2.4f, 2, 2.4f), Say(ActionCatalog.Narrator, "Hello there! Do you need something?",
                    Choice("Yes, please.", Say(ActionCatalog.Narrator, "Then follow me.").With("expression", "Happy")),
                    Choice("No, thanks.", Say(ActionCatalog.Narrator, "Suit yourself."))));
                o.trigger.prompt = "Talk"; o.trigger.once = false;
                return o;
            } },
            new Preset { name = "Pick up item", group = "Ready-made", icon = "bag", hint = "Gives an item, then hides it", build = s =>
            {
                var o = Area("Pick up item", TriggerWhen.Interact, Press, V(1.5f, 1.5f, 1.5f), Do("anim", "who", ActionCatalog.Player, "anim", "Pick up", "seconds", "1.2", "wait", "yes"),
                    Do("give", "item", s.items.Count > 0 ? s.items[0].id : ""), Do("sound", "sound", "Coin"), Do("hide"));
                o.trigger.prompt = "Pick up";
                return o;
            } },
            new Preset { name = "Way to a scene", group = "Ready-made", icon = "door", hint = "Takes the player to another scene", build = s =>
            {
                var o = Area("Way to a scene", TriggerWhen.Interact, Press, V(2, 2, 1.5f), Do("sound", "sound", "Door open"), Do("scene", "scene", s.scenes.Count > 1 ? s.scenes[1].id : ""));
                o.trigger.prompt = "Go through"; o.trigger.once = false;
                return o;
            } },
            new Preset { name = "Someone appears", group = "Ready-made", icon = "person", hint = "Shows a hidden character", build = _ => Area("Someone appears", TriggerWhen.PlayerEnters, Walk, V(4, 2, 2), Do("show", "style", "Puff of smoke"), Do("sound", "sound", "Whoosh")) },
            new Preset { name = "Cutscene", group = "Ready-made", icon = "camera", hint = "Plays a camera move you record", build = _ => Area("Cutscene", TriggerWhen.PlayerEnters, Walk, V(4, 2, 2), Cutscene(Do("camera_move", "seconds", "1"))) },
            new Preset { name = "Something drives off", group = "Ready-made", icon = "film", hint = "Moves a prop the way you drive or fly it", build = _ => Area("Something drives off", TriggerWhen.PlayerEnters, Walk, V(4, 2, 2), Do("path")) },
            new Preset { name = "Jump scare", group = "Ready-made", icon = "bolt", hint = "Something bursts out", build = _ => Area("Jump scare", TriggerWhen.PlayerEnters, Walk, V(3, 2, 2), Do("show", "style", "Instant"), Do("sound", "sound", "Scare", "volume", "1"), Do("shake", "strength", "1.5"), Do("wait", "seconds", "1.2"), Do("hide", "style", "Instant")) },
            new Preset { name = "Ending", group = "Ready-made", icon = "flag", hint = "Finishes the story", build = _ => Area("Ending", TriggerWhen.PlayerEnters, Walk, V(3, 2, 3), Do("fade", "to", "Black"), Do("end")) },
            new Preset { name = "Danger zone", group = "Fights", icon = "warn", hint = "Hurts anyone who stands in it", build = _ =>
            {
                var o = Area("Danger zone", TriggerWhen.PlayerEnters, Red, V(3, 1.5f, 3), Do("hurt", "who", ActionCatalog.Activator, "amount", "10"));
                o.trigger.once = false; o.trigger.again = true; o.trigger.cooldown = 1;
                return o;
            } },
            new Preset { name = "Healing spot", group = "Fights", icon = "heart", hint = "Press E to get health back", build = _ =>
            {
                var o = Area("Healing spot", TriggerWhen.Interact, Press, V(2, 2, 2), Do("heal"), Do("sound", "sound", "Success", "volume", "0.5"));
                o.trigger.prompt = "Heal"; o.trigger.once = false;
                return o;
            } },
            new Preset { name = "Can be shot", group = "Fights", icon = "target", hint = "Runs when a shot or swing hits it", build = _ =>
            {
                var o = Area("Can be shot", TriggerWhen.AreaHit, Red, V(1, 1, 1), Do("sound", "sound", "Glass break"), Do("hide", "style", "Puff of smoke"));
                return o;
            } },
            new Preset { name = "Someone is defeated", group = "Fights", icon = "sword", hint = "Pick who under \"Who\"", build = _ => { var o = Point("Someone is defeated", TriggerWhen.Defeated, Do("subtitle", "text", "They won't be getting up any time soon.")); o.trigger.activator = TriggerActivator.AnyCharacter; return o; } },
            new Preset { name = "Every enemy defeated", group = "Fights", icon = "flag", hint = "Runs once the scene is safe", build = _ =>
            {
                var o = Point("Every enemy defeated", TriggerWhen.ConditionsMet, Do("wait", "seconds", "1"), Do("title", "title", "Area clear", "sub", "", "seconds", "3"), Do("sound", "sound", "Success"));
                o.trigger.conditions.Add(new Condition { kind = CondKind.Defeated, target = Fighting.Enemies, value = "yes" });
                return o;
            } },
            new Preset { name = "Ambush", group = "Fights", icon = "eye", hint = "A hidden enemy jumps out", build = _ => Area("Ambush", TriggerWhen.PlayerEnters, Walk, V(4, 2, 2), Do("show", "style", "Puff of smoke"), Do("sound", "sound", "Suspense hit")) },
            new Preset { name = "Boss fight", group = "Fights", icon = "person", hint = "Shows a big health bar and starts the fight", build = _ => Area("Boss fight", TriggerWhen.PlayerEnters, Walk, V(5, 2, 2), Do("boss_bar"), Do("attitude", "fight", "Attack on sight"), Do("music", "music", "Battle")) },
            new Preset { name = "Checkpoint", group = "Fights", icon = "save", hint = "\"Try again\" comes back to here", build = _ => Area("Checkpoint", TriggerWhen.PlayerEnters, Walk, V(4, 2, 2), Do("checkpoint")) },
            new Preset { name = "Scene starts", group = "Automatic", icon = "play", hint = "Runs as soon as the scene opens", build = _ => Point("Scene starts", TriggerWhen.SceneStarts) },
            new Preset { name = "Timer", group = "Automatic", icon = "clock", hint = "Runs after some seconds", build = _ => Point("Timer", TriggerWhen.Timer) },
            new Preset { name = "When true", group = "Automatic", icon = "check", hint = "Runs when conditions are met", build = _ => { var o = Point("When true", TriggerWhen.ConditionsMet); o.trigger.conditions.Add(new Condition()); return o; } },
            new Preset { name = "Reusable steps", group = "Automatic", icon = "loop", hint = "Only runs when something calls it", build = _ => { var o = Point("Reusable steps", TriggerWhen.OnlyWhenCalled); o.trigger.once = false; return o; } },
        };

        static readonly Extra[] Extras = BuildExtras();
        static Extra[] BuildExtras()
        {
            var l = new List<Extra>
            {
                new Extra { name = "Light", group = "Lights", icon = "bulb", hint = "Shines in every direction", build = () => Make.Light(V(0, 2.4f, 0), "#FFDBA6", 3, 9) },
                new Extra { name = "Spotlight", group = "Lights", icon = "spot", hint = "A cone of light", build = () => { var o = Make.Light(V(0, 4, 0), "#FFF1D6", 8, 14); o.name = "Spotlight"; o.rot = V(90, 0, 0); o.light.spot = true; o.light.shadows = true; return o; } },
                new Extra { name = "Marker", group = "Story points", icon = "pin", hint = "A place to walk, spawn or teleport to", build = () => { var o = Obj(ObjKind.Marker, "Marker", Vector3.zero); o.marker = new MarkerDef(); return o; } },
                new Extra { name = "Player start", group = "Story points", icon = "flag", hint = "Where the player begins", build = () => { var o = Obj(ObjKind.Marker, "Player Start", Vector3.zero); o.marker = new MarkerDef { playerStart = true, color = Hex.Parse("#4ADE80") }; return o; } },
                new Extra { name = "Camera", group = "Story points", icon = "camera", hint = "A still shot, or a move you record", build = () => { var o = Obj(ObjKind.Camera, "Camera", V(0, 1.6f, 0)); o.camera = new CameraDef(); return o; } },
                new Extra { name = "Text", group = "Story points", icon = "text", hint = "Words in the world", build = () => { var o = Obj(ObjKind.Text, "Text", V(0, 1.2f, 0), V(0, 180, 0)); o.text = new TextDef(); return o; } },
                new Extra { name = "Sound", group = "Story points", icon = "sound", hint = "A sound that comes from a place", build = () => { var o = Obj(ObjKind.Sound, "Sound", V(0, 1, 0)); o.sound = new SoundDef(); return o; } },
            };
            foreach (var e in ActionCatalog.Effects) l.Add(new Extra { name = e, group = "Effects", icon = "spark", hint = "", build = () => Make.Effect(e, V(0, 0.1f, 0), 1) });
            return l.ToArray();
        }
    }
}
