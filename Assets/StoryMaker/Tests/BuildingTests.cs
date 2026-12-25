using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    public sealed class BuildingTests
    {
        static EditorModel Blank(out SceneObject a, out SceneObject b)
        {
            var m = new EditorModel(StoryFactory.Blank());
            a = Make.Shape("Cube", new Vector3(2, 0.5f, 0), Vector3.one, "#FF0000"); b = Make.Shape("Sphere", new Vector3(-2, 0.5f, 0), Vector3.one, "#00FF00");
            var x = a; var y = b;
            m.Edit("add", () => { m.scene.objects.Add(x); m.scene.objects.Add(y); }, Change.Structure);
            m.Flush();
            return m;
        }

        [Test]
        public void UndoAndRedo()
        {
            var m = Blank(out var a, out _);
            m.Edit("move", () => a.pos.x = 9); m.Flush();
            Assert.IsTrue(m.Undo()); Assert.AreEqual(2, m.scene.Find(a.id).pos.x, 1e-4f);
            Assert.IsTrue(m.Redo()); Assert.AreEqual(9, m.scene.Find(a.id).pos.x, 1e-4f);
        }

        [Test]
        public void GroupingKeepsThingsInPlace()
        {
            var m = Blank(out var a, out var b);
            m.SelectMany(new[] { a.id, b.id });
            Assert.IsTrue(m.GroupSelection());
            var group = m.Primary;
            Assert.AreEqual(ObjKind.Group, group.kind);
            Assert.Less((Xf.World(m.scene.objects, m.scene.Find(a.id)).pos - new Vector3(2, 0.5f, 0)).magnitude, 1e-3f);
            group.pos += Vector3.up * 3; group.rot = new Vector3(0, 90, 0);
            var before = Xf.World(m.scene.objects, m.scene.Find(b.id)).pos;
            Assert.IsTrue(m.UngroupSelection());
            Assert.Less((m.scene.Find(b.id).pos - before).magnitude, 1e-3f);
        }

        [Test]
        public void CopiesPointAtTheirOwnParts()
        {
            var door = Make.Group("Door"); var panel = Make.Shape("Cube", Vector3.zero, Vector3.one, "#FFFFFF", parent: door.id);
            var trigger = Make.Trigger("Open", TriggerWhen.Interact, Vector3.zero, Vector3.one, Make.Do("rotate", "what", panel.id)); trigger.parent = door.id;
            var copy = StoryJson.CopyObjects(new[] { door, panel, trigger }.ToList(), out var map);
            Assert.AreEqual(map[panel.id], copy.First(o => o.trigger != null).trigger.actions[0].Str("what"));
            Assert.AreEqual(map[door.id], copy.First(o => o.shape != null).parent);
        }

        [Test]
        public void ShapesAreClosedAndFaceOutwards()
        {
            foreach (var s in ShapeLibrary.All)
            {
                Assert.AreEqual(s.Mesh.v.Count, s.Mesh.n.Count, s.name);
                Assert.Greater(s.Mesh.SignedVolume(), 0, s.name);
                foreach (var v in s.Mesh.v) Assert.LessOrEqual(Mathf.Max(Mathf.Abs(v.x), Mathf.Max(Mathf.Abs(v.y), Mathf.Abs(v.z))), 0.501f, s.name + " sticks out of its box");
                // In a closed mesh every edge is walked once each way.
                var edges = new System.Collections.Generic.Dictionary<string, int>();
                // Rounded a little off centre, or a neat position such as 0.4375 could fall either way.
                int Near(float f) => Mathf.RoundToInt(f * 5000 + 0.13f);
                string At(int i) { var v = s.Mesh.v[s.Mesh.t[i]]; return $"{Near(v.x)},{Near(v.y)},{Near(v.z)}"; }
                for (int i = 0; i < s.Mesh.t.Count; i++)
                {
                    string a = At(i), b = At(i % 3 == 2 ? i - 2 : i + 1);
                    if (a == b) continue;
                    bool ab = string.CompareOrdinal(a, b) < 0; string key = ab ? a + "|" + b : b + "|" + a;
                    edges.TryGetValue(key, out int n); edges[key] = n + (ab ? 1 : -1);
                }
                Assert.AreEqual(0, edges.Values.Count(n => n != 0), s.name + " has a hole");
            }
        }

        [Test]
        public void NamesInTheAddPanelAreUnique()
        {
            CollectionAssert.AllItemsAreUnique(ShapeLibrary.All.Select(s => s.name));
            CollectionAssert.AllItemsAreUnique(SetPieces.All.Select(p => p.name));
            // One heading for each section, and what goes with smoking is among the props.
            var l = Palette.Entries("Set pieces", StoryFactory.Blank()); Assert.AreEqual(SetPieces.All.Count, l.Count);
            CollectionAssert.AllItemsAreUnique(l.Where((e, i) => i == 0 || l[i - 1].group != e.group).Select(e => e.group));
            foreach (var n in new[] { "Crate", "Cigarette", "Lighter", "Ashtray", "Cigarette machine" }) Assert.AreEqual("Props", l.Find(e => e.name == n).group, n);
        }

        [Test]
        public void SetPiecesBuildOnTheGround()
        {
            var wrong = new System.Collections.Generic.List<string>();
            foreach (var p in SetPieces.All)
            {
                var parts = p.build();
                Assert.IsNotEmpty(parts, p.name);
                foreach (var o in parts.Skip(1)) Assert.IsTrue(parts.Exists(x => x.id == o.parent), p.name + ": " + o.name + " isn't attached");
                float low = float.MaxValue;
                foreach (var o in parts.Where(o => o.shape != null))
                {
                    Assert.IsTrue(ShapeLibrary.Exists(o.shape.shape), p.name + " uses an unknown shape: " + o.shape.shape);
                    var at = Xf.World(parts, o);
                    foreach (var v in ShapeLibrary.Get(o.shape.shape).Mesh.v) low = Mathf.Min(low, (at.pos + at.rot * Vector3.Scale(v, at.scale)).y);
                }
                if (low < -0.35f || low > 0.02f) wrong.Add(p.name + " " + low.ToString("0.00"));
            }
            Assert.IsEmpty(wrong, "Floating or buried: " + string.Join(", ", wrong));
        }

        [Test]
        public void EveryPlaceMakesASceneYouCanPlay()
        {
            Assert.IsNotEmpty(SetPieces.Places);
            foreach (var p in SetPieces.Places)
            {
                var m = new EditorModel(StoryFactory.Blank());
                var sc = m.AddScene("Somewhere", p.piece); m.story.startScene = sc.id;
                CollectionAssert.AllItemsAreUnique(sc.objects.Select(o => o.id), p.piece);
                Assert.Less(sc.objects.Count, 650, p.piece + " is heavy");
                foreach (var o in sc.objects) Assert.IsTrue(o.parent.Length == 0 || sc.Find(o.parent) != null, p.piece + ": " + o.name + " isn't attached");
                Assert.IsEmpty(StoryValidator.Check(m.story).Where(i => i.level != IssueLevel.Tip).Select(i => i.message), p.piece);
                Assert.AreEqual(sc.objects.Count, StoryJson.Clone(m.story).Scene(sc.id).objects.Count, p.piece);
                // The player starts on a floor, not in it or above it.
                var start = sc.objects.Find(o => o.marker != null).pos; float floor = 0;
                foreach (var o in sc.objects.Where(o => o.shape != null && o.shape.solid))
                {
                    var at = Xf.World(sc.objects, o); var mesh = ShapeLibrary.Get(o.shape.shape).Mesh;
                    var v = mesh.v.ConvertAll(at.Point);
                    if (start.x < v.Min(q => q.x) || start.x > v.Max(q => q.x) || start.z < v.Min(q => q.z) || start.z > v.Max(q => q.z)) continue;
                    float top = v.Max(q => q.y); if (top < start.y + 0.3f) floor = Mathf.Max(floor, top);
                }
                Assert.AreEqual(floor, start.y, 0.05f, p.piece + " starts off the floor");
            }
        }

        [Test]
        public void CigarettesGlowAndSmokeOnlyWhenTheySayTheyDo()
        {
            foreach (var (name, glows, smokes) in new[] { ("Cigarette", false, false), ("Lit cigarette", true, false), ("Lit cigarette with smoke", true, true), ("Cigarette just put out", false, true), ("Cigarette butt", false, false), ("Ashtray", false, false), ("Ashtray with lit cigarette", true, true), ("Lit cigar with smoke", true, true) })
            {
                var parts = SetPieces.All.Find(p => p.name == name).build();
                Assert.AreEqual(glows, parts.Exists(o => o.shape != null && o.shape.surface.glow > 0), name + " glows"); Assert.AreEqual(smokes, parts.Exists(o => o.effect != null && o.effect.effect == "Thin smoke"), name + " smokes");
            }
        }

        [Test]
        public void HauntedHouseCanBeWalkedThrough()
        {
            var sc = StoryFactory.Horror().StartScene; Assert.AreEqual("Storm", sc.env.weather);
            var boxes = Solids(sc.objects.FindAll(o => o.shape == null || o.shape.shape != "Door frame"));      // those are open in the middle; the walls beside them count
            // Up the path, then into every room, and round the back from the nursery to the bedroom.
            foreach (var way in new[] {
                new[] { (0f, 21.6f), (0, 6.2f), (0.25f, 5.2f), (0.25f, 3), (0, 0) }, new[] { (0f, 4.4f), (-3, 4.4f), (-4.9f, 2.7f), (-7.3f, 2.1f), (-7.3f, 0) }, new[] { (0f, 4.4f), (3.3f, 4.6f), (3.4f, 2.4f), (7.3f, 2.2f), (7.3f, 0) },
                new[] { (0f, 0f), (-5.6f, 0), (-5.6f, -4), (-7.3f, -4.3f) }, new[] { (0f, 0f), (-1.6f, 0), (-1.6f, -4.7f) }, new[] { (0f, 0f), (2.3f, 0), (2.3f, -5.1f), (5.2f, -5.1f), (6.2f, -4.6f), (6.7f, -2.6f), (6.7f, 0) } }) Walks(boxes, way, 0.3f);
            // She walks the same rooms.
            var she = sc.objects.Find(o => o.name == "The pale woman"); var steps = she.actor.patrol.ConvertAll(id => sc.Find(id).pos); Assert.AreEqual(11, steps.Count);
            foreach (var at in steps) Walks(boxes, new[] { (at.x, at.z), (at.x, at.z) }, 0.3f);
        }

        static List<(string name, Vector3 min, Vector3 max)> Solids(List<SceneObject> objects) => objects.Where(o => o.shape != null && o.shape.solid).Select(o =>
        {
            var at = Xf.World(objects, o); var v = ShapeLibrary.Get(o.shape.shape).Mesh.v.ConvertAll(at.Point);
            return (o.name, new Vector3(v.Min(q => q.x), v.Min(q => q.y), v.Min(q => q.z)), new Vector3(v.Max(q => q.x), v.Max(q => q.y), v.Max(q => q.z)));
        }).ToList();

        /// <summary>Nothing solid between knee and head height along a path.</summary>
        static void Walks(List<(string name, Vector3 min, Vector3 max)> boxes, (float x, float z)[] way, float wide)
        {
            for (int i = 0; i + 1 < way.Length; i++) for (float t = 0; t <= 1; t += 0.02f)
            {
                float x = Mathf.Lerp(way[i].x, way[i + 1].x, t), z = Mathf.Lerp(way[i].z, way[i + 1].z, t);
                var hit = boxes.Find(b => b.max.y > 0.5f && b.min.y < 1.9f && x > b.min.x - wide && x < b.max.x + wide && z > b.min.z - wide && z < b.max.z + wide);
                Assert.IsNull(hit.name, "Blocked at " + x + ", " + z + " by " + hit.name);
            }
        }

        [Test]
        public void NeonStreetHasRoomsAndTraffic()
        {
            var m = new EditorModel(StoryFactory.Blank()); var sc = m.AddScene("City", "Neon street"); int cast = m.story.characters.Count;
            Assert.AreEqual("Rain", sc.env.weather);
            Assert.IsFalse(sc.objects.Exists(o => o.actor != null && Smoking.Is(o.actor.anim)), "Nobody smokes here");
            var boxes = sc.objects.Where(o => o.shape != null && o.shape.solid).Select(o => { var at = Xf.World(sc.objects, o); var v = ShapeLibrary.Get(o.shape.shape).Mesh.v.ConvertAll(at.Point); return (o.name, min: new Vector3(v.Min(q => q.x), v.Min(q => q.y), v.Min(q => q.z)), max: new Vector3(v.Max(q => q.x), v.Max(q => q.y), v.Max(q => q.z))); }).ToList();
            // From the start into every room, and into the bar from the alley.
            foreach (var way in new[] { new[] { (0f, -6.4f), (0, 5), (-13.4f, 5.4f), (-13.4f, 9.6f), (-13.4f, 12.2f) }, new[] { (0f, 5f), (-7, 6), (-7, 13.6f) }, new[] { (0f, 5f), (5.2f, 6), (5.2f, 9) }, new[] { (0f, 5f), (0.7f, 8), (0.7f, 12.8f), (4, 12.8f) }, new[] { (0f, -6.4f), (-5, -6.4f), (-5, -10.4f) } })
                for (int i = 0; i + 1 < way.Length; i++) for (float t = 0; t <= 1; t += 0.02f)
                {
                    var at = new Vector3(Mathf.Lerp(way[i].Item1, way[i + 1].Item1, t), Walk, Mathf.Lerp(way[i].Item2, way[i + 1].Item2, t));
                    var hit = boxes.Find(b => b.max.y > Walk + 0.35f && b.min.y < Walk + 1.8f && at.x > b.min.x - 0.28f && at.x < b.max.x + 0.28f && at.z > b.min.z - 0.28f && at.z < b.max.z + 0.28f && !b.name.StartsWith("Tyre"));
                    Assert.IsNull(hit.name, "Blocked at " + at + " by " + hit.name);
                }
            var cars = sc.objects.Where(o => PropMoves.Alone(o) != null && o.name.StartsWith("Car")).ToList(); Assert.AreEqual(4, cars.Count);
            foreach (var c in cars) { var was = c.pos; var ahead = MathX.Euler(c.rot) * Vector3.forward; if (was.y < 1) Assert.Greater(ahead.x * -was.z, 0, "Drives on the right"); PropMoves.Settle(c); PropMoves.Tick(c, 0.01f); Assert.Less((c.pos - was).magnitude, 1.5f, "Starts where it stands"); PropMoves.Tick(c, 1); Assert.Greater(Vector3.Dot(c.pos - was, ahead), 8, "Drives forwards"); }
            // Adding it again doesn't bring the same people twice.
            m.AddScene("City 2", "Neon street"); Assert.AreEqual(cast, m.story.characters.Count);
        }
        const float Walk = 0.16f;

        [Test]
        public void NeonStreetCanBeDrivenFromEndToEnd()
        {
            var o = StoryFactory.NewScene("City", "Neon street").objects;
            var roads = o.Where(x => x.name == "Road" && x.shape.solid).Select(x => (at: Xf.World(o, x).pos, half: x.scale * 0.5f)).ToList();
            foreach (float z in new[] { -1.7f, 1.7f }) for (float x = -200; x <= 200; x++) Assert.IsTrue(roads.Exists(r => Mathf.Abs(x - r.at.x) <= r.half.x && Mathf.Abs(z - r.at.z) <= r.half.z && Mathf.Abs(r.at.y + r.half.y - 0.06f) < 0.01f), "No road at " + x);
            Assert.IsTrue(o.Exists(x => x.drive != null && PropMoves.Alone(x) == null && x.pos.y < 1), "A parked car to take");
            // Pathfinding covers everything solid, so the far side of the city stays out of it.
            Assert.Less(o.Where(x => x.shape != null && x.shape.solid).Max(x => Mathf.Abs(Xf.World(o, x).pos.z)), 25);
        }

        [Test]
        public void EveryBuildingInTheNeonStreetHasARoof()
        {
            var o = StoryFactory.NewScene("City", "Neon street").objects; int tops = 0;
            // Lit windows go round a building, never across the top of it.
            foreach (var x in o.Where(x => x.shape != null && x.shape.surface.pattern == "Window lights" && x.scale.y > 5))
            {
                var m = ShapeLibrary.Get(x.shape.shape).Fitted(x.scale, x.shape.surface.pattern, x.shape.surface.tiling); tops++;
                for (int i = 0; i < m.t.Count; i += 3)
                {
                    var n = Vector3.Cross(m.v[m.t[i + 1]] - m.v[m.t[i]], m.v[m.t[i + 2]] - m.v[m.t[i]]).normalized;
                    if (n.y > 0.9f) for (int k = 0; k < 3; k++) Assert.AreEqual(Vector2.zero, m.uv[m.t[i + k]], x.name);
                }
                // Those along the street also have a deck, a low wall and things standing on it.
                if (x.name != "Floors above the roof") continue;
                float top = x.pos.y + x.scale.y / 2; bool Over(SceneObject y) => Mathf.Abs(y.pos.x - x.pos.x) < 0.1f && y.pos.y + y.scale.y / 2 > top && Mathf.Abs(y.pos.z - x.pos.z) < 1 && y.scale.x > x.scale.x * 0.8f;
                Assert.IsTrue(o.Exists(y => y.name == "Roof and ledges" && Over(y)) && o.Exists(y => y.name == "Rooftop units" && Over(y)), "Bare at " + x.pos);
            }
            Assert.Greater(tops, 40);
            foreach (var x in o.Where(x => x.name == "Back of a building")) Assert.IsTrue(o.Exists(y => y.name == "Back roof" && Mathf.Abs(y.pos.x - x.pos.x) < 0.1f));
        }

        [Test]
        public void LeaningSmokersTouchTheWallAndHoldTheirElbow()
        {
            foreach (var d in new[] { ReadyPeople.Find("@person:Nyx"), CharacterCatalog.BaseMale(), CharacterCatalog.BaseFemale() })
            {
                var m = CharacterBuilder.Build(d, 2); var pose = new BodyPose(); var fingers = CharacterBuilder.Fingers(d);
                foreach (float t in new[] { 0f, 3.2f, 7.5f })
                {
                    PoseLibrary.Evaluate(Smoking.Leaning, t, 0, pose); var pos = new Vector3[Skeleton.Count]; var rot = new Quaternion[Skeleton.Count];
                    for (int i = 0; i < pos.Length; i++)
                    {
                        int p = Skeleton.Parent[i]; var turn = MathX.Euler(pose.rot[i]);
                        rot[i] = p < 0 ? turn : rot[p] * turn; pos[i] = p < 0 ? m.bindPos[0] + pose.hips * m.hipHeight : pos[p] + rot[p] * (MathX.Inverse(m.bindRot[p]) * (m.bindPos[i] - m.bindPos[p]));
                    }
                    Vector3 At(Bone b) => pos[(int)b] * m.scale;
                    // The wall is 30 cm behind them. One foot is flat on it with the knee out in front, the other stands on the floor away from it.
                    Assert.That(At(Bone.UpperArmR).z, Is.InRange(-0.27f, -0.12f), "Shoulders"); Assert.That(At(Bone.FootR).z, Is.InRange(-0.28f, -0.14f), "Raised foot"); Assert.That(At(Bone.FootR).y, Is.InRange(0.3f, 0.5f)); Assert.Greater(At(Bone.CalfR).z, 0.1f, "Knee");
                    Assert.Less((rot[(int)Bone.FootR] * Vector3.down).z, -0.9f, "The sole is on the wall"); Assert.Greater(At(Bone.FootL).z, -0.05f); Assert.AreEqual(m.bindPos[(int)Bone.FootL].y * m.scale, At(Bone.FootL).y, 0.02f, "On the floor");
                    float upper = (m.bindPos[(int)Bone.ForearmR] - m.bindPos[(int)Bone.UpperArmR]).magnitude, lower = (m.bindPos[(int)Bone.HandR] - m.bindPos[(int)Bone.ForearmR]).magnitude; var f = m.face; var head = rot[(int)Bone.Head];
                    Smoking.Hand(Smoking.Leaning, t, pos[(int)Bone.UpperArmR], pos[(int)Bone.Head] + head * (new Vector3(0, f.mouthY, f.Z(0, f.mouthY)) * f.scale), head, (upper + lower) / 0.515f, fingers, out var wrist, out _, out var to); var right = ArmReach.Solve(pos[(int)Bone.UpperArmR], wrist, to, upper, lower);
                    Smoking.Cradle(right.elbow, (upper + lower) / 0.515f, out wrist, out _, out to); var left = ArmReach.Solve(pos[(int)Bone.UpperArmL], wrist, to, upper, lower);
                    Assert.Less((left.wrist - right.elbow).magnitude * m.scale, 0.15f, "The other hand is at the elbow"); Assert.Less(left.elbow.x, left.wrist.x, "Across the waist"); Assert.Greater(left.wrist.z, pos[(int)Bone.Hips].z + 0.12f, "In front of the body");
                }
            }
        }

        [Test]
        public void SmokersBringTheCigaretteToTheirLips()
        {
            foreach (var (body, size, arms) in new[] { ("Female", 0f, 0f), ("Male", 0, 0), ("Male", 1, 1), ("Female", -1, -1) })
            {
                var d = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale(); d.sliders["height"] = size; d.sliders["armLength"] = arms;
                var m = CharacterBuilder.Build(d, 2); var f = m.face; Vector3 r = m.bindPos[(int)Bone.UpperArmR]; float upper = (m.bindPos[(int)Bone.ForearmR] - r).magnitude, lower = (m.bindPos[(int)Bone.HandR] - m.bindPos[(int)Bone.ForearmR]).magnitude;
                var lips = m.bindPos[(int)Bone.Head] + new Vector3(0, f.mouthY, f.Z(0, f.mouthY)) * f.scale; var fingers = CharacterBuilder.Fingers(d);
                foreach (var anim in new[] { Smoking.Standing, Smoking.Leaning }) foreach (var (t, near) in new[] { (0f, false), (3.2f, true), (7.5f, false), (3.2f + Smoking.Round, true) })
                {
                    Smoking.Hand(anim, t, r, lips, Quaternion.identity, (upper + lower) / 0.515f, fingers, out var wrist, out var hand, out var elbow);
                    var b = ArmReach.Solve(r, wrist, elbow, upper, lower); float off = (b.wrist + hand * fingers - lips).magnitude;
                    if (near) Assert.Less(off, 0.02f, anim + " " + body); else Assert.Greater(off, 0.15f, anim + " " + body);
                    Assert.Less((b.wrist - wrist).magnitude, 0.02f, anim + " out of reach");
                }
            }
            int blows = 0; for (float t = 0; t < Smoking.Round * 3; t += 0.02f) if (Smoking.Blows(t, t + 0.02f)) blows++;
            Assert.AreEqual(3, blows);
        }

        [Test]
        public void ForestPathIsClearFromTheStartToTheCabin()
        {
            var sc = StoryFactory.NewScene("Woods", "Forest"); var way = sc.objects.Where(o => o.name == "Path").Select(o => o.pos).Where(p => p.z < 16).ToList(); Assert.Greater(way.Count, 5);
            var boxes = sc.objects.Where(o => o.shape != null && o.shape.solid).Select(o => { var at = Xf.World(sc.objects, o); var v = ShapeLibrary.Get(o.shape.shape).Mesh.v.ConvertAll(at.Point); return (o.name, min: new Vector3(v.Min(q => q.x), v.Min(q => q.y), v.Min(q => q.z)), max: new Vector3(v.Max(q => q.x), v.Max(q => q.y), v.Max(q => q.z))); }).ToList();
            for (int i = 0; i + 1 < way.Count; i++) for (float t = 0; t <= 1; t += 0.05f)
            {
                var at = Vector3.Lerp(way[i], way[i + 1], t); var hit = boxes.Find(b => b.max.y > 1.4f && b.min.y < 2.4f && at.x > b.min.x - 0.35f && at.x < b.max.x + 0.35f && at.z > b.min.z - 0.35f && at.z < b.max.z + 0.35f);
                Assert.IsNull(hit.name, "Blocked at " + at + " by " + hit.name);
            }
        }

        [Test]
        public void SpaceIsBlackAndStarryAtNoon()
        {
            var env = StoryFactory.NewScene("Out there", "Moon base").env;
            var s = SkyLight.At(12, env, SkyLight.Overcast("Storm"), 0);
            Assert.AreEqual(1, s.stars); Assert.AreEqual(0, s.clouds); Assert.Less(s.zenith.maxColorComponent, 0.05f); Assert.Greater(s.intensity, 1);
            Assert.Less(env.gravity, 1); CollectionAssert.Contains(SkyLight.Planets, env.planet);
            // Stories from before there was a space sky open as they were.
            var old = StoryJson.FromJson<EnvironmentDef>("{\"time\":12}");
            Assert.AreEqual("Normal", old.sky); Assert.AreEqual(1, old.gravity); Assert.AreEqual(0, SkyLight.At(12, old, 0, 0).stars);
        }

        [Test]
        public void PenthouseIsHighAboveTheCityInAStorm()
        {
            var sc = StoryFactory.NewScene("Up there", "Penthouse");
            Assert.AreEqual("Storm", sc.env.weather); Assert.IsFalse(sc.env.ground);
            // The building underneath ends where the floor begins, and nothing far away can be bumped into.
            var tower = sc.objects.Find(o => o.name == "High-rise"); float top = float.MinValue;
            foreach (var o in sc.objects.Where(o => o.parent == tower.id && o.shape != null)) { var at = Xf.World(sc.objects, o); foreach (var v in ShapeLibrary.Get(o.shape.shape).Mesh.v) top = Mathf.Max(top, at.Point(v).y); }
            Assert.AreEqual(0, top, 0.05f);
            var city = sc.objects.Find(o => o.name == "City skyline"); Assert.Less(city.pos.y, -60);
            Assert.IsFalse(sc.objects.Exists(o => o.parent == city.id && o.shape != null && o.shape.solid));
        }

        [Test]
        public void OnlyRaindropsAndSoftSpotsAreSeeThrough()
        {
            foreach (var n in TextureGen.Names) { var px = TextureGen.Make(n).albedo; Assert.AreEqual(n == "Raindrops" || n == "Soft spot", System.Array.Exists(px, c => c.a < 250), n); }
            // Most of a tower is dark, with some windows lit.
            var t = TextureGen.Make("Window lights").albedo; float lit = t.Count(c => c.r > 110) / (float)t.Length;
            Assert.Greater(lit, 0.05f); Assert.Less(lit, 0.3f);
        }

        [Test]
        public void SpaceSuitGoesOnOnce([Values("Male", "Female")] string body)
        {
            var c = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale();
            CharacterCatalog.SpaceSuit(c); int parts = c.parts.Count; CharacterCatalog.SpaceSuit(c);
            Assert.AreEqual(parts, c.parts.Count);
            foreach (var p in c.parts) { Assert.IsTrue(ShapeLibrary.Exists(p.shape), p.name); Assert.IsTrue(System.Array.Exists(Skeleton.Labels, l => l.label == p.bone), p.name); }
            Assert.IsTrue(CharacterBuilder.Build(c, 3f).parts.Exists(p => p.name == "Hat"));
            CharacterCatalog.Undress(c); Assert.IsEmpty(c.parts);
        }

        [Test]
        public void AnEmptySceneHasOnlyTheStart()
        {
            Assert.AreEqual(1, StoryFactory.NewScene("Nothing", null).objects.Count);
            Assert.AreEqual(1, StoryFactory.NewScene("Nothing", "No such place").objects.Count);
        }

        [Test]
        public void BothBaseCharactersBuildAtEveryExtreme([Values("Male", "Female")] string body, [Values(-1f, 0f, 1f)] float amount, [Values(false, true)] bool bare)
        {
            var c = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale();
            foreach (var s in CharacterCatalog.Sliders) c.sliders[s.key] = amount;
            if (bare) CharacterCatalog.Undress(c);
            var model = CharacterBuilder.Build(c, 3f);
            Assert.That(model.height, Is.InRange(1f, 2.6f));
            foreach (var p in model.parts)
            {
                Assert.AreEqual(p.mesh.v.Count, p.mesh.n.Count);
                Assert.IsTrue(p.mesh.v.TrueForAll(v => !float.IsNaN(v.x + v.y + v.z) && v.magnitude < 5f), p.name);
            }
        }

        [Test]
        public void LimbsStaySmoothAtEveryProportion([Values(-1f, 0f, 1f)] float size, [Values("build", "muscle", "armSize", "legSize")] string slider)
        {
            var c = CharacterCatalog.BaseMale();
            CharacterCatalog.Undress(c); c.sliders[slider] = size;
            var m = CharacterBuilder.Build(c).parts.Find(p => p.name == "Body").mesh;
            // How far each triangle edge cuts below the curve its normals describe. Bumps show up long before 2 mm.
            var gaps = new System.Collections.Generic.List<float>();
            for (int i = 0; i < m.t.Count; i++)
            {
                int a = m.t[i], b = m.t[i % 3 == 2 ? i - 2 : i + 1];
                gaps.Add(Mathf.Abs(Vector3.Dot(m.v[b] - m.v[a], m.n[b] - m.n[a])) / 8);
            }
            gaps.Sort();
            Assert.Less(gaps[(int)(gaps.Count * 0.99f)], 0.0015f);
        }

        [Test]
        public void BodiesHaveHumanProportions([Values("Male", "Female")] string body)
        {
            var c = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale(); CharacterCatalog.Undress(c); c.styles["hair"] = "Bald";
            var m = CharacterBuilder.Build(c); Vector3 At(Bone b) => m.bindPos[(int)b]; var skin = m.parts.Where(p => p.slot == "skin").SelectMany(p => p.mesh.v).ToList();
            float top = skin.Max(v => v.y), head = m.face.scale * 0.2275f, tall = top - skin.Min(v => v.y);
            Assert.That(tall / head, Is.InRange(7f, 8f), "heads tall");
            Assert.That(At(Bone.ThighR).y / top, Is.InRange(0.48f, 0.55f), "legs are about half of the height");
            float arm = (At(Bone.ForearmR) - At(Bone.UpperArmR)).magnitude + (At(Bone.HandR) - At(Bone.ForearmR)).magnitude, tips = At(Bone.UpperArmR).y - arm - 0.18f;
            Assert.That(tips, Is.InRange((At(Bone.ThighR).y + 3 * At(Bone.CalfR).y) / 4, At(Bone.ThighR).y), "fingertips reach the thigh");
            Assert.That(m.face.eye.y / 0.2275f, Is.InRange(0.42f, 0.52f), "eyes halfway up the head");
            // Both sides match, and nothing is left open.
            Assert.AreEqual(skin.Max(v => v.x), -skin.Min(v => v.x), 0.004f);
            foreach (var p in m.parts) Assert.IsTrue(p.mesh.n.TrueForAll(n => Mathf.Abs(n.magnitude - 1) < 0.01f), p.name);
        }

        [Test]
        public void HerOutlineFollowsTheAnatomicalFigure()
        {
            var c = CharacterCatalog.BaseFemale(); CharacterCatalog.Undress(c); c.styles["hair"] = "Bald";
            var m = CharacterBuilder.Build(c); var skin = m.parts.Where(p => p.slot == "skin").SelectMany(p => p.mesh.v).ToList(); float tall = skin.Max(v => v.y);
            // Half the width at a height, both as a share of how tall the figure is.
            foreach (var (name, at, half) in new[] { ("neck", 0.862f, 0.030f), ("ribs", 0.690f, 0.076f), ("waist", 0.636f, 0.067f), ("top of the hips", 0.585f, 0.085f), ("hips", 0.480f, 0.105f), ("calf", 0.190f, 0.089f) })
            {
                float wide = skin.Where(v => Mathf.Abs(v.y / tall - at) < 0.004f && Mathf.Abs(v.x) < tall * 0.125f).Max(v => v.x) / tall;
                Assert.AreEqual(half, wide, 0.006f, name);
            }
        }

        [Test]
        public void EyesOpenAndCloseWithoutGaps([Values("Male", "Female")] string body, [Values(-1f, 0f, 1f)] float size)
        {
            var c = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale(); c.sliders["eyeSize"] = size; c.styles["hair"] = "Bald";
            var m = CharacterBuilder.Build(c, 1f); var f = m.face; var head = m.parts.Find(p => p.name == "Head").mesh; var at = m.bindPos[(int)Bone.Head] + f.eye * f.scale; float r = f.eyeR * f.scale;
            // The skin stays behind the eyeball where the lids part, and in front of it right above and below.
            Assert.IsFalse(head.v.Any(v => { var q = v - at; return q.z > 0 && Mathf.Abs(q.x) < r * 0.6f && Mathf.Abs(q.y) < r * 0.2f && q.magnitude > r * 1.03f && q.magnitude < r * 1.5f; }), "Skin over the eye");
            Assert.IsTrue(head.v.Any(v => { var q = v - at; return q.z > 0 && Mathf.Abs(q.x) < r * 0.4f && q.y > r * 0.72f && q.y < r * 1.0f && q.magnitude > r * 1.07f; }), "No upper lid");
            foreach (var (open, seen) in new[] { (1f, true), (0f, false) })
            {
                bool Covers(string group, float up)
                {
                    var look = MathX.Inverse(FaceMeshes.LidRotation(f, group, open)) * new Vector3(0, Mathf.Sin(up * MathX.Deg), Mathf.Cos(up * MathX.Deg)); return look.z > -0.01f;      // each lid is half a ball
                }
                bool any = false; for (float up = -30; up <= 30; up += 2) any |= !Covers("upper", up) && !Covers("lower", up);
                Assert.AreEqual(seen, any, open > 0 ? "Eye should be open" : "Eye should be shut");
            }
        }

        [Test]
        public void ClothesCanAllComeOff()
        {
            var c = CharacterCatalog.BaseFemale();
            CharacterCatalog.Undress(c);
            var names = CharacterBuilder.Build(c, 3f).parts.ConvertAll(p => p.name);
            CollectionAssert.AreEquivalent(new[] { "Body", "Head", "Hands", "Hair" }, names);
        }
    }
}
