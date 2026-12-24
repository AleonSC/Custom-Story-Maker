using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>What the editor wants filmed, and what it gets back.</summary>
    public sealed class FilmJob
    {
        public string camera;                           // the camera object to fly
        public string step;                             // film when this step is reached, or null to film the scene as it stands
        public Action<Take> done;
        public Take last;                               // the previous attempt, so the next one starts from the same place
    }

    /// <summary>A finished recording: where the camera object goes, and how it moves from there.</summary>
    public sealed class Take
    {
        public Vector3 pos, rot;                        // relative to whatever the camera is attached to
        public float fov;
        public CameraMove move;
    }

    /// <summary>Lets the author fly a camera by hand and remembers where it went.</summary>
    public sealed class CameraOperator
    {
        public enum Phase { Ready, Recording, Review }

        readonly ObjectView camera;
        readonly List<CameraMoves.Sample> samples = new List<CameraMoves.Sample>();
        // Kept in the space of whatever the camera is attached to, so filming from a moving vehicle works.
        Vector3 pos, speed; float yaw, pitch, roll, fov, toYaw, toPitch, toFov;
        float smooth = 0.3f, replay;
        Take take;

        public Phase phase { get; private set; }
        public float time { get; private set; }
        public readonly bool bars;
        public Take Result => take;

        public CameraOperator(ObjectView camera, bool bars, Take from)
        {
            this.camera = camera; this.bars = bars;
            pos = from?.pos ?? camera.data.pos;
            var r = from?.rot ?? camera.data.rot;
            pitch = toPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, r.x), -89f, 89f); yaw = toYaw = r.y; roll = r.z;
            fov = toFov = Mathf.Clamp(from?.fov ?? camera.data.camera.fov, 10f, 110f);
        }

        // ---- Start and stop ----

        public void Begin()
        {
            // The camera object moves to where the shot starts, and the path is measured from there.
            var d = camera.data;
            d.pos = pos; d.rot = new Vector3(pitch, Mathf.DeltaAngle(0f, yaw), roll); d.camera.fov = fov; d.camera.move = null;
            camera.Place();
            take = new Take { pos = d.pos, rot = d.rot, fov = fov };
            samples.Clear(); time = 0f; phase = Phase.Recording;
        }

        /// <summary>False when there was too little to keep, and it is ready to start over.</summary>
        public bool End()
        {
            take.move = CameraMoves.Make(samples, smooth);
            phase = take.move != null ? Phase.Review : Phase.Ready;
            replay = 0f;
            return take.move != null;
        }

        public float Smooth
        {
            get => smooth;
            set { smooth = value; if (phase == Phase.Review) take.move = CameraMoves.Make(samples, smooth); }
        }

        // ---- Every frame ----

        /// <param name="steer">Off while the mouse is needed for something else.</param>
        public void Tick(float dt, float sensitivity, bool steer, out Vector3 at, out Quaternion facing, out float view)
        {
            if (phase == Phase.Review)
            {
                // Over and over, resting a moment on the last picture.
                var m = CameraMoves.At(take.move, replay);
                At(m, camera.t, take.fov, out at, out facing, out view);
                replay += dt; if (replay > take.move.seconds + 0.8f) replay = 0f;
                return;
            }
            if (phase == Phase.Recording) time += dt;
            var home = camera.t.parent;
            if (steer)
            {
                var look = Keys.Look(dt) * (sensitivity * fov / 60f);                  // slower when zoomed in
                toYaw += look.x; toPitch = Mathf.Clamp(toPitch - look.y, -89f, 89f);
                toFov = Mathf.Clamp(toFov * Mathf.Exp(-Keys.Zoom(dt)), 10f, 110f);
            }
            // Everything eases towards what was asked for, so it feels like a camera with some weight.
            yaw = Mathf.Lerp(yaw, toYaw, Ease(14f, dt)); pitch = Mathf.Lerp(pitch, toPitch, Ease(14f, dt)); fov = Mathf.Lerp(fov, toFov, Ease(7f, dt));
            var local = Quaternion.Euler(pitch, yaw, roll);
            var stick = steer ? Keys.Move : Vector2.zero; float rise = steer ? Keys.Rise : 0f;
            var want = home.rotation * local * new Vector3(stick.x, 0, stick.y) + Vector3.up * rise;
            speed = Vector3.Lerp(speed, Vector3.ClampMagnitude(want, 1f) * (Keys.Fast ? 8f : Keys.Slow ? 0.7f : 2.5f), Ease(6f, dt));
            pos += home.InverseTransformVector(speed * dt);

            at = home.TransformPoint(pos); facing = home.rotation * local; view = fov;
            if (phase != Phase.Recording) return;
            var t = camera.t;
            samples.Add(new CameraMoves.Sample { time = time, at = new CameraMoment { pos = t.InverseTransformPoint(at), rot = Quaternion.Inverse(t.rotation) * facing, zoom = fov / take.fov } });
        }

        static float Ease(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);

        /// <summary>Turns a recorded moment back into a view of the world.</summary>
        public static void At(CameraMoment m, Transform camera, float fov, out Vector3 at, out Quaternion facing, out float view)
        {
            at = camera.TransformPoint(m.pos); facing = camera.rotation * m.rot; view = Mathf.Clamp(fov * m.zoom, 5f, 120f);
        }
    }
}
