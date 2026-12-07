using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ExpandPuzzle
{
    /// <summary>
    /// Web build in a phone or tablet browser only. Android, iOS, desktop browsers and the editor never
    /// run this: the whole class is compiled for the web player alone, and it also checks for a mobile browser.
    ///
    ///  - Resolution: Unity's web page renders every physical pixel (3x or more on most phones) with 4x MSAA
    ///    and soft shadows on top. Here the canvas renders at most at <see cref="MaxPixelRatio"/>x, which still
    ///    looks sharp on a phone and is roughly half the pixels. Works with any page that loads the build
    ///    (Unity's index.html, a single-file build, an iframe on the website), see Plugins/WebGL/SpotOnWeb.jslib.
    ///  - Frame pacing: GameManager asks for 60 fps, which is right on Android but in a browser makes Unity run on a
    ///    timer instead of the browser's own frame loop, and the motion comes out uneven. Here the browser drives it.
    ///    On 120 Hz screens every second browser frame is shown (steady 60 fps instead of a hot 120).
    ///  - Weak phones: if the game still stays well under 40 fps after the start, the resolution drops once more
    ///    to <see cref="FallbackPixelRatio"/>x.
    /// </summary>
    public static class WebMobileTuning
    {
        /// <summary>Highest pixel density the canvas renders at on a phone (the screen's own is usually 2.6 - 3.5).</summary>
        public const float MaxPixelRatio = 2f;
        /// <summary>Pixel density after the game has been too slow for a while.</summary>
        public const float FallbackPixelRatio = 1.5f;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern double SpotOnWeb_GetDevicePixelRatio();
        [DllImport("__Internal")] static extern void SpotOnWeb_SetDevicePixelRatio(double ratio);

        // After the first scene's Awake calls, so this wins over GameManager's targetFrameRate.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            if (!Application.isMobilePlatform) return;   // desktop browsers stay exactly as they are

            double native = SpotOnWeb_GetDevicePixelRatio();
            if (native > MaxPixelRatio) SpotOnWeb_SetDevicePixelRatio(MaxPixelRatio);

            // The browser's frame loop (requestAnimationFrame), one game frame per screen refresh.
            // With vSyncCount set the web player ignores targetFrameRate, also after a scene reload.
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 1;

            var go = new GameObject("Web Mobile Tuning");
            go.hideFlags = HideFlags.HideInHierarchy;
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Watcher>().canDrop = native > FallbackPixelRatio;
        }

        /// <summary>Measures the frame rate in 3 second windows: spots 120 Hz screens and phones that can't keep up.</summary>
        class Watcher : MonoBehaviour
        {
            const float Warmup = 3f;      // loading, first level build
            const float Window = 3f;
            const float HighRefresh = 100f;   // above this the screen runs at 120 / 144 Hz
            const float Slow = 40f;

            public bool canDrop;
            float m_Time;
            int m_Frames;
            int m_SlowWindows;
            bool m_RateChecked;

            void Update()
            {
                float dt = Time.unscaledDeltaTime;
                if (Time.realtimeSinceStartup < Warmup || dt > 0.25f) return;   // start-up, or the tab was hidden
                m_Time += dt;
                m_Frames++;
                if (m_Time < Window) return;
                float fps = m_Frames / m_Time;
                m_Time = 0f;
                m_Frames = 0;

                if (!m_RateChecked)
                {
                    m_RateChecked = true;
                    if (fps > HighRefresh) { QualitySettings.vSyncCount = 2; return; }   // every second frame: 60 on 120 Hz
                }
                if (!canDrop) { enabled = false; return; }
                m_SlowWindows = fps < Slow ? m_SlowWindows + 1 : 0;
                if (m_SlowWindows < 2) return;
                SpotOnWeb_SetDevicePixelRatio(FallbackPixelRatio);
                enabled = false;
            }
        }
#endif
    }
}
