using UnityEngine;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>The character the player steers.</summary>
    public sealed class PlayerControl
    {
        public readonly GameObject go;
        public readonly Person person;
        public readonly CharacterController body;
        public bool firstPerson;
        public float yaw;                                // which way "forward" is, set by the camera
        public bool facing;                              // keeps facing that way while walking, for aiming
        public bool slow;                                // taking aim

        readonly PlaySession session;
        Vector3 speed; float fall, airTime;
        Transform platform; Vector3 onPlatform, platformAt; float platformYaw;
        Vector3 safe; float height;

        public PlayerControl(PlaySession session, CharacterDef design)
        {
            this.session = session;
            go = new GameObject("Player") { layer = Looks.PeopleLayer };
            go.transform.SetParent(session.world.root, false);
            body = go.AddComponent<CharacterController>();
            go.AddComponent<PlayerPush>();
            var view = new CharacterView(go.transform);
            view.Set(design);
            person = new Person(session, ActionCatalog.Player, go.transform, view, null);
            Fit();
        }

        public void Dispose() { person.view.Dispose(); Object.Destroy(go); }

        void Fit()
        {
            float h = Mathf.Max(0.6f, person.view.Height);
            if (Mathf.Approximately(h, height)) return;
            height = h;
            body.height = h; body.radius = 0.24f * h / 1.7f; body.center = new Vector3(0, h / 2f + 0.02f, 0);
            body.stepOffset = 0.35f * Mathf.Min(1f, h / 1.7f); body.slopeLimit = 50f; body.skinWidth = 0.03f; body.minMoveDistance = 0f;
        }

        public void Put(Vector3 at, Quaternion q)
        {
            body.enabled = false;
            go.transform.SetPositionAndRotation(at, q);
            body.enabled = true;
            speed = Vector3.zero; fall = 0f; platform = null; safe = at;
        }

        // ---- In a car ----

        /// <summary>Out of sight and out of the way of physics while they are at the wheel.</summary>
        public void Board() { body.enabled = false; platform = null; person.view.StopPlaying(); person.view.Hide(true); }
        public void Sit(Vector3 at, float yaw) { person.Settle(); person.view.gait = null; go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); }
        public void Alight(Vector3 at, Quaternion q) { person.view.Hide(false); person.view.anim = "Idle"; Put(at, q); }

        public void Tick(float dt, bool frozen)
        {
            Fit();
            var t = go.transform; var view = person.view;
            if (person.Walking || person.directed > 0 && !body.enabled)
            {
                // The story is moving us, so step out of the way of physics until it has finished.
                if (body.enabled) body.enabled = false;
                person.Tick(dt);
                return;
            }
            if (!body.enabled) { body.enabled = true; fall = 0f; }
            Ride();

            var def = session.story.player;
            var stick = frozen ? Vector2.zero : Keys.Move;
            bool run = def.canRun && !slow && Keys.Run && stick.sqrMagnitude > 0.2f;
            var want = Quaternion.Euler(0, yaw, 0) * new Vector3(stick.x, 0, stick.y) * (run ? def.runSpeed : def.walkSpeed * (slow ? 0.7f : 1f));
            speed = Vector3.MoveTowards(speed, want, (body.isGrounded ? 22f : 8f) * dt);

            if (body.isGrounded) { airTime = 0f; if (fall < 0f) fall = -2f; } else airTime += dt;
            if (!frozen && def.canJump && airTime < 0.12f && Keys.Jump) { fall = Mathf.Sqrt(2f * 14f * Mathf.Max(0.05f, def.jumpHeight)); airTime = 1f; view.StopPlaying(); }
            fall += Physics.gravity.y * dt; fall = Mathf.Max(fall, -40f);
            body.Move((speed + Vector3.up * fall) * dt);
            if ((body.collisionFlags & CollisionFlags.Above) != 0 && fall > 0f) fall = 0f;

            // Face the way we are going, or where we are looking in first person.
            float flat = Navigator.Flat(speed);
            view.stride = 0f;
            if (person.down) { }
            else if (firstPerson && !frozen) t.rotation = Quaternion.Euler(0, yaw, 0);
            else if (facing && !frozen) t.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(t.eulerAngles.y, yaw, 900f * dt), 0);
            else if (flat > 0.2f) t.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(t.eulerAngles.y, Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg, 620f * dt), 0);
            else person.Tick(dt);

            if (flat > 0.25f && (firstPerson || facing) && !frozen) view.stride = Mathf.DeltaAngle(t.eulerAngles.y, Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg);
            bool falling = airTime > 0.25f;
            view.gait = falling ? "Fall" : flat > 0.25f ? (flat > (def.walkSpeed + def.runSpeed) * 0.5f && flat > 3f ? "Run" : "Walk") : null;
            view.groundSpeed = flat;
            if (view.gait != null && view.Playing == null && !person.down && PoseNames.IsHeld(view.anim)) view.anim = "Idle";     // stand up when walking away

            if (body.isGrounded && !falling) { if (Time.frameCount % 20 == 0) safe = t.position; }
            if (t.position.y < -30f + Mathf.Min(0f, session.world.around.Height(t.position))) { Put(safe + Vector3.up * 0.2f, t.rotation); session.Notify("You fell out of the world, so you were put back."); }
            Stand();
        }

        /// <summary>Whether we are standing on this, or on something attached to it.</summary>
        public bool On(Transform t) => platform != null && platform.IsChildOf(t);

        /// <summary>Remembers what we are standing on.</summary>
        void Stand()
        {
            var t = go.transform;
            if (body.isGrounded && Physics.Raycast(t.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.7f, Looks.SolidMask, QueryTriggerInteraction.Ignore))
            {
                platform = hit.collider.transform;
                platformAt = t.position; onPlatform = platform.InverseTransformPoint(platformAt); platformYaw = platform.eulerAngles.y;
            }
            else platform = null;
        }

        /// <summary>Moves along with lifts, turntables and anything else under our feet.</summary>
        void Ride()
        {
            if (platform == null) return;
            var d = platform.TransformPoint(onPlatform) - platformAt;
            float turn = Mathf.DeltaAngle(platformYaw, platform.eulerAngles.y);
            if (d.sqrMagnitude > 1e-8f && d.sqrMagnitude < 4f) body.Move(d);
            if (Mathf.Abs(turn) > 0.001f) go.transform.Rotate(0, turn, 0, Space.World);
        }
    }
}
