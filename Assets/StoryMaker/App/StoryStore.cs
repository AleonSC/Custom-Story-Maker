using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StoryMaker
{
    /// <summary>Stories on disk, one JSON file each.</summary>
    public static class StoryStore
    {
        public static string Folder => Make("Stories");
        public static string SoundFolder => Make("Sounds");

        static string Make(string name)
        {
            var p = Path.Combine(Application.persistentDataPath, name);
            Directory.CreateDirectory(p);
            return p;
        }

        public sealed class Entry { public string path; public Story story; public string problem; public DateTime when; }

        public static List<Entry> All()
        {
            var l = new List<Entry>();
            foreach (var f in Directory.GetFiles(Folder, "*.json"))
            {
                var e = new Entry { path = f, when = File.GetLastWriteTime(f) };
                try { e.story = StoryJson.LoadStory(File.ReadAllText(f)); }
                catch (Exception x) { e.problem = x.Message; }
                l.Add(e);
            }
            l.Sort((a, b) => b.when.CompareTo(a.when));
            return l;
        }

        static string PathOf(string id)
        {
            var safe = "";
            foreach (var c in id) if (char.IsLetterOrDigit(c) || c == '-' || c == '_') safe += c;
            return Path.Combine(Folder, (safe.Length > 0 ? safe : Ids.New()) + ".json");
        }

        /// <summary>Writes to a temporary file first, so a crash half way through never ruins a story.</summary>
        public static void Save(Story s)
        {
            s.modified = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            var path = PathOf(s.id); var temp = path + ".tmp";
            File.WriteAllText(temp, StoryJson.ToJson(s, true));
            if (File.Exists(path)) File.Replace(temp, path, path + ".bak"); else File.Move(temp, path);
        }

        public static void Delete(string path)
        {
            // Kept as a .deleted file so an accident can be undone by hand.
            if (!File.Exists(path)) return;
            var bin = path + ".deleted";
            if (File.Exists(bin)) File.Delete(bin);
            File.Move(path, bin);
        }

        public static List<string> Sounds()
        {
            var l = new List<string>();
            foreach (var f in Directory.GetFiles(SoundFolder))
            {
                var e = Path.GetExtension(f).ToLowerInvariant();
                if (e == ".wav" || e == ".ogg" || e == ".mp3") l.Add(Path.GetFileName(f));
            }
            l.Sort(StringComparer.OrdinalIgnoreCase);
            return l;
        }

        // ---- Endings the player has found ----

        public static List<string> Endings(string storyId) => new List<string>(PlayerPrefs.GetString("endings." + storyId, "").Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));

        public static void AddEnding(string storyId, string name)
        {
            var l = Endings(storyId);
            if (l.Contains(name)) return;
            l.Add(name);
            PlayerPrefs.SetString("endings." + storyId, string.Join("\n", l));
            PlayerPrefs.Save();
        }
    }
}
