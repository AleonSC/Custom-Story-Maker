using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace StoryMaker
{
    /// <summary>Everything about a fight while playing: attacks, shots in the air, explosions, and what characters do about it.</summary>
    public sealed class Combat
    {
        /// <summary>Someone who can fight or be hurt.</summary>
        public sealed class Fighter
        {
            public Person p;
            public WeaponDef weapon; public string item = "";      // Fists when there is no item
            public float wait, reloading, raised;                  // seconds
            public float hurt = 99f;                               // seconds since they last lost health
            public int combo, attacks;
            // What a character is up to
            public Person foe; public Vector3 seen, home; public bool away;
            public float unseen, react, think, sidestep, scared; public int burst;
            public bool scripted;
            public string Id => p.id;
            public WeaponKind Kind => p.view.HeldKind;
            public bool Bare => item.Length == 0;
            public bool Ranged => weapon.use == "Shoot" || weapon.use == "Throw";
        }

        sealed class Shot
        {
            public Transform t; public Material[] paint; public Vector3 pos, vel, start;
            public Fighter by; public WeaponDef w; public float fuse, gravity, stuck; public bool bounces, stopped, dud;
            public readonly HashSet<string> areas = new HashSet<string>();
        }
        struct Streak { public Transform t; public Material m; public float left, life; public Color color; }
        struct Later { public float t; public Action act; }

        readonly PlaySession s;
        readonly Dictionary<string, Fighter> all = new Dictionary<string, Fighter>();
        readonly Dictionary<string, int> loaded = new Dictionary<string, int>();        // shots left in each person's weapons
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Streak> streaks = new List<Streak>();
        readonly List<Later> later = new List<Later>();
        Fighter me;
        bool pulled;                                                                     // the trigger, since the player last could

        /// <summary>For the screen: 1 just after hitting someone, and whether someone is in the sights.</summary>
        public float hitMark; public bool onTarget, showCross;
        public string boss, bossName;

        public Combat(PlaySession session) { s = session; }

        StoryRunner Run => s.runner;
        PlayerDef Rules => s.story.player;
        public Fighter Of(string id) => id != null && all.TryGetValue(id, out var f) ? f : null;
        public IEnumerable<Fighter> Everyone => all.Values;

        // ---- Who is here ----

        public void Clear()
        {
            foreach (var x in shots) Drop(x);
            foreach (var x in streaks) Drop(x);
            shots.Clear(); streaks.Clear(); later.Clear(); all.Clear(); boss = null; onTarget = false;
        }

        public void Meet(Person p)
        {
            var f = all[p.id] = new Fighter { p = p, home = p.t.position };
            if (p.IsPlayer) me = f;
            Arm(f);
            if (Run.IsDown(p.id)) Lie(f, true);
        }

        public void WeaponChanged(string id) { var f = Of(id); if (f != null) { Arm(f); if (f.p.IsPlayer) f.raised = 1.2f; } }

        void Arm(Fighter f)
        {
            var i = Run.Holding(f.Id);
            f.item = i?.id ?? ""; f.weapon = i?.weapon ?? Weapons.FistsDef;
            f.reloading = 0f; f.wait = Mathf.Max(f.wait, 0.15f);
            f.p.view.Wield(i?.weapon, s.story);
            f.p.view.fists = i == null;
        }

        // ---- Ammunition ----

        static string Slot(Fighter f) => f.Id + "/" + f.item;
        public int Left(Fighter f) => f.weapon.clip <= 0 ? -1 : loaded.TryGetValue(Slot(f), out var n) ? Mathf.Min(n, f.weapon.clip) : loaded[Slot(f)] = f.weapon.clip;
        /// <summary>How many shots there are to reload with. -1 = no end of them.</summary>
        public int Spare(Fighter f) => !f.p.IsPlayer || s.story.Item(f.weapon.ammo) == null ? -1 : Run.Count(f.weapon.ammo);

        void Reload(Fighter f)
        {
            if (f.weapon.clip <= 0 || f.reloading > 0f || Left(f) >= f.weapon.clip) return;
            if (Spare(f) == 0) { if (f.p.IsPlayer) { s.Notify("No " + s.story.Item(f.weapon.ammo).name.ToLowerInvariant() + " left."); } return; }
            f.reloading = Mathf.Max(0.1f, f.weapon.reload);
            f.p.view.Strike("Reload", f.reloading);
            Sound("Reload", f.p, 0.5f, 0.9f, 10f);
        }

        void Reloaded(Fighter f)
        {
            int want = f.weapon.clip - Left(f);
            loaded[Slot(f)] = Left(f) + (Spare(f) < 0 ? want : Run.Spend(f.weapon.ammo, want));
        }

        // ---- Every frame ----

        public void Tick(float dt, bool playerCan)
        {
            for (int i = 0; i < later.Count; i++)
            {
                var l = later[i]; l.t -= dt; later[i] = l;
                if (l.t > 0f) continue;
                later.RemoveAt(i--); l.act();
            }
            bool still = Run.PlayerFrozen && !Run.PlayerDown;
            foreach (var f in new List<Fighter>(all.Values))
            {
                f.wait -= dt; f.hurt += dt; f.raised -= dt;
                if (f.reloading > 0f && !f.p.down && (f.reloading -= dt) <= 0f) Reloaded(f);
                if (f != me) Think(f, dt, still);
                f.p.view.ready = f.raised > 0f && !f.p.down;
            }
            Player(dt, playerCan);
            if (Rules.regen > 0f && me.hurt > 5f && !Run.PlayerDown) Run.Heal(me.Id, Rules.regen * dt);
            Fly(dt);
            for (int i = streaks.Count - 1; i >= 0; i--)
            {
                var k = streaks[i]; k.left -= dt; streaks[i] = k;
                if (k.left <= 0f) { Drop(k); streaks.RemoveAt(i); continue; }
                var c = k.color; c.a *= k.left / k.life; Looks.Recolor(k.m, c);
            }
            hitMark = Mathf.Max(0f, hitMark - dt * 4f);
        }

        // ---- The player ----

        public List<ItemDef> Carried() => s.story.items.FindAll(i => i.weapon != null && Run.Count(i.id) > 0);

        void Player(float dt, bool can)
        {
            var view = me.p.view; var cam = s.camera;
            bool armed = !me.Bare, fists = me.Bare && Rules.canPunch;
            if (!can || me.p.down) { pulled = false; showCross = onTarget = false; cam.aimFov = 0f; s.player.facing = s.player.slow = false; return; }

            var carried = Carried();
            int digit = Keys.Digit();
            if (digit >= 0 && digit < carried.Count) Run.Equip(me.Id, carried[digit].id == me.item ? "" : carried[digit].id);
            else if (Keys.NextWeapon && carried.Count > 0) { int next = carried.FindIndex(i => i.id == me.item) + 1; Run.Equip(me.Id, next < carried.Count ? carried[next].id : ""); }
            armed = !me.Bare; fists = me.Bare && Rules.canPunch;

            bool first = s.player.firstPerson, shoots = armed && me.Ranged;
            bool aim = shoots && Keys.Aim && me.reloading <= 0f;
            if (Keys.Attack) pulled = true;
            if (!Keys.Attacking) pulled = false;
            if (armed && Keys.Reload) Reload(me);
            if (aim || first && armed) me.raised = Mathf.Max(me.raised, 0.4f);
            view.ready = me.raised > 0f;
            cam.aimFov = aim ? me.weapon.range >= 150f ? 16f : 40f : 0f;
            s.player.slow = aim;
            s.player.facing = view.ready && (shoots || me.wait > 0f);

            // What the middle of the screen is on, and so where to send the shot.
            var look = cam.Looking * Vector3.forward;
            var from = cam.Position + look * (first ? 0f : Mathf.Max(0f, Vector3.Dot(me.p.Eyes - cam.Position, look)));
            float reach = shoots ? Mathf.Max(me.weapon.range, 30f) : 30f;
            var at = Hits(from, look, reach, me, out var hit) ? hit.point : from + look * reach;
            view.aimAt = at;
            showCross = shoots && (view.ready || first) || first;
            onTarget = shoots && hit.who != null && (hit.point - me.p.t.position).magnitude < me.weapon.range;

            if ((armed || fists) && (Keys.Attack || pulled && me.weapon.auto) && me.wait <= 0f)
            {
                if (!shoots) { var near = Nearest(me, look, me.weapon.range + 1.3f, 75f); if (near != null && !first) { me.p.t.rotation = Facing(near.p.t.position - me.p.t.position); at = Chest(near.p); view.aimAt = at; } else if (!first) me.p.t.rotation = Quaternion.Euler(0, cam.yaw, 0); }
                Attack(me, at);
            }
        }

        static Quaternion Facing(Vector3 d) => Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0);

        // ---- Attacking ----

        public static Vector3 Chest(Person p) => p.t.position + Vector3.up * (p.view.Height * (p.down ? 0.12f : 0.68f));

        bool Attack(Fighter f, Vector3 at)
        {
            if (f.wait > 0f || f.reloading > 0f || f.p.down) return false;
            var w = f.weapon; var view = f.p.view;
            if (w.clip > 0 && Left(f) <= 0)
            {
                f.wait = 0.25f;
                if (Spare(f) == 0) Sound("Empty", f.p, 0.6f, 1f, 8f);
                Reload(f);
                return false;
            }
            if (w.clip > 0) loaded[Slot(f)] = Left(f) - 1;
            else if (Spare(f) >= 0 && Run.Spend(w.ammo, 1) == 0) { f.wait = 0.4f; Sound("Empty", f.p, 0.6f, 1f, 8f); s.Notify("No " + s.story.Item(w.ammo).name.ToLowerInvariant() + " left."); return false; }
            f.wait = Mathf.Max(0.05f, w.delay); f.attacks++;
            f.raised = Mathf.Max(f.raised, f.Ranged ? 2.5f : 1.4f);
            view.ready = true; view.aimAt = at;
            Run.Attacked(f.Id);
            if (f.p.down) return true;                             // that set something off
            if (w.use == "Shoot") { Shoot(f, at); return true; }

            var aim = at - Chest(f.p);
            if (w.use == "Throw")
            {
                view.Strike("Throw", 0.8f);
                // The player can still correct while the arm comes over.
                later.Add(new Later { t = 0.27f, act = () => { if (f.p.down || !Here(f)) return; Throw(f, f.p.IsPlayer && view.aimAt.HasValue ? view.aimAt.Value : at); } });
                return true;
            }
            string strike; int n = f.combo++;
            if (f.Bare) strike = n % 2 == 0 ? "Jab right" : "Jab left";
            else if (w.use == "Stab") strike = "Stab";
            else if (w.delay >= 0.9f) strike = "Chop";
            else strike = n % 2 == 0 ? "Swing right" : "Swing left";
            view.Strike(strike, strike.StartsWith("Jab") ? 0.36f : 0.6f);
            Sound("Whoosh", f.p, f.Bare ? 0.18f : 0.35f, Random.Range(1.1f, 1.35f), 10f);
            later.Add(new Later { t = strike.StartsWith("Jab") ? 0.1f : 0.18f, act = () => { if (!f.p.down && Here(f)) Blow(f, aim, strike); } });
            return true;
        }

        bool Here(Fighter f) => all.TryGetValue(f.Id, out var x) && x == f && f.p.Present;

        void Shoot(Fighter f, Vector3 at)
        {
            var w = f.weapon; var view = f.p.view;
            Vector3 from = Chest(f.p) + Vector3.up * (0.1f * view.Height), muzzle = view.Muzzle;
            if (f.p.IsPlayer && s.player.firstPerson) from = s.camera.Position;
            var dir = (at - from).normalized;
            float loose = w.spread * (!f.p.IsPlayer ? 1f : s.camera.aimFov > 0f ? 0.4f : view.gait == "Run" ? 1.8f : 1f);
            if (!f.p.IsPlayer) loose += Mathf.Lerp(6.5f, 0.7f, Mathf.Clamp01(s.Skill(f.p))) * (f.foe != null && f.foe.view.groundSpeed > 3f && f.foe.view.gait != null ? 1.4f : 1f);
            view.Kick(Mathf.Clamp(w.push * 0.12f + 0.35f, 0.3f, 1.2f));
            if (f.p.IsPlayer) { s.camera.Kick(Mathf.Clamp(w.push * 0.22f + (w.auto ? 0.1f : 0.35f), 0.2f, 3.5f)); }
            Sound(w.sound, f.p, 0.75f, Random.Range(0.96f, 1.04f), 45f);
            if (w.shot == "Bullet" || w.shot == "Rocket") Effects.Burst(s.world.root, muzzle, "Flash", 1f, w.shotColor, 0.05f);
            var reached = new HashSet<string>();
            for (int i = 0; i < Mathf.Clamp(w.pellets, 1, 40); i++)
            {
                var d = Scatter(dir, loose);
                if (w.speed > 0f) { Launch(f, muzzle, from, d); continue; }
                bool struck = Hits(from, d, w.range, f, out var hit);
                var end = struck ? hit.point : from + d * w.range;
                Areas(from, end + d * 0.05f, f.Id, reached);
                if (i < 12) Tracer(muzzle, end, w.shotColor, w.shot == "Laser" ? 0.035f : 0.014f, w.shot == "Laser" ? 0.14f : 0.06f);
                if (struck) Land(f, w, hit, d);
            }
        }

        static Vector3 Scatter(Vector3 dir, float degrees)
        {
            if (degrees <= 0f) return dir;
            var r = Random.insideUnitCircle * degrees;
            return Quaternion.LookRotation(dir) * Quaternion.Euler(r.y, r.x, 0) * Vector3.forward;
        }

        /// <summary>A swing, stab or punch reaches out.</summary>
        void Blow(Fighter f, Vector3 aim, string strike)
        {
            var w = f.weapon; var me = f.p;
            if (me.IsPlayer) aim = s.player.firstPerson ? s.camera.Looking * Vector3.forward : me.t.forward * 2f + Vector3.up * Mathf.Clamp(aim.normalized.y, -0.8f, 0.8f);
            aim.Normalize();
            float reach = w.range * Mathf.Clamp(me.view.Height / 1.75f, 0.6f, 1.6f); bool wide = strike.StartsWith("Swing");
            var from = Chest(me); int most = wide ? 3 : 1; bool any = false;
            foreach (var o in InFront(f, aim, reach + 0.3f, wide ? 70f : 40f))
            {
                if (most-- == 0) break;
                any = true;
                var way = o.p.t.position - me.t.position; way.y = 0;
                Hurt(f, o, w.damage, Chest(o.p) - way.normalized * 0.2f, way.normalized, w.push);
            }
            if (any) Sound(w.sound, me, 0.7f, Random.Range(0.92f, 1.08f), 16f);
            // Things and areas along the blade's path.
            var reached = new HashSet<string>();
            foreach (float a in wide ? new[] { 0f, -28f, 28f } : new[] { 0f })
            {
                var d = Quaternion.AngleAxis(a, Vector3.up) * aim;
                bool struck = Hits(from, d, reach, f, out var hit, true);
                Areas(from, from + d * (struck ? Mathf.Min(reach, hit.distance + 0.25f) : reach), f.Id, reached);
                if (!struck || a != 0f && hit.thing?.body == null) continue;
                Push(hit, d, w.push);
                if (!any) { any = true; Effects.Burst(s.world.root, hit.point, "Impact", 0.7f, Color.white, 0.05f); Sound("Thud", hit.point, 0.45f, Random.Range(1.2f, 1.5f), 14f); }
            }
            if (w.blast > 0f && any) Blast(from + aim * reach, w.damage, w.blast, w.push, f.Id, true, null);
        }

        List<Fighter> InFront(Fighter f, Vector3 aim, float reach, float angle)
        {
            var found = new List<(float, Fighter)>();
            var flat = new Vector3(aim.x, 0, aim.z);
            foreach (var o in all.Values)
            {
                if (o == f || o.p.down || !o.p.Present || !Allowed(f, o)) continue;
                var d = o.p.t.position - f.p.t.position; float up = Mathf.Abs(d.y); d.y = 0; float far = d.magnitude;
                if (far > reach || up > 1.6f || far > 0.6f && flat.sqrMagnitude > 0.01f && Vector3.Angle(d, flat) > angle) continue;
                if (Physics.Linecast(Chest(f.p), Chest(o.p), Looks.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                found.Add((far + (o.p == f.foe ? -1f : 0f), o));
            }
            found.Sort((a, b) => a.Item1.CompareTo(b.Item1));
            return found.ConvertAll(x => x.Item2);
        }

        Fighter Nearest(Fighter f, Vector3 look, float reach, float angle) { var l = InFront(f, look, reach, angle); return l.Count > 0 ? l[0] : null; }

        // ---- What a line runs into ----

        public struct Contact { public Vector3 point, normal; public float distance; public Fighter who; public ObjectView thing; public Collider collider; }

        bool Hits(Vector3 from, Vector3 dir, float range, Fighter by, out Contact c, bool onlyThings = false)
        {
            c = default; float best = float.MaxValue; bool any = false;
            foreach (var h in Physics.RaycastAll(from, dir, range, onlyThings ? Looks.SolidMask : Looks.SolidMask | 1 << Looks.PeopleLayer, QueryTriggerInteraction.Ignore))
            {
                if (h.distance >= best) continue;
                Fighter who = null; var thing = s.world.From(h.collider);
                if (h.collider.gameObject == s.player.go) who = me; else if (thing?.person != null) who = Of(thing.data.id);
                if (who != null && (who == by || who.p.down)) continue;
                best = h.distance; any = true;
                c = new Contact { point = h.point, normal = h.normal, distance = h.distance, who = who, thing = thing, collider = h.collider };
            }
            return any;
        }

        /// <summary>Tells every "when hit" area the line goes through.</summary>
        void Areas(Vector3 a, Vector3 b, string by, HashSet<string> done)
        {
            for (int i = 0; i < s.world.All.Count; i++)
            {
                var v = s.world.All[i];
                if (v.data.trigger == null || v.data.trigger.when != TriggerWhen.AreaHit || !v.go.activeInHierarchy || done.Contains(v.data.id) || !v.Crosses(a, b)) continue;
                done.Add(v.data.id); Run.AreaHit(v.data.id, by);
            }
        }

        void Push(Contact hit, Vector3 dir, float push)
        {
            var body = hit.thing?.body;
            if (body != null && !body.isKinematic && push > 0f) body.AddForceAtPosition(dir * Mathf.Min(push, body.mass * 6f), hit.point, ForceMode.Impulse);
        }

        void Land(Fighter f, WeaponDef w, Contact hit, Vector3 dir)
        {
            if (w.blast > 0f) { Blast(hit.point + hit.normal * 0.1f, w.damage, w.blast, w.push, f.Id, true, null); return; }
            if (hit.who != null) { Hurt(f, hit.who, w.damage, hit.point, dir, w.push); return; }
            Push(hit, dir, w.push);
            Effects.Burst(s.world.root, hit.point + hit.normal * 0.02f, "Impact", 1f, w.shot == "Bullet" || w.shot == "Arrow" ? Color.white : w.shotColor, 0.05f);
        }

        /// <summary>Characters don't hurt their own side by accident. The player can hurt anyone.</summary>
        bool Allowed(Fighter by, Fighter to) => by == null || by.p.IsPlayer || by.foe == to.p || to.foe == by.p || Against(by.p, to.p);

        static int Side(Person p) => p.IsPlayer ? 1 : p.obj.data.actor.fight == "Help the player" ? 1 : p.obj.data.actor.fight == "Attack on sight" ? 2 : 0;
        static bool Against(Person a, Person b) => Side(a) + Side(b) == 3;

        bool Hurt(Fighter by, Fighter to, float amount, Vector3 at, Vector3 dir, float push)
        {
            if (to.p.down || by != null && !Allowed(by, to)) return false;
            Effects.Burst(s.world.root, at, "Hit", 1f, Color.white, 0.05f);
            float lost = Run.Hurt(to.Id, amount, by?.Id ?? to.Id);
            if (by == me && lost > 0f) hitMark = 1f;
            return lost > 0f;
        }

        // ---- Explosions ----

        /// <param name="source">The trigger that made it, which doesn't set itself off again.</param>
        public void Blast(Vector3 at, float damage, float radius, float push, string by, bool hurtsPlayer, string source)
        {
            radius = Mathf.Max(0.3f, radius);
            Effects.Burst(s.world.root, at, "Explosion", Mathf.Clamp(radius / 3.2f, 0.4f, 4f), Color.white, 0.1f);
            if (!s.Skipping) AudioBank.Play("Explosion", 0.9f, Random.Range(0.9f, 1.05f), at, 70f);
            float near = Vector3.Distance(at, s.camera.Position);
            if (near < radius * 6f) s.camera.Shake(Mathf.Clamp01(1.4f - near / (radius * 6f)), 0.5f);
            // A moment later, so explosions set each other off one after another.
            later.Add(new Later { t = 0.07f, act = () => Shockwave(at, damage, radius, push, by, hurtsPlayer, source) });
        }

        void Shockwave(Vector3 at, float damage, float radius, float push, string by, bool hurtsPlayer, string source)
        {
            var f = Of(by);
            foreach (var o in new List<Fighter>(all.Values))
            {
                if (o.p.down || !o.p.Present || o.p.IsPlayer && !hurtsPlayer) continue;
                if (f != null && !f.p.IsPlayer && o != f && !Allowed(f, o)) continue;
                var p = o.p.t.position; p.y = Mathf.Clamp(at.y, p.y, p.y + o.p.view.Height);
                float far = Mathf.Max(0f, Vector3.Distance(at, p) - 0.25f);
                if (far > radius) continue;
                var up = at + Vector3.up * 0.15f;
                if (Physics.Linecast(up, Chest(o.p), Looks.SolidMask, QueryTriggerInteraction.Ignore) && Physics.Linecast(up, o.p.Eyes, Looks.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                Run.Hurt(o.Id, damage * Mathf.Lerp(1f, 0.2f, Mathf.InverseLerp(radius * 0.3f, radius, far)), by);
                if (f == me && o != me) hitMark = 1f;
            }
            foreach (var v in new List<ObjectView>(s.world.All))
            {
                if (v.body != null && !v.body.isKinematic)
                {
                    var d = v.t.position - at;
                    if (d.magnitude < radius * 1.3f) v.body.AddForce((d.normalized + Vector3.up * 0.6f) * (Mathf.Min((push + 3f) / v.body.mass, 8f) * (1.2f - d.magnitude / (radius * 1.5f))), ForceMode.VelocityChange);
                }
                if (v.data.trigger == null || v.data.trigger.when != TriggerWhen.AreaHit || v.data.id == source || !v.go.activeInHierarchy) continue;
                var to = v.t.position - at;
                if (v.Contains(at) || v.Crosses(at, at + Vector3.ClampMagnitude(to, radius))) Run.AreaHit(v.data.id, by);
            }
        }

        // ---- Things in the air ----

        void Throw(Fighter f, Vector3 at)
        {
            var from = f.p.view.Muzzle; var w = f.weapon;
            float speed = Mathf.Max(3f, w.speed), g = 9.8f;
            var d = at - from; float flat = Mathf.Min(Navigator.Flat(d), w.range), y = d.y;
            // Lob it so it comes down where they aim, or as far as the arm can manage.
            float v2 = speed * speed, root = v2 * v2 - g * (g * flat * flat + 2f * y * v2);
            float angle = root > 0f ? Mathf.Atan((v2 - Mathf.Sqrt(root)) / (g * Mathf.Max(0.1f, flat))) : 42f * Mathf.Deg2Rad;
            var way = new Vector3(d.x, 0, d.z).normalized;
            if (!f.p.IsPlayer) way = Scatter(way, Mathf.Lerp(8f, 1f, s.Skill(f.p)));
            var x = new Shot { pos = from, start = from, vel = (way * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle)) * speed, by = f, w = w, gravity = g, bounces = w.blast > 0f, fuse = w.blast > 0f ? 1.7f : 6f };
            Sound(w.sound, f.p, 0.5f, 1f, 14f);
            Look(x, f.p.view.HeldKind);
            f.p.view.Empty(true);
            later.Add(new Later { t = Mathf.Min(0.5f, w.delay * 0.8f), act = () => f.p.view.Empty(false) });
            shots.Add(x);
        }

        void Launch(Fighter f, Vector3 muzzle, Vector3 from, Vector3 dir)
        {
            var w = f.weapon;
            // Leaves from the weapon but heads for where the line of aim ends.
            var end = Hits(from, dir, w.range, f, out var hit) ? hit.point : from + dir * w.range;
            var way = end - muzzle; if (way.magnitude < 1f || Vector3.Dot(way, dir) <= 0f) { muzzle = from; way = dir; }
            var x = new Shot { pos = muzzle, start = muzzle, vel = way.normalized * w.speed, by = f, w = w, fuse = w.range / Mathf.Max(1f, w.speed) + 0.2f, gravity = w.shot == "Arrow" ? 2.5f : 0f };
            Look(x, null);
            shots.Add(x);
        }

        void Look(Shot x, WeaponKind thrown)
        {
            var t = x.t = new GameObject("Shot").transform;
            t.SetParent(s.world.root, false);
            var paint = new List<Material>(); var w = x.w;
            void Part(string shape, Vector3 at, Vector3 size, Vector3 rot, SurfaceDef look)
            {
                var m = Looks.Surface(null, look); paint.Add(m);
                var p = Looks.Attach(t, shape, Looks.Shape(shape), m).transform; p.localPosition = at; p.localScale = size; p.localRotation = MathX.Euler(rot);
            }
            SurfaceDef Paint(Color c, float glow = 0f) => new SurfaceDef { color = c, glow = glow };
            var along = new Vector3(90, 0, 0);
            if (thrown != null)
            {
                var parts = Weapons.Parts(w, s.story);
                if (parts != null) foreach (var o in parts)
                {
                    if (o.shape == null) continue;
                    var at = Xf.World(parts, o); var m = Looks.Surface(null, o.shape.surface); paint.Add(m);
                    var p = Looks.Attach(t, "Part", Looks.Shape(o.shape.shape), m).transform;
                    p.localPosition = (at.pos - parts[0].pos - thrown.grip) * w.size; p.localRotation = at.rot; p.localScale = at.scale * w.size;
                }
            }
            else switch (w.shot)
            {
                case "Arrow":
                    Part("Cylinder", new Vector3(0, 0, -0.3f), new Vector3(0.012f, 0.6f, 0.012f), along, Paint(w.shotColor)); Part("Cone", new Vector3(0, 0, 0.02f), new Vector3(0.026f, 0.06f, 0.026f), along, Paint(new Color(0.6f, 0.64f, 0.7f)));
                    foreach (var a in new[] { 0f, 90f }) Part("Cube", new Vector3(0, 0, -0.55f), new Vector3(0.002f, 0.05f, 0.1f), new Vector3(0, 0, a), Paint(new Color(0.78f, 0.28f, 0.23f)));
                    break;
                case "Rocket":
                    Part("Cylinder", new Vector3(0, 0, -0.18f), new Vector3(0.09f, 0.36f, 0.09f), along, Paint(new Color(0.33f, 0.37f, 0.24f))); Part("Cone", new Vector3(0, 0, 0.06f), new Vector3(0.09f, 0.14f, 0.09f), along, Paint(new Color(0.77f, 0.28f, 0.23f)));
                    Effects.Loop(t, "Smoke", 0.4f, Color.white); Effects.Loop(t, "Fire", 0.35f, Color.white);
                    break;
                case "Magic": Part("Sphere", Vector3.zero, Vector3.one * 0.2f, Vector3.zero, Paint(w.shotColor, 3f)); Effects.Loop(t, "Sparkles", 0.5f, w.shotColor); break;
                default: Part("Capsule", Vector3.zero, new Vector3(0.03f, 0.35f, 0.03f), along, Paint(w.shotColor, 3f)); break;
            }
            x.paint = paint.ToArray();
            Aim(x);
        }

        static void Aim(Shot x) { x.t.position = x.pos; if (x.vel.sqrMagnitude > 0.01f && !x.bounces) x.t.rotation = Quaternion.LookRotation(x.vel); }

        static void Drop(Shot x) { if (x.t != null) Object.Destroy(x.t.gameObject); foreach (var m in x.paint) Object.Destroy(m); }
        static void Drop(Streak k) { if (k.t != null) Object.Destroy(k.t.gameObject); Object.Destroy(k.m); }

        void Fly(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var x = shots[i];
                if (x.t == null) { Drop(x); shots.RemoveAt(i); continue; }     // stuck in something that is gone
                x.fuse -= dt;
                if (x.stopped) { if (x.fuse <= 0f) { Drop(x); shots.RemoveAt(i); } continue; }
                if (x.fuse <= 0f)
                {
                    if (x.w.blast > 0f) Blast(x.pos, x.w.damage, x.w.blast, x.w.push, x.by.Id, true, null);
                    Drop(x); shots.RemoveAt(i); continue;
                }
                Move(x, dt);
                if (x.dud) { Drop(x); shots.RemoveAt(i); }
            }
        }

        void Move(Shot x, float dt)
        {
            x.vel += Vector3.down * (x.gravity * dt);
            var step = x.vel * dt; float far = step.magnitude;
            if (far < 1e-5f) return;
            var dir = step / far;
            bool struck = Hits(x.pos, dir, far + 0.05f, x.by, out var hit);
            var end = struck ? hit.point : x.pos + step;
            Areas(x.pos, end + dir * 0.05f, x.by.Id, x.areas);
            if (!struck) { x.pos = end; Aim(x); if (x.bounces) x.t.Rotate(new Vector3(400f, 150f, 0) * dt); return; }
            if (x.bounces && hit.who == null)
            {
                x.pos = hit.point + hit.normal * 0.05f;
                if (x.vel.magnitude > 2f) Sound("Thud", x.pos, 0.3f, 1.5f, 14f);
                x.vel = Vector3.Reflect(x.vel, hit.normal) * 0.42f;
                if (x.vel.magnitude < 0.6f && hit.normal.y > 0.5f) { x.vel = Vector3.zero; x.gravity = 0f; }
                Aim(x);
                return;
            }
            x.pos = hit.point; Aim(x);
            Land(x.by, x.w, hit, dir);
            // Arrows stay in whatever they hit.
            if (x.w.shot == "Arrow" && x.w.use == "Shoot" && x.w.blast <= 0f && hit.who == null) { x.stopped = true; x.fuse = 14f; if (hit.collider != null) x.t.SetParent(hit.collider.transform, true); Sound("Thud", x.pos, 0.35f, 1.6f, 14f); }
            else x.dud = true;
        }

        void Tracer(Vector3 a, Vector3 b, Color c, float thick, float seconds)
        {
            var d = b - a; if (d.magnitude < 0.3f) return;
            var m = Looks.Flat(c, false);
            var t = Looks.Attach(s.world.root, "Tracer", Looks.Shape("Cylinder"), m).transform;
            t.position = (a + b) / 2f; t.rotation = Quaternion.FromToRotation(Vector3.up, d); t.localScale = new Vector3(thick, d.magnitude, thick);
            streaks.Add(new Streak { t = t, m = m, left = seconds, life = seconds, color = c });
        }

        void Sound(string name, Person at, float volume, float pitch, float reach) { if (!s.Skipping) AudioBank.Play(name, volume, pitch, at.IsPlayer ? (Vector3?)null : at.t.position + Vector3.up, reach); }
        void Sound(string name, Vector3 at, float volume, float pitch, float reach) { if (!s.Skipping) AudioBank.Play(name, volume, pitch, at, reach); }

        // ---- Being hurt ----

        public void HealthChanged(string id, float change, string by)
        {
            var f = Of(id); if (f == null) return;
            if (change > 0f) { if (f.p.down && !Run.IsDown(id)) GetUp(f); return; }
            f.hurt = 0f;
            Sound("Hurt", f.p, 0.5f, (f.p.Def != null ? f.p.Def.voice * (f.p.Def.body == "Female" ? 1.25f : 0.85f) : 1f) * Random.Range(0.95f, 1.05f), 16f);
            if (f.p.view.Playing == null || f.p.view.Playing == "Hurt" || f.p.view.Playing == "Talk") { if (!PoseNames.IsHeld(f.p.view.anim)) f.p.view.Strike("Hurt", 0.42f); }
            if (f.p.IsPlayer) { s.camera.Shake(Mathf.Clamp(-change / 60f, 0.12f, 0.6f), 0.25f); return; }
            var from = Of(by);
            if (from == null || from == f) return;
            Provoke(f, from);
            // People who saw it.
            foreach (var o in all.Values)
                if (o != f && o != from && !o.p.IsPlayer && !o.p.down && Attitude(o) == "Run away" && Sees(o, f.p, 9f, false)) Scare(o, from.p);
        }

        string Attitude(Fighter f) => f.p.obj.data.actor.fight;

        void Provoke(Fighter f, Fighter by)
        {
            switch (Attitude(f))
            {
                case "Run away": Scare(f, by.p); break;
                case "Fight back": case "Attack on sight": Target(f, by.p, 0.15f); break;
                case "Help the player": if (!by.p.IsPlayer) Target(f, by.p, 0.15f); break;
            }
        }

        void Scare(Fighter f, Person of)
        {
            if (f.scared <= 0f) { if (!f.away) f.home = f.p.t.position; f.away = true; f.think = 0f; }
            f.scared = 6f; f.foe = of; f.p.view.expression = "Scared";
        }

        void Target(Fighter f, Person foe, float react)
        {
            if (f.foe == foe) { f.unseen = 0f; return; }
            if (!f.away) { f.home = f.p.t.position; f.away = true; }
            f.foe = foe; f.seen = foe.t.position; f.unseen = 0f; f.react = react; f.think = 0f; f.burst = 0;
        }

        /// <summary>Someone has no health left.</summary>
        public void Defeated(string id)
        {
            var f = Of(id); if (f == null) return;
            Lie(f, false);
            Sound("Thud", f.p, 0.5f, 0.8f, 14f);
            if (f.p.IsPlayer) { s.player.firstPerson = false; return; }
            var how = f.p.obj.data.actor.defeat;
            if (how != "Stay down") later.Add(new Later { t = how == "Vanish at once" ? 0.9f : 5f, act = () => { if (f.p.down && Here(f)) s.Remove(f.p.obj, how == "Vanish at once" ? "Puff of smoke" : "Fade out"); } });
        }

        void Lie(Fighter f, bool already)
        {
            var p = f.p;
            p.Halt(); p.down = true; p.fighting = false; p.face = null; p.view.down = true; p.view.talking = false;
            f.foe = null; f.scared = 0f; f.reloading = 0f; f.raised = 0f;
            p.view.StopPlaying(); p.view.anim = already ? "Lie down" : "Fall down"; p.view.lookAt = null;
            p.obj?.Standing(false);
            if (already && !p.IsPlayer && p.obj.data.actor.defeat != "Stay down") { p.obj.data.hidden = true; p.obj.go.SetActive(false); }
        }

        void GetUp(Fighter f)
        {
            var p = f.p;
            p.down = false; p.view.down = false; p.obj?.Standing(true);
            p.view.anim = "Idle"; f.hurt = 99f;
            if (p.obj != null && p.obj.data.hidden && p.obj.data.actor.defeat != "Stay down") s.Show(p.obj);
        }

        // ---- What characters do ----

        bool Sees(Fighter f, Person o, float reach, bool front)
        {
            if (!o.Present) return false;
            var d = o.t.position - f.p.t.position; float far = d.magnitude;
            if (far > reach || front && far > 3.5f && Vector3.Angle(new Vector3(d.x, 0, d.z), f.p.t.forward) > 105f) return false;
            return !Physics.Linecast(f.p.Eyes, Chest(o), Looks.SolidMask, QueryTriggerInteraction.Ignore) || !Physics.Linecast(f.p.Eyes, o.Eyes, Looks.SolidMask, QueryTriggerInteraction.Ignore);
        }

        void Think(Fighter f, float dt, bool still)
        {
            var p = f.p;
            if (p.down || f.scripted) return;
            if (!p.Present || still || p.directed > 0 || p.talking)
            {
                if (p.fighting) { p.fighting = false; p.face = null; if (p.directed == 0) p.Halt(); }
                return;
            }
            if (f.scared > 0f) { Flee(f, dt); return; }
            var how = Attitude(f); float sight = Mathf.Max(1f, p.obj.data.actor.sight);
            if (f.foe != null && (f.foe.down || !f.foe.Present || how == "Ignore it" || how == "Run away")) f.foe = null;
            if (f.foe == null && (how == "Attack on sight" || how == "Help the player") && (f.think -= dt) <= 0f)
            {
                f.think = 0.2f;
                Person best = null; float near = sight;
                foreach (var o in all.Values)
                {
                    if (o == f || o.p.down || !(Against(p, o.p) || how == "Help the player" && o.foe != null && o.foe.IsPlayer && o.scared <= 0f)) continue;
                    float d = Vector3.Distance(o.p.t.position, p.t.position) * (o.p.IsPlayer && s.torch.Dark ? 2f : 1f);      // harder to make out without their light
                    if (d < near && Sees(f, o.p, sight, true)) { near = d; best = o.p; }
                }
                if (best != null)
                {
                    Target(f, best, Mathf.Lerp(0.9f, 0.25f, s.Skill(p)));
                    // Friends close by join in.
                    if (how == "Attack on sight") foreach (var o in all.Values) if (o != f && !o.p.IsPlayer && !o.p.down && o.foe == null && Attitude(o) == how && Vector3.Distance(o.p.t.position, p.t.position) < 7f) Target(o, best, 0.9f);
                }
            }
            if (f.foe == null) { Settle(f, dt); return; }
            Fight(f, dt);
        }

        /// <summary>Back to what they were doing.</summary>
        void Settle(Fighter f, float dt)
        {
            var p = f.p;
            if (!p.fighting) { return; }
            p.face = null; p.view.aimAt = null; f.raised = 0f;
            bool stays = p.behaviour != "Follow player" && p.behaviour != "Wander" && p.behaviour != "Patrol";
            if (f.away && stays && Navigator.Flat(f.home - p.t.position) > 1f)
            {
                if (!p.Walking && (f.think -= dt) <= 0f) { p.WalkTo(f.home, "Walk"); f.think = 1f; }
                return;
            }
            f.away = false; p.fighting = false;
        }

        void Flee(Fighter f, float dt)
        {
            var p = f.p; p.fighting = true; p.face = null; p.view.ready = false; f.raised = 0f;
            f.scared -= dt; f.think -= dt;
            if (f.scared <= 0f) { f.foe = null; f.think = 1.5f; p.Halt(); p.view.expression = p.obj.data.actor.expression; return; }
            if (p.Walking && f.think > 0f) return;
            f.think = 1.6f;
            // The best of a few ways to go: far from the danger and not into a wall.
            var danger = f.foe != null ? f.foe.t.position : p.t.position + p.t.forward; Vector3 best = p.t.position; float score = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0, i * 45f + Random.Range(-15f, 15f), 0) * Vector3.forward; float far = 9f;
                if (Physics.SphereCast(p.t.position + Vector3.up * 0.8f, 0.25f, d, out var hit, far, Looks.SolidMask, QueryTriggerInteraction.Ignore)) far = Mathf.Max(0f, hit.distance - 0.4f);
                var to = p.t.position + d * far; float good = Navigator.Flat(to - danger) + far * 0.3f;
                if (far > 1f && !Navigator.Ground(to, out _)) good -= 8f;
                if (good > score) { score = good; best = to; }
            }
            if (Navigator.Flat(best - p.t.position) > 0.8f) p.WalkTo(best, "Run");
        }

        void Fight(Fighter f, float dt)
        {
            var p = f.p; var foe = f.foe; var w = f.weapon; float skill = s.Skill(p);
            if (!p.fighting) { p.fighting = true; p.Halt(); if (PoseNames.IsHeld(p.view.anim)) p.view.anim = "Idle"; if (!f.scripted) p.view.expression = p.obj != null && p.obj.data.actor.expression == "Neutral" ? "Angry" : p.view.expression; }
            f.raised = 0.6f;
            bool sees = Sees(f, foe, 60f, false);
            if (sees) { f.seen = foe.t.position; f.unseen = 0f; } else f.unseen += dt;
            if (f.unseen > 8f && !f.scripted) { f.foe = null; f.think = 0.5f; p.Halt(); return; }
            float far = Vector3.Distance(p.t.position, foe.t.position), reach = w.range * Mathf.Clamp(p.view.Height / 1.75f, 0.6f, 1.6f);
            float want = f.Ranged ? Mathf.Min(reach * 0.75f, w.use == "Throw" ? 10f : 11f) : Mathf.Max(0.7f, reach * 0.8f);
            p.face = sees ? foe.t.position : (Vector3?)null; p.view.aimAt = Chest(foe); p.view.lookAt = foe.Eyes;
            f.think -= dt; f.sidestep -= dt; f.react -= dt;

            bool close = sees && far < want * (f.Ranged && p.Walking ? 0.8f : 1.02f);
            if (!close)
            {
                if (f.think <= 0f) { f.think = far < 5f ? 0.25f : 0.5f; p.WalkTo(sees ? foe.t.position : f.seen, "Run", sees ? want * 0.7f : 0.2f); }
            }
            else if (!f.Ranged) { if (p.Walking && far < want) p.Halt(); }
            else if (f.sidestep <= 0f)
            {
                // Keeps moving, and backs off when crowded.
                f.sidestep = Random.Range(1.8f, 3.6f) - skill;
                var away = (p.t.position - foe.t.position).normalized; var side = Vector3.Cross(Vector3.up, away) * (Random.value < 0.5f ? -1f : 1f);
                var to = p.t.position + (far < 3.5f ? away * 2f + side : side * Random.Range(1.2f, 2.4f));
                if (!Physics.Linecast(p.t.position + Vector3.up * 0.6f, to + Vector3.up * 0.6f, Looks.SolidMask, QueryTriggerInteraction.Ignore) && Navigator.Ground(to, out _)) p.WalkTo(to, "Walk");
            }
            else if (p.Walking && f.think <= 0f && far < want * 0.8f && f.sidestep < 1f) p.Halt();

            if (!sees || f.react > 0f || f.wait > 0f || f.reloading > 0f || far > reach + 0.2f) return;
            var flat = foe.t.position - p.t.position; flat.y = 0;
            if (Vector3.Angle(flat, p.t.forward) > 25f) return;
            var at = Chest(foe) + Vector3.down * 0.1f;
            // Not through a friend.
            if (w.use == "Shoot" && Hits(Chest(p) + Vector3.up * 0.15f, (at - Chest(p) - Vector3.up * 0.15f).normalized, far, f, out var first) && first.who != null && first.who.p != foe && !Allowed(f, first.who)) { f.wait = 0.3f; f.sidestep = 0f; return; }
            if (!Attack(f, at)) return;
            if (w.auto && w.use == "Shoot") { if (f.burst <= 0) f.burst = Random.Range(3, 7); if (--f.burst > 0) return; }
            f.wait = w.delay + Mathf.Lerp(1.3f, 0.12f, skill) * Random.Range(0.6f, 1.2f);
        }

        // ---- Told to by the story ----

        /// <summary>The "attack" step.</summary>
        public IEnumerator Order(Person who, Person target, bool once, Func<float> dt)
        {
            var f = Of(who.id); if (f == null || Of(target.id) == null || who == target) yield break;
            who.directed++; f.scripted = true;
            var was = f.foe; f.foe = target; f.react = 0.25f; f.unseen = 0f; f.think = 0f; bool wasFighting = who.fighting; who.fighting = false;
            int made = f.attacks; float limit = once ? 14f : 120f; bool done = false;
            try
            {
                while (!done && !who.down && !target.down && who.Present && target.Present && (limit -= dt()) > 0f)
                {
                    var d = dt();
                    Fight(f, d);
                    if (who.IsPlayer) f.p.view.ready = true;
                    if (once && f.attacks > made) { done = true; for (float t = 0f; t < 0.7f; t += dt()) { f.raised = 0.5f; yield return null; } }
                    else yield return null;
                }
            }
            finally
            {
                who.directed--; f.scripted = false; who.face = null; who.view.aimAt = null; if (!who.down) who.Halt();
                f.foe = was == target && who.obj != null && !target.down ? was : null; who.fighting = wasFighting && f.foe != null;
                if (who.obj != null && !who.down) who.view.expression = who.obj.data.actor.expression;
            }
        }

        public void ChangeAttitude(Person p, string fight)
        {
            p.obj.data.actor.fight = fight;
            var f = Of(p.id); f.foe = null; f.scared = 0f; f.think = 0f;
        }
    }
}
