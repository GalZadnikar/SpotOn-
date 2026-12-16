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
    /// at once, the next tap goes on. A ring and the tutorial hand point at whatever the line is about.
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
        Text m_Continue;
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

        /// <summary>True from the first line until the king has left: the game ignores swipes meanwhile.</summary>
        public bool IsOpen { get { return m_Line >= 0; } }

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

            // Pointer: a pulsing ring with the tutorial hand tapping on it.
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

            m_Continue = NewText("Tap to continue", m_Panel, look.font, 30, TextAnchor.MiddleLeft);
            m_Continue.text = "tap to continue  ▸";
            m_Continue.color = new Color(0.2f, 0.27f, 0.24f, 0f);
            var crt = m_Continue.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 0f);
            crt.pivot = new Vector2(0f, 1f);
            crt.sizeDelta = new Vector2(420f, 50f);

            // Skip: ends the whole tutorial (it still counts as seen).
            // Sits just above the bubble's top right corner, so it never covers the HUD or the board's pumps.
            Text skip = NewText("Skip", m_Panel, look.font, 34, TextAnchor.MiddleRight);
            skip.text = "Skip »";
            skip.color = new Color(0.2f, 0.27f, 0.24f, 0.8f);
            skip.raycastTarget = true;
            m_Skip = skip.rectTransform;
            m_Skip.anchorMin = m_Skip.anchorMax = new Vector2(0f, 0f);
            m_Skip.pivot = new Vector2(1f, 0f);
            m_Skip.sizeDelta = new Vector2(180f, 64f);
            skip.gameObject.AddComponent<TapCatcher>().clicked = () => { m_Skipped = true; Close(); };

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
            if (lines == null || lines.Length == 0) { if (done != null) done(); return; }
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
            if (m_Line < 0 || m_Closing) return;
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
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();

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
            m_Dim.color = new Color(0.05f, 0.06f, 0.1f, 0.3f * Mathf.Clamp01(m_Open));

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
                m_Continue.rectTransform.anchoredPosition = m_BubbleRt.anchoredPosition + new Vector2(24f, -8f);
                float a = !talking && !m_Closing ? 0.55f + 0.45f * Mathf.Sin(t * 5f) : 0f;
                m_Continue.color = new Color(0.2f, 0.27f, 0.24f, a * 0.85f * Mathf.Clamp01(m_Open));
            }
            if (m_Skip != null)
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
                float tap = Mathf.Repeat(t * 0.9f, 1f);
                float press = tap < 0.25f ? Mathf.Sin(tap / 0.25f * Mathf.PI) : 0f;
                m_Hand.anchoredPosition = local + new Vector2(18f, -18f) * (1f - press) + new Vector2(10f, -10f);
                m_Hand.localScale = Vector3.one * (1f - 0.1f * press);
                float pulse = 1f + 0.12f * Mathf.Sin(t * 5f);
                m_Ring.localScale = new Vector3(pulse, pulse, 1f);
            }
            m_RingImage.color = new Color(1f, 0.86f, 0.3f, a * 0.95f);
            m_HandImage.color = new Color(1f, 1f, 1f, a);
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
}
