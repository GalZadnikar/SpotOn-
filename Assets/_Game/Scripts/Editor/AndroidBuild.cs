using UnityEditor;
using UnityEngine;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>
    /// Tools > Expand Puzzle > Android: one-click APK build into &lt;project&gt;/Builds/Android
    /// (scenes from Build Settings, player settings left as they are).
    /// </summary>
    public static class AndroidBuild
    {
        [MenuItem("Tools/Expand Puzzle/Android/Build Android (APK)")]
        static void BuildFromMenu()
        {
            // Menu items discard return values, so show the result (or the reason nothing was built).
            string msg = Build();
            EditorUtility.DisplayDialog("Build Android", msg, "OK");
        }

        [MenuItem("Tools/Expand Puzzle/Android/Open Builds Folder")]
        static void OpenFolder()
        {
            string dir = OutputDir();
            System.IO.Directory.CreateDirectory(dir);
            EditorUtility.RevealInFinder(dir + "/");
        }

        static string OutputDir()
        {
            return System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Builds/Android"));
        }

        /// <summary>Builds the APK. Switches the active build target to Android if it is something else.</summary>
        public static string Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                return "Android Build Support is not installed. Unity Hub > Installs > this version > Add modules > Android Build Support.";
            var scenes = new System.Collections.Generic.List<string>();
            foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
            if (scenes.Count == 0) return "No scenes are enabled in Build Settings.";

            EditorUserBuildSettings.buildAppBundle = false;   // APK, installable directly on a phone
            string output = System.IO.Path.Combine(OutputDir(), PlayerSettings.productName + ".apk");
            System.IO.Directory.CreateDirectory(OutputDir());
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            });
            string msg = "Android build " + report.summary.result + " -> " + output + " (" + (report.summary.totalSize / (1024 * 1024)) + " MB, " + report.summary.totalTime.TotalSeconds.ToString("0") + " s)";
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log(msg);
                EditorUtility.RevealInFinder(output);
            }
            else Debug.LogError(msg);
            return msg;
        }
    }
}
