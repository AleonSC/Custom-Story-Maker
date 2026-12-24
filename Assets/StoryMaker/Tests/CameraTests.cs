using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    public sealed class CameraTests
    {
        /// <summary>Films a path at an uneven frame rate.</summary>
        static List<CameraMoves.Sample> Film(float seconds, Func<float, CameraMoment> path, int seed = 1)
        {
            var r = new System.Random(seed); var l = new List<CameraMoves.Sample>();
            for (float t = 0f; ; t += 0.006f + (float)r.NextDouble() * 0.03f)
            {
                t = Mathf.Min(t, seconds);
                l.Add(new CameraMoves.Sample { time = t, at = path(t) });
                if (t >= seconds) return l;
            }
        }

        /// <summary>A sweep that turns right round, climbs and zooms.</summary>
        static CameraMoment Sweep(float t) => new CameraMoment { pos = new Vector3(Mathf.Sin(t) * 3f, t * 0.4f, t * 1.5f), rot = MathX.Euler(Mathf.Sin(t * 0.7f) * 25f, t * 90f, 0f), zoom = 1f - 0.08f * t };

        static float Turn(Quaternion a, Quaternion b) => 2f * Mathf.Acos(Mathf.Min(1f, Mathf.Abs(a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w))) * Mathf.Rad2Deg;

        [Test]
        public void ARecordingPlaysBackWhatWasFlown()
        {
            var m = CameraMoves.Make(Film(6f, Sweep), 0f);
            Assert.AreEqual(6f, m.seconds, 1e-3f);
            for (float t = 0f; t <= 6f; t += 0.037f)
            {
                var want = Sweep(t); var got = CameraMoves.At(m, t);
                Assert.Less((want.pos - got.pos).magnitude, 0.03f, "Position at " + t);
                Assert.Less(Turn(want.rot, got.rot), 1f, "Direction at " + t);
                Assert.AreEqual(want.zoom, got.zoom, 0.01f, "Zoom at " + t);
            }
        }

        [Test]
        public void TheEndsStayPutHoweverSmooth([Values(0f, 0.3f, 1f)] float smooth, [Values(0.4f, 6f)] float seconds)
        {
            var m = CameraMoves.Make(Film(seconds, Sweep), smooth);
            foreach (var t in new[] { 0f, seconds })
            {
                Assert.Less((Sweep(t).pos - CameraMoves.At(m, t).pos).magnitude, 1e-3f);
                Assert.Less(Turn(Sweep(t).rot, CameraMoves.At(m, t).rot), 0.2f);
            }
            Assert.Less((CameraMoves.At(m, -5f).pos - CameraMoves.At(m, 0f).pos).magnitude, 1e-5f);
            Assert.Less((CameraMoves.At(m, seconds + 5f).pos - CameraMoves.At(m, seconds).pos).magnitude, 1e-5f);
        }

        [Test]
        public void SmoothingTakesOutShaking()
        {
            CameraMoment Shaky(float t) => new CameraMoment { pos = new Vector3(Mathf.Sin(t * 25f) * 0.1f, 0f, t), rot = MathX.Euler(0f, Mathf.Sin(t * 30f) * 3f, 0f), zoom = 1f };
            float Sway(float smooth)
            {
                var m = CameraMoves.Make(Film(5f, Shaky), smooth); float worst = 0f;
                for (float t = 1.6f; t < 3.4f; t += 0.02f) worst = Mathf.Max(worst, Mathf.Abs(CameraMoves.At(m, t).pos.x));
                return worst;
            }
            Assert.Greater(Sway(0f), 0.05f);
            Assert.Less(Sway(0.3f), 0.01f);
        }

        [Test]
        public void TooShortToKeep()
        {
            Assert.IsNull(CameraMoves.Make(new List<CameraMoves.Sample>(), 0.3f));
            Assert.IsNull(CameraMoves.Make(Film(0.02f, Sweep), 0.3f));
        }

        static Story WithMove(out SceneObject camera)
        {
            var s = StoryFactory.Blank();
            camera = Make.Obj(ObjKind.Camera, "Camera", new Vector3(1, 2, 3));
            camera.camera = new CameraDef { move = CameraMoves.Make(Film(4f, Sweep), 0.3f) };
            s.StartScene.objects.Add(camera);
            return s;
        }

        [Test]
        public void SavingKeepsTheMove()
        {
            var s = WithMove(out var camera); var json = StoryJson.ToJson(s);
            var back = StoryJson.LoadStory(json);
            Assert.AreEqual(json, StoryJson.ToJson(back));
            CameraMove was = camera.camera.move, now = back.StartScene.Find(camera.id).camera.move;
            for (float t = 0f; t <= 4f; t += 0.1f) Assert.Less((CameraMoves.At(was, t).pos - CameraMoves.At(now, t).pos).magnitude, 1e-3f);
            Assert.Less(StoryJson.ToJson(was).Length, 6000, "Every undo step holds a copy, so moves have to stay small");
        }

        [Test]
        public void DamagedMovesAreDropped()
        {
            foreach (var move in new[] { "{}", "{\"seconds\":2,\"moments\":null}", "{\"seconds\":2,\"moments\":[[0,0,0,0,0,0,1,1]]}" })
            {
                var s = StoryJson.LoadStory("{\"scenes\":[{\"id\":\"a\",\"objects\":[{\"id\":\"c\",\"kind\":\"Camera\",\"camera\":{\"move\":" + move + "}}]}]}");
                Assert.IsNull(s.scenes[0].objects[0].camera.move, move);
            }
        }

        [Test]
        public void TheCheckerNoticesAMissingRecording()
        {
            var s = WithMove(out var camera);
            s.StartScene.objects.Add(Make.Trigger("Go", TriggerWhen.SceneStarts, default, Vector3.one, Make.Do("camera_move", "camera", camera.id)));
            bool Warned() => StoryValidator.Check(s).Any(i => i.level == IssueLevel.Warning && i.message.Contains("nothing recorded"));
            Assert.IsFalse(Warned());
            camera.camera.move = null;
            Assert.IsTrue(Warned());
        }
    }
}
