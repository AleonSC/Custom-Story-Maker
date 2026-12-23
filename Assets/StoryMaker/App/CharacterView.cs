using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>A person on screen: builds the sculpted body in the background, then poses, blinks, talks and looks around.</summary>
    public sealed class CharacterView
    {
        // ---- Shared bodies ----

        /// <summary>Meshes for one combination of body, sliders and styles. Colours don't matter, so look-alikes share it.</summary>
        sealed class Body
        {
            public Task<CharacterModel> task;
            public CharacterModel model;
            public Mesh[] parts;
            public List<(FacePart part, Mesh mesh)> eye;
            public Mesh brow;
            public int users;

            public bool Ready()
            {
                if (model != null) return true;
                if (task == null || !task.IsCompleted) return false;
                if (task.IsFaulted) { Debug.LogException(task.Exception); task = null; return false; }
                model = task.Result; task = null;
                var bind = new Matrix4x4[Skeleton.Count];
                for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.TRS(model.bindPos[i], model.bindRot[i], Vector3.one).inverse;
                parts = new Mesh[model.parts.Count];
                for (int i = 0; i < parts.Length; i++) { parts[i] = Looks.ToMesh(model.parts[i].mesh, model.parts[i].name); parts[i].bindposes = bind; }
                eye = new List<(FacePart, Mesh)>();
                foreach (var p in FaceMeshes.EyeParts(model.face)) eye.Add((p, Looks.ToMesh(p.mesh, "Eye")));
                brow = Looks.ToMesh(model.face.brow, "Brow");
                return true;
            }

            public void Destroy()
            {
                if (model == null) return;
                foreach (var m in parts) Object.Destroy(m);
                foreach (var (_, m) in eye) Object.Destroy(m);
                Object.Destroy(brow);
            }
        }

        static readonly Dictionary<string, Body> bodies = new Dictionary<string, Body>();
        static readonly List<string> idle = new List<string>();

        static string Key(CharacterDef d)
        {
            var sb = new StringBuilder(d.body);
            foreach (var s in CharacterCatalog.Sliders) sb.Append('|').Append(CharacterCatalog.Slider(d, s.key).ToString("0.000"));
            foreach (var s in CharacterCatalog.Styles) sb.Append('|').Append(CharacterCatalog.Style(d, s.key));
            return sb.ToString();
        }

        static Body Take(string key, CharacterDef def)
        {
            if (!bodies.TryGetValue(key, out var b))
            {
                var copy = StoryJson.Clone(def);
                bodies[key] = b = new Body { task = Task.Run(() => CharacterBuilder.Build(copy)) };
            }
            if (b.users++ == 0) idle.Remove(key);
            return b;
        }

        static void Give(string key)
        {
            if (key == null || !bodies.TryGetValue(key, out var b) || --b.users > 0) return;
            idle.Add(key);
            for (int i = 0; idle.Count > 10 && i < idle.Count;)
            {
                var old = bodies[idle[i]];
                if (old.model == null && old.task != null && !old.task.IsCompleted) { i++; continue; }
                old.Destroy(); bodies.Remove(idle[i]); idle.RemoveAt(i);
            }
        }

        // ---- One person ----

        public readonly Transform root;
        public CharacterDef def { get; private set; }
        public CharacterModel model => shown?.model;
        public float Height => model != null ? model.height : 1.7f;
        public Transform HeadBone => bones[(int)StoryMaker.Bone.Head];
        public Transform Bone(Bone b) => bones[(int)b];
        public bool Visible => shown != null;

        readonly bool pickable;
        readonly Transform scaler;
        readonly Transform[] bones = new Transform[Skeleton.Count];
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Dictionary<string, SurfaceDef> partSurfaces = new Dictionary<string, SurfaceDef>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<GameObject> built = new List<GameObject>(), extras = new List<GameObject>();
        readonly List<Transform> browsR = new List<Transform>();
        readonly List<(Transform t, string group, float side)> lids = new List<(Transform, string, float)>();
        string key, nextKey;
        Body shown, next;
        bool behind;                                    // the design has changed again since "next" was started
        Mesh lips, inside;
        float alpha = 1f;
        bool bodyless;

        // What it is doing
        public string anim = "Idle", gait, expression = "Neutral";
        public float groundSpeed;                       // metres per second while a gait is set
        public bool talking;
        public Vector3? lookAt;
        string playing; float playLeft;
        string lastState = "";
        float time, phase, blend = 1f, blink = 2f, talkClock, mouthClock;
        readonly BodyPose pose = new BodyPose(), upper = new BodyPose();
        readonly Quaternion[] now = new Quaternion[Skeleton.Count], from = new Quaternion[Skeleton.Count];
        Vector3 hipsNow, hipsFrom;
        FaceShape face = FaceMeshes.Shape("Neutral", 0f), mouthBuilt;
        Vector2 look, eyes;

        public CharacterView(Transform parent, bool pickable = false)
        {
            this.pickable = pickable;
            root = new GameObject("Body").transform;
            root.SetParent(parent, false);
            scaler = new GameObject("Rig").transform;
            scaler.SetParent(root, false);
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(((Bone)i).ToString()).transform;
                bones[i].SetParent(i == 0 ? scaler : bones[Skeleton.Parent[i]], false);
                now[i] = from[i] = Quaternion.identity;
            }
            time = UnityEngine.Random.value * 10f;
        }

        public void Dispose()
        {
            ClearBuilt(); ClearExtras();
            foreach (var m in materials.Values) Object.Destroy(m);
            materials.Clear();
            Object.Destroy(lips); Object.Destroy(inside);
            Give(key); Give(nextKey); key = nextKey = null;
            if (root != null) Object.Destroy(root.gameObject);
        }

        /// <summary>Shows a design. The old look stays until the new one is ready.</summary>
        public void Set(CharacterDef d)
        {
            def = d;
            var k = Key(d);
            behind = false;
            if (k == key) { if (nextKey != null) { Give(nextKey); nextKey = null; next = null; } }
            else if (nextKey == null) { next = Take(k, d); nextKey = k; }
            else behind = k != nextKey;         // Let the one being built finish: a moving slider would otherwise never show anything.
            Recolor(); Attachments();
        }

        Material Mat(string slot, float smooth, float metallic = 0f)
        {
            var id = slot + "|" + smooth.ToString("0.00") + "|" + metallic.ToString("0.0");
            if (!materials.TryGetValue(id, out var m)) materials[id] = m = Looks.Plain(null, ColorOf(slot), smooth, metallic, alpha);
            return m;
        }

        Color ColorOf(string slot)
        {
            if (slot[0] == '#') return Hex.Parse(slot);
            if (slot != "brows") return CharacterCatalog.Color(def, slot);
            var c = CharacterCatalog.Color(def, "hair") * 0.8f; c.a = 1f;
            return c;
        }

        public void SetAlpha(float a) { if (Mathf.Approximately(a, alpha)) return; alpha = a; Recolor(); }

        /// <summary>Hides the body but keeps its shadow, for the first-person view.</summary>
        public void ShadowOnly(bool on)
        {
            if (bodyless == on) return;
            bodyless = on;
            foreach (var r in renderers) if (r != null) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        void Recolor()
        {
            foreach (var id in new List<string>(materials.Keys))
            {
                var bits = id.Split('|');
                var old = materials[id];
                var m = partSurfaces.TryGetValue(id, out var s) ? Looks.Surface(old, s, alpha) : Looks.Plain(old, ColorOf(bits[0]), Val.Num(bits[1]), Val.Num(bits[2]), alpha);
                if (m == old) continue;
                materials[id] = m;
                foreach (var r in renderers) if (r != null && ReferenceEquals(r.sharedMaterial, old)) r.sharedMaterial = m;
            }
        }

        // ---- Building ----

        void ClearBuilt()
        {
            foreach (var g in built) Object.Destroy(g);
            built.Clear(); lids.Clear(); browsR.Clear();
            renderers.RemoveAll(r => r == null || !extras.Contains(r.gameObject));
        }

        MeshRenderer Piece(Transform parent, string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            Keep(r);
            return r;
        }

        void Keep(Renderer r) { r.shadowCastingMode = bodyless ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On; renderers.Add(r); }

        void Swap()
        {
            ClearBuilt();
            Give(key);
            key = nextKey; shown = next; nextKey = null; next = null;
            var m = shown.model;
            scaler.localScale = Vector3.one * m.scale;
            for (int i = 0; i < bones.Length; i++)
            {
                int p = Skeleton.Parent[i];
                bones[i].localPosition = p < 0 ? m.bindPos[0] : Quaternion.Inverse(m.bindRot[p]) * (m.bindPos[i] - m.bindPos[p]);
            }
            for (int i = 0; i < m.parts.Count; i++)
            {
                var g = new GameObject(m.parts[i].name);
                g.transform.SetParent(scaler, false);
                var r = g.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = shown.parts[i]; r.bones = bones; r.rootBone = bones[0];
                r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.6f);
                r.sharedMaterial = Mat(m.parts[i].slot, m.parts[i].smooth, m.parts[i].metallic);
                Keep(r); built.Add(g);
            }

            var f = m.face;
            var holder = new GameObject("Face").transform;
            holder.SetParent(HeadBone, false);
            holder.localScale = Vector3.one * f.scale;
            built.Add(holder.gameObject);
            for (int side = 1; side >= -1; side -= 2)
            {
                var eye = new GameObject(side > 0 ? "Eye R" : "Eye L").transform;
                eye.SetParent(holder, false);
                eye.localPosition = new Vector3(f.eye.x * side, f.eye.y, f.eye.z); eye.localScale = new Vector3(side, 1, 1);
                foreach (var (part, mesh) in shown.eye) lids.Add((Piece(eye, part.group, mesh, Mat(part.slot, part.smooth)).transform, part.group, side));
                var browHold = new GameObject("Brow hold").transform;
                browHold.SetParent(holder, false); browHold.localScale = new Vector3(side, 1, 1);
                browsR.Add(Piece(browHold, "Brow", shown.brow, Mat("brows", 0.2f)).transform);
            }
            if (lips == null) { lips = new Mesh { name = "Lips", hideFlags = HideFlags.HideAndDontSave }; inside = new Mesh { name = "Mouth", hideFlags = HideFlags.HideAndDontSave }; lips.MarkDynamic(); inside.MarkDynamic(); }
            Piece(holder, "Lips", lips, Mat("lips", 0.45f)); Piece(holder, "Mouth", inside, Mat("#3A1214", 0.1f));
            BuildMouth();
            Attachments();
            Pose(0f);
        }

        void ClearExtras()
        {
            foreach (var g in extras) Object.Destroy(g);
            renderers.RemoveAll(r => r == null || extras.Contains(r.gameObject));
            extras.Clear();
            foreach (var id in partSurfaces.Keys) if (materials.TryGetValue(id, out var m)) { Object.Destroy(m); materials.Remove(id); }
            partSurfaces.Clear();
        }

        string extrasMade = "";

        /// <summary>Shapes the author stuck onto the character.</summary>
        void Attachments()
        {
            if (shown == null || def == null) return;
            var sb = new StringBuilder();
            foreach (var p in def.parts) sb.Append(p.id).Append(p.shape).Append(p.bone).Append(p.mirror);
            var layout = sb.ToString();
            if (layout != extrasMade || extras.Count == 0) { extrasMade = layout; ClearExtras(); foreach (var p in def.parts) { AddExtra(p, false); if (p.mirror) AddExtra(p, true); } }
            foreach (var p in def.parts)
            {
                var id = p.id + "|0|0";
                partSurfaces[id] = p.surface;
                var old = materials.TryGetValue(id, out var o) ? o : null;
                var m = materials[id] = Looks.Surface(old, p.surface, alpha);
                foreach (var g in extras)
                {
                    if (g.name != p.id && g.name != p.id + " mirror") continue;
                    bool flip = g.name != p.id;
                    var q = MathX.Euler(p.rot);
                    g.transform.localPosition = flip ? new Vector3(-p.pos.x, p.pos.y, p.pos.z) : p.pos;
                    g.transform.localRotation = flip ? new Quaternion(q.x, -q.y, -q.z, q.w) : q;
                    g.transform.localScale = flip ? new Vector3(-p.scale.x, p.scale.y, p.scale.z) : p.scale;
                    g.GetComponent<MeshRenderer>().sharedMaterial = m;
                }
            }
        }

        void AddExtra(AttachmentDef p, bool mirror)
        {
            var bone = Skeleton.FromLabel(p.bone);
            if (mirror) bone = Skeleton.Mirror(bone);
            var r = Piece(bones[(int)bone], mirror ? p.id + " mirror" : p.id, Looks.Shape(p.shape), null);
            if (pickable) { var c = r.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = Looks.Shape(p.shape); }
            extras.Add(r.gameObject);
        }

        /// <summary>The object made for an attached shape, so the creator can put handles on it.</summary>
        public Transform PartTransform(string id) { foreach (var g in extras) if (g != null && g.name == id) return g.transform; return null; }
        public string PartFrom(Collider c) => c != null && extras.Contains(c.gameObject) ? c.gameObject.name.Replace(" mirror", "") : null;

        // ---- Doing things ----

        /// <param name="seconds">0 = until something else is played.</param>
        public void Play(string name, float seconds)
        {
            if (seconds <= 0f) { anim = name; playing = null; return; }
            playing = name; playLeft = seconds;
        }
        public void StopPlaying() { playing = null; }
        public string Playing => playing;

        public void Tick(float dt)
        {
            if (next != null)
            {
                if (next.Ready()) Swap();
                else if (next.task == null) { Give(nextKey); bodies.Remove(nextKey); idle.Remove(nextKey); nextKey = null; next = null; }
                if (next == null && behind) Set(def);
            }
            if (shown == null) return;
            if (playing != null && (playLeft -= dt) <= 0f) playing = null;
            Pose(dt);
            Face(dt);
        }

        void Pose(float dt)
        {
            var m = shown.model;
            string action = playing ?? anim;
            bool moving = gait != null;
            string state = moving ? gait + (playing != null && !PoseNames.IsHeld(playing) ? "+" + playing : "") : action;
            if (state != lastState)
            {
                bool first = lastState.Length == 0;
                lastState = state;
                if (state != "Idle") time = 0f;
                blend = first ? 1f : 0f;
                Array.Copy(now, from, now.Length); hipsFrom = hipsNow;
            }
            time += dt;
            if (moving)
            {
                float cycle = (gait == "Run" ? 3.0f : gait == "Sneak" ? 1.5f : 1.58f) * m.scale;
                phase = Mathf.Repeat(phase + groundSpeed * dt / cycle * 2f * Mathf.PI, 2f * Mathf.PI);
            }
            PoseLibrary.Evaluate(moving ? gait : action, time, phase, pose);
            if (moving && playing != null && !PoseNames.IsHeld(playing))
            {
                PoseLibrary.Evaluate(playing, time, phase, upper);
                for (int i = (int)StoryMaker.Bone.Spine; i <= (int)StoryMaker.Bone.HandR; i++) pose.rot[i] = upper.rot[i];
            }

            blend = Mathf.Min(1f, blend + dt / 0.25f);
            float k = blend * blend * (3f - 2f * blend);
            hipsNow = Vector3.Lerp(hipsFrom, pose.hips, k);
            for (int i = 0; i < now.Length; i++) now[i] = Quaternion.Slerp(from[i], MathX.Euler(pose.rot[i]), k);
            bones[0].localPosition = m.bindPos[0] + hipsNow * m.hipHeight;
            for (int i = 0; i < now.Length; i++) bones[i].localRotation = now[i];
            LookAround(dt, action);
        }

        void LookAround(float dt, string action)
        {
            var want = Vector2.zero;
            bool can = gait != null || !(action == "Sleep" || action == "Lie down" || action == "Fall down" || action == "Cry");
            if (lookAt.HasValue && can)
            {
                var p = root.InverseTransformPoint(lookAt.Value) - new Vector3(0, Height * 0.92f, 0);
                float yaw = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, pitch = -Mathf.Atan2(p.y, new Vector2(p.x, p.z).magnitude) * Mathf.Rad2Deg;
                if (Mathf.Abs(yaw) < 115f) want = new Vector2(Mathf.Clamp(yaw, -65f, 65f), Mathf.Clamp(pitch, -30f, 30f));
            }
            look = Vector2.Lerp(look, want, 1f - Mathf.Exp(-5f * dt));
            eyes = new Vector2(Mathf.Clamp(want.x - look.x, -24f, 24f), Mathf.Clamp(want.y - look.y, -14f, 14f));
            if (look.sqrMagnitude < 0.01f) return;
            var neck = bones[(int)StoryMaker.Bone.Neck]; var head = HeadBone;
            neck.localRotation = MathX.Euler(look.y * 0.3f, look.x * 0.35f, 0) * neck.localRotation;
            head.localRotation = MathX.Euler(look.y * 0.6f, look.x * 0.55f, 0) * head.localRotation;
        }

        void Face(float dt)
        {
            blink -= dt;
            if (blink < -0.16f) blink = UnityEngine.Random.Range(1.8f, 5.5f);
            float open = blink < 0f ? 0f : 1f, talk = 0f;
            string action = playing ?? anim;
            if (action == "Sleep") open = 0f;
            if (talking || action == "Sing" || action == "Laugh")
            {
                talkClock += dt;
                talk = 0.12f + 0.55f * Mathf.Abs(Mathf.Sin(talkClock * 9.5f)) * (0.55f + 0.45f * Mathf.Sin(talkClock * 3.7f + 1f));
            }
            var want = FaceMeshes.Shape(expression, talk);
            want.lids *= open;
            float lid = Mathf.Lerp(face.lids, want.lids, 1f - Mathf.Exp(-34f * dt));
            face = FaceShape.Lerp(face, want, 1f - Mathf.Exp(-(talk > 0f ? 22f : 9f) * dt));
            face.lids = lid;

            var f = shown.model.face;
            foreach (var (t, group, side) in lids)
                t.localRotation = group == "gaze" ? MathX.Euler(eyes.y, eyes.x * side, 0) : FaceMeshes.LidRotation(f, group, face.lids);
            foreach (var b in browsR) { b.localPosition = f.browPos + Vector3.up * (face.browRaise * 0.006f); b.localRotation = FaceMeshes.BrowRotation(f, face.browAngle); }

            mouthClock -= dt;
            if (mouthClock > 0f) return;
            if (Mathf.Abs(face.open - mouthBuilt.open) + Mathf.Abs(face.smile - mouthBuilt.smile) + Mathf.Abs(face.wide - mouthBuilt.wide) < 0.03f) return;
            mouthClock = 0.03f;
            BuildMouth();
        }

        void BuildMouth()
        {
            mouthBuilt = face;
            var m = FaceMeshes.Mouth(shown.model.face, face);
            Looks.Fill(lips, m.lips); Looks.Fill(inside, m.inside);
        }
    }
}
