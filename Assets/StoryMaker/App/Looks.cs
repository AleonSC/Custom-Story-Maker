using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>Turns surface settings and generated shapes into Unity materials, textures and meshes.</summary>
    public static class Looks
    {
        public const int TriggerLayer = 6, PeopleLayer = 7, HandleLayer = 8;
        /// <summary>Everything solid: used for the ground, walls, line of sight and path finding.</summary>
        public const int SolidMask = 1;

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), BumpMap = Shader.PropertyToID("_BumpMap"), BaseColor = Shader.PropertyToID("_BaseColor"),
            Smoothness = Shader.PropertyToID("_Smoothness"), Metallic = Shader.PropertyToID("_Metallic"), Emission = Shader.PropertyToID("_EmissionColor"), EmissionMap = Shader.PropertyToID("_EmissionMap"), FlatColor = Shader.PropertyToID("_Color");

        static Material solid, clear, layer, flat, sky, particle, text;
        static Font font;

        /// <summary>Loads the checked-in materials. They exist so the shaders are included in builds.</summary>
        public static void Init()
        {
            solid = Load("Lit", "Universal Render Pipeline/Lit");
            clear = Load("LitClear", "Universal Render Pipeline/Lit");
            layer = Load("LitLayer", "Universal Render Pipeline/Lit");
            flat = Load("Gizmo", "StoryMaker/Gizmo");
            sky = Load("Sky", "StoryMaker/Sky");
            particle = Load("Particle", "StoryMaker/Particle");
            text = Load("Text", "StoryMaker/Text");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var n in TextureGen.Names) if (!textures.ContainsKey(n) && !making.ContainsKey(n)) { var name = n; making[n] = Task.Run(() => TextureGen.Make(name)); }
        }

        static Material Load(string name, string shader)
        {
            var m = Resources.Load<Material>("StoryMaker/Materials/" + name);
            if (m != null && m.shader != null && m.shader.isSupported) return m;
            var s = Shader.Find(shader);
            if (s == null) { Debug.LogError("Story Maker: the shader \"" + shader + "\" is missing. Reimport Assets/StoryMaker."); s = Shader.Find("Universal Render Pipeline/Unlit"); }
            m = new Material(s) { name = name };
            if (name == "Lit" || name == "LitClear") { m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_EMISSION"); }
            if (name == "LitClear") MakeClear(m); else if (name == "LitLayer") MakeLayer(m);
            return m;
        }

        /// <summary>The same settings URP's own inspector applies when a material is switched to transparent.</summary>
        public static void MakeClear(Material m)
        {
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_ZWrite", 0); m.SetFloat("_BlendModePreserveSpecular", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>Something that lies over the ground in places: one picture says where, another gives the pattern.</summary>
        public static void MakeLayer(Material m) { MakeClear(m); m.EnableKeyword("_DETAIL_MULX2"); m.renderQueue = (int)RenderQueue.GeometryLast + 1; }

        // ---- Materials ----

        static bool IsClear(Material m) => m.renderQueue >= (int)RenderQueue.Transparent;

        /// <summary>Applies a surface to a material the caller owns, swapping it when it has to become see-through.</summary>
        public static Material Surface(Material current, SurfaceDef s, float alpha = 1f)
        {
            var c = s.color; c.a = Mathf.Clamp01(c.a * alpha);
            bool needClear = c.a < 0.996f;
            if (current == null || IsClear(current) != needClear) { Object.Destroy(current); current = new Material(needClear ? clear : solid); }
            var (albedo, normal) = Textures(s.pattern);
            current.SetTexture(BaseMap, albedo); current.SetTexture(BumpMap, normal);
            current.SetColor(BaseColor, c);
            current.SetFloat(Smoothness, Mathf.Clamp01(s.smooth)); current.SetFloat(Metallic, Mathf.Clamp01(s.metallic));
            // Only the lit windows shine, not the wall around them.
            current.SetTexture(EmissionMap, s.pattern == "Window lights" ? albedo : null);
            current.SetColor(Emission, s.glow <= 0f ? Color.black : s.color.linear * (s.glow * 1.8f));
            return current;
        }

        /// <param name="where">Covers the whole mesh, whose texture goes from 0 to 1. Its see-through part leaves the ground bare.</param>
        /// <param name="order">Higher ones lie on top.</param>
        public static Material Layer(Material m, Texture2D where, string pattern, Color color, float smooth, float repeat, int order)
        {
            if (m == null) { m = new Material(layer); m.EnableKeyword("_DETAIL_MULX2"); }
            var (albedo, normal) = Textures(pattern);
            m.SetTexture(BaseMap, where); m.SetTexture("_DetailAlbedoMap", albedo); m.SetTexture("_DetailNormalMap", normal); m.SetTextureScale("_DetailAlbedoMap", Vector2.one * repeat);
            // The shader doubles the pattern, so start from half the colour.
            var c = (color.linear * 0.5f).gamma; c.a = 1f; m.SetColor(BaseColor, c);
            m.SetFloat(Smoothness, smooth); m.renderQueue = (int)RenderQueue.GeometryLast + 1 + order;
            return m;
        }
        /// <summary>How often a texture repeats across a mesh that it would otherwise cover once.</summary>
        public static void Repeat(Material m, Vector2 times, Vector2 shift) { m.SetTextureScale(BaseMap, times); m.SetTextureOffset(BaseMap, shift); }

        static readonly SurfaceDef plain = new SurfaceDef();
        public static Material Plain(Material current, Color color, float smooth, float metallic, float alpha = 1f)
        {
            plain.color = color; plain.smooth = smooth; plain.metallic = metallic;
            return Surface(current, plain, alpha);
        }

        /// <summary>Skin: rosier where the mesh asks for it with its texture coordinate.</summary>
        public static Material Skin(Material current, Color color, float smooth, float metallic, float alpha = 1f)
        {
            if (flush == null)
            {
                flush = new Texture2D(32, 2, TextureFormat.RGBA32, false) { name = "Flush", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < 64; i++) flush.SetPixel(i % 32, i / 32, FaceMeshes.Flushed(i % 32 / 31f));
                flush.Apply();
            }
            var m = Plain(current, color, smooth, metallic, alpha); m.SetTexture(BaseMap, flush); return m;
        }
        static Texture2D flush;

        /// <summary>Unlit colour for editor handles and areas.</summary>
        public static Material Flat(Color color, bool onTop, float shade = 0f)
        {
            var m = new Material(flat);
            m.SetColor(FlatColor, color);
            m.SetFloat("_ZTest", (float)(onTop ? CompareFunction.Always : CompareFunction.LessEqual));
            m.SetFloat("_Shade", shade);
            return m;
        }
        public static void Recolor(Material m, Color c) => m.SetColor(FlatColor, c);

        public static Material Sky() => new Material(sky);

        public static Material Particles(Texture2D picture, bool additive, float boost)
        {
            var m = new Material(particle);
            m.SetTexture("_MainTex", picture);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Boost", boost);
            return m;
        }

        public static Font Font => font;
        public static Material Text()
        {
            var m = new Material(text);
            if (font != null) m.SetTexture("_MainTex", font.material.mainTexture);
            return m;
        }

        // ---- Textures ----

        static readonly Dictionary<string, Task<TextureData>> making = new Dictionary<string, Task<TextureData>>();
        static readonly Dictionary<string, (Texture2D albedo, Texture2D normal)> textures = new Dictionary<string, (Texture2D, Texture2D)>();

        static (Texture2D albedo, Texture2D normal) Textures(string pattern)
        {
            if (Array.IndexOf(TextureGen.Names, pattern) < 0) pattern = "Plain";
            if (textures.TryGetValue(pattern, out var t) && t.albedo != null) return t;
            var data = making.TryGetValue(pattern, out var task) ? task.Result : TextureGen.Make(pattern);
            making.Remove(pattern);
            Texture2D Upload(Color32[] px, bool linear)
            {
                var x = new Texture2D(data.size, data.size, TextureFormat.RGBA32, true, linear) { name = pattern, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8, hideFlags = HideFlags.HideAndDontSave };
                x.SetPixels32(px);
                x.Apply(true, true);
                return x;
            }
            return textures[pattern] = (Upload(data.albedo, false), Upload(data.normal, true));
        }

        // ---- Meshes ----

        public static Mesh ToMesh(MeshData d, string name) => Fill(new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave }, d);

        public static Mesh Fill(Mesh m, MeshData d)
        {
            m.Clear();
            if (d.v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
            m.SetVertices(d.v); m.SetNormals(d.n);
            if (d.uv.Count == d.v.Count) m.SetUVs(0, d.uv);
            m.SetTriangles(d.t, 0);
            if (d.uv.Count == d.v.Count) m.RecalculateTangents();
            if (d.weights != null) m.boneWeights = d.weights;
            m.RecalculateBounds();
            return m;
        }

        static readonly Dictionary<string, Mesh> basic = new Dictionary<string, Mesh>();

        /// <summary>The unstretched mesh of a shape. Shared; never destroy it.</summary>
        public static Mesh Shape(string shape)
        {
            var info = ShapeLibrary.Get(shape);
            if (basic.TryGetValue(info.name, out var m) && m != null) return m;
            return basic[info.name] = ToMesh(info.Mesh.BoxMapped(Vector3.one, 1f), info.name);
        }

        sealed class Fitted { public Mesh mesh; public int users; }
        static readonly Dictionary<string, Fitted> fitted = new Dictionary<string, Fitted>();
        static readonly List<string> idle = new List<string>();

        /// <summary>A shape whose texture is laid out for its real size. Give it back with <see cref="Return"/>.</summary>
        public static Mesh Fit(string shape, Vector3 size, string pattern, float tiling, out string key)
        {
            var info = ShapeLibrary.Get(shape);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            key = info.name + "|" + size.x.ToString("0.00") + "|" + size.y.ToString("0.00") + "|" + size.z.ToString("0.00") + "|" + tiling.ToString("0.00") + (pattern == "Window lights" || pattern == "Soft spot" ? pattern : "");
            if (!fitted.TryGetValue(key, out var f) || f.mesh == null) fitted[key] = f = new Fitted { mesh = ToMesh(info.Fitted(size, pattern, tiling), info.name) };
            if (f.users++ == 0) idle.Remove(key);
            return f.mesh;
        }

        public static void Return(string key)
        {
            if (key == null || !fitted.TryGetValue(key, out var f) || --f.users > 0) return;
            idle.Add(key);
            while (idle.Count > 60) { var old = idle[0]; idle.RemoveAt(0); Object.Destroy(fitted[old].mesh); fitted.Remove(old); }
        }

        /// <summary>Line mesh made of pairs of points.</summary>
        public static Mesh Lines(string name, params Vector3[] points)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(points);
            var n = new Vector3[points.Length]; var idx = new int[points.Length];
            for (int i = 0; i < points.Length; i++) { n[i] = Vector3.up; idx[i] = i; }
            m.SetNormals(n);
            m.SetIndices(idx, MeshTopology.Lines, 0);
            return m;
        }

        /// <summary>Adds a mesh to look at, with no collider and no shadow.</summary>
        public static MeshRenderer Attach(Transform parent, string name, Mesh mesh, Material material, int layer = 0)
        {
            var g = new GameObject(name) { layer = layer };
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }
    }
}
