using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>What an edit touched, so views only rebuild what they need to.</summary>
    public enum Change
    {
        Value,       // a property of something
        Structure,   // objects, scenes or lists added, removed, renamed or re-parented
        Selection,
        Reload       // the whole story or scene was swapped (undo, load, scene switch)
    }

    /// <summary>
    /// The editor's brain: which story is open, what is selected, undo history and every editing command.
    /// Knows nothing about the screen, so it can be tested on its own.
    /// </summary>
    public sealed class EditorModel
    {
        const int MaxUndo = 80;
        const long MaxUndoChars = 60_000_000;

        struct Snapshot { public string json, scene; public string[] selection; }

        public Story story { get; private set; }
        public StoryScene scene { get; private set; }
        public readonly List<string> selection = new List<string>();
        public bool unsaved;
        public event Action<Change> Changed;
        /// <summary>Survives switching stories, so things can be copied between them.</summary>
        static string clipboard;

        readonly List<Snapshot> undo = new List<Snapshot>(), redo = new List<Snapshot>();
        Snapshot current;
        string pending;
        float idle;

        public EditorModel(Story s) { Open(s); }

        public void Open(Story s)
        {
            story = s; scene = s.StartScene;
            selection.Clear(); undo.Clear(); redo.Clear(); pending = null; unsaved = false;
            current = Take();
            Changed?.Invoke(Change.Reload);
        }

        // ---- Undo ----

        public bool CanUndo => undo.Count > 0 || pending != null;
        public bool CanRedo => redo.Count > 0 && pending == null;

        /// <summary>Call after changing data. Repeated calls with the same key (dragging a slider) become one undo step.</summary>
        public void Touch(string key, Change kind = Change.Value)
        {
            if (pending != null && pending != key) Flush();
            pending = key; idle = 0; unsaved = true;
            Changed?.Invoke(kind);
        }

        /// <summary>One complete edit = one undo step.</summary>
        public void Edit(string key, Action change, Change kind = Change.Value)
        {
            Flush();
            change();
            Touch(key, kind);
            Flush();
        }

        public void Tick(float dt) { if (pending != null && (idle += dt) > 0.7f) Flush(); }

        public void Flush()
        {
            if (pending == null) return;
            pending = null;
            var now = Take();
            if (now.json == current.json) return;
            undo.Add(current); redo.Clear(); current = now;
            long size = 0;
            for (int i = undo.Count - 1; i >= 0; i--)
            {
                size += undo[i].json.Length;
                if (undo.Count - i <= MaxUndo && size <= MaxUndoChars) continue;
                undo.RemoveRange(0, i + 1);
                break;
            }
        }

        Snapshot Take() => new Snapshot { json = StoryJson.ToJson(story), scene = scene?.id, selection = selection.ToArray() };

        public bool Undo() { Flush(); return Step(undo, redo); }
        public bool Redo() { Flush(); return Step(redo, undo); }

        bool Step(List<Snapshot> from, List<Snapshot> to)
        {
            if (from.Count == 0) return false;
            var s = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            to.Add(current);
            current = s;
            story = StoryJson.LoadStory(s.json);
            scene = story.Scene(s.scene) ?? story.StartScene;
            selection.Clear();
            foreach (var id in s.selection) if (scene.Find(id) != null) selection.Add(id);
            unsaved = true;
            Changed?.Invoke(Change.Reload);
            return true;
        }

        // ---- Selection ----

        public SceneObject Primary => selection.Count > 0 ? scene.Find(selection[selection.Count - 1]) : null;
        public bool IsSelected(string id) => selection.Contains(id);

        public void Select(string id, bool add = false)
        {
            if (!add) selection.Clear();
            if (id != null && !selection.Remove(id)) selection.Add(id);
            Changed?.Invoke(Change.Selection);
        }

        public void SelectMany(IEnumerable<string> ids, bool add = false)
        {
            if (!add) selection.Clear();
            foreach (var id in ids) if (!selection.Contains(id)) selection.Add(id);
            Changed?.Invoke(Change.Selection);
        }

        public void SelectAll() => SelectMany(scene.objects.FindAll(o => string.IsNullOrEmpty(o.parent) && !o.locked).ConvertAll(o => o.id));

        /// <summary>Selected objects whose parents aren't selected too.</summary>
        public List<SceneObject> SelectedRoots()
        {
            var r = new List<SceneObject>();
            foreach (var id in selection)
            {
                var o = scene.Find(id);
                if (o != null && !HasAncestor(o, a => selection.Contains(a.id))) r.Add(o);
            }
            return r;
        }

        bool HasAncestor(SceneObject o, Predicate<SceneObject> test)
        {
            for (int guard = 0; guard < 64; guard++)
            {
                o = scene.Find(o.parent);
                if (o == null) return false;
                if (test(o)) return true;
            }
            return false;
        }

        public bool IsInside(SceneObject o, string ancestorId) => o.id == ancestorId || HasAncestor(o, a => a.id == ancestorId);

        /// <summary>The outermost group around an object, which is what a click in the viewport selects.</summary>
        public SceneObject TopGroup(SceneObject o)
        {
            for (int guard = 0; guard < 64; guard++)
            {
                var p = scene.Find(o.parent);
                if (p == null || p.kind != ObjKind.Group) return o;
                o = p;
            }
            return o;
        }

        public List<SceneObject> WithChildren(IEnumerable<SceneObject> roots)
        {
            var keep = new HashSet<string>();
            foreach (var r in roots) keep.Add(r.id);
            return scene.objects.FindAll(o => keep.Contains(o.id) || HasAncestor(o, a => keep.Contains(a.id)));
        }

        public List<SceneObject> Children(string parentId) => scene.objects.FindAll(o => (o.parent ?? "") == (parentId ?? ""));

        // ---- Objects ----

        /// <summary>Adds objects (the first one is the root), names them sensibly and selects the root.</summary>
        public SceneObject Add(List<SceneObject> objects)
        {
            var root = objects[0];
            Edit("add", () =>
            {
                root.name = FreeName(root.name);
                Weapons.Resolve(story, objects);
                scene.objects.AddRange(objects);
                selection.Clear(); selection.Add(root.id);
            }, Change.Structure);
            return root;
        }

        public string FreeName(string name)
        {
            if (!scene.objects.Exists(o => o.name == name)) return name;
            var stem = name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9').TrimEnd();
            if (stem.Length == 0) stem = name;
            var used = new HashSet<string>();
            foreach (var o in scene.objects) used.Add(o.name);
            for (int i = 2; ; i++) if (!used.Contains(stem + " " + i)) return stem + " " + i;
        }

        public bool DeleteSelection()
        {
            var gone = new HashSet<string>(WithChildren(SelectedRoots()).ConvertAll(o => o.id));
            if (gone.Count == 0) return false;
            Edit("delete", () => { scene.objects.RemoveAll(o => gone.Contains(o.id)); selection.Clear(); }, Change.Structure);
            return true;
        }

        public bool DuplicateSelection()
        {
            var roots = SelectedRoots();
            if (roots.Count == 0) return false;
            Edit("duplicate", () =>
            {
                var copies = StoryJson.CopyObjects(WithChildren(roots), out var map);
                selection.Clear();
                foreach (var r in roots)
                {
                    var c = copies.Find(x => x.id == map[r.id]);
                    c.parent = r.parent; c.name = FreeName(r.name);
                    scene.objects.Add(c);
                    selection.Add(c.id);
                }
                foreach (var c in copies) if (!scene.objects.Contains(c)) scene.objects.Add(c);
            }, Change.Structure);
            return true;
        }

        public bool Copy()
        {
            var roots = SelectedRoots();
            if (roots.Count == 0) return false;
            var list = StoryJson.Clone(WithChildren(roots));
            foreach (var o in list)
            {
                var original = scene.Find(o.id);
                if (roots.Contains(original)) { Xf.World(scene.objects, original).ApplyTo(o); o.parent = ""; }
            }
            clipboard = StoryJson.ToJson(list);
            return true;
        }

        public bool CanPaste => clipboard != null;

        /// <param name="at">Ground position to paste at, or null to paste in the original place.</param>
        public bool Paste(Vector3? at = null)
        {
            if (clipboard == null) return false;
            Edit("paste", () =>
            {
                var l = StoryJson.CopyObjects(StoryJson.FromJson<List<SceneObject>>(clipboard), out _);
                var roots = l.FindAll(o => o.parent == "");
                if (at.HasValue)
                {
                    var c = Vector3.zero;
                    foreach (var r in roots) c += r.pos / roots.Count;
                    foreach (var r in roots) r.pos += new Vector3(at.Value.x - c.x, at.Value.y, at.Value.z - c.z);
                }
                selection.Clear();
                foreach (var r in roots) { r.name = FreeName(r.name); selection.Add(r.id); }
                scene.objects.AddRange(l);
            }, Change.Structure);
            return true;
        }

        public bool GroupSelection()
        {
            var roots = SelectedRoots();
            if (roots.Count == 0) return false;
            Edit("group", () =>
            {
                Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                foreach (var r in roots) { var p = Xf.World(scene.objects, r).pos; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                bool shared = roots.TrueForAll(r => r.parent == roots[0].parent);
                var g = new SceneObject { kind = ObjKind.Group, name = FreeName("Group"), parent = shared ? roots[0].parent : "" };
                var world = Xf.Identity;
                world.pos = new Vector3((lo.x + hi.x) / 2, lo.y, (lo.z + hi.z) / 2);
                var parent = scene.Find(g.parent);
                (parent != null ? Xf.World(scene.objects, parent).ToLocal(world) : world).ApplyTo(g);
                scene.objects.Add(g);
                foreach (var r in roots) MoveTo(r, g);
                selection.Clear(); selection.Add(g.id);
            }, Change.Structure);
            return true;
        }

        public bool UngroupSelection()
        {
            var groups = SelectedRoots().FindAll(o => o.kind == ObjKind.Group);
            if (groups.Count == 0) return false;
            Edit("ungroup", () =>
            {
                selection.Clear();
                foreach (var g in groups)
                {
                    var up = scene.Find(g.parent);
                    foreach (var c in Children(g.id)) { MoveTo(c, up); selection.Add(c.id); }
                    scene.objects.Remove(g);
                }
            }, Change.Structure);
            return true;
        }

        /// <summary>Attaches an object to another (or to nothing) without it moving on screen.</summary>
        public bool SetParent(SceneObject o, string parentId)
        {
            var p = scene.Find(parentId);
            if (p != null && IsInside(p, o.id)) return false;
            Edit("parent", () => MoveTo(o, p), Change.Structure);
            return true;
        }

        void MoveTo(SceneObject o, SceneObject parent)
        {
            var world = Xf.World(scene.objects, o);
            (parent != null ? Xf.World(scene.objects, parent).ToLocal(world) : world).ApplyTo(o);
            o.parent = parent?.id ?? "";
        }

        /// <summary>Saves the selection as a reusable set piece.</summary>
        public PieceDef SavePiece(string name)
        {
            var roots = SelectedRoots();
            if (roots.Count == 0) return null;
            var piece = new PieceDef { name = name };
            Edit("save piece", () =>
            {
                var l = StoryJson.CopyObjects(WithChildren(roots), out var map);
                var tops = new List<SceneObject>();
                foreach (var r in roots) { var c = l.Find(x => x.id == map[r.id]); Xf.World(scene.objects, r).ApplyTo(c); c.parent = ""; tops.Add(c); }
                if (tops.Count == 1 && tops[0].kind == ObjKind.Group) { l.Remove(tops[0]); l.Insert(0, tops[0]); tops[0].pos = Vector3.zero; tops[0].name = name; }
                else
                {
                    Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                    foreach (var t in tops) { lo = Vector3.Min(lo, t.pos); hi = Vector3.Max(hi, t.pos); }
                    var g = new SceneObject { kind = ObjKind.Group, name = name };
                    foreach (var t in tops) { t.pos -= new Vector3((lo.x + hi.x) / 2, 0, (lo.z + hi.z) / 2); t.parent = g.id; }
                    l.Insert(0, g);
                }
                piece.objects = l;
                story.pieces.Add(piece);
            }, Change.Structure);
            return piece;
        }

        // ---- Scenes ----

        public void OpenScene(string id)
        {
            var s = story.Scene(id);
            if (s == null || s == scene) return;
            Flush();
            scene = s;
            selection.Clear();
            current.scene = s.id; current.selection = new string[0];
            Changed?.Invoke(Change.Reload);
        }

        public StoryScene AddScene(string name, string place = null)
        {
            var s = StoryFactory.NewScene(name, place);
            Edit("add scene", () => { Weapons.Resolve(story, s.objects); story.scenes.Add(s); scene = s; selection.Clear(); }, Change.Reload);
            return s;
        }

        public StoryScene DuplicateScene()
        {
            var s = StoryJson.Clone(scene);
            Edit("duplicate scene", () =>
            {
                s.id = Ids.New(); s.name += " copy";
                s.objects = StoryJson.CopyObjects(scene.objects, out _);
                story.scenes.Add(s); scene = s; selection.Clear();
            }, Change.Reload);
            return s;
        }

        public bool DeleteScene()
        {
            if (story.scenes.Count < 2) return false;
            Edit("delete scene", () =>
            {
                story.scenes.Remove(scene);
                if (story.startScene == scene.id) story.startScene = story.scenes[0].id;
                scene = story.StartScene; selection.Clear();
            }, Change.Reload);
            return true;
        }
    }
}
