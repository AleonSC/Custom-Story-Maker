using UnityEngine;

namespace StoryMaker
{
    /// <summary>What the pedals and the steering wheel of a car do to its speed and its front wheels.</summary>
    public static class Steering
    {
        const float Lock = 34f;             // degrees the front wheels turn at most, standing still
        const float Reverse = 0.4f;         // of the top speed

        /// <summary>How hard the car pulls away, brakes, and slows down with nobody on the pedals. Metres a second, each second.</summary>
        public const float Pull = 7f, Brakes = 16f, Coast = 3.5f, Handbrake = 24f;

        /// <param name="pedal">1 = flat out, -1 = brake, then reverse.</param>
        /// <param name="top">The top speed.</param>
        public static float Speed(float speed, float pedal, bool handbrake, float top, float dt)
        {
            pedal = Mathf.Clamp(pedal, -1f, 1f);
            if (handbrake) return Mathf.MoveTowards(speed, 0f, Handbrake * dt);
            if (Mathf.Abs(pedal) < 0.05f) return Mathf.MoveTowards(speed, 0f, Coast * dt);
            // Stops before it goes the other way.
            if (speed * pedal < 0f) return Mathf.MoveTowards(speed, 0f, Brakes * Mathf.Abs(pedal) * dt);
            float want = pedal * top * (pedal < 0f ? Reverse : 1f);
            if (Mathf.Abs(speed) > Mathf.Abs(want)) return Mathf.MoveTowards(speed, want, Coast * dt);
            // The faster it goes, the slower it gains.
            float left = 1f - Mathf.Abs(speed) / (top * (pedal < 0f ? Reverse : 1f));
            return Mathf.MoveTowards(speed, want, Pull * Mathf.Lerp(0.25f, 1f, left) * dt);
        }

        /// <summary>The front wheels turn less at speed, so a tap on the key doesn't throw the car across the road.</summary>
        public static float Wheel(float wheel, float stick, float speed, float top, float dt)
        {
            float most = Mathf.Lerp(Lock, 7f, Mathf.Sqrt(Mathf.Clamp01(Mathf.Abs(speed) / top)));
            return Mathf.Lerp(wheel, Mathf.Clamp(stick, -1f, 1f) * most, 1f - Mathf.Exp(-6f * dt));
        }

        /// <summary>Degrees a second the car turns.</summary>
        /// <param name="axles">Metres between the front and the back wheels.</param>
        public static float Bend(float speed, float wheel, float axles) => Mathf.Clamp(speed / axles * Mathf.Tan(wheel * Mathf.Deg2Rad) * Mathf.Rad2Deg, -140f, 140f);
    }
}
