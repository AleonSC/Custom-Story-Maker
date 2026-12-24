using System;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace StoryMaker
{
    /// <summary>One scene object made visible: its shape, person, light, sound, text or effect, plus editor helpers.</summary>
    public sealed class ObjectView
    {
        public readonly World world;
        public readonly GameObject go;
        public readonly Transform t;
        public SceneObject data { get; private set; }
        public string signature;

        // Shapes
        MeshFilter filter; MeshRenderer renderer; Material material; string fitKey;
        Collider solid; string solidShape = ""; bool solidPhysics;
        public Rigidbody body { get; private set; }
        // Everything else
        public CharacterView person { get; private set; }
        CapsuleCollider personBox;
        public Light lamp { get; private set; }
        TextMesh words; Material wordsMat; BoxCollider wordsBox;
        public AudioSource sound { get; private set; }
        string soundName;
        GameObject effect; string effectKey;
        MeshRenderer area; Material areaMat; Collider areaPick; string areaShape;

        /// <summary>Multiplied into the object's own scale, for popping in and out.</summary>
        public float pop = 1f;
        /// <summary>0 = invisible, 1 = solid. Passed down to children by <see cref="World.Fade"/>.</summary>
        public float alpha = 1f;
        public string motion = "Stop"; public float motionSpeed = 1f, motionAmount = 1f;
        float motionTime;
        readonly float seed = Random.value * 90f;

        public ObjectView(World world, SceneObject o)
        {
            this.world = world; data = o;
            go = new GameObject(o.name);
            t = go.transform;
            t.SetParent(world.root, false);
        }

        public void Dispose()
        {
            person?.Dispose();
            Looks.Return(fitKey);
            Object.Destroy(material); Object.Destroy(wordsMat); Object.Destroy(areaMat);
            if (solid != null) world.Forget(solid);
            if (areaPick != null) world.Forget(areaPick);
            if (personBox != null) world.Forget(personBox);
            if (wordsBox != null) world.Forget(wordsBox);
            if (go != null) Object.Destroy(go);
        }

        // ---- Position ----

        public void SetParent(Transform p) { if (t.parent != p) t.SetParent(p, false); }

        public void Place()
        {
            if (body != null && !body.isKinematic) return;           // physics is in charge
            t.localPosition = data.pos; t.localRotation = MathX.Euler(data.rot);
            t.localScale = data.scale * pop;
        }

        /// <summary>Puts the object somewhere in the world and remembers it.</summary>
        public void MoveTo(Vector3 worldPos, Quaternion? worldRot = null)
        {
            t.position = worldPos;
            if (worldRot.HasValue) t.rotation = worldRot.Value;
            if (body != null) { body.position = worldPos; if (worldRot.HasValue) body.rotation = worldRot.Value; }
            Remember();
            PropMoves.Settle(data);
        }

        /// <summary>Copies where the object is now back into the scene data.</summary>
        public void Remember() { data.pos = t.localPosition; data.rot = t.localEulerAngles; }

        /// <summary>The middle of the object in the world, for looking at and placing effects.</summary>
        public Vector3 Centre
        {
            get
            {
                if (person != null) return t.position + Vector3.up * (person.Height * 0.55f);
                if (data.kind == ObjKind.Group && Bounds(out var b)) return b.center;
                if (renderer != null) return renderer.bounds.center;
                return t.position;
            }
        }
        public Vector3 Eyes => person != null ? person.HeadBone.position + Vector3.up * (0.09f * person.Height / 1.75f) : Centre;

        /// <summary>World bounds of the object and everything attached to it.</summary>
        public bool Bounds(out Bounds b)
        {
            b = new Bounds(t.position, Vector3.zero); bool any = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.gameObject.layer == Looks.HandleLayer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return any;
        }

        // ---- Applying data ----

        public void Apply(SceneObject o)
        {
            data = o; go.name = o.name;
            Place();
            ApplyLook();
        }

        public void ApplyLook()
        {
            switch (data.kind)
            {
                case ObjKind.Shape: if (data.shape != null) Shape(data.shape); break;
                case ObjKind.Character: if (data.actor != null) Person(data.actor); break;
                case ObjKind.Light: if (data.light != null) Lamp(data.light); break;
                case ObjKind.Text: if (data.text != null) Words(data.text); break;
                case ObjKind.Effect: if (data.effect != null) Effect(data.effect); break;
                case ObjKind.Sound: if (data.sound != null) Sound(data.sound); break;
                case ObjKind.Trigger: if (data.trigger != null && world.editing) Area(data.trigger); break;
            }
        }

        public float Shown => world.editing && world.Ghosted(data) ? 0.35f : alpha;

        void Shape(ShapeDef s)
        {
            if (filter == null)
            {
                filter = go.AddComponent<MeshFilter>(); renderer = go.AddComponent<MeshRenderer>();
            }
            // Patterned shapes get a mesh whose texture isn't stretched; plain ones can all share.
            string old = fitKey;
            if (s.surface.pattern != "Plain" && s.surface.pattern != "") filter.sharedMesh = Looks.Fit(s.shape, t.lossyScale, s.surface.pattern, s.surface.tiling, out fitKey);
            else { filter.sharedMesh = Looks.Shape(s.shape); fitKey = null; }
            Looks.Return(old);
            PaintNow();
            Solid(s);
        }

        /// <summary>Updates colours only.</summary>
        public void PaintNow()
        {
            if (renderer != null && data.shape != null)
            {
                material = Looks.Surface(material, data.shape.surface, Shown);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = data.shape.surface.color.a * Shown > 0.5f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            person?.SetAlpha(Shown);
            if (words != null) { var c = data.text.color; c.a *= Shown; words.color = c; }
        }

        void Solid(ShapeDef s)
        {
            bool want = s.solid || s.physics || world.editing, physics = s.physics && !world.editing;
            if (!want) { DropSolid(); }
            else if (solid == null || solidShape != s.shape || solidPhysics != physics)
            {
                DropSolid();
                solidShape = s.shape; solidPhysics = physics;
                var scale = t.lossyScale;
                bool box = s.shape == "Cube" || s.shape == "Wall" || s.shape == "Floor" || s.shape == "Flat panel";
                bool ball = s.shape == "Sphere" && physics && Mathf.Abs(scale.x - scale.y) + Mathf.Abs(scale.x - scale.z) < 0.02f * scale.x;
                if (box) solid = go.AddComponent<BoxCollider>();
                else if (ball) solid = go.AddComponent<SphereCollider>();
                else { var m = go.AddComponent<MeshCollider>(); m.convex = physics; m.sharedMesh = Looks.Shape(s.shape); solid = m; }
                world.Remember(solid, this);
            }
            if (physics && body == null) { body = go.AddComponent<Rigidbody>(); body.mass = Mathf.Clamp(s.mass, 0.01f, 1000f); body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; }
        }

        void DropSolid()
        {
            if (solid == null) return;
            world.Forget(solid); Object.DestroyImmediate(solid); solid = null; solidShape = "";
        }

        /// <summary>Lets go of a shape so it falls, and gives it a push.</summary>
        public void Drop(Vector3 push)
        {
            if (data.shape == null) return;
            data.shape.physics = true; data.shape.solid = true;
            PropMoves.Halt(data); held = false;
            Solid(data.shape);
            body.isKinematic = false;
            body.AddForce(push, ForceMode.VelocityChange);
            var turn = new Vector3(push.z, 0, -push.x);
            if (turn != Vector3.zero) body.AddTorque(turn * 0.6f, ForceMode.VelocityChange);
        }

        void Person(ActorDef a)
        {
            var design = world.story.Character(a.design);
            if (person == null)
            {
                person = new CharacterView(t);
                go.layer = Looks.PeopleLayer;
                personBox = go.AddComponent<CapsuleCollider>();
                world.Remember(personBox, this);
            }
            person.Set(design ?? Missing);
            if (world.editing) person.StopPlaying();
            person.anim = a.anim; person.expression = a.expression;
            person.SetAlpha(Shown);
            FitPerson();
        }
        static readonly CharacterDef Missing = CharacterCatalog.BaseMale("Missing");

        /// <summary>Whether people and shots bump into them.</summary>
        public void Standing(bool on) { if (personBox != null) personBox.enabled = on; }

        void FitPerson()
        {
            float h = person.Height;
            if (Mathf.Approximately(personBox.height, h)) return;
            personBox.height = h; personBox.radius = 0.24f * h / 1.7f; personBox.center = new Vector3(0, h / 2, 0);
        }

        void Lamp(LightDef l)
        {
            if (lamp == null) { lamp = go.AddComponent<Light>(); }
            lamp.type = l.spot ? LightType.Spot : LightType.Point;
            lamp.color = l.color; lamp.range = Mathf.Max(0.1f, l.range); lamp.spotAngle = Mathf.Clamp(l.angle, 5f, 170f); lamp.innerSpotAngle = lamp.spotAngle * 0.6f;
            lamp.shadows = l.shadows ? LightShadows.Soft : LightShadows.None;
            lamp.intensity = l.intensity * Shown;
        }

        void Words(TextDef d)
        {
            if (words == null)
            {
                var g = new GameObject("Words");
                g.transform.SetParent(t, false);
                g.transform.localRotation = new Quaternion(0, 1, 0, 0);          // so the writing faces the way the object does
                words = g.AddComponent<TextMesh>();
                words.font = Looks.Font; words.fontSize = 72; words.anchor = TextAnchor.MiddleCenter; words.alignment = TextAlignment.Center; words.richText = false;
                wordsMat = Looks.Text();
                var r = g.GetComponent<MeshRenderer>();
                r.sharedMaterial = wordsMat; r.shadowCastingMode = ShadowCastingMode.Off;
                if (world.editing) { wordsBox = go.AddComponent<BoxCollider>(); world.Remember(wordsBox, this); }
            }
            words.text = d.text; words.characterSize = d.size * 10f / words.fontSize;
            var c = d.color; c.a *= Shown; words.color = c;
            if (wordsBox == null) return;
            int longest = 1, lines = 1, run = 0;
            foreach (var ch in d.text ?? "") { if (ch == '\n') { lines++; run = 0; } else longest = Mathf.Max(longest, ++run); }
            wordsBox.size = new Vector3(longest * d.size * 0.56f, lines * d.size * 1.15f, 0.06f);
        }

        void Effect(EffectDef e)
        {
            bool on = e.autoplay || world.editing;
            var key = on ? e.effect + "|" + e.size + "|" + Hex.Of(e.color) : "";
            if (key == effectKey) return;
            effectKey = key;
            if (effect != null) Object.Destroy(effect);
            effect = on ? Effects.Loop(t, e.effect, Mathf.Clamp(e.size, 0.05f, 20f), e.color) : null;
        }

        void Sound(SoundDef s)
        {
            if (world.editing) return;
            if (sound == null) { sound = go.AddComponent<AudioSource>(); sound.playOnAwake = false; }
            sound.loop = s.loop; sound.volume = s.volume;
            AudioBank.Position(sound, true, s.radius);
            if (soundName == s.sound) return;
            soundName = s.sound;
            if (s.autoplay) PlaySound();
        }

        public void PlaySound() => AudioBank.Get(data.sound.sound, c => { if (sound == null) return; sound.clip = c; if (go.activeInHierarchy) sound.Play(); });

        // ---- Trigger areas (editor only) ----

        void Area(TriggerDef d)
        {
            if (!d.HasArea) { if (area != null) area.gameObject.SetActive(false); return; }
            string shape = d.volume == VolumeShape.Sphere ? "Sphere" : d.volume == VolumeShape.Cylinder ? "Cylinder" : "Cube";
            if (area == null)
            {
                areaMat = Looks.Flat(d.color, false);
                area = Looks.Attach(t, "Area", Looks.Shape(shape), areaMat, Looks.TriggerLayer);
            }
            area.gameObject.SetActive(world.showHelpers);
            if (areaShape != shape)
            {
                areaShape = shape;
                area.GetComponent<MeshFilter>().sharedMesh = Looks.Shape(shape);
                if (areaPick != null) { world.Forget(areaPick); Object.DestroyImmediate(areaPick); }
                if (shape == "Cube") areaPick = area.gameObject.AddComponent<BoxCollider>();
                else { var m = area.gameObject.AddComponent<MeshCollider>(); m.sharedMesh = Looks.Shape(shape); areaPick = m; }
                world.Remember(areaPick, this);
            }
            var c = d.color; c.a = d.enabled ? 0.2f : 0.09f;
            Looks.Recolor(areaMat, c);
        }

        /// <summary>Does something that goes from a to b pass through this trigger's area?</summary>
        public bool Crosses(Vector3 a, Vector3 b) => GizmoMath.Crosses(data.trigger.volume, t.InverseTransformPoint(a), t.InverseTransformPoint(b));
        /// <summary>Is a world position inside this trigger's area?</summary>
        public bool Contains(Vector3 p) => GizmoMath.Inside(data.trigger.volume, t.InverseTransformPoint(p));

        // ---- Every frame ----

        public void Tick(float dt)
        {
            if (person != null) { person.Tick(dt); FitPerson(); }
            if (lamp != null)
            {
                float f = data.light.flicker, n = f <= 0f ? 0f : f * (0.6f * MathX.Noise(Time.time * 9f, seed, 0f) + 0.4f * MathX.Noise(Time.time * 23f, 5f, seed));
                lamp.intensity = data.light.intensity * Shown * Mathf.Max(0f, 1f - n);
            }
            if (motion != "Stop") Motion(dt);
        }

        void Motion(float dt)
        {
            if (body != null && !body.isKinematic) return;
            motionTime += dt * motionSpeed;
            float s = Mathf.Sin(motionTime * 2f), a = motionAmount;
            Vector3 p = data.pos, scale = data.scale * pop; var q = MathX.Euler(data.rot);
            switch (motion)
            {
                case "Spin": q *= Quaternion.AngleAxis(Mathf.Repeat(motionTime * 90f, 360f), Vector3.up); break;
                case "Bob": p += Vector3.up * (s * 0.15f * a); break;
                case "Sway": q *= Quaternion.AngleAxis(s * 8f * a, Vector3.forward); break;
                case "Shake": p += new Vector3(MathX.Noise(motionTime * 18f, 1f, 2f) - 0.5f, MathX.Noise(3f, motionTime * 18f, 4f) - 0.5f, MathX.Noise(5f, 6f, motionTime * 18f) - 0.5f) * (0.12f * a); break;
                case "Pulse": scale *= 1f + 0.12f * a * s; break;
            }
            t.localPosition = p; t.localRotation = q; t.localScale = scale;
        }

        // ---- Recorded movements ----

        Wheels wheels; bool held;

        /// <summary>Follows its recorded movement, if it is playing one. True when it moved.</summary>
        public bool Travel(float dt)
        {
            if (!PropMoves.Tick(data, dt)) return false;
            if (body != null && !body.isKinematic) { body.isKinematic = true; held = true; }
            Place(); Roll(dt);
            if (held && !PropMoves.Moving(data)) { held = false; body.isKinematic = false; }        // from here it falls again
            return true;
        }

        /// <summary>Turns its wheels as far as it has moved since last time.</summary>
        public void Roll(float dt) { if (wheels == null) wheels = new Wheels(world, this); wheels.Tick(dt); }

        /// <summary>Editing only: shows it part-way along a recorded movement, or back where it stands.</summary>
        public void Show(PathDef path, float time, float dt)
        {
            if (path == null) { wheels = null; foreach (var v in world.Tree(this)) v.Place(); return; }
            PropMoves.Place(data.pos, MathX.Euler(data.rot), CameraMoves.At(path.move, time), out var pos, out var rot);
            t.localPosition = pos; t.localRotation = rot;
            Roll(dt);
        }

        public void SetMotion(string m, float speed, float amount)
        {
            if (motion == "Spin" && m != "Spin") data.rot = (MathX.Euler(data.rot) * Quaternion.AngleAxis(Mathf.Repeat(motionTime * 90f, 360f), Vector3.up)).eulerAngles;
            if (m != motion) motionTime = 0f;
            motion = m; motionSpeed = speed; motionAmount = amount;
            if (m == "Stop") Place();
        }
    }
}
