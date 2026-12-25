using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>Story-wide windows: settings, variables, items, cast, problem checker and help.</summary>
    public static class StoryDialogs
    {
        public static void Settings(EditorModel m, IEditorHost host)
        {
            var s = m.story; var p = s.player;
            void Touch(string k) => m.Touch("story." + k);
            var box = Ui.Scroll("dialog-scroll");
            box.Add(Ui.TextRow("Title", s.title, v => { s.title = v; Touch("title"); }));
            box.Add(Ui.TextRow("Author", s.author, v => { s.author = v; Touch("author"); }));
            box.Add(Ui.TextRow("Description", s.description, v => { s.description = v; Touch("desc"); }, true));
            var scenes = new List<Opt>(); foreach (var x in s.scenes) scenes.Add(new Opt(x.id, x.name, null, "film"));
            box.Add(Ui.DropRow("Starts in", s.startScene, scenes, v => { s.startScene = v; m.Edit("start", () => { }, Change.Structure); }));
            box.Add(Ui.Text("Player", "sub-title"));
            var cast = new List<Opt>(); foreach (var x in s.characters) cast.Add(new Opt(x.id, x.name, null, "person"));
            box.Add(Ui.DropRow("Plays as", p.design, cast, v => { p.design = v; Touch("design"); }));
            box.Add(Ui.ToggleRow("First person", p.firstPerson, v => { p.firstPerson = v; Touch("fp"); }));
            box.Add(Ui.SliderRow("Walking speed", p.walkSpeed, 0.5f, 8, v => { p.walkSpeed = v; Touch("walk"); }, 2.6f));
            box.Add(Ui.ToggleRow("Can run", p.canRun, v => { p.canRun = v; Touch("canrun"); }));
            box.Add(Ui.SliderRow("Running speed", p.runSpeed, 1, 15, v => { p.runSpeed = v; Touch("run"); }, 5.2f));
            box.Add(Ui.ToggleRow("Can jump", p.canJump, v => { p.canJump = v; Touch("canjump"); }));
            box.Add(Ui.ToggleRow("Has a flashlight", p.flashlight, v => { p.flashlight = v; Touch("flashlight"); }, "Switched on and off with F. With it off, enemies notice the player from half as far."));
            box.Add(Ui.SliderRow("Jump height", p.jumpHeight, 0.2f, 5, v => { p.jumpHeight = v; Touch("jump"); }, 1.1f));
            box.Add(Ui.Text("Fighting", "sub-title"));
            box.Add(Ui.SliderRow("Health", p.health, 1, 1000, v => { p.health = v; Touch("health"); }, 100));
            box.Add(Ui.SliderRow("Heals by itself", p.regen, 0, 50, v => { p.regen = v; Touch("regen"); }, 0, "Health a second, once nothing has hurt them for 5 seconds. 0 = never."));
            box.Add(Ui.Field("Starts with", ArgFields.WeaponPicker(m, host, p.weapon, "No weapon", v => { p.weapon = v; Touch("weapon"); })));
            box.Add(Ui.ToggleRow("Can punch", p.canPunch, v => { p.canPunch = v; Touch("punch"); }, "Fights with bare hands when no weapon is out."));
            box.Add(Ui.DropRow("Health bars", p.healthBar, Opt.List(Fighting.HealthBars), v => { p.healthBar = v; Touch("bar"); }));
            box.Add(Ui.DropRow("When defeated", p.onDefeat, Opt.List(Fighting.PlayerDefeats), v => { p.onDefeat = v; Touch("ondefeat"); }, "\"Try again\" goes back to the last checkpoint. Every scene starts with one."));
            Popups.Dialog("Story settings", box);
        }

        // ---- New scene ----

        /// <summary>Asks for a name and for the place to start from. The place is null for an empty scene.</summary>
        public static void NewScene(EditorModel m, Action<string, string> done)
        {
            string place = null, given = "Scene " + (m.story.scenes.Count + 1), name = given;
            Action close = null; VisualElement picked = null;
            void Create() { if (name.Trim().Length == 0) return; close(); done(name.Trim(), place); }
            var input = Ui.Input(name, v => name = v);
            input.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.StopPropagation(); Create(); } }, TrickleDown.TrickleDown);
            var tiles = Ui.Box("tiles");
            void Offer(string piece)
            {
                var pic = Ui.Box("tile-pic"); pic.pickingMode = PickingMode.Ignore;
                if (piece == null) pic.Add(new Icon("plus", 26)); else EditorScreen.Picture(pic, "place:" + piece, m.story);
                var tile = Ui.Box("tile big", pic, Ui.Text(piece ?? "Empty", "tile-name"));
                void Pick()
                {
                    picked?.RemoveFromClassList("on"); picked = tile; tile.AddToClassList("on"); place = piece;
                    // Follow the choice until a name has been typed in.
                    if (name != given) return;
                    string first = piece ?? "Scene " + (m.story.scenes.Count + 1); given = first;
                    for (int n = 2; m.story.scenes.Exists(s => s.name == given); n++) given = first + " " + n;
                    name = given; input.SetValueWithoutNotify(name);
                }
                Ui.OnClick(tile, Pick);
                tiles.Add(tile);
                if (piece == null) Pick();
            }
            Offer(null); foreach (var p in SetPieces.Places) Offer(p.piece);
            var scroll = Ui.Scroll("dialog-scroll"); scroll.Add(tiles);
            close = Popups.Dialog("New scene", Ui.Col(Ui.Field("Name", input), Ui.Text("Start from", "sub-title"), scroll), "places", null, Ui.Btn("Cancel", null, () => close()), Ui.Btn("Create", null, Create, "primary"));
            input.schedule.Execute(() => { input.Focus(); input.SelectAll(); }).StartingIn(30);
        }

        // ---- Variables ----

        static readonly List<Opt> Types = new List<Opt> { new Opt("YesNo", "Yes / no"), new Opt("Number", "Number"), new Opt("Text", "Text") };

        public static void Variables(EditorModel m)
        {
            var box = Ui.Scroll("dialog-scroll");
            void Fill()
            {
                box.Clear();
                box.Add(Ui.Text("Variables remember things while the story runs: choices made, points, names. Write {name} in any text to show one.", "dim wrap pad"));
                foreach (var v in m.story.variables)
                {
                    VisualElement value = v.type == VarType.YesNo ? Ui.Dropdown(Val.Str(Val.Bool(v.value)), new[] { new Opt("no", "Starts as no"), new Opt("yes", "Starts as yes") }, x => { v.value = x; m.Touch("var.v"); }) : Ui.Input(v.value, x => { v.value = x; m.Touch("var.v"); }, false, "Starting value");
                    box.Add(Ui.Box("table-row", Ui.Input(v.name, x => { v.name = x; m.Touch("var.n"); }, false, "Name"),
                        Ui.Dropdown(v.type.ToString(), Types, x => { m.Edit("var type", () => { v.type = (VarType)Enum.Parse(typeof(VarType), x); v.value = v.type == VarType.YesNo ? "no" : v.type == VarType.Number ? "0" : ""; }); Fill(); }), value,
                        Ui.IconBtn("trash", () => { m.Edit("var del", () => m.story.variables.Remove(v), Change.Structure); Fill(); }, null, "tiny")));
                }
                box.Add(Ui.Btn("Add variable", "plus", () => { m.Edit("var add", () => m.story.variables.Add(new VariableDef { name = "variable " + (m.story.variables.Count + 1) }), Change.Structure); Fill(); }, "wide"));
            }
            Fill();
            Popups.Dialog("Variables", box);
        }

        public static void NewVariable(EditorModel m, Action<string> done)
        {
            var v = new VariableDef { name = "" };
            Action close = null;
            void Create()
            {
                if (v.name.Trim().Length == 0) { Popups.Toast("Give it a name first.", "warn"); return; }
                v.value = v.type == VarType.YesNo ? "no" : v.type == VarType.Number ? "0" : "";
                close();
                m.story.variables.Add(v); done(v.id); m.Edit("new variable", () => { }, Change.Structure);
            }
            var name = Ui.Input("", x => v.name = x, false, "like: met Mara");
            close = Popups.Dialog("New variable", Ui.Col(Ui.Field("Name", name), Ui.DropRow("Kind", v.type.ToString(), Types, x => v.type = (VarType)Enum.Parse(typeof(VarType), x))), "small", null, Ui.Btn("Create", null, Create, "primary"));
            name.schedule.Execute(() => name.Focus()).StartingIn(30);
        }

        // ---- Items ----

        public static void Items(EditorModel m, IEditorHost host)
        {
            var box = Ui.Scroll("dialog-scroll");
            void Fill()
            {
                box.Clear();
                box.Add(Ui.Text("Things the player can carry. Give and take them with actions, and use \"Has item\" in conditions.", "dim wrap pad"));
                foreach (var i in m.story.items)
                {
                    if (i.weapon != null) continue;
                    box.Add(Ui.Box("table-row", Ui.Color(i.color, c => { i.color = c; m.Touch("item.c"); }), Ui.Input(i.name, x => { i.name = x; m.Touch("item.n"); }, false, "Name"), Ui.Input(i.description, x => { i.description = x; m.Touch("item.d"); }, false, "Description"),
                        Ui.IconBtn("trash", () => { m.Edit("item del", () => m.story.items.Remove(i), Change.Structure); Fill(); }, null, "tiny")));
                }
                int weapons = m.story.items.FindAll(i => i.weapon != null).Count;
                box.Add(Ui.Btn(weapons == 0 ? "Weapons" : "Weapons (" + weapons + ")", "sword", () => WeaponDialog.Open(m, host), "wide"));
                box.Add(Ui.Btn("Add item", "plus", () => { m.Edit("item add", () => m.story.items.Add(new ItemDef { name = "Item " + (m.story.items.Count + 1) }), Change.Structure); Fill(); }, "wide"));
            }
            Fill();
            Popups.Dialog("Items", box, "items");
        }

        // ---- Cast ----

        public static void Cast(EditorModel m, IEditorHost host)
        {
            var box = Ui.Scroll("dialog-scroll");
            Action close = null;
            void Fill()
            {
                box.Clear();
                var grid = Ui.Box("cast");
                foreach (var c in m.story.characters)
                {
                    var face = Ui.Box("cast-face"); face.pickingMode = PickingMode.Ignore;
                    EditorScreen.Picture(face, "person:" + c.id, m.story);
                    var card = Ui.Box("cast-card", face, Ui.Text(c.name, "cast-name"), Ui.Text(m.story.player.design == c.id ? "The player" : c.body + " base", "dim"));
                    Ui.OnClick(card, () => { close(); host.OpenCharacter(c.id); });
                    VisualElement more = null;
                    more = Ui.IconBtn("dots", () => Popups.Commands(more, ("flag", "Play as this character", () => { m.Edit("player", () => m.story.player.design = c.id, Change.Structure); Fill(); }),
                        ("copy", "Duplicate", () => { m.Edit("copy character", () => { var n = StoryJson.Clone(c); n.id = Ids.New(); n.name += " copy"; m.story.characters.Add(n); }, Change.Structure); Fill(); }),
                        ("trash", "Delete", () => { m.Edit("delete character", () => m.story.characters.Remove(c), Change.Structure); Fill(); })), null, "tiny corner");
                    card.Add(more);
                    grid.Add(card);
                }
                VisualElement New(string body, string label)
                {
                    var card = Ui.Box("cast-card new", new Icon("plus", 28), Ui.Text(label, "cast-name"));
                    Ui.OnClick(card, () =>
                    {
                        var c = body == "Male" ? CharacterCatalog.BaseMale() : CharacterCatalog.BaseFemale();
                        c.name = "New character";
                        m.Edit("new character", () => m.story.characters.Add(c), Change.Structure);
                        close(); host.OpenCharacter(c.id);
                    });
                    return card;
                }
                grid.Add(New("Female", "New from female base")); grid.Add(New("Male", "New from male base"));
                box.Add(grid);
            }
            Fill();
            close = Popups.Dialog("Characters", box, "wide-dialog");
        }

        // ---- Problems ----

        public static void Check(EditorModel m, IEditorHost host)
        {
            var issues = StoryValidator.Check(m.story);
            issues.Sort((a, b) => a.level.CompareTo(b.level));
            var box = Ui.Scroll("dialog-scroll");
            Action close = null;
            if (issues.Count == 0) box.Add(Ui.Text("No problems found.", "wrap pad"));
            foreach (var i in issues)
            {
                var row = Ui.Box("issue " + i.level.ToString().ToLowerInvariant(), new Icon(i.level == IssueLevel.Tip ? "info" : "warn", 16), Ui.Text(i.message, "wrap grow after-icon"), i.objectId != null ? new Icon("right", 12) : null);
                Ui.OnClick(row, () =>
                {
                    if (i.sceneId == null) return;
                    close(); m.OpenScene(i.sceneId);
                    if (i.objectId != null) { m.Select(i.objectId); host.Frame(); }
                });
                box.Add(row);
            }
            var endings = ActionCatalog.Endings(m.story);
            if (endings.Count > 0) box.Add(Ui.Text("Endings: " + string.Join(", ", endings), "dim wrap pad"));
            close = Popups.Dialog("Story check", box);
        }

        // ---- Help ----

        public static void Help()
        {
            var box = Ui.Scroll("dialog-scroll");
            void Block(string title, params string[] pairs)
            {
                box.Add(Ui.Text(title, "sub-title"));
                for (int i = 0; i < pairs.Length; i += 2) box.Add(Ui.Box("help-row", Ui.Box("key", Ui.Text(pairs[i], "key-text")), Ui.Text(pairs[i + 1], "wrap grow")));
            }
            Block("Looking around", "Right-drag", "Look", "WASD / QE", "Fly while holding right mouse (Shift = faster)", "Middle-drag", "Slide sideways", "Scroll", "Zoom", "Alt + drag", "Orbit", "F", "Focus on the selection");
            Block("Editing", "Q W E R", "Select, move, rotate, resize", "Click / Shift", "Select / add to selection", "Double-click", "Select one part inside a group", "Drag a box", "Select several (Select tool)", "G / X / H", "Snapping / directions / helpers", "T", "See inside: hide roofs", "Ctrl + D", "Duplicate", "Ctrl + C / V", "Copy / paste (also between stories)", "Ctrl + G", "Group (Ctrl + Shift + G to ungroup)", "Del", "Delete", "Ctrl + Z / Y", "Undo / redo", "Page Up / Down", "Raise / lower", "End", "Drop to the ground");
            Block("Shaping the land", "L", "Start and stop", "Drag", "Use the brush", "1 to 7", "Pick a tool", "[ and ]", "Brush size", "Shift / Ctrl", "The opposite / smooth", "Esc", "Undo this stroke, or stop");
            Block("Playing", "F5 / F6", "Play from the start / from here", "WASD, Shift, Space", "Walk, run, jump", "E", "Use", "F", "Flashlight, if you have one", "V", "Switch first / third person", "Esc", "Pause, or back to the editor");
            Block("Fighting", "Left / right mouse", "Attack / take aim", "1 to 9, Q", "Pick a weapon, or put it away", "R", "Reload");
            Block("Recording a camera", "R", "Start and stop", "Mouse, WASD", "Look, move", "E / Q", "Up / down", "Scroll", "Zoom", "Shift / C", "Fast / slow", "Esc", "Leave without saving");
            Block("Recording a prop", "R", "Start and stop", "W / S, A / D", "Drive: go, steer", "WASD, E / Q", "Fly: move, up / down", "Right mouse", "Fly: hold to turn it", "Shift / C", "Fast / slow", "Esc", "Leave without saving");
            Popups.Dialog("Controls", box);
        }
    }
}
