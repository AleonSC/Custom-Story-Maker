using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker.UI
{
    public sealed class StoryInfo
    {
        public string id, title, author, description, modified, path, problem;
        public int scenes, characters;
        public Story story;
    }

    public interface IMenuHost
    {
        List<StoryInfo> Stories();
        void Create(string template);
        void Edit(StoryInfo s);
        void Play(StoryInfo s);
        void Duplicate(StoryInfo s);
        void Delete(StoryInfo s);
        void CopyCode(StoryInfo s);
        void Import(string code);
        void OpenFolder();
        void Quit();
    }

    public sealed class MenuScreen
    {
        public readonly VisualElement root;
        readonly IMenuHost host;
        readonly ScrollView list;

        public MenuScreen(IMenuHost host)
        {
            this.host = host;
            list = Ui.Scroll("stories");
            var side = Ui.Box("menu-side",
                Ui.Text("Story Maker", "logo"), Ui.Text("Build a place. Add people. Decide what happens.", "logo-sub wrap"),
                Ui.Btn("New story", "plus", () => host.Create("blank"), "primary large"),
                Ui.Btn("Start from the sample", "copy", () => host.Create("sample"), "large"),
                Ui.Btn("Start from \"Smoke Break\"", "wheel", () => host.Create("drive"), "large"),
                Ui.Btn("Open a story code", "share", () => Popups.Ask("Open a story code", "Paste a code someone shared with you.", "", "Open", host.Import, true), "large"),
                Ui.Gap(),
                Ui.Btn("Stories folder", "folder", host.OpenFolder, "ghost"), Ui.Btn("Quit", "exit", host.Quit, "ghost"));
            root = Ui.Box("screen menu-screen", side, Ui.Box("menu-main", Ui.Text("Your stories", "menu-title"), list));
            Refresh();
        }

        public void Refresh()
        {
            list.Clear();
            var stories = host.Stories();
            var grid = Ui.Box("story-grid");
            foreach (var s in stories) grid.Add(Card(s));
            list.Add(grid);
            if (stories.Count == 0) list.Add(Ui.Text("Nothing here yet. Start a new story, or open the sample to see how one is put together.", "dim wrap"));
        }

        VisualElement Card(StoryInfo s)
        {
            if (s.problem != null)
                return Ui.Box("story-card", Ui.Box("story-pic broken", new Icon("warn", 30)), Ui.Box("story-words", Ui.Text(s.title, "story-title"), Ui.Text("Can't be opened: " + s.problem, "dim wrap")));
            var pic = Ui.Box("story-pic " + Sky(s.story.StartScene.env));
            var view = Ui.Box("story-view"); view.pickingMode = PickingMode.Ignore; pic.Add(view);
            Pictures.Fill(view, "story:" + s.id + s.modified, 256, () => Thumbnailer.Scene(s.story.StartScene, 256));
            Ui.OnClick(pic, () => host.Edit(s));
            VisualElement more = null;
            more = Ui.IconBtn("dots", () => Popups.Commands(more, ("copy", "Duplicate", () => { host.Duplicate(s); Refresh(); }), ("share", "Copy story code", () => host.CopyCode(s)),
                ("trash", "Delete", () => Popups.Confirm("Delete story", "Delete \"" + s.title + "\"? This can't be undone.", "Delete", () => { host.Delete(s); Refresh(); }))), null, "ghost");
            return Ui.Box("story-card", pic, Ui.Box("story-words",
                Ui.Text(s.title, "story-title"),
                Ui.Text((s.author.Length > 0 ? "by " + s.author + " · " : "") + s.scenes + (s.scenes == 1 ? " scene" : " scenes"), "dim"),
                Ui.Box("story-actions", Ui.Btn("Play", "play", () => host.Play(s), "primary"), Ui.Btn("Edit", "edit", () => host.Edit(s)), Ui.Gap(), more)));
        }

        static string Sky(EnvironmentDef e) => Sky(e.sky == "Space" ? 0 : e.time);
        static string Sky(float hour) => hour < 5.5f || hour > 20.5f ? "night" : hour < 8 || hour > 17 ? "dusk" : "day";
    }
}
