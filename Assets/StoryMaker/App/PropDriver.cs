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
        readonly Chassis body;
        float speed, wheel; Vector3 glide; Vector2 turn; float length;
        float yaw, pitch = 18f, far, near, idle;

        public override string Controls => fly
            ? "WASD to move · E / Q for up / down · Hold the right mouse button to turn it · Mouse to look around · Shift for fast, C for slow"
            : "W / S to drive · A / D to steer · Mouse to look around · Scroll for distance · Shift for fast, C for slow";
        protected override bool Loops => true;
        public override bool Back => phase == Phase.Recording && length > body.half.z * 4f && CameraMoves.Meet(samples[0].at, samples[samples.Count - 1].at, length);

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
            body = new Chassis(prop.t, on.rotation * rot, out yaw);
            far = near = Mathf.Clamp(body.half.magnitude * 2.6f + 0.6f, 0.8f, 45f);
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
            var focus = on.TransformPoint(pos) + Frame * body.middle + Vector3.up * (body.half.y * 0.5f);
            float want = far;
            if (Physics.SphereCast(focus, 0.2f, look * Vector3.back, out var hit, want, Looks.SolidMask, QueryTriggerInteraction.Ignore)) want = Mathf.Max(0.4f, hit.distance);
            near = want < near ? want : Mathf.MoveTowards(near, want, (4f + far) * dt);
            at = focus + look * Vector3.back * near;
        }

        /// <summary>The way it drives, tilted with the ground.</summary>
        Quaternion Frame => on.rotation * rot * Quaternion.Inverse(body.sit);
        float Front => Chassis.Heading(Frame * Vector3.forward);

        void Fly(float dt, Vector2 stick, float rise, Vector2 mouse)
        {
            var to = Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y) + Vector3.up * rise;
            glide = Vector3.Lerp(glide, Vector3.ClampMagnitude(to, 1f) * ((Keys.Fast ? 14f : Keys.Slow ? 1f : 4.5f) * body.size), Ease(4f, dt));
            pos += on.InverseTransformVector(glide * dt);
            turn += mouse; var now = turn * Ease(10f, dt); turn -= now;
            rot = Quaternion.Inverse(on.rotation) * (Quaternion.AngleAxis(now.x, Vector3.up) * Quaternion.AngleAxis(-now.y, Quaternion.Euler(0, yaw, 0) * Vector3.right) * (on.rotation * rot));
        }

        void Drive(float dt, Vector2 stick)
        {
            float size = body.size, top = 18f * size, want = stick.y * (stick.y < 0f ? 0.5f : 1f) * (Keys.Fast ? top : (Keys.Slow ? 2.5f : 8f) * size);
            speed = Mathf.MoveTowards(speed, want, (want * speed < 0f ? 15f : 6f) * size * dt);
            wheel = Mathf.Lerp(wheel, stick.x * Mathf.Lerp(34f, 9f, Mathf.Abs(speed) / top), Ease(5f, dt));
            var at = on.TransformPoint(pos); var frame = Frame;
            body.Roll(ref at, ref frame, speed, wheel, dt);
            pos = on.InverseTransformPoint(at); rot = Quaternion.Inverse(on.rotation) * frame * body.sit;
        }
    }
}
