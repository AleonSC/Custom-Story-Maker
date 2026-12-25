using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StoryMaker.UI;
using Random = UnityEngine.Random;

namespace StoryMaker
{
    /// <summary>Plays a story: turns every action into something that happens on screen.</summary>
    public sealed class PlaySession : IStoryHost
    {
        public sealed class Options
        {
            public string sceneId;                      // null = the story's own start
            public Vector3? at; public float yaw;       // where to put the player, instead of the start marker
            public string trigger;                      // run this straight away
            public bool testing;
            public FilmJob film;                        // the author is here to record a camera or a prop
            public Action leave, restart;
            public Action<Checkpoint> retry;
            public Checkpoint from;                     // carry on from here
        }

        /// <summary>A moment to come back to after being defeated.</summary>
        public sealed class Checkpoint { public string story, sceneId; public StorySave save; public Dictionary<string, PropMoves.Run> moves; public Vector3 at; public float yaw; public string car; public bool firstPerson, begun, torch, lit; }

        public readonly Story story;
        public readonly World world;
        public readonly PlayHud hud = new PlayHud();
        public readonly StoryRunner runner;
        public readonly PlayerControl player;
        public readonly CameraDirector camera;
        public readonly Combat combat;
        public readonly Driving driving;
        public readonly Torch torch;
        public Navigator nav { get; private set; }
        public bool Paused { get; private set; }

        readonly Options options; readonly Story original;
        readonly Dictionary<string, Person> people = new Dictionary<string, Person>();
        readonly List<Flow> jobs = new List<Flow>();
        readonly HashSet<string> inside = new HashSet<string>();
        Flow transition;
        Color fade = Color.black;
        float dt, talkGrace;
        ObjectView usable;
        bool ended;
        StoryAction cutscene; bool skipping; float skipped;
        Recorder film; bool filmedOut;
        /// <summary>Recording in the scene as it stands, so no triggers run.</summary>
        bool Still => options.film != null && options.film.step == null;

        public PlaySession(Story original, Camera cam, Options options)
        {
            this.options = options; this.original = original;
            var from = options.from;
            story = from != null ? StoryJson.FromJson<Story>(from.story) : StoryJson.Clone(original);
            if (from != null) PropMoves.Restore(story, from.moves); else foreach (var s in story.scenes) foreach (var o in s.objects) PropMoves.Settle(o);
            world = new World(false, true);
            camera = new CameraDirector(this, cam) { sensitivity = PlayerPrefs.GetFloat("look", 1f) };
            var scene = story.Scene(from != null ? from.sceneId : options.sceneId) ?? story.StartScene;
            world.Load(story, scene);
            player = new PlayerControl(this, story.Character(story.player.design) ?? (story.characters.Count > 0 ? story.characters[0] : CharacterCatalog.BaseMale("Player"))) { firstPerson = from != null ? from.firstPerson : story.player.firstPerson };
            runner = new StoryRunner(story, this);
            combat = new Combat(this); driving = new Driving(this);
            torch = new Torch(this) { owned = from != null ? from.torch : story.player.flashlight, on = from != null ? from.lit : story.player.flashlight };
            if (from != null)
            {
                runner.Restore(from.save);
                var life = runner.Life(ActionCatalog.Player); life.health = life.max; life.down = false;
                Arrive(scene, from.at, from.yaw, from.begun, from.car);
            }
            else Arrive(scene, options.at, options.yaw);
            if (options.trigger != null && from == null) runner.ForceRun(options.trigger);
            hud.Objectives(runner.objectives); hud.Items(Bag());
            Time.timeScale = 1f;
            if (Still) { fade = Color.clear; Film(world.Get(options.film.target), false); }
            else StartTransition(FadeTo(Color.clear, 0.7f));
            if (options.film != null && film == null) hud.Film("Play until the step you are recording. You take over there.", null);
        }

        public void Dispose()
        {
            foreach (var j in jobs) j.Cancel();
            jobs.Clear(); combat.Clear(); driving.Clear();
            nav?.Dispose(); player.Dispose(); world.Dispose();
            AudioBank.StopSounds(); AudioBank.Quiet(0.6f);
            Time.timeScale = 1f; AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        // ---- Scenes ----

        void Arrive(StoryScene scene, Vector3? at, float yaw, bool resumed = false, string car = null)
        {
            foreach (var j in jobs) j.Cancel();
            jobs.Clear(); people.Clear(); inside.Clear(); usable = null; combat.Clear(); driving.Clear();
            cutscene = null; skipping = false; hud.Watching(film != null);
            if (runner.PlayerDown) runner.Revive(ActionCatalog.Player, 1f);            // a new place is a new start
            player.person.down = player.person.view.down = false; if (player.person.view.anim == "Fall down") player.person.view.anim = "Idle";
            people[ActionCatalog.Player] = player.person; combat.Meet(player.person);
            nav?.Dispose(); nav = new Navigator(world);
            foreach (var v in world.All) Meet(v);

            var start = scene.objects.Find(o => o.kind == ObjKind.Marker && o.marker != null && o.marker.playerStart);
            var pos = Vector3.zero;
            if (at.HasValue) pos = at.Value;
            else if (start != null) { var v = world.Get(start.id); pos = v.t.position; yaw = v.t.eulerAngles.y; }
            if (Navigator.Ground(pos, out var y, 0.6f, 4f)) pos.y = y;
            player.Put(pos, Quaternion.Euler(0, yaw, 0));
            player.person.view.gait = null;
            camera.Snap(yaw);
            if (car != null) { driving.GetIn(world.Get(car)); camera.Snap(yaw); }
            camera.Prime();
            saved = Remember(resumed);
            runner.EnterScene(scene, resumed);
        }

        Checkpoint saved;
        Checkpoint Remember(bool begun) => story.player.onDefeat != "Try again" ? null : new Checkpoint
        {
            story = StoryJson.ToJson(story), save = runner.Save(), moves = PropMoves.Save(story), sceneId = scene.id, at = player.go.transform.position, yaw = player.go.transform.eulerAngles.y, car = driving.car?.data.id, firstPerson = player.firstPerson, torch = torch.owned, lit = torch.on, begun = begun
        };

        void Meet(ObjectView v)
        {
            if (v.person != null && v.data.actor != null) { var p = people[v.data.id] = new Person(this, v.data.id, v.t, v.person, v); combat.Meet(p); }
        }

        void IStoryHost.ChangeScene(string sceneId, string how)
        {
            if (film != null) filmedOut = true;                               // nothing left to film: the camera only exists in this scene
            else StartTransition(ChangeTo(sceneId, how));
        }

        void StartTransition(IEnumerator e) { transition?.Cancel(); transition = new Flow(e); }

        IEnumerator ChangeTo(string id, string how)
        {
            var c = how == "White" ? Color.white : Color.black;
            if (how != "None") yield return FadeTo(c, 0.45f);
            var scene = story.Scene(id);
            hud.HideLine(); hud.Prompt(null); hud.Subtitle(null); hud.Title(null, null, 0f); driving.Clear();
            world.Load(story, scene);
            Arrive(scene, null, 0f);
            yield return null;
            yield return FadeTo(Color.clear, how == "None" ? 0.01f : 0.6f);
        }

        IEnumerator FadeTo(Color to, float seconds)
        {
            var a = fade;
            if (to.a <= 0f) to = new Color(a.r, a.g, a.b, 0f); else if (a.a <= 0.01f) a = new Color(to.r, to.g, to.b, 0f);
            for (float t = 0f; t < 1f;) { t = Mathf.Min(1f, t + dt / Mathf.Max(0.01f, seconds)); fade = Color.Lerp(a, to, t); if (t < 1f) yield return null; }
        }

        bool Moving => transition != null && !transition.Done && fade.a > 0.5f;

        // ---- Every frame ----

        public void Tick(float delta)
        {
            if (film != null) { if (Filming()) return; }
            else if (Keys.Pause && !ended && !fallen) SetPause(!Paused);
            Mouse();
            if (Paused) return;
            if (!skipping) { Advance(Mathf.Min(delta, 0.1f)); return; }
            // Skipping a cutscene plays the rest of it in fast forward behind a black screen, so nothing it changes is missed.
            float until = Time.realtimeSinceStartup + 0.02f;
            do
            {
                const float step = 0.05f;
                Advance(step); camera.Tick(step, false); world.Tick(step, player.go.transform.position);
                if ((skipped += step) > 600f) skipping = false;               // something in it never ends
            }
            while (skipping && Time.realtimeSinceStartup < until);
        }

        void Advance(float step)
        {
            dt = step;
            if (transition != null) { transition.Step(dt); if (transition.Done) transition = null; }
            nav.Tick(dt);
            Travel();
            bool frozen = runner.PlayerFrozen || Moving || ended || !camera.OnPlayer;
            if (driving.On) driving.Tick(dt, frozen); else player.Tick(dt, frozen);
            foreach (var p in new List<Person>(people.Values)) if (!p.IsPlayer) p.Tick(dt);
            if (!Moving && !ended && !Still) combat.Tick(dt, !runner.PlayerFrozen && camera.OnPlayer && !driving.On && !camera.Blending && player.person.directed == 0 && !player.person.Walking);
            player.person.view.Tick(dt);
            if (!Moving && !ended && !Still) { Areas(); runner.Tick(dt); }
            for (int i = 0; i < jobs.Count; i++) Run(jobs[i]);
            jobs.RemoveAll(j => j.Done);
            foreach (var v in world.All) if (v.body != null && !v.body.isKinematic) v.Remember();
            Prompts();
            if (talkGrace > 0f && (talkGrace -= dt) <= 0f) EndTalk();
        }

        readonly List<(ObjectView v, Matrix4x4 was)> travelling = new List<(ObjectView, Matrix4x4)>();

        /// <summary>Moves everything that is following a recorded movement.</summary>
        void Travel()
        {
            travelling.Clear();
            for (int i = 0; i < world.All.Count; i++)
            {
                var v = world.All[i];
                if (v.data.paths == null || !v.go.activeInHierarchy) continue;
                var was = v.t.localToWorldMatrix;
                float pace = driving.Pace(v);
                if (pace <= 0f || !v.Travel(dt * pace)) continue;
                travelling.Add((v, was)); driving.Went(v, v.t.position - (Vector3)was.GetColumn(3));
                if (!PropMoves.Moving(v.data)) nav.Changed();                 // it has arrived
            }
            if (travelling.Count > 0) Shove();
        }

        /// <summary>Whatever drives into the player pushes them along, rather than going through them.</summary>
        void Shove()
        {
            var body = player.body; if (!body.enabled) return;
            Physics.SyncTransforms();
            // From above step height, so that low things are stepped on instead.
            Vector3 feet = body.transform.position; float r = body.radius;
            foreach (var touching in Physics.OverlapCapsule(feet + Vector3.up * (body.stepOffset + r), feet + Vector3.up * Mathf.Max(body.stepOffset + r, body.height - r), r, Looks.SolidMask, QueryTriggerInteraction.Ignore))
                foreach (var (v, was) in travelling)
                {
                    if (!touching.transform.IsChildOf(v.t) || player.On(v.t)) continue;
                    var push = v.t.TransformPoint(was.inverse.MultiplyPoint3x4(feet)) - feet; push.y = 0f;
                    if (push.sqrMagnitude < 9f) body.Move(push);
                    return;
                }
        }

        /// <summary>After everything has moved, so the camera never lags behind.</summary>
        public void LateTick(float delta)
        {
            float d = Paused ? 0f : Mathf.Min(delta, 0.1f);
            if (film != null)
            {
                bool rolling = film.phase == Recorder.Phase.Recording;
                camera.Tick(rolling ? d : Mathf.Min(Time.unscaledDeltaTime, 0.1f), !picking);      // steering works even though the story waits
                hud.Bars(camera.Bars); hud.Fade(rolling ? fade : Color.clear);
                if (film.phase != Recorder.Phase.Review) hud.Film(FilmHelp(rolling), rolling ? film.time : (float?)null);
                world.Tick(rolling ? d : 0f, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
                return;
            }
            camera.Tick(d, !Paused && !ended && !runner.DialogueOpen && !Moving && !runner.controlsLocked && !runner.InCutscene);
            torch.Tick(d);
            hud.Bars(camera.Bars); hud.Fade(skipping ? Color.black : fade);
            bool playing = camera.OnPlayer && !runner.DialogueOpen && !ended && !Moving && !fallen;
            if (player.firstPerson && playing && !camera.Blending && !driving.On) player.person.view.InView(Camera.main.transform, 1f);
            Health(playing && !runner.InCutscene);
            world.Tick(d, camera.OnPlayer ? player.go.transform.position : Camera.main != null ? Camera.main.transform.position : Vector3.zero);
        }

        void Run(Flow j)
        {
            try { j.Step(dt); }
            catch (Exception e) { j.Cancel(); Problem("An action failed: " + e.Message, e); }
        }

        void Mouse()
        {
            bool free = Paused || ended || fallen || picking || hud.OverlayOpen || film != null && film.phase == Recorder.Phase.Review;
            var want = free ? CursorLockMode.None : CursorLockMode.Locked;
            if (Cursor.lockState != want) Cursor.lockState = want;
            if (Cursor.visible != free) Cursor.visible = free;
        }

        void SetPause(bool on)
        {
            Paused = on;
            Freeze(on);
            if (!on) { hud.CloseOverlay(); return; }
            hud.Pause(story.title, Bag(), AudioListener.volume, v => { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }, camera.sensitivity, v => { camera.sensitivity = v; PlayerPrefs.SetFloat("look", v); },
                options.testing, () => SetPause(false), cutscene != null && cutscene.Bool("skip") && !picking ? Skip : (Action)null, options.restart, options.leave);
        }

        static void Freeze(bool on) { Time.timeScale = on ? 0f : 1f; AudioListener.pause = on; }

        // ---- Cutscenes ----

        void IStoryHost.CutsceneStarts(StoryAction a) { cutscene = a; camera.cutsceneBars = a.Bool("bars"); hud.Watching(true); }

        void IStoryHost.CutsceneEnds(StoryAction a)
        {
            camera.cutsceneBars = null; camera.Back(skipping ? 0f : a.Num("seconds"));
            cutscene = null; skipping = false; hud.Watching(film != null);
        }

        public bool Skipping => skipping;
        void Skip() { SetPause(false); AudioBank.StopSounds(); skipping = true; skipped = 0f; }

        // ---- Recording a camera or a prop ----

        void Film(ObjectView v, bool bars)
        {
            if (v == null || v.data.camera == null && !PropMoves.CanRecord(v.data)) { hud.Notice("What you want to record isn't in this scene."); return; }
            skipping = false;                                                 // skipping is a quick way here, but the take runs at normal speed
            film = v.data.camera != null ? new CameraOperator(v, bars, options.film.last)
                : (Recorder)new PropDriver(world, v, options.film, original.Scene(scene.id)?.Find(v.data.id) ?? v.data, bars);
            camera.Film(film); hud.Watching(true); hud.Prompt(null);
            Freeze(true);
        }

        string FilmHelp(bool rolling) => (film.Back ? "Back at the start: R now makes a loop" : rolling ? "R to stop" : "R to record") + " · " + film.Controls + " · Esc to " + (rolling ? "cancel" : "leave");

        /// <summary>The recording keys. True when the story shouldn't move on this frame.</summary>
        bool Filming()
        {
            if (Keys.Pause) { options.leave(); return true; }
            switch (film.phase)
            {
                case Recorder.Phase.Ready:
                    if (Keys.Record) { film.Begin(); options.film.last = film.Result; Freeze(false); }
                    break;
                case Recorder.Phase.Recording:
                    if (!Keys.Record && !filmedOut && film.time < CameraMoves.MaxSeconds) break;
                    Freeze(true);
                    if (film.End()) hud.Review(film.Result.move.seconds, film.Smooth, v => film.Smooth = v, film.CanJoin ? film.Join : (bool?)null, v => film.Join = v, Keep, options.restart, options.leave);
                    else options.restart();                                     // too short to keep, and the story has already moved
                    return true;
                case Recorder.Phase.Review:
                    if (Keys.Record) options.restart();
                    break;
            }
            Mouse();
            return film.phase != Recorder.Phase.Recording;
        }

        void Keep() { var take = film.Result; options.leave(); options.film.done(take); }

        // ---- Trigger areas ----

        static readonly float[] BodyPoints = { 0.08f, 0.5f, 0.92f };

        static bool Touches(ObjectView area, Person p)
        {
            foreach (float k in BodyPoints) if (area.Contains(p.t.position + Vector3.up * (p.view.Height * k))) return true;
            return false;
        }

        void Areas()
        {
            usable = null; float best = float.MaxValue;
            for (int i = 0; i < world.All.Count; i++)
            {
                var v = world.All[i]; var d = v.data.trigger;
                if (d == null || !d.HasArea || d.when == TriggerWhen.AreaHit) continue;
                if (d.when == TriggerWhen.Interact)
                {
                    if (driving.On || !v.go.activeInHierarchy || !player.person.Present || !Touches(v, player.person) || !runner.CanInteract(v.data.id)) continue;
                    float far = (v.t.position - player.person.t.position).sqrMagnitude;
                    if (far < best) { best = far; usable = v; }
                    continue;
                }
                foreach (var p in people.Values)
                {
                    if (p.IsPlayer != (d.activator == TriggerActivator.Player)) continue;
                    if (d.activator == TriggerActivator.SpecificCharacter && p.id != d.activatorId) continue;
                    var key = v.data.id + "/" + p.id;
                    bool was = inside.Contains(key), now = v.go.activeInHierarchy && p.Present && Touches(v, p);
                    if (now && !was)
                    {
                        // If it can't run yet (a condition isn't met), keep trying for as long as they stay inside.
                        if (d.when == TriggerWhen.PlayerLeaves || runner.AreaEntered(v.data.id, p.id) || d.conditions.Exists(c => c.kind == CondKind.Chance)) inside.Add(key);
                    }
                    else if (now && d.again && d.when == TriggerWhen.PlayerEnters) runner.AreaEntered(v.data.id, p.id);     // its cooldown sets the pace
                    else if (was && !now) { inside.Remove(key); if (d.when == TriggerWhen.PlayerLeaves) runner.AreaLeft(v.data.id, p.id); }
                }
            }
        }

        void Prompts()
        {
            bool can = !Moving && !ended && !runner.PlayerFrozen && camera.OnPlayer; ObjectView ride = null;
            if (driving.On) hud.Prompt(can && driving.Slow ? "Get out" : null);
            else if (usable != null) hud.Prompt(can ? string.IsNullOrEmpty(usable.data.trigger.prompt) ? "Interact" : runner.Fill(usable.data.trigger.prompt) : null);
            else { ride = can && !player.person.Walking ? driving.Near() : null; hud.Prompt(ride != null ? "Drive" : null); }
            if (can && Keys.Use)
            {
                if (driving.On) driving.Leave();
                else if (usable != null) runner.Interact(usable.data.id);
                else if (ride != null) driving.GetIn(ride);
            }
            if (Keys.Torch && !runner.PlayerFrozen && !Moving && !ended && !driving.On) torch.Switch();
            if (Keys.SwapView && !runner.PlayerFrozen && camera.OnPlayer) player.firstPerson = !player.firstPerson;
        }

        // ---- Talking ----

        bool picking;
        Person speaking;

        bool Confirm => film != null ? Keys.NextWhileFilming : Keys.Next;
        bool NextLine => Confirm || Keys.MouseDown(0);

        /// <summary>Whether to drop this line. Skipping stops at a question, because only the player can answer it.</summary>
        bool SkipLine(DialogueRequest r) { if (r.choices.Count > 0) skipping = false; return skipping; }

        IEnumerator IStoryHost.Dialogue(DialogueRequest r)
        {
            if (SkipLine(r)) yield break;
            talkGrace = 0f;
            var who = Find(r.speakerId, r.context);
            if (speaking != who) EndTalk();
            var me = player.person;
            string name = !string.IsNullOrEmpty(r.speakerName) ? r.speakerName : who != null ? who.Name : "";
            var color = who?.Def != null ? who.Def.nameColor : new Color(0.75f, 0.8f, 0.9f);
            var other = who == null ? null : who.IsPlayer ? Listener(r.context, who) : me;
            string focus = r.focus;
            if (focus == "Auto" || focus == "") focus = !player.firstPerson && !driving.On && camera.Free && who != null && other != null && other != who && Vector3.Distance(who.t.position, other.t.position) < 6f ? "Over shoulder" : "Stay";
            if (who != null)
            {
                speaking = who; who.talking = true;
                if (r.expression != "(keep)" && r.expression != "") who.view.expression = r.expression;
                if (who.down) { }
                else if (r.anim == "(talk)") { if (!PoseNames.IsHeld(who.view.anim)) who.view.Play("Talk", 600f); }
                else if (r.anim != "") who.view.Play(r.anim, 600f);
                if (other != null && other != who)
                {
                    if (!who.IsPlayer && !who.Walking && !PoseNames.IsHeld(who.view.anim) && Vector3.Distance(who.t.position, other.t.position) < 8f) who.TurnTo(other.t.position);
                    if (!other.Walking && camera.OnPlayer || focus != "Stay") other.TurnTo(who.t.position);
                    who.view.lookAt = other.Eyes; other.view.lookAt = who.Eyes;
                    other.talking = !other.IsPlayer;
                }
                if (focus != "Stay") camera.Talk(who, other, focus);
            }
            try
            {
                hud.ShowLine(name, color, r.text);
                float shown = 0f, blip = 0f; int length = hud.LineLength;
                float voice = who?.Def != null ? who.Def.voice * (who.Def.body == "Female" ? 1.25f : 0.8f) : 1f;
                yield return null;                                  // so the key that started this doesn't also skip it
                while (shown < length)
                {
                    if (SkipLine(r)) yield break;
                    if (NextLine) { shown = length; }
                    else
                    {
                        shown += dt * 42f; blip -= dt;
                        int at = Mathf.Clamp((int)shown, 0, length - 1);
                        if (who != null) who.view.talking = char.IsLetterOrDigit(r.text[Mathf.Min(at, r.text.Length - 1)]);
                        if (blip <= 0f && who != null && at < r.text.Length && char.IsLetterOrDigit(r.text[at])) { blip = 0.075f; AudioBank.Play("Blip", 0.22f, voice * Random.Range(0.93f, 1.07f)); }
                    }
                    hud.Reveal((int)shown);
                    yield return null;
                }
                if (who != null) who.view.talking = false;

                if (r.choices.Count > 0)
                {
                    int picked = -1; float left = r.timer;
                    picking = true;
                    hud.ShowChoices(r.choices, i => picked = i);
                    while (picked < 0)
                    {
                        int step = Keys.UpDown; if (step != 0) hud.Point(hud.Highlight + step);
                        int digit = Keys.Digit(); if (digit >= 0) hud.Pick(digit);
                        if (picked < 0 && Confirm) hud.Pick(hud.Highlight);
                        if (r.timer > 0f) { left -= dt; hud.Timer(Mathf.Max(0f, left / r.timer)); if (left <= 0f && picked < 0) picked = r.choices.Count - 1; }
                        if (picked < 0) yield return null;
                    }
                    r.picked = picked;
                    AudioBank.Play("Click", 0.4f);
                }
                else
                {
                    hud.ShowNext(true);
                    float left = r.timer;
                    while (!NextLine && !skipping) { if (r.timer > 0f && (left -= dt) <= 0f) break; yield return null; }
                }
            }
            finally
            {
                picking = false; hud.HideLine();
                if (who != null) who.view.talking = false;
                talkGrace = 0.12f;                                  // another line usually follows straight away
                camera.TalkOver();
            }
        }

        /// <summary>Who the player is talking to when the player is the speaker.</summary>
        Person Listener(FlowContext c, Person me)
        {
            if (speaking != null && speaking != me) return speaking;
            Person best = null; float near = 5f;
            foreach (var p in people.Values)
            {
                if (p == me || !p.Present) continue;
                float d = Vector3.Distance(p.t.position, me.t.position);
                if (d < near) { near = d; best = p; }
            }
            return best;
        }

        void EndTalk()
        {
            if (speaking != null && speaking.view.Playing != null) speaking.view.StopPlaying();
            speaking = null;
            foreach (var p in people.Values) { p.talking = false; p.view.lookAt = null; }
        }

        // ---- Health on screen ----

        float hurtFlash;

        /// <summary>From 0 to 1, for anyone but the player.</summary>
        public float Skill(Person p) => p.obj != null ? Mathf.Clamp01(p.obj.data.actor.skill) : 0.8f;

        void Health(bool playing)
        {
            var me = combat.Of(ActionCatalog.Player); var life = runner.Life(ActionCatalog.Player); var bars = story.player.healthBar;
            hurtFlash = Mathf.Max(0f, hurtFlash - dt * 1.6f);
            hud.Hurt(Mathf.Max(hurtFlash * 0.7f, life.down ? 0.5f : life.health < life.max * 0.25f ? 0.22f + 0.08f * Mathf.Sin(Time.time * 4f) : 0f));
            hud.Life(playing && (bars == "Always" || bars == "When it matters" && (life.health < life.max - 0.01f || me.hurt < 6f)), life.health, life.max);
            var held = runner.Holding(ActionCatalog.Player);
            if (driving.On) held = null;
            hud.Weapon(playing ? held : null, combat.Left(me), combat.Spare(me), me.reloading > 0f);
            hud.Crosshair(playing && !driving.On && !runner.PlayerDown && (combat.showCross || player.firstPerson), combat.onTarget, combat.hitMark, held != null && me.Ranged);
            var boss = combat.boss != null ? runner.Life(combat.boss) : null; var who = combat.boss != null ? combat.Of(combat.boss) : null;
            hud.Boss(boss != null && who != null && !ended && (!who.p.down || who.hurt < 2f) ? string.IsNullOrEmpty(combat.bossName) ? who.p.Name : combat.bossName : null, boss != null ? boss.health / boss.max : 0f);

            var cam = Camera.main; var show = new List<(string, Vector2, float)>();
            if (cam != null && playing && bars != "Never") foreach (var f in combat.Everyone)
            {
                if (f.p.IsPlayer || f.p.down || !f.p.Present || f.hurt > 6f || f.Id == combat.boss) continue;
                var at = f.p.t.position + Vector3.up * (f.p.view.Height + 0.22f); var on = cam.WorldToScreenPoint(at);
                if (on.z > 0.3f && on.z < 30f) { var v = runner.Life(f.Id); show.Add((f.Id, Panel.FromWorld(at, cam), v.health / v.max)); }
            }
            hud.Bars(show);
        }

        // ---- Finding things ----

        public Person Find(string id, FlowContext c)
        {
            if (id == ActionCatalog.Activator) id = c != null ? c.activator : ActionCatalog.Player;
            return id != null && people.TryGetValue(id, out var p) ? p : null;
        }

        ObjectView Thing(string id, FlowContext c)
        {
            if (id == ActionCatalog.Activator && c != null) id = c.activator;
            return world.Get(id);
        }

        bool Spot(string id, FlowContext c, out Vector3 at, out float? yaw)
        {
            at = default; yaw = null;
            var p = Find(id, c);
            if (p != null) { at = p.t.position; return true; }
            var v = Thing(id, c);
            if (v == null) return false;
            at = v.t.position;
            if (v.data.kind == ObjKind.Marker) yaw = v.t.eulerAngles.y;
            return true;
        }

        public bool IsDriving(string id)
        {
            if (!driving.On || string.IsNullOrEmpty(id)) return driving.On;
            var v = world.Get(id);
            return v != null && (driving.car.t.IsChildOf(v.t) || v.t.IsChildOf(driving.car.t));
        }

        public bool IsVisible(string id)
        {
            if (id == ActionCatalog.Player) return true;
            foreach (var s in story.scenes)
            {
                var o = s.Find(id);
                for (int guard = 0; o != null && guard < 64; guard++) { if (o.hidden) return false; if (string.IsNullOrEmpty(o.parent)) return true; o = s.Find(o.parent); if (o == null) return true; }
            }
            return false;
        }

        // ---- Things the runner tells us ----

        List<(ItemDef, int)> Bag()
        {
            var l = new List<(ItemDef, int)>();
            foreach (var i in story.items) if (runner.Count(i.id) > 0) l.Add((i, runner.Count(i.id)));
            return l;
        }

        public void Notify(string message) => hud.Notice(message);
        void IStoryHost.ObjectivesChanged() => hud.Objectives(runner.objectives);
        void IStoryHost.ItemsChanged() => hud.Items(Bag());
        public void Problem(string message, Exception e) { Debug.LogException(e); if (options.testing) hud.Notice(message); }

        void IStoryHost.HealthChanged(string who, float change, string by) { if (who == ActionCatalog.Player && change < 0f) hurtFlash = Mathf.Min(1f, hurtFlash + 0.35f - change / 80f); combat.HealthChanged(who, change, by); }
        void IStoryHost.WeaponChanged(string who) => combat?.WeaponChanged(who);

        void IStoryHost.Defeated(string who, string by, List<Flow> next)
        {
            combat.Defeated(who);
            if (who == ActionCatalog.Player) { driving.GetOut(true); var f = new Flow(Fallen(next, saved)); jobs.Add(f); }
        }

        bool fallen;

        /// <summary>The player has no health left. Whatever that set off comes first, and may change things.</summary>
        IEnumerator Fallen(List<Flow> next, Checkpoint back)
        {
            yield return 1.6f;
            while (next.Exists(f => !f.Done)) yield return null;
            if (story.player.onDefeat != "Try again" || !runner.PlayerDown || ended || back == null) yield break;
            if (film != null) { filmedOut = true; yield break; }
            fallen = true; skipping = false;
            hud.HideLine(); hud.Prompt(null);
            hud.Defeated(options.testing, options.film != null ? options.restart : () => options.retry(back), options.leave);
        }

        void IStoryHost.ShowEnding(string name, string text, string mood)
        {
            if (film != null) { filmedOut = true; return; }
            ended = true; skipping = false;
            StoryStore.AddEnding(story.id, name);
            var all = ActionCatalog.Endings(story);
            int found = StoryStore.Endings(story.id).FindAll(all.Contains).Count;
            hud.HideLine(); hud.Prompt(null);
            hud.Ending(name, text, mood, Mathf.Max(1, found), all.Count, options.testing, options.restart, options.leave);
        }

        // ---- Actions ----

        static readonly IEnumerator Nothing = new List<object>().GetEnumerator();

        IEnumerator IStoryHost.Perform(StoryAction a, FlowContext c)
        {
            var work = Do(a, c);
            var def = ActionCatalog.Get(a.type);
            // "Wait until done" off, or an action without that option, carries on in the background.
            if (def?.Arg("wait") != null && a.Bool("wait")) return work;
            var f = new Flow(work);
            Run(f);
            if (!f.Done) jobs.Add(f);
            return Nothing;
        }

        IEnumerator Do(StoryAction a, FlowContext c)
        {
            switch (a.type)
            {
                case "subtitle":
                {
                    var text = runner.Fill(a.Str("text"));
                    hud.Subtitle(text); subtitle = text;
                    yield return a.Num("seconds");
                    if (subtitle == text) hud.Subtitle(null);
                    break;
                }
                case "title":
                {
                    string main = runner.Fill(a.Str("title")), sub = runner.Fill(a.Str("sub")); float hold = a.Num("seconds");
                    for (float t = 0f; t < hold; t += dt) { hud.Title(main, sub, skipping ? 0f : Mathf.Clamp01(Mathf.Min(t / 0.6f, (hold - t) / 0.6f))); yield return null; }
                    hud.Title(null, null, 0f);
                    break;
                }
                case "anim":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    float s = a.Num("seconds");
                    p.Halt(); p.view.Play(a.Str("anim"), s);
                    if (p.obj != null && s <= 0f) p.obj.data.actor.anim = a.Str("anim");
                    p.directed++;
                    try { yield return Mathf.Min(s, 60f); } finally { p.directed--; }
                    break;
                }
                case "expression":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    p.view.expression = a.Str("expression");
                    if (p.obj != null) p.obj.data.actor.expression = p.view.expression;
                    break;
                }
                case "walk":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    if (!Spot(a.Str("to"), c, out var to, out var yaw)) { Missing(a, "destination"); break; }
                    bool person = Find(a.Str("to"), c) != null;
                    if (p.IsPlayer) driving.GetOut(true);
                    p.directed++;
                    try
                    {
                        p.view.StopPlaying();
                        if (PoseNames.IsHeld(p.view.anim)) p.view.anim = "Idle";
                        p.WalkTo(to, a.Str("speed"), person ? 1.1f : 0f);
                        while (p.Walking && p.Present) yield return null;
                        if (person) p.TurnTo(to); else if (yaw.HasValue) p.TurnTo(p.t.position + Quaternion.Euler(0, yaw.Value, 0) * Vector3.forward);
                        while (p.Turning && p.Present) yield return null;
                    }
                    finally { p.directed--; }
                    break;
                }
                case "face":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    var other = Find(a.Str("to"), c);
                    if (!Spot(a.Str("to"), c, out var to, out _)) { Missing(a, "target"); break; }
                    p.TurnTo(to); if (other != null) p.view.lookAt = other.Eyes;
                    while (p.Turning && p.Present) yield return null;
                    break;
                }
                case "behaviour": { var p = Find(a.Str("who"), c); if (p == null || p.IsPlayer) Missing(a, "character"); else p.SetBehaviour(a.Str("behaviour")); break; }
                case "outfit":
                {
                    var p = Find(a.Str("who"), c); var d = story.Character(a.Str("design"));
                    if (p == null || d == null) { Missing(a, "design"); break; }
                    p.view.Set(d);
                    if (p.IsPlayer) story.player.design = d.id; else p.obj.data.actor.design = d.id;
                    break;
                }

                // ---- Fighting ----
                case "attack":
                {
                    Person p = Find(a.Str("who"), c), to = Find(a.Str("target"), c); if (p == null || to == null) { Missing(a, "character"); break; }
                    yield return combat.Order(p, to, a.Str("until") == "After one attack", () => dt);
                    break;
                }
                case "attitude": { var p = Find(a.Str("who"), c); if (p == null || p.IsPlayer) Missing(a, "character"); else combat.ChangeAttitude(p, a.Str("fight")); break; }
                case "blast":
                {
                    var p = Find(a.Str("at"), c); var v = Thing(a.Str("at"), c);
                    if (p == null && v == null) { Missing(a, "place"); break; }
                    combat.Blast(p != null ? p.t.position + Vector3.up * 0.4f : v.Centre, a.Num("damage"), a.Num("radius"), 6f, c.activator, a.Bool("player"), c.triggerId);
                    break;
                }
                case "boss_bar":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    if (a.Str("state") == "Shown") { combat.boss = p.id; combat.bossName = runner.Fill(a.Str("name")); } else if (combat.boss == p.id) combat.boss = null;
                    break;
                }
                case "checkpoint": saved = Remember(true); if (saved != null) Notify("Checkpoint"); break;

                case "show": yield return Appear(a, c); break;
                case "hide": yield return Vanish(a, c); break;
                case "clone": yield return Copies(a, c); break;
                case "move":
                {
                    var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); break; }
                    PropMoves.Halt(v.data);
                    Vector3 from = v.data.pos, to;
                    if (a.Str("mode") == "To a place")
                    {
                        if (!Spot(a.Str("to"), c, out var at, out _)) { Missing(a, "place"); break; }
                        to = v.t.parent.InverseTransformPoint(at);
                    }
                    else to = from + v.t.parent.InverseTransformVector(a.Vec("by"));
                    yield return Tween(v, a, k => v.data.pos = Vector3.LerpUnclamped(from, to, k));
                    break;
                }
                case "rotate":
                {
                    var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); break; }
                    PropMoves.Halt(v.data);
                    var by = a.Vec("by"); var from = MathX.Euler(v.data.rot);
                    // Turning about the object's own axes, one axis at a time, so 360 degrees really is a full turn.
                    yield return Tween(v, a, k => v.data.rot = MathX.ToEuler(from * Quaternion.Euler(by * k)));
                    break;
                }
                case "resize":
                {
                    var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); break; }
                    Vector3 from = v.data.scale, to = from * Mathf.Max(0.01f, a.Num("size"));
                    yield return Tween(v, a, k => v.data.scale = Vector3.LerpUnclamped(from, to, k));
                    break;
                }
                case "paint": yield return Paint(a, c); break;
                case "path":
                {
                    var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); break; }
                    if (options.film != null && options.film.step == a.id && film == null)
                    {
                        // This is the one being recorded: the author steers it while everything else carries on.
                        Film(v, camera.cutsceneBars ?? false);
                        while (true) yield return null;
                    }
                    if (a.Str("mode") == PropMoves.Stop) { PropMoves.Halt(v.data); nav.Changed(); break; }
                    var path = v.data.Path(a.Str("path")); if (path == null) { Missing(a, "recorded movement"); break; }
                    int order = PropMoves.Go(v.data, path, a.Str("mode"), a.Num("speed"));
                    nav.Changed();
                    while (PropMoves.Busy(v.data, order) && v.go != null && v.go.activeInHierarchy) yield return null;
                    break;
                }
                case "motion": { var v = Thing(a.Str("what"), c); if (v == null) Missing(a, "object"); else v.SetMotion(a.Str("motion"), a.Num("speed"), a.Num("amount")); break; }
                case "physics":
                {
                    var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); break; }
                    // Every shape in a group breaks away on its own.
                    foreach (var x in world.Tree(v)) if (x.data.kind == ObjKind.Shape) x.Drop(a.Vec("push"));
                    yield return 1.5f;
                    nav.Changed();
                    break;
                }
                case "effect":
                {
                    var p = Find(a.Str("at"), c); var v = Thing(a.Str("at"), c);
                    if (p == null && v == null) { Missing(a, "place"); break; }
                    var at = p != null ? p.t.position + Vector3.up * (a.Str("effect") == "Dust" || a.Str("effect") == "Fire" ? 0.1f : p.view.Height * 0.6f) : v.Centre;
                    Effects.Burst(world.root, at, a.Str("effect"), a.Num("size"), a.Col("color"), a.Num("seconds"));
                    break;
                }

                case "teleport":
                {
                    var p = Find(a.Str("who"), c); if (p == null) { Missing(a, "character"); break; }
                    if (!Spot(a.Str("to"), c, out var at, out var yaw)) { Missing(a, "place"); break; }
                    if (p.IsPlayer) driving.GetOut(true);
                    if (Navigator.Ground(at, out var y, 0.6f, 4f)) at.y = y;
                    p.Put(at, yaw);
                    if (p.IsPlayer && camera.OnPlayer) camera.Snap(yaw ?? p.t.eulerAngles.y);
                    break;
                }
                case "drive":
                {
                    if (a.Str("do") == "Get out") { driving.GetOut(true); break; }
                    var v = Thing(a.Str("what"), c);
                    if (!driving.GetIn(v)) { Missing(a, "car that can be driven"); break; }
                    if (camera.OnPlayer && fade.a > 0.5f) camera.Snap(driving.Heading);
                    break;
                }
                case "flashlight": torch.owned = a.Str("state") != "Taken away"; torch.on = a.Str("state") == "On"; break;
                case "view": player.firstPerson = a.Str("view") == "First person"; break;

                case "camera":
                {
                    var v = Thing(a.Str("camera"), c); if (v == null) { Missing(a, "camera"); break; }
                    camera.Place(v, a.Num("seconds"), a.Bool("bars"), Thing(a.Str("look"), c), Find(a.Str("look"), c));
                    yield return a.Num("seconds");
                    break;
                }
                case "camera_move":
                {
                    var v = Thing(a.Str("camera"), c); if (v?.data.camera == null) { Missing(a, "camera"); break; }
                    if (options.film != null && options.film.step == a.id && film == null)
                    {
                        // This is the one being recorded: the author flies it while everything else carries on.
                        Film(v, camera.cutsceneBars ?? a.Bool("bars"));
                        while (true) yield return null;
                    }
                    var move = v.data.camera.move;
                    if (move == null) Missing(a, "recorded movement");
                    camera.Place(v, a.Num("seconds"), a.Bool("bars"), Thing(a.Str("look"), c), Find(a.Str("look"), c), move);
                    yield return Mathf.Max(a.Num("seconds"), move != null ? move.seconds : 0f);
                    break;
                }
                case "camera_back": camera.Back(a.Num("seconds")); yield return a.Num("seconds"); break;
                case "shake": camera.Shake(a.Num("strength"), a.Num("seconds")); break;
                case "fade":
                {
                    var to = a.Str("to") == "White" ? Color.white : a.Str("to") == "Red" ? new Color(0.55f, 0.02f, 0.02f) : a.Str("to") == "Clear" ? Color.clear : Color.black;
                    yield return FadeTo(to, a.Num("seconds"));
                    break;
                }

                case "time": world.around.ChangeHour(a.Num("hour"), a.Num("seconds")); while (world.around.HourMoving) yield return null; break;
                case "lightning": world.around.Strike(); break;
                case "gravity": world.around.ChangeGravity(a.Num("amount")); break;
                case "weather": world.around.ChangeWeather(a.Str("weather")); break;
                case "light":
                {
                    var v = Thing(a.Str("light"), c); if (v?.data.light == null) { Missing(a, "light"); break; }
                    var l = v.data.light; float from = l.intensity, to = a.Num("intensity"); Color was = l.color, now = a.Col("color");
                    yield return Over(a.Num("seconds"), k => { l.intensity = Mathf.Lerp(from, to, k); l.color = Color.Lerp(was, now, k); v.ApplyLook(); });
                    break;
                }
                case "sound":
                {
                    Vector3? at = null;
                    if (Spot(a.Str("at"), c, out var from, out _)) at = from + Vector3.up;
                    if (!skipping) AudioBank.Play(a.Str("sound"), a.Num("volume"), a.Num("pitch"), at);
                    break;
                }
                case "music": scene.env.music = a.Str("music"); AudioBank.Music(a.Str("music"), a.Num("volume"), a.Num("seconds")); break;
                default: Notify("Unknown action: " + a.type); break;
            }
        }

        string subtitle;
        StoryScene scene => world.scene;

        void Missing(StoryAction a, string what)
        {
            if (options.testing) hud.Notice("\"" + (ActionCatalog.Get(a.type)?.label ?? a.type) + "\" has no " + what + " set.");
        }

        IEnumerator Over(float seconds, Action<float> step)
        {
            for (float t = 0f; t < 1f;)
            {
                t = seconds <= 0f ? 1f : Mathf.Min(1f, t + dt / seconds);
                step(t);
                if (t < 1f) yield return null;
            }
        }

        IEnumerator Tween(ObjectView v, StoryAction a, Action<float> step)
        {
            bool wasFree = v.body != null && !v.body.isKinematic;
            if (wasFree) v.body.isKinematic = true;
            var ease = a.Str("ease");
            yield return Over(a.Num("seconds"), k => { step(MathX.Ease(ease, k)); v.Place(); });
            if (wasFree && v.body != null) v.body.isKinematic = false;
            nav.Changed();
        }

        IEnumerator Appear(StoryAction a, FlowContext c)
        {
            var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); yield break; }
            if (Spot(a.Str("at"), c, out var at, out var yaw))
            {
                var p = Find(v.data.id, c);
                if (p != null) p.Put(at, yaw); else v.MoveTo(at, yaw.HasValue ? Quaternion.Euler(0, yaw.Value, 0) : (Quaternion?)null);
            }
            yield return Reveal(v, a.Str("style"));
        }

        IEnumerator Reveal(ObjectView v, string style)
        {
            v.data.hidden = false;
            v.go.SetActive(true);
            nav.Changed();
            var tree = world.Tree(v);
            world.Fade(tree, 1f); v.pop = 1f; v.Place();
            foreach (var x in tree) if (x.data.kind == ObjKind.Sound && x.data.sound.autoplay && !x.sound.isPlaying) x.PlaySound();
            switch (style)
            {
                case "Pop in":
                    if (!skipping) AudioBank.Play("Pop", 0.35f, 1f, v.t.position);
                    yield return Over(0.4f, k => { float b = k - 1f; v.pop = Mathf.Max(0.001f, 1f + 2.7f * b * b * b + 1.7f * b * b); v.Place(); });
                    v.pop = 1f; v.Place();
                    break;
                case "Fade in": yield return Over(0.9f, k => world.Fade(tree, k)); break;
                case "Puff of smoke": Puff(v); break;
            }
        }

        void Puff(ObjectView v)
        {
            float size = v.Bounds(out var b) ? Mathf.Clamp(b.size.magnitude * 0.4f, 0.6f, 4f) : 1f;
            Effects.Burst(world.root, v.Centre, "Smoke", size, Color.white, 0.2f);
        }

        /// <summary>For the fight: takes someone away, or brings them back.</summary>
        public void Remove(ObjectView v, string style) { v.data.hidden = true; jobs.Add(new Flow(Gone(v, style))); }
        public void Show(ObjectView v) => jobs.Add(new Flow(Reveal(v, "Fade in")));

        IEnumerator Vanish(StoryAction a, FlowContext c)
        {
            // Left empty, it hides whatever this trigger is attached to.
            var id = a.Str("what");
            var v = Thing(id, c);
            if (v == null && id == "") { var t = world.Get(c.triggerId); v = t == null ? null : world.Get(t.data.parent) ?? t; }
            if (v == null) { Missing(a, "object"); yield break; }
            if (v.data.hidden) yield break;
            v.data.hidden = true;                                  // conditions see it as gone straight away
            yield return Gone(v, a.Str("style"));
        }

        IEnumerator Gone(ObjectView v, string style)
        {
            var tree = world.Tree(v);
            switch (style)
            {
                case "Pop out": yield return Over(0.25f, k => { v.pop = Mathf.Max(0.001f, 1f - k * k); v.Place(); }); break;
                case "Fade out": yield return Over(0.8f, k => world.Fade(tree, 1f - k)); break;
                case "Puff of smoke": Puff(v); break;
            }
            if (!v.data.hidden) yield break;                       // shown again in the meantime
            v.go.SetActive(false); v.pop = 1f; world.Fade(tree, 1f); v.Place();
            nav.Changed();
        }

        IEnumerator Copies(StoryAction a, FlowContext c)
        {
            var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); yield break; }
            int count = Mathf.Clamp((int)a.Num("count"), 1, 20);
            if (world.All.Count > 4000) { Notify("Too many copies have been made."); yield break; }
            bool placed = Spot(a.Str("at"), c, out var at, out var yaw);
            for (int i = 0; i < count; i++)
            {
                var copies = StoryJson.CopyObjects(world.Tree(v).ConvertAll(x => x.data), out _);
                copies[0].hidden = false; copies[0].parent = v.data.parent;
                world.Add(copies);
                var n = world.Get(copies[0].id);
                var r = Random.insideUnitCircle * a.Num("spread");
                n.MoveTo((placed ? at : v.t.position) + new Vector3(r.x, 0, r.y), yaw.HasValue ? Quaternion.Euler(0, yaw.Value, 0) : v.t.rotation);
                foreach (var o in copies) { Meet(world.Get(o.id)); if (o.trigger != null) runner.AddTrigger(o); }
                var f = new Flow(Reveal(n, "Pop in"));
                Run(f); if (!f.Done) jobs.Add(f);
                yield return 0.06f;
            }
        }

        IEnumerator Paint(StoryAction a, FlowContext c)
        {
            var v = Thing(a.Str("what"), c); if (v == null) { Missing(a, "object"); yield break; }
            var to = a.Col("color"); float glow = a.Num("glow");
            var tree = world.Tree(v);
            var was = tree.ConvertAll(x => x.data.shape != null ? x.data.shape.surface.color : x.data.light != null ? x.data.light.color : x.data.text != null ? x.data.text.color : Color.white);
            var lit = tree.ConvertAll(x => x.data.shape != null ? x.data.shape.surface.glow : 0f);
            yield return Over(a.Num("seconds"), k =>
            {
                for (int i = 0; i < tree.Count; i++)
                {
                    var d = tree[i].data; var col = Color.Lerp(was[i], to, k);
                    if (d.shape != null) { d.shape.surface.color = col; d.shape.surface.glow = Mathf.Lerp(lit[i], glow, k); tree[i].PaintNow(); }
                    else if (d.light != null) { d.light.color = col; tree[i].ApplyLook(); }
                    else if (d.text != null) { d.text.color = col; tree[i].PaintNow(); }
                }
            });
        }
    }
}
