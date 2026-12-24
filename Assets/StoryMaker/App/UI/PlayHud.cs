using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>Everything on screen while a story plays. PlaySession tells it what to show.</summary>
    public sealed class PlayHud
    {
        public readonly VisualElement root;
        readonly VisualElement fade, barTop, barBottom, talk, choices, timer, timerFill, prompt, goals, bag, cross, notices, film, filmPill, filmHelp, over, hurt, life, lifeFill, weapon, boss, bossFill, bars;
        readonly Label speaker, line, next, promptText, subtitle, title, sub, lifeText, weaponName, ammo, bossName, filmTime, filmText;
        string full = "";
        List<string> options = new List<string>();
        Action<int> onPick;
        public int Highlight { get; private set; }

        public PlayHud()
        {
            VisualElement Plain(string cls, params VisualElement[] kids) { var b = Ui.Box(cls, kids); b.pickingMode = PickingMode.Ignore; return b; }
            fade = Plain("hud-fade"); barTop = Plain("hud-bar top"); barBottom = Plain("hud-bar bottom");
            speaker = Ui.Text("", "talk-name"); line = Ui.Text("", "talk-line wrap"); line.enableRichText = true; next = Ui.Text("Space", "talk-next");
            timerFill = Plain("talk-timer-fill"); timer = Plain("talk-timer", timerFill);
            choices = Plain("talk-choices");
            talk = Plain("talk", choices, Plain("talk-box", speaker, line, next, timer));
            promptText = Ui.Text("", "prompt-text"); prompt = Plain("prompt", Plain("key", Ui.Text("E", "key-text")), promptText);
            goals = Plain("goals"); bag = Plain("bag"); cross = Plain("cross", Plain("cross-l"), Plain("cross-r"), Plain("cross-t"), Plain("cross-b"), Plain("cross-dot")); notices = Plain("notices");
            subtitle = Ui.Text("", "subtitle wrap"); title = Ui.Text("", "title-main"); sub = Ui.Text("", "title-sub");
            filmTime = Ui.Text("", "film-time"); filmPill = Plain("film-pill", Plain("film-dot"), filmTime);
            filmText = Ui.Text("", "film-text"); filmHelp = Plain("film-help", filmText);
            film = Plain("film", filmPill, filmHelp);
            over = Plain("hud-over"); hurt = Plain("hud-hurt"); bars = Plain("hud-bars");
            lifeFill = Plain("life-fill"); lifeText = Ui.Text("", "life-text"); life = Plain("life", new Icon("heart", 15), Plain("life-track", lifeFill), lifeText);
            weaponName = Ui.Text("", "weapon-name"); ammo = Ui.Text("", "weapon-ammo"); weapon = Plain("weapon", weaponName, ammo);
            bossName = Ui.Text("", "boss-name"); bossFill = Plain("boss-fill"); boss = Plain("boss", bossName, Plain("boss-track", bossFill));
            root = Plain("screen hud", hurt, bars, barTop, barBottom, cross, boss, Plain("hud-corner", weapon, life), goals, bag, notices, Plain("prompt-hold", prompt), Plain("subtitle-hold", subtitle), fade, Plain("title-hold", title, sub), talk, film, over);
            Show(film, false);
            HideLine(); Prompt(null); Subtitle(null); Title(null, null, 0); Fade(UnityEngine.Color.clear); Bars(0); Crosshair(false, false, 0f, false); Hurt(0f); Life(false, 1f, 1f); Weapon(null, 0, 0, false); Boss(null, 0f);
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        // ---- Dialogue ----

        public void ShowLine(string name, Color nameColor, string text)
        {
            full = (text ?? "").Replace("<noparse>", "").Replace("</noparse>", "");
            speaker.text = name ?? ""; speaker.style.color = nameColor; Show(speaker, !string.IsNullOrEmpty(name));
            choices.Clear(); options = new List<string>(); onPick = null;
            Show(talk, true); Show(next, false); Show(timer, false);
            Reveal(0);
        }

        public int LineLength => full.Length;

        /// <summary>Types the line out. The rest is laid out but invisible, so words never jump to the next line.</summary>
        public void Reveal(int letters)
        {
            letters = Mathf.Clamp(letters, 0, full.Length);
            line.text = letters >= full.Length ? "<noparse>" + full + "</noparse>" : "<noparse>" + full.Substring(0, letters) + "</noparse><alpha=#00><noparse>" + full.Substring(letters) + "</noparse>";
        }

        public void ShowNext(bool on) => Show(next, on);

        public void ShowChoices(List<string> list, Action<int> pick)
        {
            options = list; onPick = pick; Highlight = 0;
            choices.Clear();
            for (int i = 0; i < list.Count; i++)
            {
                int k = i;
                var c = Ui.Box("talk-choice", Ui.Box("choice-num", Ui.Text((i + 1).ToString(), "choice-num-text")), Ui.Text(list[i], "talk-choice-text wrap"));
                Ui.OnClick(c, () => Pick(k));
                c.RegisterCallback<PointerEnterEvent>(_ => Point(k));
                choices.Add(c);
            }
            Point(0);
        }

        public void Point(int i)
        {
            if (options.Count == 0) return;
            Highlight = (i + options.Count) % options.Count;
            for (int k = 0; k < choices.childCount; k++) choices[k].EnableInClassList("on", k == Highlight);
        }

        public void Pick(int i) { if (i < 0 || i >= options.Count) return; var f = onPick; onPick = null; f?.Invoke(i); }

        /// <summary>1 = full, 0 = out of time, negative = no timer.</summary>
        public void Timer(float left) { Show(timer, left >= 0); if (left >= 0) timerFill.style.width = Length.Percent(Mathf.Clamp01(left) * 100); }

        public void HideLine() { Show(talk, false); choices.Clear(); options = new List<string>(); onPick = null; }

        // ---- Everything else ----

        public void Prompt(string text) { Show(prompt, text != null); if (text != null) promptText.text = text; }

        /// <param name="hit">1 just after hitting someone.</param>
        public void Crosshair(bool on, bool target, float hit, bool lines)
        {
            Show(cross, on);
            if (!on) return;
            cross.EnableInClassList("target", target); cross.EnableInClassList("lines", lines); cross.EnableInClassList("hit", hit > 0.05f);
        }

        // ---- Fighting ----

        public void Hurt(float strength) { hurt.style.opacity = Mathf.Clamp01(strength); Show(hurt, strength > 0.01f); }

        float shownLife = -1f, shownMax;
        public void Life(bool on, float health, float max)
        {
            Show(life, on);
            if (!on || Mathf.Approximately(health, shownLife) && Mathf.Approximately(max, shownMax)) return;
            shownLife = health; shownMax = max;
            float part = Mathf.Clamp01(health / Mathf.Max(1f, max));
            lifeFill.style.width = Length.Percent(part * 100f); life.EnableInClassList("low", part <= 0.25f);
            lifeText.text = Mathf.CeilToInt(health).ToString();
        }

        /// <param name="left">Shots before reloading, -1 = doesn't reload.</param>
        /// <param name="spare">Shots to reload with, -1 = no end of them.</param>
        public void Weapon(ItemDef item, int left, int spare, bool reloading)
        {
            Show(weapon, item != null);
            if (item == null) return;
            weaponName.text = item.name; weaponName.style.color = Color.Lerp(item.color, Color.white, 0.6f);
            ammo.text = reloading ? "Reloading" : left < 0 ? spare < 0 ? "" : spare.ToString() : left + (spare < 0 ? "" : " / " + spare);
            Show(ammo, ammo.text.Length > 0);
            ammo.EnableInClassList("out", left == 0 || left < 0 && spare == 0);
        }

        public void Boss(string name, float part) { Show(boss, name != null); if (name == null) return; bossName.text = name; bossFill.style.width = Length.Percent(Mathf.Clamp01(part) * 100f); }

        readonly Dictionary<string, VisualElement> barOf = new Dictionary<string, VisualElement>();

        /// <summary>Small health bars over people's heads.</summary>
        public void Bars(List<(string id, Vector2 at, float part)> list)
        {
            foreach (var id in new List<string>(barOf.Keys)) if (!list.Exists(x => x.id == id)) { barOf[id].RemoveFromHierarchy(); barOf.Remove(id); }
            foreach (var (id, at, part) in list)
            {
                if (!barOf.TryGetValue(id, out var b)) { b = Ui.Box("over-bar", Ui.Box("over-fill")); b.pickingMode = b[0].pickingMode = PickingMode.Ignore; bars.Add(barOf[id] = b); }
                b.style.left = at.x - 32f; b.style.top = at.y - 4f; b[0].style.width = Length.Percent(Mathf.Clamp01(part) * 100f);
            }
        }

        public void Defeated(bool testing, Action again, Action leave)
        {
            CloseOverlay();
            over.pickingMode = PickingMode.Position; over.AddToClassList("end-shade");
            over.Add(Ui.Box("ending bad", Ui.Text("Defeated", "ending-name"), Ui.Box("ending-buttons", Ui.Btn("Try again", "loop", again, "primary large"), Ui.Btn(testing ? "Back to the editor" : "Main menu", "exit", leave, "large"))));
        }

        public void Subtitle(string text) { Show(subtitle, !string.IsNullOrEmpty(text)); subtitle.text = text ?? ""; }
        public void Title(string main, string second, float alpha) { title.text = main ?? ""; sub.text = second ?? ""; title.style.opacity = sub.style.opacity = alpha; Show(title, alpha > 0); Show(sub, alpha > 0 && !string.IsNullOrEmpty(second)); }
        public void Fade(Color c) { fade.style.backgroundColor = c; Show(fade, c.a > 0.002f); }
        public void Bars(float t) { barTop.style.height = Length.Percent(11 * t); barBottom.style.height = Length.Percent(11 * t); }

        public void Objectives(List<Objective> list)
        {
            goals.Clear();
            var open = list.FindAll(o => !o.done); var done = list.FindAll(o => o.done);
            if (done.Count > 2) done.RemoveRange(0, done.Count - 2);
            foreach (var o in open) goals.Add(Goal(o));
            foreach (var o in done) goals.Add(Goal(o));
            Show(goals, list.Count > 0);
        }
        static VisualElement Goal(Objective o) => Ui.Box("goal" + (o.done ? " done" : ""), Ui.Box("goal-box", o.done ? new Icon("check", 12) : null), Ui.Text(o.text, "goal-text wrap"));

        public void Items(List<(ItemDef item, int count)> list)
        {
            bag.Clear(); int number = 0;
            foreach (var (item, count) in list)
            {
                var dot = Ui.Box("bag-dot"); dot.style.backgroundColor = item.color;
                // Weapons show the number key that takes them out.
                bag.Add(Ui.Box("bag-item", item.weapon != null && number < 9 ? Ui.Box("bag-key", Ui.Text((++number).ToString(), "bag-key-text")) : null, dot, Ui.Text(item.name + (count > 1 ? "  x" + count : ""), "bag-text")));
            }
            Show(bag, list.Count > 0);
        }

        public void Notice(string text)
        {
            while (notices.childCount > 3) notices.RemoveAt(0);
            var n = Ui.Box("notice", Ui.Text(text, "notice-text wrap"));
            notices.Add(n);
            n.schedule.Execute(() => n.AddToClassList("gone")).StartingIn(2600);
            n.schedule.Execute(() => n.RemoveFromHierarchy()).StartingIn(3000);
        }

        /// <summary>Clears the screen of everything that belongs to playing rather than watching.</summary>
        public void Watching(bool on) => root.EnableInClassList("watching", on);

        // ---- Recording a camera or a prop ----

        /// <param name="time">How long the recording has been running, or null when it isn't.</param>
        public void Film(string help, float? time)
        {
            Show(film, true); Show(filmHelp, true);
            film.EnableInClassList("rolling", time.HasValue);
            filmTime.text = time.HasValue ? Clock(time.Value) : "Not recording";
            filmText.text = help;
        }

        static string Clock(float s) => (int)s / 60 + ":" + (s % 60f).ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);

        /// <param name="join">Whether the end is led back to the start, or null when they are too far apart.</param>
        public void Review(float seconds, float smooth, Action<float> setSmooth, bool? join, Action<bool> setJoin, Action keep, Action again, Action leave)
        {
            Show(filmHelp, false); film.RemoveFromClassList("rolling");
            filmTime.text = "Your recording, " + Clock(seconds);
            film.Add(Ui.Box("film-review", Ui.SliderRow("Smoothness", smooth, 0, 1, setSmooth, 0.3f), join.HasValue ? Ui.ToggleRow("Join the ends", join.Value, setJoin, "So it can loop without a jump.") : null,
                Ui.Box("button-grid", Ui.Btn("Use it", "check", keep, "primary"), Ui.Btn("Record again (R)", "record", again), Ui.Btn("Throw away", "trash", leave))));
        }

        public bool OverlayOpen => over.childCount > 0;
        public void CloseOverlay() { over.Clear(); over.pickingMode = PickingMode.Ignore; over.RemoveFromClassList("shade-on"); over.RemoveFromClassList("end-shade"); }

        public void Pause(string story, List<(ItemDef item, int count)> items, float volume, Action<float> setVolume, float look, Action<float> setLook, bool testing, Action resume, Action skip, Action restart, Action leave)
        {
            CloseOverlay();
            over.pickingMode = PickingMode.Position; over.AddToClassList("shade-on");
            var card = Ui.Box("pause", Ui.Text("Paused", "pause-title"), Ui.Text(story, "dim"),
                Ui.Btn("Continue", "play", resume, "primary large"), skip != null ? Ui.Btn("Skip cutscene", "skip", skip, "large") : null, Ui.Btn("Restart story", "loop", restart, "large"), Ui.Btn(testing ? "Back to the editor" : "Leave story", "exit", leave, "large"),
                Ui.SliderRow("Volume", volume, 0, 1, setVolume), Ui.SliderRow("Mouse speed", look, 0.2f, 3, setLook, 1));
            if (items.Count > 0)
            {
                card.Add(Ui.Text("Carrying", "sub-title"));
                foreach (var (item, count) in items) { var dot = Ui.Box("bag-dot"); dot.style.backgroundColor = item.color; card.Add(Ui.Box("pause-item", dot, Ui.Col(Ui.Text(item.name + (count > 1 ? "  x" + count : ""), ""), item.description.Length > 0 ? Ui.Text(item.description, "dim wrap") : null))); }
            }
            over.Add(card);
        }

        public void Ending(string name, string text, string mood, int found, int total, bool testing, Action again, Action leave)
        {
            CloseOverlay();
            over.pickingMode = PickingMode.Position; over.AddToClassList("end-shade");
            over.Add(Ui.Box("ending " + mood.ToLowerInvariant(), Ui.Text(mood == "Neutral" ? "Ending" : mood + " ending", "ending-kind"), Ui.Text(name, "ending-name wrap"), Ui.Text(text, "ending-text wrap"),
                total > 1 ? Ui.Text(found + " of " + total + " endings found", "dim ending-count") : null,
                Ui.Box("ending-buttons", Ui.Btn("Play again", "loop", again, "primary large"), Ui.Btn(testing ? "Back to the editor" : "Main menu", "exit", leave, "large"))));
        }
    }
}
