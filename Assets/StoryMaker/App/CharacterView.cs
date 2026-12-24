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
            // The hands closed around something: 1 = right, 2 = left, 3 = both. Made when first needed.
            readonly Task<SkinPart>[] closing = new Task<SkinPart>[4];
            readonly Mesh[] closed = new Mesh[5];

            /// <param name="which">1 = the right one closed, 2 = the left one, 3 = both, 4 = a cigarette in the right one.</param>
            public Mesh Hands(int which, CharacterDef def)
            {
                if (closed[which] != null) return closed[which];
                if (closing[which] == null) { var copy = StoryJson.Clone(def); closing[which] = Task.Run(() => which == Pinched ? CharacterBuilder.Smoker(copy) : CharacterBuilder.Grip(copy, (which & 1) != 0, (which & 2) != 0)); }
                if (!closing[which].IsCompleted || closing[which].IsFaulted) return null;
                closed[which] = Looks.ToMesh(closing[which].Result.mesh, "Hands"); closed[which].bindposes = parts[0].bindposes;
                return closed[which];
            }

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
                foreach (var m in closed) if (m != null) Object.Destroy(m);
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
        Mesh lips, inside, teeth;
        float alpha = 1f;
        bool bodyless;

        // What it is doing
        public string anim = "Idle", gait, expression = "Neutral";
        public float groundSpeed;                       // metres per second while a gait is set
        public bool talking;
        public Vector3? lookAt;
        string playing; float playLeft; int strikes;
        string lastState = "", lastPose = "";
        float since, struck, turned, time, phase, blend = 1f, blink = 2f, talkClock, mouthClock;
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
            ClearBuilt(); ClearExtras(); ClearHeld(); PutOut();
            foreach (var m in materials.Values) Object.Destroy(m);
            materials.Clear();
            Object.Destroy(lips); Object.Destroy(inside); Object.Destroy(teeth);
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
            if (!materials.TryGetValue(id, out var m)) materials[id] = m = Paint(null, slot, smooth, metallic);
            return m;
        }

        Material Paint(Material old, string slot, float smooth, float metallic) => slot == "skin" ? Looks.Skin(old, FaceMeshes.Slot(def, slot), smooth, metallic, alpha) : Looks.Plain(old, FaceMeshes.Slot(def, slot), smooth, metallic, alpha);

        public void SetAlpha(float a) { if (Mathf.Approximately(a, alpha)) return; alpha = a; Recolor(); PaintHeld(); }

        /// <summary>Hides the body but keeps its shadow, for the first-person view.</summary>
        public void ShadowOnly(bool on)
        {
            if (bodyless == on) return;
            bodyless = on;
            foreach (var r in renderers) if (r != null) r.shadowCastingMode = on && r != hands ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            ShowHands();
        }

        /// <summary>Takes them off the screen altogether, like someone inside a car.</summary>
        public void Hide(bool on) => scaler.gameObject.SetActive(!on);

        void Recolor()
        {
            foreach (var id in new List<string>(materials.Keys))
            {
                var bits = id.Split('|');
                var old = materials[id];
                var m = partSurfaces.TryGetValue(id, out var s) ? Looks.Surface(old, s, alpha) : Paint(old, bits[0], Val.Num(bits[1]), Val.Num(bits[2]));
                if (m == old) continue;
                materials[id] = m;
                foreach (var r in renderers) if (r != null && ReferenceEquals(r.sharedMaterial, old)) r.sharedMaterial = m;
            }
        }

        // ---- Building ----

        void ClearBuilt()
        {
            foreach (var g in built) Object.Destroy(g);
            built.Clear(); lids.Clear(); browsR.Clear(); hands = null;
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
                if (g.name == "Hands") { hands = r; openHands = shown.parts[i]; r.shadowCastingMode = ShadowCastingMode.On; }
            }
            upperArm = (m.bindPos[(int)StoryMaker.Bone.ForearmR] - m.bindPos[(int)StoryMaker.Bone.UpperArmR]).magnitude;
            foreArm = (m.bindPos[(int)StoryMaker.Bone.HandR] - m.bindPos[(int)StoryMaker.Bone.ForearmR]).magnitude;
            palm = CharacterBuilder.Palm(def); fingers = CharacterBuilder.Fingers(def); PlaceHeld(); PutOut(); ShowHands();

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
            if (lips == null)
            {
                Mesh Moving(string name) { var made = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave }; made.MarkDynamic(); return made; }
                lips = Moving("Lips"); inside = Moving("Mouth"); teeth = Moving("Teeth");
            }
            Piece(holder, "Lips", lips, Mat("lips", 0.45f)); Piece(holder, "Mouth", inside, Mat(FaceMeshes.Inside, 0.1f)); Piece(holder, "Teeth", teeth, Mat(FaceMeshes.Teeth, 0.6f));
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

        // ---- Weapons ----

        public bool ready;                              // weapon up, or fists
        public bool fists;                              // fights without a weapon
        public bool down;                               // defeated, so the eyes stay shut
        public Vector3? aimAt;
        public float stride;                            // degrees between where they face and where they go
        WeaponDef held; WeaponKind heldKind = Weapons.Fists; List<SceneObject> heldLook; float drawn = 1f, kick;
        Transform holder; readonly List<(Renderer r, SurfaceDef look)> heldParts = new List<(Renderer, SurfaceDef)>();
        SkinnedMeshRenderer hands; Mesh openHands; int handsShown;
        readonly Renderer[] forearms = new Renderer[2]; Material sleeve;
        Vector3 palm; float upperArm = 0.27f, foreArm = 0.25f, lift, calm;
        bool viewed;

        public WeaponKind HeldKind => heldKind;
        public bool Armed => held != null;

        /// <summary>Puts a weapon in the right hand. Null for nothing.</summary>
        public void Wield(WeaponDef w, Story story)
        {
            ClearHeld();
            held = w; heldKind = Weapons.KindOf(w, story); drawn = 0f; kick = 0f;
            heldLook = Weapons.Parts(w, story);
            if (heldLook != null)
            {
                holder = new GameObject("Held").transform;
                holder.SetParent(bones[(int)StoryMaker.Bone.HandR], false);
                // The look's own turn is its author's business; where it stood in the room isn't.
                var middle = new GameObject("Look").transform;
                middle.SetParent(holder, false);
                PutTogether(heldLook, middle, heldParts);
            }
            PlaceHeld(); ShowHands();
        }

        void PutTogether(List<SceneObject> look, Transform home, List<(Renderer r, SurfaceDef look)> parts)
        {
            var made = new Dictionary<string, Transform>();
            foreach (var o in look)
            {
                var g = new GameObject(o.name).transform;
                bool top = !made.TryGetValue(o.parent ?? "", out var parent);
                g.SetParent(top ? home : parent, false);
                bool first = o == look[0];
                g.localPosition = first ? Vector3.zero : top ? o.pos - look[0].pos : o.pos;
                g.localRotation = first ? Quaternion.identity : MathX.Euler(o.rot); g.localScale = o.scale;
                made[o.id] = g;
                if (o.effect != null) Effects.Loop(g, o.effect.effect, o.effect.size, o.effect.color);
                if (o.shape == null) continue;
                g.gameObject.AddComponent<MeshFilter>().sharedMesh = Looks.Shape(o.shape.shape);
                var r = g.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial = Looks.Surface(null, o.shape.surface, alpha);
                parts.Add((r, o.shape.surface));
            }
        }

        void ClearHeld()
        {
            foreach (var (r, _) in heldParts) if (r != null) Object.Destroy(r.sharedMaterial);
            heldParts.Clear();
            if (holder != null) Object.Destroy(holder.gameObject);
            holder = null; held = null; heldKind = Weapons.Fists;
            for (int i = 0; i < 2; i++) { if (forearms[i] != null) Object.Destroy(forearms[i].gameObject); forearms[i] = null; }
            Object.Destroy(sleeve); sleeve = null;
        }

        void PaintHeld()
        {
            foreach (var (r, look) in heldParts) r.sharedMaterial = Looks.Surface(r.sharedMaterial, look, alpha);
            foreach (var (r, look) in cigaretteParts) r.sharedMaterial = Looks.Surface(r.sharedMaterial, look, alpha);
        }

        /// <summary>The weapon keeps its real size however big or small the person is.</summary>
        float HeldSize => held == null ? 1f : Mathf.Clamp(held.size, 0.05f, 10f) / (shown != null ? shown.model.scale : 1f);

        void PlaceHeld()
        {
            if (holder == null) return;
            holder.localPosition = Holding.Origin(heldKind, palm, HeldSize); holder.localRotation = Holding.InHand(heldKind.hold); holder.localScale = Vector3.one * HeldSize;
        }

        /// <summary>Hides what is in their hand for a moment, for things that have just been thrown.</summary>
        public void Empty(bool on) { if (holder != null) holder.gameObject.SetActive(!on); }

        /// <summary>Where shots come out.</summary>
        public Vector3 Muzzle => holder != null ? holder.TransformPoint(heldKind.muzzle) : bones[(int)StoryMaker.Bone.HandR].position;
        public Vector3 Pointing => holder != null ? holder.TransformDirection(Vector3.right) : root.forward;
        public void Kick(float strength) => kick = Mathf.Min(1.5f, kick + strength);

        /// <summary>Open or closed hands, and whether the first-person arms are there.</summary>
        void ShowHands()
        {
            if (hands == null) return;
            int want = 0;
            if (held != null) want = 1 | (heldKind.hold != Hold.Blade && heldKind.hold != Hold.Staff && heldKind.hold != Hold.Thrown && (lift > 0.2f || Holding.IsLong(heldKind) || viewed) && !(viewed && heldKind.hold == Hold.Bow) ? 2 : 0);
            else if (fists && ready) want = 3;
            else if (Smokes) want = Pinched;
            var m = want == 0 ? openHands : shown.Hands(want, def);
            handsShown = m == null ? -1 : want;
            if (m == null) m = openHands;
            if (hands.sharedMesh != m) hands.sharedMesh = m;
            bool see = viewed && (held != null || fists && ready);
            hands.shadowCastingMode = bodyless && !see ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < 2; i++)
            {
                if (see && forearms[i] == null)
                {
                    if (sleeve == null) sleeve = Looks.Plain(null, CharacterBuilder.Sleeve(def, CharacterCatalog.Style(def, "top")) > 0.75f ? CharacterCatalog.Color(def, "top") : CharacterCatalog.Color(def, "skin"), 0.3f, 0f);
                    forearms[i] = Looks.Attach(bones[(int)(i == 0 ? StoryMaker.Bone.ForearmR : StoryMaker.Bone.ForearmL)], "Forearm", Looks.Shape("Cut cone"), sleeve);
                    var t = forearms[i].transform;
                    t.localPosition = new Vector3(0, -foreArm * 0.5f, 0); t.localRotation = Quaternion.Euler(180, 0, 0); t.localScale = new Vector3(0.1f, foreArm, 0.1f);
                    // Rounds off the wrist, so it can bend without a gap.
                    var joint = Looks.Attach(t, "Wrist", Looks.Shape("Sphere"), sleeve).transform;
                    joint.localPosition = new Vector3(0, 0.5f, 0); joint.localScale = new Vector3(0.57f, 0.064f / foreArm, 0.57f);
                }
                if (forearms[i] != null) forearms[i].gameObject.SetActive(see && (i == 0 || (want & 2) != 0));
            }
        }

        Vector3 Shoulder(StoryMaker.Bone b) => scaler.InverseTransformPoint(bones[(int)b].position);

        /// <summary>After the pose: puts the hands where the weapon needs them.</summary>
        void HoldUp(float dt)
        {
            if (viewed) { viewed = false; for (int i = 0; i < 2; i++) { int b = (int)(i == 0 ? StoryMaker.Bone.UpperArmR : StoryMaker.Bone.UpperArmL); bones[b].localPosition = armHome[i]; } }
            drawn = Mathf.MoveTowards(drawn, 1f, dt / 0.25f); kick = Mathf.MoveTowards(kick, 0f, dt / 0.16f * Mathf.Max(0.3f, kick));
            bool points = held != null && Holding.Points(heldKind.hold);
            lift = Mathf.MoveTowards(lift, ready && points ? 1f : 0f, dt / 0.18f);
            bool own = playing == null && (ready || gait != null && gait != "Fall" || gait == null && anim == "Idle") || playing == "Hurt";
            calm = Mathf.MoveTowards(calm, own && !down ? 1f : 0f, dt / 0.2f);
            ShowHands();
            if (held == null) return;
            Vector3 r = Shoulder(StoryMaker.Bone.UpperArmR), l = Shoulder(StoryMaker.Bone.UpperArmL);
            float reach = (upperArm + foreArm) / 0.515f, weight; var dir = Vector3.forward;
            if (aimAt.HasValue)
            {
                var d = scaler.InverseTransformPoint(aimAt.Value) - (r + l) / 2;
                float yaw = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -50f, 50f), pitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -65f, 60f);
                dir = MathX.Euler(pitch, yaw, 0) * Vector3.forward;
            }
            bool two = true;
            if (playing != null && Holding.Strike(playing, r, l, dir, reach, struck, out var f, out weight)) two = false;
            else
            {
                bool carry = Holding.Carry(heldKind.hold, r, l, reach, out var low);
                var aim = Holding.Aim(heldKind.hold, r, l, dir, reach);
                if (kick > 0f) aim = new Holding.Frame(aim.grip + (aim.up * 0.02f - aim.dir * 0.05f) * kick, aim.dir + aim.up * (0.12f * kick), aim.up);
                f = carry ? Holding.Frame.Lerp(low, aim, lift) : aim;
                weight = carry ? calm : calm * lift;
            }
            if (weight > 0.001f) Bend(f, r, l, two, weight);
        }

        void Bend(Holding.Frame f, Vector3 r, Vector3 l, bool two, float weight)
        {
            var h = Holding.Reach(heldKind, f, HeldSize, palm, r, l, upperArm, foreArm, two);
            Arm(StoryMaker.Bone.UpperArmR, h.right, h.rightHand, weight);
            if (h.useLeft) Arm(StoryMaker.Bone.UpperArmL, h.left, h.leftHand, weight);
        }

        void Arm(StoryMaker.Bone b, ArmReach.Bend x, Quaternion hand, float weight)
        {
            var space = scaler.rotation; int i = (int)b;
            bones[i].rotation = Quaternion.Slerp(bones[i].rotation, space * x.upper, weight);
            bones[i + 1].rotation = Quaternion.Slerp(bones[i + 1].rotation, space * x.lower, weight);
            bones[i + 2].rotation = Quaternion.Slerp(bones[i + 2].rotation, space * hand, weight);
        }

        readonly Vector3[] armHome = new Vector3[2];

        /// <summary>First person: arms and weapon in front of the camera. Call after the camera has moved.</summary>
        public void InView(Transform eye, float sway)
        {
            if (shown == null || held == null && !(fists && ready)) return;
            if (!viewed) for (int i = 0; i < 2; i++) armHome[i] = bones[(int)(i == 0 ? StoryMaker.Bone.UpperArmR : StoryMaker.Bone.UpperArmL)].localPosition;
            viewed = true;
            ShowHands();
            string strike = PoseNames.IsFight(playing) && playing != "Hurt" ? playing : null; float t = struck;
            float k = shown.model.scale;
            Vector3 At(Vector3 p) => scaler.InverseTransformPoint(eye.TransformPoint(p * k));
            Vector3 Way(Vector3 d) => scaler.InverseTransformDirection(eye.TransformDirection(d));
            var v = Holding.View(heldKind, strike, t, Mathf.Min(1f, kick));
            v.grip += new Vector3(Mathf.Sin(phase) * 0.012f, Mathf.Sin(phase * 2f) * 0.007f, 0) * sway + Vector3.down * (0.3f * (1f - drawn) * (1f - drawn));
            var f = new Holding.Frame(At(v.grip), Way(v.dir), Way(v.up));
            // The shoulders come along if an arm would otherwise be too short. Nobody can see them.
            float longest = (upperArm + foreArm) * 0.93f;
            Vector3 Move(StoryMaker.Bone b, Vector3 from, Vector3 to)
            {
                var s = At(from); var d = to - s;
                if (d.magnitude > longest) s = to - d.normalized * longest;
                bones[(int)b].position = scaler.TransformPoint(s);
                return s;
            }
            var turn = f.Rotation;
            var r = Move(StoryMaker.Bone.UpperArmR, new Vector3(0.2f, -0.3f, -0.05f), f.grip);
            var l = Move(StoryMaker.Bone.UpperArmL, new Vector3(-0.2f, -0.3f, -0.05f), held == null ? At(Holding.LeftFist(strike, t)) : f.grip + turn * ((heldKind.support - heldKind.grip) * HeldSize));
            // The hand on a bowstring would be in front of the eyes, so it stays out of view.
            bool two = held == null || heldKind.hold != Hold.Bow;
            if (!two) bones[(int)StoryMaker.Bone.UpperArmL].position = eye.position - eye.up * 2f;
            Bend(f, r, l, two, 1f);
            if (held == null) { var b = Holding.Fist(l, At(Holding.LeftFist(strike, t)), -1, upperArm, foreArm, palm, out var hand); Arm(StoryMaker.Bone.UpperArmL, b, hand, 1f); }
        }

        // ---- Smoking ----

        const int Pinched = 4;
        bool Smokes => held == null && !bodyless && !down && (Smoking.Is(anim) || Smoking.Is(playing));
        Transform cigarette; readonly List<(Renderer r, SurfaceDef look)> cigaretteParts = new List<(Renderer, SurfaceDef)>();
        Vector3 fingers; float drawing, ember;

        /// <summary>A cigarette in the hand of whoever smokes, and that hand to the lips every now and then.</summary>
        void Smoke(float dt)
        {
            if (!Smokes) { if (cigarette != null) PutOut(); return; }
            float k = shown.model.scale;
            if (cigarette == null)
            {
                cigarette = new GameObject("Cigarette").transform;
                cigarette.SetParent(bones[(int)StoryMaker.Bone.HandR], false);
                cigarette.localPosition = fingers; cigarette.localScale = Vector3.one / k;
                PutTogether(Smoking.Cigarette(), cigarette, cigaretteParts);
            }
            string act = playing ?? anim; bool own = Smoking.Is(act) && gait == null && !ready;
            drawing = Mathf.MoveTowards(drawing, own ? 1f : 0f, dt / 0.35f);
            if (drawing > 0f)
            {
                var f = shown.model.face; var facing = Quaternion.Inverse(scaler.rotation) * HeadBone.rotation;
                var lips = scaler.InverseTransformPoint(HeadBone.TransformPoint(new Vector3(0, f.mouthY, f.Z(0, f.mouthY) - 0.004f) * f.scale));
                float reach = (upperArm + foreArm) / 0.515f; Vector3 right = Shoulder(StoryMaker.Bone.UpperArmR), left = Shoulder(StoryMaker.Bone.UpperArmL);
                Smoking.Hand(act, time, right, lips, facing, reach, fingers, out var wrist, out var hand, out var elbow);
                var bend = ArmReach.Solve(right, wrist, elbow, upperArm, foreArm);
                Arm(StoryMaker.Bone.UpperArmR, bend, hand, drawing);
                if (act == Smoking.Leaning)
                {
                    Smoking.Cradle(bend.elbow, reach, out wrist, out hand, out elbow);
                    Arm(StoryMaker.Bone.UpperArmL, ArmReach.Solve(left, wrist, elbow, upperArm, foreArm), hand, drawing);
                }
                if (own && dt > 0f && Smoking.Blows(time - dt, time)) Effects.Burst(HeadBone, scaler.TransformPoint(lips + facing * new Vector3(0, 0, 0.012f)), "Breath", 1f, new Color(1f, 1f, 1f, alpha), Smoking.BlowsFor, HeadBone.rotation * new Vector3(-0.15f, 0.06f, 1f));
            }
            float want = own ? Mathf.Round(Smoking.Draw(time) * 8f) / 8f : 0f;
            if (want == ember) return;
            ember = want;
            foreach (var (r, look) in cigaretteParts) if (r.name == "Ember") { look.glow = 3.2f + 5f * ember; r.sharedMaterial = Looks.Surface(r.sharedMaterial, look, alpha); }
        }

        void PutOut()
        {
            foreach (var (r, _) in cigaretteParts) if (r != null) Object.Destroy(r.sharedMaterial);
            cigaretteParts.Clear();
            if (cigarette != null) Object.Destroy(cigarette.gameObject);
            cigarette = null; drawing = ember = 0f;
        }

        // ---- Doing things ----

        /// <param name="seconds">0 = until something else is played.</param>
        public void Play(string name, float seconds)
        {
            if (seconds <= 0f) { anim = name; playing = null; return; }
            playing = name; playLeft = seconds;
        }
        /// <summary>An attack, which starts again if the same one is still going.</summary>
        public void Strike(string name, float seconds) { playing = name; playLeft = seconds; strikes++; struck = 0f; }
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
            bool up = ready && (held != null || fists);
            string stance = up ? held == null ? "Guard" : Holding.Points(heldKind.hold) ? "Aim" : "On guard" : null, over = playing ?? stance;
            string action = over ?? anim;
            bool moving = gait != null, overlay = moving && over != null && !PoseNames.IsHeld(over);
            string state = moving ? gait + (overlay ? "+" + over : "") : action;
            if (PoseNames.IsFight(playing)) state += strikes;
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
                phase = Mathf.Repeat(phase + (Mathf.Abs(stride) > 100f ? -1f : 1f) * groundSpeed * dt / cycle * 2f * Mathf.PI, 2f * Mathf.PI);
            }
            if (state != lastPose) { lastPose = state; if (overlay) since = 0f; }
            since += dt; struck += dt;
            bool fight = PoseNames.IsFight(playing);                    // keeps its own time, so starting to walk doesn't start it again
            PoseLibrary.Evaluate(moving ? gait : action, fight ? struck : time, phase, pose);
            if (overlay)
            {
                PoseLibrary.Evaluate(over, fight ? struck : since, phase, upper);
                for (int i = (int)StoryMaker.Bone.Spine; i <= (int)StoryMaker.Bone.HandR; i++) pose.rot[i] = upper.rot[i];
            }

            // Walking sideways or backwards: the legs turn the way they go and the chest stays put.
            float side = !moving ? 0f : Mathf.Abs(stride) > 100f ? stride - 180f * Mathf.Sign(stride) : stride;
            turned = Mathf.MoveTowards(turned, side * 0.8f, 400f * dt);
            if (turned != 0f) { pose.rot[0].y += turned; pose.rot[(int)StoryMaker.Bone.Spine].y -= turned; }

            blend = Mathf.Min(1f, blend + dt / (PoseNames.IsFight(playing) ? 0.07f : 0.25f));
            float k = blend * blend * (3f - 2f * blend);
            hipsNow = Vector3.Lerp(hipsFrom, pose.hips, k);
            for (int i = 0; i < now.Length; i++) now[i] = Quaternion.Slerp(from[i], MathX.Euler(pose.rot[i]), k);
            bones[0].localPosition = m.bindPos[0] + hipsNow * m.hipHeight;
            for (int i = 0; i < now.Length; i++) bones[i].localRotation = now[i];
            LookAround(dt, action);
            HoldUp(dt);
            Smoke(dt);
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
            if (action == "Sleep" || down) open = 0f;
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
            Looks.Fill(lips, m.lips); Looks.Fill(inside, m.inside); Looks.Fill(teeth, m.teeth);
        }
    }
}
