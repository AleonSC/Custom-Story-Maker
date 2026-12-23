using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>Shows one scene of a story. The editor and the player both use it.</summary>
    public sealed class World
    {
        public readonly bool editing;
        public readonly Transform root;
        public readonly Surroundings around;
        public Story story { get; private set; }
        public StoryScene scene { get; private set; }
        public bool showHelpers = true;
        public bool roofsOff { get; private set; }

        readonly Dictionary<string, ObjectView> views = new Dictionary<string, ObjectView>();
        readonly Dictionary<Collider, ObjectView> owners = new Dictionary<Collider, ObjectView>();
        readonly List<ObjectView> list = new List<ObjectView>();
        readonly Dictionary<string, SceneObject> index = new Dictionary<string, SceneObject>();
        string aroundSignature;

        /// <param name="sky">Off for previews that shouldn't touch the lighting of the scene.</param>
        public World(bool editing, bool sounds, bool sky = true)
        {
            this.editing = editing;
            root = new GameObject(editing ? "Scene (editing)" : "Scene (playing)").transform;
            if (sky) around = new Surroundings(root, sounds);
        }

        public void Dispose()
        {
            Clear();
            around?.Dispose();
            if (root != null) Object.Destroy(root.gameObject);
        }

        void Clear()
        {
            foreach (var v in list) v.Dispose();
            list.Clear(); views.Clear(); owners.Clear(); index.Clear();
        }

        public void Load(Story s, StoryScene sc)
        {
            if (scene == null || sc.id != scene.id) Clear();
            story = s; scene = sc;
            aroundSignature = StoryJson.ToJson(sc.env);
            around?.Set(sc.env, true);
            SyncAll();
        }

        // ---- Lookup ----

        public IReadOnlyList<ObjectView> All => list;
        public ObjectView Get(string id) => id != null && views.TryGetValue(id, out var v) ? v : null;
        public ObjectView From(Collider c) => c != null && owners.TryGetValue(c, out var v) ? v : null;
        public void Remember(Collider c, ObjectView v) => owners[c] = v;
        public void Forget(Collider c) => owners.Remove(c);

        /// <summary>Hidden itself, or inside something hidden.</summary>
        public bool Ghosted(SceneObject o)
        {
            for (int guard = 0; o != null && guard < 64; guard++)
            {
                if (o.hidden) return true;
                if (string.IsNullOrEmpty(o.parent) || !index.TryGetValue(o.parent, out o)) return false;
            }
            return false;
        }

        // ---- Keeping up with the data ----

        /// <summary>Compares everything with what is on screen and updates only what is different.</summary>
        public void SyncAll()
        {
            index.Clear();
            foreach (var o in scene.objects) index[o.id] = o;
            for (int i = list.Count - 1; i >= 0; i--)
                if (!index.ContainsKey(list[i].data.id))
                {
                    var v = list[i];
                    // Children were either deleted too or are about to be re-parented, so let go of them first.
                    foreach (var o in list) if (o != v && o.t.parent == v.t) o.SetParent(root);
                    views.Remove(v.data.id); list.RemoveAt(i); v.Dispose();
                }
            foreach (var o in scene.objects)
                if (!views.ContainsKey(o.id)) { var v = new ObjectView(this, o); views[o.id] = v; list.Add(v); }
            foreach (var v in list) v.SetParent(ParentOf(index[v.data.id]));
            var redone = new HashSet<string>();
            foreach (var o in Ordered())
            {
                var v = views[o.id];
                var sig = editing ? StoryJson.ToJson(o) + (Ghosted(o) ? "~" : "") : null;
                bool same = editing && v.signature == sig && ReferenceEquals(v.data, o) && o.kind != ObjKind.Character && !redone.Contains(o.parent ?? "");
                if (same) continue;
                redone.Add(o.id);
                v.signature = sig;
                v.Apply(o);
                if (!editing) v.go.SetActive(!o.hidden);
            }
            Roofs();
            Around();
        }

        Transform ParentOf(SceneObject o) => !string.IsNullOrEmpty(o.parent) && views.TryGetValue(o.parent, out var p) ? p.t : root;

        /// <summary>Parents before children, because textures are laid out using the final size.</summary>
        List<SceneObject> Ordered()
        {
            var done = new HashSet<string>(); var r = new List<SceneObject>(scene.objects.Count);
            void Add(SceneObject o, int depth)
            {
                if (depth > 64 || !done.Add(o.id)) return;
                if (!string.IsNullOrEmpty(o.parent) && index.TryGetValue(o.parent, out var p)) Add(p, depth + 1);
                r.Add(o);
            }
            foreach (var o in scene.objects) Add(o, 0);
            return r;
        }

        /// <summary>Updates a few objects after a property changed.</summary>
        public void Sync(IEnumerable<SceneObject> changed)
        {
            foreach (var o in changed)
            {
                var v = Get(o.id);
                if (v == null) continue;
                v.signature = null;
                v.Apply(o);
            }
            Roofs();
            Around();
        }

        void Around()
        {
            if (!editing || around == null) return;
            var sig = StoryJson.ToJson(scene.env);
            if (sig == aroundSignature) return;
            aroundSignature = sig;
            around.Set(scene.env, true);
        }

        public void ShowHelpers(bool on)
        {
            showHelpers = on;
            foreach (var v in list) if (v.data.kind == ObjKind.Trigger) v.ApplyLook();
        }

        /// <summary>Editing only: leaves out roofs and ceilings so rooms can be furnished from above.</summary>
        public void HideRoofs(bool off) { roofsOff = off; Roofs(); }

        void Roofs()
        {
            if (!editing) return;
            foreach (var v in list) { bool on = !(roofsOff && SetPieces.IsRoof(v.data)); if (v.go.activeSelf != on) v.go.SetActive(on); }
        }

        /// <summary>Adds copies made while playing.</summary>
        public void Add(List<SceneObject> objects)
        {
            scene.objects.AddRange(objects);
            foreach (var o in objects) { index[o.id] = o; var v = new ObjectView(this, o); views[o.id] = v; list.Add(v); }
            foreach (var o in objects) views[o.id].SetParent(ParentOf(o));
            foreach (var o in objects) { views[o.id].Apply(o); views[o.id].go.SetActive(!o.hidden); }
        }

        public void Tick(float dt, Vector3 viewer)
        {
            for (int i = 0; i < list.Count; i++) if (list[i].go.activeInHierarchy) list[i].Tick(dt);
            around?.Tick(dt, viewer);
        }

        /// <summary>The object and everything attached to it.</summary>
        public List<ObjectView> Tree(ObjectView v)
        {
            var r = new List<ObjectView> { v };
            for (int i = 0; i < r.Count; i++) foreach (var o in list) if (o.data.parent == r[i].data.id && !r.Contains(o)) r.Add(o);
            return r;
        }

        public void Fade(List<ObjectView> tree, float alpha) { foreach (var v in tree) { v.alpha = alpha; v.PaintNow(); } }
    }
}
