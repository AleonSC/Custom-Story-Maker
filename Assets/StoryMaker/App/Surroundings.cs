using UnityEngine;
using UnityEngine.Rendering;

namespace StoryMaker
{
    /// <summary>Sun, sky, fog, ground, weather and background sound for a scene.</summary>
    public sealed class Surroundings
    {
        static readonly int Zenith = Shader.PropertyToID("_Zenith"), Horizon = Shader.PropertyToID("_Horizon"), Below = Shader.PropertyToID("_Below"), SunColor = Shader.PropertyToID("_SunColor"), CloudColor = Shader.PropertyToID("_CloudColor"),
            SunDir = Shader.PropertyToID("_SunDir"), MoonDir = Shader.PropertyToID("_MoonDir"), CloudAmount = Shader.PropertyToID("_Clouds"), Stars = Shader.PropertyToID("_Stars"), Drift = Shader.PropertyToID("_Drift"), Flash = Shader.PropertyToID("_Flash"), Bolt = Shader.PropertyToID("_Bolt"),
            Space = Shader.PropertyToID("_Space"), Planet = Shader.PropertyToID("_Planet"), PlanetSize = Shader.PropertyToID("_PlanetSize"), PlanetDir = Shader.PropertyToID("_PlanetDir");

        readonly Transform root;
        readonly Light sun;
        readonly Material sky;
        readonly bool sounds;
        LandView land;
        GameObject ground; Material groundMat; string groundKey, groundMesh;
        ParticleSystem weather; string weatherKind = "";
        EnvironmentDef env = new EnvironmentDef();
        float overcast, mist, drift, flash, nextFlash = 6f, probeWait;
        Color probeColor; bool settled; Vector4 bolt;
        float hourFrom, hourTo, hourTime = 1f, hourLength = 1f;

        public float Hour { get; private set; } = 14f;
        public string Weather => env.weather;

        public Surroundings(Transform parent, bool sounds)
        {
            this.sounds = sounds;
            root = new GameObject("Surroundings").transform;
            root.SetParent(parent, false);
            sky = Looks.Sky();
            sun = RenderSettings.sun;
            if (sun == null) foreach (var l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional) sun = l;
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(root, false); }
            Claim();
        }

        /// <summary>Takes over the scene-wide lighting settings, for example after the character creator had them.</summary>
        public void Claim()
        {
            sun.shadows = LightShadows.Soft; sun.useColorTemperature = false;
            RenderSettings.sun = sun; RenderSettings.skybox = sky; settled = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        }

        public void Dispose()
        {
            if (RenderSettings.skybox == sky) RenderSettings.skybox = null;
            if (sounds) Gravity(1f);
            land?.Dispose(); Object.Destroy(sky); Object.Destroy(groundMat); Looks.Return(groundKey);
            if (root != null) Object.Destroy(root.gameObject);
        }

        public void Set(EnvironmentDef e, bool instantly)
        {
            env = e;
            if (hourTime >= 1f) Hour = e.time;
            Ground();
            if (weatherKind != e.weather)
            {
                weatherKind = e.weather;
                if (weather != null) Object.Destroy(weather.gameObject);
                weather = Effects.Weather(root, e.weather);
            }
            if (instantly) { overcast = SkyLight.Overcast(e.weather); mist = MistOf(e.weather); settled = false; }
            if (sounds) { AudioBank.Music(e.music, 0.45f, 1.5f); Background(); Gravity(e.gravity); }
            Light(0f);
        }

        void Background()
        {
            string a = !string.IsNullOrEmpty(env.ambience) ? env.ambience : env.weather == "Rain" || env.weather == "Storm" ? "Rain" : env.weather == "Snow" ? "Wind" : "";
            AudioBank.Ambience(a, 0.4f, 2f);
        }

        static float MistOf(string w) => w == "Fog" ? 0.05f : w == "Storm" ? 0.008f : w == "Rain" ? 0.005f : w == "Snow" ? 0.011f : 0f;

        void Ground()
        {
            bool hills = env.ground && env.terrain != null;
            if (hills) { land = land ?? new LandView(root, sounds); land.Show(env); } else { land?.Dispose(); land = null; }
            if (!env.ground || hills) { if (ground != null) ground.SetActive(false); return; }
            float size = Mathf.Clamp(env.groundSize, 4f, 1000f);
            if (ground == null)
            {
                ground = new GameObject("Ground");
                ground.transform.SetParent(root, false);
                ground.AddComponent<MeshFilter>(); ground.AddComponent<MeshRenderer>(); ground.AddComponent<BoxCollider>();
            }
            ground.SetActive(true);
            // A thick slab whose top is at zero, so nothing falls through.
            var s = new Vector3(size, 2f, size);
            ground.transform.localPosition = new Vector3(0, -1f, 0); ground.transform.localScale = s;
            float tile = Tile(env.groundPattern);
            var key = size.ToString("0.0") + "|" + tile;
            if (groundMesh != key) { groundMesh = key; Looks.Return(groundKey); ground.GetComponent<MeshFilter>().sharedMesh = Looks.Fit("Cube", s, "", tile, out groundKey); }
            groundMat = Looks.Surface(groundMat, Bare(env));
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMat;
        }

        /// <summary>Craters need room, so moon dust is laid out much larger than grass or gravel.</summary>
        public static float Tile(string pattern) => pattern == "Moon dust" ? 8f : 0.5f;
        public static float Smooth(string pattern) => pattern == "Water" ? 0.9f : 0.12f;
        public static SurfaceDef Bare(EnvironmentDef e) => new SurfaceDef { color = e.groundColor, pattern = e.groundPattern, smooth = Smooth(e.groundPattern) };

        public bool IsGround(Collider c) => c != null && (ground != null && c.gameObject == ground || land != null && land.Has(c));
        /// <summary>The hills of the scene, or null when it is flat.</summary>
        public LandView Land => land;
        /// <summary>How high the ground is here. Zero without hills.</summary>
        public float Height(Vector3 p) => land != null ? land.land.Height(p.x, p.z) : 0f;

        // ---- Story changes ----

        public void ChangeHour(float hour, float seconds)
        {
            env.time = hour;
            hourFrom = Hour; hourTo = hour;
            // Always move forwards through the day.
            while (hourTo < hourFrom) hourTo += 24f;
            hourLength = Mathf.Max(0.01f, seconds); hourTime = 0f;
        }
        public bool HourMoving => hourTime < 1f;

        /// <summary>1 is normal. Things in a story fall a bit faster than in life, which feels better to play.</summary>
        public static void Gravity(float amount) => Physics.gravity = new Vector3(0, -14f * Mathf.Clamp(amount, 0.05f, 3f), 0);
        public void ChangeGravity(float amount) { env.gravity = amount; Gravity(amount); }

        /// <summary>A bolt of lightning somewhere ahead of the viewer, with its thunder.</summary>
        public void Strike()
        {
            var cam = Camera.main;
            flash = 1f; bolt = new Vector4(((cam != null ? cam.transform.eulerAngles.y : 0f) + Random.Range(-40f, 40f)) * Mathf.Deg2Rad, Random.Range(0f, 90f), 0, 0);
            if (sounds) AudioBank.Play("Thunder", 0.5f, Random.Range(0.8f, 1.1f));
        }

        public void ChangeWeather(string w) { env.weather = w; Set(env, false); }

        // ---- Every frame ----

        public void Tick(float dt, Vector3 viewer)
        {
            if (hourTime < 1f)
            {
                hourTime = Mathf.Min(1f, hourTime + dt / hourLength);
                Hour = Mathf.Repeat(Mathf.Lerp(hourFrom, hourTo, Mathf.SmoothStep(0f, 1f, hourTime)), 24f);
            }
            overcast = Mathf.MoveTowards(overcast, SkyLight.Overcast(env.weather), dt * 0.4f);
            mist = Mathf.MoveTowards(mist, MistOf(env.weather), dt * 0.02f);
            drift += dt * (env.weather == "Storm" ? 2.2f : 0.6f);
            if (env.weather == "Storm" && dt > 0f && (nextFlash -= dt) <= 0f)
            {
                nextFlash = Random.Range(5f, 16f); Strike();
            }
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.4f);
            land?.Tick(dt);
            if (weather != null) weather.transform.position = viewer + Vector3.up * (weatherKind == "Snow" ? 11f : 14f);
            Light(dt);
        }

        void Light(float dt)
        {
            var s = SkyLight.At(Hour, env, overcast, mist);
            float strike = flash * flash * (0.6f + 0.4f * Mathf.Sin(flash * 40f));
            sun.transform.rotation = Quaternion.LookRotation(s.lightDir);
            sun.color = Color.Lerp(s.light, Color.white, strike); sun.intensity = s.intensity + strike * 1.6f;
            sun.shadowStrength = Mathf.Lerp(0.92f, 0.5f, overcast);
            var boost = Color.white * (strike * 0.5f); boost.a = 0f;
            RenderSettings.ambientSkyColor = s.ambientSky + boost; RenderSettings.ambientEquatorColor = s.ambientSide + boost; RenderSettings.ambientGroundColor = s.ambientGround;
            RenderSettings.fogColor = s.fog; RenderSettings.fogDensity = s.fogDensity;
            RenderSettings.reflectionIntensity = Mathf.Lerp(0.35f, 0.85f, s.daylight);
            sky.SetColor(Zenith, s.zenith); sky.SetColor(Horizon, Color.Lerp(s.horizon, s.fog, Mathf.Clamp01(s.fogDensity * 18f))); sky.SetColor(Below, Color.Lerp(s.below, s.fog, Mathf.Clamp01((env.sky == "Space" ? 0f : 0.35f) + s.fogDensity * 18f)));
            sky.SetColor(SunColor, s.light); sky.SetColor(CloudColor, s.cloud);
            sky.SetVector(SunDir, s.toSun); sky.SetVector(MoonDir, s.toMoon);
            sky.SetFloat(CloudAmount, s.clouds); sky.SetFloat(Stars, s.stars); sky.SetFloat(Drift, drift); sky.SetFloat(Flash, strike); sky.SetVector(Bolt, bolt);
            bool space = env.sky == "Space";
            sky.SetFloat(Space, space ? 1f : 0f); sky.SetFloat(Planet, space ? Mathf.Max(0, System.Array.IndexOf(SkyLight.Planets, env.planet)) : 0f);
            sky.SetFloat(PlanetSize, Mathf.Clamp(env.planetSize, 1f, 150f) * 0.5f * Mathf.Deg2Rad); sky.SetVector(PlanetDir, SkyLight.Towards(env.planetYaw, env.planetHeight));

            // Reflections of the sky are expensive to rebuild, so only do it when the sky has visibly changed.
            probeWait -= dt;
            float change = Mathf.Abs(s.horizon.r - probeColor.r) + Mathf.Abs(s.horizon.g - probeColor.g) + Mathf.Abs(s.zenith.b - probeColor.b);
            if (settled && (change < 0.04f || probeWait > 0f)) return;
            settled = true; probeWait = 0.7f; probeColor = new Color(s.horizon.r, s.horizon.g, s.zenith.b);
            DynamicGI.UpdateEnvironment();
        }
    }
}
