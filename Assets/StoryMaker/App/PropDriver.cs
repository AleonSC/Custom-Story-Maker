using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// Lets the author move a prop by hand and remembers where it went. Driving follows the ground and steers like a car;
    /// flying goes anywhere, with the prop turned by the mouse. The camera stays behind it.
    /// </summary>
    public sealed class PropDriver : Recorder
    {
        const int IgnoreRaycast = 2;

        readonly ObjectView prop; readonly Transform on; readonly bool fly, settle;
        // Kept in the space of whatever the prop is attached to, so it can be steered around a moving ship.
        Vector3 pos; Quaternion rot;
        Vector3 home, homeRot; Quaternion facing;           // where it stands in the scene; the recording is measured from there
        // Its size along the way it drives, and how it sits on the ground.
        readonly Vector3 middle, half; readonly Quaternion sit; readonly float above, size;
        float speed, wheel; Vector3 glide; Vector2 turn; float length;
        float yaw, pitch = 18f, far, near, idle;

        public override string Controls => fly
            ? "WASD to move · E / Q for up / down · Hold the right mouse button to turn it · Mouse to look around · Shift for fast, C for slow"
            : "W / S to drive · A / D to steer · Mouse to look around · Scroll for distance · Shift for fast, C for slow";
        protected override bool Loops => true;
        public override bool Back => phase == Phase.Recording && length > half.z * 4f && CameraMoves.Meet(samples[0].at, samples[samples.Count - 1].at, length);

        /// <param name="standing">Where it is when the scene opens. It may be somewhere else by now.</param>
        public PropDriver(World world, ObjectView prop, FilmJob job, SceneObject standing, bool bars)
        {
            this.prop = prop; this.bars = bars; fly = job.fly; on = prop.t.parent;
            var d = prop.data;
            settle = job.settle && d.pos == standing.pos && d.rot == standing.rot;
            home = standing.pos; homeRot = standing.rot; facing = MathX.Euler(homeRot);
            PropMoves.Halt(d);
            if (prop.body != null) prop.body.isKinematic = true;
            // It has to be there to be steered, even if it only appears later.
            for (var v = prop; v != null; v = world.Get(v.data.parent)) { v.data.hidden = false; v.go.SetActive(true); }
            // Nothing should mistake it for the ground it drives on, or for a wall in front of the camera.
            foreach (var v in world.Tree(prop)) if (v.go.layer == 0) v.go.layer = IgnoreRaycast;

            pos = d.pos; rot = MathX.Euler(d.rot);
            if (settle && job.last != null) { pos = d.pos = job.last.pos; d.rot = job.last.rot; rot = MathX.Euler(d.rot); }
            prop.Place();
            var at = on.TransformPoint(pos); var now = on.rotation * rot;
            Measure(prop.t, now, out var full, out _);
            // Things drive forwards, unless they are clearly longer the other way, like a train seen from the side.
            bool sideways = full.x > full.z * 2.5f;
            yaw = Heading(now * (sideways ? Vector3.right : Vector3.forward));
            var level = Quaternion.Euler(0, yaw, 0);
            sit = Quaternion.Angle(now * Quaternion.Inverse(level), Quaternion.identity) < 45f || sideways && (now * Vector3.up).y > 0.7f
                ? Quaternion.Euler(0, sideways ? -90f : 0f, 0) : Quaternion.Inverse(level) * now;
            Measure(prop.t, now * Quaternion.Inverse(sit), out half, out middle);
            size = Mathf.Clamp(Mathf.Sqrt(half.z * 0.5f), 0.35f, 1.5f);
            far = near = Mathf.Clamp(half.magnitude * 2.6f + 0.6f, 0.8f, 45f);
            above = Navigator.Ground(at, out var y, 0.5f, 6f) ? Mathf.Max(0f, at.y - y) : 0f;
        }

        static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;

        /// <summary>Half its size and where its middle is, seen along the given directions.</summary>
        static void Measure(Transform t, Quaternion along, out Vector3 half, out Vector3 middle)
        {
            var q = Quaternion.Inverse(along); Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            foreach (var r in t.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.gameObject.layer == Looks.HandleLayer) continue;
                var b = r.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1));
                    var p = q * (r.transform.TransformPoint(corner) - t.position);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            bool any = lo.x <= hi.x;
            half = any ? Vector3.Max((hi - lo) / 2f, Vector3.one * 0.05f) : Vector3.one * 0.25f; middle = any ? (hi + lo) / 2f : Vector3.zero;
        }

        // ---- Recording ----

        protected override Take Start()
        {
            if (settle) { home = pos; homeRot = MathX.ToEuler(rot); facing = MathX.Euler(homeRot); }
            length = 0f; Sample();
            return new Take { pos = home, rot = homeRot };
        }

        void Sample() => samples.Add(new CameraMoves.Sample { time = time, at = PropMoves.From(home, facing, pos, rot) });

        // ---- Every frame ----

        public override void Tick(float dt, float sensitivity, bool steer, out Vector3 at, out Quaternion look, out float view)
        {
            view = 60f;
            if (phase == Phase.Review)
            {
                float t = Replay(dt);
                PropMoves.Place(home, facing, CameraMoves.At(take.move, t, CanJoin && Join), out pos, out rot);
                if (!fly) yaw = t <= 0f && !(CanJoin && Join) ? Front : Mathf.LerpAngle(yaw, Front, Ease(2.5f, dt));
            }
            else
            {
                bool turning = fly && steer && Keys.Grab; var mouse = steer ? Keys.Look(dt) * sensitivity : Vector2.zero;
                if (!turning)
                {
                    yaw += mouse.x; pitch = Mathf.Clamp(pitch - mouse.y, -25f, 85f);
                    if (mouse.sqrMagnitude > 1e-4f) idle = 0f;
                }
                if (steer) far = Mathf.Clamp(far * Mathf.Exp(-Keys.Zoom(dt)), 0.5f, 60f);
                var stick = steer ? Keys.Move : Vector2.zero;
                if (fly) Fly(dt, stick, steer ? Keys.Rise : 0f, turning ? mouse : Vector2.zero);
                else
                {
                    Drive(dt, stick);
                    // Back behind it, once the author has stopped looking around.
                    if ((idle += dt) > 1.2f && Mathf.Abs(speed) > 0.3f) yaw = Mathf.LerpAngle(yaw, Front, Ease(2.5f, dt));
                }
                if (phase == Phase.Recording) { time += dt; Sample(); length += (samples[samples.Count - 1].at.pos - samples[samples.Count - 2].at.pos).magnitude; }
            }
            var d = prop.data; d.pos = pos; d.rot = MathX.ToEuler(rot);
            prop.Place(); prop.Roll(dt);

            // The camera pulls in quickly when something is in the way, and eases back out.
            look = Quaternion.Euler(pitch, yaw, 0);
            var focus = on.TransformPoint(pos) + Frame * middle + Vector3.up * (half.y * 0.5f);
            float want = far;
            if (Physics.SphereCast(focus, 0.2f, look * Vector3.back, out var hit, want, Looks.SolidMask, QueryTriggerInteraction.Ignore)) want = Mathf.Max(0.4f, hit.distance);
            near = want < near ? want : Mathf.MoveTowards(near, want, (4f + far) * dt);
            at = focus + look * Vector3.back * near;
        }

        /// <summary>The way it drives, tilted with the ground.</summary>
        Quaternion Frame => on.rotation * rot * Quaternion.Inverse(sit);
        float Front => Heading(Frame * Vector3.forward);

        void Fly(float dt, Vector2 stick, float rise, Vector2 mouse)
        {
            var to = Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y) + Vector3.up * rise;
            glide = Vector3.Lerp(glide, Vector3.ClampMagnitude(to, 1f) * ((Keys.Fast ? 14f : Keys.Slow ? 1f : 4.5f) * size), Ease(4f, dt));
            pos += on.InverseTransformVector(glide * dt);
            turn += mouse; var now = turn * Ease(10f, dt); turn -= now;
            rot = Quaternion.Inverse(on.rotation) * (Quaternion.AngleAxis(now.x, Vector3.up) * Quaternion.AngleAxis(-now.y, Quaternion.Euler(0, yaw, 0) * Vector3.right) * (on.rotation * rot));
        }

        void Drive(float dt, Vector2 stick)
        {
            float top = 18f * size, want = stick.y * (stick.y < 0f ? 0.5f : 1f) * (Keys.Fast ? top : (Keys.Slow ? 2.5f : 8f) * size);
            speed = Mathf.MoveTowards(speed, want, (want * speed < 0f ? 15f : 6f) * size * dt);
            wheel = Mathf.Lerp(wheel, stick.x * Mathf.Lerp(34f, 9f, Mathf.Abs(speed) / top), Ease(5f, dt));

            // It turns round its back wheels, like a car does.
            var frame = Frame; float heading = Heading(frame * Vector3.forward), axles = half.z * 1.2f;
            float bend = Mathf.Clamp(speed / axles * Mathf.Tan(wheel * Mathf.Deg2Rad) * Mathf.Rad2Deg, -140f, 140f) * dt;
            Vector3 was = Quaternion.Euler(0, heading, 0) * Vector3.forward, now = Quaternion.Euler(0, heading + bend, 0) * Vector3.forward;
            var at = on.TransformPoint(pos) + was * (speed * dt) + (now - was) * (axles / 2f);
            frame = Quaternion.AngleAxis(bend, Vector3.up) * frame;

            // The ground is felt at the front, the back and both sides, a little above and well below where the slope so far says it is.
            Vector3 foot = at + Vector3.down * above, up = frame * Vector3.up, right = Vector3.Cross(Vector3.up, now);
            Vector3 l = now * (half.z * 0.6f), w = right * (half.x * 0.6f), c = now * middle.z + right * middle.x;
            float climb = Mathf.Clamp(half.z * 0.4f, 0.12f, 0.7f);
            float Height(Vector3 off)
            {
                var p = foot + off; p.y -= (up.x * off.x + up.z * off.z) / up.y;
                return Navigator.Ground(p, out var y, climb, 6f) ? y : p.y;
            }
            float front = Height(c + l), back = Height(c - l), one = Height(c + w), other = Height(c - w);
            var slope = Vector3.Cross(l * 2f + Vector3.up * (front - back), w * 2f + Vector3.up * (one - other)).normalized;
            if (slope.y < 0.75f) slope = up;                                      // a wall or a cliff edge
            frame = Quaternion.Slerp(frame, Quaternion.LookRotation(Vector3.ProjectOnPlane(now, slope), slope), Ease(18f, dt));
            float ground = (front + back + one + other) / 4f + (slope.x * c.x + slope.z * c.z) / slope.y;
            at.y = Mathf.MoveTowards(foot.y, ground, (Mathf.Abs(speed) * 0.7f + 2.5f) * dt) + above;

            pos = on.InverseTransformPoint(at); rot = Quaternion.Inverse(on.rotation) * frame * sit;
        }
    }
}
