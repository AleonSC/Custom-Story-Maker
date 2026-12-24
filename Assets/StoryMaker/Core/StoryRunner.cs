using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;

namespace StoryMaker
{
    /// <summary>What the runner needs from whatever is showing the story on screen.</summary>
    public interface IStoryHost
    {
        /// <summary>Shows a line of dialogue. Set <see cref="DialogueRequest.picked"/> before finishing if there are choices.</summary>
        IEnumerator Dialogue(DialogueRequest request);
        /// <summary>Performs a non-logic action (movement, camera, effects...).</summary>
        IEnumerator Perform(StoryAction action, FlowContext context);
        void ChangeScene(string sceneId, string fade);
        void ShowEnding(string name, string text, string mood);
        /// <summary>The player only watches from here until <see cref="CutsceneEnds"/>. Not called again for a cutscene inside a cutscene.</summary>
        void CutsceneStarts(StoryAction cutscene);
        /// <summary>Not called when the story moves on to another scene halfway, so the last picture stays up while it fades.</summary>
        void CutsceneEnds(StoryAction cutscene);
        bool IsVisible(string objectId);
        void Notify(string message);
        void ObjectivesChanged();
        void ItemsChanged();
        void Problem(string message, Exception error);
    }

    public sealed class DialogueRequest
    {
        public string speakerId, speakerName, text, expression, anim, focus;
        public float timer;
        public List<string> choices = new List<string>();
        public int picked;
        public FlowContext context;
    }

    public sealed class Objective { public string text; public bool done; }

    /// <summary>Who set a trigger off, passed down to every action it runs.</summary>
    public sealed class FlowContext
    {
        public string activator = ActionCatalog.Player;
        public string triggerId = "";
        public Flow flow;
    }

    /// <summary>
    /// One running sequence. A small coroutine scheduler so the story logic works (and can be tested) without Unity:
    /// yield null = wait a frame, yield float = wait seconds, yield IEnumerator = run it first.
    /// </summary>
    public sealed class Flow
    {
        readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        public readonly List<Flow> children = new List<Flow>();
        float wait;
        public bool Done { get; private set; }
        public bool stopRequested;

        public Flow(IEnumerator root) { stack.Push(root); }

        public void Cancel()
        {
            if (Done) return;
            Done = true;
            while (stack.Count > 0) (stack.Pop() as IDisposable)?.Dispose();
            foreach (var c in children) c.Cancel();
        }

        public void Step(float dt)
        {
            if (Done) return;
            if (wait > 0f) { wait -= dt; if (wait > 0f) return; }
            int guard = 0;
            while (stack.Count > 0 && !Done)
            {
                var top = stack.Peek();
                if (!top.MoveNext()) { if (stack.Count > 0 && stack.Peek() == top) stack.Pop(); continue; }
                if (Done) return;
                var y = top.Current;
                if (y is IEnumerator inner) { stack.Push(inner); continue; }
                if (y is float f) { if (f <= 0f) { if (++guard > 5000) return; continue; } wait = f; return; }
                return;
            }
            Done = true;
        }
    }

    /// <summary>Runs a story: triggers, variables, items, objectives, choices and flow control.</summary>
    public sealed class StoryRunner
    {
        public readonly Story story;
        public readonly IStoryHost host;
        public StoryScene scene { get; private set; }
        public readonly Dictionary<string, string> vars = new Dictionary<string, string>();
        public readonly Dictionary<string, int> items = new Dictionary<string, int>();
        public readonly List<Objective> objectives = new List<Objective>();
        public bool Ended { get; private set; }
        public bool DialogueOpen { get; private set; }
        public bool controlsLocked;
        public bool InCutscene => cutscenes > 0;
        public bool PlayerFrozen => controlsLocked || InCutscene || DialogueOpen || Ended;

        sealed class TriggerState
        {
            public SceneObject obj;
            public TriggerDef def;
            public bool enabled, spent, armed = true;
            public int runs;
            public float timer, cooldown;
            public Flow flow;
        }

        readonly Dictionary<string, TriggerState> triggers = new Dictionary<string, TriggerState>();
        readonly HashSet<string> everRun = new HashSet<string>();
        readonly HashSet<string> spentAcrossScenes = new HashSet<string>();
        readonly Dictionary<string, bool> switched = new Dictionary<string, bool>();
        readonly HashSet<string> usedChoices = new HashSet<string>();
        readonly List<Flow> flows = new List<Flow>();
        readonly Random rng;
        string pendingScene, pendingFade;
        bool sceneStarted, leaving;
        int depth, cutscenes;

        public StoryRunner(Story story, IStoryHost host, int seed = 0)
        {
            this.story = story;
            this.host = host;
            rng = seed == 0 ? new Random() : new Random(seed);
            foreach (var v in story.variables) vars[v.id] = v.value ?? "";
        }

        // ---- Scenes ----

        /// <summary>Called by the host once a scene's objects exist.</summary>
        public void EnterScene(StoryScene s)
        {
            CancelAll();
            scene = s;
            triggers.Clear();
            sceneStarted = false;
            foreach (var o in s.objects) if (o.trigger != null) AddTrigger(o);
        }

        /// <summary>Also used for triggers inside runtime copies.</summary>
        public void AddTrigger(SceneObject o)
        {
            var on = switched.TryGetValue(o.id, out var b) ? b : o.trigger.enabled;
            triggers[o.id] = new TriggerState { obj = o, def = o.trigger, enabled = on, spent = spentAcrossScenes.Contains(o.id) };
        }

        void CancelAll()
        {
            foreach (var f in flows.ToArray()) f.Cancel();
            flows.Clear();
            DialogueOpen = false;
        }

        public void Stop() { CancelAll(); Ended = true; }

        // ---- Ticking ----

        public void Tick(float dt)
        {
            if (Ended || scene == null) return;
            if (pendingScene != null)
            {
                var id = pendingScene; pendingScene = null;
                leaving = true;
                try { CancelAll(); } finally { leaving = false; }
                host.ChangeScene(id, pendingFade);
                return;
            }
            if (!sceneStarted)
            {
                sceneStarted = true;
                foreach (var t in new List<TriggerState>(triggers.Values)) if (t.def.when == TriggerWhen.SceneStarts) Fire(t, ActionCatalog.Player);
            }
            foreach (var t in new List<TriggerState>(triggers.Values))
            {
                if (t.cooldown > 0f) t.cooldown -= dt;
                if (!t.enabled || t.spent) continue;
                if (t.def.when == TriggerWhen.Timer)
                {
                    t.timer += dt;
                    if (t.timer >= t.def.timer) { t.timer = 0f; Fire(t, ActionCatalog.Player); }
                }
                else if (t.def.when == TriggerWhen.ConditionsMet)
                {
                    bool ok = Check(t.def.conditions, t.def.any);
                    if (ok && t.armed) { if (Fire(t, ActionCatalog.Player)) t.armed = false; }
                    else if (!ok) t.armed = true;
                }
            }
            // Flows started during this tick wait for the next one, so triggers that call each other can't hang the game.
            int count = flows.Count;
            for (int i = 0; i < count && i < flows.Count && !Ended; i++) StepSafely(flows[i], dt);
            flows.RemoveAll(f => f.Done);
        }

        void StepSafely(Flow f, float dt)
        {
            try { f.Step(dt); }
            catch (Exception e)
            {
                f.Cancel();
                DialogueOpen = false;
                host.Problem("An action failed, so its sequence was stopped: " + e.Message, e);
            }
        }

        // ---- Trigger entry points ----

        public bool AreaEntered(string triggerId, string actor) => AreaEvent(triggerId, actor, TriggerWhen.PlayerEnters);
        public bool AreaLeft(string triggerId, string actor) => AreaEvent(triggerId, actor, TriggerWhen.PlayerLeaves);

        bool AreaEvent(string triggerId, string actor, TriggerWhen when)
        {
            if (!triggers.TryGetValue(triggerId, out var t) || t.def.when != when || !Accepts(t.def, actor)) return false;
            return Fire(t, actor);
        }

        static bool Accepts(TriggerDef d, string actor)
        {
            switch (d.activator)
            {
                case TriggerActivator.Player: return actor == ActionCatalog.Player;
                case TriggerActivator.AnyCharacter: return actor != ActionCatalog.Player;
                default: return actor == d.activatorId;
            }
        }

        public bool CanInteract(string triggerId) =>
            !PlayerFrozen && triggers.TryGetValue(triggerId, out var t) && t.def.when == TriggerWhen.Interact && Ready(t) && Check(t.def.conditions, t.def.any);

        public bool Interact(string triggerId) => CanInteract(triggerId) && Fire(triggers[triggerId], ActionCatalog.Player);

        /// <summary>Runs a trigger straight away, ignoring its conditions. Used by "test this trigger".</summary>
        public void ForceRun(string triggerId)
        {
            if (triggers.TryGetValue(triggerId, out var t)) Launch(t, ActionCatalog.Player);
        }

        public bool HasRun(string triggerId) => everRun.Contains(triggerId);

        bool Ready(TriggerState t) => t.enabled && !t.spent && t.cooldown <= 0f && (t.flow == null || t.flow.Done);

        bool Fire(TriggerState t, string actor)
        {
            if (Ended || !Ready(t) || !Check(t.def.conditions, t.def.any)) return false;
            Launch(t, actor);
            return true;
        }

        Flow Launch(TriggerState t, string actor)
        {
            t.runs++;
            t.cooldown = Math.Max(0f, t.def.cooldown);
            everRun.Add(t.obj.id);
            if (t.def.once) { t.spent = true; spentAcrossScenes.Add(t.obj.id); }
            t.flow = Begin(t.def.actions, new FlowContext { activator = actor, triggerId = t.obj.id });
            return t.flow;
        }

        public Flow Begin(List<StoryAction> actions, FlowContext ctx)
        {
            var c = new FlowContext { activator = ctx.activator, triggerId = ctx.triggerId };
            var f = new Flow(Run(actions, c));
            c.flow = f;
            flows.Add(f);
            return f;
        }

        // ---- Running actions ----

        IEnumerator Run(List<StoryAction> actions, FlowContext ctx)
        {
            if (actions == null) yield break;
            foreach (var a in actions.ToArray())
            {
                if (a.off) continue;
                yield return RunOne(a, ctx);
                if (ctx.flow != null && ctx.flow.stopRequested) yield break;
            }
        }

        IEnumerator RunOne(StoryAction a, FlowContext ctx)
        {
            switch (a.type)
            {
                case "note": break;
                case "wait": yield return a.Num("seconds"); break;
                case "stop": if (ctx.flow != null) ctx.flow.stopRequested = true; break;
                case "set": SetVariable(a.Str("var"), a.Str("op"), a.Str("value")); break;
                case "dialogue": yield return RunDialogue(a, ctx); break;
                case "if": yield return Run(Check(a.conditions, a.any) ? a.then : a.other, ctx); break;
                case "random":
                {
                    var open = Available(a.choices);
                    if (open.Count > 0) yield return RunChoice(open[rng.Next(open.Count)], ctx);
                    break;
                }
                case "repeat":
                {
                    int n = (int)a.Num("times");
                    for (int i = 0; i < n && !ctx.flow.stopRequested; i++) { yield return Run(a.then, ctx); yield return null; }
                    break;
                }
                case "together":
                {
                    var started = new List<Flow>();
                    if (a.then != null) foreach (var x in a.then) started.Add(Child(Begin(new List<StoryAction> { x }, ctx), ctx, a.Bool("wait")));
                    if (a.Bool("wait")) while (started.Exists(f => !f.Done)) yield return null;
                    break;
                }
                case "cutscene": yield return RunCutscene(a, ctx); break;
                case "run":
                {
                    if (!triggers.TryGetValue(a.Str("trigger"), out var t)) break;
                    if (depth > 64) { host.Notify("Triggers are calling each other in a loop."); break; }
                    depth++;
                    try
                    {
                        // A called trigger obeys its own on/off, once-only and conditions, but not its cooldown.
                        if (!t.enabled || t.spent || !Check(t.def.conditions, t.def.any)) break;
                        var f = Launch(t, ctx.activator);
                        if (a.Bool("wait") && f != ctx.flow) while (!f.Done) yield return null;
                    }
                    finally { depth--; }
                    break;
                }
                case "switch": Switch(a.Str("trigger"), a.Str("state")); break;
                case "give": ChangeItem(a.Str("item"), Math.Max(1, (int)a.Num("count"))); break;
                case "take": ChangeItem(a.Str("item"), -Math.Max(1, (int)a.Num("count"))); break;
                case "objective": AddObjective(Fill(a.Str("text"))); break;
                case "objective_done": CompleteObjective(Fill(a.Str("text"))); break;
                case "controls": controlsLocked = a.Str("state") == "Locked"; break;
                case "scene":
                    if (story.Scene(a.Str("scene")) == null) { host.Notify("\"Go to scene\" has no scene set."); break; }
                    pendingScene = a.Str("scene");
                    pendingFade = a.Str("fade");
                    while (true) yield return null;      // the scene change cancels this flow
                case "end":
                    Ended = true;
                    host.ShowEnding(Fill(a.Str("name")), Fill(a.Str("text")), a.Str("mood"));
                    CancelLater();
                    break;
                default: yield return host.Perform(a, ctx); break;
            }
        }

        static Flow Child(Flow f, FlowContext ctx, bool attach)
        {
            if (attach) ctx.flow?.children.Add(f);
            return f;
        }

        void CancelLater()
        {
            foreach (var f in flows) f.stopRequested = true;
            DialogueOpen = false;
        }

        IEnumerator RunCutscene(StoryAction a, FlowContext ctx)
        {
            if (cutscenes++ == 0) host.CutsceneStarts(a);
            // Also gets here when the sequence is cut off, so a failed step can't leave the player stuck.
            try { yield return Run(a.then, ctx); }
            finally { if (--cutscenes == 0 && !leaving) host.CutsceneEnds(a); }
        }

        IEnumerator RunDialogue(StoryAction a, FlowContext ctx)
        {
            while (DialogueOpen) yield return null;      // only one conversation on screen at a time
            var who = a.Str("who");
            if (who == ActionCatalog.Activator) who = ctx.activator;
            var open = Available(a.choices);
            var pages = Pages(Fill(a.Str("text")));
            DialogueOpen = true;
            try
            {
                Choice picked = null;
                for (int i = 0; i < pages.Count; i++)
                {
                    bool last = i == pages.Count - 1;
                    var r = new DialogueRequest
                    {
                        speakerId = who, speakerName = Fill(a.Str("name")), text = pages[i], focus = a.Str("focus"), context = ctx,
                        expression = a.Str("expression"), anim = a.Str("anim"), timer = last ? a.Num("timer") : 0f
                    };
                    if (last) foreach (var c in open) r.choices.Add(Fill(c.text));
                    yield return host.Dialogue(r);
                    if (last && open.Count > 0) picked = open[Math.Min(Math.Max(r.picked, 0), open.Count - 1)];
                }
                DialogueOpen = false;
                if (picked != null) yield return RunChoice(picked, ctx);
            }
            finally { DialogueOpen = false; }
        }

        IEnumerator RunChoice(Choice c, FlowContext ctx)
        {
            usedChoices.Add(c.id);
            yield return Run(c.actions, ctx);
            if (string.IsNullOrEmpty(c.runTrigger) || ctx.flow.stopRequested) yield break;
            yield return RunOne(new StoryAction { type = "run" }.Set("trigger", c.runTrigger).Set("wait", "yes"), ctx);
        }

        List<Choice> Available(List<Choice> choices)
        {
            var r = new List<Choice>();
            if (choices == null) return r;
            foreach (var c in choices)
                if (!(c.once && usedChoices.Contains(c.id)) && Check(c.conditions, c.any)) r.Add(c);
            return r;
        }

        static List<string> Pages(string text)
        {
            var pages = new List<string>();
            foreach (var p in (text ?? "").Replace("\r", "").Split(new[] { "\n\n" }, StringSplitOptions.None))
                if (p.Trim().Length > 0) pages.Add(p.Trim());
            if (pages.Count == 0) pages.Add("...");
            return pages;
        }

        void Switch(string id, string state)
        {
            if (state == "Reset") { spentAcrossScenes.Remove(id); switched[id] = true; }
            else switched[id] = state == "On";
            if (!triggers.TryGetValue(id, out var t)) return;
            if (state == "Reset") { t.spent = false; t.cooldown = 0f; t.timer = 0f; t.armed = true; }
            t.enabled = state != "Off";
        }

        // ---- State ----

        public string Var(string id) => vars.TryGetValue(id, out var v) ? v : "";

        public void SetVariable(string id, string op, string value)
        {
            var def = story.Variable(id);
            if (def == null) { host.Notify("\"Set variable\" has no variable set."); return; }
            value = Fill(value);
            var cur = Var(id);
            switch (op)
            {
                case "+": vars[id] = def.type == VarType.Text ? cur + value : Val.Str(Val.Num(cur) + Val.Num(value)); break;
                case "-": vars[id] = Val.Str(Val.Num(cur) - Val.Num(value)); break;
                case "x": vars[id] = Val.Str(Val.Num(cur) * Val.Num(value)); break;
                case "toggle": vars[id] = Val.Str(!Val.Bool(cur)); break;
                case "random 1 to": vars[id] = Val.Str(rng.Next(1, Math.Max(1, (int)Val.Num(value)) + 1)); break;
                default: vars[id] = def.type == VarType.YesNo ? Val.Str(Val.Bool(value)) : value; break;
            }
        }

        public int Count(string itemId) => items.TryGetValue(itemId, out var n) ? n : 0;

        public void ChangeItem(string itemId, int delta)
        {
            var def = story.Item(itemId);
            if (def == null) { host.Notify("An item action has no item set."); return; }
            int now = Math.Max(0, Count(itemId) + delta);
            if (now == 0) items.Remove(itemId); else items[itemId] = now;
            host.Notify((delta > 0 ? "Got " : "Lost ") + def.name + (Math.Abs(delta) > 1 ? " x" + Math.Abs(delta) : ""));
            host.ItemsChanged();
        }

        void AddObjective(string text)
        {
            if (objectives.Exists(o => o.text == text)) return;
            objectives.Add(new Objective { text = text });
            host.ObjectivesChanged();
        }

        void CompleteObjective(string text)
        {
            var o = objectives.Find(x => x.text == text);
            if (o == null) objectives.Add(o = new Objective { text = text });
            if (o.done) return;
            o.done = true;
            host.ObjectivesChanged();
        }

        public bool Check(List<Condition> list, bool any)
        {
            if (list == null || list.Count == 0) return true;
            foreach (var c in list)
            {
                bool ok = Check(c);
                if (any && ok) return true;
                if (!any && !ok) return false;
            }
            return !any;
        }

        bool Check(Condition c)
        {
            bool want = Val.Bool(c.value);
            switch (c.kind)
            {
                case CondKind.HasItem: return (Count(c.target) > 0) == want;
                case CondKind.TriggerFired: return everRun.Contains(c.target) == want;
                case CondKind.ObjectVisible: return host.IsVisible(c.target) == want;
                case CondKind.ObjectiveDone: return objectives.Exists(o => o.done && o.text == c.target) == want;
                case CondKind.Chance: return rng.NextDouble() * 100.0 < Val.Num(c.value);
            }
            var def = story.Variable(c.target);
            if (def == null) return false;
            var cur = Var(c.target);
            var val = Fill(c.value);
            if (def.type == VarType.YesNo) return (Val.Bool(cur) == Val.Bool(val)) == (c.op != CondOp.NotEquals);
            if (def.type == VarType.Number || (Val.IsNum(cur) && Val.IsNum(val)))
            {
                float x = Val.Num(cur), y = Val.Num(val);
                switch (c.op)
                {
                    case CondOp.Equals: return Math.Abs(x - y) < 0.0001f;
                    case CondOp.NotEquals: return Math.Abs(x - y) >= 0.0001f;
                    case CondOp.Greater: return x > y;
                    case CondOp.GreaterOrEqual: return x >= y;
                    case CondOp.Less: return x < y;
                    default: return x <= y;
                }
            }
            bool same = string.Equals(cur.Trim(), val.Trim(), StringComparison.OrdinalIgnoreCase);
            return c.op == CondOp.NotEquals ? !same : same;
        }

        /// <summary>Replaces {variable name} and {player} in text.</summary>
        public string Fill(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text ?? "";
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                int end = text[i] == '{' ? text.IndexOf('}', i) : -1;
                if (end < 0) { sb.Append(text[i]); continue; }
                var key = text.Substring(i + 1, end - i - 1).Trim();
                var v = story.variables.Find(x => string.Equals(x.name, key, StringComparison.OrdinalIgnoreCase));
                if (v != null) sb.Append(Var(v.id));
                else if (key.Equals("player", StringComparison.OrdinalIgnoreCase)) sb.Append(story.Character(story.player.design)?.name ?? "Player");
                else sb.Append(text, i, end - i + 1);
                i = end;
            }
            return sb.ToString();
        }
    }
}
