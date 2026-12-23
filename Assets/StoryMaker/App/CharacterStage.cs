using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using StoryMaker.UI;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>The little photo studio behind the character creator.</summary>
    public sealed class CharacterStage : ICharacterHost
    {
        public readonly CharacterScreen screen;
        readonly EditorModel model;
        readonly Camera cam;
        readonly Action leave;
        readonly Transform root;
        readonly CharacterView view;
        readonly Gizmo gizmo;
        readonly Material floor, backdrop;
        readonly Mesh wire; readonly Material wireMat; readonly Transform outline;
        readonly Light sun;

        float yaw = 205f, pitch = 6f, dist = 3.4f, distTo = 3.4f; Vector3 aim = new Vector3(0, 0.95f, 0), aimTo = new Vector3(0, 0.95f, 0);
        bool turning, panning; Vector2 pressAt; bool pressed;
        string part = ""; Tool tool = Tool.Move;
        float settle = -1f;
        Vector3 startPos, startScale; Quaternion startRot; bool dragging;

        public CharacterStage(EditorModel model, string id, Camera cam, VisualElement uiRoot, Action leave)
        {
            this.model = model; this.cam = cam; this.leave = leave;
            root = new GameObject("Character studio").transform;
            floor = Looks.Plain(null, Hex.Parse("#3A4152"), 0.35f, 0f); backdrop = Looks.Plain(null, Hex.Parse("#2A303D"), 0.1f, 0f);
            Add("Stand", "Cylinder", new Vector3(0, -0.05f, 0), new Vector3(1.7f, 0.1f, 1.7f), floor);
            Add("Floor", "Cylinder", new Vector3(0, -0.16f, 0), new Vector3(26f, 0.12f, 26f), backdrop);

            sun = RenderSettings.sun;
            RenderSettings.skybox = null; RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex.Parse("#8A95AD"); RenderSettings.ambientEquatorColor = Hex.Parse("#6B7183"); RenderSettings.ambientGroundColor = Hex.Parse("#4A4642");
            RenderSettings.reflectionIntensity = 0.5f;
            if (sun != null) { sun.color = Hex.Parse("#FFF1DE"); sun.intensity = 1.25f; sun.shadowStrength = 0.75f; }
            Lamp("Fill", new Vector3(-2.6f, 1.8f, -2.2f), "#9FB8FF", 5f); Lamp("Rim", new Vector3(1.6f, 2.6f, 2.6f), "#FFD9B0", 9f);
            DynamicGI.UpdateEnvironment();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex.Parse("#232833"); cam.fieldOfView = 32f;

            view = new CharacterView(root, true);
            gizmo = new Gizmo(root);
            wireMat = Looks.Flat(Hex.Parse("#FFC24B"), true); wireMat.renderQueue = 3900;
            wire = Looks.Lines("Part box", Corners());
            outline = Looks.Attach(root, "Outline", wire, wireMat, Looks.HandleLayer).transform; outline.gameObject.SetActive(false);
            screen = new CharacterScreen(model, id, this);
            uiRoot.Add(screen.root);
            Rebuild(true);
        }

        static Vector3[] Corners()
        {
            var l = new Vector3[24]; int k = 0;
            for (int a = 0; a < 3; a++) for (int i = 0; i < 4; i++) { var p = Vector3.zero; p[(a + 1) % 3] = (i & 1) - 0.5f; p[(a + 2) % 3] = (i >> 1) - 0.5f; var q = p; p[a] = -0.5f; q[a] = 0.5f; l[k++] = p; l[k++] = q; }
            return l;
        }

        void Add(string name, string shape, Vector3 pos, Vector3 scale, Material m)
        {
            var r = Looks.Attach(root, name, Looks.Shape(shape), m);
            r.receiveShadows = true; r.transform.localPosition = pos; r.transform.localScale = scale;
        }

        void Lamp(string name, Vector3 pos, string color, float power)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(root, false); l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = Hex.Parse(color); l.intensity = power; l.range = 9f;
        }

        public void Dispose()
        {
            screen.Dispose(); screen.root.RemoveFromHierarchy();
            view.Dispose(); gizmo.Dispose();
            Object.Destroy(floor); Object.Destroy(backdrop); Object.Destroy(wire); Object.Destroy(wireMat);
            if (root != null) Object.Destroy(root.gameObject);
            cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 60f;
        }

        // ---- What the screen asks for ----

        public void Rebuild(bool settled)
        {
            var d = screen != null ? screen.Def : null; if (d == null) return;
            // Rough while a slider moves, full quality once it stops.
            view.Set(d, settled ? 1f : 2f);
            settle = settled ? -1f : 0.45f;
        }

        public void SetPreview(string anim, string expression) { view.StopPlaying(); view.anim = anim; view.expression = expression; }
        public void SelectPart(string id) { part = id ?? ""; if (gizmo.Dragging) gizmo.End(); dragging = false; }
        public void SetTool(Tool t) => tool = t;

        public void Look(string what)
        {
            float h = view.Height;
            aimTo = new Vector3(0, what == "face" ? h * 0.915f : what == "feet" ? 0.12f : h * 0.54f, 0);
            distTo = what == "face" ? 1.25f * h / 1.7f : what == "feet" ? 1.6f : 3.4f * h / 1.7f;
        }

        public void Done() { model.Flush(); leave(); }

        // ---- Every frame ----

        public void Tick(float dt)
        {
            var mouse = Keys.Pointer;
            bool over = Panel.Covers(mouse) || Popups.AnyOpen;
            if (Keys.MouseDown(0) && !over) Panel.StopTyping();
            if (settle > 0f && (settle -= dt) <= 0f) Rebuild(true);
            Shortcuts();

            // Turn, slide and zoom the view.
            bool grab = Keys.MouseDown(0) && !gizmo.Hovering || Keys.MouseDown(1);
            if (grab && !over) { turning = true; pressed = Keys.MouseDown(0); pressAt = mouse; }
            if (Keys.MouseDown(2) && !over) panning = true;
            if (!Keys.MouseHeld(0) && !Keys.MouseHeld(1))
            {
                if (pressed && (mouse - pressAt).magnitude < 5f) Click(mouse);
                turning = pressed = false;
            }
            if (!Keys.MouseHeld(2)) panning = false;
            var d = Keys.PointerDelta;
            if (turning) { yaw += d.x * 0.35f; pitch = Mathf.Clamp(pitch - d.y * 0.25f, -30f, 70f); }
            if (panning) { aimTo += Quaternion.Euler(pitch, yaw, 0) * new Vector3(-d.x, -d.y, 0) * (dist * 0.0009f); aim = aimTo; }
            if (!over) distTo = Mathf.Clamp(distTo * Mathf.Exp(-Keys.Scroll * 0.13f), 0.45f, 8f);
            float k = 1f - Mathf.Exp(-9f * dt);
            dist = Mathf.Lerp(dist, distTo, k); aim = Vector3.Lerp(aim, aimTo, k);

            // The panel covers the right of the screen, so aim a little to its left.
            var look = Quaternion.Euler(pitch, yaw, 0);
            float cover = screen.root.Q(null, "creator") is VisualElement side ? Panel.Viewport(side).width : 0f;
            float shift = dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect * cover;
            cam.transform.SetPositionAndRotation(aim - look * Vector3.forward * dist + look * Vector3.right * shift, look);
            if (sun != null) sun.transform.rotation = Quaternion.Euler(38f, yaw - 32f, 0);

            view.lookAt = !Skipped ? cam.transform.position : (Vector3?)null;
            view.Tick(dragging ? 0f : dt);
            Physics.SyncTransforms();
            Handles(mouse, over);
        }
        bool Skipped => part != "" || Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) > 70f;

        void Click(Vector2 mouse)
        {
            string hit = null;
            if (Physics.Raycast(cam.ScreenPointToRay(mouse), out var h, 50f, Looks.SolidMask)) hit = view.PartFrom(h.collider);
            screen.PickPart(hit);
        }

        void Shortcuts()
        {
            if (Ui.Typing) return;
            if (Keys.Down(Key.Escape)) { if (Popups.AnyOpen) Popups.CloseTop(); else if (part != "") screen.PickPart(null); else Done(); return; }
            if (Popups.AnyOpen) return;
            if (Keys.Ctrl) { if (Keys.Letter('z')) { if (Keys.Shift) model.Redo(); else model.Undo(); } else if (Keys.Letter('y')) model.Redo(); return; }
            if (part == "") return;
            if (Keys.Down(Key.W)) screen.SetTool(Tool.Move); else if (Keys.Down(Key.E)) screen.SetTool(Tool.Rotate); else if (Keys.Down(Key.R)) screen.SetTool(Tool.Scale);
            else if (Keys.Down(Key.Delete) || Keys.Down(Key.Backspace)) screen.DeletePart();
        }

        void Handles(Vector2 mouse, bool over)
        {
            var a = part == "" ? null : screen.Def?.parts.Find(x => x.id == part);
            var t = a != null ? view.PartTransform(part) : null;
            outline.gameObject.SetActive(t != null);
            if (t == null) { gizmo.Hide(); if (gizmo.Dragging) gizmo.End(); dragging = false; return; }
            outline.SetPositionAndRotation(t.position, t.rotation); outline.localScale = t.lossyScale * 1.02f;
            var axes = tool == Tool.Move ? Quaternion.identity : t.rotation;
            if (!gizmo.Dragging)
            {
                gizmo.Show(tool, t.position, axes, cam, false); gizmo.Hover(cam, mouse, !over && !turning);
                if (Keys.MouseDown(0) && !over && gizmo.Begin(cam, mouse)) { model.Flush(); dragging = true; turning = pressed = false; startPos = a.pos; startScale = a.scale; startRot = MathX.Euler(a.rot); }
                return;
            }
            if (!Keys.MouseHeld(0)) { gizmo.End(); dragging = false; model.Touch("char.part"); model.Flush(); Rebuild(true); return; }
            var d = gizmo.Pull(cam, mouse, 0f, Keys.Ctrl ? 15f : 0f, startScale);
            var parent = t.parent;
            if (tool == Tool.Move) a.pos = Round(startPos + parent.InverseTransformVector(d.move), 1000f);
            else if (tool == Tool.Rotate) a.rot = Round(MathX.ToEuler(Quaternion.Inverse(parent.rotation) * d.turn * parent.rotation * startRot), 10f);
            else a.scale = Round(Vector3.Max(Xf.Mul(startScale, d.stretch), Vector3.one * 0.002f), 1000f);
            view.Set(screen.Def);
            gizmo.Show(tool, t.position, axes, cam, false);
            screen.RefreshPart();
        }

        static Vector3 Round(Vector3 v, float f) => new Vector3(Mathf.Round(v.x * f) / f, Mathf.Round(v.y * f) / f, Mathf.Round(v.z * f) / f);
    }
}
