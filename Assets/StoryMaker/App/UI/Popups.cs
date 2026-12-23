using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    /// <summary>Menus, dialogs, tooltips and notices that float above everything else.</summary>
    public static class Popups
    {
        static VisualElement layer, tip;
        static readonly List<VisualElement> open = new List<VisualElement>();

        /// <summary>Puts a popup next to its anchor and keeps it on screen. Swapped out by the UI preview tests.</summary>
        public static Action<VisualElement, VisualElement> Place = (popup, anchor) =>
        {
            void Fit()
            {
                var a = anchor.worldBound; var s = layer.worldBound; float w = popup.resolvedStyle.width, h = popup.resolvedStyle.height;
                if (float.IsNaN(w) || float.IsNaN(h)) return;
                float y = a.yMax + 4;
                if (y + h > s.height - 8) y = a.y - h - 4 > 8 ? a.y - h - 4 : Mathf.Max(8, s.height - 8 - h);
                popup.style.left = Mathf.Clamp(a.x, 8, Mathf.Max(8, s.width - w - 8)); popup.style.top = y;
            }
            popup.RegisterCallback<GeometryChangedEvent>(_ => Fit());
        };

        /// <summary>The app calls this once with the panel's root element.</summary>
        public static void Init(VisualElement root)
        {
            layer = Ui.Box("popup-layer");
            layer.pickingMode = PickingMode.Ignore;
            root.Add(layer);
            tip = null; open.Clear();
        }

        /// <summary>Keeps the popup layer above screens that were added later.</summary>
        public static void BringToFront() => layer.BringToFront();

        public static bool AnyOpen => open.Count > 0;

        public static void CloseAll() { while (open.Count > 0) Close(open[open.Count - 1]); HideTip(); }
        /// <summary>Closes the top popup. Used for Escape.</summary>
        public static bool CloseTop() { if (open.Count == 0) return false; Close(open[open.Count - 1]); return true; }

        static void Close(VisualElement shade)
        {
            open.Remove(shade);
            shade.RemoveFromHierarchy();
            (shade.userData as Action)?.Invoke();
        }

        static VisualElement Shade(string cls, Action closed)
        {
            HideTip();
            var s = Ui.Box("shade " + cls);
            s.userData = closed;
            s.RegisterCallback<PointerDownEvent>(e => { if (e.target == s) { e.StopPropagation(); Close(s); } });
            layer.Add(s); open.Add(s);
            return s;
        }

        // ---- Anchored popups ----

        public static Action Show(VisualElement anchor, VisualElement content, string cls = null, Action closed = null)
        {
            var s = Shade("clear", closed);
            var box = Ui.Box("popup", content);
            Ui.Class(box, cls);
            s.Add(box);
            Place(box, anchor);
            return () => { if (open.Contains(s)) Close(s); };
        }

        /// <summary>A list to choose from, with a search box when it is long.</summary>
        public static void Menu(VisualElement anchor, IList<Opt> options, string current, Action<string> pick)
        {
            Action close = null;
            var list = Ui.Scroll("menu-list");
            void Fill(string find)
            {
                list.Clear();
                string group = null; int shown = 0;
                foreach (var o in options)
                {
                    if (!string.IsNullOrEmpty(find) && o.label.IndexOf(find, StringComparison.OrdinalIgnoreCase) < 0 && (o.group == null || o.group.IndexOf(find, StringComparison.OrdinalIgnoreCase) < 0)) continue;
                    if (o.group != null && o.group != group) list.Add(Ui.Text(o.group, "menu-group"));
                    group = o.group;
                    var row = Ui.Box("menu-item" + (o.value == current ? " on" : ""), o.icon != null ? new Icon(o.icon, 14) : null, Ui.Text(o.label, o.icon != null ? "menu-text after-icon" : "menu-text"));
                    var v = o.value;
                    Ui.OnClick(row, () => { close(); pick(v); });
                    list.Add(row);
                    shown++;
                }
                if (shown == 0) list.Add(Ui.Text(options.Count == 0 ? "Nothing here yet" : "No matches", "menu-group"));
            }
            var box = Ui.Col();
            if (options.Count > 10)
            {
                var search = Ui.Input("", Fill, false, "Search");
                search.AddToClassList("menu-search");
                box.Add(search);
                search.schedule.Execute(() => search.Focus()).StartingIn(30);
            }
            Fill("");
            box.Add(list);
            close = Show(anchor, box, "menu");
        }

        /// <summary>A menu of commands.</summary>
        public static void Commands(VisualElement anchor, params (string icon, string label, Action run)[] items)
        {
            Action close = null;
            var box = Ui.Col();
            foreach (var (icon, label, run) in items)
            {
                if (label == null) { box.Add(Ui.Box("menu-line")); continue; }
                var row = Ui.Box("menu-item", icon != null ? new Icon(icon, 14) : null, Ui.Text(label, "menu-text after-icon"));
                Ui.OnClick(row, () => { close(); run(); });
                box.Add(row);
            }
            close = Show(anchor, box, "menu");
        }

        // ---- Dialogs ----

        public static Action Dialog(string title, VisualElement content, string cls = null, Action closed = null, params VisualElement[] buttons)
        {
            var s = Shade("dark", closed);
            Action close = () => { if (open.Contains(s)) Close(s); };
            var box = Ui.Box("dialog", Ui.Box("dialog-head", Ui.Text(title, "dialog-title"), Ui.Gap(), Ui.IconBtn("close", close, null, "ghost")), Ui.Box("dialog-body", content));
            Ui.Class(box, cls);
            if (buttons.Length > 0) { var row = Ui.Box("dialog-foot", Ui.Gap()); foreach (var b in buttons) row.Add(b); box.Add(row); }
            s.Add(box);
            return close;
        }

        public static void Confirm(string title, string message, string yes, Action run, bool danger = true)
        {
            Action close = null;
            close = Dialog(title, Ui.Text(message, "wrap"), "small", null, Ui.Btn("Cancel", null, () => close()), Ui.Btn(yes, null, () => { close(); run(); }, danger ? "danger" : "primary"));
        }

        public static void Ask(string title, string label, string value, string yes, Action<string> run, bool multiline = false)
        {
            Action close = null;
            string now = value;
            void Done() { if (now.Trim().Length == 0) return; close(); run(now.Trim()); }
            var input = Ui.Input(value, v => now = v, multiline);
            input.RegisterCallback<KeyDownEvent>(e => { if (!multiline && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { e.StopPropagation(); Done(); } }, TrickleDown.TrickleDown);
            close = Dialog(title, Ui.Col(Ui.Text(label, "dim wrap"), input), "small", null, Ui.Btn("Cancel", null, () => close()), Ui.Btn(yes, null, Done, "primary"));
            input.schedule.Execute(() => { input.Focus(); if (!multiline) input.SelectAll(); }).StartingIn(30);
        }

        // ---- Toasts ----

        public static void ClearToasts() => layer.Q("toasts")?.Clear();

        public static void Toast(string text, string icon = "info")
        {
            if (layer == null) return;
            var hold = layer.Q("toasts");
            if (hold == null) { hold = Ui.Box("toasts"); hold.name = "toasts"; hold.pickingMode = PickingMode.Ignore; layer.Add(hold); }
            while (hold.childCount > 3) hold.RemoveAt(0);
            var t = Ui.Box("toast", new Icon(icon, 16), Ui.Text(text, "after-icon wrap"));
            t.pickingMode = PickingMode.Ignore;
            hold.Add(t);
            t.schedule.Execute(() => t.AddToClassList("gone")).StartingIn(2600);
            t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(3000);
        }

        // ---- Tooltips ----

        public static void Tip(VisualElement e, string text)
        {
            IVisualElementScheduledItem wait = null;
            e.RegisterCallback<PointerEnterEvent>(_ => wait = e.schedule.Execute(() =>
            {
                if (layer == null || e.panel == null) return;
                HideTip();
                tip = Ui.Box("tip", Ui.Text(text, "wrap"));
                tip.pickingMode = PickingMode.Ignore;
                layer.Add(tip);
                Place(tip, e);
            }).StartingIn(450));
            e.RegisterCallback<PointerLeaveEvent>(_ => { wait?.Pause(); HideTip(); });
            e.RegisterCallback<PointerDownEvent>(_ => { wait?.Pause(); HideTip(); }, TrickleDown.TrickleDown);
            e.RegisterCallback<DetachFromPanelEvent>(_ => { wait?.Pause(); HideTip(); });
        }

        static void HideTip() { tip?.RemoveFromHierarchy(); tip = null; }

        // ---- Colour picker ----

        static readonly List<string> recent = new List<string>();
        static readonly string[] Basics = { "#FFFFFF", "#C9C4BA", "#8E8A84", "#4A4A50", "#1C1C1E", "#B8433A", "#E07B39", "#E8C547", "#5E8C3E", "#3E7A5E", "#4DB7F0", "#3E5C96", "#7A5AB5", "#C96A9B", "#9A6B42", "#5F4029" };

        public static void ColorPicker(VisualElement anchor, Color start, bool alpha, Action<Color> change)
        {
            UnityEngine.Color.RGBToHSV(start, out var h, out var s, out var v);
            float a = start.a;
            var square = Ui.Box("cp-square"); var dot = Ui.Box("cp-dot"); square.Add(dot);
            var bar = Ui.Box("cp-hue"); var mark = Ui.Box("cp-mark"); bar.Add(mark);
            dot.pickingMode = mark.pickingMode = PickingMode.Ignore;
            TextField hex = null;
            UnityEngine.Color Now() { var c = UnityEngine.Color.HSVToRGB(h, s, v); c.a = a; return c; }
            void PaintSquare()
            {
                const int N = 24; var px = new Color32[N * N]; var top = UnityEngine.Color.HSVToRGB(h, 1, 1);
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = UnityEngine.Color.Lerp(UnityEngine.Color.white, top, x / (N - 1f)) * (y / (N - 1f)) + new Color(0, 0, 0, 1);
                Pictures.Apply(square, N, N, px);
            }
            void Paint(bool tell)
            {
                dot.style.left = Length.Percent(s * 100); dot.style.top = Length.Percent((1 - v) * 100); mark.style.left = Length.Percent(h * 100);
                if (Ui.TypingIn != hex || !tell) hex?.SetValueWithoutNotify(Hex.Of(Now()));
                if (tell) change(Now());
            }
            void Use(Color c) { UnityEngine.Color.RGBToHSV(c, out var nh, out s, out v); if (s > 0.001f) h = nh; if (alpha) a = c.a; PaintSquare(); Paint(true); }
            var hues = new Color32[64];
            for (int i = 0; i < 64; i++) hues[i] = UnityEngine.Color.HSVToRGB(i / 63f, 1, 1);
            Pictures.Apply(bar, 64, 1, hues);
            void Square(Vector2 p) { var r = square.worldBound; if (r.width < 2) return; s = Mathf.Clamp01((p.x - r.x) / r.width); v = 1 - Mathf.Clamp01((p.y - r.y) / r.height); Paint(true); }
            void Hue(Vector2 p) { var r = bar.worldBound; if (r.width < 2) return; h = Mathf.Clamp((p.x - r.x) / r.width, 0, 0.9999f); PaintSquare(); Paint(true); }
            Ui.Drag(square, Square, Square); Ui.Drag(bar, Hue, Hue);
            hex = Ui.Input(Hex.Of(start), t => { if (Hex.TryParse(t, out var c)) Use(c); });
            PaintSquare(); Paint(false);
            var box = Ui.Box("cp", square, bar, Ui.Field("Hex", hex));
            if (alpha) box.Add(Ui.SliderRow("Opacity", a, 0.05f, 1, x => { a = x; Paint(true); }));
            box.Add(Ui.Swatches(Basics, Use));
            if (recent.Count > 0) box.Add(Ui.Swatches(recent, Use));
            Show(anchor, box, "picker", () =>
            {
                var used = Hex.Of(Now());
                recent.Remove(used); recent.Insert(0, used);
                if (recent.Count > 8) recent.RemoveAt(8);
            });
        }
    }
}
