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
        public IEnumerator Perform(StoryAction a, FlowContext c) { log.Add("*" + a.type); if (a.type == "drive") car = a.Str("do") == "Get in" ? a.Str("what") : null; yield return 0.1f; }
        public void ChangeScene(string id, string fade) => runner.EnterScene(story.Scene(id));
        public void ShowEnding(string name, string text, string mood) => ending = name;
        public bool IsVisible(string id) => true;
        public string car;                              // what the player is driving
        public bool IsDriving(string id) => car != null && (string.IsNullOrEmpty(id) || id == car);
        public void CutsceneStarts(StoryAction a) => log.Add("cutscene");
        public void CutsceneEnds(StoryAction a) => log.Add("cutscene over");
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

        [TestCase("Morning")]
        [TestCase("The Long Road")]
        [TestCase("Lullaby")]
        [TestCase("Hide and Seek")]
        public void HorrorStoryReachesEveryEnding(string ending)
        {
            var s = StoryJson.LoadStory(StoryJson.ToJson(StoryFactory.Horror())); var h = new FakeHost(s); bool Awake() => h.runner.Var(s.variables.Find(v => v.name == "She is awake").id) == "yes";
            h.pick = choices => Mathf.Max(0, choices.FindIndex(c => c == "Ten to three" || c == "Hide" || c == (ending == "Morning" ? "Wait here" : "Go to the house")));
            h.runner.EnterScene(s.StartScene); h.Run(12);
            Assert.IsFalse(h.Use("Try the front door", 1), "Still outside");
            h.Use("The car", 15);
            if (ending != "Morning")
            {
                h.runner.AreaEntered(h.Trigger("The door shuts"), ActionCatalog.Player); h.Run(15);
                Assert.IsFalse(h.Use("The car", 1), "Too late for the car");
                h.Use("Answer the phone"); h.Use("Try the front door", 3); h.Use("The doll in the bath"); h.Use("The crib", 3); h.Use("The wardrobe", 3);
                h.runner.Hurt(ActionCatalog.Player, 5, ""); h.Run(5); Assert.IsFalse(h.log.Contains("defeated " + ActionCatalog.Player), "Asleep");
                Assert.IsFalse(h.runner.Ended || Awake());
                h.Use("The safe", 10); Assert.IsTrue(Awake() && !h.runner.Ended); Assert.IsFalse(h.Use("The safe", 1), "Only opens once");
                h.Use(ending == "Lullaby" ? "The crib" : ending == "Hide and Seek" ? "The wardrobe" : "Try the front door", 20);
            }
            Assert.AreEqual(ending, h.ending);
        }

        [Test]
        public void BeingCaughtInTheHorrorStoryIsTheEndOfYou()
        {
            var s = StoryFactory.Horror(); var h = new FakeHost(s); h.pick = choices => Mathf.Max(0, choices.IndexOf("Ten to three")); h.runner.EnterScene(s.StartScene);
            h.runner.AreaEntered(h.Trigger("The door shuts"), ActionCatalog.Player); h.Run(10); h.Use("The safe", 10);
            h.runner.Hurt(ActionCatalog.Player, 5, ""); h.Run(5); Assert.IsTrue(h.log.Contains("defeated " + ActionCatalog.Player));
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

        static StoryAction Fails() => new StoryAction { type = "dialogue", args = null };

        [Test]
        public void CutscenesHoldThePlayerUntilTheyAreOver()
        {
            var (h, n) = Start(Make.Cutscene(Make.Do("wait", "seconds", "1"), Make.Cutscene(Set("+", "1"))), Set("+", "10"));
            h.Run(0.5f);
            Assert.IsTrue(h.runner.PlayerFrozen);
            h.Run(1);
            Assert.IsFalse(h.runner.PlayerFrozen);
            Assert.AreEqual("11", h.runner.Var(n));
            Assert.AreEqual(new[] { "cutscene", "cutscene over" }, h.log, "One inside another shouldn't start or end it again");
        }

        [Test]
        public void ACutsceneLetsGoWhenAStepInItFails()
        {
            var (h, _) = Start(Make.Cutscene(Make.Do("wait", "seconds", "0.1"), Fails()));
            Assert.Catch(() => h.Run(1));                                    // the test host rethrows what the app only reports
            Assert.IsFalse(h.runner.PlayerFrozen);
            Assert.AreEqual("cutscene over", h.log.Last());
        }

        [Test]
        public void ACutsceneCanLeadToAnotherScene()
        {
            var s = StoryFactory.Blank(); var next = StoryFactory.NewScene("Next"); s.scenes.Add(next);
            s.StartScene.objects.Add(Make.Trigger("Go", TriggerWhen.SceneStarts, default, One, Make.Cutscene(Make.Do("scene", "scene", next.id))));
            var h = new FakeHost(s);
            h.runner.EnterScene(s.StartScene);
            h.Run(1);
            Assert.AreEqual(next, h.runner.scene);
            Assert.IsFalse(h.runner.PlayerFrozen);
            Assert.AreEqual(new[] { "cutscene" }, h.log, "The last picture should stay up while the scene fades");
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
            foreach (var s in new[] { StoryFactory.Blank(), StoryFactory.Sample(), StoryFactory.Horror() })
                Assert.IsEmpty(StoryValidator.Check(s).Where(i => i.level == IssueLevel.Error).Select(i => i.message));
        }

        [Test]
        public void CarsSpeedUpBrakeAndSteer()
        {
            float Hold(float speed, float pedal, bool brake, float seconds) { for (float t = 0; t < seconds; t += 0.02f) speed = Steering.Speed(speed, pedal, brake, 16, 0.02f); return speed; }
            Assert.AreEqual(16, Hold(0, 1, false, 10), 0.2f, "Top speed"); Assert.AreEqual(0, Hold(16, 0, false, 20), 0.01f, "Rolls to a stop"); Assert.AreEqual(0, Hold(16, 0, true, 2), 0.01f, "Handbrake");
            float back = Hold(0, -1, false, 10); Assert.Less(back, -2); Assert.Greater(back, -16 * 0.6f, "Slower backwards"); Assert.Greater(Hold(16, -1, false, 0.5f), 0, "Brakes before it reverses");
            float wheel = 0; for (int i = 0; i < 100; i++) wheel = Steering.Wheel(wheel, 1, 5, 16, 0.02f);
            Assert.Greater(wheel, 0); Assert.Greater(Steering.Bend(5, wheel, 2.6f), 0, "To the right"); Assert.Less(Steering.Bend(-5, wheel, 2.6f), 0, "The other way round backwards"); Assert.AreEqual(0, Steering.Bend(0, wheel, 2.6f), 1e-4f, "Not on the spot");
        }

        [Test]
        public void DrivingIsSavedCheckedAndExplained()
        {
            var s = StoryFactory.Blank(); var o = s.StartScene.objects; var car = SetPieces.AddTo(o, "Taxi", Vector3.zero); var crate = SetPieces.AddTo(o, "Crate", new Vector3(5, 0, 0));
            foreach (var p in new[] { "Car", "Taxi", "Police car", "Pickup truck", "Delivery van", "Ambulance", "Fire truck", "Neon car", "Flying car" }) Assert.IsNotNull(SetPieces.Build(p)[0].drive, p);
            Assert.IsNull(crate.drive);
            car.drive.speed = 900; o.Add(new SceneObject { kind = ObjKind.Marker, name = "M", marker = new MarkerDef(), drive = new DriveDef() });
            var back = StoryJson.LoadStory(StoryJson.ToJson(s)).StartScene;
            Assert.AreEqual(60, back.Find(car.id).drive.speed); Assert.IsNull(back.objects.Find(x => x.name == "M").drive);
            StoryAction get = Make.Do("drive", "do", "Get in", "what", car.id), leave = Make.Do("drive", "do", "Get out"); var on = new Condition { kind = CondKind.Driving, target = car.id };
            StringAssert.Contains("Taxi", ActionCatalog.Summary(get, s, s.StartScene)); StringAssert.DoesNotContain("Taxi", ActionCatalog.Summary(leave, s, s.StartScene));
            o.Add(Make.Trigger("Go", TriggerWhen.SceneStarts, default, One, get)); Assert.IsEmpty(StoryValidator.Check(s).Where(i => i.message.Contains("driven")));
            get.Set("what", crate.id); Assert.IsNotEmpty(StoryValidator.Check(s).Where(i => i.message.Contains("driven")));
            var (h, _) = Start(Make.If(on, new[] { Make.Do("end", "name", "At the wheel") }, new[] { Make.Do("end", "name", "On foot") })); h.car = car.id; h.Run(1); Assert.AreEqual("At the wheel", h.ending);
        }
    }
}
