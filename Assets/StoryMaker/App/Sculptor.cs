using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using StoryMaker.UI;

namespace StoryMaker
{
    /// <summary>Shapes and paints the land with the mouse, taking everything that stands on it along.</summary>
    public sealed class Sculptor
    {
        readonly EditorModel model; readonly World world; readonly Camera cam; readonly LandBrush brush; readonly EditorView.LineSet ring;

        bool working, moved, drawn; Vector3 last, first; Patch dirty; Footing feet;

        public Sculptor(EditorModel model, World world, Camera cam, LandBrush brush, Transform extras) { this.model = model; this.world = world; this.cam = cam; this.brush = brush; ring = new EditorView.LineSet(extras); }
        public void Dispose() => ring.Dispose();

        LandView View => world.around.Land;
        Land Land => View.land;
        /// <summary>The mouse button is down and the ground is changing.</summary>
        public bool Working => working;

        // ---- With the mouse ----

        /// <param name="free">The mouse isn't busy turning the camera or over a panel.</param>
        public void Tick(Vector2 mouse, bool free, float dt)
        {
            if (!brush.on || View == null) { if (drawn) { ring.Clear(Color.white); ring.Done(); drawn = false; } return; }
            var ray = cam.ScreenPointToRay(mouse); var at = Vector3.zero;
            bool hit = free && Land.Hit(ray.origin, ray.direction, 800f, out at);
            if (hit && !working && Keys.MouseDown(0) && !Keys.Alt) Begin(at);
            if (working)
            {
                if (Keys.Down(Key.Escape)) Cancel();
                else if (!Keys.MouseHeld(0)) Finish();
                else if (hit) { Work(at, Mathf.Min(dt, 0.05f)); at.y = Land.Height(at.x, at.z); }
            }
            Ring(hit, at);
        }

        void Begin(Vector3 at)
        {
            model.Flush();
            working = true; moved = false; first = last = at; dirty = Patch.None;
            feet = brush.carry && brush.tool != LandTool.Paint ? new Footing(Land, model.scene.objects) : null;
        }

        LandTool Now => Keys.Ctrl ? LandTool.Smooth : !Keys.Shift ? brush.tool : brush.tool == LandTool.Raise ? LandTool.Lower : brush.tool == LandTool.Lower ? LandTool.Raise : brush.tool == LandTool.Roughen ? LandTool.Smooth : brush.tool;

        void Work(Vector3 to, float dt)
        {
            // Both ends of a slope are chosen before anything happens.
            if (brush.tool == LandTool.Ramp) { last = to; return; }
            var tool = Now; float reach = brush.reach, s = brush.strength, speed = s * (1f + reach * 0.35f); Patch up = Patch.None, paint = Patch.None;
            int steps = tool == LandTool.Smooth ? 1 : Mathf.Clamp(Mathf.CeilToInt(new Vector2(to.x - last.x, to.z - last.z).magnitude / (reach * 0.35f)), 1, 12);
            for (int i = 1; i <= steps; i++)
            {
                var p = Vector3.Lerp(last, to, (float)i / steps); float d = dt / steps;
                switch (tool)
                {
                    case LandTool.Raise: up = up.With(Land.Raise(p.x, p.z, reach, speed * d)); break;
                    case LandTool.Lower: up = up.With(Land.Raise(p.x, p.z, reach, -speed * d)); break;
                    case LandTool.Smooth: up = up.With(Land.Smooth(p.x, p.z, reach, 1f - Mathf.Exp(-d * s * 16f))); break;
                    case LandTool.Flatten: up = up.With(Land.Flatten(p.x, p.z, reach, first.y, 1f - Mathf.Exp(-d * s * 12f))); break;
                    case LandTool.Roughen: up = up.With(Land.Roughen(p.x, p.z, reach, speed * d)); break;
                    case LandTool.Paint: paint = paint.With(Land.Paint(Keys.Shift ? -1 : Mathf.Min(brush.paint, Land.paints.Count - 1), p.x, p.z, reach, d * s * 9f)); break;
                }
            }
            last = to; dirty = dirty.With(up);
            View.Changed(up, paint, false);
            if (up.Any) Carry();
        }

        void Carry()
        {
            if (feet == null) return;
            foreach (var o in feet.Follow(Land)) { moved = true; world.Get(o.id)?.Place(); }
        }

        void Finish()
        {
            if (!working) return;
            if (brush.tool == LandTool.Ramp && (last - first).magnitude > 0.5f) { dirty = Land.Ramp(first, last, brush.reach); Carry(); }
            working = false;
            View.Changed(dirty, Patch.None, true);
            Keep("land", moved);
        }

        void Cancel()
        {
            if (!working) return;
            working = false; View.Revert();
            feet?.Restore(); foreach (var o in model.scene.objects) if (moved) world.Get(o.id)?.Place();
        }

        /// <summary>Ends what is going on, keeping it.</summary>
        public void Stop() { if (working && View != null) Finish(); working = false; }

        void Keep(string key, bool objects) { View.Store(); model.Touch(key, objects ? Change.Structure : Change.Value); model.Flush(); }

        // ---- All at once ----

        /// <summary>Gives the scene hills if it has none.</summary>
        public void Ready()
        {
            var env = model.scene.env; if (env.terrain != null && env.ground) return;
            model.Edit("add land", () => { env.ground = true; env.groundSize = Mathf.Clamp(env.groundSize, 10f, 400f); env.terrain = env.terrain ?? TerrainDef.New(); }, Change.Structure);
        }

        public void Make(string kind)
        {
            Ready(); Stop(); model.Flush();
            var objects = model.scene.objects; feet = new Footing(Land, objects);
            var made = Land.Make(model.scene.env, kind, Random.Range(0, 10000));
            if (brush.carry) feet.Follow(made);
            if (brush.level) Level(made, objects, objects.FindAll(o => string.IsNullOrEmpty(o.parent)), false);
            made.Store(model.scene.env); model.Touch("make land", Change.Structure); model.Flush();
        }

        /// <summary>Flat ground under some things; what stands next to them follows.</summary>
        Patch Level(Land land, List<SceneObject> all, List<SceneObject> what, bool anyway)
        {
            var beside = new Footing(land, model.scene.objects); var p = Patch.None;
            foreach (var o in what) if (anyway || Mathf.Abs(o.pos.y - land.Height(o.pos.x, o.pos.z)) < 1f) p = p.With(Footing.Level(land, all, o, anyway));
            if (p.Any && brush.carry) beside.Follow(land);
            return p;
        }

        public void LevelSelected()
        {
            if (View == null) return;
            Stop(); model.Flush();
            var p = Level(Land, model.scene.objects, model.SelectedRoots(), true);
            if (!p.Any) { Popups.Toast("The ground is already level there.", "hills"); return; }
            View.Changed(p, Patch.None, true); Keep("level land", true);
        }

        /// <summary>Fits something that is about to be added to the ground it was put on.</summary>
        public void Welcome(List<SceneObject> added)
        {
            if (View == null) return;
            var root = added[0]; if (!Land.Over(root.pos.x, root.pos.z) || Mathf.Abs(root.pos.y - Land.Height(root.pos.x, root.pos.z)) > 1f) return;
            if (Footing.Settle(Land, added, root) || !brush.level) return;
            var p = Level(Land, added, new List<SceneObject> { root }, false); if (!p.Any) return;
            View.Changed(p, Patch.None, true); View.Store();
            Popups.Toast("The ground is level under it now", "hills");
        }

        // ---- What the brush will touch ----

        static readonly Color[] colors = { Hex.Parse("#9BE58C"), Hex.Parse("#FF9F7A"), Hex.Parse("#7FD8FF"), Hex.Parse("#FFE08A"), Hex.Parse("#C9B6FF"), Hex.Parse("#FFC24B") };

        void Ring(bool on, Vector3 at)
        {
            var tool = working && brush.tool == LandTool.Ramp ? LandTool.Ramp : Now; var paints = model.scene.env.terrain.paints;
            ring.Clear(tool != LandTool.Paint ? colors[(int)tool] : Keys.Shift || brush.paint < 0 || brush.paint >= paints.Count ? model.scene.env.groundColor : paints[brush.paint].color);
            drawn = true;
            if (on)
            {
                Around(at, brush.reach); Around(at, brush.reach * 0.5f);
                if (tool == LandTool.Ramp && working)
                {
                    Around(first, brush.reach); var side = Vector3.Cross(Vector3.up, at - first); side.y = 0f; side = side.normalized * brush.reach;
                    foreach (var o in new[] { -side, Vector3.zero, side }) ring.Line(first + o, at + o);
                }
            }
            ring.Done();
        }

        void Around(Vector3 c, float r)
        {
            const int k = 56; var was = Vector3.zero;
            for (int i = 0; i <= k; i++)
            {
                float a = 2f * Mathf.PI * i / k; var p = new Vector3(c.x + Mathf.Sin(a) * r, 0, c.z + Mathf.Cos(a) * r); p.y = Land.Height(p.x, p.z) + 0.05f;
                if (i > 0 && Land.Over(p.x, p.z) && Land.Over(was.x, was.z)) ring.Line(was, p);
                was = p;
            }
        }
    }
}
