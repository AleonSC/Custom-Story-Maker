using UnityEngine;

namespace StoryMaker
{
    /// <summary>Works out sun, sky, fog and ambient colours for a time of day and weather.</summary>
    public struct SkyLight
    {
        public Vector3 toSun, toMoon, lightDir;       // lightDir is the way the light travels
        public Color light, zenith, horizon, below, ambientSky, ambientSide, ambientGround, fog, cloud;
        public float intensity, stars, clouds, fogDensity, daylight;

        static Color C(string hex) => Hex.Parse(hex);
        static Color L(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(MathX.Lerp(a.r, b.r, t), MathX.Lerp(a.g, b.g, t), MathX.Lerp(a.b, b.b, t), 1); }
        static Color Mix(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, 1);
        static Vector3 Direction(float elevation, float azimuth) => MathX.Euler(-elevation, azimuth, 0) * Vector3.forward;

        /// <summary>How grey the sky gets, 0-1.</summary>
        public static float Overcast(string weather)
        {
            switch (weather) { case "Rain": return 0.75f; case "Storm": return 1f; case "Snow": return 0.6f; case "Fog": return 0.7f; default: return 0f; }
        }

        public static SkyLight At(float hour, EnvironmentDef env, float overcast, float mist)
        {
            hour = Mathf.Repeat(hour, 24f);
            float elevation = 62f * Mathf.Sin(Mathf.PI * (hour - 6f) / 12f) + 8f, azimuth = env.sunYaw + 180f + (hour - 12f) * 9f;
            float day = MathX.Smooth(-7f, 14f, elevation), dusk = Mathf.Exp(-(elevation - 2f) * (elevation - 2f) / 90f);
            var s = new SkyLight { daylight = day };
            s.toSun = Direction(elevation, azimuth);
            s.toMoon = Direction(Mathf.Clamp(-elevation * 0.8f, -20f, 48f), azimuth + 150f);

            s.zenith = L(L(C("#070B1C"), C("#3C7BC6"), day), C("#50588F"), dusk * 0.7f);
            s.horizon = L(L(C("#18223F"), C("#C2DBEC"), day), C("#F4A469"), dusk * 0.85f);
            s.below = L(L(C("#0C101D"), C("#8C948F"), day), C("#7A5A4C"), dusk * 0.5f);
            s.ambientSky = L(L(C("#26335C"), C("#9DBBE0"), day), C("#9A8FB0"), dusk * 0.5f);
            s.ambientSide = L(L(C("#1D2746"), C("#98A3AC"), day), C("#B98C74"), dusk * 0.5f);
            s.ambientGround = L(C("#10141F"), C("#66625A"), day);
            s.zenith = Mix(s.zenith, env.skyTint); s.horizon = Mix(s.horizon, env.skyTint); s.ambientSky = Mix(s.ambientSky, env.skyTint);

            // Heavy cloud flattens everything towards grey.
            var grey = L(C("#0B0F1A"), C("#8E99A6"), day);
            s.zenith = L(s.zenith, grey, overcast * 0.85f); s.horizon = L(s.horizon, L(grey, Color.white, 0.12f * day), overcast * 0.8f);
            s.ambientSky = L(s.ambientSky, L(grey, C("#26335C"), 1 - day), overcast * 0.5f);
            s.clouds = Mathf.Clamp01(env.clouds + overcast * (1.05f - env.clouds));
            s.cloud = L(L(L(C("#1C2338"), Color.white, day), C("#FFC9A3"), dusk * 0.7f), L(C("#0E121C"), C("#7D8792"), day), overcast * 0.8f);
            s.stars = Mathf.Clamp01(1f - day * 1.6f) * (1 - overcast);

            bool sunUp = elevation > -2.5f;
            float sun = MathX.Smooth(-2.5f, 12f, elevation), moon = MathX.Smooth(-2.5f, -14f, elevation);
            s.light = sunUp ? L(C("#FFA25E"), C("#FFF3DF"), MathX.Smooth(2f, 28f, elevation)) : C("#9DB4F0");
            s.intensity = (sunUp ? 0.12f + 1.35f * sun : 0.12f + 0.34f * moon) * (1 - 0.72f * overcast);
            // Keep the light a little above the horizon so shadows never stretch forever.
            s.lightDir = -(sunUp ? Direction(Mathf.Max(elevation, 7f), azimuth) : s.toMoon.y > 0.12f ? s.toMoon : Direction(8f, azimuth + 150f));

            float bright = MathX.Lerp(0.13f, 1f, Mathf.Max(day, dusk * 0.6f));
            var fogTint = L(env.fogColor, s.horizon, 0.25f + 0.35f * overcast);
            s.fog = new Color(fogTint.r * bright, fogTint.g * bright, fogTint.b * bright, 1);
            s.fogDensity = 0.0022f + env.fog * env.fog * 0.11f + mist;
            return s;
        }
    }
}
