using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Builds particle effects in code: fire, smoke, confetti, rain and so on.</summary>
    public static class Effects
    {
        static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        // ---- Little pictures ----

        static Texture2D Picture(string name)
        {
            if (pictures.TryGetValue(name, out var t) && t != null) return t;
            const int S = 64;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f, r = Mathf.Sqrt(u * u + v * v), a;
                    switch (name)
                    {
                        case "smoke":
                            float n = MathX.Noise(u * 2.2f + 7f, v * 2.2f + 3f, 1f) * 0.6f + MathX.Noise(u * 5f, v * 5f, 9f) * 0.4f;
                            a = Mathf.Clamp01(1.15f - r * 1.15f) * Mathf.Clamp01(0.35f + n); a *= a > 0f ? 1f : 0f; break;
                        case "star":
                            float beam = Mathf.Max(0f, 1f - Mathf.Abs(u) * 14f) * Mathf.Max(0f, 1f - Mathf.Abs(v)) + Mathf.Max(0f, 1f - Mathf.Abs(v) * 14f) * Mathf.Max(0f, 1f - Mathf.Abs(u));
                            a = Mathf.Clamp01(beam + Mathf.Exp(-r * r * 26f)); break;
                        case "heart":
                            float hx = u * 1.25f, hy = v * 1.25f + 0.12f, h = hx * hx + hy * hy - 0.62f;
                            a = Mathf.Clamp01((hx * hx * hy * hy * hy - h * h * h) * 60f); break;
                        case "square": a = Mathf.Abs(u) < 0.86f && Mathf.Abs(v) < 0.6f ? 1f : 0f; break;
                        case "streak": a = Mathf.Clamp01(1f - Mathf.Abs(u) * 1.2f) * Mathf.Clamp01(1f - Mathf.Abs(v)); break;
                        default: a = Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f); break;
                    }
                    px[x + y * S] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px); t.Apply(true, true);
            return pictures[name] = t;
        }

        static Material Mat(string picture, bool additive, float boost = 1f)
        {
            var key = picture + additive + boost;
            if (materials.TryGetValue(key, out var m) && m != null) return m;
            m = Looks.Particles(Picture(picture), additive, boost);
            m.hideFlags = HideFlags.HideAndDontSave;
            return materials[key] = m;
        }

        // ---- Building blocks ----

        sealed class Recipe
        {
            public string picture = "soft"; public bool additive; public float boost = 1f;
            public float rate = 20f, life = 1f, lifeMax, speed = 1f, speedMax, size = 0.2f, sizeMax, gravity, radius = 0.1f, angle = 15f, noise, swirl = 0.6f, drag, stretch, opacity = 1f;
            public int burst, max = 400;
            public bool sphere, flutter, spin = true, world = true, box;
            public Vector3 area;
            public Color[] colors = { Color.white };                 // over lifetime
            public Color[] pick;                                     // random start colour
            public float[] sizes = { 1f, 1f };                       // over lifetime
            public float fadeIn = 0.1f, fadeOut = 0.4f;
            public Vector3 wind;
        }

        static Gradient Over(Recipe r)
        {
            var c = new GradientColorKey[Mathf.Max(2, r.colors.Length)];
            for (int i = 0; i < c.Length; i++) c[i] = new GradientColorKey(r.colors[Mathf.Min(i, r.colors.Length - 1)], i / (float)(c.Length - 1));
            var g = new Gradient();
            g.SetKeys(c, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(r.opacity, Mathf.Clamp(r.fadeIn, 0.01f, 0.5f)), new GradientAlphaKey(r.opacity, Mathf.Clamp(1f - r.fadeOut, 0.51f, 0.98f)), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        /// <param name="seconds">How long to keep making particles. 0 = for ever.</param>
        static ParticleSystem Make(Transform parent, Recipe r, float size, Color tint, float seconds)
        {
            bool looping = seconds <= 0f;
            var g = new GameObject("Particles");
            g.SetActive(false);                                      // settings can only be changed while it isn't playing
            g.transform.SetParent(parent, false);
            var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true; main.loop = looping; main.duration = looping ? 5f : Mathf.Max(0.05f, seconds);
            main.startLifetime = new ParticleSystem.MinMaxCurve(r.life, r.lifeMax > 0f ? r.lifeMax : r.life * 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(r.speed * size, (r.speedMax > 0f ? r.speedMax : r.speed * 1.5f) * size);
            main.startSize = new ParticleSystem.MinMaxCurve(r.size * size, (r.sizeMax > 0f ? r.sizeMax : r.size * 1.6f) * size);
            if (r.spin) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = r.gravity; main.maxParticles = r.max;
            main.simulationSpace = r.world ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            if (r.pick != null)
            {
                var keys = new GradientColorKey[r.pick.Length];
                for (int i = 0; i < keys.Length; i++) keys[i] = new GradientColorKey(r.pick[i] * tint, (i + 1f) / keys.Length);
                var pick = new Gradient { mode = GradientMode.Fixed };
                pick.SetKeys(keys, new[] { new GradientAlphaKey(tint.a, 0f), new GradientAlphaKey(tint.a, 1f) });
                main.startColor = new ParticleSystem.MinMaxGradient(pick) { mode = ParticleSystemGradientMode.RandomColor };
            }
            else main.startColor = tint;

            var em = ps.emission;
            em.rateOverTime = r.burst > 0 && !looping && seconds < 0.3f ? 0f : r.rate;
            if (r.burst > 0) em.SetBursts(new[] { looping ? new ParticleSystem.Burst(0f, (short)r.burst, (short)r.burst, 0, 2.5f) : new ParticleSystem.Burst(0f, (short)r.burst) });

            var sh = ps.shape;
            if (r.box) { sh.shapeType = ParticleSystemShapeType.Box; sh.scale = r.area; sh.rotation = new Vector3(90, 0, 0); }
            else if (r.sphere) { sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = r.radius * size; }
            else { sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = r.angle; sh.radius = r.radius * size; sh.rotation = new Vector3(-90, 0, 0); }

            var col = ps.colorOverLifetime; col.enabled = true; col.color = new ParticleSystem.MinMaxGradient(Over(r));
            var so = ps.sizeOverLifetime; so.enabled = true;
            var curve = new AnimationCurve();
            for (int i = 0; i < r.sizes.Length; i++) curve.AddKey(i / (float)(r.sizes.Length - 1), r.sizes[i]);
            so.size = new ParticleSystem.MinMaxCurve(1f, curve);
            if (r.noise > 0f) { var n = ps.noise; n.enabled = true; n.strength = r.noise * size; n.frequency = r.swirl; n.scrollSpeed = 0.4f; }
            if (r.drag > 0f) { var l = ps.limitVelocityOverLifetime; l.enabled = true; l.drag = r.drag; l.limit = 1000f; }
            if (r.wind != Vector3.zero) { var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = r.wind.x; v.y = r.wind.y; v.z = r.wind.z; }
            if (r.flutter) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f); }

            var pr = g.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = Mat(r.picture, r.additive, r.boost);
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; pr.receiveShadows = false;
            if (r.stretch > 0f) { pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = r.stretch; pr.lengthScale = 1f; }
            g.SetActive(true);
            return ps;
        }

        static Color C(string hex) => Hex.Parse(hex);

        // ---- The effects authors can pick ----

        static readonly Color[] Party = { C("#FF5D73"), C("#FFC24B"), C("#4ADE80"), C("#38C6F4"), C("#B79AFF"), C("#FFFFFF") };

        static List<Recipe> Recipes(string name)
        {
            switch (name)
            {
                case "Fire": return new List<Recipe>
                {
                    new Recipe { additive = true, boost = 1.6f, rate = 42, life = 0.45f, lifeMax = 0.9f, speed = 0.9f, speedMax = 1.7f, size = 0.28f, sizeMax = 0.5f, radius = 0.13f, angle = 9, noise = 0.25f, colors = new[] { C("#FFE08A"), C("#FF8A2B"), C("#C8321A") }, sizes = new[] { 0.6f, 1f, 0.25f } },
                    new Recipe { picture = "smoke", rate = 7, life = 1.4f, lifeMax = 2.4f, speed = 0.8f, speedMax = 1.2f, size = 0.35f, sizeMax = 0.6f, radius = 0.1f, angle = 8, colors = new[] { C("#3A3634"), C("#6A6664") }, sizes = new[] { 0.5f, 1.8f }, fadeOut = 0.45f, fadeIn = 0.35f },
                    new Recipe { picture = "soft", additive = true, boost = 2.5f, rate = 6, life = 0.8f, lifeMax = 1.6f, speed = 1.2f, speedMax = 2.4f, size = 0.02f, sizeMax = 0.045f, radius = 0.14f, angle = 18, noise = 0.6f, colors = new[] { C("#FFD27A"), C("#FF6A1F") } },
                };
                case "Smoke": return new List<Recipe> { new Recipe { picture = "smoke", rate = 14, burst = 8, life = 2f, lifeMax = 3.4f, speed = 0.6f, speedMax = 1.1f, size = 0.5f, sizeMax = 0.9f, radius = 0.2f, angle = 14, noise = 0.2f, colors = new[] { C("#9A9A9E"), C("#C4C4C8") }, sizes = new[] { 0.5f, 1.9f }, fadeOut = 0.45f } };
                // A thread of smoke as from a cigarette: it rises straight, then curls and spreads.
                case "Thin smoke": return new List<Recipe> { new Recipe { picture = "smoke", rate = 24, life = 2.4f, lifeMax = 3.6f, speed = 0.15f, speedMax = 0.19f, size = 0.02f, sizeMax = 0.03f, radius = 0.0015f, angle = 2.5f, noise = 0.045f, swirl = 2.4f, opacity = 0.4f, colors = new[] { C("#E3E6EC"), C("#C3C8D2") }, sizes = new[] { 0.35f, 1.5f, 5f }, fadeIn = 0.06f, fadeOut = 0.49f, max = 120 } };
                // Blown out of a mouth, along the way it is turned.
                case "Breath": return new List<Recipe> { new Recipe { picture = "smoke", rate = 44, life = 1.3f, lifeMax = 2.4f, speed = 0.55f, speedMax = 0.95f, size = 0.035f, sizeMax = 0.06f, radius = 0.004f, angle = 7, noise = 0.12f, drag = 1.5f, gravity = -0.012f, opacity = 0.26f, colors = new[] { C("#E9ECF3"), C("#C3C8D4") }, sizes = new[] { 0.5f, 2.6f, 6f }, fadeIn = 0.06f, fadeOut = 0.75f } };
                case "Sparkles": return new List<Recipe> { new Recipe { picture = "star", additive = true, boost = 2f, rate = 26, burst = 26, life = 0.6f, lifeMax = 1.3f, speed = 0.2f, speedMax = 0.8f, size = 0.09f, sizeMax = 0.22f, radius = 0.6f, sphere = true, colors = new[] { C("#FFF3B8"), C("#FFD45E") }, sizes = new[] { 0.2f, 1f, 0f } } };
                case "Confetti": return new List<Recipe> { new Recipe { picture = "square", rate = 60, burst = 90, life = 2.2f, lifeMax = 3.8f, speed = 4f, speedMax = 7.5f, size = 0.06f, sizeMax = 0.1f, gravity = 0.45f, radius = 0.2f, angle = 28, drag = 1.6f, noise = 0.35f, flutter = true, pick = Party, fadeIn = 0.01f, fadeOut = 0.15f, max = 700 } };
                case "Explosion": return new List<Recipe>
                {
                    new Recipe { additive = true, boost = 3f, rate = 0, burst = 34, life = 0.25f, lifeMax = 0.6f, speed = 3f, speedMax = 8f, size = 0.7f, sizeMax = 1.4f, radius = 0.2f, sphere = true, drag = 5f, colors = new[] { C("#FFF2C0"), C("#FF9A35"), C("#A8260F") }, sizes = new[] { 0.6f, 1.2f, 0.4f }, fadeIn = 0.02f },
                    new Recipe { picture = "smoke", rate = 0, burst = 26, life = 1.2f, lifeMax = 2.4f, speed = 1.5f, speedMax = 4f, size = 0.8f, sizeMax = 1.5f, radius = 0.3f, sphere = true, drag = 3f, colors = new[] { C("#4A423C"), C("#77716B") }, sizes = new[] { 0.6f, 1.8f }, fadeOut = 0.45f },
                    new Recipe { additive = true, boost = 3f, rate = 0, burst = 50, life = 0.6f, lifeMax = 1.4f, speed = 5f, speedMax = 12f, size = 0.05f, sizeMax = 0.1f, gravity = 1f, radius = 0.1f, sphere = true, stretch = 0.05f, spin = false, colors = new[] { C("#FFE7A0"), C("#FF7A22") } },
                };
                case "Magic": return new List<Recipe>
                {
                    new Recipe { picture = "star", additive = true, boost = 2f, rate = 34, burst = 30, life = 0.9f, lifeMax = 1.8f, speed = 0.4f, speedMax = 1.3f, size = 0.07f, sizeMax = 0.2f, radius = 0.55f, angle = 6, noise = 0.7f, colors = new[] { C("#C9A6FF"), C("#6FC7FF"), C("#FF9AE8") }, sizes = new[] { 0.2f, 1f, 0f } },
                    new Recipe { additive = true, boost = 0.8f, rate = 9, life = 0.8f, lifeMax = 1.6f, speed = 0.3f, speedMax = 0.7f, size = 0.5f, sizeMax = 0.9f, radius = 0.35f, angle = 6, colors = new[] { C("#7A4FD6"), C("#3D6BD6") }, fadeOut = 0.45f },
                };
                case "Dust": return new List<Recipe> { new Recipe { picture = "smoke", rate = 12, burst = 18, life = 0.8f, lifeMax = 1.6f, speed = 0.8f, speedMax = 1.8f, size = 0.35f, sizeMax = 0.7f, radius = 0.4f, angle = 75, drag = 2.4f, colors = new[] { C("#C9B797"), C("#DDD0B8") }, sizes = new[] { 0.5f, 1.5f }, fadeOut = 0.45f } };
                case "Hearts": return new List<Recipe> { new Recipe { picture = "heart", rate = 7, burst = 7, life = 1.4f, lifeMax = 2.2f, speed = 0.6f, speedMax = 1.1f, size = 0.14f, sizeMax = 0.26f, radius = 0.35f, angle = 10, noise = 0.35f, spin = false, colors = new[] { C("#FF4F79"), C("#FF8FB0") }, sizes = new[] { 0.3f, 1f, 0.9f } } };
                case "Fireflies": return new List<Recipe> { new Recipe { additive = true, boost = 3f, rate = 7, burst = 14, life = 3f, lifeMax = 6f, speed = 0.05f, speedMax = 0.25f, size = 0.05f, sizeMax = 0.1f, radius = 2.4f, sphere = true, noise = 0.8f, colors = new[] { C("#E4FF7A"), C("#B9FF5E") }, fadeIn = 0.3f } };
                case "Fountain": return new List<Recipe>
                {
                    new Recipe { rate = 150, life = 0.9f, lifeMax = 1.2f, speed = 4.2f, speedMax = 5f, size = 0.07f, sizeMax = 0.14f, gravity = 1f, radius = 0.05f, angle = 11, colors = new[] { C("#E8F6FF"), C("#A9D8F5") }, sizes = new[] { 0.6f, 1.6f }, max = 700, stretch = 0.03f, spin = false },
                    new Recipe { picture = "smoke", rate = 14, life = 0.6f, lifeMax = 1.1f, speed = 0.4f, speedMax = 0.9f, size = 0.3f, sizeMax = 0.55f, radius = 0.5f, angle = 60, colors = new[] { C("#DCEFFA") }, sizes = new[] { 0.5f, 1.4f }, fadeOut = 0.45f },
                };
                // ---- Only used by fights ----
                case "Impact": return new List<Recipe>
                {
                    new Recipe { picture = "smoke", rate = 0, burst = 5, life = 0.3f, lifeMax = 0.6f, speed = 0.4f, speedMax = 1.2f, size = 0.12f, sizeMax = 0.26f, radius = 0.02f, sphere = true, drag = 3f, colors = new[] { C("#B9B2A6"), C("#8F8A82") }, sizes = new[] { 0.5f, 1.4f }, fadeOut = 0.8f },
                    new Recipe { additive = true, boost = 3f, rate = 0, burst = 7, life = 0.12f, lifeMax = 0.3f, speed = 1.5f, speedMax = 4.5f, size = 0.018f, sizeMax = 0.035f, gravity = 0.8f, radius = 0.01f, sphere = true, stretch = 0.05f, spin = false, colors = new[] { C("#FFE9B0"), C("#FF9A3C") } }
                };
                case "Hit": return new List<Recipe>
                {
                    new Recipe { picture = "star", additive = true, boost = 2f, rate = 0, burst = 6, life = 0.12f, lifeMax = 0.24f, speed = 1f, speedMax = 2.6f, size = 0.1f, sizeMax = 0.2f, radius = 0.04f, sphere = true, drag = 4f, colors = new[] { C("#FFFFFF"), C("#FFC24B") } },
                    new Recipe { picture = "smoke", rate = 0, burst = 3, life = 0.2f, lifeMax = 0.4f, speed = 0.3f, speedMax = 0.8f, size = 0.14f, sizeMax = 0.24f, radius = 0.04f, sphere = true, colors = new[] { C("#FFFFFF") }, fadeOut = 0.8f }
                };
                case "Flash": return new List<Recipe>
                {
                    new Recipe { additive = true, boost = 4f, rate = 0, burst = 3, life = 0.03f, lifeMax = 0.06f, speed = 0.1f, speedMax = 0.5f, size = 0.12f, sizeMax = 0.26f, radius = 0.01f, sphere = true },
                    new Recipe { picture = "smoke", rate = 0, burst = 2, life = 0.3f, lifeMax = 0.6f, speed = 0.3f, speedMax = 0.7f, size = 0.08f, sizeMax = 0.14f, radius = 0.01f, sphere = true, colors = new[] { C("#C9C9C9") }, fadeOut = 0.8f }
                };
                default: return new List<Recipe>();
            }
        }

        /// <summary>An effect that keeps going until its object is destroyed.</summary>
        public static GameObject Loop(Transform parent, string effect, float size, Color tint)
        {
            var g = new GameObject(effect);
            g.transform.SetParent(parent, false);
            foreach (var r in Recipes(effect)) Make(g.transform, r, size, tint, 0f);
            return g;
        }

        /// <summary>Plays an effect, lets it die down, then removes it.</summary>
        /// <param name="way">Where it goes, if not up.</param>
        public static void Burst(Transform home, Vector3 at, string effect, float size, Color tint, float seconds, Vector3? way = null)
        {
            var g = new GameObject(effect);
            g.transform.SetParent(home, false);
            g.transform.position = at;
            if (way.HasValue) g.transform.rotation = Quaternion.FromToRotation(Vector3.up, way.Value);
            foreach (var r in Recipes(effect)) Make(g.transform, r, size, tint, Mathf.Max(0.05f, seconds));
            Object.Destroy(g, seconds + 7f);
        }

        // ---- Weather ----

        /// <summary>Falling rain or snow around a point that follows the camera. Stops at roofs and floors.</summary>
        public static ParticleSystem Weather(Transform parent, string kind)
        {
            Recipe r;
            switch (kind)
            {
                case "Rain": case "Storm":
                    r = new Recipe { picture = "streak", rate = kind == "Storm" ? 1500 : 850, life = 1.1f, lifeMax = 1.3f, speed = 0.01f, speedMax = 0.02f, size = 0.018f, sizeMax = 0.03f, box = true, area = new Vector3(36, 36, 0.1f), wind = new Vector3(kind == "Storm" ? 4f : 1f, -17f, 0), stretch = 0.035f, spin = false, colors = new[] { C("#B9CBDD") }, fadeIn = 0.02f, fadeOut = 0.05f, max = 2600 };
                    break;
                case "Snow":
                    r = new Recipe { rate = 420, life = 6f, lifeMax = 8f, speed = 0.01f, speedMax = 0.02f, size = 0.05f, sizeMax = 0.1f, box = true, area = new Vector3(36, 36, 0.1f), wind = new Vector3(0.5f, -2f, 0.2f), noise = 0.5f, colors = new[] { Color.white }, fadeIn = 0.05f, fadeOut = 0.1f, max = 3600 };
                    break;
                default: return null;
            }
            var ps = Make(parent, r, 1f, Color.white, 0f);
            ps.Simulate(kind == "Snow" ? 6f : 1.2f, true, true); ps.Play();
            var hit = ps.collision;
            hit.enabled = true; hit.type = ParticleSystemCollisionType.World; hit.mode = ParticleSystemCollisionMode.Collision3D;
            hit.collidesWith = Looks.SolidMask; hit.lifetimeLoss = 1f; hit.bounce = 0f; hit.dampen = 1f; hit.quality = ParticleSystemCollisionQuality.Medium; hit.radiusScale = 0.1f;
            return ps;
        }
    }
}
