using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// HUD pieces built at runtime, so the scene does not have to be rebuilt:
    ///  - a menu button (top left) that opens the level overview,
    ///  - the star total next to it: the player's score, the sum of the best stars of every campaign level,
    ///  - Replay / Next buttons on the win card; newly earned stars fly from the card into the total.
    /// </summary>
    public partial class GameUI
    {
        [Header("Menu, star total, win buttons")]
        [Tooltip("Icon of the menu button that opens the level overview (a 3 x 3 grid).")]
        public Sprite levelsIcon;
        public Color primaryButton = new Color(0.29f, 0.74f, 0.45f, 1f);
        public Color secondaryButton = new Color(0.93f, 0.95f, 0.93f, 1f);

        public event Action NextClicked;
        public event Action ReplayClicked;

        Button m_MenuButton;
        RectTransform m_ScorePill;
        Image m_ScoreStar;
        Text m_ScoreText;
        int m_ScoreShown;
        float m_ScorePunch;

        Button m_NextButton, m_ReplayButton;
        RectTransform m_NextRt, m_ReplayRt;
        bool m_ReplaySuggested;

        class Flyer
        {
            public RectTransform rect;
            public Vector2 from, to, control;
            public float delay, age;
            public Action landed;
        }
        readonly List<Flyer> m_Flyers = new List<Flyer>();
        RectTransform m_FlyLayer;

        Font UiFont { get { return font != null ? font : (levelLabel != null ? levelLabel.font : null); } }
        Color Ink { get { return m_Ink; } }

        void BuildExtras()
        {
            BuildMenuButton();
            BuildScorePill();
            BuildWinButtons();
            WebArrowKeys.Create(this);   // web desktop: arrow keycaps in the corner (WebArrowKeys.cs)
        }

        // ---------------------------------------------------------------- menu button

        void BuildMenuButton()
        {
            if (restartButton == null) return;
            GameObject go = Instantiate(restartButton.gameObject, restartButton.transform.parent, false);
            go.name = "Menu Button";
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            var restartRt = (RectTransform)restartButton.transform;
            rt.anchoredPosition = new Vector2(-restartRt.anchoredPosition.x, restartRt.anchoredPosition.y);

            m_MenuButton = go.GetComponent<Button>();
            m_MenuButton.onClick = new Button.ButtonClickedEvent();
            m_MenuButton.onClick.AddListener(TogglePicker);
            Transform icon = go.transform.Find("Icon");
            if (icon != null && levelsIcon != null)
            {
                var image = icon.GetComponent<Image>();
                image.sprite = levelsIcon;
                ((RectTransform)icon).sizeDelta = new Vector2(60f, 60f);
            }
            PressScale.AddTo(m_MenuButton);
            go.SetActive(debugLevelPicker && pickerRoot != null);
        }

        /// <summary>
        /// Without the booster bar the old undo button stays in the top left corner: the menu button and
        /// the star total then move down a row. The game calls this once the boosters are set up.
        /// </summary>
        public void PlaceMenu(bool belowUndo)
        {
            if (!belowUndo) return;
            Vector2 down = new Vector2(0f, -140f);
            if (m_MenuButton != null) ((RectTransform)m_MenuButton.transform).anchoredPosition += down;
            if (m_ScorePill != null) m_ScorePill.anchoredPosition += down;
        }

        /// <summary>Screen position (pixels) of the menu button, for the tutorial pointer.</summary>
        public Vector2? MenuButtonScreen
        {
            get
            {
                if (m_MenuButton == null || !m_MenuButton.gameObject.activeInHierarchy) return null;
                return RectTransformUtility.WorldToScreenPoint(null, ((RectTransform)m_MenuButton.transform).TransformPoint(((RectTransform)m_MenuButton.transform).rect.center));
            }
        }

        // ---------------------------------------------------------------- star total

        void BuildScorePill()
        {
            if (restartButton == null) return;
            Transform parent = restartButton.transform.parent;
            Image card = winBanner != null ? winBanner.GetComponent<Image>() : null;

            var pill = new GameObject("Star Total", typeof(RectTransform));
            m_ScorePill = (RectTransform)pill.transform;
            m_ScorePill.SetParent(parent, false);
            m_ScorePill.anchorMin = m_ScorePill.anchorMax = new Vector2(0f, 1f);
            m_ScorePill.pivot = new Vector2(0f, 0.5f);
            m_ScorePill.sizeDelta = new Vector2(176f, 76f);
            var restartRt = (RectTransform)restartButton.transform;
            float buttonMiddle = restartRt.anchoredPosition.y - restartRt.sizeDelta.y * 0.5f;
            m_ScorePill.anchoredPosition = new Vector2(-restartRt.anchoredPosition.x + restartRt.sizeDelta.x + 18f, buttonMiddle);
            var bg = pill.AddComponent<Image>();
            bg.sprite = card != null ? card.sprite : null;
            bg.type = bg.sprite != null && bg.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            bg.color = new Color(1f, 1f, 1f, 0.96f);
            bg.raycastTarget = true;
            var button = pill.AddComponent<Button>();   // tapping the total opens the overview too
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(TogglePicker);
            PressScale.AddTo(button);

            var star = new GameObject("Star", typeof(RectTransform));
            star.transform.SetParent(m_ScorePill, false);
            m_ScoreStar = star.AddComponent<Image>();
            m_ScoreStar.sprite = StarSprite;
            m_ScoreStar.color = starOn;
            m_ScoreStar.raycastTarget = false;
            var srt = m_ScoreStar.rectTransform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f);
            srt.sizeDelta = new Vector2(52f, 52f);
            srt.anchoredPosition = new Vector2(42f, 1f);

            var label = new GameObject("Count", typeof(RectTransform));
            label.transform.SetParent(m_ScorePill, false);
            m_ScoreText = label.AddComponent<Text>();
            m_ScoreText.font = UiFont;
            m_ScoreText.fontSize = 40;
            m_ScoreText.fontStyle = FontStyle.Bold;
            m_ScoreText.alignment = TextAnchor.MiddleLeft;
            m_ScoreText.color = Ink;
            m_ScoreText.raycastTarget = false;
            m_ScoreText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var lrt = m_ScoreText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(76f, 0f);
            lrt.offsetMax = new Vector2(-10f, 0f);
            m_ScoreText.text = "0";
        }

        Sprite StarSprite
        {
            get
            {
                if (starSprite != null) return starSprite;
                return hudStars != null && hudStars.Length > 0 && hudStars[0] != null ? hudStars[0].sprite : null;
            }
        }

        /// <summary>Shows the star total. Not instant: it counts up as flying stars land (see <see cref="FlyStars"/>).</summary>
        public void SetScore(int total)
        {
            m_ScoreShown = total;
            if (m_ScoreText != null) m_ScoreText.text = total.ToString();
        }

        /// <summary>Screen position (pixels) of the star total, for the tutorial pointer.</summary>
        public Vector2? ScoreScreen
        {
            get
            {
                if (m_ScorePill == null || !m_ScorePill.gameObject.activeInHierarchy) return null;
                return RectTransformUtility.WorldToScreenPoint(null, m_ScorePill.TransformPoint(m_ScorePill.rect.center));
            }
        }

        /// <summary>
        /// Newly earned stars fly off the win card into the star total, one after another; the total
        /// counts up as each one lands. <paramref name="first"/> is the index of the first new star on the card.
        /// </summary>
        public void FlyStars(int first, int count, int newTotal, Action<int> landed)
        {
            if (m_ScorePill == null || count <= 0) { SetScore(newTotal); return; }
            EnsureFlyLayer();
            Canvas winCanvas = winBanner != null ? winBanner.GetComponentInParent<Canvas>() : null;
            Camera winCam = winCanvas != null && winCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? winCanvas.worldCamera : null;
            Vector2 to = Local(RectTransformUtility.WorldToScreenPoint(null, m_ScoreStar.rectTransform.position));
            int start = newTotal - count;
            for (int k = 0; k < count; k++)
            {
                int i = Mathf.Clamp(first + k, 0, 2);
                Vector2 fromScreen = winStars != null && i < winStars.Length && winStars[i] != null
                    ? RectTransformUtility.WorldToScreenPoint(winCam, winStars[i].rectTransform.position)
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Vector2 from = Local(fromScreen);

                var go = new GameObject("Flying Star", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(m_FlyLayer, false);
                rt.sizeDelta = new Vector2(110f, 110f);
                var image = go.AddComponent<Image>();
                image.sprite = StarSprite;
                image.color = starOn;
                image.raycastTarget = false;
                int value = start + k + 1;
                m_Flyers.Add(new Flyer
                {
                    rect = rt, from = from, to = to,
                    control = (from + to) * 0.5f + new Vector2(-180f + 120f * k, 260f),
                    delay = k * 0.16f, age = 0f,
                    landed = () =>
                    {
                        SetScore(value);
                        m_ScorePunch = 1f;
                        if (landed != null) landed(k);
                    }
                });
                rt.anchoredPosition = from;
                rt.localScale = Vector3.zero;
            }
        }

        void EnsureFlyLayer()
        {
            if (m_FlyLayer != null) return;
            Canvas canvas = m_ScorePill.GetComponentInParent<Canvas>().rootCanvas;
            var go = new GameObject("Flying Stars", typeof(RectTransform));
            m_FlyLayer = (RectTransform)go.transform;
            m_FlyLayer.SetParent(canvas.transform, false);
            m_FlyLayer.anchorMin = Vector2.zero;
            m_FlyLayer.anchorMax = Vector2.one;
            m_FlyLayer.offsetMin = m_FlyLayer.offsetMax = Vector2.zero;
            m_FlyLayer.SetAsLastSibling();
        }

        Vector2 Local(Vector2 screen)
        {
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_FlyLayer, screen, null, out local);
            return local;
        }

        /// <summary>Lands every star still in the air at once (the player moved on).</summary>
        public void FinishFlyingStars()
        {
            for (int i = 0; i < m_Flyers.Count; i++)
            {
                if (m_Flyers[i].landed != null) m_Flyers[i].landed();
                if (m_Flyers[i].rect != null) Destroy(m_Flyers[i].rect.gameObject);
            }
            m_Flyers.Clear();
        }

        // ---------------------------------------------------------------- win card buttons

        void BuildWinButtons()
        {
            if (winBanner == null) return;
            Image card = winBanner.GetComponent<Image>();

            // Taller card: title, stars, moves, then the two buttons.
            const float extra = 170f;
            winBanner.sizeDelta += new Vector2(0f, extra);
            foreach (RectTransform child in winBanner)
            {
                if (child.anchorMin.y == 0.5f && child.anchorMax.y == 0.5f) child.anchoredPosition += new Vector2(0f, extra * 0.5f - 6f);
                else if (child.anchorMin.y == 0f && child.anchorMax.y == 0f) child.anchoredPosition = new Vector2(child.anchoredPosition.x, 150f);   // moves: just above the buttons
            }
            if (starEffectAnchor != null && starEffectAnchor.parent != winBanner) starEffectAnchor.anchoredPosition += new Vector2(0f, extra * 0.5f - 6f);

            // Plain words: the arrow glyphs are not in the game's fonts.
            m_ReplayButton = WinButton("Replay", "Replay", secondaryButton, Ink, new Vector2(-148f, 34f), 244f, card);
            m_NextButton = WinButton("Next", "Next", primaryButton, Color.white, new Vector2(132f, 34f), 284f, card);
            m_ReplayRt = (RectTransform)m_ReplayButton.transform;
            m_NextRt = (RectTransform)m_NextButton.transform;
            m_ReplayButton.onClick.AddListener(() => { if (ReplayClicked != null) ReplayClicked(); });
            m_NextButton.onClick.AddListener(() => { if (NextClicked != null) NextClicked(); });

            // The card sits on its own camera canvas. A plain GraphicRaycaster there always loses to the HUD's
            // overlay canvas, whose full-screen swipe pad / joystick then swallowed every tap on the buttons
            // (mouse and touch alike). WinCardRaycaster ranks the card above the HUD.
            Canvas canvas = winBanner.GetComponentInParent<Canvas>(true);
            if (canvas != null)
            {
                canvas = canvas.rootCanvas;
                GraphicRaycaster old = canvas.GetComponent<GraphicRaycaster>();
                if (old != null && !(old is WinCardRaycaster)) DestroyImmediate(old);
                if (canvas.GetComponent<WinCardRaycaster>() == null) canvas.gameObject.AddComponent<WinCardRaycaster>();
            }
            // Taps on the card itself (between the buttons) stay on the card instead of reaching the swipe pad.
            if (card != null) card.raycastTarget = true;
        }

        Button WinButton(string name, string text, Color color, Color textColor, Vector2 position, float width, Image card)
        {
            var go = new GameObject(name + " Button", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(winBanner, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(width, 100f);
            rt.anchoredPosition = position;
            var image = go.AddComponent<Image>();
            image.sprite = card != null ? card.sprite : null;
            image.type = image.sprite != null && image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.12f);
            shadow.effectDistance = new Vector2(0f, -5f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            PressScale.AddTo(button);

            var label = new GameObject("Label", typeof(RectTransform));
            label.transform.SetParent(rt, false);
            var t = label.AddComponent<Text>();
            t.font = TitleFont;
            t.fontSize = 46;
            t.fontStyle = titleFont != null ? FontStyle.Normal : FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = textColor;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var lrt = t.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            return button;
        }

        /// <summary>Fewer than three stars: the Replay button gets the attention instead of Next.</summary>
        public void SuggestReplay(bool replay)
        {
            m_ReplaySuggested = replay;
        }

        // ---------------------------------------------------------------- animation

        void UpdateExtras(float dt)
        {
            float t = Time.unscaledTime;

            // Flying stars: a curved path, a spin, shrinking into the counter.
            for (int i = m_Flyers.Count - 1; i >= 0; i--)
            {
                Flyer f = m_Flyers[i];
                if (f.rect == null) { m_Flyers.RemoveAt(i); continue; }
                f.age += dt;
                float k = (f.age - f.delay) / 0.62f;
                if (k < 0f) continue;
                if (k >= 1f)
                {
                    if (f.landed != null) f.landed();
                    Destroy(f.rect.gameObject);
                    m_Flyers.RemoveAt(i);
                    continue;
                }
                float e = k * k * (3f - 2f * k);
                Vector2 p = (1 - e) * (1 - e) * f.from + 2 * (1 - e) * e * f.control + e * e * f.to;
                f.rect.anchoredPosition = p;
                float grow = Mathf.Min(1f, k * 6f);
                float s = Mathf.Lerp(1.25f, 0.5f, e) * grow;
                f.rect.localScale = new Vector3(s, s, 1f);
                f.rect.localRotation = Quaternion.Euler(0f, 0f, -360f * e);
            }

            if (m_ScorePill != null)
            {
                m_ScorePunch = Mathf.MoveTowards(m_ScorePunch, 0f, dt * 3f);
                float p = Mathf.Sin(m_ScorePunch * Mathf.PI) * 0.22f;
                m_ScorePill.localScale = new Vector3(1f + p, 1f + p, 1f);
                if (m_ScoreStar != null) m_ScoreStar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(m_ScorePunch * 20f) * 25f * m_ScorePunch);
            }

            // The suggested button on the win card breathes.
            if (m_NextRt != null && m_ReplayRt != null)
            {
                float breathe = 1f + 0.05f * Mathf.Sin(t * 5f);
                m_NextRt.localScale = Vector3.one * (m_ReplaySuggested ? 1f : breathe);
                m_ReplayRt.localScale = Vector3.one * (m_ReplaySuggested ? breathe : 1f);
            }
        }
    }
}
