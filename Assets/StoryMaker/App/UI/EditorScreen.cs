using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    public enum Tool { Select, Move, Rotate, Scale }

    public enum LandTool { Raise, Lower, Smooth, Flatten, Roughen, Ramp, Paint }

    /// <summary>How the mouse shapes the ground.</summary>
    public sealed class LandBrush
    {
        public bool on;                                       // shaping the ground instead of moving objects
        public LandTool tool;
        public float reach = 6f, strength = 0.5f;
        public int paint;                                     // -1 is the bare ground
        public bool carry = true, level = true;               // things go up and down with the ground; houses get a flat spot
    }

    /// <summary>Viewport settings shared by the toolbar, the shortcuts and the gizmo.</summary>
    public sealed class EditorTools
    {
        public Tool tool = Tool.Move;
        public bool snap = true, local, showHelpers = true, seeInside;
        public float grid = 0.25f, angle = 15f;
        public readonly LandBrush land = new LandBrush();
        public event Action Changed;
        public void Notify() => Changed?.Invoke();
        public void Set(Tool t) { tool = t; Notify(); }
    }

    /// <summary>What the editor screen needs from the 3D side.</summary>
    public interface IEditorHost
    {
        EditorTools Tools { get; }
        void Play(bool fromHere);
        void Save(bool quiet);
        void ExitToMenu();
        void OpenCharacter(string id);
        void TestTrigger(string id);
        void Frame();
        /// <summary>Starts or stops shaping the ground with the mouse.</summary>
        void ShapeLand(bool on);
        void MakeLand(string kind);
        /// <summary>Flattens the ground under what is selected.</summary>
        void LevelLand();
        void BeginPlace(PaletteEntry entry);
        void BeginPick(string what, Func<SceneObject, bool> accept, Action<SceneObject> done);
        void PreviewSound(string sound);
        void LookThrough(string cameraId);
        void AimFromView(string cameraId);
        /// <summary>Shows a recorded movement of a camera or a prop in the view.</summary>
        void WatchMove(string id, string path = null);
        /// <summary>Lets the author fly this camera, or drive or fly this prop, and records it.</summary>
        /// <param name="path">Props only: the recording to replace, or null for one more.</param>
        void RecordMove(string id, bool fly = true, string path = null);
        /// <summary>The same, while a trigger plays: recording starts when it reaches the step. Makes a camera if a camera step has none.</summary>
        void RecordMove(string triggerId, StoryAction step, bool fly = true);
        List<string> CustomSounds();
        void OpenSoundFolder();
    }

    /// <summary>Toolbar, add panel, object list and inspector around the 3D view.</summary>
    public sealed class EditorScreen
    {
        public readonly VisualElement root;
        readonly EditorModel model;
        readonly IEditorHost host;
        readonly Inspector inspector;
        readonly VisualElement toolbar, left, leftBody, hintBar;
        readonly Label hint;
        string leftTab = "Add", paletteTab = "Shapes", find = "", findObject = "";
        readonly HashSet<string> folded = new HashSet<string>();
        VisualElement issueBadge, saveDot;
        ScrollView tree;
        float recheck;

        public EditorScreen(EditorModel model, IEditorHost host)
        {
            this.model = model; this.host = host;
            inspector = new Inspector(model, host);
            toolbar = Ui.Box("toolbar");
            leftBody = Ui.Box("left-body");
            left = Ui.Box("panel left");
            left.Add(Ui.Tabs(new[] { "Add", "Objects" }, leftTab, t => { leftTab = t; FillLeft(); }, "big"));
            left.Add(leftBody);
            hint = Ui.Text("", "hint-text");
            hintBar = Ui.Box("hint", hint);
            hintBar.pickingMode = PickingMode.Ignore;
            var view = Ui.Box("viewport", hintBar);
            view.pickingMode = PickingMode.Ignore;
            var middle = Ui.Box("middle", left, view, inspector.root);
            middle.pickingMode = PickingMode.Ignore;
            root = Ui.Box("screen editor", toolbar, middle);
            root.pickingMode = PickingMode.Ignore;

            model.Changed += OnChanged;
            host.Tools.Changed += OnTools;
            foreach (var g in model.scene.objects) if (g.kind == ObjKind.Group) folded.Add(g.id);
            FillToolbar(); FillLeft(); inspector.Refresh();
            SetHint(null);
        }

        public void Dispose() { model.Changed -= OnChanged; host.Tools.Changed -= OnTools; }

        bool landShown;
        void OnTools()
        {
            FillToolbar();
            if (landShown || host.Tools.land.on) inspector.Refresh();
            landShown = host.Tools.land.on;
        }

        void OnChanged(Change c)
        {
            if (c == Change.Structure || c == Change.Reload) FillToolbar();
            if (c != Change.Value) { if (leftTab == "Objects") FillTree(); else if (c != Change.Selection) FillLeft(); }
            else if (leftTab == "Objects" && tree != null && model.Primary != null)
                foreach (var r in tree.contentContainer.Children()) if (r.userData as string == model.Primary.id) r.Q<Label>().text = model.Primary.name;
            if (c != Change.Value) inspector.Refresh();
            recheck = 0.6f;
        }

        /// <summary>Called every frame with real time.</summary>
        public void Tick(float dt)
        {
            if (recheck > 0 && (recheck -= dt) <= 0) UpdateBadge();
            saveDot?.EnableInClassList("show", model.unsaved);
            inspector.Tick();
        }

        /// <summary>Shows object positions while they are dragged in the view.</summary>
        public void RefreshTransform() => inspector.RefreshTransform();

        public void SetHint(string text)
        {
            hint.text = text ?? "Right-drag to look · WASD + right mouse to fly · Middle-drag to pan · Scroll to zoom · F to focus · Del to delete";
            hintBar.EnableInClassList("strong", text != null);
        }

        // ---- Toolbar ----

        void FillToolbar()
        {
            toolbar.Clear();
            var story = model.story; var tools = host.Tools;
            VisualElement menu = null;
            menu = Ui.Btn("Story", "map", () => Popups.Commands(menu,
                ("save", "Save", () => host.Save(false)), ("gear", "Story settings", () => StoryDialogs.Settings(model, host)), ("branch", "Variables", () => StoryDialogs.Variables(model)), ("bag", "Items", () => StoryDialogs.Items(model, host)), ("sword", "Weapons", () => WeaponDialog.Open(model, host)),
                (null, null, null), ("question", "Controls and shortcuts", StoryDialogs.Help), ("exit", "Save and close", host.ExitToMenu)));
            saveDot = Ui.Box("save-dot"); menu.Add(saveDot);
            toolbar.Add(menu);

            var scenes = new List<Opt>();
            foreach (var s in story.scenes) scenes.Add(new Opt(s.id, s.name + (s.id == story.startScene ? "  (start)" : ""), null, "film"));
            var pick = Ui.Dropdown(model.scene.id, scenes, model.OpenScene); pick.AddToClassList("scene-pick");
            VisualElement more = null;
            more = Ui.IconBtn("dots", () => Popups.Commands(more,
                ("plus", "New scene", () => StoryDialogs.NewScene(model, (n, place) => { if (place != null) { tools.seeInside = true; tools.Notify(); } model.AddScene(n, place); })),
                ("edit", "Rename", () => Popups.Ask("Rename scene", "Name", model.scene.name, "Rename", n => model.Edit("rename scene", () => model.scene.name = n, Change.Structure))),
                ("copy", "Duplicate", () => model.DuplicateScene()),
                ("flag", "Start the story here", () => { model.Edit("start scene", () => model.story.startScene = model.scene.id, Change.Structure); Popups.Toast("The story now starts in " + model.scene.name, "flag"); }),
                ("trash", "Delete", DeleteScene)), "Scene options");
            toolbar.Add(pick); toolbar.Add(more);
            toolbar.Add(Ui.Gap());

            var set = Ui.Box("seg");
            void ToolBtn(Tool t, string icon, string tip) => set.Add(Ui.IconBtn(icon, () => tools.Set(t), tip, tools.tool == t && !tools.land.on ? "on" : null));
            ToolBtn(Tool.Select, "cursor", "Select (Q)"); ToolBtn(Tool.Move, "move", "Move (W)"); ToolBtn(Tool.Rotate, "rotate", "Rotate (E)"); ToolBtn(Tool.Scale, "scale", "Resize (R)");
            toolbar.Add(set);
            toolbar.Add(Ui.Box("seg", Ui.Btn("Land", "hills", () => host.ShapeLand(!tools.land.on), tools.land.on ? "on" : null, "Shape and paint the ground (L)")));
            VisualElement snap = null;
            snap = Ui.Btn(tools.snap ? Val.Str(tools.grid) + " m" : "Off", "magnet", () => { tools.snap = !tools.snap; tools.Notify(); }, tools.snap ? "on" : null, "Snapping (G). Hold Ctrl to flip it while dragging");
            VisualElement snapMore = null;
            snapMore = Ui.IconBtn("down", () => Popups.Commands(snapMore, SnapItem(0.05f), SnapItem(0.1f), SnapItem(0.25f), SnapItem(0.5f), SnapItem(1f)), "Snap size", "thin");
            toolbar.Add(Ui.Box("seg", snap, snapMore));
            toolbar.Add(Ui.Box("seg", Ui.IconBtn("globe", () => { tools.local = !tools.local; tools.Notify(); }, tools.local ? "Moving along the object's own directions (X)" : "Moving along world directions (X)", tools.local ? null : "on"),
                Ui.IconBtn("eye", () => { tools.showHelpers = !tools.showHelpers; tools.Notify(); }, "Show triggers, markers and other helpers (H)", tools.showHelpers ? "on" : null),
                Ui.IconBtn("roof", () => { tools.seeInside = !tools.seeInside; tools.Notify(); }, "See inside: hide roofs while you build (T)", tools.seeInside ? "on" : null)));
            toolbar.Add(Ui.Box("seg", Ui.IconBtn("undo", () => model.Undo(), "Undo (Ctrl+Z)"), Ui.IconBtn("redo", () => model.Redo(), "Redo (Ctrl+Y)")));

            toolbar.Add(Ui.Gap());
            issueBadge = Ui.Btn("", "check", () => StoryDialogs.Check(model, host), "ghost", "Check the story for problems");
            toolbar.Add(issueBadge);
            toolbar.Add(Ui.Btn("Characters", "people", () => StoryDialogs.Cast(model, host), null, "Create and dress your cast"));
            toolbar.Add(Ui.Box("seg", Ui.Btn("Play", "play", () => host.Play(false), "primary", "Play from the start (F5)"), Ui.IconBtn("playhere", () => host.Play(true), "Play from the camera, in this scene (F6)", "primary")));
            UpdateBadge();
        }

        (string, string, Action) SnapItem(float v) => (Mathf.Approximately(host.Tools.grid, v) ? "check" : "magnet", Val.Str(v) + " m", () => { host.Tools.grid = v; host.Tools.snap = true; host.Tools.Notify(); });

        void DeleteScene()
        {
            if (model.story.scenes.Count < 2) { Popups.Toast("A story needs at least one scene.", "warn"); return; }
            Popups.Confirm("Delete scene", "Delete \"" + model.scene.name + "\" and everything in it?", "Delete", () => model.DeleteScene());
        }

        void UpdateBadge()
        {
            int errors = 0, warnings = 0;
            foreach (var i in StoryValidator.Check(model.story)) { if (i.level == IssueLevel.Error) errors++; else if (i.level == IssueLevel.Warning) warnings++; }
            issueBadge.Clear();
            int n = errors > 0 ? errors : warnings;
            issueBadge.Add(new Icon(n > 0 ? "warn" : "check", 16));
            issueBadge.Add(Ui.Text(n > 0 ? n.ToString() : "OK", "btn-text after-icon"));
            issueBadge.RemoveFromClassList("btn-icon");
            issueBadge.EnableInClassList("bad", errors > 0); issueBadge.EnableInClassList("careful", errors == 0 && warnings > 0);
        }

        // ---- Left panel ----

        void FillLeft()
        {
            leftBody.Clear();
            if (leftTab == "Objects")
            {
                var search = Ui.Input(findObject, v => { findObject = v; FillTree(); }, false, "Search this scene");
                tree = Ui.Scroll("tree");
                leftBody.Add(Ui.Box("search", search)); leftBody.Add(tree);
                FillTree();
                return;
            }
            var grid = Ui.Scroll("palette");
            var tabs = Ui.Tabs(Palette.Tabs, paletteTab, t => { paletteTab = t; FillPalette(grid); }, "small");
            leftBody.Add(tabs);
            leftBody.Add(Ui.Box("search", Ui.Input(find, v => { find = v; FillPalette(grid); }, false, "Search")));
            leftBody.Add(grid);
            FillPalette(grid);
        }

        void FillPalette(ScrollView grid)
        {
            grid.Clear();
            string group = null; VisualElement tiles = null;
            bool Match(PaletteEntry e) => find.Length == 0 || e.name.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0 || e.group.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0 || e.hint.IndexOf(find, StringComparison.OrdinalIgnoreCase) >= 0;
            // Searching looks through every tab.
            foreach (var tab in find.Length > 0 ? Palette.Tabs : new[] { paletteTab })
                foreach (var e in Palette.Entries(tab, model.story))
                {
                    if (!Match(e)) continue;
                    if (e.group != group || tiles == null) { group = e.group; grid.Add(Ui.Text(group, "group-title")); tiles = Ui.Box("tiles"); grid.Add(tiles); }
                    tiles.Add(Tile(e));
                }
            if (tiles == null) grid.Add(Ui.Text("Nothing found.", "dim pad"));
            if (paletteTab == "People" && find.Length == 0) grid.Add(Ui.Btn("New character", "plus", () => host.OpenCharacter(null), "wide"));
            if (paletteTab == "Set pieces" && find.Length == 0) grid.Add(Ui.Text("Build something, select it, then choose \"Save as set piece\" to add it here.", "dim wrap pad"));
        }

        VisualElement Tile(PaletteEntry e)
        {
            var pic = Ui.Box("tile-pic");
            pic.pickingMode = PickingMode.Ignore;
            VisualElement tile;
            if (e.icon != null)
            {
                pic.Add(new Icon(e.icon, 20));
                tile = Ui.Box("tile line " + IconTone(e), pic, Ui.Col(Ui.Text(e.name, "tile-name"), e.hint.Length > 0 ? Ui.Text(e.hint, "tile-hint") : null));
            }
            else
            {
                tile = Ui.Box(e.group == SetPieces.PlaceCategory ? "tile big" : "tile", pic, Ui.Text(e.name, "tile-name"));
                Picture(pic, e.pictureKey, model.story);
            }
            Ui.OnClick(tile, () => host.BeginPlace(e));
            if (e.pictureKey != null && e.pictureKey.StartsWith("own:"))
            {
                var id = e.pictureKey.Substring(4);
                tile.RegisterCallback<PointerDownEvent>(ev =>
                {
                    if (ev.button != 1) return;
                    Popups.Commands(tile, ("trash", "Remove from this list", () => model.Edit("remove piece", () => model.story.pieces.RemoveAll(p => p.id == id), Change.Structure)));
                });
            }
            return tile;
        }

        static string IconTone(PaletteEntry e) => e.group == "Areas" ? "blue" : e.group == "Ready-made" ? "amber" : e.group == "Automatic" ? "violet" : e.group == "Lights" ? "amber" : e.group == "Effects" ? "pink" : e.group == "Fights" ? "red" : "green";

        public static void Picture(VisualElement e, string key, Story story)
        {
            int cut = key.IndexOf(':'); string kind = key.Substring(0, cut), name = key.Substring(cut + 1);
            switch (kind)
            {
                case "shape": Pictures.Fill(e, key, 96, () => Thumbnailer.Shape(name, Hex.Parse("#CFC8BA"), 96)); break;
                case "piece": Pictures.Fill(e, key, 96, () => Thumbnailer.Objects(SetPieces.Build(name), 96)); break;
                case "place": Pictures.Fill(e, key, 176, () => Thumbnailer.Place(SetPieces.Build(name), 176)); break;
                case "own":
                {
                    var p = story.pieces.Find(x => x.id == name);
                    if (p == null) break;
                    var copy = StoryJson.Clone(p.objects); copy[0].pos = Vector3.zero;
                    Pictures.Fill(e, key, 96, () => Thumbnailer.Objects(copy, 96));
                    break;
                }
                case "person":
                {
                    var c = story.Character(name) ?? ReadyPeople.Find(name);
                    if (c == null) break;
                    var json = StoryJson.ToJson(c);
                    Pictures.Fill(e, "person:" + json.GetHashCode() + ":" + json.Length, 128, () => Thumbnailer.Portrait(StoryJson.FromJson<CharacterDef>(json), 128));
                    break;
                }
            }
        }

        // ---- Object list ----

        public static string IconOf(SceneObject o)
        {
            switch (o.kind)
            {
                case ObjKind.Group: return "group";
                case ObjKind.Character: return "person";
                case ObjKind.Trigger: return "bolt";
                case ObjKind.Light: return "bulb";
                case ObjKind.Marker: return o.marker != null && o.marker.playerStart ? "flag" : "pin";
                case ObjKind.Camera: return "camera";
                case ObjKind.Sound: return "sound";
                case ObjKind.Text: return "text";
                case ObjKind.Effect: return "spark";
                default: return "cube";
            }
        }

        void FillTree()
        {
            if (tree == null) return;
            var keep = tree.scrollOffset;
            tree.Clear();
            var kids = new Dictionary<string, List<SceneObject>>();
            foreach (var o in model.scene.objects) { var k = o.parent ?? ""; if (!kids.TryGetValue(k, out var l)) kids[k] = l = new List<SceneObject>(); l.Add(o); }
            // Open the groups around the selected object so it can be seen.
            for (var p = model.scene.Find(model.Primary?.parent); p != null; p = model.scene.Find(p.parent)) folded.Remove(p.id);
            int count = 0;
            void Add(SceneObject o, int depth)
            {
                if (++count > 1500) return;
                bool has = kids.TryGetValue(o.id, out var c), shut = folded.Contains(o.id);
                tree.Add(TreeRow(o, depth, has, shut));
                if (has && !shut) foreach (var k in c) Add(k, depth + 1);
            }
            if (findObject.Length > 0) { foreach (var o in model.scene.objects) if (o.name.IndexOf(findObject, StringComparison.OrdinalIgnoreCase) >= 0) { if (++count > 300) break; tree.Add(TreeRow(o, 0, false, false)); } }
            else if (kids.TryGetValue("", out var top)) foreach (var o in top) Add(o, 0);
            if (count == 0) tree.Add(Ui.Text(findObject.Length > 0 ? "Nothing found." : "This scene is empty.", "dim pad"));
            Ui.KeepScroll(tree, keep);
        }

        VisualElement TreeRow(SceneObject o, int depth, bool has, bool shut)
        {
            var arrow = Ui.Box("tree-arrow" + (shut ? " shut" : ""));
            if (has) { arrow.Add(new Icon("down", 11)); Ui.OnClick(arrow, () => { if (!folded.Remove(o.id)) folded.Add(o.id); FillTree(); }); }
            var eye = Ui.IconBtn(o.hidden ? "eyeoff" : "eye", () => model.Edit("hide", () => o.hidden = !o.hidden, Change.Structure), "Hidden objects wait until a trigger shows them", o.hidden ? "tiny lit" : "tiny");
            var locks = Ui.IconBtn(o.locked ? "lock" : "unlock", () => model.Edit("lock", () => o.locked = !o.locked, Change.Structure), "Locked objects can't be clicked in the scene", o.locked ? "tiny lit" : "tiny");
            var row = Ui.Box("tree-row" + (model.IsSelected(o.id) ? " on" : "") + (o.hidden ? " faded" : ""), arrow, new Icon(IconOf(o), 14), Ui.Text(o.name, "tree-name"), eye, locks);
            row.style.paddingLeft = 4 + depth * 14;
            Drag(row, o);
            return row;
        }

        // Click selects; dragging onto another row attaches the object to it.
        void Drag(VisualElement row, SceneObject o)
        {
            row.userData = o.id;
            Vector2 from = default; bool moved = false; VisualElement over = null;
            void Mark(VisualElement r) { if (over == r) return; over?.RemoveFromClassList("target"); over = r; over?.AddToClassList("target"); }
            Ui.Drag(row, p => { from = p; moved = false; }, p =>
            {
                if (!moved && (p - from).magnitude < 8) return;
                moved = true;
                VisualElement hit = null;
                foreach (var r in tree.contentContainer.Children()) if (r != row && r.userData is string && r.worldBound.Contains(p)) hit = r;
                Mark(hit);
            }, () =>
            {
                var target = over; Mark(null);
                if (!moved) { model.Select(o.id, Shift); return; }
                var parent = target?.userData as string ?? "";
                if (parent == (o.parent ?? "")) return;
                if (!model.SetParent(o, parent)) Popups.Toast("That would put an object inside itself.", "warn");
                else Popups.Toast(parent == "" ? o.name + " is on its own now" : o.name + " now moves with " + model.scene.Find(parent).name, "group");
            });
        }

        /// <summary>Set by the app each frame, because pointer events don't always carry modifier keys.</summary>
        public static bool Shift;
    }
}
