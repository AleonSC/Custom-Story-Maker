using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Generates every built-in sound and music track as raw samples (mono, 32 kHz).</summary>
    public static class SynthAudio
    {
        public const int Rate = 32000;
        public static readonly string[] Sounds =
        {
            "Chime", "Success", "Fail", "Pop", "Click", "Door open", "Door close", "Knock", "Footstep", "Thud", "Explosion", "Whoosh", "Magic", "Alarm", "Bell", "Heartbeat", "Scare", "Laser", "Coin", "Glass break", "Thunder", "Phone ring",
            "Gunshot", "Big gunshot", "Arrow", "Rocket", "Reload", "Empty", "Punch", "Slash", "Hurt"
        };
        public static readonly string[] Ambience = { "Birds", "Wind", "Rain", "Ocean", "Crickets", "Fireplace", "Room hum", "City", "Spaceship", "Deep space", "Engine" };
        public static readonly string[] Music = { "Calm", "Happy", "Sad", "Tense", "Mystery", "Adventure", "Lullaby", "Battle" };

        const float Tau = 2 * Mathf.PI;

        public static bool IsLoop(string n) => Array.IndexOf(Ambience, n) >= 0 || Array.IndexOf(Music, n) >= 0;

        public static float[] Make(string name)
        {
            if (Array.IndexOf(Music, name) >= 0) return MakeMusic(name);
            if (Array.IndexOf(Ambience, name) >= 0) return MakeAmbience(name);
            if (name == "Blip") return Render(0.07f, t => (Mathf.Sin(Tau * 320 * t) + 0.35f * Mathf.Sin(Tau * 640 * t)) * Env(t, 0.006f, 0.05f) * 0.5f);
            var r = new System.Random(name.Length * 7919 + name[0]);
            float N() => (float)r.NextDouble() * 2 - 1;
            float lp = 0, lp2 = 0;
            float Low(float x, float hz) { float a = 1 - Mathf.Exp(-Tau * hz / Rate); lp += a * (x - lp); return lp; }
            float Low2(float x, float hz) { float a = 1 - Mathf.Exp(-Tau * hz / Rate); lp2 += a * (x - lp2); return lp2; }
            float S(float hz, float t) => Mathf.Sin(Tau * hz * t);
            float Hit(float t, float at, float decay) => t < at ? 0 : Mathf.Exp(-(t - at) / decay) * Mathf.Min(1, (t - at) / 0.003f);
            switch (name)
            {
                case "Chime": return Render(1.6f, t => 0.3f * (S(880, t) * Hit(t, 0, 0.5f) + S(1318.5f, t) * Hit(t, 0.12f, 0.6f) + 0.3f * S(2637, t) * Hit(t, 0.12f, 0.3f)));
                case "Success": return Render(1.4f, t => 0.24f * (Tone(523, t, 0, 0.25f) + Tone(659, t, 0.12f, 0.25f) + Tone(784, t, 0.24f, 0.3f) + Tone(1046, t, 0.36f, 0.6f)));
                case "Fail": return Render(1.2f, t => 0.3f * (Tone(330, t, 0, 0.25f) + Tone(294, t, 0.2f, 0.25f) + Tone(233, t, 0.42f, 0.6f)));
                case "Pop": return Render(0.16f, t => 0.6f * Mathf.Sin(Tau * (260 * t + 900 * t * t * 3)) * Hit(t, 0, 0.04f));
                case "Click": return Render(0.06f, t => 0.5f * N() * Hit(t, 0, 0.006f) + 0.3f * S(1800, t) * Hit(t, 0, 0.01f));
                case "Door open": return Render(1.1f, t => { float creak = Mathf.Sin(Tau * (150 * t + 26 * Mathf.Sin(t * 9))) > 0.75f ? 0.3f : -0.05f; return Low(creak, 1800) * Env(t, 0.1f, 0.75f) + 0.6f * Low2(N(), 500) * Hit(t, 0, 0.03f); });
                case "Door close": return Render(0.6f, t => 1.6f * Low(N(), 260) * Hit(t, 0.05f, 0.09f) + 0.4f * S(74, t) * Hit(t, 0.05f, 0.12f) + 0.25f * N() * Hit(t, 0.05f, 0.008f));
                case "Knock": return Render(0.9f, t => { float h = Hit(t, 0, 0.035f) + Hit(t, 0.22f, 0.035f) + Hit(t, 0.44f, 0.035f); return h * (0.5f * S(190, t) + 1.2f * Low(N(), 900)); });
                case "Footstep": return Render(0.16f, t => 1.3f * Low(N(), 620) * Hit(t, 0, 0.026f) + 0.3f * S(82, t) * Hit(t, 0, 0.03f));
                case "Thud": return Render(0.5f, t => 0.8f * Mathf.Sin(Tau * (95 * t - 60 * t * t)) * Hit(t, 0, 0.11f) + 1.2f * Low(N(), 300) * Hit(t, 0, 0.05f));
                case "Explosion": return Render(2.2f, t => Clip(3.6f * Low(N(), 1500 * Mathf.Exp(-t * 2.4f) + 60) * Hit(t, 0, 0.55f) + 0.5f * Mathf.Sin(Tau * (62 * t - 12 * t * t)) * Hit(t, 0, 0.4f)));
                case "Whoosh": return Render(0.6f, t => 2.2f * Low(N(), 300 + 2600 * Mathf.Sin(Mathf.PI * Mathf.Min(1, t / 0.55f))) * Env(t, 0.22f, 0.28f) * 0.6f);
                case "Magic": return Render(1.8f, t => { float s = 0; for (int i = 0; i < 9; i++) s += Tone(659 * Mathf.Pow(2, new[] { 0, 3, 5, 7, 10, 12, 15, 17, 19 }[i] / 12f), t, i * 0.07f, 0.35f); return s * 0.12f; });
                case "Alarm": return Render(2f, t => 0.22f * Clip(3 * S(t % 0.5f < 0.25f ? 880 : 660, t)) * Mathf.Min(1, (2 - t) * 20));
                case "Bell": return Render(3f, t => 0.2f * (S(392, t) * Hit(t, 0, 1.1f) + 0.7f * S(392 * 2.76f, t) * Hit(t, 0, 0.5f) + 0.5f * S(392 * 5.4f, t) * Hit(t, 0, 0.22f) + 0.6f * S(196, t) * Hit(t, 0, 1.4f)));
                case "Heartbeat": return Render(1.9f, t => { float h = Hit(t, 0, 0.07f) + 0.7f * Hit(t, 0.26f, 0.08f) + Hit(t, 0.95f, 0.07f) + 0.7f * Hit(t, 1.21f, 0.08f); return Clip(1.1f * S(52, t) * h); });
                case "Scare": return Render(1.8f, t => { float s = 0; for (int i = 0; i < 6; i++) s += Saw(620 * Mathf.Pow(1.06f, i) * (1 + 0.012f * S(7 + i, t)), t); return Low(s, 3800) * 0.18f * Hit(t, 0, 0.7f); });
                case "Laser": return Render(0.35f, t => 0.3f * Clip(2 * Mathf.Sin(Tau * (1500 * t - 1700 * t * t))) * Hit(t, 0, 0.12f));
                case "Coin": return Render(0.6f, t => 0.26f * (Clip(2 * S(988, t)) * (t < 0.08f ? 1 : 0) + Clip(2 * S(1319, t)) * Hit(t, 0.08f, 0.18f)));
                case "Glass break": return Render(1f, t => { float s = 0.7f * (N() - Low(N(), 3000)) * Hit(t, 0, 0.06f); for (int i = 0; i < 9; i++) s += 0.09f * S(2300 + 571 * i, t) * Hit(t, 0.02f + 0.045f * i, 0.07f); return s; });
                case "Thunder": return Render(3.6f, t => Clip(5f * Low(Low2(N(), 420), 130) * (Hit(t, 0.05f, 0.9f) + 0.7f * Hit(t, 0.7f, 0.8f)) + 0.8f * N() * Hit(t, 0.03f, 0.03f)));
                case "Phone ring": return Render(2f, t => (t < 0.8f || t > 1.0f && t < 1.8f) ? 0.2f * (S(440, t) + S(480, t)) * (S(20, t) > 0 ? 1 : 0.25f) : 0);
                case "Gunshot": return Render(0.55f, t => Clip(1.5f * N() * Hit(t, 0, 0.012f) + 4.2f * Low(N(), 2600 * Mathf.Exp(-t * 16) + 220) * Hit(t, 0, 0.06f) + 0.8f * Mathf.Sin(Tau * (150 * t - 240 * t * t)) * Hit(t, 0, 0.05f) + 0.5f * Low2(N(), 700) * Hit(t, 0.03f, 0.16f)));
                case "Big gunshot": return Render(1.1f, t => Clip(1.8f * N() * Hit(t, 0, 0.016f) + 5.5f * Low(N(), 2200 * Mathf.Exp(-t * 8) + 140) * Hit(t, 0, 0.12f) + 1.1f * Mathf.Sin(Tau * (92 * t - 60 * t * t)) * Hit(t, 0, 0.12f) + 0.8f * Low2(N(), 480) * Hit(t, 0.05f, 0.32f)));
                case "Arrow": return Render(0.45f, t => 0.5f * Mathf.Sin(Tau * (210 * t + 1.2f * Mathf.Sin(t * 260))) * Hit(t, 0, 0.05f) + 1.5f * Low(N() - Low2(N(), 900), 5200) * Env(t, 0.03f, 0.2f) * 0.5f);
                case "Rocket": return Render(1.6f, t => Clip(1.2f * N() * Hit(t, 0, 0.03f) + 3.4f * Low(N(), 500 + 1700 * Mathf.Exp(-t * 2)) * Env(t, 0.04f, 1.1f)));
                case "Reload": return Render(0.75f, t => (0.7f * N() + 0.5f * S(2300, t) + 0.4f * S(910, t)) * (Hit(t, 0, 0.012f) + 0.8f * Hit(t, 0.09f, 0.01f) + 1.1f * Hit(t, 0.46f, 0.014f) + 0.8f * Hit(t, 0.54f, 0.02f)) * 0.7f);
                case "Empty": return Render(0.12f, t => (0.4f * N() + 0.4f * S(2900, t) + 0.3f * S(1300, t)) * Hit(t, 0, 0.008f));
                case "Punch": return Render(0.3f, t => Clip(2.6f * Low(N(), 900 * Mathf.Exp(-t * 30) + 160) * Hit(t, 0, 0.035f) + 0.8f * Mathf.Sin(Tau * (130 * t - 190 * t * t)) * Hit(t, 0, 0.06f) + 0.35f * N() * Hit(t, 0, 0.006f)));
                case "Slash": return Render(0.4f, t => 1.6f * (N() - Low(N(), 1700 + 2600 * Mathf.Min(1, t * 6))) * Env(t, 0.05f, 0.12f) * 0.35f + 0.1f * (S(3150, t) + S(4270, t)) * Hit(t, 0.07f, 0.1f));
                case "Hurt": return Render(0.35f, t => Clip(1.6f * Low(N(), 700) * Hit(t, 0, 0.04f) + 0.5f * Mathf.Sin(Tau * (240 * t - 260 * t * t)) * Hit(t, 0.01f, 0.09f)));
                default: return Render(0.1f, t => 0);
            }
        }

        // ---- Pieces ----

        static float[] Render(float seconds, Func<float, float> f)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            int fade = Math.Min(200, d.Length);
            for (int i = 0; i < fade; i++) d[d.Length - 1 - i] *= i / (float)fade;
            return d;
        }
        static float Clip(float x) => x / (1 + Mathf.Abs(x)) * 1.4f;
        static float Env(float t, float attack, float release) => Mathf.Min(1, t / attack) * Mathf.Exp(-Mathf.Max(0, t - attack) / release * 1.6f);
        static float Saw(float hz, float t) { float x = hz * t; return 2 * (x - Mathf.Floor(x + 0.5f)); }
        static float Tone(float hz, float t, float at, float decay)
        {
            if (t < at) return 0;
            t -= at;
            return (Mathf.Sin(Tau * hz * t) + 0.35f * Mathf.Sin(Tau * hz * 2 * t) + 0.12f * Mathf.Sin(Tau * hz * 3 * t)) * Mathf.Exp(-t / decay) * Mathf.Min(1, t / 0.005f);
        }

        /// <summary>Cross-fades the end into the start so loops have no seam.</summary>
        static float[] Loop(float[] d, float seconds)
        {
            int n = (int)(seconds * Rate), len = d.Length - n;
            var o = new float[len];
            Array.Copy(d, o, len);
            for (int i = 0; i < n; i++) { float t = i / (float)n; o[i] = d[i] * Mathf.Sqrt(t) + d[len + i] * Mathf.Sqrt(1 - t); }
            return o;
        }

        static float[] MakeAmbience(string name)
        {
            var r = new System.Random(name[0] * 31 + name.Length);
            float N() => (float)r.NextDouble() * 2 - 1;
            const float sec = 11f, fade = 2f;
            var d = new float[(int)(sec * Rate)];
            float a = 0, b = 0;
            void Noise(float hz, Func<float, float> gain)
            {
                a = b = 0;
                float k = 1 - Mathf.Exp(-Tau * hz / Rate);
                for (int i = 0; i < d.Length; i++) { a += k * (N() - a); b += k * (a - b); d[i] += b * gain(i / (float)Rate); }
            }
            void Chirps(int count, Action<int> one) { for (int i = 0; i < count; i++) one(r.Next(d.Length - Rate)); }
            switch (name)
            {
                case "Birds":
                    Noise(700, t => 0.22f);
                    Chirps(17, at =>
                    {
                        float f = 2300 + 1900 * (float)r.NextDouble(), vol = 0.04f + 0.1f * (float)r.NextDouble(); int notes = 1 + r.Next(4);
                        for (int k = 0; k < notes; k++)
                        {
                            int s = at + k * 3600, len = 2300; float ph = 0, sweep = 700 * N();
                            for (int i = 0; i < len && s + i < d.Length; i++) { float u = i / (float)len; ph += Tau * (f + sweep * u + 260 * Mathf.Sin(u * 24)) / Rate; d[s + i] += Mathf.Sin(ph) * vol * Mathf.Sin(u * Mathf.PI); }
                        }
                    });
                    break;
                case "Wind": Noise(420, t => 2.4f + 1.5f * Mathf.Sin(t * 0.8f) + 0.8f * Mathf.Sin(t * 1.9f + 1)); break;
                case "Rain":
                    Noise(5200, t => 0.42f); Noise(900, t => 0.6f);
                    Chirps(500, at => { float v = 0.05f + 0.08f * (float)r.NextDouble(), f = 1500 + 2500 * (float)r.NextDouble(); for (int i = 0; i < 260; i++) d[at + i] += v * Mathf.Sin(Tau * f * i / Rate) * Mathf.Exp(-i / 60f); });
                    break;
                case "Ocean": Noise(900, t => 1.1f + 1.9f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Tau / 4.5f), 2)); break;
                case "Crickets":
                    Noise(500, t => 0.2f);
                    for (int c = 0; c < 4; c++)
                    {
                        float f = 3900 + 260 * c, period = 0.72f + 0.13f * c, off = (float)r.NextDouble();
                        for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, u = (t + off) % period; if (u < 0.26f) d[i] += 0.04f * Mathf.Sin(Tau * f * t) * Mathf.Max(0, Mathf.Sin(u * Tau * 15)); }
                    }
                    break;
                case "Fireplace":
                    Noise(260, t => 2.2f + 0.6f * Mathf.Sin(t * 5));
                    Chirps(120, at => { float v = 0.1f + 0.4f * (float)r.NextDouble() * (float)r.NextDouble(); for (int i = 0; i < 400; i++) d[at + i] += v * N() * Mathf.Exp(-i / 45f); });
                    break;
                case "Room hum": for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] = 0.06f * Mathf.Sin(Tau * 60 * t) + 0.04f * Mathf.Sin(Tau * 120 * t) + 0.015f * Mathf.Sin(Tau * 180 * t); } Noise(300, t => 0.4f); break;
                case "Spaceship":
                    // Engines a long way off, air vents, and now and then a computer.
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] = 0.1f * Mathf.Sin(Tau * 45 * t) * (0.8f + 0.2f * Mathf.Sin(t * 1.1f)) + 0.05f * Mathf.Sin(Tau * 90.4f * t) + 0.02f * Mathf.Sin(Tau * 181 * t); }
                    Noise(520, t => 0.5f + 0.1f * Mathf.Sin(t * 0.9f));
                    Chirps(4, at => { float f = 900 + 220 * r.Next(4); int n = 1 + r.Next(3); for (int k = 0; k < n; k++) for (int i = 0; i < Rate / 14; i++) d[at + k * Rate / 8 + i] += 0.018f * Mathf.Sin(Tau * f * (k == 1 ? 1.25f : 1) * i / Rate) * Mathf.Sin(Mathf.PI * i / (Rate / 14f)); });
                    break;
                case "Deep space":
                    // A slow chord with nothing else in it.
                    foreach (var (f, v, s) in new[] { (55f, 0.12f, 0.6f), (82.5f, 0.07f, 0.83f), (110.3f, 0.05f, 0.47f), (164.8f, 0.025f, 1.1f), (220.6f, 0.012f, 0.71f) })
                        for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] += v * Mathf.Sin(Tau * f * t) * (0.6f + 0.4f * Mathf.Sin(t * s + f)); }
                    Noise(130, t => 1.2f + 0.6f * Mathf.Sin(t * 0.6f));
                    break;
                case "Engine":
                    // Idling, with the uneven beat of a motor. Played faster it sounds like more speed.
                    for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate, beat = 1f + 0.12f * Mathf.Sin(Tau * 14 * t); d[i] = beat * Clip(0.16f * Mathf.Sin(Tau * 56 * t) + 0.12f * Mathf.Sin(Tau * 112 * t + 0.6f) + 0.07f * Mathf.Sin(Tau * 168 * t) + 0.05f * Mathf.Sin(Tau * 280 * t + 1f)); }
                    Noise(700, t => 0.25f);
                    break;
                case "City":
                    Noise(240, t => 3f + 0.8f * Mathf.Sin(t * 0.7f));
                    Chirps(4, at => { float f = 330 + 90 * r.Next(3); for (int i = 0; i < Rate / 3; i++) d[at + i] += 0.03f * Clip(3 * Mathf.Sin(Tau * f * i / Rate)) * Mathf.Sin(Mathf.PI * i / (Rate / 3f)); });
                    break;
            }
            return Normalise(Loop(d, fade), 0.5f);
        }

        static float[] Normalise(float[] d, float peak)
        {
            float m = 1e-6f;
            foreach (var x in d) m = Mathf.Max(m, Mathf.Abs(x));
            for (int i = 0; i < d.Length; i++) d[i] *= peak / m;
            return d;
        }

        // ---- Music: a chord loop, bass, pad and a melody picked from the scale ----

        sealed class Song { public float bpm; public int root; public int[] scale; public int[][] chords; public float pad, pluck, bass, drums, busy; public bool bright; }

        static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 }, Minor = { 0, 2, 3, 5, 7, 8, 10 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 };

        static float[] MakeMusic(string name)
        {
            Song s;
            switch (name)
            {
                case "Happy": s = new Song { bpm = 112, root = 60, scale = Major, chords = C(0, 4, 5, 3), pad = 0.5f, pluck = 1, bass = 0.9f, drums = 0.55f, busy = 0.8f, bright = true }; break;
                case "Sad": s = new Song { bpm = 62, root = 57, scale = Minor, chords = C(0, 5, 3, 4), pad = 1, pluck = 0.8f, bass = 0.6f, busy = 0.4f }; break;
                case "Tense": s = new Song { bpm = 84, root = 50, scale = Minor, chords = C(0, 0, 1, 0), pad = 1.1f, pluck = 0.45f, bass = 1.2f, drums = 0.35f, busy = 0.5f }; break;
                case "Mystery": s = new Song { bpm = 70, root = 55, scale = Dorian, chords = C(0, 3, 0, 6), pad = 0.9f, pluck = 0.9f, bass = 0.7f, busy = 0.45f }; break;
                case "Adventure": s = new Song { bpm = 104, root = 57, scale = Dorian, chords = C(0, 6, 3, 4), pad = 0.8f, pluck = 1, bass = 1, drums = 0.8f, busy = 0.75f, bright = true }; break;
                case "Lullaby": s = new Song { bpm = 66, root = 65, scale = Major, chords = C(0, 3, 0, 4), pad = 0.5f, pluck = 1, bass = 0.4f, busy = 0.55f, bright = true }; break;
                case "Battle": s = new Song { bpm = 138, root = 52, scale = Minor, chords = C(0, 5, 6, 0), pad = 0.7f, pluck = 0.8f, bass = 1.3f, drums = 1.1f, busy = 0.95f }; break;
                default: s = new Song { bpm = 76, root = 60, scale = Major, chords = C(0, 5, 3, 4), pad = 0.9f, pluck = 0.8f, bass = 0.6f, busy = 0.45f }; break;
            }
            var r = new System.Random(name[0] * 131 + name.Length * 7);
            const int bars = 8;
            float beat = 60f / s.bpm; int total = (int)(bars * 4 * beat * Rate);
            var d = new float[total];
            float Hz(int degree, int octave) { int o = degree / 7; return 440f * Mathf.Pow(2, (s.root + s.scale[degree % 7] + 12 * (o + octave) - 69) / 12f); }
            // Notes wrap past the end back to the start, which makes the loop seamless.
            void Note(float at, float len, Func<float, float> f) { int a = (int)(at * Rate), n = (int)(len * Rate); for (int i = 0; i < n; i++) d[(a + i) % total] += f(i / (float)Rate); }

            int mel = 7;
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = s.chords[bar % s.chords.Length];
                float t0 = bar * 4 * beat, barLen = 4 * beat;
                foreach (var deg in ch)
                {
                    float f = Hz(deg, 0);
                    Note(t0, barLen + 0.6f, t => { float e = Mathf.Min(1, t / 0.5f) * Mathf.Min(1, (barLen + 0.6f - t) / 0.7f); return s.pad * 0.035f * e * (Mathf.Sin(Tau * f * t) + Mathf.Sin(Tau * f * 1.004f * t) + 0.3f * Mathf.Sin(Tau * f * 2 * t + Mathf.Sin(t * 3))); });
                }
                float bf = Hz(ch[0], -2);
                for (int b = 0; b < 4; b += s.bass > 0.95f ? 1 : 2)
                    Note(t0 + b * beat, beat * 1.4f, t => s.bass * 0.13f * Mathf.Exp(-t * 2.6f) * Mathf.Min(1, t / 0.01f) * (Mathf.Sin(Tau * bf * t) + 0.45f * Mathf.Sin(Tau * bf * 2 * t)));
                for (int e = 0; e < 8; e++)
                {
                    if (r.NextDouble() > s.busy * (e % 2 == 0 ? 1.1 : 0.65)) continue;
                    if (bar < bars - 1 || e < 6) mel = e % 4 == 0 ? 7 + ch[r.Next(3)] % 7 : Mathf.Clamp(mel + r.Next(-2, 3), 4, 14); else mel = 7 + ch[0] % 7;
                    float f = Hz(mel, s.bright ? 0 : -1 + 1), vol = 0.10f * s.pluck * (e % 4 == 0 ? 1 : 0.75f);
                    Note(t0 + e * beat / 2, 1.5f, t => vol * Mathf.Exp(-t * 3.2f) * Mathf.Min(1, t / 0.004f) * (Mathf.Sin(Tau * f * t) + (s.bright ? 0.45f : 0.2f) * Mathf.Sin(Tau * f * 2 * t) * Mathf.Exp(-t * 4) + 0.15f * Mathf.Sin(Tau * f * 3 * t) * Mathf.Exp(-t * 7)));
                }
                if (s.drums <= 0) continue;
                for (int b = 0; b < 8; b++)
                {
                    float at = t0 + b * beat / 2;
                    if (b % 4 == 0 || s.drums > 1 && b == 3) Note(at, 0.22f, t => s.drums * 0.32f * Mathf.Sin(Tau * (52 * t + 3.2f * (1 - Mathf.Exp(-t * 32)))) * Mathf.Exp(-t * 16));
                    if (b % 4 == 2) Note(at, 0.16f, t => s.drums * 0.12f * ((float)r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 24));
                    Note(at, 0.05f, t => s.drums * 0.045f * ((float)r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 85));
                }
            }
            // A little echo for space.
            int delay = (int)(beat * 0.75f * Rate);
            var wet = new float[total];
            for (int i = 0; i < total; i++) wet[i] = d[i] + 0.28f * d[(i - delay + total) % total] + 0.12f * d[(i - 2 * delay + 2 * total) % total];
            return Normalise(wet, 0.6f);
        }

        static int[][] C(params int[] roots) => Array.ConvertAll(roots, x => new[] { x, x + 2, x + 4 });
    }
}
