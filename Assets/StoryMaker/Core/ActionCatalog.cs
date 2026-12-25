using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace StoryMaker
{
    public enum ArgKind
    {
        Text, LongText, Number, Bool, Option, Color, Vector,
        Actor,        // a character in the scene, or the player
        Object,       // any object in the scene
        Place,        // any object in the scene used as a position
        Camera, Light, Trigger, Variable, Item, Scene, Design, Sound, Music, Objective,
        Weapon,       // an item that can be fought with, empty for bare hands
        Recording     // one of the movements recorded for the object chosen in "what"
    }

    public sealed class ArgDef
    {
        public string key, label, def = "", help = "";
        public ArgKind kind;
        public float min, max = 100f;
        public string[] options;
        public string showKey;        // only show when another arg has one of these values
        public string[] showValues;

        public ArgDef When(string otherKey, params string[] values) { showKey = otherKey; showValues = values; return this; }
        public ArgDef Help(string h) { help = h; return this; }
        public bool Visible(StoryAction a) => showKey == null || Array.IndexOf(showValues, a.Str(showKey)) >= 0;
    }

    public sealed class ActionDef
    {
        public string type, label, category, summary, help;
        public ArgDef[] args = new ArgDef[0];
        public bool hasChoices, hasBranches, hasThen, hasElse, hasConditions;
        public ArgDef Arg(string key) => Array.Find(args, a => a.key == key);
    }

    /// <summary>
    /// Every action an author can use. The action editor UI, summaries and validation are all generated from this list,
    /// so adding an action means adding one entry here and one case in PlayHost (or StoryRunner for logic actions).
    /// </summary>
    public static class ActionCatalog
    {
        public const string Player = "@player";
        public const string Narrator = "@narrator";
        public const string Activator = "@activator";

        public static readonly string[] Expressions = { "Neutral", "Happy", "Sad", "Angry", "Surprised", "Scared", "Smug", "Sleepy" };
        public static readonly string[] Effects = { "Fire", "Smoke", "Thin smoke", "Breath", "Sparkles", "Confetti", "Explosion", "Magic", "Dust", "Hearts", "Fireflies", "Fountain" };
        public static readonly string[] Weathers = { "Clear", "Rain", "Storm", "Snow", "Fog" };
        public static readonly string[] Easings = { "Smooth", "Linear", "Bounce", "Overshoot" };
        public static readonly string[] Behaviours = { "Stand", "Look at player", "Follow player", "Patrol", "Wander" };

        public static readonly List<ActionDef> All = Build();
        static Dictionary<string, ActionDef> index;

        public static ActionDef Get(string type)
        {
            if (index == null)
            {
                var d = new Dictionary<string, ActionDef>();
                foreach (var a in All) d[a.type] = a;
                index = d;
            }
            return type != null && index.TryGetValue(type, out var def) ? def : null;
        }

        public static StoryAction Create(string type)
        {
            var def = Get(type) ?? throw new ArgumentException("Unknown action type: " + type);
            var a = new StoryAction { type = type };
            foreach (var arg in def.args) a.args[arg.key] = arg.def;
            if (def.hasChoices || def.hasBranches) a.choices = new List<Choice>();
            if (def.hasConditions) a.conditions = new List<Condition> { new Condition() };
            if (def.hasThen) a.then = new List<StoryAction>();
            if (def.hasElse) a.other = new List<StoryAction>();
            return a;
        }

        // ---- arg shorthands ----
        static ArgDef A(ArgKind k, string key, string label, string def = "") => new ArgDef { kind = k, key = key, label = label, def = def };
        static ArgDef Num(string key, string label, float def, float min, float max) =>
            new ArgDef { kind = ArgKind.Number, key = key, label = label, def = Val.Str(def), min = min, max = max };
        static ArgDef Yes(string key, string label, bool def) => A(ArgKind.Bool, key, label, Val.Str(def));
        static ArgDef Opt(string key, string label, params string[] options) =>
            new ArgDef { kind = ArgKind.Option, key = key, label = label, def = options[0], options = options };
        static ArgDef Wait(bool def = true) => Yes("wait", "Wait until done", def).Help("Off = the next action starts right away.");
        static ActionDef D(string category, string type, string label, string summary, string help, params ArgDef[] args) =>
            new ActionDef { category = category, type = type, label = label, summary = summary, help = help, args = args };

        static List<ActionDef> Build()
        {
            var l = new List<ActionDef>();

            // ---- Talking ----
            var dlg = D("Talk", "dialogue", "Dialogue", "{who}: \"{text}\"", "A character speaks. Add choices to let the player answer; each choice runs its own actions.",
                A(ArgKind.Actor, "who", "Speaker", Narrator),
                A(ArgKind.Text, "name", "Name override").Help("Leave empty to use the character's name."),
                A(ArgKind.LongText, "text", "Text", "Hello!").Help("Blank line = new page. {name} inserts a variable."),
                Opt("expression", "Expression", With("(keep)", Expressions)),
                Opt("anim", "Animation", With("(talk)", PoseNames.All)),
                Opt("focus", "Camera", "Auto", "Over shoulder", "Close-up", "Stay").Help("Auto frames the speaker, unless one of your own camera shots is on."),
                Num("timer", "Time limit (s)", 0, 0, 60).Help("0 = no limit. When time runs out the last choice is picked."));
            dlg.hasChoices = true;
            l.Add(dlg);
            l.Add(D("Talk", "subtitle", "Subtitle", "Subtitle: \"{text}\"", "Shows text without stopping the player.",
                A(ArgKind.LongText, "text", "Text", "..."), Num("seconds", "Seconds", 3, 0.5f, 30), Wait(false)));
            l.Add(D("Talk", "title", "Title card", "Title: \"{title}\"", "Big text in the middle of the screen.",
                A(ArgKind.Text, "title", "Title", "Chapter One"), A(ArgKind.Text, "sub", "Subtitle"), Num("seconds", "Seconds", 3, 0.5f, 20), Wait()));

            // ---- Characters ----
            l.Add(D("Characters", "anim", "Play animation", "{who} plays {anim}", "",
                A(ArgKind.Actor, "who", "Character", Activator), Opt("anim", "Animation", PoseNames.All),
                Num("seconds", "Seconds (0 = forever)", 2, 0, 60), Wait(false)));
            l.Add(D("Characters", "expression", "Set expression", "{who} looks {expression}", "",
                A(ArgKind.Actor, "who", "Character"), Opt("expression", "Expression", Expressions)));
            l.Add(D("Characters", "walk", "Walk to", "{who} walks to {to}", "Characters find their way around walls.",
                A(ArgKind.Actor, "who", "Character"), A(ArgKind.Place, "to", "Destination"), Opt("speed", "Speed", "Walk", "Run", "Sneak"), Wait()));
            l.Add(D("Characters", "face", "Turn to face", "{who} faces {to}", "",
                A(ArgKind.Actor, "who", "Character"), A(ArgKind.Place, "to", "Look at", Player), Wait(false)));
            l.Add(D("Characters", "behaviour", "Change behaviour", "{who}: {behaviour}", "What the character does when no action is controlling them.",
                A(ArgKind.Actor, "who", "Character"), Opt("behaviour", "Behaviour", Behaviours)));
            l.Add(D("Characters", "outfit", "Change look", "{who} becomes {design}", "Swaps to another character design (new outfit, disguise, injury...).",
                A(ArgKind.Actor, "who", "Character", Player), A(ArgKind.Design, "design", "Design")));

            // ---- Fighting ----
            l.Add(D("Fighting", "hurt", "Take health", "{who} loses {amount} health", "At 0 they are defeated.",
                A(ArgKind.Actor, "who", "Who", Activator), Num("amount", "Health", 25, 1, 1000)));
            l.Add(D("Fighting", "heal", "Give health", "Heal {who}", "",
                A(ArgKind.Actor, "who", "Who", Player), Opt("how", "How much", "Fully", "An amount"), Num("amount", "Health", 50, 1, 1000).When("how", "An amount")));
            l.Add(D("Fighting", "defeat", "Defeat", "{who} is defeated", "Takes all their health at once.", A(ArgKind.Actor, "who", "Who")));
            l.Add(D("Fighting", "revive", "Bring back", "{who} gets back up", "Someone who was defeated stands up again.",
                A(ArgKind.Actor, "who", "Who"), Num("percent", "Health (%)", 100, 1, 100)));
            l.Add(D("Fighting", "safe", "Can be hurt", "{who}: {state}", "", A(ArgKind.Actor, "who", "Who", Player), Opt("state", "From now on", "Can't be hurt", "Can be hurt")));
            l.Add(D("Fighting", "equip", "Hold a weapon", "{who} holds {item}", "For the player, it goes in their bag too.",
                A(ArgKind.Actor, "who", "Who", Player), A(ArgKind.Weapon, "item", "Weapon")));
            l.Add(D("Fighting", "attack", "Attack", "{who} attacks {target}", "Uses whatever they are holding, or their fists.",
                A(ArgKind.Actor, "who", "Who"), A(ArgKind.Actor, "target", "Target", Player), Opt("until", "Stops", "After one attack", "When someone is defeated"), Wait()));
            l.Add(D("Fighting", "attitude", "Change attitude", "{who}: {fight}", "What they do when there is a fight.",
                A(ArgKind.Actor, "who", "Character"), Opt("fight", "In a fight", Fighting.Attitudes)));
            l.Add(D("Fighting", "blast", "Explosion", "Explosion at {at}", "Hurts everyone near it and knocks things about.",
                A(ArgKind.Place, "at", "At", Activator), Num("damage", "Damage", 60, 0, 1000), Num("radius", "Size (m)", 4, 0.5f, 30), Yes("player", "Can hurt the player", true)));
            l.Add(D("Fighting", "boss_bar", "Boss health bar", "Health bar for {who}: {state}", "A big bar across the top of the screen.",
                A(ArgKind.Actor, "who", "Who"), Opt("state", "Bar", "Shown", "Hidden"), A(ArgKind.Text, "name", "Name on it").Help("Leave empty to use their name.").When("state", "Shown")));
            l.Add(D("Fighting", "checkpoint", "Checkpoint", "Checkpoint", "If the player is defeated, \"Try again\" brings them back to this moment. Every scene also starts with one."));

            // ---- Objects ----
            l.Add(D("Objects", "show", "Appear / spawn", "Show {what}", "Makes a hidden object or character appear.",
                A(ArgKind.Object, "what", "Object"), A(ArgKind.Place, "at", "At (optional)"), Opt("style", "Style", "Pop in", "Fade in", "Instant", "Puff of smoke")));
            l.Add(D("Objects", "hide", "Disappear", "Hide {what}", "",
                A(ArgKind.Object, "what", "Object", ""), Opt("style", "Style", "Pop out", "Fade out", "Instant", "Puff of smoke")));
            l.Add(D("Objects", "clone", "Spawn a copy", "Spawn copy of {what}", "Creates a new copy each time it runs.",
                A(ArgKind.Object, "what", "Copy of"), A(ArgKind.Place, "at", "At"), Num("count", "How many", 1, 1, 20), Num("spread", "Spread", 0, 0, 10)));
            l.Add(D("Objects", "move", "Move object", "Move {what}", "",
                A(ArgKind.Object, "what", "Object"), Opt("mode", "Move", "By an amount", "To a place"),
                A(ArgKind.Vector, "by", "Amount (x y z)", "0 1 0").When("mode", "By an amount"), A(ArgKind.Place, "to", "Place").When("mode", "To a place"),
                Num("seconds", "Seconds", 1, 0, 60), Opt("ease", "Motion", Easings), Wait()));
            l.Add(D("Objects", "rotate", "Rotate object", "Rotate {what}", "Great for doors: rotate 90 on Y.",
                A(ArgKind.Object, "what", "Object"), A(ArgKind.Vector, "by", "Degrees", "0 90 0"),
                Num("seconds", "Seconds", 1, 0, 60), Opt("ease", "Motion", Easings), Wait()));
            l.Add(D("Objects", "resize", "Resize object", "Resize {what}", "",
                A(ArgKind.Object, "what", "Object"), Num("size", "New size (x)", 1.5f, 0.05f, 10), Num("seconds", "Seconds", 1, 0, 60), Opt("ease", "Motion", Easings), Wait()));
            l.Add(D("Objects", "paint", "Change colour", "Paint {what} {color}", "",
                A(ArgKind.Object, "what", "Object"), A(ArgKind.Color, "color", "Colour", "#FF4040"), Num("glow", "Glow", 0, 0, 5), Num("seconds", "Seconds", 0.5f, 0, 30)));
            l.Add(D("Objects", "path", "Recorded move", "{what}: {path} ({mode})", "Plays a movement you recorded by driving or flying the object yourself.",
                A(ArgKind.Object, "what", "Object"), Opt("mode", "Play", PropMoves.Modes).Help("Stop leaves it where it is. Playing it again carries on from there."),
                A(ArgKind.Recording, "path", "Recording").When("mode", PropMoves.Once, PropMoves.Back, PropMoves.Loop, PropMoves.Both), Num("speed", "Speed (x)", 1, 0.1f, 5).When("mode", PropMoves.Once, PropMoves.Back, PropMoves.Loop, PropMoves.Both),
                Wait().When("mode", PropMoves.Once, PropMoves.Back)));
            l.Add(D("Objects", "motion", "Looping motion", "{what}: {motion}", "",
                A(ArgKind.Object, "what", "Object"), Opt("motion", "Motion", "Spin", "Bob", "Sway", "Shake", "Pulse", "Stop"), Num("speed", "Speed", 1, 0.1f, 10), Num("amount", "Amount", 1, 0.1f, 10)));
            l.Add(D("Objects", "physics", "Drop / push", "Push {what}", "Turns on physics for a shape and gives it a shove.",
                A(ArgKind.Object, "what", "Object"), A(ArgKind.Vector, "push", "Push (x y z)", "0 2 0")));
            l.Add(D("Objects", "effect", "Play effect", "{effect} at {at}", "",
                Opt("effect", "Effect", Effects), A(ArgKind.Place, "at", "At", Activator), A(ArgKind.Color, "color", "Tint", "#FFFFFF"), Num("size", "Size", 1, 0.1f, 10), Num("seconds", "Seconds", 2, 0.1f, 60)));

            // ---- Player ----
            l.Add(D("Player", "teleport", "Teleport", "Teleport {who} to {to}", "Moves the player or any character instantly.",
                A(ArgKind.Actor, "who", "Who", Player), A(ArgKind.Place, "to", "To")));
            l.Add(D("Player", "drive", "Get in or out of a car", "Player: {do} {what}", "Happens at once. The player can also do it themselves with E, next to anything that is set to be driven.",
                Opt("do", "Do", "Get in", "Get out"), A(ArgKind.Object, "what", "Car").When("do", "Get in")));
            l.Add(D("Player", "controls", "Lock controls", "Controls: {state}", "",
                Opt("state", "Player controls", "Locked", "Unlocked")));
            l.Add(D("Player", "flashlight", "Flashlight", "Flashlight: {state}", "\"On\" also gives them one if they had none. They switch it themselves with F.", Opt("state", "Flashlight", "On", "Off", "Taken away")));
            l.Add(D("Player", "view", "Change view", "View: {view}", "", Opt("view", "View", "Third person", "First person")));
            l.Add(D("Player", "give", "Give item", "Give {count} x {item}", "", A(ArgKind.Item, "item", "Item"), Num("count", "Count", 1, 1, 99)));
            l.Add(D("Player", "take", "Take item", "Take {count} x {item}", "", A(ArgKind.Item, "item", "Item"), Num("count", "Count", 1, 1, 99)));
            l.Add(D("Player", "objective", "Add objective", "Objective: {text}", "", A(ArgKind.Text, "text", "Objective", "Find the key")));
            l.Add(D("Player", "objective_done", "Complete objective", "Completed: {text}", "", A(ArgKind.Objective, "text", "Objective")));

            // ---- Camera ----
            var cut = D("Camera", "cutscene", "Cutscene", "Cutscene ({n})", "The player can only watch while these steps run. Afterwards the camera goes back to them.",
                Yes("bars", "Cinematic bars", true), Yes("skip", "Player can skip it", true).Help("From the pause menu. Everything the steps change still happens."), Num("seconds", "Camera return seconds (0 = cut)", 0.8f, 0, 10));
            cut.hasThen = true;
            l.Add(cut);
            l.Add(D("Camera", "camera", "Camera shot", "Camera: {camera}", "Switches to a camera you placed in the scene.",
                A(ArgKind.Camera, "camera", "Camera"), Num("seconds", "Blend seconds (0 = cut)", 0, 0, 20), A(ArgKind.Place, "look", "Keep looking at"), Yes("bars", "Cinematic bars", true), Wait()));
            l.Add(D("Camera", "camera_move", "Camera move", "{camera} moves", "Plays a movement you recorded by flying the camera yourself.",
                A(ArgKind.Camera, "camera", "Camera"), Num("seconds", "Blend seconds (0 = cut)", 0, 0, 20).Help("Glides from the current view into the move."), A(ArgKind.Place, "look", "Keep looking at").Help("Follows the recorded path, but always turned towards this."), Yes("bars", "Cinematic bars", true), Wait()));
            l.Add(D("Camera", "camera_back", "Return camera", "Camera back to player", "", Num("seconds", "Blend seconds", 0.8f, 0, 10), Wait()));
            l.Add(D("Camera", "shake", "Shake camera", "Camera shake", "", Num("strength", "Strength", 1, 0.1f, 5), Num("seconds", "Seconds", 0.6f, 0.1f, 20)));
            l.Add(D("Camera", "fade", "Fade screen", "Fade to {to}", "", Opt("to", "To", "Black", "White", "Red", "Clear"), Num("seconds", "Seconds", 1, 0, 20), Wait()));

            // ---- World ----
            l.Add(D("World", "time", "Time of day", "Time: {hour}:00", "", Num("hour", "Hour", 20, 0, 24), Num("seconds", "Seconds", 3, 0, 60), Wait(false)));
            l.Add(D("World", "weather", "Weather", "Weather: {weather}", "", Opt("weather", "Weather", Weathers)));
            l.Add(D("World", "lightning", "Lightning", "Lightning strikes", "A flash, a bolt in the sky and a clap of thunder, in any weather."));
            l.Add(D("World", "gravity", "Gravity", "Gravity: {amount}", "1 is normal. Less makes jumps higher and falls slower.", Num("amount", "Gravity", 1, 0.05f, 3)));
            l.Add(D("World", "light", "Change light", "Light {light}", "",
                A(ArgKind.Light, "light", "Light"), Num("intensity", "Brightness (0 = off)", 3, 0, 20), A(ArgKind.Color, "color", "Colour", "#FFDBA6"), Num("seconds", "Seconds", 0.3f, 0, 20)));
            l.Add(D("World", "sound", "Play sound", "Sound: {sound}", "", A(ArgKind.Sound, "sound", "Sound", "Chime"), Num("volume", "Volume", 0.8f, 0, 1), Num("pitch", "Pitch", 1, 0.3f, 3), A(ArgKind.Place, "at", "From (optional)")));
            l.Add(D("World", "music", "Play music", "Music: {music}", "", A(ArgKind.Music, "music", "Music", "Calm"), Num("volume", "Volume", 0.5f, 0, 1), Num("seconds", "Fade seconds", 1.5f, 0, 10)));

            // ---- Logic ----
            l.Add(D("Logic", "wait", "Wait", "Wait {seconds}s", "", Num("seconds", "Seconds", 1, 0, 120)));
            l.Add(D("Logic", "set", "Set variable", "{var} {op} {value}", "Variables remember things: choices made, points, names.",
                A(ArgKind.Variable, "var", "Variable"), Opt("op", "Change", "=", "+", "-", "x", "toggle", "random 1 to"), A(ArgKind.Text, "value", "Value", "yes")));
            var iff = D("Logic", "if", "If / else", "If {conditions}", "Runs different actions depending on conditions.");
            iff.hasConditions = iff.hasThen = iff.hasElse = true;
            l.Add(iff);
            var rnd = D("Logic", "random", "Random", "Random: one of {n}", "Picks one branch at random.");
            rnd.hasBranches = true;
            l.Add(rnd);
            var rep = D("Logic", "repeat", "Repeat", "Repeat {times}x", "", Num("times", "Times", 3, 1, 100));
            rep.hasThen = true;
            l.Add(rep);
            var par = D("Logic", "together", "At the same time", "At the same time ({n})", "Starts these actions and continues without waiting.", Yes("wait", "Wait for all", true));
            par.hasThen = true;
            l.Add(par);
            l.Add(D("Logic", "run", "Run trigger", "Run {trigger}", "Runs another trigger's actions.", A(ArgKind.Trigger, "trigger", "Trigger"), Wait()));
            l.Add(D("Logic", "switch", "Trigger on / off", "{trigger}: {state}", "", A(ArgKind.Trigger, "trigger", "Trigger"), Opt("state", "State", "On", "Off", "Reset")));
            l.Add(D("Logic", "scene", "Go to scene", "Go to {scene}", "", A(ArgKind.Scene, "scene", "Scene"), Opt("fade", "Fade", "Black", "White", "None")));
            l.Add(D("Logic", "end", "End story", "Ending: {name}", "Stops the story and shows an ending screen.",
                A(ArgKind.Text, "name", "Ending name", "The End"), A(ArgKind.LongText, "text", "Text"), Opt("mood", "Kind", "Good", "Neutral", "Bad", "Secret")));
            l.Add(D("Logic", "stop", "Stop here", "Stop this sequence", ""));
            l.Add(D("Logic", "note", "Note", "// {text}", "A reminder for yourself. Does nothing.", A(ArgKind.LongText, "text", "Note")));
            return l;
        }

        static string[] With(string first, string[] rest)
        {
            var r = new string[rest.Length + 1];
            r[0] = first;
            Array.Copy(rest, 0, r, 1, rest.Length);
            return r;
        }

        // ---- Summaries ----

        public static string Summary(StoryAction a, Story story, StoryScene scene)
        {
            var def = Get(a.type);
            if (def == null) return "Unknown action (" + a.type + ")";
            var sb = new StringBuilder();
            var s = def.summary;
            for (int i = 0; i < s.Length; i++)
            {
                int end = s[i] == '{' ? s.IndexOf('}', i) : -1;
                if (end < 0) { sb.Append(s[i]); continue; }
                var key = s.Substring(i + 1, end - i - 1);
                i = end;
                if (key == "n") sb.Append((a.choices?.Count ?? a.then?.Count) ?? 0);
                else if (key == "conditions") sb.Append(Describe(a.conditions, a.any, story, scene));
                else if (def.Arg(key)?.kind == ArgKind.Recording) sb.Append(scene?.Find(a.Str("what"))?.Path(a.Str(key))?.name ?? "recorded move");
                else if (def.Arg(key)?.Visible(a) != false) sb.Append(Pretty(def.Arg(key), a.Str(key), story, scene));
            }
            var text = sb.ToString().Replace('\n', ' ');
            if (def.hasChoices && a.choices != null && a.choices.Count > 0) text += "  [" + a.choices.Count + (a.choices.Count == 1 ? " choice]" : " choices]");
            return text.Length > 110 ? text.Substring(0, 107) + "..." : text;
        }

        public static string Pretty(ArgDef arg, string v, Story story, StoryScene scene)
        {
            if (arg == null) return v;
            switch (arg.kind)
            {
                case ArgKind.Actor: case ArgKind.Object: case ArgKind.Place: case ArgKind.Camera: case ArgKind.Trigger: case ArgKind.Light:
                    return ObjectName(v, scene);
                case ArgKind.Variable: return story?.Variable(v)?.name ?? "(variable?)";
                case ArgKind.Item: return story?.Item(v)?.name ?? "(item?)";
                case ArgKind.Weapon: return string.IsNullOrEmpty(v) ? "nothing" : story?.Item(v)?.name ?? "(weapon?)";
                case ArgKind.Scene: return story?.Scene(v)?.name ?? "(scene?)";
                case ArgKind.Design: return story?.Character(v)?.name ?? "(design?)";
                default: return string.IsNullOrEmpty(v) ? "..." : v;
            }
        }

        public static string ObjectName(string v, StoryScene scene)
        {
            if (v == Player) return "Player";
            if (v == Narrator) return "Narrator";
            if (v == Activator) return "Whoever set it off";
            if (v == Fighting.Enemies) return "Every enemy";
            return scene?.Find(v)?.name ?? "(not set)";
        }

        public static string Describe(List<Condition> list, bool any, Story story, StoryScene scene)
        {
            if (list == null || list.Count == 0) return "always";
            var sb = new StringBuilder();
            for (int i = 0; i < list.Count; i++)
            {
                if (i > 0) sb.Append(any ? " or " : " and ");
                sb.Append(Describe(list[i], story, scene));
            }
            return sb.ToString();
        }

        static readonly string[] OpText = { "is", "is not", ">", ">=", "<", "<=" };

        public static string Describe(Condition c, Story story, StoryScene scene)
        {
            switch (c.kind)
            {
                case CondKind.Variable: return (story?.Variable(c.target)?.name ?? "(variable?)") + " " + OpText[(int)c.op] + " " + c.value;
                case CondKind.HasItem: return (Val.Bool(c.value) ? "has " : "doesn't have ") + (story?.Item(c.target)?.name ?? "(item?)");
                case CondKind.TriggerFired: return ObjectName(c.target, scene) + (Val.Bool(c.value) ? " has run" : " hasn't run");
                case CondKind.ObjectVisible: return ObjectName(c.target, scene) + (Val.Bool(c.value) ? " is visible" : " is hidden");
                case CondKind.Driving: return (Val.Bool(c.value) ? "driving" : "not driving") + (string.IsNullOrEmpty(c.target) ? "" : " " + ObjectName(c.target, scene));
                case CondKind.ObjectiveDone: return "\"" + c.target + "\" " + (Val.Bool(c.value) ? "done" : "not done");
                case CondKind.Chance: return c.value + "% chance";
                case CondKind.Health: return ObjectName(c.target, scene) + " health " + OpText[(int)c.op] + " " + c.value;
                case CondKind.Defeated: return ObjectName(c.target, scene) + (Val.Bool(c.value) ? " defeated" : " not defeated");
                case CondKind.Holding: return (Val.Bool(c.value) ? "holding " : "not holding ") + (string.IsNullOrEmpty(c.target) ? "a weapon" : story?.Item(c.target)?.name ?? "(weapon?)");
            }
            return "?";
        }

        // ---- Walking nested actions ----

        public static void Walk(List<StoryAction> list, Action<StoryAction> visit)
        {
            if (list == null) return;
            foreach (var a in list)
            {
                visit(a);
                if (a.choices != null) foreach (var c in a.choices) Walk(c.actions, visit);
                Walk(a.then, visit);
                Walk(a.other, visit);
            }
        }

        public static void WalkScene(StoryScene scene, Action<StoryAction, SceneObject> visit)
        {
            foreach (var o in scene.objects)
                if (o.trigger != null) Walk(o.trigger.actions, a => visit(a, o));
        }

        public static List<string> Objectives(Story story)
        {
            var r = new List<string>();
            foreach (var s in story.scenes)
                WalkScene(s, (a, _) => { if (a.type == "objective" && !r.Contains(a.Str("text"))) r.Add(a.Str("text")); });
            return r;
        }

        public static List<string> Endings(Story story)
        {
            var r = new List<string>();
            foreach (var s in story.scenes)
                WalkScene(s, (a, _) => { if (a.type == "end" && !r.Contains(a.Str("name"))) r.Add(a.Str("name")); });
            return r;
        }
    }
}
