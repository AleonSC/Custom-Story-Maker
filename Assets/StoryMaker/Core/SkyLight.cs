using UnityEngine;

namespace StoryMaker
{
    /// <summary>Works out sun, sky, fog and ambient colours for a time of day and weather.</summary>
    public struct SkyLight
    {
        public Vector3 toSun, toMoon, lightDir;       // lightDir is the way the light travels
        public Color light, zenith, horizon, below, ambientSky, ambientSide, ambientGround, fog, cloud;
        public float intensity, stars, clouds, fogDensity, daylight;

        public static readonly string[] Skies = { "Normal", "Space" };
        public static readonly string[] Planets = { "None", "Earth", "Moon", "Mars", "Gas giant", "Ringed planet" };

        static Color C(string hex) => Hex.Parse(hex);
        static Color L(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(MathX.Lerp(a.r, b.r, t), MathX.Lerp(a.g, b.g, t), MathX.Lerp(a.b, b.b, t), 1); }
        static Color Mix(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, 1);
        static Vector3 Direction(float elevation, float azimuth) => MathX.Euler(-elevation, azimuth, 0) * Vector3.forward;

        /// <summary>How grey the sky gets, 0-1.</summary>
        public static float Overcast(string weather)
        {
            switch (weather) { case "Rain": return 0.75f; case "Storm": return 1f; case "Snow": return 0.6f; case "Fog": return 0.7f; default: return 0f; }
        }

        /// <summary>The way to a point on the sky, <paramref name="height"/> degrees above the horizon.</summary>
        public static Vector3 Towards(float yaw, float height) => Direction(height, yaw);

        /// <summary>No air: a black sky, hard white sunlight and no weather. With no ground either, the sun can shine from below.</summary>
        static SkyLight InSpace(float elevation, float azimuth, EnvironmentDef env, float mist)
        {
            bool up = elevation > -2.5f || !env.ground; float sun = env.ground ? MathX.Smooth(-2.5f, 3f, elevation) : 1f;
            var s = new SkyLight { daylight = 0, stars = 1, clouds = 0, toSun = Direction(elevation, azimuth), toMoon = Vector3.down };
            s.zenith = s.horizon = s.below = Mix(C("#020308"), env.skyTint); s.cloud = Color.black;
            s.ambientSky = Mix(C("#454C5C"), env.skyTint); s.ambientSide = Mix(C("#414651"), env.skyTint); s.ambientGround = C("#38383C");
            s.light = up ? C("#FFF8EC") : C("#8FA6D8"); s.intensity = up ? 0.15f + 1.45f * sun : 0.15f;
            s.lightDir = up ? -Direction(env.ground ? Mathf.Max(elevation, 5f) : elevation, azimuth) : -Direction(40f, env.planetYaw);
            s.fog = L(Color.black, env.fogColor, env.fog); s.fogDensity = env.fog * env.fog * 0.11f + mist;
            return s;
        }

        public static SkyLight At(float hour, EnvironmentDef env, float overcast, float mist)
        {
            hour = Mathf.Repeat(hour, 24f);
            float elevation = 62f * Mathf.Sin(Mathf.PI * (hour - 6f) / 12f) + 8f, azimuth = env.sunYaw + 180f + (hour - 12f) * 9f;
            if (env.sky == "Space") return InSpace(elevation, azimuth, env, mist);
            float day = MathX.Smooth(-7f, 14f, elevation), dusk = Mathf.Exp(-(elevation - 2f) * (elevation - 2f) / 90f);
            var s = new SkyLight { daylight = day };
            s.toSun = Direction(elevation, azimuth);
            s.toMoon = Direction(Mathf.Clamp(-elevation * 0.8f, -20f, 48f), azimuth + 150f);

            s.zenith = L(L(C("#070B1C"), C("#3C7BC6"), day), C("#50588F"), dusk * 0.7f);
            s.horizon = L(L(C("#18223F"), C("#C2DBEC"), day), C("#F4A469"), dusk * 0.85f);
            s.below = L(L(C("#0C101D"), C("#8C948F"), day), C("#7A5A4C"), dusk * 0.5f);
            s.ambientSky = L(L(C("#5A6A98"), C("#A3BFE2"), day), C("#B7A6BE"), dusk * 0.6f);
            s.ambientSide = L(L(C("#48547E"), C("#9EA8B0"), day), C("#C79A80"), dusk * 0.6f);
            s.ambientGround = L(C("#2C3246"), C("#6E6A61"), day);
            s.zenith = Mix(s.zenith, env.skyTint); s.horizon = Mix(s.horizon, env.skyTint); s.ambientSky = Mix(s.ambientSky, env.skyTint);

            // Heavy cloud flattens everything towards grey.
            var grey = L(C("#121723"), C("#8E99A6"), day);
            s.zenith = L(s.zenith, grey, overcast * 0.85f); s.horizon = L(s.horizon, L(grey, Color.white, 0.12f * day), overcast * 0.8f);
            s.ambientSky = L(s.ambientSky, L(grey, C("#5A606E"), 1 - day), overcast * 0.6f); s.ambientSide = L(s.ambientSide, L(C("#949A9F"), C("#474C58"), 1 - day), overcast * 0.6f);
            s.clouds = Mathf.Clamp01(env.clouds + overcast * (1.05f - env.clouds));
            s.cloud = L(L(L(C("#1C2338"), Color.white, day), C("#FFC9A3"), dusk * 0.7f), L(C("#181E2B"), C("#7D8792"), day), overcast * 0.8f);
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
