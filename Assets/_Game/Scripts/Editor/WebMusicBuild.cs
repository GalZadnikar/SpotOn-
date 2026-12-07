using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine.SceneManagement;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>
    /// Web builds only: while the scene is built, GameAudio's music list is replaced by its Web Music list, so the
    /// other tracks stay out of the web download. The scene file itself is not changed, and Android builds and
    /// Play mode keep the full list.
    /// </summary>
    public class WebMusicBuild : IProcessSceneWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return;   // Play mode in the editor
            if (report.summary.platform != BuildTarget.WebGL) return;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var audio in root.GetComponentsInChildren<GameAudio>(true))
                {
                    if (audio.webMusic == null || audio.webMusic.Length == 0) continue;
                    audio.music = audio.webMusic;
                    UnityEngine.Debug.Log("[ExpandPuzzle] Web build: " + audio.music.Length + " music track(s) kept.");
                }
            }
        }
    }
}
