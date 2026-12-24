using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>The story's weapons: pick ready-made ones, change them, or turn a saved set piece into one.</summary>
    public static class WeaponDialog
    {
        /// <param name="open">The item to start on, or null.</param>
        public static void Open(EditorModel m, IEditorHost host, string open = null)
        {
            var list = Ui.Scroll("weapon-list"); var side = Ui.Scroll("weapon-side");
            var all = m.story.items.FindAll(i => i.weapon != null);
            string on = open ?? (all.Count > 0 ? all[0].id : "@new");

            void Fill()
            {
                list.Clear(); side.Clear();
                var items = m.story.items.FindAll(i => i.weapon != null);
                if (on != "@new" && !items.Exists(i => i.id == on)) on = items.Count > 0 ? items[0].id : "@new";
                foreach (var i in items)
                {
                    var pic = Ui.Box("weapon-pic"); pic.pickingMode = PickingMode.Ignore; Picture(pic, i.weapon.look, m.story);
                    var row = Ui.Box("weapon-row" + (i.id == on ? " on" : ""), pic, Ui.Text(i.name, "weapon-row-name"));
                    Ui.OnClick(row, () => { on = i.id; Fill(); });
                    list.Add(row);
                }
                var add = Ui.Box("weapon-row" + (on == "@new" ? " on" : ""), Ui.Box("weapon-pic", new Icon("plus", 18)), Ui.Text("Add a weapon", "weapon-row-name"));
                Ui.OnClick(add, () => { on = "@new"; Fill(); });
                list.Add(add);
                var item = m.story.Item(on);
                if (item?.weapon != null) One(m, host, item, side, Fill); else New(m, side, id => { on = id; Fill(); });
            }
            Fill();
            Popups.Dialog("Weapons", Ui.Box("weapon-split", list, side), "weapons");
        }

        public static void Picture(VisualElement e, string look, Story story) => EditorScreen.Picture(e, look.StartsWith("own:") ? look : "piece:" + look, story);

        static void New(EditorModel m, VisualElement box, Action<string> made)
        {
            void Offer(VisualElement tiles, string name, string look, Func<ItemDef> make)
            {
                var pic = Ui.Box("tile-pic"); pic.pickingMode = PickingMode.Ignore; Picture(pic, look, m.story);
                var tile = Ui.Box("tile", pic, Ui.Text(name, "tile-name"));
                Ui.OnClick(tile, () => { var i = make(); m.Edit("new weapon", () => m.story.items.Add(i), Change.Structure); made(i.id); });
                tiles.Add(tile);
            }
            foreach (var (title, fits) in new (string, Predicate<WeaponKind>)[] { ("Shooting and throwing", k => k.hold != Hold.Blade), ("Close up", k => k.hold == Hold.Blade) })
            {
                var tiles = Ui.Box("tiles");
                foreach (var k in Weapons.All) if (fits(k)) Offer(tiles, k.name, k.name, () => Weapons.NewWeapon(k.name));
                box.Add(Ui.Text(title, "sub-title")); box.Add(tiles);
            }
            box.Add(Ui.Text("Your own", "sub-title"));
            if (m.story.pieces.Count == 0) { box.Add(Ui.Text("Build one out of shapes pointing right (+X), then choose \"Save as set piece\". It will show up here. Shapes named Grip, Muzzle, Tip or Other hand say where it is held.", "dim wrap")); return; }
            var own = Ui.Box("tiles");
            foreach (var p in m.story.pieces) Offer(own, p.name, "own:" + p.id, () => new ItemDef { name = p.name, weapon = new WeaponDef { look = "own:" + p.id, use = "Swing", damage = 30, delay = 0.6f, range = 1.8f, clip = 0, sound = "Slash" } });
            box.Add(own);
        }

        static void One(EditorModel m, IEditorHost host, ItemDef i, VisualElement box, Action again)
        {
            var w = i.weapon; var power = Ui.Text("", "dim wrap");
            void Touch(string k) { m.Touch("weapon." + i.id + "." + k); Power(); }
            void Power() => power.text = "About " + Mathf.RoundToInt(Weapons.PerSecond(w)) + " damage a second. An ordinary person has 100 health.";
            void Rebuild(Action a) { m.Edit("weapon", a, Change.Structure); again(); }
            var looks = new List<Opt>();
            foreach (var p in m.story.pieces) looks.Add(new Opt("own:" + p.id, p.name, "Saved by you", "save"));
            foreach (var k in Weapons.All) looks.Add(new Opt(k.name, k.name, "Ready-made"));

            box.Add(Ui.TextRow("Name", i.name, v => { i.name = v; Touch("name"); }));
            box.Add(Ui.TextRow("Description", i.description, v => { i.description = v; Touch("text"); }));
            box.Add(Ui.DropRow("Look", w.look, looks, v => Rebuild(() => w.look = v), "Build your own out of shapes and save it as a set piece to use it here."));
            box.Add(Ui.SliderRow("Size", w.size, 0.3f, 3, v => { w.size = v; Touch("size"); }, 1));
            box.Add(Ui.DropRow("Used to", w.use, Opt.List(Fighting.Uses), v => Rebuild(() => { bool far = w.use == "Shoot" || w.use == "Throw", nowFar = v == "Shoot" || v == "Throw"; w.use = v; if (far != nowFar) { w.range = nowFar ? 40 : 1.8f; w.clip = 0; } if (v == "Throw" && w.speed <= 0) w.speed = 13; })));
            box.Add(Ui.Text("Strength", "sub-title"));
            box.Add(power); Power();
            bool shoot = w.use == "Shoot", ranged = shoot || w.use == "Throw";
            box.Add(Ui.SliderRow("Damage", w.damage, 0, 200, v => { w.damage = v; Touch("damage"); }, null, w.pellets > 1 && shoot ? "Of each pellet." : null));
            box.Add(Ui.SliderRow("Reach (m)", w.range, 0.5f, ranged ? 250 : 5, v => { w.range = v; Touch("range"); }, null, null, ranged ? 1 : 0.05f));
            box.Add(Ui.SliderRow("Wait between (s)", w.delay, 0.05f, 3, v => { w.delay = v; Touch("delay"); }));
            box.Add(Ui.ToggleRow("Keeps going", w.auto, v => { w.auto = v; Touch("auto"); }, "For as long as the button is held."));
            box.Add(Ui.SliderRow("Push", w.push, 0, 30, v => { w.push = v; Touch("push"); }, null, "How hard it knocks loose things about."));
            box.Add(Ui.SliderRow("Explosion (m)", w.blast, 0, 12, v => { w.blast = v; Touch("blast"); }, 0, "0 = it doesn't explode."));
            if (shoot)
            {
                box.Add(Ui.SliderRow("Shots at once", w.pellets, 1, 20, v => { w.pellets = Mathf.RoundToInt(v); Touch("pellets"); }, 1, "More than one, like a shotgun.", 1));
                box.Add(Ui.SliderRow("Spread", w.spread, 0, 20, v => { w.spread = v; Touch("spread"); }, null, "In degrees. 0 = always exactly where you aim."));
            }
            if (ranged)
            {
                box.Add(Ui.Text("Ammunition", "sub-title"));
                box.Add(Ui.SliderRow("Shots in it", w.clip, 0, 100, v => { w.clip = Mathf.RoundToInt(v); Touch("clip"); }, null, "Before it has to be reloaded. 0 = never.", 1));
                box.Add(Ui.SliderRow("Reload time (s)", w.reload, 0.1f, 6, v => { w.reload = v; Touch("reload"); }));
                var ammo = new List<Opt> { new Opt("", "Never runs out") };
                foreach (var x in m.story.items) if (x.weapon == null) ammo.Add(new Opt(x.id, x.name, "Uses up an item", "bag"));
                ammo.Add(new Opt("@new", "New ammunition item...", "Uses up an item", "plus"));
                box.Add(Ui.DropRow("Uses", w.ammo, ammo, v =>
                {
                    if (v != "@new") { w.ammo = v; Touch("ammo"); return; }
                    Popups.Ask("New ammunition", "What is it called?", "Ammo", "Create", n => Rebuild(() => { var x = new ItemDef { name = n, ammo = true, color = Hex.Parse("#D9A441") }; m.story.items.Add(x); w.ammo = x.id; }));
                }, "Give it to the player with the \"Give item\" step."));
            }
            box.Add(Ui.Text("Look and sound of an attack", "sub-title"));
            if (shoot)
            {
                box.Add(Ui.DropRow("Shoots", w.shot, Opt.List(Fighting.Shots), v => { w.shot = v; Touch("shot"); }));
                box.Add(Ui.ColorRow("Shot colour", w.shotColor, c => { w.shotColor = c; Touch("shotcolor"); }));
                box.Add(Ui.SliderRow("Shot speed (m/s)", w.speed, 0, 100, v => { w.speed = v; Touch("speed"); }, null, "0 = arrives at once."));
            }
            else if (w.use == "Throw") box.Add(Ui.SliderRow("Throwing speed (m/s)", w.speed, 3, 40, v => { w.speed = v; Touch("speed"); }, 13));
            box.Add(Ui.Field("Sound", ArgFields.SoundPicker(host, w.sound, false, v => { w.sound = v; Touch("sound"); })));
            box.Add(Ui.ColorRow("Bag colour", i.color, c => { i.color = c; Touch("color"); }));
            box.Add(Ui.Box("add-row", Ui.Btn("Duplicate", "copy", () => Rebuild(() => { var n = StoryJson.Clone(i); n.id = Ids.New(); n.name += " copy"; m.story.items.Add(n); })), Ui.Btn("Delete", "trash", () => Rebuild(() => m.story.items.Remove(i)), "danger-text")));
        }
    }
}
