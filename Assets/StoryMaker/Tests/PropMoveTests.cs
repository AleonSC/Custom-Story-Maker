using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    public sealed class PropMoveTests
    {
        const float Step = 1f / 50f;

        /// <summary>A path recorded at a steady pace, measured from where the object stands.</summary>
        static CameraMove Path(float seconds, System.Func<float, CameraMoment> at)
        {
            var l = new List<CameraMoves.Sample>();
            for (int i = 0; i <= seconds * 60f; i++) l.Add(new CameraMoves.Sample { time = i / 60f, at = at(i / 60f) });
            return CameraMoves.Make(l, 0f);
        }

        static CameraMoment M(float x, float z, float yaw) => new CameraMoment { pos = new Vector3(x, 0f, z), rot = MathX.Euler(0f, yaw, 0f), zoom = 1f };

        /// <summary>A car that stands at (10, 0, 5) facing right, and drives 2 metres a second straight ahead for 4 seconds.</summary>
        static SceneObject Car(string alone = "")
        {
            var o = SetPieces.Build("Car")[0];
            o.pos = new Vector3(10f, 0f, 5f); o.rot = new Vector3(0f, 90f, 0f);
            o.paths = new List<PathDef> { new PathDef { name = "Away", alone = alone, move = Path(4f, t => M(0f, t * 2f, 0f)) } };
            return o;
        }

        static void Run(SceneObject o, float seconds) { for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++) PropMoves.Tick(o, Step); }

        static void At(SceneObject o, float x, float z, string when) => Assert.Less((o.pos - new Vector3(x, 0f, z)).magnitude, 0.03f, when + ": " + o.pos.x + ", " + o.pos.z);

        [Test]
        public void OnceDrivesToTheEndAndStaysThere()
        {
            var o = Car();
            Assert.IsFalse(PropMoves.Tick(o, Step), "Nothing moves until a step says so");
            int order = PropMoves.Go(o, o.Path(""), PropMoves.Once);
            Run(o, 1f); At(o, 12f, 5f, "After one second"); Assert.IsTrue(PropMoves.Busy(o, order));
            Run(o, 4f); At(o, 18f, 5f, "At the end"); Assert.IsFalse(PropMoves.Busy(o, order)); Assert.IsFalse(PropMoves.Moving(o));
            Assert.AreEqual(90f, o.rot.y, 0.2f);
            PropMoves.Go(o, o.Path(""), PropMoves.Once);
            Run(o, 1f); At(o, 12f, 5f, "Played again, from the start");
        }

        [Test]
        public void BackwardsTurnsRoundWhereItIs()
        {
            var o = Car(); int first = PropMoves.Go(o, o.Path(""), PropMoves.Once);
            Run(o, 3f);
            int second = PropMoves.Go(o, o.Path(""), PropMoves.Back, 2f);
            Assert.IsFalse(PropMoves.Busy(o, first), "The first step no longer waits"); Assert.IsTrue(PropMoves.Busy(o, second));
            Run(o, 1f); At(o, 12f, 5f, "Twice as fast on the way back");
            Run(o, 1f); At(o, 10f, 5f, "Back where it stood");
        }

        [Test]
        public void LoopsKeepGoing()
        {
            var o = Car(PropMoves.Loop); o.paths[0].start = 1f;
            Assert.IsTrue(PropMoves.Moving(o), "It goes by itself");
            Run(o, 1f); At(o, 14f, 5f, "With a head start of a second");
            Run(o, 4f); At(o, 14f, 5f, "Once round");
            var b = Car(PropMoves.Both);
            Run(b, 5f); At(b, 16f, 5f, "On the way back");
            Run(b, 4f); At(b, 12f, 5f, "On the way out again");
        }

        [Test]
        public void StoppingPausesIt()
        {
            var o = Car(PropMoves.Loop);
            Run(o, 1.5f); PropMoves.Halt(o); Run(o, 5f); At(o, 13f, 5f, "Stopped");
            PropMoves.Go(o, o.Path(""), PropMoves.Loop); Run(o, 0.5f); At(o, 14f, 5f, "Carries on");
            // Something else picked it up in between.
            PropMoves.Halt(o); o.pos += Vector3.up; PropMoves.Go(o, o.Path(""), PropMoves.Once); Run(o, 0.5f); At(o, 11f, 5f, "Starts over");
        }

        [Test]
        public void TwoRecordingsFollowOnFromEachOther()
        {
            var o = Car();
            // The second was recorded from where the first ends, turning left.
            o.paths.Add(new PathDef { name = "Left", move = Path(2f, t => M(-t * 3f, 8f, -90f)) });
            PropMoves.Settle(o);
            PropMoves.Go(o, o.Path(""), PropMoves.Once); Run(o, 5f);
            PropMoves.Go(o, o.Path(o.paths[1].id), PropMoves.Once); Run(o, 1f); At(o, 18f, 8f, "On the second");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, o.rot.y), 0.2f);
            PropMoves.Go(o, o.Path(""), PropMoves.Once); Run(o, 1f); At(o, 12f, 5f, "And the first again, from where it was recorded");
        }

        [Test]
        public void ThePathGoesWhereTheObjectGoes()
        {
            var o = Car(); o.pos = new Vector3(-3f, 0f, 0f); o.rot = Vector3.zero;
            var copy = StoryJson.CopyObjects(new List<SceneObject> { o }, out _)[0];
            foreach (var x in new[] { o, copy }) { PropMoves.Go(x, x.Path(""), PropMoves.Once); Run(x, 1f); At(x, -3f, 2f, "Straight ahead from its new place"); }
            // Put somewhere else while it drives: the way starts again from there.
            o.pos = new Vector3(50f, 0f, 0f); PropMoves.Settle(o); Run(o, 1f); At(o, 50f, 2f, "Moved in the story");
        }

        [Test]
        public void JoinedLoopsHaveNoSeam()
        {
            // Most of a circle, a little further out at the end, never quite back.
            var m = Path(8f, t => { float a = t / 8f * 345f; return M((5f + t * 0.1f) * (1f - Mathf.Cos(a * MathX.Deg)), (5f + t * 0.1f) * Mathf.Sin(a * MathX.Deg), a); });
            Assert.IsTrue(CameraMoves.CanJoin(m)); Assert.IsFalse(CameraMoves.Joined(m));
            CameraMoves.Join(m);
            Assert.IsTrue(CameraMoves.Joined(m));
            Vector3 a1 = default, b1 = default; int n = 0;
            for (float t = 0f; t < 16f; t += 1f / 60f)
            {
                var p = CameraMoves.At(m, Mathf.Repeat(t, 8f), true).pos;
                if (n++ > 1) Assert.Less((p - b1 - (b1 - a1)).magnitude * 3600f, 10f, "Swerves at " + t);
                a1 = b1; b1 = p;
            }
            Assert.IsFalse(CameraMoves.CanJoin(Path(4f, t => M(0f, t * 2f, 0f))), "Straight ahead is no loop");
        }

        [Test]
        public void RecordingsAreSavedAndDamageIsRepaired()
        {
            var o = Car(PropMoves.Loop); var s = new Story(); s.scenes.Add(new StoryScene()); s.scenes[0].objects.Add(o);
            var before = StoryJson.ToJson(o); Run(o, 1f); PropMoves.Halt(o); o.pos = new Vector3(10f, 0f, 5f); o.rot = new Vector3(0f, 90f, 0f);
            Assert.AreEqual(before, StoryJson.ToJson(o), "What it is doing isn't part of the story");
            var p = StoryJson.LoadStory(StoryJson.ToJson(s)).scenes[0].objects[0].Path("");
            Assert.AreEqual("Away", p.name); Assert.AreEqual(PropMoves.Loop, p.alone); Assert.AreEqual(4f, p.move.seconds, 1e-3f);
            o.paths.Add(new PathDef { move = new CameraMove { seconds = 3f } }); o.paths.Add(null); o.paths.Add(new PathDef());
            Assert.AreEqual(1, StoryJson.LoadStory(StoryJson.ToJson(s)).scenes[0].objects[0].paths.Count);
            StringAssert.DoesNotContain("paths", StoryJson.ToJson(SetPieces.Build("Car")));
        }

        [Test]
        public void TryingAgainCarriesOnFromTheCheckpoint()
        {
            Story Of(params SceneObject[] l) { var x = new Story(); x.scenes.Add(new StoryScene()); x.scenes[0].objects.AddRange(l); return x; }
            SceneObject loop = Car(PropMoves.Loop), told = Car(), stopped = Car(), idle = Car();
            foreach (var o in new[] { loop, told, stopped, idle }) { o.rot = new Vector3(0f, 90.12345f, 0f); PropMoves.Settle(o); }
            PropMoves.Go(told, told.Path(""), PropMoves.Back, 0.5f); PropMoves.Go(stopped, stopped.Path(""), PropMoves.Once);
            foreach (var o in new[] { loop, told, stopped, idle }) Run(o, 1.23f);
            PropMoves.Halt(stopped);
            var s = Of(loop, told, stopped, idle); var json = StoryJson.ToJson(s); var saved = PropMoves.Save(s);
            // Twice, as someone may well lose more than once.
            for (int i = 0; i < 2; i++)
            {
                var again = StoryJson.FromJson<Story>(json); PropMoves.Restore(again, saved); var l = again.scenes[0].objects;
                PropMoves.Go(l[2], l[2].Path(""), PropMoves.Once);
                foreach (var o in l) Run(o, 1.5f);
                At(l[0], 10f + 2.73f * 2f, 5f, "Still looping along the same way"); At(l[1], 18f - 2.73f, 5f, "Still going backwards at half speed");
                At(l[2], 10f + 2.73f * 2f, 5f, "Carries on where it was stopped"); At(l[3], 10f, 5f, "Never started");
                PropMoves.Go(l[3], l[3].Path(""), PropMoves.Once); Run(l[3], 1f); At(l[3], 12f, 5f, "Starts when told to");
            }
        }

        [Test]
        public void TheStepNamesItsRecordingAndWarnsWithoutOne()
        {
            var o = Car(); var scene = new StoryScene(); var s = new Story { startScene = scene.id }; s.scenes.Add(scene); scene.objects.Add(o);
            var a = ActionCatalog.Create("path").Set("what", o.id);
            Assert.AreEqual("Car: Away (Once)", ActionCatalog.Summary(a, s, scene));
            var t = new SceneObject { kind = ObjKind.Trigger, trigger = new TriggerDef() }; t.trigger.actions.Add(a); scene.objects.Add(t);
            Assert.IsFalse(StoryValidator.Check(s).Any(i => i.message.Contains("nothing recorded")));
            a.Set("path", "gone"); Assert.IsTrue(StoryValidator.Check(s).Any(i => i.message.Contains("nothing recorded")));
            a.Set("mode", PropMoves.Stop); Assert.IsFalse(StoryValidator.Check(s).Any(i => i.message.Contains("nothing recorded")));
        }

        [Test]
        public void ThingsWithWheelsHaveWheelsThatTurn()
        {
            foreach (var n in new[] { "Car", "Taxi", "Police car", "Bus", "Subway train", "Bicycle", "Motorbike", "Scooter", "Pickup truck", "Delivery van", "Ambulance", "Fire truck", "Tractor", "Moon rover" })
                Assert.GreaterOrEqual(SetPieces.Build(n).Count(o => o.name == "Tyre" || o.name == "Wheel"), 2, n);
        }
    }
}
