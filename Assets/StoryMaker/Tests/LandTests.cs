using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    public sealed class LandTests
    {
        static EnvironmentDef Scene(float size = 60f) => new EnvironmentDef { groundSize = size, terrain = TerrainDef.New() };

        [Test]
        public void BrushesRaiseLowerAndStayInReach()
        {
            var l = Land.From(Scene());
            var p = l.Raise(5f, -3f, 4f, 2f);
            Assert.IsTrue(p.Any); Assert.AreEqual(2f, l.Height(5f, -3f), 0.02f); Assert.AreEqual(0f, l.Height(5f, 1.6f)); Assert.Greater(l.Height(6.5f, -3f), 0.8f);
            for (int n = 0; n < l.h.Length; n++) if (l.h[n] != 0f) { int i = n % l.side, j = n / l.side; Assert.IsTrue(i >= p.x0 && i <= p.x1 && j >= p.z0 && j <= p.z1); }
            l.Raise(5f, -3f, 4f, -3f); Assert.AreEqual(-1f, l.Height(5f, -3f), 0.02f);
            for (int i = 0; i < 200; i++) l.Raise(0f, 0f, 5f, 5f);
            Assert.AreEqual(Land.Highest, l.Height(0f, 0f));
            Assert.IsFalse(l.Raise(500f, 0f, 4f, 2f).Any, "Off the edge");
        }

        [Test]
        public void HeightMatchesTheTriangles()
        {
            var env = Scene(20f); var l = Land.Make(env, "Rolling hills", 3); var m = l.Surface(0, 0);
            for (int i = 0; i < m.t.Count; i += 3 * 37)
            {
                Vector3 a = m.v[m.t[i]], b = m.v[m.t[i + 1]], c = m.v[m.t[i + 2]], p = a * 0.2f + b * 0.5f + c * 0.3f;
                Assert.AreEqual(p.y, l.Height(p.x, p.z), 1e-3f);
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f, "Faces up");
            }
            // Neighbouring squares meet without a crack.
            var env2 = Scene(60f); var big = Land.Make(env2, "Mountains", 5); MeshData left = big.Surface(0, 1), right = big.Surface(1, 1);
            float seam = left.v.Max(v => v.x); var edge = left.v.Where(v => v.x == seam).ToList(); Assert.AreEqual(Land.Chunk + 1, edge.Count);
            foreach (var v in edge) Assert.IsTrue(right.v.Contains(v));
            var rim = big.Rim(3f); for (int i = 0; i < rim.t.Count; i += 3) Assert.Greater(Vector3.Dot(Vector3.Cross(rim.v[rim.t[i + 1]] - rim.v[rim.t[i]], rim.v[rim.t[i + 2]] - rim.v[rim.t[i]]), rim.n[rim.t[i]]), 0f, "The sides face outwards");
        }

        [Test]
        public void SmoothingFlatteningAndLevelling()
        {
            var l = Land.Make(Scene(), "Mountains", 2);
            float Rough() { float sum = 0f; for (int i = 1; i < 20; i++) sum += Mathf.Abs(l.Height(20f + i * 0.3f, 20f) * 2f - l.Height(20f + (i - 1) * 0.3f, 20f) - l.Height(20f + (i + 1) * 0.3f, 20f)); return sum; }
            l.Roughen(23f, 20f, 8f, 2f); float before = Rough(); for (int i = 0; i < 20; i++) l.Smooth(23f, 20f, 8f, 0.6f); Assert.Less(Rough(), before * 0.4f);
            l.Flatten(-20f, 0f, 6f, 3f, 1f); foreach (var x in new[] { -22f, -20f, -18f }) Assert.AreEqual(3f, l.Height(x, 1f), 1e-3f);
            l.Level(new Vector3(18f, 7f, -18f), 4f, 2f, 90f, 2f);
            Assert.AreEqual(7f, l.Height(18f, -14.5f), 1e-3f, "Turned a quarter, so it is long the other way"); Assert.AreEqual(7f, l.Height(19.5f, -18f), 1e-3f); Assert.AreNotEqual(7f, l.Height(22.5f, -18f));
            l.Ramp(new Vector3(-20f, 0f, -20f), new Vector3(0f, 8f, -20f), 3f);
            for (float x = -19f; x < 0f; x += 1f) Assert.AreEqual((x + 20f) * 0.4f, l.Height(x, -20f), 0.02f);
        }

        [Test]
        public void PaintCoversWhatWasThere()
        {
            var l = Land.From(Scene()); int mid = l.h.Length / 2;
            for (int i = 0; i < 40; i++) l.Paint(2, 0f, 0f, 5f, 0.1f);
            Assert.AreEqual(255, l.paints[2][mid]);
            for (int i = 0; i < 40; i++) l.Paint(0, 0f, 0f, 5f, 0.1f);
            Assert.AreEqual(255, l.paints[0][mid]); Assert.AreEqual(0, l.paints[2][mid], "The one above is gone");
            for (int i = 0; i < 40; i++) l.Paint(3, 0f, 0f, 5f, 0.1f);
            Assert.AreEqual(255, l.paints[3][mid]); Assert.AreEqual(0, l.paints[0][mid]);
            for (int i = 0; i < 40; i++) l.Paint(-1, 0f, 0f, 5f, 0.1f);
            Assert.IsTrue(l.paints.All(b => b[mid] == 0), "Back to the ground");

            for (int i = 0; i < 40; i++) l.Paint(1, 0f, 0f, 5f, 0.1f);
            var p = new Patch(0, 0, l.cells, l.cells); int wide = l.cells * 2; var px = l.Mask(l.paints[1], wide, 1, ref p);
            Assert.AreEqual(wide * wide, px.Length); Assert.AreEqual(255, px[wide / 2 * wide + wide / 2].a); Assert.AreEqual(0, px[0].a);
            var part = new Patch(l.cells / 2 - 3, l.cells / 2 - 3, l.cells / 2 + 12, l.cells / 2 + 3); var some = l.Mask(l.paints[1], wide, 1, ref part);
            for (int y = part.z0; y <= part.z1; y++) for (int x = part.x0; x <= part.x1; x++) Assert.AreEqual(px[y * wide + x].a, some[(y - part.z0) * (part.x1 - part.x0 + 1) + x - part.x0].a, "Redrawing a part gives the same");
        }

        [Test]
        public void ItIsSavedWithTheStory()
        {
            foreach (var kind in Land.Shapes)
            {
                var s = new Story(); s.scenes.Add(new StoryScene()); var env = s.scenes[0].env; env.groundSize = 120f;
                var l = Land.Make(env, kind, 11); l.Paint(0, 3f, 3f, 6f, 1f); l.Store(env);
                var json = StoryJson.ToJson(s); Assert.Less(json.Length, 260_000, kind);
                var back = Land.From(StoryJson.LoadStory(json).scenes[0].env);
                Assert.AreEqual(l.side, back.side); for (int i = 0; i < l.h.Length; i++) if (Mathf.Abs(l.h[i] - back.h[i]) > Land.Unit) Assert.Fail(kind + ": " + l.h[i] + " became " + back.h[i]);
                Assert.AreEqual(l.paints.Count, back.paints.Count); for (int k = 0; k < l.paints.Count; k++) CollectionAssert.AreEqual(l.paints[k], back.paints[k]);
                foreach (var y in l.h) Assert.IsFalse(float.IsNaN(y));
            }
            var none = new EnvironmentDef(); StringAssert.DoesNotContain("terrain", StoryJson.ToJson(none));
        }

        [Test]
        public void DamagedLandIsFlatRatherThanAnError()
        {
            var env = Scene(); Land.Make(env, "Island", 1).Store(env);
            foreach (var bad in new[] { "%%%", "AAAA", env.terrain.heights.Substring(0, env.terrain.heights.Length / 2 / 4 * 4), null })
            {
                var e = StoryJson.Clone(env); e.terrain.heights = bad; e.terrain.painted = bad; var l = Land.From(e);
                Assert.AreEqual(0f, l.Height(1f, 1f)); Assert.IsTrue(l.paints.All(b => b.All(x => x == 0)));
            }
        }

        [Test]
        public void ANewSizeKeepsWhatIsThere()
        {
            var env = Scene(80f); var l = Land.Make(env, "Rolling hills", 4); l.Paint(1, 0f, 0f, 5f, 1f);
            foreach (var to in new[] { 40f, 200f })
            {
                var r = l.Resized(to); Assert.AreEqual(to, r.size);
                foreach (var x in new[] { -15f, 0f, 12f }) Assert.AreEqual(l.Height(x, x / 2f), r.Height(x, x / 2f), 0.12f);
                Assert.AreEqual(255, r.paints[1][r.h.Length / 2]);
            }
        }

        [Test]
        public void ReadyMadeLandIsUsable()
        {
            foreach (var kind in Land.Shapes)
                for (int seed = 0; seed < 4; seed++)
                {
                    var env = Scene(120f); var l = Land.Make(env, kind, seed); l.Range(out var lo, out var hi);
                    Assert.LessOrEqual(hi - lo, 75f, kind); if (kind != "Flat") Assert.Greater(hi - lo, 1.5f, kind); else Assert.AreEqual(0f, hi - lo);
                    if (env.terrain.water) Assert.Greater(l.Height(0f, 0f), env.terrain.waterHeight + 0.3f, kind + " " + seed + ": the middle is dry");
                    if (kind == "Island") Assert.IsTrue(l.Sunken(env.terrain.waterHeight), "Sea all round");
                    int steep = 0; for (int j = -10; j <= 10; j++) for (int i = -10; i <= 10; i++) if (l.Normal(l.cells / 2 + i * 4, l.cells / 2 + j * 4).y < 0.72f) steep++;
                    Assert.Less(steep, 45, kind + " " + seed + ": room to walk in the middle");
                }
        }

        [Test]
        public void TheMousePointsAtTheSurface()
        {
            var l = Land.Make(Scene(), "Mountains", 6);
            for (int i = 0; i < 30; i++)
            {
                var to = new Vector3(-20f + i * 1.3f, 0f, 14f - i); to.y = l.Height(to.x, to.z); var from = new Vector3(to.x * 0.3f, 70f, to.z * 0.3f - 5f);
                Assert.IsTrue(l.Hit(from, to - from, 400f, out var at)); Assert.AreEqual(l.Height(at.x, at.z), at.y, 1e-3f);
                Assert.Less(Vector3.Cross(at - from, (to - from).normalized).magnitude, 0.02f, "On the line"); Assert.LessOrEqual((at - from).magnitude, (to - from).magnitude + 0.05f, "The first hill in the way");
            }
            Assert.IsFalse(l.Hit(new Vector3(0, 70, 0), Vector3.up, 400f, out _)); Assert.IsFalse(l.Hit(new Vector3(200, 70, 0), Vector3.down, 400f, out _));
            Assert.IsTrue(Land.From(Scene()).Hit(new Vector3(-60, 20, 0), new Vector3(3, -1, 0), 400f, out var flat)); Assert.AreEqual(0f, flat.x, 0.05f);
        }

        [Test]
        public void ThingsGoUpAndDownWithTheGround()
        {
            var env = Scene(); var l = Land.From(env); var list = new List<SceneObject>();
            var tree = SetPieces.AddTo(list, "Simple pine", new Vector3(4, 0, 0), 0); var bird = SetPieces.AddTo(list, "Barrel", new Vector3(4, 6, 1), 0); var far = SetPieces.AddTo(list, "Barrel", new Vector3(20, 0, 0), 0);
            var feet = new Footing(l, list); l.Raise(4, 0, 6, 3f); var moved = feet.Follow(l);
            Assert.AreEqual(2, moved.Count); Assert.AreEqual(3f, tree.pos.y, 0.02f); Assert.AreEqual(6f + l.Height(4, 1), bird.pos.y, 0.01f); Assert.AreEqual(0f, far.pos.y);
            l.Raise(4, 0, 6, -3f); feet.Follow(l); Assert.AreEqual(0f, tree.pos.y, 0.01f);
            l.Raise(4, 0, 6, 1f); feet.Follow(l); feet.Restore(); Assert.AreEqual(0f, tree.pos.y); Assert.AreEqual(6f, bird.pos.y);

            // Every tree of a wood by itself; a house as a whole.
            list.Clear(); var wood = SetPieces.AddTo(list, "Forest", Vector3.zero, 30f); Assert.IsTrue(Footing.Loose(list, wood));
            var hills = Land.Make(env, "Rolling hills", 2); feet = new Footing(l = Land.From(Scene()), list); feet.Follow(hills); Assert.AreEqual(0f, wood.pos.y);
            foreach (var c in list) if (c.parent == wood.id && c.kind == ObjKind.Group) { var p = Xf.World(list, c).pos; if (p.magnitude < 25f) Assert.AreEqual(hills.Height(p.x, p.z), p.y, 0.7f, c.name); }
        }

        [Test]
        public void HousesGetLevelGround()
        {
            foreach (var name in new[] { "Log cabin", "Barn", "Gas station" })
            {
                var list = new List<SceneObject>(); var l = Land.Make(Scene(), "Rolling hills", 5); var at = new Vector3(12, l.Height(12, 9), 9);
                var house = SetPieces.AddTo(list, name, at, 35f); Assert.IsFalse(Footing.Loose(list, house), name);
                Assert.IsTrue(Footing.Base(list, house, out var m, out var x, out var z, out var yaw)); Assert.AreEqual(35f, yaw, 0.1f); Assert.AreEqual(at.y, m.y, 1e-3f);
                Assert.IsTrue(Footing.Level(l, list, house).Any, name); var turn = MathX.Euler(0, yaw, 0);
                for (int i = -5; i <= 5; i++) for (int j = -5; j <= 5; j++) { var p = m + turn * new Vector3(x * i / 5f, 0, z * j / 5f); Assert.AreEqual(at.y, l.Height(p.x, p.z), 0.05f, name); }
                Assert.IsFalse(Footing.Level(l, list, house).Any, "Nothing left to do");
            }
            var l2 = Land.Make(Scene(), "Rolling hills", 5); var one = new List<SceneObject>(); Assert.IsFalse(Footing.Level(l2, one, SetPieces.AddTo(one, "Simple pine", new Vector3(8, l2.Height(8, 8), 8))).Any, "A tree stands on a slope");
        }

        [Test]
        public void PaintsCanBeAddedAndRemoved()
        {
            var env = Scene(); var l = Land.From(env); l.Paint(1, 0, 0, 5, 1f); l.Paint(3, 15, 0, 5, 1f); l.Store(env);
            Assert.IsTrue(Land.AddPaint(env, new GroundPaint { pattern = "Gravel" })); l = Land.From(env); Assert.AreEqual(5, l.paints.Count); Assert.AreEqual(255, l.paints[1][l.h.Length / 2]);
            Land.RemovePaint(env, 0); l = Land.From(env); Assert.AreEqual(4, l.paints.Count); Assert.AreEqual(255, l.paints[0][l.h.Length / 2]); Assert.AreEqual("Sand", env.terrain.paints[0].pattern);
            while (Land.AddPaint(env, new GroundPaint())) { } Assert.AreEqual(Land.MaxPaints, env.terrain.paints.Count);
        }
    }
}
