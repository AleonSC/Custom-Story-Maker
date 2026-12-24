using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Plays the movements recorded for an object, by changing where the scene data says it is.</summary>
    public static class PropMoves
    {
        public const string Once = "Once", Back = "Backwards", Loop = "Loop", Both = "Back and forth", Stop = "Stop";
        public static readonly string[] Modes = { Once, Back, Loop, Both, Stop };

        /// <summary>Characters walk, cameras have recordings of their own, and trigger areas go along with whatever they are attached to.</summary>
        public static bool CanRecord(SceneObject o) => o != null && o.kind != ObjKind.Character && o.kind != ObjKind.Camera && o.kind != ObjKind.Trigger;

        /// <summary>What one object is doing.</summary>
        public sealed class Run
        {
            internal Vector3 homePos; internal Quaternion homeRot;            // where it stands in the scene; its paths are measured from here
            internal Vector3 leftPos, leftRot;                                // where a path last put it
            internal PathDef path; internal string mode;                      // null until something has been asked of it
            internal float time, speed; internal bool back; internal int order;
            internal bool still;                                              // saved while nothing else had moved it since
            internal Run Copy() => (Run)MemberwiseClone();
        }

        // ---- Orders ----

        /// <summary>Its place in the scene is where it is now, and its paths go along.</summary>
        public static void Settle(SceneObject o)
        {
            if (o.paths == null) return;
            o.run = o.run ?? new Run();
            var r = o.run;
            r.homePos = r.leftPos = o.pos; r.leftRot = o.rot; r.homeRot = MathX.Euler(o.rot);
            if (r.path != null) { r.time = r.mode == Back ? r.path.move.seconds : 0f; r.back = r.mode == Back; }
        }

        /// <summary>
        /// Starts a movement. One that was stopped part-way carries on from there, and one that had finished starts over.
        /// Returns a number to ask <see cref="Busy"/> with.
        /// </summary>
        public static int Go(SceneObject o, PathDef path, string mode, float speed = 1f)
        {
            if (o.run == null) Settle(o);
            var r = o.run; float end = path.move.seconds;
            if (r.path != path || o.pos != r.leftPos || o.rot != r.leftRot) { r.path = path; r.time = mode == Back ? end : 0f; }
            else if (mode == Back ? r.time <= 0f : mode != Both && r.time >= end) r.time = mode == Back ? end : 0f;
            r.back = mode == Back || mode == Both && r.time >= end;
            r.mode = mode; r.speed = Mathf.Clamp(speed, 0.01f, 100f);
            return ++r.order;
        }

        /// <summary>Leaves it where it is.</summary>
        public static void Halt(SceneObject o)
        {
            if (o.paths == null) return;
            if (o.run == null) Settle(o);
            o.run.mode = Stop; o.run.order++;
        }

        // ---- Checkpoints ----

        /// <summary>What everything is doing right now. The story alone only says where things have got to, not where their paths began.</summary>
        public static Dictionary<string, Run> Save(Story story)
        {
            var all = new Dictionary<string, Run>();
            foreach (var s in story.scenes)
                foreach (var o in s.objects)
                {
                    if (o.paths == null || o.run == null) continue;
                    var r = all[o.id] = o.run.Copy(); r.still = o.pos == r.leftPos && o.rot == r.leftRot;
                }
            return all;
        }

        /// <summary>Lets a story loaded again carry on from there.</summary>
        public static void Restore(Story story, Dictionary<string, Run> saved)
        {
            foreach (var s in story.scenes)
                foreach (var o in s.objects)
                {
                    if (o.paths == null) continue;
                    if (!saved.TryGetValue(o.id, out var was)) { Settle(o); continue; }
                    var r = o.run = was.Copy();
                    if (r.still) { r.leftPos = o.pos; r.leftRot = o.rot; }          // saving rounds a little
                    if (r.path != null && (r.path = o.Path(r.path.id)) == null) r.mode = null;
                }
        }

        // ---- Questions ----

        /// <summary>Whether a movement with an end is still on its way there. False as soon as something else was asked of the object.</summary>
        public static bool Busy(SceneObject o, int order) => o.run != null && o.run.order == order && (o.run.mode == Once || o.run.mode == Back);

        /// <summary>The one it plays without being told to, if any.</summary>
        public static PathDef Alone(SceneObject o) => o.paths?.Find(p => p.alone == Loop || p.alone == Both);

        public static bool Moving(SceneObject o) => o.paths != null && (o.run?.mode == null ? Alone(o) != null : o.run.mode != Stop);

        // ---- Every frame ----

        /// <summary>Moves it along. True when that changed where it is.</summary>
        public static bool Tick(SceneObject o, float dt)
        {
            if (o.paths == null) return false;
            if (o.run?.mode == null)
            {
                var own = Alone(o); if (own == null) return false;
                Go(o, own, own.alone); o.run.time = Mathf.Clamp(own.start, 0f, own.move.seconds);
            }
            var r = o.run; float end = r.path.move.seconds;
            if (r.mode == Stop) return false;
            r.time += (r.back ? -dt : dt) * r.speed;
            if (r.mode == Loop) { if (r.time >= end) r.time = Mathf.Repeat(r.time, end); }
            else if (r.mode == Both)
            {
                if (r.time >= end) { r.time = Mathf.Max(0f, end * 2f - r.time); r.back = true; }
                else if (r.time <= 0f) { r.time = Mathf.Min(end, -r.time); r.back = false; }
            }
            else if (r.back ? r.time <= 0f : r.time >= end) { r.time = r.back ? 0f : end; r.mode = Stop; }
            Place(r.homePos, r.homeRot, CameraMoves.At(r.path.move, r.time, r.mode == Loop && CameraMoves.Joined(r.path.move)), out o.pos, out var rot);
            o.rot = MathX.ToEuler(rot);
            r.leftPos = o.pos; r.leftRot = o.rot;
            return true;
        }

        /// <summary>Turns a recorded moment back into a place, given where the object stands in the scene.</summary>
        public static void Place(Vector3 home, Quaternion facing, CameraMoment m, out Vector3 pos, out Quaternion rot) { pos = home + facing * m.pos; rot = facing * m.rot; }

        /// <summary>The other way round: how far a place is from where the object stands.</summary>
        public static CameraMoment From(Vector3 home, Quaternion facing, Vector3 pos, Quaternion rot) { var q = MathX.Inverse(facing); return new CameraMoment { pos = q * (pos - home), rot = q * rot, zoom = 1f }; }
    }
}
