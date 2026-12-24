using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>What the character creator needs from the 3D side.</summary>
    public interface ICharacterHost
    {
        void Rebuild();                          // the design changed
        void SetPreview(string anim, string expression);
        void SelectPart(string partId);          // shows the move/rotate/scale handles on an attached shape
        void SetTool(Tool tool);
        void Look(string what);                  // "body", "face" or "feet"
        void Done();
    }

    /// <summary>The character creator: sliders, styles, colours and attached shapes.</summary>
    public sealed class CharacterScreen
    {
        public readonly VisualElement root;
        readonly EditorModel model;
        readonly ICharacterHost host;
        readonly VisualElement side, tabsHold;
        ScrollView body;
        string tab = "Body", part = "", charId;
        VisualElement pPos, pRot, pScale;
        readonly System.Random rng = new System.Random();
        Tool tool = Tool.Move;

        public CharacterDef Def => model.story.Character(charId);
        public string Part => part;

        public CharacterScreen(EditorModel model, string characterId, ICharacterHost host)
        {
            this.model = model; this.host = host; charId = characterId;
            tabsHold = Ui.Box();
            side = Ui.Box("panel right creator");
            root = Ui.Box("screen creator-screen");
            root.pickingMode = PickingMode.Ignore;
            var top = Ui.Box("toolbar", Ui.Btn("Done", "back", host.Done, "primary"), Ui.Text("Character creator", "bar-title"), Ui.Gap(),
                Ui.Box("seg", Ui.IconBtn("undo", () => model.Undo(), "Undo (Ctrl+Z)"), Ui.IconBtn("redo", () => model.Redo(), "Redo (Ctrl+Y)")),
                Ui.Btn("Randomise", "dice", () => { model.Edit("random", () => CharacterCatalog.Randomise(Def, rng)); Refresh(); host.Rebuild(); }, null, "Shuffle everything except the name"),
                Ui.Btn("Reset", "loop", Reset, null, "Back to the base body"));
            string anim = "Idle", face = "Neutral";
            var foot = Ui.Box("creator-foot", Ui.Field("Animation", Ui.Dropdown(anim, Opt.List(PoseNames.All), v => { anim = v; host.SetPreview(anim, face); })), Ui.Field("Expression", Ui.Dropdown(face, Opt.List(ActionCatalog.Expressions), v => { face = v; host.SetPreview(anim, face); })),
                Ui.Box("seg", Ui.Btn("Body", null, () => host.Look("body")), Ui.Btn("Face", null, () => host.Look("face"))));
            var view = Ui.Box("viewport", foot); view.pickingMode = PickingMode.Ignore;
            var middle = Ui.Box("middle", view, side); middle.pickingMode = PickingMode.Ignore;
            root.Add(top); root.Add(middle);
            model.Changed += OnChanged;
            Refresh();
        }

        public void Dispose() => model.Changed -= OnChanged;

        void OnChanged(Change c)
        {
            if (c != Change.Reload) return;
            if (Def == null) { host.Done(); return; }
            Refresh(); host.Rebuild();
        }

        void Touch(string key, bool rebuild = true) { model.Touch("char." + key); if (rebuild) host.Rebuild(); }

        void Reset() => Popups.Confirm("Reset character", "Put every slider, style and colour back to the base body? Attached parts are removed too.", "Reset", () =>
        {
            var fresh = Def.body == "Female" ? CharacterCatalog.BaseFemale() : CharacterCatalog.BaseMale();
            model.Edit("reset", () => { Def.sliders = fresh.sliders; Def.styles = fresh.styles; Def.colors = fresh.colors; Def.parts.Clear(); });
            part = ""; Refresh(); host.Rebuild();
        });

        public void Refresh()
        {
            var d = Def;
            var offset = body != null ? body.scrollOffset : Vector2.zero;
            side.Clear();
            side.Add(Ui.Box("inspect-head", new Icon("person", 18), Ui.Input(d.name, v => { d.name = v; Touch("name", false); }, false, "Name")));
            side.Add(Ui.Tabs(CharacterCatalog.Tabs, tab, t => { tab = t; body = null; if (t != "Parts") Choose(""); Refresh(); host.Look(t == "Face" || t == "Hair" ? "face" : "body"); }, "big"));
            body = Ui.Scroll("inspect creator-body");
            side.Add(body);
            if (tab == "Body")
            {
                body.Add(Ui.Field("Base", Ui.Tabs(new[] { "Female", "Male" }, d.body, v => { model.Edit("base", () => d.body = v); host.Rebuild(); }, "small")));
                body.Add(Ui.SliderRow("Voice pitch", d.voice, 0.5f, 1.8f, v => { d.voice = v; Touch("voice", false); }, 1));
                body.Add(Ui.ColorRow("Name colour", d.nameColor, c => { d.nameColor = c; Touch("namecolor", false); }));
            }
            if (tab == "Clothes" && (CharacterCatalog.Wears(d, "top") || CharacterCatalog.Wears(d, "bottom") || CharacterCatalog.Wears(d, "shoes") || CharacterCatalog.Wears(d, "hat")))
                body.Add(Ui.Btn("Remove all clothes", "close", () => { model.Edit("undress", () => CharacterCatalog.Undress(d)); Refresh(); host.Rebuild(); }, "wide", "Leaves a plain body to dress with shapes"));
            if (tab == "Clothes") body.Add(Ui.Btn("Put on a space suit", "person", () => { model.Edit("space suit", () => CharacterCatalog.SpaceSuit(d)); Refresh(); host.Rebuild(); }, "wide", "White suit, helmet and life support pack"));
            if (tab == "Parts") { Parts(d); }
            else
            {
                foreach (var s in CharacterCatalog.Styles)
                {
                    if (s.tab != tab) continue;
                    var row = Ui.Box("chips");
                    var now = CharacterCatalog.Style(d, s.key);
                    foreach (var o in s.options)
                    {
                        var chip = Ui.Box("chip" + (o == now ? " on" : ""), Ui.Text(o, "chip-text"));
                        Ui.OnClick(chip, () => { foreach (var c in row.Children()) c.RemoveFromClassList("on"); chip.AddToClassList("on"); model.Edit("style", () => d.styles[s.key] = o); if (tab == "Clothes") Refresh(); host.Rebuild(); });
                        row.Add(chip);
                    }
                    body.Add(Ui.Text(s.label, "sub-title")); body.Add(row);
                }
                bool title = false;
                foreach (var c in CharacterCatalog.Colors)
                {
                    if (c.tab != tab || !CharacterCatalog.Wears(d, c.key)) continue;
                    if (!title) { title = true; body.Add(Ui.Text("Colours", "sub-title")); }
                    body.Add(Ui.ColorRow(c.label, CharacterCatalog.Color(d, c.key), v => { d.colors[c.key] = v; Touch("color." + c.key); }));
                    var tones = c.key == "skin" ? CharacterCatalog.SkinTones : c.key == "hair" ? CharacterCatalog.HairTones : null;
                    if (tones != null) body.Add(Ui.Swatches(tones, v => { model.Edit("tone", () => d.colors[c.key] = v); Refresh(); host.Rebuild(); }));
                }
                title = false;
                foreach (var s in CharacterCatalog.Sliders)
                {
                    if (s.tab != tab || !CharacterCatalog.Wears(d, s.key)) continue;
                    if (!title) { title = true; body.Add(Ui.Text("Shape", "sub-title")); }
                    var k = s.key;
                    body.Add(Ui.SliderRow(s.label, CharacterCatalog.Slider(d, k), -1, 1, v => { d.sliders[k] = v; Touch("slider." + k); }, 0));
                }
                if (title) body.Add(Ui.Text("Double-click a slider to reset it.", "dim pad"));
            }
            Ui.KeepScroll(body, offset);
        }

        // ---- Attached shapes ----

        void Choose(string id) { part = id; host.SelectPart(id); }

        /// <summary>A part was clicked in the view (or null for none).</summary>
        public void PickPart(string id)
        {
            if (id == null) { if (part == "") return; Choose(""); }
            else { if (id == part) return; if (tab != "Parts") { tab = "Parts"; body = null; } Choose(id); }
            Refresh();
        }

        public void DeletePart()
        {
            var a = Def.parts.Find(x => x.id == part); if (a == null) return;
            model.Edit("delete part", () => Def.parts.Remove(a)); Choose(""); Refresh(); host.Rebuild();
        }

        void Parts(CharacterDef d)
        {
            body.Add(Ui.Text("Stick any shape onto any part of the body: armour, horns, tails, bags, tools...", "dim wrap pad"));
            VisualElement add = null;
            add = Ui.Btn("Add a shape", "plus", () =>
            {
                var l = new List<Opt>();
                foreach (var s in ShapeLibrary.All) l.Add(new Opt(s.name, s.name, s.category));
                Popups.Menu(add, l, null, v =>
                {
                    var size = ShapeLibrary.Get(v).size; float k = 0.14f / Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                    var a = new AttachmentDef { name = v, shape = v, pos = new Vector3(0, 0.28f, 0), scale = size * k };
                    a.surface.color = Hex.Parse("#D8B04A");
                    model.Edit("add part", () => d.parts.Add(a));
                    Choose(a.id); Refresh(); host.Rebuild();
                });
            }, "wide primary-line");
            body.Add(add);
            pPos = pRot = pScale = null;
            foreach (var a in d.parts)
            {
                bool open = a.id == part;
                var row = Ui.Box("tree-row part-row" + (open ? " on" : ""), new Icon("cube", 14), Ui.Text(a.name, "tree-name"),
                    Ui.IconBtn("copy", () => { var c = StoryJson.Clone(a); c.id = Ids.New(); model.Edit("copy part", () => d.parts.Add(c)); Choose(c.id); Refresh(); host.Rebuild(); }, "Duplicate", "tiny"),
                    Ui.IconBtn("trash", () => { model.Edit("delete part", () => d.parts.Remove(a)); Choose(""); Refresh(); host.Rebuild(); }, "Delete", "tiny"));
                Ui.OnClick(row, () => { Choose(open ? "" : a.id); Refresh(); });
                body.Add(row);
                if (!open) continue;
                var box = Ui.Box("part-body");
                box.Add(Ui.Box("seg tools", Ui.IconBtn("move", () => SetTool(Tool.Move), "Move (W)", tool == Tool.Move ? "on" : null), Ui.IconBtn("rotate", () => SetTool(Tool.Rotate), "Rotate (E)", tool == Tool.Rotate ? "on" : null), Ui.IconBtn("scale", () => SetTool(Tool.Scale), "Resize (R)", tool == Tool.Scale ? "on" : null)));
                box.Add(Ui.TextRow("Name", a.name, v => { a.name = v; Touch("pname", false); }));
                var shapes = new List<Opt>(); foreach (var s in ShapeLibrary.All) shapes.Add(new Opt(s.name, s.name, s.category));
                box.Add(Ui.DropRow("Shape", a.shape, shapes, v => { a.shape = v; Touch("pshape"); }));
                var bones = new List<Opt>(); foreach (var l in Skeleton.Labels) bones.Add(new Opt(l.label));
                box.Add(Ui.DropRow("Attached to", a.bone, bones, v => { a.bone = v; Touch("pbone"); }));
                box.Add(Ui.ToggleRow("Mirror", a.mirror, v => { a.mirror = v; Touch("pmirror"); }, "Adds a matching one on the other side."));
                box.Add(Ui.ColorRow("Colour", a.surface.color, v => { a.surface.color = v; Touch("pcolor"); }));
                box.Add(Ui.DropRow("Pattern", a.surface.pattern, Opt.List(TextureGen.Names), v => { a.surface.pattern = v; Touch("ppattern"); }));
                box.Add(Ui.SliderRow("Shine", a.surface.smooth, 0, 1, v => { a.surface.smooth = v; Touch("psmooth"); }, 0.25f));
                box.Add(Ui.SliderRow("Metal", a.surface.metallic, 0, 1, v => { a.surface.metallic = v; Touch("pmetal"); }, 0));
                box.Add(Ui.SliderRow("Glow", a.surface.glow, 0, 5, v => { a.surface.glow = v; Touch("pglow"); }, 0));
                pPos = Ui.Vector(a.pos, v => { a.pos = v; Touch("ppos"); }, 0.01f); box.Add(Ui.Field("Move", pPos));
                pRot = Ui.Vector(a.rot, v => { a.rot = v; Touch("prot"); }, 5); box.Add(Ui.Field("Turn", pRot));
                pScale = Ui.Vector(a.scale, v => { a.scale = v; Touch("pscale"); }, 0.01f); box.Add(Ui.Field("Size", pScale));
                body.Add(box);
            }
        }

        public void SetTool(Tool t) { tool = t; host.SetTool(t); if (tab == "Parts") Refresh(); }

        /// <summary>Shows the new numbers while a part is dragged in the view.</summary>
        public void RefreshPart()
        {
            var a = Def.parts.Find(x => x.id == part);
            if (a == null || pPos == null) return;
            Ui.Refresh(pPos, a.pos); Ui.Refresh(pRot, a.rot); Ui.Refresh(pScale, a.scale);
        }
    }
}
