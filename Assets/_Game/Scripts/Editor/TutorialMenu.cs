using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ExpandPuzzle.EditorTools
{
    /// <summary>Menu items for King Cubert's tutorials.</summary>
    public static class TutorialMenu
    {
        [MenuItem("Tools/Expand Puzzle/Tutorials/Reset (show all again)")]
        public static void ResetTutorials()
        {
            Tutorials.ResetAll();
            Tutorials.Enabled = true;
            Debug.Log("Tutorials reset: every tutorial plays again the next time its level comes up.");
        }

        [MenuItem("Tools/Expand Puzzle/Tutorials/Mark all as seen")]
        public static void MarkAllSeen()
        {
            foreach (var t in Tutorials.All) Tutorials.MarkSeen(t);
            Debug.Log("All tutorials marked as seen.");
        }

        [MenuItem("Tools/Expand Puzzle/Tutorials/Set up in open scene")]
        public static void SetUpInScene()
        {
            var manager = Object.FindFirstObjectByType<GameManager>();
            if (manager == null) { Debug.LogWarning("No GameManager in the open scene."); return; }
            Undo.RecordObject(manager, "Set up tutorials");
            SceneBuilder.AssignTutorialLook(manager);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            Debug.Log("King Cubert's sprites, bubble and voice assigned to " + manager.name + ".");
        }
    }
}
