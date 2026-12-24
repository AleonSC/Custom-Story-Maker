using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;
using StoryMaker.UI;

namespace StoryMaker
{
    /// <summary>Starts everything and switches between the menu, the editor, the character creator and playing.</summary>
    public sealed class StoryApp : MonoBehaviour, IMenuHost
    {
        Camera cam;
        VisualElement root;
        // Whatever is on screen right now; the editor stays in the background while its story is tested or a character is edited.
        MenuScreen menu; World backdrop; float backdropTime;
        EditorView editor;
        CharacterStage stage;
        PlaySession session; Func<PlaySession> again;
        float autosave;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // Only take over the Story Maker scene, so other scenes in the project keep working normally.
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "StoryMaker" || FindAnyObjectByType<StoryApp>() != null) return;
            new GameObject("Story Maker").AddComponent<StoryApp>();
        }

        void Awake()
        {
            Application.targetFrameRate = -1; Application.runInBackground = true;
            Surroundings.Gravity(1f);
            cam = Camera.main;
            if (cam == null) { cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); }
            cam.nearClipPlane = 0.06f; cam.farClipPlane = 900f; cam.clearFlags = CameraClearFlags.Skybox; cam.cullingMask = ~0;
            AudioListener.volume = PlayerPrefs.GetFloat("volume", 0.8f);
            Looks.Init();
            AudioBank.Init(new GameObject("Sounds").transform);
            Interface();
            ShowMenu();
        }

        void Interface()
        {
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var g = new GameObject("Event System");
                g.AddComponent<EventSystem>(); g.AddComponent<InputSystemUIInputModule>();
            }
            var settings = Resources.Load<PanelSettings>("StoryMaker/Panel");
            if (settings == null || settings.themeStyleSheet == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("StoryMaker/Story");
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize; settings.referenceResolution = new Vector2Int(1600, 900); settings.match = 0.5f;
            }
            var ui = new GameObject("Interface");
            ui.SetActive(false);
            var doc = ui.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            ui.SetActive(true);
            root = Ui.Box("app-root"); root.pickingMode = PickingMode.Ignore;
            doc.rootVisualElement.pickingMode = PickingMode.Ignore;
            doc.rootVisualElement.Add(root);
            Panel.root = root;
            Popups.Init(root);
        }

        // ---- Switching ----

        void Clear()
        {
            Popups.CloseAll(); Panel.StopTyping();
            menu?.root.RemoveFromHierarchy(); menu = null;
            backdrop?.Dispose(); backdrop = null;
            EndSession();
            stage?.Dispose(); stage = null;
            editor?.Dispose(); editor = null;
        }

        void ShowMenu()
        {
            Clear();
            AudioBank.StopSounds(); AudioBank.Quiet(1f);
            var sample = StoryFactory.Sample();
            backdrop = new World(true, false) { showHelpers = false };
            backdrop.Load(sample, sample.StartScene);
            menu = new MenuScreen(this);
            Add(menu.root);
        }

        void Add(VisualElement screen) { root.Add(screen); Popups.BringToFront(); }

        void OpenEditor(Story s)
        {
            Clear();
            AudioBank.Quiet(1f);
            editor = new EditorView(new EditorModel(s), cam, root)
            {
                exit = ShowMenu,
                openCharacter = OpenCharacter
            };
            editor.play = o => StartPlaying(editor.model.story, o);
            Popups.BringToFront();
            autosave = 20f;
        }

        void OpenCharacter(string id)
        {
            var m = editor.model;
            if (id == null || m.story.Character(id) == null)
            {
                var c = CharacterCatalog.BaseFemale("New character");
                m.Edit("new character", () => m.story.characters.Add(c), Change.Structure);
                id = c.id;
            }
            editor.Pause(true);
            stage = new CharacterStage(m, id, cam, root, CloseCharacter);
            Popups.BringToFront();
        }

        void CloseCharacter()
        {
            Popups.CloseAll();
            stage?.Dispose(); stage = null;
            editor.Pause(false);
            editor.model.Edit("character", () => { }, Change.Structure);          // pictures and people on screen may have changed
        }

        void StartPlaying(Story s, PlaySession.Options o)
        {
            Popups.CloseAll(); Popups.ClearToasts(); Panel.StopTyping();
            o.leave = StopPlaying;
            o.restart = () => { EndSession(); session = again(); };
            o.retry = c => { EndSession(); o.from = c; session = again(); o.from = null; };
            again = () =>
            {
                var p = new PlaySession(s, cam, o);
                Add(p.hud.root);
                return p;
            };
            editor?.Pause(true);
            menu?.root.RemoveFromHierarchy(); menu = null; backdrop?.Dispose(); backdrop = null;
            EndSession();
            session = again();
        }

        void EndSession()
        {
            if (session == null) return;
            session.hud.root.RemoveFromHierarchy(); session.Dispose(); session = null;
        }

        void StopPlaying()
        {
            EndSession();
            cam.fieldOfView = 60f;
            if (editor != null) { editor.Pause(false); Popups.BringToFront(); } else ShowMenu();
        }

        // ---- Every frame ----

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Pictures.Tick(); AudioBank.Tick(dt);
            if (session != null) session.Tick(Time.deltaTime);
            else if (stage != null) { stage.Tick(dt); editor.model.Tick(dt); }
            else if (editor != null)
            {
                editor.Tick(dt);
                if (editor == null || session != null) return;                    // a shortcut may have moved us on
                editor.model.Tick(dt);
                if ((autosave -= dt) <= 0f && !editor.Busy) { autosave = 20f; if (editor.model.unsaved) editor.Save(true); }
            }
            else if (backdrop != null)
            {
                backdropTime += dt;                                              // drift slowly from side to side in front of the lighthouse
                var look = Quaternion.Euler(9f, 14f + Mathf.Sin(backdropTime * 0.07f) * 24f, 0);
                cam.transform.SetPositionAndRotation(new Vector3(1f, 2.4f, 2f) - look * Vector3.forward * 17f, look);
                backdrop.Tick(dt, cam.transform.position);
                if (Keys.Down(UnityEngine.InputSystem.Key.Escape) && Popups.AnyOpen) Popups.CloseTop();
            }
        }

        void LateUpdate() => session?.LateTick(Time.deltaTime);

        void OnApplicationQuit() { if (editor != null && editor.model.unsaved) editor.Save(true); }
        void OnApplicationFocus(bool on) { if (!on && editor != null && session == null && editor.model.unsaved) editor.Save(true); }

        // ---- The menu's buttons ----

        List<StoryInfo> IMenuHost.Stories()
        {
            var l = new List<StoryInfo>();
            foreach (var e in StoryStore.All())
            {
                var s = e.story;
                l.Add(s == null ? new StoryInfo { title = Path.GetFileNameWithoutExtension(e.path), path = e.path, problem = e.problem }
                    : new StoryInfo { id = s.id, title = s.title, author = s.author, description = s.description, modified = s.modified, path = e.path, scenes = s.scenes.Count, characters = s.characters.Count, story = s });
            }
            return l;
        }

        void IMenuHost.Create(string template)
        {
            var s = template == "sample" ? StoryFactory.Sample() : template == "drive" ? StoryFactory.SmokeBreak() : StoryFactory.Blank();
            StoryStore.Save(s);
            OpenEditor(s);
        }

        void IMenuHost.Edit(StoryInfo s) => OpenEditor(s.story);
        void IMenuHost.Play(StoryInfo s) => StartPlaying(s.story, new PlaySession.Options());

        void IMenuHost.Duplicate(StoryInfo s)
        {
            var c = StoryJson.Clone(s.story);
            c.id = Ids.New(); c.title += " copy";
            StoryStore.Save(c);
        }

        void IMenuHost.Delete(StoryInfo s) => StoryStore.Delete(s.path);

        void IMenuHost.CopyCode(StoryInfo s)
        {
            GUIUtility.systemCopyBuffer = StoryJson.ToShareCode(s.story);
            Popups.Toast("Copied. Anyone can paste it into \"Open a story code\".", "share");
        }

        void IMenuHost.Import(string code)
        {
            try
            {
                var s = StoryJson.FromShareCode(code);
                s.id = Ids.New();
                StoryStore.Save(s);
                menu?.Refresh();
                Popups.Toast("Added \"" + s.title + "\"", "check");
            }
            catch (Exception e) { Popups.Toast("That code doesn't work: " + e.Message, "warn"); }
        }

        void IMenuHost.OpenFolder() => Application.OpenURL(new Uri(StoryStore.Folder).AbsoluteUri);

        void IMenuHost.Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
