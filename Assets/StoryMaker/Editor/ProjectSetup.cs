using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace StoryMaker.EditorTools
{
    /// <summary>The "Story Maker" menu: opens the right scene, builds the app and checks the assets it loads.</summary>
    public static class ProjectSetup
    {
        const string ScenePath = "Assets/Scenes/StoryMaker.unity", Resource = "Assets/StoryMaker/Resources/StoryMaker/";

        [InitializeOnLoadMethod]
        static void OnLoad() => EditorApplication.delayCall += () =>
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool("StoryMaker.Opened", false)) return;
            SessionState.SetBool("StoryMaker.Opened", true);
            CheckAssets();
            // A fresh copy of the project starts on an empty scene, where Play would do nothing.
            var s = SceneManager.GetActiveScene();
            if (s.path == "" && !s.isDirty && File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
        };

        [MenuItem("Story Maker/Open and play _F9", priority = 0)]
        static void OpenAndPlay()
        {
            if (EditorApplication.isPlaying) { EditorApplication.isPlaying = false; return; }
            if (!Open()) return;
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Story Maker/Open the scene", priority = 1)]
        static void OpenScene() => Open();

        static bool Open()
        {
            if (SceneManager.GetActiveScene().path == ScenePath) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ScenePath);
            return true;
        }

        [MenuItem("Story Maker/Stories folder", priority = 20)]
        static void Stories() { Directory.CreateDirectory(StoryStore.Folder); EditorUtility.RevealInFinder(StoryStore.Folder); }

        [MenuItem("Story Maker/Build for this computer...", priority = 40)]
        static void Build()
        {
            var target = EditorUserBuildSettings.selectedStandaloneTarget;
            string folder = EditorUtility.SaveFolderPanel("Where should the build go?", "", "Custom Story Maker");
            if (string.IsNullOrEmpty(folder)) return;
            string ext = target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneWindows ? ".exe" : target == BuildTarget.StandaloneOSX ? ".app" : ".x86_64";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = Path.Combine(folder, "Custom Story Maker" + ext), target = target, targetGroup = BuildTargetGroup.Standalone });
            if (report.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(report.summary.outputPath);
            else Debug.LogError("Story Maker: the build didn't finish. The errors above say why.");
        }

        sealed class BeforeBuild : IPreprocessBuildWithReport
        {
            public int callbackOrder => 0;
            public void OnPreprocessBuild(BuildReport report) => CheckAssets();
        }

        /// <summary>Puts back anything missing from the materials and interface settings that builds depend on.</summary>
        [MenuItem("Story Maker/Check assets", priority = 41)]
        static void CheckAssets()
        {
            Material("Lit", "Universal Render Pipeline/Lit"); Material("LitClear", "Universal Render Pipeline/Lit"); Material("LitLayer", "Universal Render Pipeline/Lit");
            foreach (var n in new[] { "Gizmo", "Sky", "Particle", "Text" }) Material(n, "StoryMaker/" + n);

            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Resource + "Story.tss");
            if (theme == null) { Debug.LogWarning("Story Maker: Story.tss didn't import, so the interface will be unstyled. Right-click it and choose Reimport."); return; }
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Resource + "Panel.asset");
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1600, 900); panel.match = 0.5f;
                AssetDatabase.CreateAsset(panel, Resource + "Panel.asset");
            }
            var so = new SerializedObject(panel);
            bool changed = false;
            if (panel.themeStyleSheet != theme) { panel.themeStyleSheet = theme; so.Update(); changed = true; }
            changed |= Fill(so, "m_AtlasBlitShader", "Hidden/Internal-UIRAtlasBlitCopy");
            changed |= Fill(so, "m_DefaultShader", "Hidden/Internal-UIRDefault");
            changed |= Fill(so, "m_CopyRegionShader", "Hidden/UIR/CopyRegion");
            if (!changed) return;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(panel); AssetDatabase.SaveAssetIfDirty(panel);
        }

        static bool Fill(SerializedObject so, string property, string shader)
        {
            var p = so.FindProperty(property);
            if (p == null || p.objectReferenceValue != null) return false;
            p.objectReferenceValue = Shader.Find(shader);
            return p.objectReferenceValue != null;
        }

        static void Material(string name, string shader)
        {
            string path = Resource + "Materials/" + name + ".mat";
            var s = Shader.Find(shader); if (s == null) return;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.shader == s && (name != "LitLayer" || m.IsKeywordEnabled("_DETAIL_MULX2"))) return;
            bool isNew = m == null;
            if (isNew) m = new Material(s); else m.shader = s;
            if (name == "Lit" || name == "LitClear") { m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_EMISSION"); }
            if (name == "LitClear") Looks.MakeClear(m); else if (name == "LitLayer") Looks.MakeLayer(m);
            if (isNew) { Directory.CreateDirectory(Resource + "Materials"); AssetDatabase.CreateAsset(m, path); }
            else { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }
        }
    }
}
