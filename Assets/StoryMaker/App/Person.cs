using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Someone in the running story, the player included: walking, turning, and what they do when nobody is directing them.</summary>
    public sealed class Person
    {
        public readonly string id;
        public readonly Transform t;
        public readonly CharacterView view;
        public readonly ObjectView obj;                 // null for the player
        public string behaviour = "Stand";
        public bool talking;                            // in a conversation, so their own behaviour waits
        public bool down;                               // defeated
        public bool fighting;                           // the fight decides what they do
        public Vector3? face;                           // keeps looking here, even while walking another way
        /// <summary>How many story actions are directing them right now.</summary>
        public int directed;

        readonly PlaySession session;
        readonly List<Vector3> route = new List<Vector3>();
        int corner; float speed, budget, held; Vector3 goal; string gait;
        float? turnTo;
        float think; Vector3 homeAt; int patrolAt;

        public bool Walking => route.Count > 0;
        public CharacterDef Def => view.def;
        public string Name => view.def != null ? view.def.name : "?";
        public bool IsPlayer => obj == null;
        public bool Present => t.gameObject.activeInHierarchy;

        public Person(PlaySession session, string id, Transform t, CharacterView view, ObjectView obj)
        {
            this.session = session; this.id = id; this.t = t; this.view = view; this.obj = obj;
            homeAt = t.position; think = Random.value;
            if (obj != null) behaviour = obj.data.actor.behaviour;
        }

        public Vector3 Eyes => view.Visible ? view.HeadBone.position + Vector3.up * (0.09f * view.Height / 1.75f) : t.position + Vector3.up * 1.6f;

        // ---- Orders ----

        public void WalkTo(Vector3 to, string how, float stopShort = 0f)
        {
            if (down) return;
            float size = view.model != null ? view.model.scale : 1f;
            gait = how; speed = (how == "Run" ? 4.4f : how == "Sneak" ? 1.0f : 1.65f) * size;
            session.nav.Route(t.position, to, route);
            if (stopShort > 0f) Shorten(stopShort);
            corner = 0; held = 0f; turnTo = null;
            goal = route.Count > 0 ? route[route.Count - 1] : t.position;
            float length = 0f; var p = t.position;
            foreach (var c in route) { length += (c - p).magnitude; p = c; }
            budget = length / speed * 1.7f + 3f;
        }

        void Shorten(float by)
        {
            while (route.Count > 0)
            {
                var prev = route.Count > 1 ? route[route.Count - 2] : t.position;
                var last = route[route.Count - 1];
                float d = Vector3.Distance(prev, last);
                if (d > by) { route[route.Count - 1] = Vector3.Lerp(last, prev, by / d); return; }
                by -= d; route.RemoveAt(route.Count - 1);
            }
        }

        public void Halt() { route.Clear(); if (view.gait != "Fall") view.gait = null; }

        /// <summary>Drops whatever they were on their way to.</summary>
        public void Settle() { Halt(); turnTo = null; }

        public void TurnTo(Vector3 at)
        {
            if (down) return;
            var d = at - t.position;
            if (Navigator.Flat(d) > 0.05f) turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        public bool Turning => turnTo.HasValue;

        public void Put(Vector3 at, float? yaw)
        {
            Halt(); turnTo = null;
            var q = yaw.HasValue ? Quaternion.Euler(0, yaw.Value, 0) : t.rotation;
            if (obj != null) obj.MoveTo(at, q); else session.player.Put(at, q);
            homeAt = at;
        }

        // ---- Every frame ----

        public void Tick(float dt)
        {
            if (!Present || down) { if (Walking) Halt(); return; }
            view.stride = 0f;
            if (Walking) Step(dt);
            else if (face.HasValue) { var d = face.Value - t.position; if (Navigator.Flat(d) > 0.1f) Rotate(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 420f * dt); }
            else if (turnTo.HasValue)
            {
                Rotate(turnTo.Value, 260f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, turnTo.Value)) < 1f) turnTo = null;
            }
            if (obj != null && !talking && directed == 0 && !fighting) Behave(dt);
        }

        void Rotate(float yaw, float max)
        {
            t.rotation = Quaternion.Euler(0, Mathf.MoveTowardsAngle(t.eulerAngles.y, yaw, max), 0);
            obj?.Remember();
        }

        void Step(float dt)
        {
            budget -= dt;
            if (budget <= 0f) { Put(goal, null); return; }
            // Wait politely if the player is standing right in the way.
            if (obj != null && held < 1.5f)
            {
                var gap = session.player.person.t.position - t.position;
                if (Navigator.Flat(gap) < 0.75f && Mathf.Abs(gap.y) < 1.2f && Vector3.Dot(gap.normalized, t.forward) > 0.5f) { held += dt; view.gait = null; return; }
            }
            float left = speed * dt;
            var p = t.position;
            while (left > 0f && corner < route.Count)
            {
                var d = route[corner] - p; float flat = Navigator.Flat(d);
                if (flat <= left) { p = new Vector3(route[corner].x, p.y, route[corner].z); left -= flat; corner++; continue; }
                p += new Vector3(d.x, 0, d.z) / flat * left; left = 0f;
                float way = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (face.HasValue && Navigator.Flat(face.Value - p) > 0.1f)
                {
                    Rotate(Mathf.Atan2(face.Value.x - p.x, face.Value.z - p.z) * Mathf.Rad2Deg, 420f * dt);
                    view.stride = Mathf.DeltaAngle(t.eulerAngles.y, way);
                }
                else Rotate(way, 420f * dt);
            }
            float want = corner < route.Count ? route[corner].y : goal.y;
            if (Navigator.Ground(p, out var y)) want = y;
            p.y = Mathf.MoveTowards(p.y, want, (speed + 2f) * dt);
            t.position = p; obj?.Remember();
            view.gait = gait; view.groundSpeed = speed;
            if (corner >= route.Count) Halt();
        }

        void Behave(float dt)
        {
            var me = session.player.person;
            float far = Vector3.Distance(me.t.position, t.position);
            view.lookAt = behaviour != "Stand" && far < 7f ? me.Eyes : (Vector3?)null;
            think -= dt;
            switch (behaviour)
            {
                case "Look at player":
                    if (far < 7f && !Walking && !PoseNames.IsHeld(view.anim))
                    {
                        var d = me.t.position - t.position;
                        if (Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg)) > 65f) TurnTo(me.t.position);
                    }
                    break;
                case "Follow player":
                    if (think > 0f) break;
                    think = 0.35f;
                    if (far > 2.6f) WalkTo(me.t.position, far > 6f ? "Run" : "Walk", 1.6f);
                    break;
                case "Patrol":
                    if (Walking || think > 0f || obj.data.actor.patrol.Count == 0) break;
                    var stop = session.world.Get(obj.data.actor.patrol[patrolAt++ % obj.data.actor.patrol.Count]);
                    think = 1.4f;
                    if (stop != null && Navigator.Flat(stop.t.position - t.position) > 0.3f) WalkTo(stop.t.position, "Walk");
                    break;
                case "Wander":
                    if (Walking || think > 0f) break;
                    think = Random.Range(2.5f, 6f);
                    var r = Random.insideUnitCircle * 5f;
                    WalkTo(homeAt + new Vector3(r.x, 0, r.y), "Walk");
                    break;
            }
        }

        public void SetBehaviour(string b)
        {
            behaviour = b;
            if (obj != null) obj.data.actor.behaviour = b;
            homeAt = t.position; think = 0f; Halt();
        }
    }
}
