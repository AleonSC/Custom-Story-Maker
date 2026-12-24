using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using StoryMaker.UI;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>The 3D side of the editor: flying around, clicking things, dragging handles and placing new objects.</summary>
    public sealed class EditorView : IEditorHost
    {
        public readonly EditorModel model;
        public readonly World world;
        public readonly EditorScreen screen;
        public EditorTools Tools { get; } = new EditorTools();

        // Filled in by the app
        public Action<PlaySession.Options> play;
        public Action exit;
        public Action<string> openCharacter;

        readonly Camera cam, pip;
        readonly Transform extras;
        readonly Gizmo gizmo;
        readonly Sculptor sculptor;
        readonly VisualElement overlay, box, frame;
        readonly Label dragLabel;

        // Camera
        Vector3 at = new Vector3(0, 6, -12), pivot; float yaw, pitch = 24f, flySpeed = 6f, flying;
        Vector3 glideTo; Quaternion glideRot; float glide = 1f; Vector3 glideFrom; Quaternion glideFromRot;
        enum Nav { None, Look, Pan, Orbit }
        Nav nav;
        string through;                                          // looking through this camera object
        float watching = -1f;                                    // how far into its recorded move, or negative when it stands still
        (Vector3 at, float yaw, float pitch) backTo;
        ObjectView shown; string shownPath; float shownTime;     // a prop showing its recorded move

        public EditorView(EditorModel model, Camera cam, VisualElement uiRoot)
        {
            this.model = model; this.cam = cam;
            world = new World(true, false);
            world.Load(model.story, model.scene);
            extras = new GameObject("Editor helpers").transform;
            gizmo = new Gizmo(extras);
            sculptor = new Sculptor(model, world, cam, Tools.land, extras);
            pip = new GameObject("Preview camera").AddComponent<Camera>();
            pip.transform.SetParent(extras, false); pip.enabled = false; pip.depth = cam.depth + 1; pip.cullingMask = ~(1 << Looks.HandleLayer | 1 << Looks.TriggerLayer);

            overlay = Ui.Box("overlay"); overlay.pickingMode = PickingMode.Ignore;
            box = Ui.Box("box-select"); box.pickingMode = PickingMode.Ignore;
            dragLabel = Ui.Text("", "drag-label"); dragLabel.pickingMode = PickingMode.Ignore;
            frame = Ui.Box("pip"); frame.pickingMode = PickingMode.Ignore;
            uiRoot.Add(overlay);
            overlay.Add(box); overlay.Add(dragLabel); overlay.Add(frame);
            Show(box, false); Show(dragLabel, false); Show(frame, false);
            screen = new EditorScreen(model, this);
            uiRoot.Add(screen.root);

            model.Changed += OnChanged;
            Tools.Changed += OnTools;
            StartCamera();
        }

        public void Dispose()
        {
            CancelModes();
            model.Changed -= OnChanged; Tools.Changed -= OnTools;
            screen.Dispose(); screen.root.RemoveFromHierarchy(); overlay.RemoveFromHierarchy();
            ClearOutlines(); gizmo.Dispose(); links?.Dispose(); sculptor.Dispose();
            world.Dispose();
            if (extras != null) Object.Destroy(extras.gameObject);
        }

        /// <summary>Steps aside while the character creator or a test run is on screen.</summary>
        public void Pause(bool on)
        {
            if (on) CancelModes();
            away = on;
            world.root.gameObject.SetActive(!on); extras.gameObject.SetActive(!on);
            Show(screen.root, !on); Show(overlay, !on);
            if (on) return;
            world.around.Claim();
            Reload();
            outlineKey = null; helpersStale = true;
            screen.SetHint(null);
        }
        bool away;

        void Reload()
        {
            bool other = world.scene == null || world.scene.id != model.scene.id;
            world.Load(model.story, model.scene);
            if (other) StartCamera();
        }

        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        void OnChanged(Change c)
        {
            if (away) return;                                         // caught up with when we come back
            StopShowing();
            if (c == Change.Reload) { CancelModes(); Reload(); }
            // Clicking something in the list is a way out as well.
            if (Tools.land.on && (model.selection.Count > 0 || !model.scene.env.ground || model.scene.env.terrain == null)) ((IEditorHost)this).ShapeLand(false);
            if (c == Change.Structure) world.SyncAll();
            else if (c == Change.Value) world.Sync(model.WithChildren(model.SelectedRoots()));
            if (c != Change.Value) { outlineKey = null; helpersStale = true; }
        }

        void OnTools()
        {
            if (world.showHelpers != Tools.showHelpers) { world.ShowHelpers(Tools.showHelpers); helpersStale = true; }
            if (world.roofsOff != Tools.seeInside) { world.HideRoofs(Tools.seeInside); outlineKey = null; helpersStale = true; }
        }

        // ---- The app's side of things ----

        void IEditorHost.Play(bool fromHere)
        {
            var o = new PlaySession.Options { testing = true, sceneId = fromHere ? model.scene.id : null };
            if (fromHere) StartNear(o, null);
            Run(o);
        }

        void IEditorHost.TestTrigger(string id)
        {
            var o = new PlaySession.Options { testing = true, sceneId = model.scene.id, trigger = id };
            var v = world.Get(id);
            // Stand next to the area rather than wherever the story starts.
            if (v != null) StartNear(o, v);
            Run(o);
        }

        void StartNear(PlaySession.Options o, ObjectView v)
        {
            if (v != null && v.data.trigger != null && v.data.trigger.HasArea)
            {
                o.at = v.t.position; o.yaw = v.t.eulerAngles.y;
                return;
            }
            if (v != null) return;
            var p = at + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 2f;
            o.at = Physics.Raycast(at, Forward, out var hit, 60f, Looks.SolidMask) && hit.normal.y > 0.6f ? hit.point : Navigator.Ground(p, out var y, 0.5f, 60f) ? new Vector3(p.x, y, p.z) : (Vector3?)null;
            o.yaw = yaw;
        }

        void Run(PlaySession.Options o) { CancelModes(); Panel.StopTyping(); model.Flush(); ((IEditorHost)this).Save(true); play(o); }

        public void Save(bool quiet)
        {
            model.Flush();
            try { StoryStore.Save(model.story); model.unsaved = false; if (!quiet) Popups.Toast("Saved", "save"); }
            catch (Exception e) { Debug.LogException(e); Popups.Toast("Couldn't save: " + e.Message, "warn"); }
        }

        void IEditorHost.ExitToMenu() { CancelModes(); Save(true); exit(); }
        void IEditorHost.OpenCharacter(string id) { CancelModes(); openCharacter(id); }
        void IEditorHost.PreviewSound(string sound) { AudioBank.StopSounds(); AudioBank.Play(sound, 0.8f); }
        List<string> IEditorHost.CustomSounds() => StoryStore.Sounds();
        void IEditorHost.OpenSoundFolder() => Application.OpenURL(new Uri(StoryStore.SoundFolder).AbsoluteUri);

        void IEditorHost.ShapeLand(bool on)
        {
            if (on == Tools.land.on) return;
            CancelModes();
            if (on) { model.Select(null); sculptor.Ready(); }
            Tools.land.on = on;
            screen.SetHint(LandHint); Tools.Notify();
        }
        void IEditorHost.MakeLand(string kind) => sculptor.Make(kind);
        void IEditorHost.LevelLand() => sculptor.LevelSelected();
        string LandHint => Tools.land.on ? "Drag to shape the ground · Shift for the opposite · Ctrl to smooth · [ and ] for size · Alt or right-drag to look · Esc when done" : null;

        public bool Busy => sculptor.Working || gizmo.Dragging || nav != Nav.None || ghost != null || boxing;

        // ---- Camera ----

        Quaternion Facing => Quaternion.Euler(pitch, yaw, 0);
        Vector3 Forward => Facing * Vector3.forward;

        void StartCamera()
        {
            var start = model.scene.objects.Find(o => o.marker != null && o.marker.playerStart);
            var v = start != null ? world.Get(start.id) : null;
            pivot = v != null ? v.t.position + Vector3.up : Vector3.up;
            yaw = v != null ? v.t.eulerAngles.y + 20f : 20f; pitch = 22f;
            float back = 10f;
            // A scene that is one furnished building opens from above and in front, showing all of it but not what is far away.
            var near = model.scene.objects.FindAll(o => { var x = world.Get(o.id); return x != null && o.kind != ObjKind.Group && (x.t.position - pivot).magnitude < 40f; }).ConvertAll(o => o.id);
            if (Tools.seeInside && model.scene.objects.Exists(o => o.kind == ObjKind.Group && string.IsNullOrEmpty(o.parent) && SetPieces.IsRoof(o)) && Extent(near, out var all))
            {
                pivot = all.center; yaw = 205f; pitch = 52f; back = Mathf.Clamp(all.extents.magnitude * 2f, 10f, 60f);
            }
            at = pivot - Forward * back; glide = 1f; through = null;
            if (world.around.Land != null) at.y = Mathf.Max(at.y, world.around.Height(at) + 1.5f);
        }

        /// <summary>Moves the view so the selection (or the whole scene) fills it.</summary>
        public void Frame()
        {
            if (!Extent(model.selection.Count > 0 ? model.selection : model.scene.objects.ConvertAll(o => o.id), out var b)) return;
            LeaveCamera(false);
            pivot = b.center;
            float far = Mathf.Clamp(b.extents.magnitude * 2.3f, 0.35f, 120f);
            Glide(b.center - Forward * far, Facing);
        }

        /// <summary>The box around some objects, leaving out what is switched off.</summary>
        bool Extent(IEnumerable<string> ids, out Bounds b)
        {
            b = new Bounds(); bool any = false;
            foreach (var id in ids)
            {
                var v = world.Get(id); if (v == null) continue;
                if (!v.Bounds(out var x)) { if (!v.go.activeInHierarchy) continue; x = new Bounds(v.t.position, Vector3.one); }
                if (!any) { b = x; any = true; } else b.Encapsulate(x);
            }
            return any;
        }

        void Glide(Vector3 to, Quaternion rot) { glideFrom = at; glideFromRot = Facing; glideTo = to; glideRot = rot; glide = 0f; }

        void Look(float dt, bool over)
        {
            var mouse = Keys.PointerDelta;
            if (nav == Nav.None && !over && !gizmo.Dragging && !boxing && !sculptor.Working)
            {
                if (Keys.MouseDown(1)) { nav = Nav.Look; flying = 0f; }
                else if (Keys.MouseDown(2)) nav = Nav.Pan;
                else if (Keys.Alt && Keys.MouseDown(0)) nav = Nav.Orbit;
                if (nav != Nav.None) { glide = 1f; Panel.StopTyping(); Popups.CloseAll(); if (nav != Nav.Look || through != null) LeaveCamera(false); }
            }
            float dist = Mathf.Max(1f, Vector3.Distance(at, pivot));
            switch (nav)
            {
                case Nav.Look:
                    if (!Keys.MouseHeld(1)) { nav = Nav.None; break; }
                    yaw += mouse.x * 0.16f; pitch = Mathf.Clamp(pitch - mouse.y * 0.16f, -89f, 89f);
                    flySpeed = Mathf.Clamp(flySpeed * Mathf.Exp(Keys.Scroll * 0.15f), 0.5f, 60f);
                    var stick = Keys.Move; float up = (Keys.Held(Key.E) ? 1 : 0) - (Keys.Held(Key.Q) ? 1 : 0);
                    var dir = Facing * new Vector3(stick.x, 0, stick.y) + Vector3.up * up;
                    flying = dir == Vector3.zero ? 0f : Mathf.Min(1f, flying + dt * 3f);
                    at += dir * (flySpeed * (Keys.Shift ? 3f : 1f) * (0.35f + 0.65f * flying) * dt);
                    pivot = at + Forward * dist;
                    break;
                case Nav.Pan:
                    if (!Keys.MouseHeld(2)) { nav = Nav.None; break; }
                    var slide = Facing * new Vector3(-mouse.x, -mouse.y, 0) * (2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Screen.height);
                    at += slide; pivot += slide;
                    break;
                case Nav.Orbit:
                    if (!Keys.MouseHeld(0)) { nav = Nav.None; break; }
                    yaw += mouse.x * 0.3f; pitch = Mathf.Clamp(pitch - mouse.y * 0.3f, -89f, 89f);
                    at = pivot - Forward * dist;
                    break;
                default:
                    if (over || Mathf.Abs(Keys.Scroll) < 0.01f) break;
                    glide = 1f; LeaveCamera(false);
                    var ray = cam.ScreenPointToRay(Keys.Pointer);
                    float depth = Physics.Raycast(ray, out var hit, 200f, Looks.SolidMask | 1 << Looks.PeopleLayer) ? hit.distance : dist;
                    at += ray.direction * (Mathf.Clamp(depth, 0.4f, 60f) * 0.13f * Keys.Scroll);
                    pivot = at + Forward * Mathf.Clamp(depth, 1.5f, 40f);
                    break;
            }
            if (glide < 1f)
            {
                glide = Mathf.Min(1f, glide + dt * 3.5f);
                float k = Mathf.SmoothStep(0f, 1f, glide);
                at = Vector3.Lerp(glideFrom, glideTo, k);
                var e = Quaternion.Slerp(glideFromRot, glideRot, k).eulerAngles;
                yaw = e.y; pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, e.x), -89f, 89f);
            }
            cam.transform.SetPositionAndRotation(at, Facing); cam.fieldOfView = 60f;
            if (through != null)
            {
                var v = world.Get(through);
                if (v == null) LeaveCamera(false);
                else if (watching >= 0f && v.data.camera?.move != null)
                {
                    CameraOperator.At(CameraMoves.At(v.data.camera.move, watching), v.t, v.data.camera.fov, out var p, out var r, out var f);
                    cam.transform.SetPositionAndRotation(p, r); cam.fieldOfView = f;
                    if ((watching += dt) > v.data.camera.move.seconds + 0.6f) LeaveCamera(true);
                }
                else { cam.transform.SetPositionAndRotation(v.t.position, v.t.rotation); cam.fieldOfView = v.data.camera != null ? v.data.camera.fov : 50f; }
            }
        }

        public void LookThrough(string id)
        {
            var v = world.Get(id); if (v == null) return;
            if (through == null) backTo = (at, yaw, pitch);
            through = id; glide = 1f; watching = -1f;
            at = v.t.position; yaw = v.t.eulerAngles.y; pitch = Mathf.DeltaAngle(0f, v.t.eulerAngles.x); pivot = at + Forward * 4f;
            screen.SetHint("Looking through " + v.data.name + " · Esc to go back");
        }

        void LeaveCamera(bool back)
        {
            if (through == null) return;
            through = null; screen.SetHint(null);
            if (back) { (at, yaw, pitch) = backTo; pivot = at + Forward * 8f; }
        }

        public void AimFromView(string id)
        {
            var o = model.scene.Find(id); if (o == null) return;
            var x = new Xf { pos = at, rot = Facing, scale = Vector3.one };
            model.Edit("aim camera", () => SetWorld(o, x, true), Change.Structure);
            Popups.Toast(o.name + " now sees what you see", "camera");
        }

        // ---- Recorded camera moves ----

        public void WatchMove(string id, string path = null)
        {
            StopShowing();
            var v = world.Get(id); if (v == null) return;
            if (v.data.camera == null)
            {
                if (v.data.Path(path) == null) return;
                LeaveCamera(true);
                shown = v; shownPath = path; shownTime = 0f;
            }
            else { LookThrough(id); watching = 0f; }
            screen.SetHint("Playing the move of " + v.data.name + " · Esc to stop");
        }

        void Showing(float dt)
        {
            if (shown == null) return;
            var path = shown.go != null ? shown.data.Path(shownPath) : null;
            if (path == null || (shownTime += dt) > path.move.seconds + 0.6f) { StopShowing(); return; }
            shown.Show(path, shownTime, dt);
        }

        void StopShowing()
        {
            if (shown == null) return;
            if (shown.go != null) shown.Show(null, 0f, 0f);
            shown = null; screen.SetHint(null);
        }

        public void RecordMove(string id, bool fly = true, string path = null)
        {
            if (model.scene.Find(id)?.camera != null) Record(id, new PlaySession.Options());
            else RecordProp(id, fly, path, new PlaySession.Options());
        }

        public void RecordMove(string triggerId, StoryAction step, bool fly = true)
        {
            if (step.type == "path")
            {
                var from = new PlaySession.Options { trigger = triggerId };
                StartNear(from, world.Get(triggerId));
                RecordProp(step.Str("what"), fly, model.scene.Find(step.Str("what"))?.Path(step.Str("path"))?.id, from, step);
                return;
            }
            var id = step.Str("camera");
            if (model.scene.Find(id)?.camera == null)
            {
                // No camera yet, so one is put where the author is looking from.
                var o = new SceneObject { kind = ObjKind.Camera, name = model.FreeName("Camera"), camera = new CameraDef() };
                new Xf { pos = at, rot = Facing, scale = Vector3.one }.ApplyTo(o);
                id = o.id;
                model.Edit("new camera", () => { model.scene.objects.Add(o); step.args["camera"] = o.id; }, Change.Structure);
            }
            var options = new PlaySession.Options { trigger = triggerId };
            StartNear(options, world.Get(triggerId));
            Record(id, options, step.id);
        }

        void Record(string id, PlaySession.Options o, string step = null)
        {
            o.testing = true; o.sceneId = model.scene.id;
            o.film = new FilmJob { target = id, step = step, done = take => KeepTake(id, take) };
            Run(o);
        }

        /// <param name="replace">The recording to do again, or null for one more.</param>
        void RecordProp(string id, bool fly, string replace, PlaySession.Options o, StoryAction step = null)
        {
            var prop = model.scene.Find(id); if (!PropMoves.CanRecord(prop)) return;
            o.testing = true; o.sceneId = model.scene.id;
            // With other recordings around it has to stay where it is, because they start from there too.
            bool only = prop.paths == null || prop.paths.TrueForAll(p => p.id == replace);
            o.film = new FilmJob { target = id, step = step?.id, fly = fly, settle = only, done = take => KeepMove(id, take, replace, step) };
            Run(o);
        }

        void KeepMove(string id, Take take, string replace, StoryAction step)
        {
            var o = model.scene.Find(id); if (o == null) return;
            var p = replace != null ? o.Path(replace) : null;
            model.Edit("record movement", () =>
            {
                o.pos = take.pos; o.rot = take.rot;
                if (p == null)
                {
                    o.paths = o.paths ?? new List<PathDef>();
                    p = new PathDef();
                    for (int n = 1; o.paths.Exists(x => x.name == p.name); n++) p.name = "Move " + n;
                    // Something that was driven round and back to where it started is most likely meant to keep going.
                    if (step == null && PropMoves.Alone(o) == null && CameraMoves.Joined(take.move)) p.alone = PropMoves.Loop;
                    o.paths.Add(p);
                }
                p.move = take.move; p.start = Mathf.Min(p.start, take.move.seconds);
                if (step != null) step.args["path"] = p.id;
            }, Change.Structure);
            Popups.Toast(p.name + " saved on " + o.name + (p.alone != "" ? ". It plays by itself." : ""), "film");
        }

        void KeepTake(string id, Take take)
        {
            var o = model.scene.Find(id); if (o?.camera == null) return;
            model.Edit("record camera", () => { o.pos = take.pos; o.rot = take.rot; o.camera.fov = take.fov; o.camera.move = take.move; }, Change.Structure);
            Popups.Toast("Movement saved on " + o.name, "camera");
        }

        void SetWorld(SceneObject o, Xf w, bool keepScale)
        {
            var p = model.scene.Find(o.parent); var scale = o.scale;
            (p != null ? Xf.World(model.scene.objects, p).ToLocal(w) : w).ApplyTo(o);
            if (keepScale) o.scale = scale;
        }

        // ---- Every frame ----

        public void Tick(float dt)
        {
            var mouse = Keys.Pointer;
            bool over = Panel.Covers(mouse) || Popups.AnyOpen;
            if ((Keys.MouseDown(0) || Keys.MouseDown(1)) && !over) Panel.StopTyping();
            Look(dt, over);
            Showing(dt);
            Physics.SyncTransforms();
            if (ghost != null) Placing(mouse, over);
            else if (picking != null) Picking(mouse, over);
            else if (Tools.land.on) { }
            else Selecting(mouse, over);
            if (!Ui.Typing) Shortcuts(over);
            Handles(mouse, over);
            sculptor.Tick(mouse, !over && nav == Nav.None && through == null && ghost == null && picking == null, dt);
            world.Tick(dt, cam.transform.position);
            ghost?.Tick(dt, cam.transform.position);
            Outlines(); Links(); Helpers(); Preview();
            screen.Tick(dt); EditorScreen.Shift = Keys.Shift || Keys.Ctrl;
        }

        // ---- Finding what is under the mouse ----

        SceneObject Under(Vector2 mouse)
        {
            foreach (var h in helpers)
                if (h.shown && (h.screen - mouse).magnitude < 15f * Mathf.Max(1f, Screen.height / 1080f)) return h.v.data;
            var ray = cam.ScreenPointToRay(mouse);
            SceneObject best = null; float near = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(ray, 1000f, Looks.SolidMask | 1 << Looks.PeopleLayer))
            {
                if (hit.distance >= near) continue;
                near = hit.distance;                              // the ground counts, so things below it can't be clicked
                var v = world.From(hit.collider);
                best = v != null && !v.data.locked && !model.TopGroup(v.data).locked ? v.data : null;
            }
            if (best != null || !Tools.showHelpers) return best;
            // Trigger areas are see-through, so they only count when nothing solid was clicked.
            float inside = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(ray, Mathf.Min(1000f, near + 0.01f), 1 << Looks.TriggerLayer))
            {
                var v = world.From(hit.collider);
                if (v == null || v.data.locked || hit.distance >= inside) continue;
                inside = hit.distance; best = v.data;
            }
            return best;
        }

        // ---- Selecting ----

        bool pressed, boxing; Vector2 pressAt; float lastClick; string lastHit;

        void Selecting(Vector2 mouse, bool over)
        {
            if (gizmo.Dragging) return;
            if (Keys.MouseDown(0) && !over && !Keys.Alt && nav == Nav.None && !gizmo.Hovering) { pressed = true; pressAt = mouse; }
            if (!pressed) return;
            if (!boxing && (mouse - pressAt).magnitude > 8f) boxing = Tools.tool == Tool.Select || Under(pressAt) == null;
            if (boxing)
            {
                Vector2 a = Panel.FromScreen(pressAt), b = Panel.FromScreen(mouse), lo = Vector2.Min(a, b), hi = Vector2.Max(a, b);
                Show(box, true);
                box.style.left = lo.x; box.style.top = lo.y; box.style.width = hi.x - lo.x; box.style.height = hi.y - lo.y;
            }
            if (Keys.MouseHeld(0)) return;
            pressed = false;
            if (boxing)
            {
                boxing = false; Show(box, false);
                Vector2 lo = Vector2.Min(pressAt, mouse), hi = Vector2.Max(pressAt, mouse);
                var found = new List<string>();
                foreach (var v in world.All)
                {
                    if (!string.IsNullOrEmpty(v.data.parent) || v.data.locked || !Tools.showHelpers && Invisible(v.data)) continue;
                    var p = cam.WorldToScreenPoint(v.Centre);
                    if (p.z > 0f && p.x > lo.x && p.x < hi.x && p.y > lo.y && p.y < hi.y) found.Add(v.data.id);
                }
                model.SelectMany(found, Keys.Shift || Keys.Ctrl);
                return;
            }
            var hit = Under(mouse);
            bool twice = hit != null && hit.id == lastHit && Time.unscaledTime - lastClick < 0.35f;
            lastClick = Time.unscaledTime; lastHit = hit?.id;
            if (hit == null) { if (!Keys.Shift && !Keys.Ctrl && model.selection.Count > 0) model.Select(null); return; }
            var top = model.TopGroup(hit); var now = model.Primary;
            // Once you are working inside a group, clicking picks its parts.
            bool within = now != null && now != top && model.IsInside(now, top.id);
            var pick = twice || within ? hit : top;
            if (Keys.Shift || Keys.Ctrl) model.Select(pick.id, true); else if (!(model.selection.Count == 1 && now == pick)) model.Select(pick.id);
        }

        static bool Invisible(SceneObject o) => o.kind == ObjKind.Trigger || o.kind == ObjKind.Marker || o.kind == ObjKind.Camera || o.kind == ObjKind.Sound;

        // ---- Handles ----

        sealed class Grabbed { public SceneObject o; public Xf start; public List<SceneObject> tree; public bool rests; }
        List<Grabbed> grabbed; Vector3 grabPivot;

        void Handles(Vector2 mouse, bool over)
        {
            var o = model.Primary; var v = o != null ? world.Get(o.id) : null;
            if (v == null || ghost != null || picking != null || through != null || shown != null) { gizmo.Hide(); if (gizmo.Dragging) DropHandles(); return; }
            var roots = model.SelectedRoots();
            bool single = roots.Count == 1, faces = Tools.tool == Tool.Scale && single && (o.kind == ObjKind.Shape || o.kind == ObjKind.Trigger);
            var axes = Tools.tool == Tool.Scale || Tools.local ? v.t.rotation : Quaternion.identity;
            if (!gizmo.Dragging) { gizmo.Show(Tools.tool, v.t.position, axes, cam, faces); gizmo.Hover(cam, mouse, !over && nav == Nav.None && !boxing); }

            if (Keys.MouseDown(0) && !over && !Keys.Alt && gizmo.Begin(cam, mouse))
            {
                if (Keys.Shift && Tools.tool == Tool.Move) { model.DuplicateSelection(); roots = model.SelectedRoots(); v = world.Get(model.Primary.id); }
                model.Flush();
                grabbed = new List<Grabbed>(); grabPivot = v.t.position;
                foreach (var r in roots) if (!r.locked) grabbed.Add(new Grabbed { o = r, start = Xf.World(model.scene.objects, r), tree = model.WithChildren(new[] { r }), rests = Rests(r) });
            }
            if (!gizmo.Dragging) return;
            if (Keys.Down(Key.Escape)) { foreach (var g in grabbed) SetWorld(g.o, g.start, false); DropHandles(); return; }
            if (!Keys.MouseHeld(0)) { DropHandles(); return; }

            bool snap = Tools.snap != Keys.Ctrl;
            var d = gizmo.Pull(cam, mouse, snap ? Tools.grid : 0f, snap ? Tools.angle : 0f, grabbed.Count > 0 ? grabbed[grabbed.Count - 1].start.scale : Vector3.one);
            foreach (var g in grabbed) SetWorld(g.o, Changed(g, d, faces, grabbed.Count == 1), false);
            var all = new List<SceneObject>(); foreach (var g in grabbed) all.AddRange(g.tree);
            if (Tools.tool == Tool.Scale) world.Sync(all); else foreach (var g in grabbed) world.Get(g.o.id).Place();
            gizmo.Show(Tools.tool, v.t.position, axes, cam, faces);
            screen.RefreshTransform();
            Show(dragLabel, true); dragLabel.text = d.label;
            var p = Panel.FromScreen(mouse); dragLabel.style.left = p.x + 18; dragLabel.style.top = p.y + 14;
        }

        void DropHandles()
        {
            gizmo.End(); Show(dragLabel, false);
            if (grabbed == null) return;
            grabbed = null;
            model.Touch("handles"); model.Flush();
        }

        Xf Changed(Grabbed g, Gizmo.Drag d, bool faces, bool single)
        {
            var x = g.start;
            switch (Tools.tool)
            {
                case Tool.Move: x.pos += d.move; if (g.rests && Mathf.Abs(d.move.y) < 1e-4f) x.pos.y += world.around.Height(x.pos) - world.around.Height(g.start.pos); break;
                case Tool.Rotate: x.pos = grabPivot + d.turn * (x.pos - grabPivot); x.rot = d.turn * x.rot; break;
                case Tool.Scale:
                    if (!single) { x.pos = grabPivot + Xf.Mul(x.pos - grabPivot, d.part == Gizmo.Part.All ? d.stretch : Vector3.one); }
                    x.scale = Xf.Mul(x.scale, d.stretch);
                    if (faces && d.part != Gizmo.Part.All)
                    {
                        // Keep the opposite side where it was.
                        var side = d.part == Gizmo.Part.X ? Vector3.right : d.part == Gizmo.Part.Y ? Vector3.up : d.part == Gizmo.Part.Z ? Vector3.forward : d.part == Gizmo.Part.NX ? Vector3.left : d.part == Gizmo.Part.NY ? Vector3.down : Vector3.back;
                        x.pos += g.start.rot * Xf.Mul(side, x.scale - g.start.scale) * 0.5f;
                    }
                    else if (faces) x.pos += Vector3.up * (HalfHeight(x) - HalfHeight(g.start));       // grow upwards, not into the floor
                    break;
            }
            return x;
        }

        /// <summary>Stands on hilly ground, so it should follow it when pushed sideways.</summary>
        bool Rests(SceneObject o)
        {
            if (world.around.Land == null) return false;
            var v = world.Get(o.id); if (!v.Bounds(out var b) || v.person != null) b = new Bounds(v.t.position, Vector3.zero);
            return Mathf.Abs(b.min.y - world.around.Height(v.t.position)) < 0.5f || Mathf.Abs(v.t.position.y - world.around.Height(v.t.position)) < 0.1f;
        }

        static float HalfHeight(Xf x) => (Mathf.Abs((x.rot * Vector3.right).y) * x.scale.x + Mathf.Abs((x.rot * Vector3.up).y) * x.scale.y + Mathf.Abs((x.rot * Vector3.forward).y) * x.scale.z) * 0.5f;

        // ---- Placing new things ----

        World ghost; PaletteEntry placing; List<SceneObject> placingObjects; Vector3 placeOffset; float placeTurn, placeYaw; bool placeReady;

        public void BeginPlace(PaletteEntry e)
        {
            CancelModes();
            placing = e; placeTurn = 0f;
            MakeGhost();
            screen.SetHint("Click to place " + e.name + " · R to turn · Shift-click for several · Esc to stop");
        }

        void MakeGhost()
        {
            ghost?.Dispose();
            placingObjects = placing.build();
            placeOffset = placingObjects[0].pos; placeYaw = placingObjects[0].rot.y; placeReady = false;
            ghost = new World(true, false, false);
            ghost.Load(model.story, new StoryScene { objects = placingObjects });
            foreach (var c in ghost.root.GetComponentsInChildren<Transform>(true)) if (c.gameObject.layer != Looks.TriggerLayer) c.gameObject.layer = 2;      // the mouse should hit what is behind it
            foreach (var c in ghost.root.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            ghost.root.gameObject.SetActive(false);
        }

        void Placing(Vector2 mouse, bool over)
        {
            if (Keys.Down(Key.R)) placeTurn += 45f;
            var root = placingObjects[0];
            if (!over && nav == Nav.None)
            {
                var ray = cam.ScreenPointToRay(mouse);
                Vector3 p; Vector3 normal = Vector3.up; bool snap = Tools.snap != Keys.Ctrl;
                if (Physics.Raycast(ray, out var hit, 400f, Looks.SolidMask)) { p = hit.point; normal = hit.normal; }
                else if (GizmoMath.OnPlane(ray.origin, ray.direction, Vector3.zero, Vector3.up, out p) && (p - ray.origin).magnitude < 400f) { }
                else p = ray.origin + ray.direction * 10f;
                float turn = placeYaw + placeTurn;
                var offset = placeOffset;
                if (snap) { p.x = GizmoMath.Snap(p.x, Tools.grid); p.z = GizmoMath.Snap(p.z, Tools.grid); }
                bool ground = world.around.Land != null && world.around.IsGround(hit.collider); if (ground) p.y = world.around.Height(p);
                if (!ground && normal.y < 0.5f && Mathf.Abs(normal.y) < 0.7f)
                {
                    // Aimed at a wall: signs hang on it, everything else stands in front of it.
                    if (root.kind == ObjKind.Text) { turn = Mathf.Atan2(normal.x, normal.z) * Mathf.Rad2Deg + placeTurn; p = hit.point + normal * 0.02f; offset = Vector3.zero; }
                    else
                    {
                        float depth = ghost.Get(root.id).Bounds(out var b) ? Mathf.Abs(normal.x) * b.extents.x + Mathf.Abs(normal.z) * b.extents.z : 0.3f;
                        p = hit.point + normal * (depth + 0.01f);
                        if (Navigator.Ground(p, out var y, 0.05f, 50f)) p.y = y;
                    }
                }
                root.pos = p + offset; root.rot = new Vector3(root.rot.x, Mathf.Repeat(turn, 360f), root.rot.z);
                placeReady = true;
            }
            ghost.root.gameObject.SetActive(placeReady && !over);
            ghost.Get(root.id).Place();
            if (Keys.MouseDown(0) && !over && placeReady && !Keys.Alt)
            {
                var list = placingObjects; bool more = Keys.Shift; float turned = placeTurn;
                var e = placing;
                ghost.Dispose(); ghost = null;
                model.Flush(); sculptor.Welcome(list);
                model.Add(list);
                if (e.group == SetPieces.PlaceCategory && !Tools.seeInside && list.Exists(SetPieces.IsRoof)) { Tools.seeInside = true; Tools.Notify(); Popups.Toast("Roofs are hidden while you build. Press T to see them.", "roof"); }
                if (more) { placing = e; MakeGhost(); placeTurn = turned; }
                else { placing = null; screen.SetHint(null); if (Tools.tool == Tool.Select) Tools.Set(Tool.Move); }
            }
            else if (Keys.Down(Key.Escape)) CancelModes();
        }

        // ---- Choosing an object for an action ----

        Action<SceneObject> picking; Func<SceneObject, bool> pickOk; string pickWhat;

        public void BeginPick(string what, Func<SceneObject, bool> accept, Action<SceneObject> done)
        {
            CancelModes(); Popups.CloseAll();
            picking = done; pickOk = accept; pickWhat = what;
            screen.SetHint("Click " + what + " in the scene · Esc to cancel");
        }

        void Picking(Vector2 mouse, bool over)
        {
            if (Keys.Down(Key.Escape)) { CancelModes(); return; }
            if (!Keys.MouseDown(0) || over || Keys.Alt) return;
            var o = Under(mouse);
            if (o == null) return;
            var top = model.TopGroup(o);
            var pick = pickOk(top) ? top : pickOk(o) ? o : null;
            if (pick == null) { Popups.Toast("That isn't " + pickWhat + ".", "warn"); return; }
            var f = picking; CancelModes(); f(pick);
        }

        void CancelModes()
        {
            if (gizmo.Dragging) DropHandles();
            sculptor.Stop();
            ghost?.Dispose(); ghost = null; placing = null; picking = null; pressed = boxing = false; Show(box, false);
            LeaveCamera(true); StopShowing();
            screen?.SetHint(LandHint);
        }

        // ---- Keyboard ----

        void Shortcuts(bool over)
        {
            if (Keys.Down(Key.Escape))
            {
                if (Popups.AnyOpen) Popups.CloseTop();
                else if (sculptor.Working) return;                    // it stops by itself
                else if (through != null) LeaveCamera(true);
                else if (shown != null) StopShowing();
                else if (ghost == null && picking == null && Tools.land.on) ((IEditorHost)this).ShapeLand(false);
                else if (ghost == null && picking == null && !gizmo.Dragging && model.selection.Count > 0) model.Select(null);
            }
            if (Keys.Down(Key.F5)) { ((IEditorHost)this).Play(false); return; }
            if (Keys.Down(Key.F6)) { ((IEditorHost)this).Play(true); return; }
            if (Popups.AnyOpen || nav != Nav.None || gizmo.Dragging || boxing || sculptor.Working) return;
            if (Keys.Ctrl)
            {
                if (Keys.Letter('z')) { if (Keys.Shift) model.Redo(); else model.Undo(); }
                else if (Keys.Letter('y')) model.Redo();
                else if (Keys.Letter('s')) Save(false);
                else if (Keys.Letter('d')) model.DuplicateSelection();
                else if (Keys.Letter('c')) { if (model.Copy()) Popups.Toast("Copied", "copy"); }
                else if (Keys.Letter('v')) model.Paste(!over && Physics.Raycast(cam.ScreenPointToRay(Keys.Pointer), out var hit, 300f, Looks.SolidMask) ? OnGround(hit) : (Vector3?)null);
                else if (Keys.Letter('a')) model.SelectAll();
                else if (Keys.Letter('g')) { if (Keys.Shift) model.UngroupSelection(); else model.GroupSelection(); }
                return;
            }
            if (ghost != null) return;
            if (Keys.Down(Key.L)) { ((IEditorHost)this).ShapeLand(!Tools.land.on); return; }
            if (Tools.land.on)
            {
                int n = Keys.Digit(), size = (Keys.Down(Key.RightBracket) ? 1 : 0) - (Keys.Down(Key.LeftBracket) ? 1 : 0); var b = Tools.land;
                if (n >= 0 && n <= (int)LandTool.Paint) { b.tool = (LandTool)n; Tools.Notify(); }
                else if (size != 0) { b.reach = Mathf.Clamp(Mathf.Round(b.reach * (size > 0 ? 1.25f : 0.8f) * 10f) / 10f, 1f, 40f); Tools.Notify(); }
            }
            else if (Keys.Down(Key.Q)) Tools.Set(Tool.Select);
            else if (Keys.Down(Key.W)) Tools.Set(Tool.Move);
            else if (Keys.Down(Key.E)) Tools.Set(Tool.Rotate);
            else if (Keys.Down(Key.R)) Tools.Set(Tool.Scale);
            else if (Keys.Down(Key.G)) { Tools.snap = !Tools.snap; Tools.Notify(); }
            else if (Keys.Down(Key.X)) { Tools.local = !Tools.local; Tools.Notify(); }
            else if (Keys.Down(Key.H)) { Tools.showHelpers = !Tools.showHelpers; Tools.Notify(); }
            else if (Keys.Down(Key.T)) { Tools.seeInside = !Tools.seeInside; Tools.Notify(); }
            else if (Keys.Down(Key.F)) Frame();
            else if (Keys.Down(Key.Delete) || Keys.Down(Key.Backspace)) model.DeleteSelection();
            else if (Keys.Down(Key.End)) DropToGround();
            else if (Keys.Down(Key.PageUp)) Nudge(Vector3.up);
            else if (Keys.Down(Key.PageDown)) Nudge(Vector3.down);
            else if (Keys.Down(Key.LeftArrow)) Nudge(ViewAxis(Vector3.left));
            else if (Keys.Down(Key.RightArrow)) Nudge(ViewAxis(Vector3.right));
            else if (Keys.Down(Key.UpArrow)) Nudge(ViewAxis(Vector3.forward));
            else if (Keys.Down(Key.DownArrow)) Nudge(ViewAxis(Vector3.back));
        }

        Vector3 OnGround(RaycastHit hit)
        {
            var p = new Vector3(Snap(hit.point.x), hit.point.y, Snap(hit.point.z));
            if (world.around.Land != null && world.around.IsGround(hit.collider)) p.y = world.around.Height(p);
            return p;
        }

        float Snap(float v) => Tools.snap ? GizmoMath.Snap(v, Tools.grid) : v;

        /// <summary>The world direction closest to "that way on screen".</summary>
        Vector3 ViewAxis(Vector3 d) => Quaternion.Euler(0, Mathf.Round(yaw / 90f) * 90f, 0) * d;

        void Nudge(Vector3 dir)
        {
            var roots = model.SelectedRoots(); if (roots.Count == 0) return;
            foreach (var r in roots) { bool rests = dir.y == 0f && Rests(r); var x = Xf.World(model.scene.objects, r); var from = x.pos; x.pos += dir * Tools.grid; if (rests) x.pos.y += world.around.Height(x.pos) - world.around.Height(from); SetWorld(r, x, true); }
            model.Touch("nudge"); screen.RefreshTransform();
        }

        void DropToGround()
        {
            var roots = model.SelectedRoots(); if (roots.Count == 0) return;
            foreach (var r in roots)
            {
                var v = world.Get(r.id);
                if (!v.Bounds(out var b)) b = new Bounds(v.t.position, Vector3.zero);
                if (v.person != null) b = new Bounds(v.t.position, Vector3.zero);
                var mine = new HashSet<ObjectView>(world.Tree(v));
                float best = float.MinValue;
                foreach (var hit in Physics.RaycastAll(new Vector3(b.center.x, b.max.y + 0.05f, b.center.z), Vector3.down, 500f, Looks.SolidMask))
                {
                    var owner = world.From(hit.collider);
                    if (owner != null && mine.Contains(owner) || hit.point.y > b.center.y + 0.02f) continue;
                    best = Mathf.Max(best, hit.point.y);
                }
                // Buried: up to the surface instead.
                if (best <= float.MinValue && world.around.Land != null && world.around.Land.land.Over(b.center.x, b.center.z)) best = world.around.Height(b.center);
                if (best <= float.MinValue) continue;
                var x = Xf.World(model.scene.objects, r); x.pos.y += best - b.min.y; SetWorld(r, x, true);
            }
            model.Touch("drop"); model.Flush(); screen.RefreshTransform();
        }

        // ---- Outlines around what is selected ----

        sealed class Outline { public ObjectView v; public Transform t; public Material mat; }
        readonly List<Outline> outlines = new List<Outline>(); string outlineKey; static Mesh wire;
        static readonly Color Picked = Hex.Parse("#FFC24B"), Also = Hex.Parse("#FFE3A6");

        void ClearOutlines() { foreach (var o in outlines) { Object.Destroy(o.mat); if (o.t != null) Object.Destroy(o.t.gameObject); } outlines.Clear(); }

        static Mesh Wire()
        {
            if (wire != null) return wire;
            var l = new List<Vector3>();
            for (int a = 0; a < 3; a++)
                for (int i = 0; i < 4; i++)
                {
                    var p = Vector3.zero; p[(a + 1) % 3] = (i & 1) - 0.5f; p[(a + 2) % 3] = (i >> 1) - 0.5f;
                    var q = p; p[a] = -0.5f; q[a] = 0.5f; l.Add(p); l.Add(q);
                }
            return wire = Looks.Lines("Wire box", l.ToArray());
        }

        void Outlines()
        {
            var key = string.Join(",", model.selection);
            if (key != outlineKey)
            {
                outlineKey = key; ClearOutlines();
                foreach (var id in model.selection)
                {
                    var v = world.Get(id); if (v == null || outlines.Count > 60) continue;
                    var mat = Looks.Flat(id == model.Primary?.id ? Picked : Also, false); mat.renderQueue = 3900;
                    outlines.Add(new Outline { v = v, mat = mat, t = Looks.Attach(extras, "Outline", Wire(), mat, Looks.HandleLayer).transform });
                }
            }
            foreach (var o in outlines)
            {
                if (o.v.go == null) continue;
                var d = o.v.data; var t = o.v.t; Vector3 c = Vector3.zero, s = Vector3.one; bool aligned = true;
                if (d.kind == ObjKind.Character) { s = new Vector3(0.7f, o.v.person != null ? o.v.person.Height * 1.03f : 1.8f, 0.6f); c = new Vector3(0, s.y / 2, 0); }
                else if (d.kind == ObjKind.Shape || d.kind == ObjKind.Trigger && d.trigger.HasArea) { }
                else if (d.kind == ObjKind.Group || d.kind == ObjKind.Text) aligned = false;
                else s = Vector3.one * 0.4f;
                if (aligned && (d.kind == ObjKind.Shape || d.kind == ObjKind.Trigger))
                {
                    o.t.SetPositionAndRotation(t.position, t.rotation);
                    var l = t.lossyScale; o.t.localScale = l + Sign(l) * 0.012f;
                }
                else if (aligned) { o.t.SetPositionAndRotation(t.position + t.rotation * c, t.rotation); o.t.localScale = d.kind == ObjKind.Character ? Xf.Mul(s, t.lossyScale) : s; }
                else if (o.v.Bounds(out var b)) { o.t.SetPositionAndRotation(b.center, Quaternion.identity); o.t.localScale = b.size + Vector3.one * 0.03f; }
                else { o.t.SetPositionAndRotation(t.position, t.rotation); o.t.localScale = Vector3.one * 0.4f; }
            }
        }
        static Vector3 Sign(Vector3 v) => new Vector3(v.x < 0 ? -1 : 1, v.y < 0 ? -1 : 1, v.z < 0 ? -1 : 1);

        // ---- Lines: what a trigger affects, camera views, light and sound ranges ----

        internal sealed class LineSet
        {
            readonly Mesh mesh = new Mesh { name = "Lines", hideFlags = HideFlags.HideAndDontSave }; readonly Material mat; readonly GameObject go;
            readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); readonly List<int> idx = new List<int>();
            public LineSet(Transform parent) { mesh.MarkDynamic(); mat = Looks.Flat(Color.white, false); mat.renderQueue = 3800; go = Looks.Attach(parent, "Lines", mesh, mat, Looks.HandleLayer).gameObject; }
            public void Dispose() { Object.Destroy(mesh); Object.Destroy(mat); if (go != null) Object.Destroy(go); }
            public void Clear(Color c) { p.Clear(); n.Clear(); idx.Clear(); Looks.Recolor(mat, c); }
            public void Line(Vector3 a, Vector3 b) { p.Add(a); p.Add(b); n.Add(Vector3.up); n.Add(Vector3.up); idx.Add(p.Count - 2); idx.Add(p.Count - 1); }
            public void Circle(Vector3 c, Vector3 x, Vector3 y) { const int k = 40; for (int i = 0; i < k; i++) { float a = 2f * Mathf.PI * i / k, b = 2f * Mathf.PI * (i + 1) / k; Line(c + x * Mathf.Cos(a) + y * Mathf.Sin(a), c + x * Mathf.Cos(b) + y * Mathf.Sin(b)); } }
            public void Done() { mesh.Clear(); if (p.Count == 0) return; mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetIndices(idx, MeshTopology.Lines, 0); mesh.RecalculateBounds(); }
        }
        LineSet links; bool linesUp;

        void Links()
        {
            var o = model.Primary; var v = o != null && model.selection.Count == 1 ? world.Get(o.id) : null;
            bool want = v != null && (o.kind == ObjKind.Trigger || o.kind == ObjKind.Light || o.kind == ObjKind.Sound || o.kind == ObjKind.Camera || o.kind == ObjKind.Marker || o.kind == ObjKind.Character || o.paths != null);
            if (!want) { if (linesUp) { links.Clear(Color.white); links.Done(); linesUp = false; } return; }
            links = links ?? new LineSet(extras); linesUp = true;
            var t = v.t; Vector3 p = t.position, r = t.right, u = t.up, f = t.forward;
            switch (o.kind)
            {
                case ObjKind.Trigger:
                    links.Clear(Hex.Parse("#7FD8FF"));
                    foreach (var id in Targets(o)) { var x = world.Get(id); if (x != null && x != v) Arrow(p, x.Centre); }
                    break;
                case ObjKind.Character:
                    links.Clear(Hex.Parse("#7FE3A0"));
                    var from = p;
                    if (o.actor.behaviour == "Patrol") foreach (var id in o.actor.patrol) { var x = world.Get(id); if (x == null) continue; Arrow(from + Vector3.up * 0.1f, x.t.position + Vector3.up * 0.1f); from = x.t.position; }
                    break;
                case ObjKind.Marker:
                    links.Clear(o.marker.color);
                    links.Circle(p + Vector3.up * 0.03f, r * 0.35f, f * 0.35f); Arrow(p + Vector3.up * 0.03f, p + Vector3.up * 0.03f + f * 0.9f);
                    break;
                case ObjKind.Light:
                    links.Clear(o.light.color);
                    if (o.light.spot)
                    {
                        float w = Mathf.Tan(Mathf.Min(o.light.angle, 160f) * 0.5f * Mathf.Deg2Rad) * o.light.range; var c = p + f * o.light.range;
                        links.Circle(c, r * w, u * w);
                        links.Line(p, c + r * w); links.Line(p, c - r * w); links.Line(p, c + u * w); links.Line(p, c - u * w);
                    }
                    else Ball(p, o.light.range);
                    break;
                case ObjKind.Sound: links.Clear(Hex.Parse("#B79AFF")); Ball(p, o.sound.radius); break;
                case ObjKind.Camera:
                {
                    links.Clear(Hex.Parse("#E9EBF1"));
                    float h = Mathf.Tan(o.camera.fov * 0.5f * Mathf.Deg2Rad) * 1.6f, w = h * 16f / 9f; var c = p + f * 1.6f;
                    Vector3 a = c + r * w + u * h, b = c + r * w - u * h, d = c - r * w - u * h, e = c - r * w + u * h;
                    links.Line(p, a); links.Line(p, b); links.Line(p, d); links.Line(p, e); links.Line(a, b); links.Line(b, d); links.Line(d, e); links.Line(e, a);
                    if (o.camera.move != null) Route(o.camera.move, m => t.TransformPoint(m.pos));
                    break;
                }
                default: links.Clear(Hex.Parse("#F9BE70")); break;
            }
            if (o.paths != null) foreach (var x in o.paths) Route(x.move, m => { PropMoves.Place(o.pos, MathX.Euler(o.rot), m, out var at, out _); return t.parent.TransformPoint(at) + Vector3.up * 0.05f; });
            links.Done();
        }

        /// <summary>The way something recorded goes, with an arrow at the end.</summary>
        void Route(CameraMove move, Func<CameraMoment, Vector3> where)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(move.seconds * 10f), 2, 400); var last = where(CameraMoves.At(move, 0f));
            for (int i = 1; i <= steps; i++)
            {
                var next = where(CameraMoves.At(move, move.seconds * i / steps));
                if (i == steps) Arrow(last, next); else links.Line(last, next);
                last = next;
            }
        }

        void Ball(Vector3 c, float r) { links.Circle(c, Vector3.right * r, Vector3.up * r); links.Circle(c, Vector3.right * r, Vector3.forward * r); links.Circle(c, Vector3.up * r, Vector3.forward * r); }

        void Arrow(Vector3 a, Vector3 b)
        {
            links.Line(a, b);
            var d = b - a; if (d.sqrMagnitude < 0.01f) return;
            d.Normalize(); var s = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized * 0.12f;
            links.Line(b, b - d * 0.28f + s); links.Line(b, b - d * 0.28f - s);
        }

        static IEnumerable<string> Targets(SceneObject o)
        {
            var l = new HashSet<string>();
            ActionCatalog.Walk(o.trigger.actions, a =>
            {
                var def = ActionCatalog.Get(a.type); if (def == null) return;
                foreach (var x in def.args) if (x.kind >= ArgKind.Actor && x.kind <= ArgKind.Trigger && x.Visible(a) && a.Str(x.key) != "") l.Add(a.Str(x.key));
                if (a.choices != null) foreach (var c in a.choices) if (!string.IsNullOrEmpty(c.runTrigger)) l.Add(c.runTrigger);
            });
            return l;
        }

        // ---- Icons for things that can't be seen ----

        sealed class Helper { public ObjectView v; public VisualElement e; public Label name; public Vector2 screen; public bool shown; }
        readonly List<Helper> helpers = new List<Helper>(); bool helpersStale = true;

        void Helpers()
        {
            if (helpersStale)
            {
                helpersStale = false;
                foreach (var h in helpers) h.e.RemoveFromHierarchy();
                helpers.Clear();
                if (Tools.showHelpers)
                    foreach (var v in world.All)
                    {
                        if (!Invisible(v.data) && v.data.kind != ObjKind.Light && v.data.kind != ObjKind.Effect || helpers.Count > 300) continue;
                        var name = Ui.Text(v.data.name, "helper-name");
                        var e = Ui.Box("helper " + v.data.kind.ToString().ToLowerInvariant() + (v.data.trigger != null && !v.data.trigger.HasArea ? " auto" : "") + (v.data.hidden ? " faded" : ""), new Icon(EditorScreen.IconOf(v.data), 15), name);
                        e.pickingMode = PickingMode.Ignore; foreach (var k in e.Children()) k.pickingMode = PickingMode.Ignore;
                        overlay.Insert(0, e);
                        helpers.Add(new Helper { v = v, e = e, name = name });
                    }
            }
            foreach (var h in helpers)
            {
                if (h.v.go == null) continue;
                // Walk-in areas show their icon in the middle; markers a little above the floor.
                var p = h.v.t.position + (h.v.data.kind == ObjKind.Marker ? Vector3.up * 0.35f : Vector3.zero);
                var s = cam.WorldToScreenPoint(p);
                h.shown = s.z > 0.3f && s.z < 70f && through == null;
                h.screen = s;
                Show(h.e, h.shown);
                if (!h.shown) continue;
                var at = Panel.FromWorld(p, cam);
                h.e.style.left = at.x - 13; h.e.style.top = at.y - 13;
                bool on = model.IsSelected(h.v.data.id);
                h.e.EnableInClassList("on", on);
                Show(h.name, on || (h.screen - Keys.Pointer).magnitude < 16f);
            }
        }

        // ---- A small picture of what a selected camera sees ----

        void Preview()
        {
            var o = model.Primary;
            bool on = o != null && o.camera != null && through == null && ghost == null;
            Show(frame, on);
            pip.enabled = on;
            if (!on) return;
            var v = world.Get(o.id); if (v == null) return;
            pip.transform.SetPositionAndRotation(v.t.position, v.t.rotation);
            pip.fieldOfView = Mathf.Clamp(o.camera.fov, 5f, 120f);
            var r = Panel.Viewport(frame);
            if (r.width > 0.01f && r.height > 0.01f) pip.rect = r; else pip.enabled = false;
        }
    }
}
