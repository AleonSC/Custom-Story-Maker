using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>What the editor wants recorded, and what it gets back.</summary>
    public sealed class FilmJob
    {
        public string target;                           // the camera or prop to steer
        public bool fly;                                // props only: go anywhere, rather than drive along the ground
        public bool settle;                             // props only: it may start from somewhere else than where it stands now
        public string step;                             // record when this step is reached, or null for the scene as it stands
        public Action<Take> done;
        public Take last;                               // the previous attempt, so the next one starts from the same place
    }

    /// <summary>A finished recording: where the object goes in the scene, and how it moves from there.</summary>
    public sealed class Take
    {
        public Vector3 pos, rot;                        // relative to whatever it is attached to
        public float fov;                               // cameras only
        public CameraMove move;
    }

    /// <summary>Something the author steers by hand while it is recorded: a camera or a prop.</summary>
    public abstract class Recorder
    {
        public enum Phase { Ready, Recording, Review }

        protected readonly List<CameraMoves.Sample> samples = new List<CameraMoves.Sample>();
        protected Take take;
        float smooth = 0.3f, replay; bool join = true;

        public Phase phase { get; private set; }
        public float time { get; protected set; }
        public bool bars { get; protected set; }
        public Take Result => take;
        /// <summary>Which keys do what.</summary>
        public abstract string Controls { get; }

        /// <summary>Back where the recording began, so stopping now makes something that can go round and round.</summary>
        public virtual bool Back => false;

        // ---- Start and stop ----

        public void Begin() { samples.Clear(); time = 0f; take = Start(); phase = Phase.Recording; }
        protected abstract Take Start();

        /// <summary>False when there was too little to keep, and it is ready to start over.</summary>
        public bool End()
        {
            Make(); replay = 0f;
            phase = take.move != null ? Phase.Review : Phase.Ready;
            return take.move != null;
        }

        void Make()
        {
            take.move = CameraMoves.Make(samples, smooth);
            CanJoin = Loops && take.move != null && CameraMoves.CanJoin(take.move);
            if (CanJoin && join) CameraMoves.Join(take.move);
        }

        // ---- Changes afterwards ----

        public float Smooth { get => smooth; set { smooth = value; if (phase == Phase.Review) Make(); } }
        /// <summary>Whether it came back to where it began, so the ends can be joined.</summary>
        public bool CanJoin { get; private set; }
        public bool Join { get => join; set { join = value; if (phase == Phase.Review) Make(); } }
        protected virtual bool Loops => false;

        // ---- Every frame ----

        /// <summary>Steers it, or shows the recording again, and says where the camera belongs.</summary>
        /// <param name="steer">Off while the mouse is needed for something else.</param>
        public abstract void Tick(float dt, float sensitivity, bool steer, out Vector3 at, out Quaternion facing, out float view);

        /// <summary>How far into the recording to show: over and over, resting a moment at the end unless the ends are joined.</summary>
        protected float Replay(float dt)
        {
            float t = replay;
            replay += dt; if (replay > take.move.seconds + (CanJoin && join ? 0f : 0.8f)) replay = 0f;
            return t;
        }

        protected static float Ease(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);
    }
}
