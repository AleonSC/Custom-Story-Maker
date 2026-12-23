using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    public sealed class Opt
    {
        public string value, label, group, icon;
        public Opt(string value, string label = null, string group = null, string icon = null) { this.value = value; this.label = label ?? value; this.group = group; this.icon = icon; }
        public static List<Opt> List(IEnumerable<string> values) { var l = new List<Opt>(); foreach (var v in values) l.Add(new Opt(v)); return l; }
    }

    /// <summary>
    /// Every control the app uses. Built from plain elements (only text boxes and scroll areas are Unity's own),
    /// so the look comes entirely from Story.uss.
    /// </summary>
    public static class Ui
    {
        /// <summary>True while the user is typing, so keyboard shortcuts stay out of the way.</summary>
        public static bool Typing { get; private set; }
        public static VisualElement TypingIn { get; private set; }

        // ---- Layout ----

        public static VisualElement Box(string cls = null, params VisualElement[] children)
        {
            var e = new VisualElement();
            Class(e, cls);
            foreach (var c in children) if (c != null) e.Add(c);
            return e;
        }
        public static VisualElement Row(params VisualElement[] children) => Box("row", children);
        public static VisualElement Col(params VisualElement[] children) => Box("col", children);
        public static VisualElement Gap() { var e = Box("grow"); e.pickingMode = PickingMode.Ignore; return e; }

        public static T Class<T>(T e, string cls) where T : VisualElement
        {
            if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            return e;
        }

        public static Label Text(string text, string cls = null)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore, enableRichText = false };
            l.AddToClassList("t");
            return Class(l, cls);
        }

        public static ScrollView Scroll(string cls = null)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 60 };
            s.AddToClassList("scroll");
            return Class(s, cls);
        }

        /// <summary>Scrolls a rebuilt list back to where the old one was, once it has been laid out.</summary>
        public static void KeepScroll(ScrollView now, Vector2 offset)
        {
            if (offset.y <= 0) return;
            int tries = 0;
            now.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => { if (tries++ < 3) now.scrollOffset = offset; });
        }

        // ---- Buttons ----

        public static VisualElement Btn(string text, string icon, Action click, string cls = null, string tip = null)
        {
            var b = Box("btn");
            if (icon != null) b.Add(new Icon(icon, 16));
            if (!string.IsNullOrEmpty(text)) b.Add(Text(text, icon != null ? "btn-text after-icon" : "btn-text")); else b.AddToClassList("btn-icon");
            Class(b, cls);
            OnClick(b, click);
            if (tip != null) Popups.Tip(b, tip);
            return b;
        }

        public static VisualElement IconBtn(string icon, Action click, string tip = null, string cls = null) => Btn(null, icon, click, cls, tip);

        public static void OnClick(VisualElement e, Action click) => e.AddManipulator(new Clickable(() => { if (e.enabledInHierarchy) click?.Invoke(); }));

        /// <summary>A row of mutually exclusive buttons.</summary>
        public static VisualElement Tabs(IList<string> names, string current, Action<string> pick, string cls = null)
        {
            var row = Box("tabs");
            foreach (var n in names)
            {
                var t = Box("tab" + (n == current ? " on" : ""), Text(n, "tab-text"));
                OnClick(t, () =>
                {
                    foreach (var c in row.Children()) c.RemoveFromClassList("on");
                    t.AddToClassList("on");
                    pick(n);
                });
                row.Add(t);
            }
            return Class(row, cls);
        }

        // ---- Fields ----

        public static VisualElement Field(string label, VisualElement control, string help = null)
        {
            var l = Text(label, "field-label");
            if (!string.IsNullOrEmpty(help)) { l.pickingMode = PickingMode.Position; Popups.Tip(l, help); }
            control.AddToClassList("field-control");
            return Box("field", l, control);
        }

        public static TextField Input(string value, Action<string> change, bool multiline = false, string placeholder = null)
        {
            var f = new TextField { multiline = multiline };
            f.AddToClassList("input");
            if (multiline) { f.AddToClassList("multi"); f.verticalScrollerVisibility = ScrollerVisibility.Auto; }
            f.SetValueWithoutNotify(value ?? "");
            if (!string.IsNullOrEmpty(placeholder)) f.textEdition.placeholder = placeholder;
            f.RegisterValueChangedCallback(e => { e.StopPropagation(); change?.Invoke(e.newValue); });
            f.RegisterCallback<FocusInEvent>(_ => { Typing = true; TypingIn = f; f.AddToClassList("focused"); });
            f.RegisterCallback<FocusOutEvent>(_ => { if (TypingIn == f) { Typing = false; TypingIn = null; } f.RemoveFromClassList("focused"); });
            f.RegisterCallback<DetachFromPanelEvent>(_ => { if (TypingIn == f) { Typing = false; TypingIn = null; } });
            return f;
        }

        public static VisualElement TextRow(string label, string value, Action<string> change, bool multiline = false, string help = null, string placeholder = null)
        {
            var row = Field(label, Input(value, change, multiline, placeholder), help);
            if (multiline) row.AddToClassList("stacked");
            return row;
        }

        static string Show(float f) { var s = f.ToString("0.###", CultureInfo.InvariantCulture); return s == "-0" ? "0" : s; }

        /// <summary>A number box. Drag the little tag sideways to change it, or type.</summary>
        public static VisualElement Number(string tag, float value, Action<float> change, float step = 0.1f, float min = float.MinValue, float max = float.MaxValue, string tagClass = null)
        {
            var box = Box("num");
            var input = Input(Show(value), null);
            float now = value;
            input.RegisterValueChangedCallback(e =>
            {
                if (!Val.IsNum(e.newValue)) return;
                now = Mathf.Clamp(Val.Num(e.newValue), min, max);
                change(now);
            });
            input.RegisterCallback<FocusOutEvent>(_ => input.SetValueWithoutNotify(Show(now)));
            box.userData = (Action<float>)(v => { now = v; if (TypingIn != input) input.SetValueWithoutNotify(Show(v)); });
            if (tag != null)
            {
                var t = Box("num-tag", Text(tag, "num-tag-text"));
                Class(t, tagClass);
                float start = 0, from = 0;
                Drag(t, p => { start = p.x; from = now; }, p =>
                {
                    now = Mathf.Clamp(Mathf.Round((from + (p.x - start) * step * 0.25f) / step) * step, min, max);
                    input.SetValueWithoutNotify(Show(now));
                    change(now);
                });
                box.Add(t);
            }
            box.Add(input);
            return box;
        }

        /// <summary>Updates a control made by <see cref="Number"/> or <see cref="Vector"/> without calling back.</summary>
        public static void Refresh(VisualElement control, float v) => (control.userData as Action<float>)?.Invoke(v);
        public static void Refresh(VisualElement control, Vector3 v) => (control.userData as Action<Vector3>)?.Invoke(v);

        public static VisualElement NumberRow(string label, float value, Action<float> change, float step = 0.1f, float min = float.MinValue, float max = float.MaxValue, string help = null) =>
            Field(label, Number("<>", value, change, step, min, max), help);

        public static VisualElement Vector(Vector3 v, Action<Vector3> change, float step = 0.1f)
        {
            var now = v;
            var x = Number("X", v.x, f => { now.x = f; change(now); }, step, tagClass: "tag-x");
            var y = Number("Y", v.y, f => { now.y = f; change(now); }, step, tagClass: "tag-y");
            var z = Number("Z", v.z, f => { now.z = f; change(now); }, step, tagClass: "tag-z");
            var row = Box("vec", x, y, z);
            row.userData = (Action<Vector3>)(n => { now = n; Refresh(x, n.x); Refresh(y, n.y); Refresh(z, n.z); });
            return row;
        }

        public static VisualElement SliderRow(string label, float value, float min, float max, Action<float> change, float? reset = null, string help = null, float step = 0f)
        {
            float now = value;
            var fill = Box("slider-fill"); var knob = Box("slider-knob"); var track = Box("slider-track", fill, knob);
            fill.pickingMode = knob.pickingMode = PickingMode.Ignore;
            var bar = Box("slider", track);
            VisualElement num = null;
            if (step <= 0) step = max - min > 50 ? 1f : max - min > 8 ? 0.1f : 0.01f;
            void Paint()
            {
                float t = Mathf.InverseLerp(min, max, now), zero = min < 0 && max > 0 ? Mathf.InverseLerp(min, max, 0) : 0;
                fill.style.left = Length.Percent(Mathf.Min(t, zero) * 100); fill.style.width = Length.Percent(Mathf.Abs(t - zero) * 100);
                knob.style.left = Length.Percent(t * 100);
            }
            void Set(float v, bool tell)
            {
                now = Mathf.Clamp(Mathf.Round(v / step) * step, min, max);
                Paint();
                Refresh(num, now);
                if (tell) change(now);
            }
            num = Number(null, value, v => { now = v; Paint(); change(now); }, step, min, max);
            num.AddToClassList("slider-num");
            void At(Vector2 p) { var r = track.worldBound; if (r.width > 1) Set(Mathf.Lerp(min, max, (p.x - r.x) / r.width), true); }
            Drag(bar, At, At);
            if (reset.HasValue) bar.RegisterCallback<PointerDownEvent>(e => { if (e.clickCount == 2) Set(reset.Value, true); });
            Paint();
            var row = Field(label, Box("slider-row", bar, num), help);
            row.userData = (Action<float>)(v => Set(v, false));
            return row;
        }

        public static VisualElement ToggleRow(string label, bool value, Action<bool> change, string help = null)
        {
            var sw = Box("switch" + (value ? " on" : ""), Box("switch-knob"));
            sw[0].pickingMode = PickingMode.Ignore;
            bool now = value;
            OnClick(sw, () => { now = !now; sw.EnableInClassList("on", now); change(now); });
            var row = Field(label, Box("switch-hold", sw), help);
            return row;
        }

        public static VisualElement Dropdown(string value, IList<Opt> options, Action<string> change, string none = "Choose...", Action pickInScene = null)
        {
            string now = value;
            var label = Text("", "drop-text");
            var icon = Box("drop-icon");
            void Paint()
            {
                Opt o = null;
                foreach (var x in options) if (x.value == now) { o = x; break; }
                label.text = o?.label ?? (string.IsNullOrEmpty(now) ? none : "(missing)");
                label.EnableInClassList("dim", o == null);
                icon.Clear();
                if (o?.icon != null) icon.Add(new Icon(o.icon, 14));
                icon.style.display = o?.icon != null ? DisplayStyle.Flex : DisplayStyle.None;
            }
            var box = Box("drop", icon, label, new Icon("down", 12));
            OnClick(box, () => Popups.Menu(box, options, now, v => { now = v; Paint(); change(v); }));
            Paint();
            if (pickInScene == null) return box;
            return Box("drop-row", box, IconBtn("target", pickInScene, "Click it in the scene", "small"));
        }

        public static VisualElement DropRow(string label, string value, IList<Opt> options, Action<string> change, string help = null, string none = "Choose...") =>
            Field(label, Dropdown(value, options, change, none), help);

        public static VisualElement Color(Color value, Action<Color> change, bool alpha = false)
        {
            var now = value;
            var chip = Box("swatch"); var hex = Text(Hex.Of(value), "drop-text");
            chip.style.backgroundColor = value; chip.pickingMode = PickingMode.Ignore;
            var box = Box("drop color", chip, hex);
            OnClick(box, () => Popups.ColorPicker(box, now, alpha, c => { now = c; chip.style.backgroundColor = c; hex.text = Hex.Of(c); change(c); }));
            return box;
        }

        public static VisualElement ColorRow(string label, Color value, Action<Color> change, bool alpha = false, string help = null) => Field(label, Color(value, change, alpha), help);

        /// <summary>A row of colour chips for quick picking.</summary>
        public static VisualElement Swatches(IEnumerable<string> hexes, Action<Color> pick)
        {
            var row = Box("swatches");
            foreach (var h in hexes)
            {
                var c = Hex.Parse(h); var s = Box("swatch pick");
                s.style.backgroundColor = c;
                OnClick(s, () => pick(c));
                row.Add(s);
            }
            return row;
        }

        // ---- Sections ----

        static readonly HashSet<string> closed = new HashSet<string>();

        public static VisualElement Section(string title, string icon, out VisualElement body, bool startClosed = false, params VisualElement[] headerButtons)
        {
            if (startClosed && !closed.Contains("seen:" + title)) { closed.Add(title); }
            closed.Add("seen:" + title);
            var b = Box("section-body");
            var arrow = Box("section-arrow", new Icon("down", 12));
            var head = Box("section-head", arrow, icon != null ? new Icon(icon, 14) : null, Text(title, "section-title"), Gap());
            foreach (var h in headerButtons) head.Add(h);
            void Paint() { bool c = closed.Contains(title); b.style.display = c ? DisplayStyle.None : DisplayStyle.Flex; arrow.EnableInClassList("shut", c); }
            OnClick(head, () => { if (!closed.Remove(title)) closed.Add(title); Paint(); });
            Paint();
            body = b;
            return Box("section", head, b);
        }

        // ---- Pointer dragging ----

        /// <summary>Calls back with panel positions from press to release.</summary>
        public static void Drag(VisualElement e, Action<Vector2> down, Action<Vector2> move, Action up = null)
        {
            bool on = false;
            e.RegisterCallback<PointerDownEvent>(ev =>
            {
                if (ev.button != 0) return;
                on = true; e.CapturePointer(ev.pointerId);
                down?.Invoke(ev.position);
                ev.StopPropagation();
            });
            e.RegisterCallback<PointerMoveEvent>(ev => { if (on && e.HasPointerCapture(ev.pointerId)) move?.Invoke(ev.position); });
            e.RegisterCallback<PointerUpEvent>(ev => { if (!on) return; on = false; e.ReleasePointer(ev.pointerId); up?.Invoke(); });
            e.RegisterCallback<PointerCaptureOutEvent>(_ => on = false);
        }
    }

    /// <summary>Turns pixels into element backgrounds. Pictures are rendered in the background and remembered.</summary>
    public static class Pictures
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, List<VisualElement>> waiting = new Dictionary<string, List<VisualElement>>();
        static readonly List<(string key, System.Threading.Tasks.Task<Color32[]> task, int size)> running = new List<(string, System.Threading.Tasks.Task<Color32[]>, int)>();
        static readonly Queue<(string key, Func<Color32[]> make, int size)> queue = new Queue<(string, Func<Color32[]>, int)>();

        /// <summary>Swapped out by the UI preview tests.</summary>
        public static Action<VisualElement, int, int, Color32[]> Apply = (e, w, h, px) => Show(e, ToTexture(w, h, px));

        static Texture2D ToTexture(int w, int h, Color32[] px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }
        static void Show(VisualElement e, Texture2D t) => e.style.backgroundImage = new StyleBackground(t);

        /// <summary>Shows the picture for a key, rendering it off the main thread the first time.</summary>
        public static void Fill(VisualElement e, string key, int size, Func<Color32[]> make)
        {
            if (cache.TryGetValue(key, out var t) && t != null) { Show(e, t); return; }
            if (waiting.TryGetValue(key, out var list)) { list.Add(e); return; }
            waiting[key] = new List<VisualElement> { e };
            queue.Enqueue((key, make, size));
        }

        /// <summary>Called every frame by the app.</summary>
        public static void Tick()
        {
            for (int i = running.Count - 1; i >= 0; i--)
            {
                var (key, task, size) = running[i];
                if (!task.IsCompleted) continue;
                running.RemoveAt(i);
                waiting.TryGetValue(key, out var list); waiting.Remove(key);
                if (task.IsFaulted) { Debug.LogException(task.Exception); continue; }
                var t = cache[key] = ToTexture(size, size, task.Result);
                if (list != null) foreach (var e in list) Show(e, t);
            }
            while (running.Count < 3 && queue.Count > 0)
            {
                var (key, make, size) = queue.Dequeue();
                running.Add((key, System.Threading.Tasks.Task.Run(make), size));
            }
        }
    }
}
