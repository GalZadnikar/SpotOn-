using System;
using System.Collections.Generic;
using LivelyChatBubbles;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// King Cubert, the crowned square, explains things in a speech bubble (a LivelyChatBubbles bubble).
    /// Builds its own overlay canvas. While it talks the game takes no input; a tap shows the whole line
    /// at once, the next tap goes on. A ring and a spotlight in the dimmed screen show what the line is about.
    /// <para>Live captions (<see cref="PlayLive"/>) are for learning by doing: no dim, nothing to tap, the board
    /// keeps taking swipes and the game moves the caption on when the player has done what it says.</para>
    /// </summary>
    public partial class TutorialCoach : MonoBehaviour
    {
        public struct Look
        {
            public Sprite body, eyes, eyesClosed, crown;
            public Sprite ring, hand;
            /// <summary>A LivelyChatBubbles bubble prefab (ChatBubbleWhite).</summary>
            public GameObject bubblePrefab;
            public Font font;
            /// <summary>Display font for the Skip button (empty = <see cref="font"/>).</summary>
            public Font titleFont;
            public AudioClip voice;
        }

        class TapCatcher : MonoBehaviour, IPointerClickHandler
        {
            public Action clicked;
            public void OnPointerClick(PointerEventData eventData) { if (clicked != null) clicked(); }
        }

        const float CharsPerSecond = 75f;   // quick: a short line is there before the player taps
        const float KingWidth = 340f, KingHeight = 399f;

        RectTransform m_Root, m_Panel, m_King, m_KingBody, m_Crown, m_Ring, m_Hand, m_BubbleRt, m_Skip;
        Image m_Dim, m_Eyes, m_EyesClosed, m_RingImage, m_HandImage;
        Image m_Continue;       // small bouncing arrow in the bubble's corner: "tap for more"
        SpotShade m_Shade;      // the dark layer with a soft hole around what the king points at
        float m_Spot;           // 0 = no hole, 1 = hole fully open
        Vector2 m_SpotAt;
        bool m_Live;            // a caption while the player plays: takes no input, blocks nothing
        ChatBubble m_Bubble;
        AudioSource m_Voice;

        TutorialLine[] m_Lines;
        Func<TutorialFocus, Vector2?> m_Resolve;
        Action m_Done;
        int m_Line = -1;
        string m_Text = "";
        char[] m_Template;
        float m_Shown;          // characters revealed so far
        int m_Visible;          // visible (non-tag) characters in the line
        int m_LastSound;

        float m_Open;           // 0..1 fade/slide in
        bool m_Closing;
        float m_LinePop;        // 1 on a new line, eases to 0
        float m_Blink = 2f;
        float m_Top;            // 0 = panel at the bottom, 1 = at the top
        bool m_WantTop;
        bool m_Skipped;

        /// <summary>True when the player pressed Skip during the last tutorial.</summary>
        public bool Skipped { get { return m_Skipped; } }

        /// <summary>True from the first line until the king has left.</summary>
        public bool IsOpen { get { return m_Line >= 0; } }

        /// <summary>True while the king talks and waits for taps: the game ignores swipes meanwhile. A live caption never blocks.</summary>
        public bool Blocking { get { return m_Line >= 0 && !m_Live; } }

        /// <summary>True while a live caption is up.</summary>
        public bool Live { get { return m_Line >= 0 && m_Live; } }

        public static TutorialCoach Create(Look look)
        {
            var go = new GameObject("Tutorial Coach", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            var coach = go.AddComponent<TutorialCoach>();
            coach.Build(look);
            go.SetActive(false);
            return coach;
        }

        // ---------------------------------------------------------------- building

        void Build(Look look)
        {
            m_Root = (RectTransform)transform;

            // Dim + tap catcher over the whole screen.
            m_Dim = NewImage("Dim", m_Root, null);
            Stretch(m_Dim.rectTransform, 400f);
            m_Dim.color = new Color(0.05f, 0.06f, 0.1f, 0f);
            m_Dim.raycastTarget = true;
            m_Dim.gameObject.AddComponent<TapCatcher>().clicked = Tap;

            // The visible dark layer: dark enough to read as "look here", with a soft hole around the thing in question.
            var shadeGo = new GameObject("Shade", typeof(RectTransform));
            shadeGo.transform.SetParent(m_Root, false);
            m_Shade = shadeGo.AddComponent<SpotShade>();
            m_Shade.raycastTarget = false;
            m_Shade.rectTransform.anchorMin = m_Shade.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            m_Shade.rectTransform.sizeDelta = Vector2.zero;
            m_Shade.color = new Color(0.05f, 0.06f, 0.1f, 0f);

            // Pointer: a pulsing ring. (No tapping hand any more: it told players to tap things that want a swipe.)
            m_RingImage = NewImage("Ring", m_Root, look.ring);
            m_Ring = m_RingImage.rectTransform;
            m_Ring.sizeDelta = new Vector2(230f, 230f);
            m_RingImage.color = new Color(1f, 0.86f, 0.3f, 0f);
            m_HandImage = NewImage("Hand", m_Root, look.hand);
            m_Hand = m_HandImage.rectTransform;
            m_Hand.sizeDelta = new Vector2(170f, 170f);
            m_Hand.pivot = new Vector2(0.3f, 0.92f);   // the fingertip of the DawnOfPlay hand sprite
            m_HandImage.preserveAspect = true;
            m_HandImage.color = new Color(1f, 1f, 1f, 0f);

            // Panel: the king on the left, the bubble to his right. Slides between the bottom and the top.
            var panel = new GameObject("Panel", typeof(RectTransform));
            m_Panel = (RectTransform)panel.transform;
            m_Panel.SetParent(m_Root, false);
            m_Panel.anchorMin = new Vector2(0f, 0f);
            m_Panel.anchorMax = new Vector2(1f, 0f);
            m_Panel.pivot = new Vector2(0.5f, 0f);
            m_Panel.sizeDelta = new Vector2(0f, 560f);

            var king = new GameObject("King Cubert", typeof(RectTransform));
            m_King = (RectTransform)king.transform;
            m_King.SetParent(m_Panel, false);
            m_King.anchorMin = m_King.anchorMax = new Vector2(0f, 0f);
            m_King.pivot = new Vector2(0.5f, 0f);
            m_King.sizeDelta = new Vector2(KingWidth, KingHeight);

            var body = new GameObject("Body", typeof(RectTransform));
            m_KingBody = (RectTransform)body.transform;
            m_KingBody.SetParent(m_King, false);
            m_KingBody.pivot = new Vector2(0.5f, 0.06f);   // squash from the feet
            Stretch(m_KingBody, 0f);
            Image bodyImage = NewImage("Square", m_KingBody, look.body);
            Stretch(bodyImage.rectTransform, 0f);
            m_Eyes = NewImage("Eyes", m_KingBody, look.eyes);
            Stretch(m_Eyes.rectTransform, 0f);
            m_EyesClosed = NewImage("Eyes closed", m_KingBody, look.eyesClosed);
            Stretch(m_EyesClosed.rectTransform, 0f);
            m_EyesClosed.enabled = false;
            Image crown = NewImage("Crown", m_KingBody, look.crown);
            m_Crown = crown.rectTransform;
            m_Crown.pivot = new Vector2(0.5f, 0.63f);   // the bottom of the crown band, where it sits on his head
            Stretch(m_Crown, 0f);

            // Speech bubble from Lively Chat Bubbles. Its own animator and typewriter are not used:
            // the typewriter needs the old Input Manager, and the pop is done here.
            if (look.bubblePrefab != null)
            {
                GameObject b = Instantiate(look.bubblePrefab, m_Panel, false);
                b.name = "Speech bubble";
                var animator = b.GetComponent<Animator>();
                if (animator != null) animator.enabled = false;
                m_Bubble = b.GetComponent<ChatBubble>();
                m_BubbleRt = (RectTransform)b.transform;
                m_BubbleRt.anchorMin = m_BubbleRt.anchorMax = new Vector2(0f, 0f);
                m_BubbleRt.pivot = new Vector2(0f, 0f);
                m_BubbleRt.localScale = Vector3.one;
                if (m_Bubble != null)
                {
                    m_Bubble.AutoSize = true;
                    m_Bubble.MessageWrapWidth = 560f;
                    m_Bubble.MessageMinimumSize = new Vector2(200f, 60f);
                    if (m_Bubble.MessageComponent != null)
                    {
                        m_Bubble.MessageComponent.fontSize = 44;
                        m_Bubble.MessageComponent.supportRichText = true;
                        m_Bubble.MessageComponent.lineSpacing = 0.95f;
                        m_Bubble.MessageComponent.raycastTarget = false;
                    }
                    m_Bubble.BindNameValue(Tutorials.KingName);
                    m_Bubble.BindExtenderDock(ExtenderBorderEnum.Left);
                    m_Bubble.BindExtenderPosition(0.22f);
                }
                foreach (var g in b.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            }

            // "Tap for more": a small arrow that bounces inside the bubble's bottom right corner once the line is complete.
            m_Continue = NewImage("Continue arrow", m_Panel, CoachArt.Triangle());
            m_Continue.color = new Color(0.91f, 0.34f, 0.3f, 0f);
            var crt = m_Continue.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(34f, 30f);

            // Skip: ends the whole tutorial (it still counts as seen). A white pill like the game's buttons,
            // just above the bubble's top right corner, so it never covers the HUD or the board's pumps.
            Image pill = NewImage("Skip", m_Panel, CoachArt.Pill());
            pill.type = Image.Type.Sliced;
            pill.color = new Color(1f, 1f, 1f, 0.94f);
            pill.raycastTarget = true;
            m_Skip = pill.rectTransform;
            m_Skip.anchorMin = m_Skip.anchorMax = new Vector2(0f, 0f);
            m_Skip.pivot = new Vector2(1f, 0f);
            m_Skip.sizeDelta = new Vector2(176f, 66f);
            var pillShadow = pill.gameObject.AddComponent<Shadow>();
            pillShadow.effectColor = new Color(0f, 0f, 0f, 0.22f);
            pillShadow.effectDistance = new Vector2(0f, -6f);
            Text skip = NewText("Label", m_Skip, look.titleFont != null ? look.titleFont : look.font, 36, TextAnchor.MiddleCenter);
            skip.text = "SKIP";
            skip.color = new Color(0.23f, 0.21f, 0.4f, 1f);
            Stretch(skip.rectTransform, 0f);
            skip.rectTransform.offsetMax = new Vector2(-44f, 0f);
            for (int i = 0; i < 2; i++)
            {
                // Two chunky arrowheads: fast forward.
                Image head = NewImage("Arrow " + (i + 1), m_Skip, CoachArt.Triangle());
                head.color = skip.color;
                head.rectTransform.anchorMin = head.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                head.rectTransform.sizeDelta = new Vector2(22f, 20f);
                head.rectTransform.anchoredPosition = new Vector2(-50f + i * 17f, 0f);
                head.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);   // the sprite points down
            }
            pill.gameObject.AddComponent<TapCatcher>().clicked = () => { m_Skipped = true; Close(); };

            if (look.voice != null)
            {
                m_Voice = gameObject.AddComponent<AudioSource>();
                m_Voice.playOnAwake = false;
                m_Voice.clip = look.voice;
                m_Voice.volume = 0.35f;
            }
        }

        static Image NewImage(string name, Transform parent, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(string name, Transform parent, Font font, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        static void Stretch(RectTransform rt, float bleed)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-bleed, -bleed);
            rt.offsetMax = new Vector2(bleed, bleed);
        }

        // ---------------------------------------------------------------- playing

        /// <param name="resolve">Turns a focus into a screen point (pixels), or null when there is nothing to point at.</param>
        /// <param name="done">Called once the king has finished (or was skipped).</param>
        public void Play(TutorialLine[] lines, Func<TutorialFocus, Vector2?> resolve, Action done)
        {
            Play(lines, resolve, done, false);
        }

        /// <summary>
        /// A caption while the player plays: no dim, no taps taken, the board stays live. The game calls
        /// <see cref="AdvanceLive"/> when the player has done what the line says and <see cref="CloseLive"/> at the end.
        /// </summary>
        public void PlayLive(TutorialLine[] lines, Func<TutorialFocus, Vector2?> resolve)
        {
            Play(lines, resolve, null, true);
        }

        /// <summary>Live caption: on to the next line (leaves after the last one).</summary>
        public void AdvanceLive()
        {
            if (Live && !m_Closing) Next();
        }

        /// <summary>Live caption: the king leaves.</summary>
        public void CloseLive()
        {
            if (Live) Close();
        }

        /// <summary>Which line a live caption is on (-1 = none).</summary>
        public int LiveLine { get { return Live && !m_Closing ? m_Line : -1; } }

        void Play(TutorialLine[] lines, Func<TutorialFocus, Vector2?> resolve, Action done, bool live)
        {
            if (lines == null || lines.Length == 0) { if (done != null) done(); return; }
            m_Live = live;
            if (m_Dim != null) m_Dim.raycastTarget = !live;   // a live caption lets every touch through to the board
            if (m_Skip != null) m_Skip.gameObject.SetActive(!live);
            m_Spot = 0f;
            gameObject.SetActive(true);
            ApplyKingSkin();   // fruit skin: King Ananas the pineapple (TutorialCoach.Skins.cs)
            m_Lines = lines;
            m_Resolve = resolve;
            m_Done = done;
            m_Closing = false;
            m_Skipped = false;
            m_Open = 0f;
            m_Line = -1;
            m_WantTop = WantsTop(lines[0].focus);
            m_Top = m_WantTop ? 1f : 0f;
            Next();
        }

        /// <summary>Leaves at once without the exit animation (level changed underneath).</summary>
        public void Abort()
        {
            m_Line = -1;
            m_Lines = null;
            m_Done = null;
            gameObject.SetActive(false);
        }

        void Tap()
        {
            if (m_Line < 0 || m_Closing || m_Live) return;
            if (m_Shown < m_Visible) { m_Shown = m_Visible; Reveal(); return; }   // first tap: the whole line
            Next();
        }

        void Next()
        {
            m_Line++;
            if (m_Line >= m_Lines.Length) { Close(); return; }
            TutorialLine line = m_Lines[m_Line];
            m_Text = SkinText(line.text ?? "");
            m_Template = Template(m_Text, out m_Visible);
            m_Shown = 0f;
            m_LastSound = 0;
            m_LinePop = 1f;
            m_WantTop = WantsTop(line.focus);

            if (m_Bubble != null)
            {
                // Size the bubble for the whole line first, so it does not grow while the text types in.
                m_Bubble.MessageMinimumSize = new Vector2(200f, 60f);
                m_Bubble.PerformManualSize(m_Text);
                Reveal();
            }
        }

        void Close()
        {
            if (m_Closing || m_Line < 0) return;
            m_Closing = true;
        }

        /// <summary>The text with tags kept and every visible character blanked: it fills in from the front.</summary>
        static char[] Template(string value, out int visible)
        {
            var t = new char[value.Length];
            visible = 0;
            bool inTag = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '<') inTag = true;
                t[i] = inTag ? c : ' ';
                if (!inTag && c != ' ') visible++;
                if (c == '>') inTag = false;
            }
            return t;
        }

        void Reveal()
        {
            if (m_Bubble == null || m_Template == null) return;
            int want = Mathf.FloorToInt(m_Shown), n = 0;
            var chars = (char[])m_Template.Clone();
            bool inTag = false;
            for (int i = 0; i < m_Text.Length && n < want; i++)
            {
                char c = m_Text[i];
                if (c == '<') inTag = true;
                if (!inTag)
                {
                    chars[i] = c;
                    if (c != ' ') n++;
                }
                if (c == '>') inTag = false;
            }
            m_Bubble.BindMessageValue(new string(chars));
        }

        bool WantsTop(TutorialFocus focus)
        {
            // Keep the king out of the way: if what he points at is low on the screen, he talks from the top.
            // Not for a booster button on a phone: his bottom spot is already above the booster bar, and up at the
            // top nobody looked down at the button he was talking about.
            bool boosterButton = focus == TutorialFocus.BoosterHint || focus == TutorialFocus.BoosterStepBack ||
                                 focus == TutorialFocus.BoosterPop || focus == TutorialFocus.BoosterClear;
            if (boosterButton && Screen.width <= Screen.height * 1.15f) return false;
            Vector2? p = m_Resolve != null ? m_Resolve(focus) : null;
            return p.HasValue && p.Value.y < Screen.height * 0.5f;
        }

        // ---------------------------------------------------------------- animation

        void Update()
        {
            if (m_Line < 0) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float t = Time.unscaledTime;

            // Keyboard in the editor: space or return = tap.
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Tap();
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !m_Live) Close();

            if (m_Closing)
            {
                m_Open = Mathf.MoveTowards(m_Open, 0f, dt / 0.3f);
                if (m_Open <= 0f)
                {
                    Action done = m_Done;
                    Abort();
                    if (done != null) done();
                    return;
                }
            }
            else m_Open = Mathf.MoveTowards(m_Open, 1f, dt / 0.45f);

            // Typewriter.
            if (!m_Closing && m_Shown < m_Visible)
            {
                m_Shown = Mathf.Min(m_Visible, m_Shown + CharsPerSecond * dt);
                Reveal();
                int shown = Mathf.FloorToInt(m_Shown);
                if (m_Voice != null && GameAudio.Enabled && shown - m_LastSound >= 3)
                {
                    m_LastSound = shown;
                    m_Voice.pitch = UnityEngine.Random.Range(1.05f, 1.35f);
                    m_Voice.Play();
                }
            }
            bool talking = m_Shown < m_Visible && !m_Closing;

            float open = Back(m_Open);
            // The tap catcher stays invisible; the shade does the darkening (none at all under a live caption).
            if (m_Shade != null) m_Shade.color = new Color(0.05f, 0.06f, 0.1f, m_Live ? 0f : 0.62f * Mathf.Clamp01(m_Open));

            // Panel: bottom (above the booster bar) or top (under the HUD).
            m_Top = Mathf.MoveTowards(m_Top, m_WantTop ? 1f : 0f, dt * 3.5f);
            float rootH = m_Root.rect.height;
            float top = Smooth(m_Top);
            // Landscape (web, tablets on their side): there is little height, so the king and his bubble
            // shrink and sit over the booster bar (or just under the HUD) instead of over the board.
            bool landscape = m_Root.rect.width > rootH * 1.15f;
            float scale = landscape ? 0.72f : 1f;
            m_Panel.localScale = new Vector3(scale, scale, 1f);
            m_Panel.sizeDelta = new Vector2(m_Root.rect.width / scale - m_Root.rect.width, 560f);
            float bottomY = landscape ? 4f : 250f;
            float topY = landscape ? rootH - 420f * scale - 150f : rootH - 560f - 270f;
            m_Panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(bottomY, topY, top));

            // King: slides in from the left with an overshoot, bobs, squashes when talking, hops on a new line.
            m_LinePop = Mathf.MoveTowards(m_LinePop, 0f, dt * 2.5f);
            float hop = Mathf.Sin(m_LinePop * Mathf.PI) * 34f * m_LinePop;
            m_King.anchoredPosition = new Vector2(Mathf.Lerp(-260f, 190f, open), 10f + hop + Mathf.Sin(t * 2.1f) * 6f);
            float squash = talking ? Mathf.Sin(t * 22f) * 0.045f : Mathf.Sin(t * 2.1f + 1f) * 0.015f;
            squash += Mathf.Sin(m_LinePop * Mathf.PI * 2f) * 0.08f * m_LinePop;
            m_KingBody.localScale = new Vector3(1f + squash, 1f - squash, 1f);
            m_Crown.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * (talking ? 9f : 2.3f)) * (talking ? 5f : 2.5f) + hop * 0.12f);

            m_Blink -= dt;
            if (m_Blink < 0f) m_Blink = UnityEngine.Random.Range(2.2f, 4.5f);
            bool closed = m_Blink < 0.12f;
            m_Eyes.enabled = !closed;
            m_EyesClosed.enabled = closed;

            // Bubble beside the king's head; pops on every new line.
            if (m_BubbleRt != null)
            {
                m_BubbleRt.anchoredPosition = new Vector2(m_King.anchoredPosition.x + KingWidth * 0.5f + 34f, 150f);
                float pop = m_Open * (1f + 0.08f * Mathf.Sin(m_LinePop * Mathf.PI * 3f) * m_LinePop);
                m_BubbleRt.localScale = new Vector3(pop, pop, 1f);
                // Never off the right edge of the screen.
                float right = m_BubbleRt.anchoredPosition.x + m_BubbleRt.rect.width;
                float room = m_Panel.rect.width - 24f;
                if (right > room) m_BubbleRt.anchoredPosition -= new Vector2(right - room, 0f);
            }
            if (m_Continue != null && m_BubbleRt != null)
            {
                float bounce = Mathf.Abs(Mathf.Sin(t * 4.5f)) * 9f;
                m_Continue.rectTransform.anchoredPosition = m_BubbleRt.anchoredPosition + new Vector2(m_BubbleRt.rect.width - 44f, 30f + bounce);
                float a = !talking && !m_Closing && !m_Live ? 1f : 0f;
                m_Continue.color = new Color(0.91f, 0.34f, 0.3f, a * Mathf.Clamp01(m_Open));
            }
            if (m_Skip != null && m_Skip.gameObject.activeSelf)
            {
                m_Skip.localScale = Vector3.one * Mathf.Clamp01(m_Open);
                if (m_BubbleRt != null)
                    m_Skip.anchoredPosition = m_BubbleRt.anchoredPosition + new Vector2(m_BubbleRt.rect.width - 10f, m_BubbleRt.rect.height + 6f);
            }

            UpdatePointer(t, dt);
        }

        void UpdatePointer(float t, float dt)
        {
            Vector2? screen = null;
            if (!m_Closing && m_Line >= 0 && m_Line < m_Lines.Length && m_Resolve != null)
                screen = m_Resolve(m_Lines[m_Line].focus);

            float target = screen.HasValue ? 1f : 0f;
            float a = Mathf.MoveTowards(m_RingImage.color.a, target, dt * 4f);
            if (screen.HasValue)
            {
                Vector2 local;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Root, screen.Value, null, out local);
                // The canvas pivot is its centre, so local points are relative to the middle of the screen.
                m_Ring.anchoredPosition = local;
                m_SpotAt = local;
                float pulse = 1f + 0.12f * Mathf.Sin(t * 5f);
                m_Ring.localScale = new Vector3(pulse, pulse, 1f);
            }
            m_RingImage.color = new Color(1f, 0.86f, 0.3f, a * 0.95f);
            m_HandImage.color = new Color(1f, 1f, 1f, 0f);   // the hand that shows moves is the game's own (HintHand), under this canvas

            // Spotlight: the hole opens around the ring and closes when there is nothing to point at.
            m_Spot = Mathf.MoveTowards(m_Spot, screen.HasValue && !m_Live ? 1f : 0f, dt * 3.5f);
            if (m_Shade != null) m_Shade.SetHole(m_SpotAt, 150f * Smooth(m_Spot), 250f * Smooth(m_Spot));
        }

        static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        /// <summary>Ease-out with a little overshoot.</summary>
        static float Back(float k)
        {
            k = Mathf.Clamp01(k);
            const float s = 1.7f;
            k -= 1f;
            return k * k * ((s + 1f) * k + s) + 1f;
        }
    }

    /// <summary>
    /// A dark layer over the whole screen with a soft round hole: everything is dimmed except what the king
    /// points at. One mesh (two rings around the hole), so there are no seams. The colour's alpha is the darkness.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class SpotShade : MaskableGraphic
    {
        const int Segments = 48;
        const float Far = 9000f;   // canvas units: well past any screen edge

        Vector2 m_Center;
        float m_Inner, m_Outer;

        /// <param name="inner">Fully clear up to here (0 with <paramref name="outer"/> 0 = no hole).</param>
        /// <param name="outer">Fully dark from here on.</param>
        public void SetHole(Vector2 center, float inner, float outer)
        {
            if (center == m_Center && Mathf.Approximately(inner, m_Inner) && Mathf.Approximately(outer, m_Outer)) return;
            m_Center = center;
            m_Inner = inner;
            m_Outer = Mathf.Max(inner, outer);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color32 dark = color;
            Color32 clear = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i <= Segments; i++)
            {
                float angle = i / (float)Segments * Mathf.PI * 2f;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                vh.AddVert(m_Center + dir * m_Inner, clear, Vector2.zero);
                vh.AddVert(m_Center + dir * m_Outer, dark, Vector2.zero);
                vh.AddVert(m_Center + dir * Far, dark, Vector2.zero);
            }
            for (int i = 0; i < Segments; i++)
            {
                int a = i * 3, b = a + 3;
                if (m_Outer > m_Inner)
                {
                    vh.AddTriangle(a, a + 1, b + 1);
                    vh.AddTriangle(a, b + 1, b);
                }
                vh.AddTriangle(a + 1, a + 2, b + 2);
                vh.AddTriangle(a + 1, b + 2, b + 1);
            }
        }
    }

    /// <summary>Small white shapes drawn in code for the tutorial overlay (no art files needed).</summary>
    public static class CoachArt
    {
        static Sprite s_Triangle, s_Pill;

        /// <summary>A rounded triangle pointing down.</summary>
        public static Sprite Triangle()
        {
            if (s_Triangle != null) return s_Triangle;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            // Three corner discs and the triangle between them: distance to the triangle, minus a corner radius.
            Vector2 a = new Vector2(12f, 50f), b = new Vector2(52f, 50f), c = new Vector2(32f, 14f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = TriangleDistance(p, a, b, c) - 7f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s_Triangle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return s_Triangle;
        }

        /// <summary>A white disc that slices into a pill of any width.</summary>
        public static Sprite Pill()
        {
            if (s_Pill != null) return s_Pill;
            const int n = 64;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f)) - (n * 0.5f - 1f);
                    px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
                }
            tex.SetPixels32(px);
            tex.Apply();
            s_Pill = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(31f, 31f, 31f, 31f));
            return s_Pill;
        }

        /// <summary>Signed distance from a point to a triangle (negative inside).</summary>
        static float TriangleDistance(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d = Mathf.Min(SegmentDistance(p, a, b), Mathf.Min(SegmentDistance(p, b, c), SegmentDistance(p, c, a)));
            bool s1 = Cross(b - a, p - a) < 0f, s2 = Cross(c - b, p - b) < 0f, s3 = Cross(a - c, p - c) < 0f;
            return s1 == s2 && s2 == s3 ? -d : d;
        }

        static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static float Cross(Vector2 u, Vector2 v) { return u.x * v.y - u.y * v.x; }
    }
}
