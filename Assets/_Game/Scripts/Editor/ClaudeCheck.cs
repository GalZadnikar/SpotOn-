// Temporary: lets Claude drive and inspect the game in Play mode with short calls. Safe to delete.
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ExpandPuzzle;

public static class ClaudeCheck
{
    const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static object F(object o, string n) { return o.GetType().GetField(n, BF).GetValue(o); }

    public static string Run(string cmd)
    {
        if (!Application.dataPath.Contains("/Projects/ExpandPuzzle/")) return "WRONG INSTANCE";
        if (!EditorApplication.isPlaying) return "NOT PLAYING";
        var gm = Object.FindFirstObjectByType<GameManager>();
        var sb = new StringBuilder();
        foreach (string raw in cmd.Split(';'))
        {
            string c = raw.Trim();
            if (c.Length == 0) continue;
            string arg = c.Contains(":") ? c.Substring(c.IndexOf(':') + 1) : "";
            string name = c.Contains(":") ? c.Substring(0, c.IndexOf(':')) : c;
            switch (name)
            {
                case "shot":
                {
                    // The editor is not focused: Play mode only moves when stepped, and ScreenCapture never fires.
                    // So: overlay canvases are put on the camera for one render into a texture.
                    Camera cam = Camera.main;
                    var moved = new System.Collections.Generic.List<Canvas>();
                    foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (cv.isRootCanvas && cv.renderMode == RenderMode.ScreenSpaceOverlay) moved.Add(cv);
                    var rt = new RenderTexture(540, 960, 24);
                    cam.targetTexture = rt;
                    foreach (var cv in moved) { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = cam.nearClipPlane + 0.02f; }
                    Canvas.ForceUpdateCanvases();
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(540, 960, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 540, 960), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    cam.targetTexture = null;
                    foreach (var cv in moved) cv.renderMode = RenderMode.ScreenSpaceOverlay;
                    Canvas.ForceUpdateCanvases();
                    System.IO.Directory.CreateDirectory("Claude outputs/feedback_check");
                    System.IO.File.WriteAllBytes("Claude outputs/feedback_check/" + arg + ".png", tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    rt.Release();
                    Object.DestroyImmediate(rt);
                    break;
                }
                case "frames":
                {
                    EditorApplication.isPaused = true;
                    float t0 = Time.time;
                    int n = int.Parse(arg);
                    for (int i = 0; i < n; i++) EditorApplication.Step();
                    sb.AppendLine("stepped " + n + " frames = " + (Time.time - t0).ToString("F2") + " s");
                    break;
                }
                case "step":
                {
                    string[] p = arg.Split(',');
                    bool ok = gm.Step(new Vector2Int(int.Parse(p[0]), int.Parse(p[1])), false);
                    sb.AppendLine("step " + arg + " -> " + ok);
                    break;
                }
                case "auto":
                {
                    // the next move of the shortest solution
                    SolveResult r = Solver.Solve(gm.Level, (BoardState)F(gm, "m_State"), 60000);
                    if (!r.solvable || r.steps.Count == 0) { sb.AppendLine("auto: no way (complete=" + r.complete + ")"); break; }
                    if (r.steps[0].block >= 0) { sb.AppendLine("auto: next is a wall drag"); break; }
                    sb.AppendLine("auto " + r.steps[0].dir + " -> " + gm.Step(r.steps[0].dir, false) + " (left " + (r.steps.Count - 1) + ")");
                    break;
                }
                case "level": gm.JumpToLevel(int.Parse(arg)); break;
                case "undo": gm.Undo(); break;
                case "picker": gm.ui.TogglePicker(); break;
                case "page":
                    typeof(GameUI).GetField("m_Page", BF).SetValue(gm.ui, int.Parse(arg));
                    gm.ui.RefreshPicker();
                    break;
                case "debug": gm.ui.ToggleDebug(); break;
                case "close": gm.ui.CloseMenus(); break;
                case "next": typeof(GameManager).GetMethod("OnWinNext", BF).Invoke(gm, null); break;
                case "tap":
                {
                    object coach = F(gm, "m_Coach");
                    if (coach != null) coach.GetType().GetMethod("Tap", BF).Invoke(coach, null);
                    break;
                }
                case "state":
                {
                    sb.AppendLine("frame=" + Time.frameCount + " level#=" + (gm.LevelIndex + 1) + " moves=" + gm.Moves + " solved=" + gm.Solved +
                                  " guide=" + (F(gm, "m_Guide") != null) + " dead=" + gm.DeadEnd);
                    var coach = F(gm, "m_Coach") as TutorialCoach;
                    sb.AppendLine(coach == null ? "coach: none" : "coach open=" + coach.IsOpen + " live=" + coach.Live + " blocking=" + coach.Blocking + " line=" + coach.LiveLine);
                    foreach (var t in Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        if (t.text.Length > 0 && t.color.a > 0.05f)
                            sb.AppendLine("  [" + t.transform.parent.name + "/" + t.name + "] " + (t.font != null ? t.font.name : "?") + ": " + t.text.Replace("\n", " "));
                    break;
                }
                case "tabs":
                {
                    Transform pages = gm.ui.pickerGrid.parent.Find("Pages");
                    var prt = (RectTransform)gm.ui.pickerGrid.parent;
                    sb.AppendLine("panel h=" + prt.rect.height.ToString("F0") + " tabsY=" + (pages != null ? pages.position.y.ToString("F0") : "-") + " open=" + gm.ui.PickerOpen);
                    break;
                }
                default: sb.AppendLine("? " + c); break;
            }
        }
        return sb.ToString();
    }
}
