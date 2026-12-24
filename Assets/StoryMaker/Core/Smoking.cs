using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>
    /// Smoking a cigarette: how it sits between the fingers and where the hand goes as they draw on it, blow out and wait.
    /// Everything is in the character's own space before its scale: feet at the origin, facing +Z.
    /// </summary>
    public static class Smoking
    {
        public const string Standing = "Smoke", Leaning = "Lean and smoke";
        public static bool Is(string anim) => anim == Standing || anim == Leaning;

        /// <summary>Seconds from one draw to the next.</summary>
        public const float Round = 8.5f;
        const float Up = 1.4f, There = 2.5f, Away = 4.1f, Down = 5.2f, Out = 4.9f;

        static float At(float t) => Mathf.Repeat(t, Round);
        /// <summary>0 = the hand is resting, 1 = the cigarette is at the lips.</summary>
        public static float Lift(float t) { t = At(t); return MathX.Smooth(Up, There, t) * (1f - MathX.Smooth(Away, Down, t)); }
        /// <summary>How hard they draw on it, 0 to 1. The tip glows brighter.</summary>
        public static float Draw(float t) { t = At(t); return MathX.Smooth(There, There + 0.5f, t) * (1f - MathX.Smooth(Away - 0.5f, Away - 0.1f, t)); }
        /// <summary>The head tips back a little to blow the smoke out.</summary>
        public static float Breathe(float t) { t = At(t); return MathX.Smooth(Out - 0.4f, Out, t) * (1f - MathX.Smooth(Out + 1.5f, Out + 2.3f, t)); }
        /// <summary>Whether they start to blow smoke out between two moments.</summary>
        public static bool Blows(float before, float now) => now > before && Mathf.Floor((now - Out) / Round) > Mathf.Floor((before - Out) / Round);
        public const float BlowsFor = 1.4f;

        /// <summary>A lit cigarette with its filter at the origin, pointing along +X. The tip is an object called "Ember", the smoke one called "Smoke".</summary>
        public static List<SceneObject> Cigarette() => SetPieces.InHand();

        /// <param name="shoulder">The right one.</param>
        /// <param name="mouth">Where the lips meet.</param>
        /// <param name="face">Which way the head is turned.</param>
        /// <param name="reach">1 for an arm of the usual length.</param>
        /// <param name="fingers">From <see cref="CharacterBuilder.Fingers"/>.</param>
        /// <param name="elbowTo">The way the elbow points.</param>
        public static void Hand(string anim, float t, Vector3 shoulder, Vector3 mouth, Quaternion face, float reach, Vector3 fingers, out Vector3 wrist, out Quaternion hand, out Vector3 elbowTo)
        {
            // The cigarette runs along the hand's +X, out of the back of it. The fingers point along -Y.
            bool lean = anim == Leaning; float k = Lift(t), sway = Mathf.Sin(t * 1.1f) * 0.006f;
            var rest = lean ? Turn(V(0.5f, 0.1f, 0.85f), V(0.12f, 0.95f, 0.1f)) : Turn(V(0.95f, -0.12f, 0.25f), V(-0.05f, -0.85f, 0.5f));
            var waits = shoulder + (lean ? V(0.05f, -0.1f + sway, 0.235f) : V(0.1f, -0.42f + sway, 0.13f)) * reach;
            // Up to the lips the palm faces the mouth and the fingers point up and across.
            var to = face * Turn(V(0.16f, -0.1f, 1f), V(-0.66f, 0.75f, 0.06f));
            hand = Quaternion.Slerp(rest, to, k);
            var there = mouth - to * fingers;
            // On its way it swings out in front, so it doesn't pass through the chest.
            wrist = Vector3.Lerp(waits, there, k) + V(0.03f, 0f, 0.07f) * (reach * Mathf.Sin(k * Mathf.PI));
            elbowTo = Vector3.Lerp(lean ? V(0.25f, -1f, 0.05f) : V(0.5f, -0.4f, -1f), V(0.6f, -1f, 0.05f), k);
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        /// <param name="way">Where the cigarette points.</param>
        static Quaternion Turn(Vector3 way, Vector3 fingers)
        {
            var x = way.normalized; var y = -(fingers - x * Vector3.Dot(x, fingers)).normalized;
            return MathX.Axes(x, y, Vector3.Cross(x, y));
        }
    }
}
