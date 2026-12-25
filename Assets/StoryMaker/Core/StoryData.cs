using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace StoryMaker
{
    // Plain data describing a whole story. Everything here is saved to JSON as-is.

    public enum ObjKind { Shape, Group, Character, Trigger, Light, Marker, Camera, Sound, Text, Effect }
    public enum TriggerWhen { PlayerEnters, PlayerLeaves, Interact, SceneStarts, Timer, ConditionsMet, OnlyWhenCalled, Hurt, Defeated, AreaHit, Attacks }
    public enum TriggerActivator { Player, AnyCharacter, SpecificCharacter }
    public enum VolumeShape { Box, Sphere, Cylinder }
    public enum VarType { YesNo, Number, Text }
    public enum CondKind { Variable, HasItem, TriggerFired, ObjectVisible, ObjectiveDone, Chance, Health, Defeated, Holding, Driving }
    public enum CondOp { Equals, NotEquals, Greater, GreaterOrEqual, Less, LessOrEqual }

    public sealed class Story
    {
        public const int CurrentFormat = 1;
        public int format = CurrentFormat;
        public string id = Ids.New();
        public string title = "Untitled Story";
        public string author = "";
        public string description = "";
        public string modified = "";
        public string startScene = "";
        public PlayerDef player = new PlayerDef();
        public List<StoryScene> scenes = new List<StoryScene>();
        public List<CharacterDef> characters = new List<CharacterDef>();
        public List<VariableDef> variables = new List<VariableDef>();
        public List<ItemDef> items = new List<ItemDef>();
        public List<PieceDef> pieces = new List<PieceDef>();

        public StoryScene Scene(string sceneId) => scenes.Find(s => s.id == sceneId);
        public CharacterDef Character(string charId) => characters.Find(c => c.id == charId);
        public VariableDef Variable(string varId) => variables.Find(v => v.id == varId);
        public ItemDef Item(string itemId) => items.Find(i => i.id == itemId);
        public StoryScene StartScene => Scene(startScene) ?? (scenes.Count > 0 ? scenes[0] : null);
    }

    public sealed class PlayerDef
    {
        public string design = "";
        public bool firstPerson;
        public float walkSpeed = 2.6f;
        public float runSpeed = 5.2f;
        public float jumpHeight = 1.1f;
        public bool canRun = true;
        public bool canJump = true;
        public float health = 100f;
        public float regen;               // health a second, once nothing has hurt the player for a while
        public string weapon = "";        // the item in their hands at the start
        public bool canPunch;             // can fight with no weapon in hand
        public bool flashlight;           // carries a light they can switch on and off
        public string healthBar = "When it matters";    // one of Fighting.HealthBars
        public string onDefeat = "Try again";           // one of Fighting.PlayerDefeats
    }

    public sealed class StoryScene
    {
        public string id = Ids.New();
        public string name = "Scene";
        public EnvironmentDef env = new EnvironmentDef();
        public List<SceneObject> objects = new List<SceneObject>();

        public SceneObject Find(string objId) => string.IsNullOrEmpty(objId) ? null : objects.Find(o => o.id == objId);
    }

    public sealed class EnvironmentDef
    {
        public float time = 14f;          // hour of day, 0-24
        public float sunYaw = 35f;
        public Color skyTint = Color.white;
        public float clouds = 0.45f;
        public float fog;                 // 0-1
        public Color fogColor = new Color(0.75f, 0.8f, 0.86f);
        public string weather = "Clear";
        public bool ground = true;
        public string groundPattern = "Grass";
        public Color groundColor = new Color(0.45f, 0.62f, 0.34f);
        public float groundSize = 120f;
        public TerrainDef terrain;        // hills, painted ground and water. Without it the ground is flat
        public string music = "";
        public string ambience = "";
        public string sky = "Normal";     // one of SkyLight.Skies
        public string planet = "None";    // one of SkyLight.Planets, seen in a space sky
        public float planetSize = 24f;    // degrees across
        public float planetYaw = 180f, planetHeight = 25f;
        public float gravity = 1f;        // 1 is normal, the moon is about a quarter
    }

    /// <summary>The shape of the ground, packed so it stays small. <see cref="Land"/> reads and writes it.</summary>
    public sealed class TerrainDef
    {
        public int cells;                 // squares along each side
        public string heights = "";       // empty = flat
        public string painted = "";       // empty = nothing painted
        public List<GroundPaint> paints = new List<GroundPaint>();
        public bool cliffs = true;        // steep slopes turn to rock by themselves
        public string cliffPattern = "Stone";
        public Color cliffColor = new Color(0.52f, 0.5f, 0.47f);
        public bool water;
        public float waterHeight = -0.5f;
        public Color waterColor = new Color(0.16f, 0.4f, 0.46f, 0.78f);

        /// <summary>Flat, with a few paints to begin with.</summary>
        public static TerrainDef New() => new TerrainDef { paints = { new GroundPaint { pattern = "Dirt", color = Hex.Parse("#7E6243") }, new GroundPaint { pattern = "Sand", color = Hex.Parse("#D8C393") }, new GroundPaint { pattern = "Stone", color = Hex.Parse("#8C8A85") }, new GroundPaint { pattern = "Snow", color = Hex.Parse("#F2F5FA") } } };

        /// <summary>The paint with this pattern, added if there is room. -1 when there isn't.</summary>
        public int PaintOf(string pattern, string color)
        {
            int i = paints.FindIndex(p => p.pattern == pattern);
            if (i >= 0 || paints.Count >= Land.MaxPaints) return i;
            paints.Add(new GroundPaint { pattern = pattern, color = Hex.Parse(color) });
            return paints.Count - 1;
        }
    }

    public sealed class GroundPaint { public string pattern = "Dirt"; public Color color = Color.white; }

    public sealed class SceneObject
    {
        public string id = Ids.New();
        public string name = "Object";
        public ObjKind kind;
        public string parent = "";
        public Vector3 pos;
        public Vector3 rot;
        public Vector3 scale = Vector3.one;
        public bool hidden;               // not present until something shows it
        public bool locked;               // can't be clicked in the editor viewport

        public ShapeDef shape;
        public ActorDef actor;
        public TriggerDef trigger;
        public LightDef light;
        public MarkerDef marker;
        public CameraDef camera;
        public SoundDef sound;
        public TextDef text;
        public EffectDef effect;

        public DriveDef drive;            // the player can get in and drive it, or null
        public List<PathDef> paths;       // movements recorded for it, or null
        internal PropMoves.Run run;       // what it is doing with them while a story plays

        /// <summary>One of its recorded movements. Without an id, the first.</summary>
        public PathDef Path(string pathId) => paths == null || paths.Count == 0 ? null : string.IsNullOrEmpty(pathId) ? paths[0] : paths.Find(p => p.id == pathId);
    }

    public sealed class SurfaceDef
    {
        public Color color = new Color(0.8f, 0.8f, 0.8f);
        public string pattern = "Plain";
        public float tiling = 1f;
        public float metallic;
        public float smooth = 0.25f;
        public float glow;
    }

    public sealed class ShapeDef
    {
        public string shape = "Cube";
        public SurfaceDef surface = new SurfaceDef();
        public bool solid = true;
        public bool physics;
        public float mass = 1f;
    }

    public sealed class ActorDef
    {
        public string design = "";
        public string anim = "Idle";
        public string expression = "Neutral";
        public string behaviour = "Stand";   // Stand, Look at player, Follow player, Patrol, Wander
        public List<string> patrol = new List<string>();
        public float health = 100f;
        public bool safe;                    // nothing can hurt them
        public string weapon = "";           // the item in their hands, empty for fists
        public string fight = "Run away";    // one of Fighting.Attitudes
        public float skill = 0.5f;           // 0-1: how fast and how well they aim
        public float sight = 14f;            // metres they notice someone from
        public string defeat = "Stay down";  // one of Fighting.Defeats
    }

    public sealed class TriggerDef
    {
        public TriggerWhen when = TriggerWhen.PlayerEnters;
        public TriggerActivator activator = TriggerActivator.Player;
        public string activatorId = "";
        public VolumeShape volume = VolumeShape.Box;
        public Color color = new Color(0.25f, 0.8f, 1f, 1f);
        public string prompt = "Interact";
        public bool once = true;
        public bool again;                   // walk-in areas: keeps running for as long as they stay inside
        public bool enabled = true;
        public float cooldown = 0.5f;
        public float timer = 5f;
        public bool any;                     // conditions: any instead of all
        public List<Condition> conditions = new List<Condition>();
        public List<StoryAction> actions = new List<StoryAction>();

        public bool HasArea => when == TriggerWhen.PlayerEnters || when == TriggerWhen.PlayerLeaves || when == TriggerWhen.Interact || when == TriggerWhen.AreaHit;
        /// <summary>Does it matter who did it?</summary>
        public bool HasWho => when == TriggerWhen.PlayerEnters || when == TriggerWhen.PlayerLeaves || when >= TriggerWhen.Hurt;
    }

    public sealed class LightDef
    {
        public bool spot;
        public Color color = new Color(1f, 0.86f, 0.65f);
        public float intensity = 3f;
        public float range = 9f;
        public float angle = 60f;
        public bool shadows;
        public float flicker;
    }

    public sealed class MarkerDef
    {
        public bool playerStart;
        public Color color = new Color(1f, 0.75f, 0.2f);
    }

    public sealed class CameraDef
    {
        public float fov = 50f;
        public CameraMove move;              // a recorded movement, or null for a still shot
    }

    /// <summary>
    /// A camera movement the author flew by hand. The moments are spread evenly over its length and measured from the camera object,
    /// so moving, copying or attaching the camera takes the whole path along. <see cref="CameraMoves"/> makes and plays them.
    /// </summary>
    public sealed class CameraMove
    {
        public float seconds;
        public List<CameraMoment> moments = new List<CameraMoment>();
    }

    public struct CameraMoment
    {
        public Vector3 pos;
        public Quaternion rot;
        public float zoom;                   // times the camera's own field of view
    }

    /// <summary>
    /// A movement the author recorded by driving or flying an object. It is measured from where the object stands in the scene,
    /// so moving or copying the object takes the path along. <see cref="PropMoves"/> plays it.
    /// </summary>
    public sealed class PathDef
    {
        public string id = Ids.New();
        public string name = "Move 1";
        public CameraMove move;              // the zoom isn't used
        public string alone = "";            // how it plays without a step: not at all, "Loop" or "Back and forth"
        public float start;                  // seconds into it to begin with, so several things can follow one route
    }

    /// <summary>Something the player can drive. The driver isn't shown, so it suits a car with a cabin.</summary>
    public sealed class DriveDef
    {
        public float speed = 16f;            // metres a second, flat out
        public string sound = "Engine";      // rises with the speed, empty = silent
    }

    public sealed class SoundDef
    {
        public string sound = "Birds";
        public float volume = 0.7f;
        public float radius = 12f;
        public bool loop = true;
        public bool autoplay = true;
    }

    public sealed class TextDef
    {
        public string text = "Sign";
        public Color color = Color.white;
        public float size = 0.4f;
    }

    public sealed class EffectDef
    {
        public string effect = "Fire";
        public Color color = Color.white;
        public float size = 1f;
        public bool autoplay = true;
    }

    // ---- Characters ----

    public sealed class CharacterDef
    {
        public string id = Ids.New();
        public string name = "Character";
        public string body = "Male";         // Male or Female base
        public float voice = 1f;
        public Color nameColor = Color.white;
        public Dictionary<string, float> sliders = new Dictionary<string, float>();
        public Dictionary<string, Color> colors = new Dictionary<string, Color>();
        public Dictionary<string, string> styles = new Dictionary<string, string>();
        public List<AttachmentDef> parts = new List<AttachmentDef>();
    }

    public sealed class AttachmentDef
    {
        public string id = Ids.New();
        public string name = "Part";
        public string shape = "Sphere";
        public string bone = "Head";
        public Vector3 pos;
        public Vector3 rot;
        public Vector3 scale = Vector3.one * 0.12f;
        public bool mirror;
        public SurfaceDef surface = new SurfaceDef();
    }

    // ---- Logic ----

    public sealed class VariableDef
    {
        public string id = Ids.New();
        public string name = "variable";
        public VarType type = VarType.YesNo;
        public string value = "no";
    }

    public sealed class ItemDef
    {
        public string id = Ids.New();
        public string name = "Item";
        public string description = "";
        public Color color = new Color(0.95f, 0.8f, 0.3f);
        public WeaponDef weapon;             // set if it can be held and used to fight
        public bool ammo;                    // made to be used up by a weapon
    }

    /// <summary>How an item fights. The starting values for each kind are in <see cref="Weapons"/>.</summary>
    public sealed class WeaponDef
    {
        public string look = "Pistol";       // a piece from the Weapons set, or "own:" and the id of one the author saved
        public float size = 1f;
        public string use = "Shoot";         // one of Fighting.Uses
        public float damage = 20f;
        public float range = 60f;            // metres. For swinging it is how far the arm and weapon reach
        public float delay = 0.3f;           // seconds between attacks
        public bool auto;                    // keeps going while the button is held
        public int pellets = 1;
        public float spread = 1f;            // degrees
        public float push = 2f;              // how hard it shoves things
        public int clip = 12;                // shots before reloading, 0 = never
        public float reload = 1.3f;
        public string ammo = "";             // the item that reloading uses up, empty = unlimited
        public string shot = "Bullet";       // one of Fighting.Shots
        public Color shotColor = new Color(1f, 0.85f, 0.45f);
        public float speed;                  // metres a second, 0 = arrives at once
        public float blast;                  // metres, 0 = doesn't explode
        public string sound = "Gunshot";
    }

    /// <summary>A reusable set piece: a small bundle of objects the author saved.</summary>
    public sealed class PieceDef
    {
        public string id = Ids.New();
        public string name = "Set Piece";
        public List<SceneObject> objects = new List<SceneObject>();
    }

    public sealed class Condition
    {
        public CondKind kind = CondKind.Variable;
        public string target = "";
        public CondOp op = CondOp.Equals;
        public string value = "yes";
    }

    /// <summary>One step in a sequence. What the args mean is defined by <see cref="ActionCatalog"/>.</summary>
    public sealed class StoryAction
    {
        public string id = Ids.New();
        public string type = "";
        public bool off;
        public Dictionary<string, string> args = new Dictionary<string, string>();
        public List<Choice> choices;
        public bool any;
        public List<Condition> conditions;
        public List<StoryAction> then;
        public List<StoryAction> other;

        public string Str(string key)
        {
            if (args.TryGetValue(key, out var v) && v != null) return v;
            return ActionCatalog.Get(type)?.Arg(key)?.def ?? "";
        }
        public float Num(string key) => Val.Num(Str(key));
        public bool Bool(string key) => Val.Bool(Str(key));
        public Color Col(string key) => Hex.Parse(Str(key), Color.white);
        public Vector3 Vec(string key) => Val.Vec(Str(key));
        public StoryAction Set(string key, string value) { args[key] = value; return this; }
    }

    /// <summary>A dialogue choice. It behaves like its own trigger: conditions, once-only, and its own actions.</summary>
    public sealed class Choice
    {
        public string id = Ids.New();
        public string text = "";
        public bool once;
        public bool any;
        public string runTrigger = "";
        public List<Condition> conditions = new List<Condition>();
        public List<StoryAction> actions = new List<StoryAction>();
    }

    // ---- Helpers ----

    public static class Ids
    {
        static readonly System.Random rng = new System.Random();
        const string Alphabet = "abcdefghijkmnpqrstuvwxyz23456789";

        public static string New()
        {
            var c = new char[10];
            lock (rng) for (int i = 0; i < c.Length; i++) c[i] = Alphabet[rng.Next(Alphabet.Length)];
            return new string(c);
        }
    }

    /// <summary>Conversions between the string values used in actions/variables and real types.</summary>
    public static class Val
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static float Num(string s) =>
            float.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, Inv, out var f) && !float.IsNaN(f) && !float.IsInfinity(f) ? f : 0f;
        public static bool IsNum(string s) => float.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Float, Inv, out _);
        public static string Str(float f) => f.ToString("0.####", Inv);
        public static bool Bool(string s) => s != null && (s.Equals("yes", StringComparison.OrdinalIgnoreCase) || s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1");
        public static string Str(bool b) => b ? "yes" : "no";

        public static Vector3 Vec(string s)
        {
            var p = (s ?? "").Split(' ');
            return p.Length == 3 ? new Vector3(Num(p[0]), Num(p[1]), Num(p[2])) : Vector3.zero;
        }
        public static string Str(Vector3 v) => Str(v.x) + " " + Str(v.y) + " " + Str(v.z);
    }

    public static class Hex
    {
        public static string Of(Color c) => "#" + B(c.r) + B(c.g) + B(c.b) + (c.a < 0.999f ? B(c.a) : "");
        static string B(float f) => ((int)Math.Round(Mathf.Clamp01(f) * 255f)).ToString("X2");

        public static bool TryParse(string s, out Color c)
        {
            c = Color.white;
            s = (s ?? "").Trim().TrimStart('#');
            if (s.Length == 3) s = "" + s[0] + s[0] + s[1] + s[1] + s[2] + s[2];
            if (s.Length != 6 && s.Length != 8) return false;
            if (!uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var u)) return false;
            if (s.Length == 6) u = (u << 8) | 0xFF;
            c = new Color(((u >> 24) & 255) / 255f, ((u >> 16) & 255) / 255f, ((u >> 8) & 255) / 255f, (u & 255) / 255f);
            return true;
        }
        public static Color Parse(string s, Color fallback) => TryParse(s, out var c) ? c : fallback;
        public static Color Parse(string s) => Parse(s, Color.magenta);
    }
}
