using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace StoryMaker.Tests
{
    public sealed class FightTests
    {
        Story story; StoryScene scene; SceneObject guard; VariableDef flag; FakeHost host;
        StoryRunner Run => host.runner;

        [SetUp]
        public void MakeStory()
        {
            story = StoryFactory.Blank(); scene = story.scenes[0];
            guard = Palette.NewPerson(story.characters[1]); guard.name = "Guard"; guard.actor.health = 80; scene.objects.Add(guard);
            story.variables.Add(flag = new VariableDef { name = "count", type = VarType.Number, value = "0" });
        }

        void Play() { host = new FakeHost(story); Run.EnterScene(scene); host.Run(0.1f); }
        /// <summary>Adds a trigger that counts how often it runs.</summary>
        SceneObject Count(TriggerWhen when, TriggerActivator who = TriggerActivator.Player)
        {
            var t = Make.Trigger("Count " + when, when, Vector3.zero, Vector3.one, Make.Do("set", "var", flag.id, "op", "+", "value", "1"));
            t.trigger.once = false; t.trigger.cooldown = 0; t.trigger.activator = who; t.trigger.activatorId = guard.id;
            scene.objects.Add(t);
            return t;
        }
        int Counted { get { host.Run(0.2f); return (int)Val.Num(Run.vars[flag.id]); } }

        [Test]
        public void LosingAllHealthDefeats()
        {
            var hurt = Count(TriggerWhen.Hurt, TriggerActivator.SpecificCharacter); hurt.trigger.actions[0].args["value"] = "1";
            var down = Count(TriggerWhen.Defeated, TriggerActivator.AnyCharacter); down.trigger.actions[0].args["value"] = "10";
            Play();
            Assert.AreEqual(30, Run.Hurt(guard.id, 30, ActionCatalog.Player), 1e-3f);
            Assert.AreEqual(50, Run.Life(guard.id).health, 1e-3f); Assert.AreEqual(1, Counted);
            Run.Hurt(guard.id, 500, ActionCatalog.Player);
            Assert.IsTrue(Run.IsDown(guard.id)); Assert.AreEqual(0, Run.Life(guard.id).health, 1e-3f); Assert.GreaterOrEqual(Counted, 11);
            Assert.AreEqual(0, Run.Hurt(guard.id, 5, ActionCatalog.Player), 1e-3f, "already down");
            Run.Revive(guard.id, 0.5f);
            Assert.IsFalse(Run.IsDown(guard.id)); Assert.AreEqual(40, Run.Life(guard.id).health, 1e-3f);
        }

        [Test]
        public void SafePeopleAreOnlyHurtBySteps()
        {
            guard.actor.safe = true;
            Play();
            Assert.AreEqual(0, Run.Hurt(guard.id, 30, ActionCatalog.Player), 1e-3f); Assert.AreEqual(80, Run.Life(guard.id).health, 1e-3f);
            Run.Begin(new System.Collections.Generic.List<StoryAction> { Make.Do("hurt", "who", guard.id, "amount", "30") }, new FlowContext()); host.Run(0.2f);
            Assert.AreEqual(50, Run.Life(guard.id).health, 1e-3f);
        }

        [Test]
        public void ConditionsLookAtTheFight()
        {
            var gun = Weapons.ItemFor(story, "Pistol"); guard.actor.fight = "Attack on sight";
            Play();
            bool Check(CondKind k, string target, string value, CondOp op = CondOp.Equals) => Run.Check(new System.Collections.Generic.List<Condition> { new Condition { kind = k, target = target, op = op, value = value } }, false);
            Assert.IsTrue(Check(CondKind.Holding, "", "no")); Assert.IsFalse(Check(CondKind.Defeated, Fighting.Enemies, "yes")); Assert.IsTrue(Check(CondKind.Health, guard.id, "80", CondOp.GreaterOrEqual));
            Run.Equip(ActionCatalog.Player, gun.id); Run.Hurt(guard.id, 80, ActionCatalog.Player);
            Assert.IsTrue(Check(CondKind.Holding, gun.id, "yes")); Assert.IsTrue(Check(CondKind.Holding, "", "yes")); Assert.AreEqual(1, Run.Count(gun.id));
            Assert.IsTrue(Check(CondKind.Defeated, guard.id, "yes")); Assert.IsTrue(Check(CondKind.Defeated, Fighting.Enemies, "yes")); Assert.IsTrue(Check(CondKind.Health, guard.id, "1", CondOp.Less));
        }

        [Test]
        public void HitsAndAttacksSetOffTriggers()
        {
            var hit = Count(TriggerWhen.AreaHit); Count(TriggerWhen.Attacks);
            Play();
            Assert.IsTrue(Run.AreaHit(hit.id, ActionCatalog.Player)); Assert.AreEqual(1, Counted);
            Assert.IsFalse(Run.AreaHit(hit.id, guard.id), "only the player counts here"); Run.Attacked(ActionCatalog.Player); Assert.AreEqual(2, Counted);
        }

        [Test]
        public void ACheckpointBringsEverythingBack()
        {
            var gun = Weapons.ItemFor(story, "Rifle"); story.player.weapon = gun.id;
            Play();
            Run.Hurt(guard.id, 30, ActionCatalog.Player); Run.Hurt(ActionCatalog.Player, 20, guard.id);
            var save = Run.Save(); var then = StoryJson.Clone(story);
            Run.Hurt(guard.id, 50, ActionCatalog.Player); Run.Equip(ActionCatalog.Player, ""); Run.Hurt(ActionCatalog.Player, 999, guard.id);
            Assert.IsTrue(Run.PlayerDown);
            var again = new FakeHost(then); again.runner.Restore(save); again.runner.EnterScene(then.scenes[0], true); again.Run(0.2f);
            Assert.IsFalse(again.runner.PlayerDown); Assert.AreEqual(80, again.runner.Life(ActionCatalog.Player).health, 1e-3f); Assert.AreEqual(50, again.runner.Life(guard.id).health, 1e-3f);
            Assert.AreEqual(gun.id, again.runner.Holding(ActionCatalog.Player)?.id);
        }

        [Test]
        public void EveryWeaponHasALookThatCanBeHeld()
        {
            Assert.AreEqual(Weapons.All.Count, SetPieces.All.Count(p => p.category == Weapons.Category));
            foreach (var k in Weapons.All)
            {
                var item = Weapons.NewWeapon(k.name);
                var parts = Weapons.Parts(item.weapon, story);
                Assert.IsNotNull(parts, k.name); Assert.AreSame(k, Weapons.KindOf(item.weapon, story)); Assert.Greater(Weapons.PerSecond(item.weapon), 0, k.name);
                Vector3 lo = Vector3.one * 99, hi = -lo;
                foreach (var o in parts) if (o.shape != null) foreach (var v in ShapeLibrary.Get(o.shape.shape).Mesh.v) { var p = Xf.World(parts, o).Point(v); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                foreach (var p in new[] { k.grip, k.muzzle }) { Assert.LessOrEqual(p.x, hi.x + 0.06f, k.name); Assert.GreaterOrEqual(p.x, lo.x - 0.06f, k.name); Assert.LessOrEqual(p.y, hi.y + 0.06f, k.name); Assert.GreaterOrEqual(p.y, lo.y - 0.06f, k.name); }
            }
        }

        [Test]
        public void ThingsFromTheAddPanelAreReadyToUse()
        {
            var m = new EditorModel(story);
            foreach (var tab in Palette.Tabs) foreach (var e in Palette.Entries(tab, story))
                if (e.group == "Weapons to pick up" || e.group == "Combat" || e.group == "Fights" || e.group.StartsWith("Fighters")) m.Add(e.build());
            StringAssert.DoesNotContain(Weapons.NewItem, StoryJson.ToJson(story));
            Assert.AreEqual(Weapons.All.Count, story.items.Count(i => i.weapon != null));
            // Only the ones that ask the author to pick something may complain.
            foreach (var i in StoryValidator.Check(story).Where(i => i.level == IssueLevel.Error)) { var o = m.scene.Find(i.objectId); Assert.IsTrue(new[] { "Can be shot", "Ambush", "Boss fight" }.Any(o.name.StartsWith), i.message); }
        }

        [Test]
        public void OwnBuildsCanBeWeapons()
        {
            var root = Make.Group("Club"); var a = Make.Shape("Cylinder", new Vector3(0.4f, 0, 0), new Vector3(0.05f, 0.8f, 0.05f), "#885522", "Wood", new Vector3(0, 0, 90), root.id);
            var piece = new PieceDef { name = "Club" }; piece.objects.Add(root); piece.objects.Add(a); story.pieces.Add(piece);
            var w = new WeaponDef { look = "own:" + piece.id, use = "Swing" }; var k = Weapons.KindOf(w, story);
            Assert.AreEqual(Hold.Blade, k.hold); Assert.AreEqual(0.8f, k.muzzle.x, 0.02f); Assert.AreEqual(0.144f, k.grip.x, 0.02f);
            story.items.Add(new ItemDef { name = "Club", weapon = w }); story.pieces.Clear();
            Assert.IsTrue(StoryValidator.Check(story).Any(i => i.level == IssueLevel.Error && i.message.StartsWith("Club")));
        }

        [Test]
        public void ArmsReachWhereTheyAreTold()
        {
            var shoulder = new Vector3(0.18f, 1.4f, 0);
            foreach (var to in new[] { new Vector3(0.1f, 1.3f, 0.4f), new Vector3(0.3f, 1.0f, 0.2f), new Vector3(-0.1f, 1.6f, 0.3f) })
            {
                var b = ArmReach.Solve(shoulder, to, Vector3.down, 0.28f, 0.25f);
                Assert.Less((b.wrist - to).magnitude, 1e-3f); Assert.AreEqual(0.28f, (b.elbow - shoulder).magnitude, 1e-3f); Assert.AreEqual(0.25f, (b.wrist - b.elbow).magnitude, 1e-3f);
                Assert.Less((shoulder + b.upper * Vector3.down * 0.28f - b.elbow).magnitude, 1e-3f); Assert.Less((b.elbow + b.lower * Vector3.down * 0.25f - b.wrist).magnitude, 1e-3f);
            }
        }

        [Test]
        public void ShotsCrossAreas()
        {
            foreach (var shape in new[] { VolumeShape.Box, VolumeShape.Sphere, VolumeShape.Cylinder })
            {
                Assert.IsTrue(GizmoMath.Crosses(shape, new Vector3(-3, 0, 0), new Vector3(3, 0.1f, 0)), shape + " straight through"); Assert.IsTrue(GizmoMath.Crosses(shape, new Vector3(-3, 0, 0), Vector3.zero), shape + " stops inside");
                Assert.IsFalse(GizmoMath.Crosses(shape, new Vector3(-3, 0, 0), new Vector3(-1, 0, 0)), shape + " stops short"); Assert.IsFalse(GizmoMath.Crosses(shape, new Vector3(-3, 2, 0), new Vector3(3, 2, 0)), shape + " over the top");
            }
        }
    }
}
