using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using StoryMaker.UI;

namespace StoryMaker
{
    /// <summary>The coloured handles for moving, turning and resizing. Works out drags in screen space, so thin handles are easy to grab.</summary>
    public sealed class Gizmo
    {
        public enum Part { None, X, Y, Z, XY, YZ, ZX, All, NX, NY, NZ }

        /// <summary>What a drag has done so far, measured from where it began.</summary>
        public struct Drag { public Vector3 move; public Quaternion turn; public Vector3 stretch; public Part part; public string label; }

        sealed class Handle { public Part part; public GameObject go; public Material mat; public Color color; }

        static readonly Color Red = Hex.Parse("#F2545B"), Green = Hex.Parse("#5FD068"), Blue = Hex.Parse("#4C8DFF"), Hot = Hex.Parse("#FFD84D"), White = Hex.Parse("#E9EBF1");
        const float Reach = 1f;                          // handle length before screen scaling
        const int Steps = 48;

        readonly Transform root;
        readonly Dictionary<Tool, List<Handle>> sets = new Dictionary<Tool, List<Handle>>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Tool tool; bool faces;
        Vector3 centre; Quaternion axes = Quaternion.identity; float size = 1f;
        Part hot;
        // Drag
        Part held; Vector3 startCentre, grabPoint, grabDir; Quaternion startAxes; float startAlong, startSize; Vector2 startMouse;

        public bool Dragging => held != Part.None;
        public bool Hovering => hot != Part.None;

        public Gizmo(Transform parent)
        {
            root = new GameObject("Handles") { layer = Looks.HandleLayer }.transform;
            root.SetParent(parent, false);
            var arrow = Keep(Join(Stick(0.12f, 0.78f, 0.016f), Cone(0.78f, 1f, 0.062f)));
            var square = Keep(Square(0.3f, 0.52f)); var ring = Keep(Ring(Reach, 0.014f));
            var knob = Keep(Join(Stick(0.12f, 0.86f, 0.014f), Block(0.92f, 0.062f))); var middle = Keep(Block(0f, 0.085f));

            var move = sets[Tool.Move] = new List<Handle>();
            Axis3(move, arrow, Part.X, Part.Y, Part.Z);
            Add(move, Part.YZ, square, Quaternion.LookRotation(Vector3.right, Vector3.up) * Quaternion.Euler(0, 180, 0), Soft(Red)); Add(move, Part.ZX, square, Quaternion.Euler(90, 0, 0), Soft(Green)); Add(move, Part.XY, square, Quaternion.identity, Soft(Blue));
            var turn = sets[Tool.Rotate] = new List<Handle>();
            Add(turn, Part.X, ring, Quaternion.Euler(0, 0, -90), Red); Add(turn, Part.Y, ring, Quaternion.identity, Green); Add(turn, Part.Z, ring, Quaternion.Euler(90, 0, 0), Blue);
            var scale = sets[Tool.Scale] = new List<Handle>();
            Axis3(scale, knob, Part.X, Part.Y, Part.Z);
            Add(scale, Part.NX, knob, Quaternion.Euler(0, 0, 90), Red); Add(scale, Part.NY, knob, Quaternion.Euler(180, 0, 0), Green); Add(scale, Part.NZ, knob, Quaternion.Euler(-90, 0, 0), Blue);
            Add(scale, Part.All, middle, Quaternion.identity, White);
            Hide();
        }

        static Color Soft(Color c) { c.a = 0.42f; return c; }

        public void Dispose()
        {
            foreach (var s in sets.Values) foreach (var h in s) Object.Destroy(h.mat);
            foreach (var m in meshes) Object.Destroy(m);
            if (root != null) Object.Destroy(root.gameObject);
        }

        // ---- Handle shapes; every one points along +Y ----

        Mesh Keep(MeshData d) { d.uv.Clear(); var m = Looks.ToMesh(d, "Handle"); meshes.Add(m); return m; }
        static MeshData Join(MeshData a, MeshData b) { a.n.AddRange(b.n); return a.Append(b, Vector3.zero); }

        static MeshData Turned(float r0, float y0, float r1, float y1)
        {
            var m = new MeshData(); const int n = 12;
            Vector3 P(int i, float r, float y) { float a = 2f * Mathf.PI * i / n; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
            for (int i = 0; i < n; i++)
            {
                if (r1 > 0f) m.Quad(P(i, r0, y0), P(i, r1, y1), P(i + 1, r1, y1), P(i + 1, r0, y0)); else m.Tri(P(i, r0, y0), new Vector3(0, y1, 0), P(i + 1, r0, y0));
                m.Tri(new Vector3(0, y0, 0), P(i, r0, y0), P(i + 1, r0, y0));
            }
            return m.Outward().Smooth(50);
        }
        static MeshData Stick(float from, float to, float r) => Turned(r, from, r, to);
        static MeshData Cone(float from, float to, float r) => Turned(r, from, 0f, to);
        static MeshData Block(float at, float half) => new MeshData().Box(new Vector3(-half, at - half, -half), new Vector3(half, at + half, half)).Smooth(1);
        static MeshData Square(float from, float to)
        {
            var m = new MeshData();
            Vector3 a = new Vector3(from, from, 0), b = new Vector3(from, to, 0), c = new Vector3(to, to, 0), d = new Vector3(to, from, 0);
            m.Quad(a, b, c, d); m.Quad(d, c, b, a);
            return m.Smooth(1);
        }
        static MeshData Ring(float r, float thick)
        {
            var m = new MeshData(); const int n = 64, k = 6;
            Vector3 P(int i, int j) { float a = 2f * Mathf.PI * i / n, b = 2f * Mathf.PI * j / k, q = r + Mathf.Cos(b) * thick; return new Vector3(Mathf.Cos(a) * q, Mathf.Sin(b) * thick, Mathf.Sin(a) * q); }
            for (int i = 0; i < n; i++) for (int j = 0; j < k; j++) m.Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j));
            return m.Outward().Smooth(180);
        }

        void Axis3(List<Handle> set, Mesh m, Part x, Part y, Part z)
        {
            Add(set, x, m, Quaternion.Euler(0, 0, -90), Red); Add(set, y, m, Quaternion.identity, Green); Add(set, z, m, Quaternion.Euler(90, 0, 0), Blue);
        }

        void Add(List<Handle> set, Part part, Mesh mesh, Quaternion q, Color c)
        {
            var mat = Looks.Flat(c, true, c.a < 1f ? 0f : 0.35f);
            mat.renderQueue = 4000;
            var r = Looks.Attach(root, part.ToString(), mesh, mat, Looks.HandleLayer);
            r.transform.localRotation = q;
            set.Add(new Handle { part = part, go = r.gameObject, mat = mat, color = c });
        }

        // ---- Showing ----

        public void Hide() { if (root.gameObject.activeSelf) root.gameObject.SetActive(false); hot = Part.None; }

        /// <param name="faces">Also show handles on the opposite sides, for resizing one face at a time.</param>
        public void Show(Tool t, Vector3 at, Quaternion rot, Camera cam, bool faces)
        {
            if (t == Tool.Select) { Hide(); return; }
            tool = t; this.faces = faces; centre = at; axes = rot;
            root.gameObject.SetActive(true);
            float far = Vector3.Dot(at - cam.transform.position, cam.transform.forward);
            size = Mathf.Max(0.02f, far) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.24f;
            root.SetPositionAndRotation(at, rot); root.localScale = Vector3.one * size;
            foreach (var s in sets)
                foreach (var h in s.Value)
                {
                    bool back = h.part == Part.NX || h.part == Part.NY || h.part == Part.NZ;
                    h.go.SetActive(s.Key == t && (!back || faces) && (held == Part.None || held == h.part));
                    bool lit = h.part == (held != Part.None ? held : hot);
                    Looks.Recolor(h.mat, lit ? Hot : h.color);
                }
        }

        // ---- Finding the handle under the mouse ----

        static Vector3 Dir(Part p)
        {
            switch (p)
            {
                case Part.X: case Part.YZ: return Vector3.right;
                case Part.Y: case Part.ZX: return Vector3.up;
                case Part.Z: case Part.XY: return Vector3.forward;
                case Part.NX: return Vector3.left;
                case Part.NY: return Vector3.down;
                case Part.NZ: return Vector3.back;
                default: return Vector3.zero;
            }
        }

        Vector2 Px(Camera cam, Vector3 local, out bool front) { var s = cam.WorldToScreenPoint(centre + axes * local * size); front = s.z > 0.01f; return s; }

        public void Hover(Camera cam, Vector2 mouse, bool allowed)
        {
            hot = Part.None;
            if (!allowed || !root.gameObject.activeSelf || !sets.TryGetValue(tool, out var set)) return;
            float best = 11f * Mathf.Max(1f, Screen.height / 1080f);
            foreach (var h in set)
            {
                if (!h.go.activeSelf) continue;
                float d = float.MaxValue; bool ok;
                if (tool == Tool.Rotate)
                {
                    var q = h.go.transform.localRotation;
                    for (int i = 0; i < Steps; i++)
                    {
                        float a = 2f * Mathf.PI * i / Steps, b = 2f * Mathf.PI * (i + 1) / Steps;
                        var p0 = Px(cam, q * new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), out ok); if (!ok) continue;
                        var p1 = Px(cam, q * new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), out ok); if (!ok) continue;
                        d = Mathf.Min(d, GizmoMath.ToSegment(mouse, p0, p1));
                    }
                }
                else if (h.part == Part.All) { var c = Px(cam, Vector3.zero, out ok); if (ok) d = Mathf.Max(0f, (mouse - c).magnitude - 6f); }
                else if (h.part == Part.XY || h.part == Part.YZ || h.part == Part.ZX)
                {
                    var ray = cam.ScreenPointToRay(mouse); var n = axes * Dir(h.part);
                    if (GizmoMath.OnPlane(ray.origin, ray.direction, centre, n, out var hit))
                    {
                        var l = Quaternion.Inverse(h.go.transform.rotation) * (hit - centre) / size;
                        if (l.x > 0.27f && l.x < 0.55f && l.y > 0.27f && l.y < 0.55f) d = 0.5f;
                    }
                }
                else
                {
                    var a = Px(cam, Dir(h.part) * 0.14f, out ok); if (!ok) continue;
                    var b = Px(cam, Dir(h.part) * Reach, out ok); if (!ok) continue;
                    // A handle pointing straight at the camera can't be dragged sensibly.
                    if ((a - b).magnitude < 9f) continue;
                    d = GizmoMath.ToSegment(mouse, a, b);
                }
                if (d < best) { best = d; hot = h.part; }
            }
        }

        // ---- Dragging ----

        public bool Begin(Camera cam, Vector2 mouse)
        {
            if (hot == Part.None) return false;
            held = hot; startCentre = centre; startAxes = axes; startSize = size; startMouse = mouse;
            var ray = cam.ScreenPointToRay(mouse); var axis = startAxes * Dir(held);
            startAlong = GizmoMath.AlongAxis(ray.origin, ray.direction, startCentre, axis);
            grabPoint = startCentre;
            if (GizmoMath.OnPlane(ray.origin, ray.direction, startCentre, axis, out var hit)) grabPoint = hit;
            grabDir = (grabPoint - startCentre).normalized;
            return true;
        }

        public void End() => held = Part.None;

        /// <param name="grid">Metres to snap to, 0 = free.</param>
        /// <param name="extent">Size of the object along each axis, so resizing can snap to real sizes.</param>
        public Drag Pull(Camera cam, Vector2 mouse, float grid, float angle, Vector3 extent)
        {
            var r = new Drag { part = held, turn = Quaternion.identity, stretch = Vector3.one, label = "" };
            var ray = cam.ScreenPointToRay(mouse); var dir = Dir(held); var axis = startAxes * dir;
            if (tool == Tool.Move)
            {
                if (held == Part.X || held == Part.Y || held == Part.Z)
                {
                    float d = GizmoMath.Snap(GizmoMath.AlongAxis(ray.origin, ray.direction, startCentre, axis) - startAlong, grid);
                    r.move = axis * Mathf.Clamp(d, -500f, 500f); r.label = Val.Str(Mathf.Round(d * 100f) / 100f) + " m";
                }
                else if (GizmoMath.OnPlane(ray.origin, ray.direction, startCentre, axis, out var hit))
                {
                    var l = GizmoMath.Snap(Quaternion.Inverse(startAxes) * (hit - grabPoint), grid);
                    l -= dir * Vector3.Dot(l, dir);
                    r.move = Vector3.ClampMagnitude(startAxes * l, 500f); r.label = Val.Str(Mathf.Round(r.move.magnitude * 100f) / 100f) + " m";
                }
            }
            else if (tool == Tool.Rotate)
            {
                float a;
                if (Mathf.Abs(Vector3.Dot(ray.direction, axis)) > 0.12f && GizmoMath.OnPlane(ray.origin, ray.direction, startCentre, axis, out var hit)) a = GizmoMath.Angle(grabDir, hit - startCentre, axis);
                else
                {
                    // Seen edge-on, so use how far the mouse has slid along the ring instead.
                    var tangent = (Vector2)(cam.WorldToScreenPoint(startCentre + Vector3.Cross(axis, grabDir) * startSize) - cam.WorldToScreenPoint(startCentre));
                    a = Vector2.Dot(mouse - startMouse, tangent.normalized) / Mathf.Max(20f, tangent.magnitude) * Mathf.Rad2Deg;
                }
                a = GizmoMath.Snap(a, angle);
                r.turn = GizmoMath.AngleAxis(a, axis); r.label = Val.Str(Mathf.Round(a * 10f) / 10f) + "°";
            }
            else if (held == Part.All)
            {
                float k = Mathf.Exp((mouse.x - startMouse.x + mouse.y - startMouse.y) * 0.006f * 1080f / Mathf.Max(200f, Screen.height));
                if (grid > 0f) k = Mathf.Max(0.1f, GizmoMath.Snap(k, 0.1f));
                r.stretch = Vector3.one * k; r.label = Mathf.Round(k * 100f) + "%";
            }
            else
            {
                int i = held == Part.X || held == Part.NX ? 0 : held == Part.Y || held == Part.NY ? 1 : 2;
                float grow = GizmoMath.AlongAxis(ray.origin, ray.direction, startCentre, axis) - startAlong, was = Mathf.Max(0.001f, extent[i]);
                // With faces the grabbed side moves by exactly this much; otherwise dragging the length of the handle doubles the size.
                float now = faces ? was + grow : was * Mathf.Max(0.02f, 1f + grow / startSize);
                now = Mathf.Clamp(grid > 0f ? Mathf.Max(Mathf.Min(grid, was), GizmoMath.Snap(now, Mathf.Min(grid, 0.25f))) : now, 0.01f, 1000f);
                r.stretch[i] = now / was; r.label = Val.Str(Mathf.Round(now * 100f) / 100f) + " m";
            }
            return r;
        }
    }
}
