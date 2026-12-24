using UnityEngine;

namespace StoryMaker
{
    /// <summary>Decides where the camera is while playing: following the player, on a placed shot, or framing a conversation.</summary>
    public sealed class CameraDirector
    {
        struct Shot { public Vector3 pos; public Quaternion rot; public float fov; }
        enum Mode { Player, Placed, Talk }

        readonly PlaySession session;
        readonly Camera cam;
        public float yaw, pitch = 12f, sensitivity = 1f;
        float distance = 3.4f, reach = 3.4f;
        Mode mode = Mode.Player;
        Shot now, from; float blend = 1f, blendTime = 1f;
        // Placed shot
        ObjectView placed; ObjectView lookAt; Person lookAtPerson;
        CameraMove move; float moveTime;
        Recorder film;                                   // the author is recording something, whatever the story says
        // Conversation
        Person speaker, listener; string framing; float release = -1f; Shot talkShot; Mode before;
        float shake, shakeTime, shakeLength = 1f;
        public float Bars { get; private set; }
        /// <summary>Taking aim: closer in, with this field of view. 0 = not aiming.</summary>
        public float aimFov;
        float zoom, zoomFov = 40f, kick;
        public Quaternion Looking => Quaternion.Euler(pitch, yaw, 0);
        public Vector3 Position => now.pos;
        bool wantBars; float shoulder;
        /// <summary>Set by a cutscene, which decides about the bars for every shot inside it.</summary>
        public bool? cutsceneBars;

        const float PlayerFov = 60f;

        public CameraDirector(PlaySession session, Camera cam) { this.session = session; this.cam = cam; }

        public bool OnPlayer => film == null && mode == Mode.Player;
        public bool Blending => blend < 1f;
        /// <summary>No placed shot is in use, so conversations may frame themselves.</summary>
        public bool Free => film == null && (mode == Mode.Player || mode == Mode.Talk && before == Mode.Player);

        // ---- Orders ----

        /// <summary>Jumps straight behind the player, for scene starts and teleports.</summary>
        public void Snap(float facing)
        {
            yaw = facing; pitch = 12f; reach = distance; zoom = kick = 0f;
            mode = Mode.Player; blend = 1f; release = -1f; wantBars = false; placed = null; cutsceneBars = null;
        }

        void Begin(Mode m, float seconds)
        {
            from = now; mode = m;
            blendTime = Mathf.Max(0.0001f, seconds); blend = seconds <= 0f ? 1f : 0f;
        }

        /// <param name="play">A recorded movement to play, starting now.</param>
        public void Place(ObjectView camera, float seconds, bool bars, ObjectView look, Person lookPerson, CameraMove play = null)
        {
            move = play; moveTime = 0f;
            placed = camera; lookAt = look; lookAtPerson = lookPerson; release = -1f;
            wantBars = bars;
            Begin(Mode.Placed, seconds);
        }

        public void Back(float seconds)
        {
            wantBars = false; placed = null; release = -1f; before = Mode.Player;
            if (mode != Mode.Player) Begin(Mode.Player, seconds);
        }

        public void Talk(Person who, Person other, string how)
        {
            release = -1f;
            if (mode == Mode.Talk && speaker == who && framing == how) return;
            if (mode != Mode.Talk) before = mode;
            speaker = who; listener = other; framing = how;
            talkShot = FrameTalk();
            Begin(Mode.Talk, mode == Mode.Talk ? 0.45f : 0.6f);
        }

        /// <summary>The line is over. Waits a moment in case another one follows, so the camera doesn't bounce.</summary>
        public void TalkOver() { if (mode == Mode.Talk) release = 0.25f; }

        /// <summary>The player is somewhere else all at once, so the view glides over there.</summary>
        public void Ease(float seconds) { if (mode == Mode.Player) Begin(Mode.Player, seconds); }

        /// <summary>The player got into a car.</summary>
        public void Ride(float heading) { rest = 10f; if (mode == Mode.Player && Mathf.Abs(Mathf.DeltaAngle(yaw, heading)) > 100f) yaw = heading; Ease(0.7f); }

        public void Kick(float degrees) { pitch = Mathf.Max(-80f, pitch - degrees); kick += degrees; }

        /// <summary>Hands the camera to the author, to fly or to follow what they steer.</summary>
        public void Film(Recorder by) { film = by; session.player.person.view.ShadowOnly(false); }

        public void Shake(float strength, float seconds) { shake = Mathf.Max(shake, strength); shakeTime = shakeLength = Mathf.Max(0.05f, seconds); }

        // ---- Every frame ----

        public void Tick(float dt, bool canLook)
        {
            if (film != null)
            {
                film.Tick(dt, sensitivity, canLook, out var at, out var facing, out var view);
                cam.transform.SetPositionAndRotation(at, facing); cam.fieldOfView = view;
                Bars = film.bars ? 1f : 0f;
                return;
            }
            if (canLook && mode == Mode.Player)
            {
                var d = Keys.Look(dt) * (sensitivity * Mathf.Lerp(1f, zoomFov / PlayerFov, zoom));
                if (d.sqrMagnitude > 0.01f) rest = 0f;
                yaw = Mathf.Repeat(yaw + d.x, 360f);
                pitch = Mathf.Clamp(pitch - d.y, session.player.firstPerson ? -80f : -35f, session.player.firstPerson ? 80f : 70f);
                distance = Mathf.Clamp(distance - Keys.Scroll * 0.5f, 1.4f, 7f);
            }
            session.player.yaw = yaw;
            if (aimFov > 0f) zoomFov = aimFov;
            zoom = Mathf.MoveTowards(zoom, aimFov > 0f && mode == Mode.Player ? 1f : 0f, dt / 0.16f);
            // The view jumps up a little with each shot and comes most of the way back.
            if (kick > 0.001f) { float back = kick * (1f - Mathf.Exp(-9f * dt)); kick -= back; pitch = Mathf.Min(80f, pitch + back * 0.8f); }
            if (release > 0f && (release -= dt) <= 0f && mode == Mode.Talk) Begin(before == Mode.Placed && placed != null ? Mode.Placed : Mode.Player, 0.6f);
            if (mode == Mode.Placed && placed == null) Begin(Mode.Player, 0.5f);

            Shot want = mode == Mode.Placed ? Placed() : mode == Mode.Talk ? talkShot : Follow(dt);
            blend = Mathf.Min(1f, blend + dt / blendTime);
            float k = Mathf.SmoothStep(0f, 1f, blend);
            now = blend >= 1f ? want : new Shot { pos = Vector3.Lerp(from.pos, want.pos, k), rot = Quaternion.Slerp(from.rot, want.rot, k), fov = Mathf.Lerp(from.fov, want.fov, k) };

            var pos = now.pos; var rot = now.rot;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float a = shake * Mathf.Clamp01(shakeTime / shakeLength), t = Time.time * 26f;
                Vector3 n = new Vector3(MathX.Noise(t, 0, 0) - 0.5f, MathX.Noise(0, t, 5) - 0.5f, MathX.Noise(5, 9, t) - 0.5f);
                pos += rot * n * (0.22f * a); rot *= Quaternion.Euler(n.y * 5f * a, n.x * 5f * a, n.z * 7f * a);
                if (shakeTime <= 0f) shake = 0f;
            }
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = now.fov;
            moveTime += dt;
            Bars = Mathf.MoveTowards(Bars, cutsceneBars ?? wantBars ? 1f : 0f, dt * 2.5f);
            session.player.person.view.ShadowOnly(session.player.firstPerson && mode == Mode.Player && blend > 0.75f);
        }

        float rest;                                      // seconds since the player last looked around

        /// <summary>Behind the car they are driving, or just above it in first person.</summary>
        Shot Chase(float dt)
        {
            var d = session.driving; float fast = Mathf.Clamp01(Mathf.Abs(d.Speed) / d.Top); bool first = session.player.firstPerson;
            if (dt > 0f && first) yaw = Mathf.Repeat(yaw + d.Turned, 360f);
            // It swings back behind the car when the mouse has been still for a moment.
            if ((rest += dt) > 1.2f && Mathf.Abs(d.Speed) > 1f)
            {
                float k = 1f - Mathf.Exp(-3f * dt);
                yaw = Mathf.Repeat(Mathf.LerpAngle(yaw, d.Heading, k), 360f); pitch = Mathf.Lerp(pitch, first ? 4f : 13f, k * 0.6f);
            }
            var look = Quaternion.Euler(pitch, yaw, 0);
            if (first) return new Shot { pos = d.Roof, rot = look, fov = 66f + 8f * fast };
            var aim = d.Middle + Vector3.up * (d.Half.y * 0.7f);
            float want = Mathf.Clamp(d.Half.magnitude * 2.4f + 0.8f, 2f, 30f) * distance / 3.4f;
            if (Physics.SphereCast(aim, 0.2f, look * Vector3.back, out var hit, want, Looks.SolidMask, QueryTriggerInteraction.Ignore)) want = Mathf.Max(0.5f, hit.distance);
            reach = want < reach ? want : Mathf.MoveTowards(reach, want, 9f * dt);
            return new Shot { pos = aim + look * Vector3.back * reach, rot = look, fov = PlayerFov + 9f * fast };
        }

        Shot Follow(float dt)
        {
            if (session.driving.On) return Chase(dt);
            var p = session.player.person; var t = p.t;
            float h = p.view.Height;
            var look = Quaternion.Euler(pitch, yaw, 0);
            if (session.player.firstPerson)
                return new Shot { pos = t.position + Vector3.up * (p.view.Visible ? Mathf.Lerp(h * 0.93f, p.Eyes.y - t.position.y, 0.6f) : h * 0.93f) + Quaternion.Euler(0, t.eulerAngles.y, 0) * Vector3.forward * 0.08f, rot = look, fov = Mathf.Lerp(68f, zoomFov, zoom) };
            shoulder = Mathf.MoveTowards(shoulder, p.view.Armed && p.view.ready ? 1f : 0f, dt * 4f);
            var head = t.position + Vector3.up * (p.down ? h * 0.45f : h * 0.88f);
            var aim = head + Quaternion.Euler(0, yaw, 0) * Vector3.right * (Mathf.Lerp(0.28f, 0.42f, Mathf.Max(zoom, shoulder)) * h / 1.7f);
            if (Physics.Linecast(head, aim, Looks.SolidMask, QueryTriggerInteraction.Ignore)) aim = head;
            float want = Mathf.Lerp(distance, Mathf.Min(distance, 1.7f), zoom) * h / 1.7f;
            // Pull in quickly when something is in the way, ease back out slowly.
            if (Physics.SphereCast(aim, 0.17f, look * Vector3.back, out var hit, want, Looks.SolidMask, QueryTriggerInteraction.Ignore)) want = Mathf.Max(0.25f, hit.distance);
            reach = want < reach ? want : Mathf.MoveTowards(reach, want, 5f * dt);
            return new Shot { pos = aim + look * Vector3.back * reach, rot = look, fov = Mathf.Lerp(PlayerFov, zoomFov, zoom) };
        }

        Shot Placed()
        {
            var s = new Shot { pos = placed.t.position, rot = placed.t.rotation, fov = placed.data.camera != null ? Mathf.Clamp(placed.data.camera.fov, 5f, 120f) : 50f };
            if (move != null) CameraOperator.At(CameraMoves.At(move, moveTime), placed.t, s.fov, out s.pos, out s.rot, out s.fov);
            Vector3? at = lookAtPerson != null ? lookAtPerson.Eyes : lookAt != null ? lookAt.Eyes : (Vector3?)null;
            if (at.HasValue && (at.Value - s.pos).sqrMagnitude > 0.01f) s.rot = Quaternion.LookRotation(at.Value - s.pos);
            return s;
        }

        /// <summary>Picks a clear angle on whoever is speaking.</summary>
        Shot FrameTalk()
        {
            var eyes = speaker.Eyes; float size = speaker.view.Height / 1.7f;
            var toward = listener != null && listener != speaker ? listener.Eyes - eyes : speaker.t.forward;
            toward.y = 0; if (toward.sqrMagnitude < 0.01f) toward = speaker.t.forward; toward.Normalize();
            var side = Vector3.Cross(Vector3.up, toward);
            bool shoulder = framing == "Over shoulder" && listener != null && listener != speaker;
            Shot best = default; float bestClear = -1f;
            foreach (float s in new[] { 1f, -1f })
            {
                var aim = eyes + Vector3.down * (shoulder ? 0.06f : 0.05f) * size;
                var pos = shoulder ? listener.Eyes + toward * 0.75f + side * (0.42f * s) + Vector3.up * 0.1f : eyes + toward * (1.05f * size) + side * (0.42f * s * size) + Vector3.down * 0.02f;
                float want = Vector3.Distance(aim, pos), clear = want;
                if (Physics.SphereCast(aim, 0.1f, (pos - aim).normalized, out var hit, want, Looks.SolidMask, QueryTriggerInteraction.Ignore)) clear = hit.distance;
                if (clear / want <= bestClear + 0.01f) continue;
                bestClear = clear / want;
                pos = aim + (pos - aim).normalized * Mathf.Max(0.35f, clear);
                best = new Shot { pos = pos, rot = Quaternion.LookRotation(aim - pos + side * (shoulder ? 0.12f * s : 0f)), fov = shoulder ? 42f : 38f };
            }
            return best;
        }

        /// <summary>For the very first frame, before anything has moved.</summary>
        public void Prime() { now = Follow(0f); }
    }
}
