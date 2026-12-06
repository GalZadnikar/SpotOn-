using UnityEditor;
using UnityEngine;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>
    /// Tools > Expand Puzzle > Level Set (which level file the editor and Play mode use)
    /// and Tools > Expand Puzzle > Web (player settings and build for the browser).
    /// </summary>
    public static class WebSetup
    {
        const string SetMenu = "Tools/Expand Puzzle/Level Set/";

        [MenuItem(SetMenu + "Follow build target", false, 0)] static void SetAuto() { Choose(0); }
        [MenuItem(SetMenu + "Mobile (Levels.txt)", false, 1)] static void SetMobile() { Choose(1); }
        [MenuItem(SetMenu + "Web (LevelsWeb.txt)", false, 2)] static void SetWeb() { Choose(2); }
        [MenuItem(SetMenu + "Follow build target", true)] static bool CheckAuto() { return Tick(0); }
        [MenuItem(SetMenu + "Mobile (Levels.txt)", true)] static bool CheckMobile() { return Tick(1); }
        [MenuItem(SetMenu + "Web (LevelsWeb.txt)", true)] static bool CheckWeb() { return Tick(2); }

        static bool Tick(int v)
        {
            Menu.SetChecked(SetMenu + new[] { "Follow build target", "Mobile (Levels.txt)", "Web (LevelsWeb.txt)" }[v],
                EditorPrefs.GetInt(Levels.EditorSetKey, 0) == v);
            return true;
        }

        static void Choose(int v)
        {
            EditorPrefs.SetInt(Levels.EditorSetKey, v);
            if (!EditorApplication.isPlaying) Levels.Reload();
            Debug.Log("Level set: " + (Levels.UseWebSet ? "web (" : "mobile (") + Levels.FilePath(Levels.UseWebSet) + "). Reopen the Level Editor to load it.");
        }

        /// <summary>Player settings for the browser build: landscape canvas that fills the page, small download.</summary>
        [MenuItem("Tools/Expand Puzzle/Web/Apply Web Player Settings")]
        public static string ApplyPlayerSettings()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;   // works on hosts that don't send Content-Encoding (itch.io, GitHub Pages)
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.memorySize = 256;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = false;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            return "Web player settings applied: Brotli + fallback, data caching, 1280x720 default canvas, low stripping.";
        }

        /// <summary>Builds the web player into &lt;project&gt;/Builds/Web (scenes from Build Settings).</summary>
        [MenuItem("Tools/Expand Puzzle/Web/Build Web Player")]
        static void BuildFromMenu()
        {
            // Menu items discard return values, so show the result (or the reason nothing was built).
            string msg = Build();
            Debug.Log(msg);
            EditorUtility.DisplayDialog("Build Web Player", msg, "OK");
        }

        public static string Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                return "Web Build Support is not installed. Unity Hub > Installs > this version > Add modules > Web Build Support.";
            ApplyPlayerSettings();
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
            string output = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Builds/Web"));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            });
            string msg = "Web build " + report.summary.result + " -> " + output + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB, " + report.summary.totalTime.TotalSeconds.ToString("0") + " s)";
            Debug.Log(msg);
            return msg;
        }
    }
}
