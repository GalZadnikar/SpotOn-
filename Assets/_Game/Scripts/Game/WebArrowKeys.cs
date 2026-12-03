using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Web (desktop browser) only: four arrow keycaps in the bottom-right corner (up on top, left / down / right
    /// below) that show how to play. They light up while the real arrow keys or WASD are held, and they can be
    /// clicked or held with the mouse as well: <see cref="GameInput"/> reads <see cref="Held"/> like a key.
    /// Built at runtime by <see cref="GameUI"/> (BuildExtras), so no scene change is needed.
    /// Hidden on phones/tablets (touch has the swipe pad) and in mobile builds.
    /// </summary>
    public class WebArrowKeys : MonoBehaviour
    {
        const float CapSize = 96f;
        const float Gap = 10f;
        const float Lift = 8f;          // how far the cap top stands above its base
        const float Margin = 44f;
        const float CaptionHeight = 40f;

        static WebArrowKeys s_Instance;

        /// <summary>Direction held with the mouse on a keycap (zero when none). Read by GameInput like a key.</summary>
        public static Vector2Int Held
        {
            get { return s_Instance != null && s_Instance.isActiveAndEnabled ? s_Instance.m_Held : Vector2Int.zero; }
        }

        /// <summary>True in a desktop web build, and in the editor while the web level set is active.</summary>
        public static bool Wanted
        {
            get
            {
                if (Application.platform == RuntimePlatform.WebGLPlayer) return !Application.isMobilePlatform;
                return Application.isEditor && Levels.UseWebSet;
            }
        }

        class Cap : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerEnterHandler
        {
            public WebArrowKeys owner;
            public Vector2Int dir;
            public RectTransform top;
            public Image topImage, arrow;
            public float press;     // 0 = up, 1 = pushed in (animated)
            public float flash;     // intro wave
            public bool pointerDown, pointerInside;
            public int pointerId;

            public void OnPointerDown(PointerEventData e)
            {
                pointerDown = true;
                pointerInside = true;
                pointerId = e.pointerId;
                owner.m_Held = dir;
                owner.m_Used = true;
            }

            public void OnPointerUp(PointerEventData e)
            {
                if (!pointerDown || e.pointerId != pointerId) return;
                pointerDown = false;
                if (owner.m_Held == dir) owner.m_Held = Vector2Int.zero;
            }

            public void OnPointerExit(PointerEventData e)
            {
                pointerInside = false;
                // Sliding off the cap lets go of it, like lifting the finger.
                if (pointerDown && e.pointerId == pointerId)
                {
                    pointerDown = false;
                    if (owner.m_Held == dir) owner.m_Held = Vector2Int.zero;
                }
            }

            public void OnPointerEnter(PointerEventData e) { pointerInside = true; }
        }

        Cap[] m_Caps;
        RectTransform m_Cluster;
        CanvasGroup m_Group;
        Vector2Int m_Held;
        bool m_Used;
        float m_Age;
        Color m_Ink = new Color(0.27f, 0.34f, 0.31f, 1f);
        Color m_Lit = new Color(0.29f, 0.74f, 0.45f, 1f);
        static Sprite s_Arrow;

        // ------------------------------------------------------------ building

        public static WebArrowKeys Create(GameUI ui)
        {
            if (ui == null || !Wanted) return null;
            Transform parent = ui.undoButton != null ? ui.undoButton.transform.parent : ui.transform;

            var go = new GameObject("Web Arrow Keys", typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            var keys = go.AddComponent<WebArrowKeys>();
            keys.Build(ui);
            return keys;
        }

        void Build(GameUI ui)
        {
            s_Instance = this;
            m_Cluster = (RectTransform)transform;
            m_Group = gameObject.AddComponent<CanvasGroup>();
            m_Lit = ui.primaryButton;

            Image card = ui.winBanner != null ? ui.winBanner.GetComponent<Image>() : null;
            Sprite rounded = card != null ? card.sprite : null;
            Font font = ui.font != null ? ui.font : (ui.levelLabel != null ? ui.levelLabel.font : null);

            float w = CapSize * 3f + Gap * 2f;
            float h = CapSize * 2f + Gap + Lift + CaptionHeight;
            m_Cluster.sizeDelta = new Vector2(w, h);

            m_Caps = new Cap[4];
            float row0 = CapSize * 0.5f;                       // bottom row centre
            float row1 = CapSize * 1.5f + Gap;                 // top row centre
            m_Caps[0] = MakeCap("Up", Vector2Int.up, new Vector2(0f, row1), rounded);
            m_Caps[1] = MakeCap("Left", Vector2Int.left, new Vector2(-(CapSize + Gap), row0), rounded);
            m_Caps[2] = MakeCap("Down", Vector2Int.down, new Vector2(0f, row0), rounded);
            m_Caps[3] = MakeCap("Right", Vector2Int.right, new Vector2(CapSize + Gap, row0), rounded);

            // Caption above the caps.
            var label = new GameObject("Caption", typeof(RectTransform));
            label.layer = gameObject.layer;
            label.transform.SetParent(m_Cluster, false);
            var text = label.AddComponent<Text>();
            text.font = font;
            text.fontSize = 26;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(m_Ink.r, m_Ink.g, m_Ink.b, 0.6f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.text = "Move: arrow keys or WASD";
            var lrt = text.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.sizeDelta = new Vector2(0f, CaptionHeight);
            lrt.anchoredPosition = Vector2.zero;
        }

        Cap MakeCap(string name, Vector2Int dir, Vector2 centre, Sprite rounded)
        {
            var go = new GameObject(name + " Key", typeof(RectTransform));
            go.layer = gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(m_Cluster, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(CapSize, CapSize);
            rt.anchoredPosition = centre;

            // The darker base is the key's side; it also takes the clicks.
            Image baseImage = go.AddComponent<Image>();
            SetSprite(baseImage, rounded);
            baseImage.color = new Color(m_Ink.r * 0.8f, m_Ink.g * 0.8f, m_Ink.b * 0.8f, 0.35f);
            baseImage.raycastTarget = true;

            var topGo = new GameObject("Top", typeof(RectTransform));
            topGo.layer = gameObject.layer;
            var top = (RectTransform)topGo.transform;
            top.SetParent(rt, false);
            top.anchorMin = Vector2.zero;
            top.anchorMax = Vector2.one;
            top.offsetMin = top.offsetMax = Vector2.zero;
            top.anchoredPosition = new Vector2(0f, Lift);
            Image topImage = topGo.AddComponent<Image>();
            SetSprite(topImage, rounded);
            topImage.color = Color.white;
            topImage.raycastTarget = false;

            var arrowGo = new GameObject("Arrow", typeof(RectTransform));
            arrowGo.layer = gameObject.layer;
            var art = (RectTransform)arrowGo.transform;
            art.SetParent(top, false);
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(CapSize * 0.46f, CapSize * 0.46f);
            float angle = dir == Vector2Int.up ? 0f : dir == Vector2Int.left ? 90f : dir == Vector2Int.down ? 180f : -90f;
            art.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image arrow = arrowGo.AddComponent<Image>();
            arrow.sprite = ArrowSprite;
            arrow.color = m_Ink;
            arrow.raycastTarget = false;

            var cap = go.AddComponent<Cap>();
            cap.owner = this;
            cap.dir = dir;
            cap.top = top;
            cap.topImage = topImage;
            cap.arrow = arrow;
            return cap;
        }

        static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            bool sliced = sprite != null && sprite.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            // Keep the corners key-sized whatever the card sprite's border is.
            if (sliced) image.pixelsPerUnitMultiplier = Mathf.Max(0.01f, Mathf.Max(sprite.border.x, sprite.border.w) / 22f);
        }

        /// <summary>A soft white triangle pointing up, drawn once.</summary>
        static Sprite ArrowSprite
        {
            get
            {
                if (s_Arrow != null) return s_Arrow;
                const int N = 64;
                var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Bilinear;
                Vector2 a = new Vector2(32f, 54f), b = new Vector2(8f, 14f), c = new Vector2(56f, 14f);
                var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Mathf.Max(Edge(p, a, b), Mathf.Max(Edge(p, b, c), Edge(p, c, a)));
                    float alpha = Mathf.Clamp01(0.5f - d);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
                tex.SetPixels32(px);
                tex.Apply();
                s_Arrow = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
                return s_Arrow;
            }
        }

        // Signed distance from p to the line through a-b (negative inside a counter-clockwise triangle).
        static float Edge(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 e = b - a;
            Vector2 n = new Vector2(e.y, -e.x).normalized;
            return Vector2.Dot(p - a, n);
        }

        // ------------------------------------------------------------ every frame

        void OnDisable()
        {
            m_Held = Vector2Int.zero;
            if (m_Caps != null) foreach (Cap c in m_Caps) if (c != null) c.pointerDown = false;
        }

        void OnDestroy()
        {
            if (s_Instance == this) s_Instance = null;
        }

        void Update()
        {
            if (m_Caps == null) return;
            float dt = Time.unscaledDeltaTime;
            m_Age += dt;

            Layout();

            Keyboard kb = Keyboard.current;
            for (int i = 0; i < m_Caps.Length; i++)
            {
                Cap c = m_Caps[i];
                bool key = KeyHeld(kb, c.dir);
                if (key) m_Used = true;
                bool down = key || c.pointerDown;

                // Intro: the caps light up one after another once, so the player notices them.
                float wave = m_Age - 0.9f - i * 0.14f;
                c.flash = !m_Used && wave > 0f && wave < 0.32f ? Mathf.Sin(wave / 0.32f * Mathf.PI) : 0f;

                c.press = Mathf.MoveTowards(c.press, down ? 1f : 0f, dt * 22f);
                float lit = Mathf.Max(c.press, c.flash);
                c.top.anchoredPosition = new Vector2(0f, Mathf.Lerp(Lift, 1f, c.press));
                c.topImage.color = Color.Lerp(Color.white, m_Lit, lit);
                c.arrow.color = Color.Lerp(m_Ink, Color.white, lit);
                float hover = c.pointerInside && !c.pointerDown ? 1.04f : 1f;
                c.transform.localScale = Vector3.one * hover;
            }

            // Fade in after the level appears.
            m_Group.alpha = Mathf.Clamp01((m_Age - 0.3f) / 0.4f) * 0.95f;
        }

        static bool KeyHeld(Keyboard kb, Vector2Int dir)
        {
            if (kb == null) return false;
            if (dir == Vector2Int.up) return kb.upArrowKey.isPressed || kb.wKey.isPressed;
            if (dir == Vector2Int.down) return kb.downArrowKey.isPressed || kb.sKey.isPressed;
            if (dir == Vector2Int.left) return kb.leftArrowKey.isPressed || kb.aKey.isPressed;
            return kb.rightArrowKey.isPressed || kb.dKey.isPressed;
        }

        /// <summary>
        /// Bottom-right corner beside the booster row when there is room (landscape); in a narrow window it
        /// moves up above the booster row and gets a little smaller.
        /// </summary>
        void Layout()
        {
            var parent = m_Cluster.parent as RectTransform;
            if (parent == null) return;
            float width = parent.rect.width;
            float barHalf = 162f * Boosters.All.Length * 0.5f;
            float free = width * 0.5f - barHalf - 24f;
            bool roomy = free >= m_Cluster.sizeDelta.x + Margin;
            float scale = roomy ? 1f : 0.8f;
            m_Cluster.localScale = new Vector3(scale, scale, 1f);
            m_Cluster.anchoredPosition = roomy ? new Vector2(-Margin, 36f) : new Vector2(-28f, 40f + 132f + 40f);
        }
    }
}
