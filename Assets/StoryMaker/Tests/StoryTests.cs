using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    /// <summary>Plays stories without any graphics.</summary>
    sealed class FakeHost : IStoryHost
    {
        public readonly List<string> log = new List<string>();
        public readonly StoryRunner runner;
        public Func<List<string>, int> pick = _ => 0;
        public string ending;
        readonly Story story;

        public FakeHost(Story s) { story = s; runner = new StoryRunner(s, this, 1); }

        public IEnumerator Dialogue(DialogueRequest r)
        {
            log.Add(r.text);
            yield return 0.2f;
            if (r.choices.Count > 0) { r.picked = pick(r.choices); log.Add("> " + r.choices[r.picked]); }
        }
        public IEnumerator Perform(StoryAction a, FlowContext c) { log.Add("*" + a.type); yield return 0.1f; }
        public void ChangeScene(string id, string fade) => runner.EnterScene(story.Scene(id));
        public void ShowEnding(string name, string text, string mood) => ending = name;
        public bool IsVisible(string id) => true;
        public void Notify(string message) { }
        public void ObjectivesChanged() { }
        public void ItemsChanged() { }
        public void Problem(string message, Exception e) => throw new Exception(message, e);
        public void HealthChanged(string who, float change, string by) => log.Add("health " + who + " " + change);
        public void Defeated(string who, string by, List<Flow> next) => log.Add("defeated " + who);
        public void WeaponChanged(string who) => log.Add("weapon " + who);

        public void Run(float seconds) { for (float t = 0; t < seconds && !runner.Ended; t += 0.02f) runner.Tick(0.02f); }
        public string Trigger(string name) => runner.scene.objects.First(o => o.trigger != null && o.name == name).id;
        public bool Use(string name, float seconds = 10) { bool ok = runner.Interact(Trigger(name)); Run(seconds); return ok; }
    }

    public sealed class StoryTests
    {
        static readonly Vector3 One = Vector3.one;

        [TestCase("find him", "lighting", "The Light Returns")]
        [TestCase("find him", "lantern", "Home by Lantern")]
        [TestCase("in it", "lighting", "It Saw You")]
        [TestCase("leave", "", "Not My Problem")]
        public void SampleReachesEveryEnding(string first, string second, string ending)
        {
            var s = StoryJson.LoadStory(StoryJson.ToJson(StoryFactory.Sample()));
            var h = new FakeHost(s);
            h.pick = choices => Mathf.Max(0, choices.FindIndex(c => c.Contains(first) || second != "" && c.Contains(second)));
            h.runner.EnterScene(s.StartScene);
            h.Run(3);
            h.Use("Lighthouse door", 3);
            Assert.AreEqual(s.StartScene, h.runner.scene, "The door should be locked without the key");
            h.Use("Talk to Mara", 30);
            if (!h.runner.Ended)
            {
                h.Use("Search the crate");
                Assert.IsFalse(h.Use("Search the crate"), "The crate only works once");
                h.Use("Lighthouse door");
                h.runner.AreaEntered(h.Trigger("Something moves"), ActionCatalog.Player);
                h.Run(40);
            }
            Assert.AreEqual(ending, h.ending);
        }

        static (FakeHost host, string variable) Start(params StoryAction[] actions)
        {
            var s = StoryFactory.Blank();
            s.variables.Add(new VariableDef { id = "n", name = "Number", type = VarType.Number, value = "0" });
            s.StartScene.objects.Add(Make.Trigger("Go", TriggerWhen.SceneStarts, default, One, actions));
            var h = new FakeHost(s);
            h.runner.EnterScene(s.StartScene);
            return (h, "n");
        }
        static StoryAction Set(string op, string value) => Make.Do("set", "var", "n", "op", op, "value", value);

        [Test]
        public void VariablesAndBranches()
        {
            var (h, n) = Start(Set("=", "10"), Set("x", "3"), Set("-", "5"),
                Make.If(Make.Is("n", "20", CondOp.Greater), new[] { Set("+", "100") }, new[] { Set("=", "0") }));
            h.Run(1);
            Assert.AreEqual("125", h.runner.Var(n));
        }

        [Test]
        public void ChoicesRunTheirOwnActions()
        {
            var (h, n) = Start(Make.Say(ActionCatalog.Narrator, "Pick", Make.Choice("A", Set("=", "1")), Make.Choice("B", Set("=", "2"))), Set("+", "10"));
            h.pick = _ => 1;
            h.Run(2);
            Assert.AreEqual("12", h.runner.Var(n));
        }

        [Test]
        public void RepeatAndStop()
        {
            var repeat = Make.Do("repeat", "times", "4");
            repeat.then.Add(Set("+", "1"));
            var (h, n) = Start(repeat, Make.Do("stop"), Set("=", "99"));
            h.Run(1);
            Assert.AreEqual("4", h.runner.Var(n));
        }

        [Test]
        public void TriggersThatCallEachOtherDoNotHang([Values("yes", "no")] string wait)
        {
            var s = StoryFactory.Blank();
            var a = Make.Trigger("A", TriggerWhen.SceneStarts, default, One); var b = Make.Trigger("B", TriggerWhen.OnlyWhenCalled, default, One);
            a.trigger.once = b.trigger.once = false;
            a.trigger.actions.Add(Make.Do("run", "trigger", b.id, "wait", wait)); b.trigger.actions.Add(Make.Do("run", "trigger", a.id, "wait", wait));
            s.StartScene.objects.Add(a); s.StartScene.objects.Add(b);
            var h = new FakeHost(s);
            h.runner.EnterScene(s.StartScene);
            Assert.DoesNotThrow(() => h.Run(1));
        }

        [Test]
        public void EveryActionHasDefaultsAndASummary()
        {
            var s = StoryFactory.Blank();
            foreach (var d in ActionCatalog.All) Assert.IsNotEmpty(ActionCatalog.Summary(ActionCatalog.Create(d.type), s, s.StartScene), d.type);
        }

        [Test]
        public void SavingKeepsEverything()
        {
            var json = StoryJson.ToJson(StoryFactory.Sample());
            Assert.AreEqual(json, StoryJson.ToJson(StoryJson.LoadStory(json)));
            var shared = StoryJson.FromShareCode(StoryJson.ToShareCode(StoryJson.LoadStory(json)));
            Assert.AreEqual(json, StoryJson.ToJson(shared));
            Assert.Catch(() => StoryJson.FromShareCode("not a story"));
        }

        [Test]
        public void NewStoriesHaveNoErrors()
        {
            foreach (var s in new[] { StoryFactory.Blank(), StoryFactory.Sample() })
                Assert.IsEmpty(StoryValidator.Check(s).Where(i => i.level == IssueLevel.Error).Select(i => i.message));
        }
    }
}
