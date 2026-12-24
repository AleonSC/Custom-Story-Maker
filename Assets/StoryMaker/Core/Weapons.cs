using System;
using System.Collections.Generic;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>The words used for fighting, shared by the editor, the runner and play mode.</summary>
    public static class Fighting
    {
        public static readonly string[] Attitudes = { "Ignore it", "Run away", "Fight back", "Attack on sight", "Help the player" };
        public static readonly string[] Defeats = { "Stay down", "Vanish after a while", "Vanish at once" };
        public static readonly string[] HealthBars = { "When it matters", "Always", "Never" };
        public static readonly string[] PlayerDefeats = { "Try again", "Leave it to my triggers" };
        public static readonly string[] Uses = { "Shoot", "Swing", "Stab", "Throw" };
        public static readonly string[] Shots = { "Bullet", "Laser", "Arrow", "Rocket", "Magic" };
        /// <summary>In a "defeated" condition: everyone in the scene who attacks on sight.</summary>
        public const string Enemies = "@enemies";
    }

    /// <summary>How a weapon sits in the hands.</summary>
    public enum Hold { Pistol, Long, Bow, Staff, Blade, Thrown, Fists }

    /// <summary>A ready-made weapon: its picture, its starting values and where the hands go.</summary>
    public sealed class WeaponKind
    {
        public string name;
        public Hold hold;
        /// <summary>In the piece's own space, where attacks go along +X: the hand, the other hand and where shots come out (or the tip).</summary>
        public Vector3 grip, support, muzzle;
        public Action<WeaponDef> tune;
        public string color = "#9AA3AF", hint = "";

        public WeaponDef Make() { var w = new WeaponDef { look = name }; tune(w); return w; }
    }

    public static class Weapons
    {
        /// <summary>The set pieces category that holds their models.</summary>
        public const string Category = "Weapons";
        /// <summary>As an item in a step: "the item for this ready-made weapon". Swapped for a real item when it is added to a story.</summary>
        public const string NewItem = "@weapon:";

        static Vector3 V(float x, float y, float z = 0) => new Vector3(x, y, z);

        public static readonly List<WeaponKind> All = new List<WeaponKind>
        {
            Gun("Pistol", Hold.Pistol, V(0, 0.07f), V(0.02f, 0.05f), V(0.17f, 0.135f), w => { w.damage = 20; w.delay = 0.22f; w.clip = 12; w.range = 50; }),
            Gun("Revolver", Hold.Pistol, V(0, 0.07f), V(0.02f, 0.05f), V(0.225f, 0.15f), w => { w.damage = 45; w.delay = 0.55f; w.clip = 6; w.reload = 1.9f; w.push = 4; w.sound = "Big gunshot"; }),
            Gun("Submachine gun", Hold.Long, V(0, 0.08f), V(0.21f, 0.1f), V(0.34f, 0.155f), w => { w.damage = 11; w.delay = 0.085f; w.clip = 30; w.auto = true; w.spread = 2.6f; w.push = 1; w.range = 45; }),
            Gun("Rifle", Hold.Long, V(0, 0.08f), V(0.33f, 0.125f), V(0.63f, 0.17f), w => { w.damage = 24; w.delay = 0.12f; w.clip = 30; w.auto = true; w.spread = 1.2f; w.range = 90; w.reload = 1.7f; }),
            Gun("Shotgun", Hold.Long, V(0, 0.08f), V(0.36f, 0.11f), V(0.72f, 0.155f), w => { w.damage = 13; w.pellets = 8; w.delay = 0.85f; w.clip = 6; w.spread = 6; w.range = 25; w.reload = 2.2f; w.push = 6; w.sound = "Big gunshot"; }),
            Gun("Sniper rifle", Hold.Long, V(0, 0.08f), V(0.3f, 0.115f), V(0.86f, 0.165f), w => { w.damage = 95; w.delay = 1.3f; w.clip = 5; w.spread = 0; w.range = 220; w.reload = 2.4f; w.push = 8; w.sound = "Big gunshot"; }),
            Gun("Ray gun", Hold.Pistol, V(0, 0.07f), V(0.02f, 0.05f), V(0.27f, 0.16f), w => { w.damage = 26; w.delay = 0.28f; w.clip = 0; w.spread = 0.4f; w.shot = "Laser"; w.shotColor = Hex.Parse("#5CFFB0"); w.sound = "Laser"; }, "#5CFFB0"),
            Gun("Bow", Hold.Bow, V(0, 0.6f), V(-0.15f, 0.6f), V(0.1f, 0.6f), w => { w.damage = 40; w.delay = 0.9f; w.clip = 0; w.spread = 0.5f; w.range = 70; w.shot = "Arrow"; w.speed = 38; w.shotColor = Hex.Parse("#B98A54"); w.sound = "Arrow"; }, "#A9753F"),
            Gun("Crossbow", Hold.Long, V(0, 0.06f), V(0.24f, 0.09f), V(0.4f, 0.15f), w => { w.damage = 60; w.delay = 0.4f; w.clip = 1; w.reload = 1.6f; w.spread = 0.3f; w.range = 80; w.shot = "Arrow"; w.speed = 52; w.shotColor = Hex.Parse("#B98A54"); w.sound = "Arrow"; }, "#A9753F"),
            Gun("Rocket launcher", Hold.Long, V(0, 0.08f), V(0.24f, 0.08f), V(0.62f, 0.19f), w => { w.damage = 120; w.blast = 4.5f; w.delay = 0.6f; w.clip = 1; w.reload = 2.6f; w.spread = 0.3f; w.range = 120; w.shot = "Rocket"; w.speed = 26; w.push = 14; w.sound = "Rocket"; }, "#7C8F5B"),
            Gun("Magic staff", Hold.Staff, V(0, 0.03f), V(0, 0.03f), V(0.72f, 0.03f), w => { w.damage = 30; w.delay = 0.5f; w.clip = 0; w.spread = 0.5f; w.range = 50; w.shot = "Magic"; w.speed = 22; w.shotColor = Hex.Parse("#A57BFF"); w.sound = "Magic"; }, "#A57BFF"),
            Of("Grenade", Hold.Thrown, V(0, 0.045f), V(0.02f, 0.05f), "#6E8050", w => { w.use = "Throw"; w.damage = 110; w.blast = 5; w.delay = 1.1f; w.clip = 0; w.range = 24; w.push = 14; w.speed = 13; w.sound = "Whoosh"; }),
            Melee("Knife", V(0, 0.02f), V(0.22f, 0.02f), "Stab", w => { w.damage = 22; w.delay = 0.35f; w.range = 1.4f; w.push = 1; }),
            Melee("Sword", V(0, 0.06f), V(0.85f, 0.06f), "Swing", w => { w.damage = 34; w.delay = 0.6f; w.range = 1.9f; w.push = 3; }),
            Melee("Katana", V(0, 0.05f), V(0.85f, 0.09f), "Swing", w => { w.damage = 30; w.delay = 0.45f; w.range = 1.9f; w.push = 2; }),
            Melee("Battle axe", V(0, 0.16f), V(0.7f, 0.16f), "Swing", w => { w.damage = 55; w.delay = 1; w.range = 1.8f; w.push = 6; }),
            Melee("War hammer", V(0, 0.11f), V(0.72f, 0.11f), "Swing", w => { w.damage = 60; w.delay = 1.15f; w.range = 1.8f; w.push = 10; w.sound = "Punch"; }),
            Melee("Spear", V(0, 0.03f), V(1.15f, 0.03f), "Stab", w => { w.damage = 32; w.delay = 0.7f; w.range = 2.4f; w.push = 3; }),
            Melee("Baseball bat", V(0, 0.035f), V(0.66f, 0.035f), "Swing", w => { w.damage = 26; w.delay = 0.6f; w.range = 1.8f; w.push = 6; w.sound = "Punch"; }, "#C99B62"),
            Melee("Crowbar", V(0, 0.03f), V(0.5f, 0.06f), "Swing", w => { w.damage = 24; w.delay = 0.55f; w.range = 1.7f; w.push = 4; w.sound = "Punch"; }, "#C4473A"),
            Melee("Frying pan", V(0, 0.02f), V(0.4f, 0.04f), "Swing", w => { w.damage = 20; w.delay = 0.55f; w.range = 1.6f; w.push = 6; w.sound = "Bell"; }, "#4A4F57"),
        };

        /// <summary>What everyone has when they hold nothing.</summary>
        public static readonly WeaponKind Fists = new WeaponKind { name = "Fists", hold = Hold.Fists, tune = w => { w.use = "Swing"; w.damage = 9; w.delay = 0.42f; w.range = 1.35f; w.clip = 0; w.push = 2; w.sound = "Punch"; } };
        public static readonly WeaponDef FistsDef = Fists.Make();

        static WeaponKind Of(string name, Hold hold, Vector3 grip, Vector3 muzzle, string color, Action<WeaponDef> tune) =>
            new WeaponKind { name = name, hold = hold, grip = grip, support = grip, muzzle = muzzle, tune = tune, color = color };
        static WeaponKind Gun(string name, Hold hold, Vector3 grip, Vector3 support, Vector3 muzzle, Action<WeaponDef> tune, string color = "#9AA3AF")
        {
            var k = Of(name, hold, grip, muzzle, color, tune); k.support = support; return k;
        }
        static WeaponKind Melee(string name, Vector3 grip, Vector3 tip, string use, Action<WeaponDef> tune, string color = "#C9D2DC") =>
            Of(name, Hold.Blade, grip, tip, color, w => { w.use = use; w.clip = 0; w.sound = "Slash"; tune(w); });

        public static WeaponKind Find(string name) => All.Find(k => k.name == name);

        /// <summary>How to hold a weapon, also one with a look the author made.</summary>
        public static WeaponKind KindOf(WeaponDef w, Story story)
        {
            if (w == null || w == FistsDef) return Fists;
            var k = Find(w.look);
            if (k != null) return k;
            var hold = w.use == "Throw" ? Hold.Thrown : w.use != "Shoot" ? Hold.Blade : Hold.Pistol;
            k = new WeaponKind { name = w.look, hold = hold };
            var parts = Parts(w, story);
            if (parts == null) return k;
            // Something they built: named parts say where to hold it, otherwise it is held near its left end.
            Vector3 lo = Vector3.one * 1e6f, hi = -lo; Vector3? grip = null, muzzle = null, support = null;
            var root = MathX.Inverse(MathX.Euler(parts[0].rot));
            foreach (var o in parts)
            {
                var at = Xf.World(parts, o); var c = root * (at.pos - parts[0].pos);
                if (o.name.Equals("Grip", StringComparison.OrdinalIgnoreCase)) grip = c;
                if (o.name.Equals("Tip", StringComparison.OrdinalIgnoreCase) || o.name.Equals("Muzzle", StringComparison.OrdinalIgnoreCase)) muzzle = c;
                if (o.name.Equals("Other hand", StringComparison.OrdinalIgnoreCase)) support = c;
                if (o.shape == null) continue;
                for (int i = 0; i < 8; i++)
                {
                    var p = root * (at.Point(new Vector3((i & 1) - 0.5f, (i >> 1 & 1) - 0.5f, (i >> 2) - 0.5f)) - parts[0].pos);
                    lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                }
            }
            if (lo.x > hi.x) return k;
            float mid = (lo.y + hi.y) / 2, z = (lo.z + hi.z) / 2;
            k.grip = grip ?? new Vector3(hold == Hold.Thrown ? (lo.x + hi.x) / 2 : Mathf.Lerp(lo.x, hi.x, 0.18f), hold == Hold.Pistol ? Mathf.Lerp(lo.y, hi.y, 0.3f) : mid, z);
            k.muzzle = muzzle ?? new Vector3(hi.x, hold == Hold.Pistol ? Mathf.Lerp(lo.y, hi.y, 0.75f) : mid, z);
            k.support = support ?? k.grip;
            if (support != null && hold == Hold.Pistol) k.hold = Hold.Long;
            return k;
        }

        /// <summary>The shapes a weapon is made of, or null if its look is missing.</summary>
        public static List<SceneObject> Parts(WeaponDef w, Story story)
        {
            if (w == null) return null;
            if (w.look.StartsWith("own:"))
            {
                var own = story?.pieces.Find(p => p.id == w.look.Substring(4));
                return own == null || own.objects.Count == 0 ? null : StoryJson.CopyObjects(own.objects, out _);
            }
            return Find(w.look) == null ? null : SetPieces.All.Find(p => p.name == w.look)?.build();
        }

        public static ItemDef NewWeapon(string kind)
        {
            var k = Find(kind) ?? throw new ArgumentException("Unknown weapon: " + kind);
            return new ItemDef { name = k.name, color = Hex.Parse(k.color), weapon = k.Make() };
        }

        /// <summary>The story's item for a ready-made weapon, added if it isn't there yet.</summary>
        public static ItemDef ItemFor(Story story, string kind)
        {
            var i = story.items.Find(x => x.weapon != null && x.weapon.look == kind);
            if (i == null) story.items.Add(i = NewWeapon(kind));
            return i;
        }

        /// <summary>Turns "@weapon:Pistol" in the steps of new objects into one of the story's own items, and "@person:Nyx" into one of its characters.</summary>
        public static void Resolve(Story story, IEnumerable<SceneObject> objects)
        {
            foreach (var o in objects)
            {
                ReadyPeople.Resolve(story, o);
                if (o.actor != null && o.actor.weapon.StartsWith(NewItem)) o.actor.weapon = ItemFor(story, o.actor.weapon.Substring(NewItem.Length)).id;
                if (o.trigger == null) continue;
                ActionCatalog.Walk(o.trigger.actions, a =>
                {
                    foreach (var key in new List<string>(a.args.Keys))
                    {
                        var v = a.args[key];
                        if (v == null || !v.StartsWith(NewItem)) continue;
                        var kind = v.Substring(NewItem.Length);
                        a.args[key] = (Find(kind) != null ? ItemFor(story, kind) : Plain(story, kind)).id;
                    }
                });
            }
        }

        static ItemDef Plain(Story story, string name)
        {
            var i = story.items.Find(x => x.name == name);
            if (i == null) story.items.Add(i = new ItemDef { name = name, ammo = true, color = Hex.Parse("#D9A441") });
            return i;
        }

        /// <summary>Damage each second, for comparing weapons in the editor.</summary>
        public static float PerSecond(WeaponDef w)
        {
            float each = w.damage * Mathf.Max(1, w.pellets), delay = Mathf.Max(0.05f, w.delay);
            if (w.clip <= 0) return each / delay;
            return each * w.clip / (delay * w.clip + w.reload);
        }
    }
}
