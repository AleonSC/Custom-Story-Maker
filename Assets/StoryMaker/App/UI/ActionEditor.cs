using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>
    /// The list of steps a trigger runs. Steps that contain other steps (choices, if/else, repeat...) open in place,
    /// with a trail at the top to get back out.
    /// </summary>
    public sealed class ActionEditor
    {
        struct Step { public string action, slot; }     // slot: "then", "other" or a choice id

        readonly EditorModel model;
        readonly IEditorHost host;
        readonly List<Step> path = new List<Step>();
        readonly HashSet<string> expanded = new HashSet<string>();
        static string copied;
        SceneObject trigger;
        VisualElement body;

        public ActionEditor(EditorModel model, IEditorHost host) { this.model = model; this.host = host; }

        public void Show(SceneObject o, VisualElement into)
        {
            if (trigger == null || trigger.id != o.id) path.Clear();
            trigger = o; body = into;
            Fill();
        }

        void Touch(StoryAction a, string key) => model.Touch(a.id + "." + key);
        /// <summary>For edits that change which rows are shown. The inspector is rebuilt, which calls Show again.</summary>
        void Rebuild(string key, Action change) => model.Edit(key, change, Change.Structure);

        List<StoryAction> Resolve(out List<(string label, int depth)> trail)
        {
            trail = new List<(string, int)> { ("Steps", 0) };
            var list = trigger.trigger.actions;
            for (int i = 0; i < path.Count; i++)
            {
                var a = list.Find(x => x.id == path[i].action);
                List<StoryAction> next = null; string label = null;
                if (a != null)
                {
                    var def = ActionCatalog.Get(a.type);
                    if (path[i].slot == "then") { next = a.then; label = a.type == "if" ? "If true" : def.label; }
                    else if (path[i].slot == "other") { next = a.other; label = "Otherwise"; }
                    else { var c = a.choices?.Find(x => x.id == path[i].slot); next = c?.actions; label = c == null ? null : c.text.Length > 0 ? "\"" + Short(c.text, 26) + "\"" : "Branch"; }
                }
                if (next == null) { path.RemoveRange(i, path.Count - i); break; }
                list = next;
                trail.Add((label, i + 1));
            }
            return list;
        }

        static string Short(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "...";

        void Fill()
        {
            body.Clear();
            var list = Resolve(out var trail);
            if (trail.Count > 1)
            {
                var row = Ui.Box("trail");
                foreach (var (label, depth) in trail)
                {
                    if (depth > 0) row.Add(new Icon("right", 10));
                    bool last = depth == trail.Count - 1;
                    var t = Ui.Box("trail-item" + (last ? " on" : ""), Ui.Text(label, "trail-text"));
                    int d = depth;
                    if (!last) Ui.OnClick(t, () => { path.RemoveRange(d, path.Count - d); Fill(); });
                    row.Add(t);
                }
                body.Add(row);
            }
            for (int i = 0; i < list.Count; i++) body.Add(Row(list, i));
            if (list.Count == 0) body.Add(Ui.Text(path.Count > 0 ? "Nothing happens yet. Add the first step." : "This trigger doesn't do anything yet. Add the first step.", "dim wrap pad"));
            VisualElement add = null;
            add = Ui.Btn("Add step", "plus", () => AddMenu(add, list, list.Count), "wide primary-line");
            var foot = Ui.Box("add-row", add);
            if (copied != null) foot.Add(Ui.Btn("Paste", "copy", () => Rebuild("paste step", () => { var a = StoryJson.FromJson<StoryAction>(copied); Fresh(a); list.Add(a); expanded.Add(a.id); })));
            body.Add(foot);
        }

        static void Fresh(StoryAction a) => ActionCatalog.Walk(new List<StoryAction> { a }, x => { x.id = Ids.New(); if (x.choices != null) foreach (var c in x.choices) c.id = Ids.New(); });

        void AddMenu(VisualElement anchor, List<StoryAction> list, int at)
        {
            var opts = new List<Opt>();
            foreach (var d in ActionCatalog.All) opts.Add(new Opt(d.type, d.label, d.category, IconFor(d)));
            Popups.Menu(anchor, opts, null, type => Rebuild("add step", () =>
            {
                var a = ActionCatalog.Create(type);
                Guess(a);
                list.Insert(at, a);
                expanded.Clear(); expanded.Add(a.id);
            }));
        }

        /// <summary>Fills in the obvious target when there is only one candidate.</summary>
        void Guess(StoryAction a)
        {
            foreach (var arg in ActionCatalog.Get(a.type).args)
            {
                if (!string.IsNullOrEmpty(a.Str(arg.key)) && !(a.type == "dialogue" && arg.key == "who")) continue;
                var o = arg.kind == ArgKind.Camera ? model.scene.objects.FindAll(x => x.camera != null) : arg.kind == ArgKind.Light ? model.scene.objects.FindAll(x => x.light != null) : arg.kind == ArgKind.Actor ? model.scene.objects.FindAll(x => x.actor != null) : null;
                if (o != null && o.Count == 1) a.args[arg.key] = o[0].id;
                if (arg.kind == ArgKind.Variable && model.story.variables.Count == 1) a.args[arg.key] = model.story.variables[0].id;
                if (arg.kind == ArgKind.Item && model.story.items.Count == 1) a.args[arg.key] = model.story.items[0].id;
                if (arg.kind == ArgKind.Weapon) a.args[arg.key] = model.story.items.Find(i => i.weapon != null)?.id ?? "";
            }
        }

        public static string IconFor(ActionDef d)
        {
            switch (d.type)
            {
                case "cutscene": case "path": return "film";
                case "dialogue": case "subtitle": return "talk";
                case "title": case "note": return "text";
                case "if": case "random": return "branch";
                case "repeat": case "together": return "loop";
                case "run": case "switch": return "bolt";
                case "wait": case "time": return "clock";
                case "scene": return "door";
                case "end": return "flag";
                case "sound": case "music": return "sound";
                case "light": return "bulb";
                case "show": return "eye";
                case "hide": return "eyeoff";
                case "move": return "move";
                case "rotate": return "rotate";
                case "resize": return "scale";
                case "give": case "take": return "bag";
                case "set": return "gear";
                case "heal": case "revive": return "heart";
                case "safe": return "shield";
                case "equip": case "attack": return "sword";
                case "hurt": case "defeat": return "target";
                case "checkpoint": return "flag";
                case "blast": return "spark";
                case "boss_bar": case "attitude": return "person";
            }
            switch (d.category) { case "Characters": return "person"; case "Objects": return "cube"; case "Fighting": return "sword"; case "Camera": return "camera"; case "World": return "sun"; case "Player": return "flag"; default: return "spark"; }
        }

        VisualElement Row(List<StoryAction> list, int index)
        {
            var a = list[index];
            var def = ActionCatalog.Get(a.type);
            if (def == null) return Ui.Box("step", Ui.Box("step-head", Ui.Text("Unknown step: " + a.type, "step-label"), Ui.Gap(), Ui.IconBtn("trash", () => Rebuild("delete step", () => list.RemoveAt(index)), null, "tiny")));
            bool open = expanded.Contains(a.id);
            var summary = Ui.Text(Summary(a), "step-sum");
            VisualElement more = null;
            more = Ui.IconBtn("dots", () => Popups.Commands(more,
                ("copy", "Duplicate", () => Rebuild("duplicate step", () => { var c = StoryJson.Clone(a); Fresh(c); list.Insert(index + 1, c); })),
                ("save", "Copy", () => { copied = StoryJson.ToJson(a); Fill(); }),
                (a.off ? "eye" : "eyeoff", a.off ? "Turn on" : "Skip this step", () => Rebuild("toggle step", () => a.off = !a.off)),
                ("plus", "Add a step above", () => AddMenu(more, list, index)),
                ("trash", "Delete", () => Rebuild("delete step", () => list.Remove(a)))), null, "tiny");
            var head = Ui.Box("step-head", Ui.Box("step-icon", new Icon(IconFor(def), 15)), Ui.Col(Ui.Text(def.label, "step-label"), summary),
                Ui.IconBtn("up", () => { if (index > 0) Rebuild("move step", () => { list.RemoveAt(index); list.Insert(index - 1, a); }); }, null, "tiny"),
                Ui.IconBtn("down", () => { if (index < list.Count - 1) Rebuild("move step", () => { list.RemoveAt(index); list.Insert(index + 1, a); }); }, null, "tiny"), more);
            head[1].AddToClassList("step-words");
            var card = Ui.Box("step c-" + def.category.ToLowerInvariant() + (a.off ? " off" : "") + (open ? " open" : ""), head);
            Ui.OnClick(head, () => { if (!expanded.Remove(a.id)) expanded.Add(a.id); Fill(); });
            if (open) card.Add(Details(a, def, summary)); else Peek(card, a, def);
            return card;
        }

        string Summary(StoryAction a)
        {
            if (a.type == "if") return ActionCatalog.Describe(a.conditions, a.any, model.story, model.scene);
            if (a.type == "note") return a.Str("text");
            if (a.type == "stop") return "Skips the steps below";
            if (a.type == "random") return "One of " + a.choices.Count;
            var s = ActionCatalog.Summary(a, model.story, model.scene);
            int cut = s.IndexOf("  [", StringComparison.Ordinal);
            return cut > 0 ? s.Substring(0, cut) : s;
        }

        /// <summary>Shows the branches of a closed step so the shape of the story is visible at a glance.</summary>
        void Peek(VisualElement card, StoryAction a, ActionDef def)
        {
            if (def.hasChoices || def.hasBranches) for (int i = 0; i < a.choices.Count; i++) card.Add(BranchLink(a, a.choices[i].id, Name(a, i), a.choices[i].actions, a.choices[i].conditions.Count > 0));
            if (def.hasThen) card.Add(BranchLink(a, "then", def.hasElse ? "If true" : "Steps", a.then, false));
            if (def.hasElse) card.Add(BranchLink(a, "other", "Otherwise", a.other, false));
        }

        static string Name(StoryAction a, int i) => a.choices[i].text.Length > 0 ? a.choices[i].text : a.type == "random" ? "Branch " + (i + 1) : "(empty choice)";

        VisualElement BranchLink(StoryAction a, string slot, string label, List<StoryAction> inside, bool locked)
        {
            var row = Ui.Box("branch", new Icon("branch", 13), Ui.Text(label, "branch-text"), locked ? new Icon("lock", 12) : null, Ui.Text(inside.Count == 0 ? "empty" : inside.Count + (inside.Count == 1 ? " step" : " steps"), "branch-count"), new Icon("right", 12));
            Ui.OnClick(row, () => Enter(a, slot));
            return row;
        }

        void Enter(StoryAction a, string slot) { path.Add(new Step { action = a.id, slot = slot }); Fill(); }

        // ---- One step's settings ----

        VisualElement Details(StoryAction a, ActionDef def, Label summary)
        {
            var box = Ui.Box("step-body");
            if (def.help.Length > 0) box.Add(Ui.Text(def.help, "dim wrap small-gap"));
            foreach (var arg in def.args)
            {
                if (!arg.Visible(a)) continue;
                var k = arg;
                bool controls = Array.Exists(def.args, x => x.showKey == k.key) || k.kind == ArgKind.Recording || Array.Exists(def.args, x => x.kind == ArgKind.Recording) && k.key == "what";
                box.Add(ArgFields.Make(k, a, model, host, v =>
                {
                    if (controls) { Rebuild("arg", () => ArgFields.Put(a, k, v)); return; }
                    a.args[k.key] = v; Touch(a, k.key); summary.text = Summary(a);
                }, trigger.id));
            }
            if (def.hasConditions)
            {
                box.Add(Ui.Text("If", "sub-title"));
                ConditionEditor.Fill(box, a.conditions, () => a.any, v => a.any = v, model, host, trigger.id);
            }
            if (def.hasThen) box.Add(BranchLink(a, "then", def.hasElse ? "If true" : "Steps", a.then, false));
            if (def.hasElse) box.Add(BranchLink(a, "other", "Otherwise", a.other, false));
            if (def.hasChoices) Choices(a, box);
            if (def.hasBranches) Branches(a, box);
            if (a.type == "camera_move")
            {
                var move = model.scene.Find(a.Str("camera"))?.camera?.move;
                box.Add(Ui.Btn(move == null ? "Take control and record" : "Record again", "record", () => host.RecordMove(trigger.id, a), "wide primary-line", "Plays this trigger up to here, then hands you the camera while the rest carries on"));
                box.Add(Ui.Text(move == null ? "Nothing recorded yet." : "The recording is " + Val.Str(Mathf.Round(move.seconds * 10f) / 10f) + " s long.", "dim wrap pad"));
            }
            if (a.type == "path" && a.Str("mode") != PropMoves.Stop)
            {
                var o = model.scene.Find(a.Str("what")); var p = o?.Path(a.Str("path"));
                if (o == null) box.Add(Ui.Text("Choose the object first.", "dim wrap pad"));
                else if (!PropMoves.CanRecord(o)) box.Add(Ui.Text(o.actor != null ? "Characters move with \"Walk to\"." : o.camera != null ? "Cameras have their own step: \"Camera move\"." : "Attach it to something that moves.", "dim wrap pad"));
                else
                {
                    const string tip = "Plays this trigger up to here, then lets you steer it while the rest carries on";
                    box.Add(Ui.Box("button-grid", Ui.Btn(p == null ? "Drive it" : "Drive it again", "record", () => host.RecordMove(trigger.id, a, false), "primary-line", tip), Ui.Btn(p == null ? "Fly it" : "Fly it again", "record", () => host.RecordMove(trigger.id, a, true), "primary-line", tip)));
                    box.Add(Ui.Text(p == null ? "Nothing recorded yet." : "The recording is " + Val.Str(Mathf.Round(p.move.seconds * 10f) / 10f) + " s long.", "dim wrap pad"));
                }
            }
            return box;
        }

        void Choices(StoryAction a, VisualElement box)
        {
            box.Add(Ui.Text("Player choices", "sub-title"));
            if (a.choices.Count == 0) box.Add(Ui.Text("None: the player just continues.", "dim wrap small-gap"));
            for (int i = 0; i < a.choices.Count; i++)
            {
                int k = i; var c = a.choices[i];
                var input = Ui.Input(c.text, v => { c.text = v; Touch(a, "choice" + k); }, false, "What the player can say");
                VisualElement more = null;
                more = Ui.IconBtn("dots", () => Popups.Commands(more,
                    ("up", "Move up", () => { if (k > 0) Rebuild("move choice", () => { a.choices.RemoveAt(k); a.choices.Insert(k - 1, c); }); }),
                    ("copy", "Duplicate", () => Rebuild("copy choice", () => { var n = StoryJson.Clone(c); n.id = Ids.New(); foreach (var x in n.actions) Fresh(x); a.choices.Insert(k + 1, n); })),
                    ("trash", "Delete", () => Rebuild("delete choice", () => a.choices.RemoveAt(k)))), null, "tiny");
                bool options = expanded.Contains(c.id);
                var card = Ui.Box("choice", Ui.Box("choice-head", Ui.Box("choice-num", Ui.Text((i + 1).ToString(), "choice-num-text")), input, more),
                    BranchLink(a, c.id, "What happens", c.actions, false));
                var runs = new List<Opt> { new Opt("", "Nothing else") };
                foreach (var o in model.scene.objects) if (o.trigger != null && o.id != trigger.id) runs.Add(new Opt(o.id, o.name, null, "bolt"));
                card.Add(Ui.DropRow("Then run", c.runTrigger, runs, v => { c.runTrigger = v; Touch(a, "run" + k); }, "A choice can also set off another trigger."));
                var toggle = Ui.Btn((options ? "Hide" : "Show only if...") + (c.conditions.Count > 0 ? "  (" + c.conditions.Count + ")" : ""), options ? "up" : "lock", () => { if (!expanded.Remove(c.id)) expanded.Add(c.id); Fill(); }, "mini" + (c.conditions.Count > 0 ? " on" : ""));
                card.Add(Ui.Box("choice-foot", toggle, Ui.Gap(), Once(c, a, k)));
                if (options) { var cond = Ui.Box("choice-cond"); ConditionEditor.Fill(cond, c.conditions, () => c.any, v => c.any = v, model, host, trigger.id); card.Add(cond); }
                box.Add(card);
            }
            box.Add(Ui.Btn("Add choice", "plus", () => Rebuild("add choice", () => a.choices.Add(new Choice())), "wide"));
        }

        VisualElement Once(Choice c, StoryAction a, int k)
        {
            VisualElement b = null;
            b = Ui.Btn("Once", c.once ? "check" : null, () => Rebuild("once", () => c.once = !c.once), "mini" + (c.once ? " on" : ""), "Disappears after it has been picked");
            return b;
        }

        void Branches(StoryAction a, VisualElement box)
        {
            for (int i = 0; i < a.choices.Count; i++)
            {
                int k = i;
                var link = BranchLink(a, a.choices[i].id, "Branch " + (i + 1), a.choices[i].actions, false);
                link.AddToClassList("grow");
                box.Add(Ui.Box("row", link, Ui.IconBtn("trash", () => Rebuild("delete branch", () => a.choices.RemoveAt(k)), null, "tiny")));
            }
            box.Add(Ui.Btn("Add branch", "plus", () => Rebuild("add branch", () => a.choices.Add(new Choice())), "wide"));
        }
    }

    /// <summary>Rows like "trust  >=  2".</summary>
    public static class ConditionEditor
    {
        static readonly Opt[] Kinds = { new Opt("Variable", "Variable"), new Opt("HasItem", "Has item"), new Opt("TriggerFired", "Trigger has run"), new Opt("ObjectVisible", "Is visible"), new Opt("ObjectiveDone", "Objective done"), new Opt("Chance", "Chance"), new Opt("Health", "Health"), new Opt("Defeated", "Is defeated"), new Opt("Holding", "Player holds"), new Opt("Driving", "Player drives") };
        static readonly string[] Ops = { "is", "is not", "more than", "at least", "less than", "at most" };

        public static void Fill(VisualElement box, List<Condition> list, Func<bool> any, Action<bool> setAny, EditorModel model, IEditorHost host, string triggerId)
        {
            void Rebuild(string key, Action a) => model.Edit(key, a, Change.Structure);
            if (list.Count > 1) box.Add(Ui.Tabs(new[] { "All of these", "Any of these" }, any() ? "Any of these" : "All of these", v => { setAny(v.StartsWith("Any")); model.Touch("any"); }, "small"));
            foreach (var c in list)
            {
                var row = Ui.Box("cond");
                var top = Ui.Box("row", Ui.Dropdown(c.kind.ToString(), Kinds, v => Rebuild("cond kind", () => { c.kind = (CondKind)Enum.Parse(typeof(CondKind), v); c.target = c.kind == CondKind.Health ? ActionCatalog.Player : ""; c.value = c.kind == CondKind.Chance || c.kind == CondKind.Health ? "50" : "yes"; c.op = c.kind == CondKind.Health ? CondOp.Less : CondOp.Equals; })),
                    Ui.IconBtn("close", () => Rebuild("delete cond", () => list.Remove(c)), null, "tiny"));
                row.Add(top);
                void Touch() => model.Touch("cond");
                VisualElement YesNo(string yes, string no) => Ui.Dropdown(Val.Str(Val.Bool(c.value)), new[] { new Opt("yes", yes), new Opt("no", no) }, v => { c.value = v; Touch(); });
                switch (c.kind)
                {
                    case CondKind.Variable:
                    {
                        var def = model.story.Variable(c.target);
                        var line = Ui.Box("row", ArgFields.VariablePicker(model, c.target, v => Rebuild("cond var", () => { c.target = v; var d = model.story.Variable(v); c.value = d == null || d.type == VarType.YesNo ? "yes" : d.type == VarType.Number ? "1" : ""; c.op = CondOp.Equals; })));
                        if (def == null || def.type == VarType.YesNo) line.Add(YesNo("is yes", "is no"));
                        else
                        {
                            var ops = new List<Opt>();
                            for (int i = 0; i < (def.type == VarType.Number ? 6 : 2); i++) ops.Add(new Opt(((CondOp)i).ToString(), Ops[i]));
                            line.Add(Ui.Dropdown(c.op.ToString(), ops, v => { c.op = (CondOp)Enum.Parse(typeof(CondOp), v); Touch(); }));
                            line.Add(Ui.Input(c.value, v => { c.value = v; Touch(); }));
                        }
                        row.Add(line);
                        break;
                    }
                    case CondKind.HasItem: row.Add(Ui.Box("row", ArgFields.ItemPicker(model, c.target, v => { c.target = v; Touch(); }), YesNo("has it", "doesn't have it"))); break;
                    case CondKind.TriggerFired: row.Add(Ui.Box("row", ArgFields.ObjectPicker(model, host, c.target, o => o.trigger != null, "a trigger", triggerId, v => { c.target = v; Touch(); }), YesNo("has run", "hasn't run"))); break;
                    case CondKind.ObjectVisible: row.Add(Ui.Box("row", ArgFields.ObjectPicker(model, host, c.target, o => o.trigger == null, "an object", triggerId, v => { c.target = v; Touch(); }), YesNo("is visible", "is hidden"))); break;
                    case CondKind.ObjectiveDone: row.Add(Ui.Box("row", Ui.Dropdown(c.target, Opt.List(ActionCatalog.Objectives(model.story)), v => { c.target = v; Touch(); }), YesNo("is done", "isn't done"))); break;
                    case CondKind.Health:
                    {
                        var ops = new List<Opt>();
                        for (int i = 0; i < 6; i++) ops.Add(new Opt(((CondOp)i).ToString(), Ops[i]));
                        row.Add(Ui.Box("row", ArgFields.PersonPicker(model, host, c.target, false, triggerId, v => { c.target = v; Touch(); })));
                        row.Add(Ui.Box("row", Ui.Dropdown(c.op.ToString(), ops, v => { c.op = (CondOp)Enum.Parse(typeof(CondOp), v); Touch(); }), Ui.Input(c.value, v => { c.value = v; Touch(); })));
                        break;
                    }
                    case CondKind.Defeated: row.Add(Ui.Box("row", ArgFields.PersonPicker(model, host, c.target, true, triggerId, v => { c.target = v; Touch(); }), YesNo("is defeated", "isn't defeated"))); break;
                    case CondKind.Holding: row.Add(Ui.Box("row", ArgFields.WeaponPicker(model, host, c.target, "Any weapon", v => { c.target = v; Touch(); }), YesNo("in hand", "not in hand"))); break;
                    case CondKind.Driving: row.Add(Ui.Box("row", Ui.Dropdown(c.target, ArgFields.Objects(model, o => o.drive != null, new List<Opt> { new Opt("", "Anything") }), v => { c.target = v; Touch(); }), YesNo("is driving", "isn't driving"))); break;
                    case CondKind.Chance: row.Add(Ui.SliderRow("Percent", Val.Num(c.value), 0, 100, v => { c.value = Val.Str(v); Touch(); })); break;
                }
                box.Add(row);
            }
            box.Add(Ui.Btn(list.Count == 0 ? "Add a condition" : "Add another", "plus", () => Rebuild("add cond", () => list.Add(new Condition { target = model.story.variables.Count == 1 ? model.story.variables[0].id : "" })), "wide"));
        }
    }

    /// <summary>Makes the right control for each kind of action setting.</summary>
    public static class ArgFields
    {
        /// <summary>Changes a setting, and forgets a chosen recording that belongs to another object.</summary>
        public static void Put(StoryAction a, ArgDef arg, string v)
        {
            if (arg.key == "what" && a.Str(arg.key) != v) foreach (var x in ActionCatalog.Get(a.type).args) if (x.kind == ArgKind.Recording) a.args[x.key] = "";
            a.args[arg.key] = v;
        }

        public static VisualElement Make(ArgDef arg, StoryAction a, EditorModel model, IEditorHost host, Action<string> set, string triggerId)
        {
            var v = a.Str(arg.key);
            VisualElement Wrap(VisualElement c) => Ui.Field(arg.label, c, arg.help);
            switch (arg.kind)
            {
                case ArgKind.LongText: return Ui.TextRow(arg.label, v, set, true, arg.help);
                case ArgKind.Text:
                    if (a.type == "set") return ValueField(arg, a, model, set);
                    return Ui.TextRow(arg.label, v, set, false, arg.help);
                case ArgKind.Number:
                    if (arg.key == "size" && a.type == "resize") return Ui.NumberRow(arg.label, Val.Num(v), x => set(Val.Str(x)), 0.1f, arg.min, arg.max, arg.help);
                    return Ui.SliderRow(arg.label, Val.Num(v), arg.min, arg.max, x => set(Val.Str(x)), Val.Num(arg.def), arg.help, arg.key == "count" || arg.key == "times" ? 1 : arg.max >= 20 && arg.max <= 120 ? 0.1f : 0);
                case ArgKind.Bool: return Ui.ToggleRow(arg.label, Val.Bool(v), x => set(Val.Str(x)), arg.help);
                case ArgKind.Option: return Ui.DropRow(arg.label, v, Opt.List(arg.options), set, arg.help);
                case ArgKind.Color: return Ui.ColorRow(arg.label, Hex.Parse(v, UnityEngine.Color.white), c => set(Hex.Of(c)), false, arg.help);
                case ArgKind.Vector: return Ui.Field(arg.label, Ui.Vector(Val.Vec(v), x => set(Val.Str(x)), arg.key == "by" && a.type == "rotate" ? 15 : 0.25f), arg.help);
                case ArgKind.Variable: return Wrap(VariablePicker(model, v, x => { set(x); model.Edit("var", () => { }, Change.Structure); }));
                case ArgKind.Item: return Wrap(ItemPicker(model, v, set));
                case ArgKind.Weapon: return Wrap(WeaponPicker(model, host, v, "Nothing (put it away)", set));
                case ArgKind.Scene:
                {
                    var l = new List<Opt>();
                    foreach (var s in model.story.scenes) l.Add(new Opt(s.id, s.name, null, "film"));
                    l.Add(new Opt("@new", "New scene...", null, "plus"));
                    return Wrap(Ui.Dropdown(v, l, x =>
                    {
                        if (x != "@new") { set(x); return; }
                        StoryDialogs.NewScene(model, (n, place) =>
                            model.Edit("new scene", () => { var s = StoryFactory.NewScene(n, place); Weapons.Resolve(model.story, s.objects); model.story.scenes.Add(s); a.args[arg.key] = s.id; }, Change.Structure));
                    }));
                }
                case ArgKind.Design:
                {
                    var l = new List<Opt>();
                    foreach (var c in model.story.characters) l.Add(new Opt(c.id, c.name, null, "person"));
                    return Wrap(Ui.Dropdown(v, l, set));
                }
                case ArgKind.Recording:
                {
                    var o = model.scene.Find(a.Str("what")); if (o?.paths == null) return Ui.Box();
                    var l = new List<Opt>();
                    foreach (var p in o.paths) l.Add(new Opt(p.id, p.name, null, "film"));
                    l.Add(new Opt("@new", "A new one", null, "plus"));
                    return Wrap(Ui.Dropdown(v == "" ? o.paths[0].id : v == "@new" || o.Path(v) != null ? v : "", l, set));
                }
                case ArgKind.Sound: return Wrap(SoundPicker(host, v, false, set));
                case ArgKind.Music: return Wrap(MusicPicker(host, v, SynthAudio.Music, set));
                case ArgKind.Objective:
                {
                    var known = ActionCatalog.Objectives(model.story);
                    if (v.Length > 0 && !known.Contains(v)) known.Add(v);
                    return Wrap(Ui.Dropdown(v, Opt.List(known), set, "Add an objective first"));
                }
                case ArgKind.Actor:
                {
                    var l = new List<Opt> { new Opt(ActionCatalog.Player, "Player", "Special", "flag"), new Opt(ActionCatalog.Activator, "Whoever set it off", "Special", "bolt") };
                    if (a.type == "dialogue") l.Add(new Opt(ActionCatalog.Narrator, "Narrator (no one)", "Special", "text"));
                    foreach (var o in model.scene.objects) if (o.actor != null) l.Add(new Opt(o.id, o.name, "In this scene", "person"));
                    return Wrap(Ui.Dropdown(v, l, set, "Choose...", () => host.BeginPick("a character", o => o.actor != null, o => Picked(model, triggerId, arg.label, () => a.args[arg.key] = o.id))));
                }
                default:
                {
                    Func<SceneObject, bool> ok = o => true; string what = "an object"; var l = new List<Opt>();
                    switch (arg.kind)
                    {
                        case ArgKind.Camera: ok = o => o.camera != null; what = "a camera"; break;
                        case ArgKind.Light: ok = o => o.light != null || model.Children(o.id).Exists(c => c.light != null); what = "a light"; break;
                        case ArgKind.Trigger: ok = o => o.trigger != null; what = "a trigger"; break;
                        case ArgKind.Place:
                            what = "a place"; ok = o => o.trigger == null || o.trigger.HasArea;
                            if (arg.label.Contains("optional") || arg.key == "look") l.Add(new Opt("", arg.key == "look" ? "Nothing" : "Where it is", "Special"));
                            l.Add(new Opt(ActionCatalog.Player, "Player", "Special", "flag")); l.Add(new Opt(ActionCatalog.Activator, "Whoever set it off", "Special", "bolt"));
                            break;
                        default: ok = o => o.trigger == null; break;
                    }
                    return Wrap(Ui.Dropdown(v, Objects(model, ok, l), set, "Choose...", () => host.BeginPick(what, ok, o => Picked(model, triggerId, arg.label, () => Put(a, arg, o.id)))));
                }
            }
        }

        static void Picked(EditorModel model, string triggerId, string label, Action apply) { model.Select(triggerId); model.Edit("pick " + label, apply, Change.Structure); }

        static readonly ObjKind[] Order = { ObjKind.Character, ObjKind.Group, ObjKind.Shape, ObjKind.Marker, ObjKind.Trigger, ObjKind.Camera, ObjKind.Light, ObjKind.Effect, ObjKind.Text, ObjKind.Sound };
        public static List<Opt> Objects(EditorModel model, Func<SceneObject, bool> ok, List<Opt> first)
        {
            var l = first ?? new List<Opt>();
            foreach (var inside in new[] { false, true })
                foreach (var k in Order)
                    foreach (var o in model.scene.objects)
                    {
                        if (o.kind != k || !ok(o) || inside != !string.IsNullOrEmpty(o.parent)) continue;
                        l.Add(new Opt(o.id, inside ? o.name + "  (" + model.scene.Find(o.parent)?.name + ")" : o.name, inside ? "Parts of groups" : k == ObjKind.Character ? "People" : k + "s", EditorScreen.IconOf(o)));
                    }
            return l;
        }

        public static VisualElement ObjectPicker(EditorModel model, IEditorHost host, string v, Func<SceneObject, bool> ok, string what, string triggerId, Action<string> set) =>
            Ui.Dropdown(v, Objects(model, ok, null), set, "Choose...", () => host.BeginPick(what, ok, o => { model.Select(triggerId); set(o.id); model.Edit("pick", () => { }, Change.Structure); }));

        static VisualElement ValueField(ArgDef arg, StoryAction a, EditorModel model, Action<string> set)
        {
            var d = model.story.Variable(a.Str("var"));
            if (a.Str("op") == "toggle") return Ui.Box();
            if (d != null && d.type == VarType.YesNo) return Ui.ToggleRow("Value", Val.Bool(a.Str(arg.key)), x => set(Val.Str(x)));
            return Ui.TextRow("Value", a.Str(arg.key), set, false, "You can use {other variable} here.");
        }

        public static VisualElement VariablePicker(EditorModel model, string v, Action<string> set)
        {
            var l = new List<Opt>();
            foreach (var x in model.story.variables) l.Add(new Opt(x.id, x.name, null, "gear"));
            l.Add(new Opt("@new", "New variable...", null, "plus"));
            VisualElement box = null;
            box = Ui.Dropdown(v, l, x => { if (x != "@new") set(x); else StoryDialogs.NewVariable(model, set); });
            return box;
        }

        public static VisualElement ItemPicker(EditorModel model, string v, Action<string> set)
        {
            var l = new List<Opt>();
            foreach (var x in model.story.items) l.Add(new Opt(x.id, x.name, null, "bag"));
            l.Add(new Opt("@new", "New item...", null, "plus"));
            return Ui.Dropdown(v, l, x =>
            {
                if (x != "@new") { set(x); return; }
                Popups.Ask("New item", "What is it called?", "", "Create", n => { var i = new ItemDef { name = n }; model.story.items.Add(i); set(i.id); model.Edit("new item", () => { }, Change.Structure); });
            });
        }

        /// <summary>The story's weapons, and ready-made ones that are added when chosen.</summary>
        public static VisualElement WeaponPicker(EditorModel model, IEditorHost host, string v, string none, Action<string> set)
        {
            var l = new List<Opt> { new Opt("", none) };
            foreach (var x in model.story.items) if (x.weapon != null) l.Add(new Opt(x.id, x.name, "In this story", "sword"));
            l.Add(new Opt("@edit", "Change weapons...", "In this story", "edit"));
            foreach (var k in Weapons.All) if (!model.story.items.Exists(x => x.weapon != null && x.weapon.look == k.name)) l.Add(new Opt(Weapons.NewItem + k.name, k.name, "Ready-made", "plus"));
            return Ui.Dropdown(v, l, x =>
            {
                if (x == "@edit") { WeaponDialog.Open(model, host, string.IsNullOrEmpty(v) ? null : v); model.Edit("weapon", () => { }, Change.Structure); return; }
                if (!x.StartsWith(Weapons.NewItem)) { set(x); return; }
                set(Weapons.ItemFor(model.story, x.Substring(Weapons.NewItem.Length)).id); model.Edit("new weapon", () => { }, Change.Structure);
            }, none);
        }

        /// <summary>The player or someone in the scene.</summary>
        public static VisualElement PersonPicker(EditorModel model, IEditorHost host, string v, bool enemies, string triggerId, Action<string> set)
        {
            var l = new List<Opt> { new Opt(ActionCatalog.Player, "Player", "Special", "flag") };
            if (enemies) l.Add(new Opt(Fighting.Enemies, "Every enemy here", "Special", "people"));
            foreach (var o in model.scene.objects) if (o.actor != null) l.Add(new Opt(o.id, o.name, "In this scene", "person"));
            return Ui.Dropdown(v, l, set, "Choose...", () => host.BeginPick("a character", o => o.actor != null, o => { model.Select(triggerId); set(o.id); model.Edit("pick", () => { }, Change.Structure); }));
        }

        static void AddFiles(List<Opt> l, IEditorHost host)
        {
            foreach (var f in host.CustomSounds()) l.Add(new Opt("file:" + f, f, "Your files", "folder"));
            l.Add(new Opt("@add", "Add your own files...", "Your files", "plus"));
        }

        public static VisualElement SoundPicker(IEditorHost host, string v, bool ambience, Action<string> set)
        {
            var l = new List<Opt>();
            if (ambience) foreach (var s in SynthAudio.Ambience) l.Add(new Opt(s, s, "Background", "wave"));
            foreach (var s in SynthAudio.Sounds) l.Add(new Opt(s, s, "Sounds", "sound"));
            AddFiles(l, host);
            return WithPreview(host, v, l, set, "Choose...");
        }

        public static VisualElement MusicPicker(IEditorHost host, string v, string[] built, Action<string> set)
        {
            var l = new List<Opt> { new Opt("", "None", "Built in") };
            foreach (var s in built) l.Add(new Opt(s, s, "Built in", "wave"));
            AddFiles(l, host);
            return WithPreview(host, v, l, set, "None");
        }

        static VisualElement WithPreview(IEditorHost host, string v, List<Opt> l, Action<string> set, string none)
        {
            string now = v;
            var d = Ui.Dropdown(v, l, x => { if (x == "@add") { host.OpenSoundFolder(); return; } now = x; set(x); }, none);
            return Ui.Box("drop-row", d, Ui.IconBtn("play", () => host.PreviewSound(now), "Listen", "small"));
        }
    }
}
