using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace StoryMaker
{
    /// <summary>Makes, loads and plays every sound. Built-in ones are synthesised; "file:name" ones come from the sounds folder.</summary>
    public static class AudioBank
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, Task<float[]>> making = new Dictionary<string, Task<float[]>>();
        static readonly Dictionary<string, UnityWebRequest> loading = new Dictionary<string, UnityWebRequest>();
        static readonly Dictionary<string, List<Action<AudioClip>>> waiting = new Dictionary<string, List<Action<AudioClip>>>();
        static readonly List<AudioSource> pool = new List<AudioSource>();
        static Transform home;

        public static void Init(Transform parent)
        {
            home = parent; pool.Clear(); music = new Track(); ambience = new Track();
            foreach (var r in loading.Values) r.Dispose();
            loading.Clear(); waiting.Clear();
        }

        /// <summary>Gets a clip now if it is ready, otherwise calls back in a moment.</summary>
        public static void Get(string name, Action<AudioClip> ready)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (clips.TryGetValue(name, out var c) && c != null) { ready(c); return; }
            if (waiting.TryGetValue(name, out var list)) { list.Add(ready); return; }
            waiting[name] = new List<Action<AudioClip>> { ready };
            if (name.StartsWith("file:", StringComparison.Ordinal)) LoadFile(name);
            else if (!making.ContainsKey(name)) making[name] = Task.Run(() => SynthAudio.Make(name));
        }

        static void LoadFile(string name)
        {
            var path = Path.Combine(StoryStore.SoundFolder, Path.GetFileName(name.Substring(5)));
            if (!File.Exists(path)) { waiting.Remove(name); Debug.LogWarning("Sound file not found: " + path); return; }
            var ext = Path.GetExtension(path).ToLowerInvariant();
            var type = ext == ".ogg" ? AudioType.OGGVORBIS : ext == ".mp3" ? AudioType.MPEG : AudioType.WAV;
            var r = UnityWebRequestMultimedia.GetAudioClip(new Uri(path).AbsoluteUri, type);
            r.SendWebRequest();
            loading[name] = r;
        }

        public static void Tick(float dt)
        {
            if (making.Count > 0)
                foreach (var name in new List<string>(making.Keys))
                {
                    var t = making[name];
                    if (!t.IsCompleted) continue;
                    making.Remove(name);
                    if (t.IsFaulted) { Debug.LogException(t.Exception); waiting.Remove(name); continue; }
                    var c = AudioClip.Create(name, t.Result.Length, 1, SynthAudio.Rate, false);
                    c.SetData(t.Result, 0);
                    c.hideFlags = HideFlags.HideAndDontSave;
                    Finish(name, c);
                }
            if (loading.Count > 0)
                foreach (var name in new List<string>(loading.Keys))
                {
                    var r = loading[name];
                    if (!r.isDone) continue;
                    loading.Remove(name);
                    if (r.result == UnityWebRequest.Result.Success) Finish(name, DownloadHandlerAudioClip.GetContent(r));
                    else { waiting.Remove(name); Debug.LogWarning("Couldn't load " + name + ": " + r.error); }
                    r.Dispose();
                }
            music.Tick(dt); ambience.Tick(dt);
        }

        static void Finish(string name, AudioClip c)
        {
            clips[name] = c;
            if (!waiting.TryGetValue(name, out var list)) return;
            waiting.Remove(name);
            foreach (var a in list) a(c);
        }

        // ---- One-off sounds ----

        static AudioSource Free()
        {
            pool.RemoveAll(s => s == null);
            foreach (var s in pool) if (!s.isPlaying) return s;
            if (pool.Count >= 24) return pool[0];
            var n = new GameObject("Sound").AddComponent<AudioSource>();
            n.transform.SetParent(home, false);
            n.playOnAwake = false;
            pool.Add(n);
            return n;
        }

        public static void Play(string name, float volume = 1f, float pitch = 1f, Vector3? at = null, float reach = 18f)
        {
            Get(name, c =>
            {
                var s = Free();
                s.Stop(); s.clip = c; s.loop = false; s.volume = volume; s.pitch = pitch;
                Position(s, at.HasValue, reach);
                s.transform.position = at ?? Vector3.zero;
                s.Play();
            });
        }

        public static void Position(AudioSource s, bool inWorld, float reach)
        {
            s.spatialBlend = inWorld ? 1f : 0f; s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = Mathf.Max(0.5f, reach * 0.12f); s.maxDistance = Mathf.Max(1f, reach);
        }

        public static void StopSounds() { foreach (var s in pool) if (s != null) s.Stop(); }

        // ---- Music and background sound, with crossfades ----

        sealed class Track
        {
            AudioSource now, old;
            public string name = "";
            float volume, fade = 1f, t = 1f, oldVolume;

            public void Set(string next, float vol, float seconds)
            {
                next = next ?? "";
                if (next == name) { volume = vol; if (now != null && t >= 1f) now.volume = vol; return; }
                name = next; volume = vol; fade = Mathf.Max(0.01f, seconds); t = 0f;
                if (old != null) Object.Destroy(old.gameObject);
                old = now; oldVolume = old != null ? old.volume : 0f; now = null;
                if (next.Length == 0) return;
                Get(next, c =>
                {
                    if (name != next || home == null) return;
                    if (now != null) Object.Destroy(now.gameObject);
                    now = new GameObject("Music " + next).AddComponent<AudioSource>();
                    now.transform.SetParent(home, false);
                    now.clip = c; now.loop = true; now.spatialBlend = 0f; now.volume = 0f; now.ignoreListenerPause = true;
                    now.Play();
                });
            }

            public void Tick(float dt)
            {
                if (t >= 1f) { if (now != null && now.volume < volume) now.volume = Mathf.MoveTowards(now.volume, volume, dt / fade * Mathf.Max(0.1f, volume)); return; }
                t = Mathf.Min(1f, t + dt / fade);
                if (now != null) now.volume = volume * t;
                if (old != null) { old.volume = oldVolume * (1f - t); if (t >= 1f) { Object.Destroy(old.gameObject); old = null; } }
            }
        }

        static Track music = new Track(), ambience = new Track();
        public static void Music(string name, float volume, float fade) => music.Set(name, volume, fade);
        public static void Ambience(string name, float volume, float fade) => ambience.Set(name, volume, fade);
        public static void Quiet(float fade) { Music("", 0f, fade); Ambience("", 0f, fade); }
    }
}
