using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>
    /// Ground with hills on screen: squares of surface with the paints lying over them, and water.
    /// The editor changes <see cref="land"/> itself and says which part, so only that is made again.
    /// </summary>
    public sealed class LandView
    {
        /// <summary>People can wade but not swim, so while playing nobody sinks further into water than this.</summary>
        const float Wade = 1.25f;

        sealed class Square { public GameObject go; public Mesh mesh, solid; public MeshCollider collider; public readonly List<MeshRenderer> over = new List<MeshRenderer>(); }
        sealed class Layer { public byte[] cover; public Texture2D where; public Material mat; }

        readonly Transform root; readonly bool playing;
        Square[] squares = new Square[0]; readonly List<Layer> layers = new List<Layer>();      // the first is the rock on steep slopes
        EnvironmentDef env; string heights, painted; float floor;
        GameObject rim, water, deep; Mesh rimMesh, waterMesh; Material bare, waterMat, deepMat; string waterKey; float drift; bool sea;

        public Land land { get; private set; }

        public LandView(Transform parent, bool playing) { this.playing = playing; root = new GameObject("Land").transform; root.SetParent(parent, false); }

        public void Dispose()
        {
            Clear();
            foreach (var o in new Object[] { rimMesh, waterMesh, bare, waterMat, deepMat }) Object.Destroy(o);
            if (root != null) Object.Destroy(root.gameObject);
        }

        void Clear()
        {
            foreach (var s in squares) { Object.Destroy(s.mesh); Object.Destroy(s.solid); Object.Destroy(s.go); }
            squares = new Square[0];
            foreach (var l in layers) Drop(l);
            layers.Clear();
        }
        static void Drop(Layer l) { Object.Destroy(l.where); Object.Destroy(l.mat); }

        public bool Has(Collider c) => c.transform.parent == root && c is MeshCollider;

        /// <summary>Catches up with the story, doing only what is needed.</summary>
        public void Show(EnvironmentDef e)
        {
            env = e; var d = e.terrain;
            float low = playing && d.water ? d.waterHeight - Wade : float.MinValue;
            var was = land; bool same = was != null && d.heights == heights && d.painted == painted && Mathf.Abs(was.size - Mathf.Clamp(e.groundSize, 4f, 1000f)) < 1e-3f && was.paints.Count == d.paints.Count && low == floor && layers.Count > 0;
            Looked();
            if (same) { Water(); return; }
            land = Land.From(e); heights = d.heights; painted = d.painted;
            var all = new Patch(0, 0, land.cells, land.cells);
            if (was == null || was.cells != land.cells || was.size != land.size || was.paints.Count != land.paints.Count || low != floor || layers.Count == 0) { floor = low; Build(); Changed(all, all, true); }
            else
            {
                // Undoing usually touches a small part.
                Patch up = Patch.None, paint = Patch.None;
                for (int j = 0, n = 0; j < land.side; j++)
                    for (int i = 0; i < land.side; i++, n++)
                    {
                        if (was.h[n] != land.h[n]) up = up.With(new Patch(i, j, i, j));
                        for (int k = 0; k < land.paints.Count; k++) if (was.paints[k][n] != land.paints[k][n]) { paint = paint.With(new Patch(i, j, i, j)); break; }
                    }
                for (int k = 0; k < land.paints.Count; k++) layers[k + 1].cover = land.paints[k];
                Changed(up, paint, true);
            }
            Water();
        }

        /// <summary>Puts the current land into the scene, which is already on screen.</summary>
        public void Store() { land.Store(env); heights = env.terrain.heights; painted = env.terrain.painted; }

        /// <summary>Starts again from what is in the scene.</summary>
        public void Revert() { heights = null; Show(env); }

        // ---- Making it ----

        void Build()
        {
            Clear();
            int n = land.Chunks; squares = new Square[n * n];
            for (int i = 0; i < squares.Length; i++)
            {
                var go = new GameObject("Ground"); go.transform.SetParent(root, false);
                var s = squares[i] = new Square { go = go, mesh = new Mesh { name = "Ground", hideFlags = HideFlags.HideAndDontSave } };
                go.AddComponent<MeshFilter>().sharedMesh = s.mesh; go.AddComponent<MeshRenderer>(); s.collider = go.AddComponent<MeshCollider>();
            }
            layers.Add(new Layer { cover = new byte[land.h.Length] });
            foreach (var p in land.paints) layers.Add(new Layer { cover = p });
            foreach (var l in layers) l.where = new Texture2D(land.cells * 2, land.cells * 2, TextureFormat.RGBA32, true, true) { name = "Paint", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            Looked();
        }

        /// <summary>Colours and patterns. Cheap, so it runs on every change.</summary>
        void Looked()
        {
            var d = env.terrain; bare = Looks.Surface(bare, Surroundings.Bare(env));
            float size = Mathf.Clamp(env.groundSize, 4f, 1000f);
            Looks.Repeat(bare, Vector2.one * (size / Surroundings.Tile(env.groundPattern)), Vector2.zero);
            foreach (var s in squares) s.go.GetComponent<MeshRenderer>().sharedMaterial = bare;
            if (rim != null) rim.GetComponent<MeshRenderer>().sharedMaterial = bare;
            for (int i = 0; i < layers.Count && i <= d.paints.Count; i++)
            {
                string pattern = i == 0 ? d.cliffPattern : d.paints[i - 1].pattern; var color = i == 0 ? d.cliffColor : d.paints[i - 1].color;
                layers[i].mat = Looks.Layer(layers[i].mat, layers[i].where, pattern, color, Surroundings.Smooth(pattern), size / Surroundings.Tile(pattern), i);
            }
            Overlays();
        }

        /// <summary>Call after changing <see cref="land"/>.</summary>
        /// <param name="up">The corners whose height changed.</param>
        /// <param name="paint">The corners whose paint changed.</param>
        /// <param name="solid">Also what things stand on, which is slower. Not needed while the mouse is still moving.</param>
        public void Changed(Patch up, Patch paint, bool solid)
        {
            int last = land.cells, n = land.Chunks;
            bool Touches(int i, Patch p) => p.Any && i % n * Land.Chunk <= p.x1 && (i % n + 1) * Land.Chunk >= p.x0 && i / n * Land.Chunk <= p.z1 && (i / n + 1) * Land.Chunk >= p.z0;
            if (up.Any)
            {
                // Neighbours lean towards what moved, so their light changes too.
                up = up.Grown(1, last);
                var todo = new List<int>(); for (int i = 0; i < squares.Length; i++) if (Touches(i, up)) todo.Add(i);
                var made = new MeshData[todo.Count]; var hard = new MeshData[todo.Count];
                Parallel.For(0, todo.Count, k => { int x = todo[k] % n, z = todo[k] / n; made[k] = land.Surface(x, z); if (solid && floor > float.MinValue && Deep(x, z)) hard[k] = land.Surface(x, z, floor); });
                for (int k = 0; k < todo.Count; k++)
                {
                    var s = squares[todo[k]]; Looks.Fill(s.mesh, made[k]);
                    if (!solid) continue;
                    if (hard[k] != null) { if (s.solid == null) s.solid = new Mesh { name = "Wading ground", hideFlags = HideFlags.HideAndDontSave }; Looks.Fill(s.solid, hard[k]); }
                    s.collider.sharedMesh = null; s.collider.sharedMesh = hard[k] != null ? s.solid : s.mesh;
                }
                if (up.x0 == 0 || up.z0 == 0 || up.x1 == last || up.z1 == last) Rim();
                land.Cliffs(layers[0].cover, up); Draw(0, up);
            }
            if (paint.Any) for (int i = 1; i < layers.Count; i++) Draw(i, paint);
            Overlays();
        }

        /// <summary>Whether some of this square is further down than anyone may go.</summary>
        bool Deep(int cx, int cz)
        {
            for (int j = cz * Land.Chunk; j <= Mathf.Min(land.cells, (cz + 1) * Land.Chunk); j++) for (int i = cx * Land.Chunk; i <= Mathf.Min(land.cells, (cx + 1) * Land.Chunk); i++) if (land.h[i + j * land.side] < floor) return true;
            return false;
        }

        void Draw(int i, Patch p)
        {
            var t = layers[i].where; var px = land.Mask(layers[i].cover, t.width, i, ref p);
            t.SetPixels32(p.x0, p.z0, p.x1 - p.x0 + 1, p.z1 - p.z0 + 1, px); t.Apply(true);
        }

        /// <summary>Lays each paint over the squares that have any of it.</summary>
        void Overlays()
        {
            int n = squares.Length == 0 ? 0 : land.Chunks;
            for (int i = 0; i < squares.Length; i++)
                for (int k = 0; k < layers.Count; k++)
                {
                    var s = squares[i]; bool want = (k > 0 || env.terrain.cliffs) && land.Covers(layers[k].cover, i % n, i / n);
                    while (s.over.Count <= k) s.over.Add(null);
                    if (want && s.over[k] == null)
                    {
                        s.over[k] = Looks.Attach(s.go.transform, "Paint", s.mesh, layers[k].mat); s.over[k].receiveShadows = true;
                        // A few millimetres apart, so they never flicker.
                        s.over[k].transform.localPosition = new Vector3(0, 0.003f * (k + 1), 0);
                    }
                    if (s.over[k] == null) continue;
                    s.over[k].sharedMaterial = layers[k].mat; if (s.over[k].enabled != want) s.over[k].enabled = want;
                }
        }

        void Rim()
        {
            rimMesh = rimMesh != null ? rimMesh : new Mesh { name = "Edge of the ground", hideFlags = HideFlags.HideAndDontSave };
            Looks.Fill(rimMesh, land.Rim(3f));
            if (rim == null) { var r = Looks.Attach(root, "Edge", rimMesh, bare); r.receiveShadows = true; rim = r.gameObject; }
        }

        // ---- Water ----

        void Water()
        {
            var d = env.terrain;
            if (water != null) water.SetActive(d.water);
            sea = d.water && land.Sunken(d.waterHeight - 0.05f);
            if (deep != null) deep.SetActive(sea);
            if (!d.water) return;
            // Land with water all round it is an island, and the sea goes on to the horizon.
            float wide = land.size * (sea ? 8f : 1f); var key = wide.ToString("0.0");
            if (waterKey != key)
            {
                waterKey = key; const int parts = 16; var m = new MeshData();
                for (int j = 0; j <= parts; j++) for (int i = 0; i <= parts; i++) { m.v.Add(new Vector3((float)i / parts - 0.5f, 0, (float)j / parts - 0.5f) * wide); m.n.Add(Vector3.up); m.uv.Add(new Vector2((float)i / parts, (float)j / parts)); }
                for (int j = 0; j < parts; j++) for (int i = 0; i < parts; i++) { int a = i + j * (parts + 1); m.t.Add(a); m.t.Add(a + parts + 1); m.t.Add(a + parts + 2); m.t.Add(a); m.t.Add(a + parts + 2); m.t.Add(a + 1); }
                waterMesh = waterMesh != null ? waterMesh : new Mesh { name = "Water", hideFlags = HideFlags.HideAndDontSave };
                Looks.Fill(waterMesh, m);
            }
            var look = d.waterColor; look.a = Mathf.Min(look.a, 0.99f);
            waterMat = Looks.Surface(waterMat, new SurfaceDef { color = look, pattern = "Water", smooth = 0.94f });
            if (water == null) { var r = Looks.Attach(root, "Water", waterMesh, waterMat); r.receiveShadows = true; water = r.gameObject; }
            water.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            water.transform.localPosition = new Vector3(0, d.waterHeight, 0);
            Drift();
            if (!sea) return;
            var dark = look * 0.45f; dark.a = 1f; deepMat = Looks.Plain(deepMat, dark, 0.1f, 0f);
            if (deep == null) deep = Looks.Attach(root, "Sea bed", waterMesh, deepMat).gameObject;
            deep.SetActive(true); deep.GetComponent<MeshRenderer>().sharedMaterial = deepMat;
            float bottom = 0f; for (int i = 0; i < land.h.Length; i++) bottom = Mathf.Min(bottom, land.h[i]);
            deep.transform.localPosition = new Vector3(0, Mathf.Min(bottom, d.waterHeight) - 0.5f, 0);
        }

        void Drift() { if (waterMat != null && land != null) Looks.Repeat(waterMat, Vector2.one * (land.size * (sea ? 8f : 1f) / 3f), new Vector2(drift, drift * 0.6f)); }

        public void Tick(float dt)
        {
            if (!env.terrain.water || dt <= 0f) return;
            drift = Mathf.Repeat(drift + dt * 0.035f, 5f); Drift();
        }
    }
}
