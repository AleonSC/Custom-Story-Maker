using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>The player at the wheel: getting in and out, how the car moves, what it runs into, and traffic that waits for it.</summary>
    public sealed class Driving
    {
        const int NoRays = 2;                               // Unity's own "Ignore Raycast", so the car isn't in the way of its camera or on top of itself
        const float Reach = 1.6f;                           // metres from the car, to get in
        const int Bumps = Looks.SolidMask | 1 << Looks.PeopleLayer;

        readonly PlaySession session;
        /// <summary>What the player is driving, or null.</summary>
        public ObjectView car { get; private set; }
        public bool On => car != null;
        public float Speed { get; private set; }            // metres a second, below 0 backwards
        /// <summary>Degrees the car turned in this frame.</summary>
        public float Turned { get; private set; }

        Chassis body; Vector3 at; Quaternion frame;
        float wheel, wedged, bumped; bool leaving, told, wasFree;
        Vector3 boxMiddle, boxHalf; BoxCollider box; AudioSource engine;
        readonly List<GameObject> lifted = new List<GameObject>();
        readonly HashSet<Collider> through = new HashSet<Collider>(), beside = new HashSet<Collider>();

        public Driving(PlaySession session) { this.session = session; }

        public float Heading => Chassis.Heading(frame * Vector3.forward);
        public float Top => car.data.drive.speed;
        public Vector3 Half => body.half;
        /// <summary>The middle of the car.</summary>
        public Vector3 Middle => at + frame * body.middle;
        /// <summary>Just above the roof, for the first-person view: nothing of the car is in the way there.</summary>
        public Vector3 Roof => at + frame * (body.middle + new Vector3(0f, body.half.y + 0.16f, body.half.z * 0.1f));
        public bool Slow => Mathf.Abs(Speed) < 2f && !leaving;

        // ---- Getting in and out ----

        readonly Dictionary<ObjectView, Chassis> sizes = new Dictionary<ObjectView, Chassis>();
        Chassis Size(ObjectView v) => sizes.TryGetValue(v, out var c) ? c : sizes[v] = new Chassis(v.t, v.t.rotation, out _, true);

        /// <summary>The nearest car the player can get into, or null.</summary>
        public ObjectView Near()
        {
            var from = session.player.go.transform.position; ObjectView best = null; float least = Reach;
            foreach (var v in session.world.All)
            {
                if (v.data.drive == null || !v.go.activeInHierarchy || PropMoves.Moving(v.data) || (v.t.position - from).sqrMagnitude > 400f) continue;
                var c = Size(v); var p = Quaternion.Inverse(v.t.rotation * Quaternion.Inverse(c.sit)) * (from - v.t.position) - c.middle;
                if (p.y > c.half.y + 0.5f || p.y < -c.half.y - 1.2f) continue;
                float far = new Vector2(Mathf.Max(0f, Mathf.Abs(p.x) - c.half.x), Mathf.Max(0f, Mathf.Abs(p.z) - c.half.z)).magnitude;
                if (far < least) { least = far; best = v; }
            }
            return best;
        }

        public bool GetIn(ObjectView v)
        {
            if (v == null || v.data.drive == null || !v.go.activeInHierarchy) return false;
            if (car == v) return true;
            if (On) Release();
            car = v; Speed = wheel = wedged = Turned = 0f; leaving = false;
            session.player.Board();
            foreach (var x in session.world.Tree(v)) if (x.go.layer == 0) { x.go.layer = NoRays; lifted.Add(x.go); }
            wasFree = v.body != null && !v.body.isKinematic; if (wasFree) v.body.isKinematic = true;
            body = new Chassis(v.t, v.t.rotation, out _, true); sizes[v] = body;
            // It bumps into things from kerb height up. Lower ones are driven over.
            float low = Mathf.Min(0.4f, body.half.y * 0.6f);
            boxHalf = new Vector3(body.half.x * 0.96f, body.half.y - low / 2f, body.half.z * 0.98f); boxMiddle = body.middle + Vector3.up * (low / 2f);
            box = new GameObject("Bumper") { layer = NoRays }.AddComponent<BoxCollider>();
            box.isTrigger = true; box.size = boxHalf * 2f; box.transform.SetParent(session.world.root, false);
            Read();
            // Whatever it already stands in, like a badly placed kerb, doesn't hold it.
            Physics.SyncTransforms(); through.Clear();
            through.UnionWith(Touching(at, frame));
            Sit(); Start();
            session.nav.Changed();
            session.camera.Ride(Heading);
            if (!told) { told = true; session.Notify("W / S to drive, A / D to steer, Space to brake, E to get out"); }
            return true;
        }

        /// <summary>Stops, and then gets out.</summary>
        public void Leave() { if (On) leaving = true; }

        /// <summary>Gets out where there is room. False when there is none.</summary>
        /// <param name="force">Out it is, room or not.</param>
        public bool GetOut(bool force = false)
        {
            if (!On) return true;
            leaving = false;
            var p = session.player.body; float side = body.half.x + p.radius + 0.25f, end = body.half.z + p.radius + 0.25f;
            var flat = Quaternion.Euler(0, Heading, 0); var middle = at + flat * new Vector3(body.middle.x, 0f, body.middle.z);
            Physics.SyncTransforms();
            // The driver's door first.
            foreach (var step in new[] { new Vector3(-side, 0, 0.15f), new Vector3(side, 0, 0.15f), new Vector3(-side, 0, -body.half.z * 0.6f), new Vector3(side, 0, -body.half.z * 0.6f), new Vector3(0, 0, -end), new Vector3(0, 0, end) })
            {
                var to = middle + flat * step; to.y = at.y - body.above;
                if (!Navigator.Ground(to, out to.y, 1.2f, 1.5f)) continue;
                Vector3 feet = to + Vector3.up * (p.stepOffset + p.radius), head = to + Vector3.up * Mathf.Max(p.stepOffset + p.radius, p.height - p.radius);
                if (Physics.CheckCapsule(feet, head, p.radius, Bumps, QueryTriggerInteraction.Ignore) || Physics.Linecast(Middle, head, Looks.SolidMask, QueryTriggerInteraction.Ignore)) continue;
                Step(to, Chassis.Heading(flat * step));
                return true;
            }
            if (!force) { session.Notify("There's no room to get out here."); return false; }
            Step(Middle + Vector3.up * (body.half.y + 0.05f), Heading);
            return true;
        }

        void Step(Vector3 to, float yaw)
        {
            var door = Middle;
            Release();
            session.player.Alight(to, Quaternion.Euler(0, yaw, 0));
            session.camera.Ease(0.6f);
            AudioBank.Play("Door close", 0.5f, 1.1f, door);
            session.nav.Changed();
        }

        void Release()
        {
            foreach (var g in lifted) if (g != null) g.layer = 0;
            lifted.Clear(); through.Clear();
            if (wasFree && car.body != null) car.body.isKinematic = false;
            if (box != null) Object.Destroy(box.gameObject);
            if (engine != null) Object.Destroy(engine.gameObject);
            box = null; engine = null; driven.Add(car); car = null; Speed = Turned = 0f;
        }

        /// <summary>Forgets everything, because another scene takes over.</summary>
        public void Clear()
        {
            if (On) { Release(); session.player.person.view.Hide(false); }
            sizes.Clear(); driven.Clear(); waiting.Clear(); going.Clear();
        }

        void Start()
        {
            AudioBank.Play("Door open", 0.4f, 1.1f, Middle);
            var sound = car.data.drive.sound; if (string.IsNullOrEmpty(sound)) return;
            engine = new GameObject("Engine").AddComponent<AudioSource>();
            engine.transform.SetParent(session.world.root, false);
            var mine = engine; mine.playOnAwake = false; mine.loop = true; mine.volume = 0f; AudioBank.Position(mine, true, 40f);
            AudioBank.Get(sound, c => { if (mine == null) return; mine.clip = c; mine.Play(); });
        }

        // ---- Every frame ----

        void Read() { at = car.t.position; frame = car.t.rotation * Quaternion.Inverse(body.sit); }

        void Sit() => session.player.Sit(at + frame * new Vector3(body.middle.x, -body.above, body.middle.z), Heading);

        /// <param name="frozen">The story has the player's attention, so the car comes to a stop.</param>
        public void Tick(float dt, bool frozen)
        {
            if (!car.go.activeInHierarchy) { GetOut(true); return; }
            // Always from where it is now, since the story may have moved it.
            float was = Heading; Read(); bumped -= dt;
            if (PropMoves.Moving(car.data)) Speed = wheel = 0f;                    // it drives itself, and the player comes along
            else Drive(dt, frozen || leaving);
            Turned = Mathf.DeltaAngle(was, Heading);
            Sit();
            if (engine != null)
            {
                float fast = Mathf.Clamp01(Mathf.Abs(Speed) / Top); engine.transform.position = Middle;
                engine.pitch = Mathf.Lerp(engine.pitch, 0.75f + 1.25f * fast, 1f - Mathf.Exp(-6f * dt)); engine.volume = Mathf.MoveTowards(engine.volume, 0.28f + 0.22f * fast, dt);
            }
            if (leaving && Mathf.Abs(Speed) < 0.3f) GetOut();
        }

        void Drive(float dt, bool stop)
        {
            var stick = stop ? Vector2.zero : Keys.Drive;
            Physics.SyncTransforms();
            // People who walked up to the car don't hold it, but it never drives into anyone.
            beside.Clear();
            foreach (var c in Touching(at, frame)) if (c.gameObject.layer == Looks.PeopleLayer) beside.Add(c);
            float going = Mathf.Abs(Speed) > 0.2f ? Speed : stick.y;
            bool someone = Mathf.Abs(going) > 0.05f && Physics.BoxCast(at + frame * boxMiddle, boxHalf, frame * (going > 0f ? Vector3.forward : Vector3.back), out _, frame, Speed * Speed / (2f * Steering.Handbrake) + 0.8f, 1 << Looks.PeopleLayer, QueryTriggerInteraction.Ignore);
            Speed = Steering.Speed(Speed, stick.y, stop || someone || Keys.Brake, Top, dt);
            wheel = Steering.Wheel(wheel, stick.x, Speed, Top, dt);
            if (Speed == 0f) { wedged = 0f; return; }
            // In short steps, so that a fast car can't jump over a thin wall.
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(Speed) * dt / 0.25f), 1, 24); bool moved = false;
            for (int i = 0; i < steps && Move(dt / steps); i++) moved = true;
            // Something has closed in on it from outside: let it out again.
            wedged = moved ? 0f : wedged + dt;
            if (wedged > 1.5f) { through.UnionWith(Touching(at, frame)); wedged = 0f; }
            car.MoveTo(at, frame * body.sit);
            car.Roll(dt);
        }

        Collider[] Touching(Vector3 p, Quaternion f) => Physics.OverlapBox(p + f * boxMiddle, boxHalf, f, Bumps, QueryTriggerInteraction.Ignore);

        bool Move(float dt)
        {
            var p = at; var f = frame;
            if (!body.Roll(ref p, ref f, Speed, wheel, dt)) { Speed = 0f; return false; }        // the end of the ground
            through.RemoveWhere(c => c == null);
            for (int pass = 0; pass < 4; pass++)
            {
                float most = 0f; var way = Vector3.zero;
                foreach (var c in Touching(p, f))
                {
                    if (through.Contains(c) || beside.Contains(c)) continue;
                    if (c.gameObject.layer == Looks.PeopleLayer) { Speed = 0f; return false; }
                    var loose = c.attachedRigidbody;
                    if (loose != null && !loose.isKinematic) { Push(loose); continue; }
                    if (!Physics.ComputePenetration(box, p + f * boxMiddle, f, c, c.transform.position, c.transform.rotation, out var away, out float deep) || Mathf.Abs(away.y) > 0.7f) continue;
                    away.y = 0f;
                    if (deep > most) { most = deep; way = away.normalized; }
                }
                if (most <= 0.0005f) { at = p; frame = f; Freed(); return true; }
                p += way * (most + 0.002f);                                       // slides along walls
                Bump(way);
            }
            Speed = 0f;
            return false;
        }

        /// <summary>What it stood in when the player got in is solid again once the car is clear of it.</summary>
        void Freed()
        {
            if (through.Count > 0) through.IntersectWith(Touching(at, frame));
        }

        /// <param name="way">Out of whatever it hit.</param>
        void Bump(Vector3 way)
        {
            float into = Mathf.Clamp01(-Vector3.Dot(way, frame * Vector3.forward) * Mathf.Sign(Speed)), was = Speed;
            Speed *= Mathf.Sqrt(1f - into * into);
            if (into < 0.5f || Mathf.Abs(was) < 4f || bumped > 0f) return;
            bumped = 0.5f; Speed -= was * 0.15f;
            float hard = Mathf.Clamp01(Mathf.Abs(was) * into / 16f);
            AudioBank.Play("Thud", 0.35f + 0.5f * hard, 1.1f - 0.3f * hard, Middle);
            session.camera.Shake(0.25f + 0.6f * hard, 0.3f);
        }

        void Push(Rigidbody b)
        {
            var want = frame * Vector3.forward * (Speed * 0.9f) + Vector3.up * (Mathf.Abs(Speed) * 0.12f); var now = b.GetPointVelocity(b.worldCenterOfMass);
            if (Vector3.Dot(now, want) < want.sqrMagnitude) b.AddForce(want - now, ForceMode.VelocityChange);
        }

        // ---- Traffic ----

        readonly HashSet<ObjectView> driven = new HashSet<ObjectView>(), waiting = new HashSet<ObjectView>();
        readonly Dictionary<ObjectView, Vector3> going = new Dictionary<ObjectView, Vector3>();

        /// <summary>How much of its speed a car that drives by itself keeps: less when the player's car, or one waiting for it, is in the way.</summary>
        public float Pace(ObjectView v)
        {
            if (v == car || v.data.drive == null || !On && driven.Count == 0 || !going.TryGetValue(v, out var way)) return 1f;
            float room = float.MaxValue;
            if (On) room = Room(v, way, car);
            foreach (var x in driven) if (x != car) room = Mathf.Min(room, Room(v, way, x));
            foreach (var x in waiting) if (x != v) room = Mathf.Min(room, Room(v, way, x));
            float pace = Mathf.Clamp01((room - 1.5f) / 6f);
            if (pace < 0.02f) pace = 0f;
            if (pace < 0.5f) waiting.Add(v); else waiting.Remove(v);
            return pace;
        }

        /// <summary>Remembers which way it went.</summary>
        public void Went(ObjectView v, Vector3 by) { by.y = 0f; if (v.data.drive != null && by.sqrMagnitude > 1e-7f && by.sqrMagnitude < 25f) going[v] = by.normalized; }

        /// <summary>Metres between the front of one car and another ahead of it.</summary>
        float Room(ObjectView v, Vector3 way, ObjectView other)
        {
            if (other.go == null || !other.go.activeInHierarchy) return float.MaxValue;
            Chassis a = Size(v), b = Size(other); var gap = Centre(other, b) - Centre(v, a); var side = new Vector3(way.z, 0f, -way.x);
            float ahead = Vector3.Dot(gap, way);
            if (ahead <= 0f || Mathf.Abs(gap.y) > a.half.y + b.half.y || Mathf.Abs(Vector3.Dot(gap, side)) > a.half.x + Across(other, b, side) + 0.15f) return float.MaxValue;
            return ahead - a.half.z - Across(other, b, way);
        }

        static Vector3 Centre(ObjectView v, Chassis c) => v.t.position + v.t.rotation * Quaternion.Inverse(c.sit) * c.middle;
        static float Across(ObjectView v, Chassis c, Vector3 way)
        {
            var q = v.t.rotation * Quaternion.Inverse(c.sit);
            return Mathf.Abs(Vector3.Dot(q * Vector3.right, way)) * c.half.x + Mathf.Abs(Vector3.Dot(q * Vector3.forward, way)) * c.half.z;
        }
    }
}
