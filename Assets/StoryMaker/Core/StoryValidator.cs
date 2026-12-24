using System.Collections.Generic;

namespace StoryMaker
{
    public enum IssueLevel { Error, Warning, Tip }

    public sealed class Issue
    {
        public IssueLevel level;
        public string message, sceneId, objectId;
    }

    /// <summary>Finds mistakes an author would otherwise only discover while playing.</summary>
    public static class StoryValidator
    {
        public static List<Issue> Check(Story story)
        {
            var issues = new List<Issue>();
            bool anyEnding = false, anyTrigger = false;
            var usedScenes = new HashSet<string> { story.StartScene?.id };
            var given = new HashSet<string>();

            foreach (var scene in story.scenes)
            {
                void Add(IssueLevel l, SceneObject o, string m) =>
                    issues.Add(new Issue { level = l, sceneId = scene.id, objectId = o?.id, message = scene.name + (o != null ? " > " + o.name : "") + ": " + m });

                if (!scene.objects.Exists(o => o.marker != null && o.marker.playerStart))
                    Add(IssueLevel.Warning, null, "no Player Start marker, so the player begins at the centre.");

                var called = new HashSet<string>();
                ActionCatalog.WalkScene(scene, (a, _) =>
                {
                    if (a.type == "run" || a.type == "switch") called.Add(a.Str("trigger"));
                    if (a.choices != null) foreach (var c in a.choices) if (!string.IsNullOrEmpty(c.runTrigger)) called.Add(c.runTrigger);
                });

                foreach (var o in scene.objects)
                {
                    if (o.actor != null)
                    {
                        if (story.Character(o.actor.design) == null) Add(IssueLevel.Warning, o, "has no character design, so a default one is used.");
                        if (!Armed(story, o.actor.weapon)) Add(IssueLevel.Error, o, "holds a weapon that no longer exists.");
                        if (o.actor.behaviour == "Patrol" && o.actor.patrol.Count == 0) Add(IssueLevel.Warning, o, "is set to patrol but has no patrol points.");
                    }
                    var t = o.trigger;
                    if (t == null) continue;
                    anyTrigger = true;
                    if (t.actions.Count == 0) Add(IssueLevel.Warning, o, "this trigger has no actions.");
                    if (t.when == TriggerWhen.OnlyWhenCalled && !called.Contains(o.id)) Add(IssueLevel.Warning, o, "nothing ever calls this trigger.");
                    if (!t.enabled && !called.Contains(o.id)) Add(IssueLevel.Warning, o, "is off and nothing turns it on.");
                    if (t.when == TriggerWhen.ConditionsMet && t.conditions.Count == 0) Add(IssueLevel.Warning, o, "waits for conditions but has none, so it runs immediately.");
                    if (t.activator == TriggerActivator.SpecificCharacter && scene.Find(t.activatorId)?.actor == null) Add(IssueLevel.Error, o, "is waiting for a specific character that isn't set.");
                    CheckConditions(t.conditions, story, scene, m => Add(IssueLevel.Error, o, m));
                    ActionCatalog.Walk(t.actions, a =>
                    {
                        if (a.off) return;
                        CheckAction(a, story, scene, (l, m) => Add(l, o, m));
                        if (a.type == "end") anyEnding = true;
                        if (a.type == "give") given.Add(a.Str("item"));
                        if (a.type == "scene") usedScenes.Add(a.Str("scene"));
                    });
                }
            }

            if (!Armed(story, story.player.weapon)) issues.Add(new Issue { level = IssueLevel.Error, message = "The player starts with a weapon that no longer exists (Story settings)." });
            foreach (var i in story.items)
            {
                if (i.ammo && given.Contains(i.id) && !story.items.Exists(x => x.weapon != null && x.weapon.ammo == i.id)) issues.Add(new Issue { level = IssueLevel.Tip, message = i.name + ": no weapon uses it yet. Choose it under Story > Weapons > Uses." });
                if (i.weapon == null) continue;
                if (Weapons.Parts(i.weapon, story) == null) issues.Add(new Issue { level = IssueLevel.Error, message = i.name + ": the set piece it is made of is gone (Story > Weapons)." });
                var ammo = story.Item(i.weapon.ammo);
                if (i.weapon.ammo.Length > 0 && ammo == null) issues.Add(new Issue { level = IssueLevel.Error, message = i.name + ": its ammunition no longer exists (Story > Weapons)." });
                else if (ammo != null && !given.Contains(ammo.id)) issues.Add(new Issue { level = IssueLevel.Warning, message = i.name + " uses " + ammo.name + ", but nothing gives the player any." });
            }

            if (anyTrigger && !anyEnding)
                issues.Add(new Issue { level = IssueLevel.Tip, message = "Your story has no \"End story\" action yet." });
            foreach (var s in story.scenes)
                if (!usedScenes.Contains(s.id)) issues.Add(new Issue { level = IssueLevel.Tip, sceneId = s.id, message = s.name + ": no action goes to this scene." });
            if (story.Character(story.player.design) == null)
                issues.Add(new Issue { level = IssueLevel.Tip, message = "No player character chosen (Story > Player). The base character is used." });

            issues.Sort((a, b) => a.level.CompareTo(b.level));
            return issues;
        }

        static void CheckAction(StoryAction a, Story story, StoryScene scene, System.Action<IssueLevel, string> add)
        {
            var def = ActionCatalog.Get(a.type);
            if (def == null) { add(IssueLevel.Error, "unknown action \"" + a.type + "\"."); return; }
            foreach (var arg in def.args)
            {
                if (!arg.Visible(a)) continue;
                var v = a.Str(arg.key);
                bool optional = arg.label.Contains("optional") || arg.key == "look";
                bool bad = false;
                switch (arg.kind)
                {
                    case ArgKind.Actor: bad = !v.StartsWith("@") && scene.Find(v)?.actor == null; break;
                    case ArgKind.Object: case ArgKind.Place: bad = !v.StartsWith("@") && scene.Find(v) == null; break;
                    case ArgKind.Camera: bad = scene.Find(v)?.camera == null; break;
                    case ArgKind.Light: bad = scene.Find(v)?.light == null; break;
                    case ArgKind.Trigger: bad = scene.Find(v)?.trigger == null; break;
                    case ArgKind.Variable: bad = story.Variable(v) == null; break;
                    case ArgKind.Item: bad = story.Item(v) == null; break;
                    case ArgKind.Weapon: bad = !Armed(story, v); break;
                    case ArgKind.Scene: bad = story.Scene(v) == null; break;
                    case ArgKind.Design: bad = story.Character(v) == null; break;
                }
                if (bad && !(optional && v == "")) add(IssueLevel.Error, "\"" + def.label + "\" needs a valid " + arg.label.ToLowerInvariant() + ".");
            }
            if (a.type == "camera_move" && scene.Find(a.Str("camera"))?.camera is CameraDef cam && cam.move == null) add(IssueLevel.Warning, "\"Camera move\" uses a camera with nothing recorded yet.");
            if (a.type == "path" && a.Str("mode") != PropMoves.Stop && scene.Find(a.Str("what")) is SceneObject prop && prop.Path(a.Str("path")) == null) add(IssueLevel.Warning, "\"Recorded move\" has nothing recorded for " + prop.name + " yet.");
            if (a.type == "drive" && a.Str("do") == "Get in" && scene.Find(a.Str("what")) is SceneObject car && car.drive == null) add(IssueLevel.Warning, "\"Get in or out of a car\": " + car.name + " isn't set to be driven by the player.");
            if (a.type == "cutscene" && (a.then == null || a.then.Count == 0)) add(IssueLevel.Warning, "\"Cutscene\" has no steps.");
            if (def.hasConditions) CheckConditions(a.conditions, story, scene, m => add(IssueLevel.Error, m));
            if (def.hasBranches && (a.choices == null || a.choices.Count == 0)) add(IssueLevel.Warning, "\"Random\" has no branches.");
            if (!def.hasChoices || a.choices == null) return;
            foreach (var c in a.choices)
            {
                if (string.IsNullOrWhiteSpace(c.text)) add(IssueLevel.Warning, "a dialogue choice has no text.");
                if (!string.IsNullOrEmpty(c.runTrigger) && scene.Find(c.runTrigger)?.trigger == null) add(IssueLevel.Error, "choice \"" + c.text + "\" runs a trigger that no longer exists.");
                CheckConditions(c.conditions, story, scene, m => add(IssueLevel.Error, m));
            }
        }

        /// <summary>No weapon at all is fine too.</summary>
        static bool Armed(Story story, string item) => string.IsNullOrEmpty(item) || story.Item(item)?.weapon != null;

        static void CheckConditions(List<Condition> list, Story story, StoryScene scene, System.Action<string> add)
        {
            if (list == null) return;
            foreach (var c in list)
            {
                if (c.kind == CondKind.Variable && story.Variable(c.target) == null) add("a condition has no variable set.");
                if (c.kind == CondKind.HasItem && story.Item(c.target) == null) add("a condition has no item set.");
                if (c.kind == CondKind.TriggerFired && scene.Find(c.target)?.trigger == null) add("a condition has no trigger set.");
                if (c.kind == CondKind.Health && c.target != ActionCatalog.Player && scene.Find(c.target)?.actor == null) add("a health condition has no character set.");
                if (c.kind == CondKind.Defeated)
                {
                    if (c.target == Fighting.Enemies) { if (!scene.objects.Exists(o => o.actor != null && o.actor.fight == "Attack on sight")) add("waits for every enemy to be defeated, but nobody here attacks on sight."); }
                    else if (c.target != ActionCatalog.Player && scene.Find(c.target)?.actor == null) add("a \"defeated\" condition has no character set.");
                }
                if (c.kind == CondKind.Holding && !Armed(story, c.target)) add("a condition asks for a weapon that no longer exists.");
                if (c.kind == CondKind.Driving && !string.IsNullOrEmpty(c.target) && scene.Find(c.target)?.drive == null) add("a \"driving\" condition asks for something that can't be driven.");
                if (c.kind == CondKind.ObjectVisible && scene.Find(c.target) == null) add("a condition has no object set.");
            }
        }
    }
}
