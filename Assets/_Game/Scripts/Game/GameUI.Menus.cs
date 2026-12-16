using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Two screens built at runtime, each behind its own button:
    ///  - Shop (bag button, top right next to restart): pick a skin, get boosters (free for now).
    ///  - Debug (small DEBUG button, bottom left): the testing options that used to sit under the level overview.
    ///    Add rows with <see cref="AddDebugToggle"/> / <see cref="AddDebugChoice"/>. Switch <see cref="debugButton"/> off for a release.
    /// </summary>
    public partial class GameUI
    {
        [Header("Shop and debug")]
        [Tooltip("Show the shop button in the top bar.")]
        public bool shopButton = true;
        [Tooltip("Show the small DEBUG button (bottom left) that opens the testing options. Switch off for a release build.")]
        public bool debugButton = true;
        [Tooltip("How many boosters one purchase in the shop gives.")]
        [Range(1, 10)] public int shopBoosterPack = 3;

        /// <summary>The player chose another skin in the shop (already saved in <see cref="Skins.Skin"/>).</summary>
        public event Action SkinPicked;
        /// <summary>The player got a pack of this booster in the shop (already added to <see cref="Boosters"/>).</summary>
        public event Action<BoosterType> BoosterBought;

        Button m_ShopButton, m_DebugButton;
        GameObject m_ShopRoot, m_DebugRoot;
        RectTransform m_ShopPanel, m_DebugPanel;
        Transform m_RowParent;
        Action m_ShopRefresh;
        Vector2Int m_MenuFitScreen;

        class Punch { public RectTransform rect; public float t; }
        readonly List<Punch> m_Punches = new List<Punch>();

        static readonly SkinKind[] ShopSkins = { SkinKind.Classic, SkinKind.Fruit, SkinKind.Watercolor, SkinKind.Symbols, SkinKind.Mono };
        const int ShopSkinsPerRow = 3;

        /// <summary>Where <see cref="AddPickerToggle"/> / <see cref="AddPickerChoice"/> put their row: the overview, or the debug panel.</summary>
        Transform RowParent { get { return m_RowParent != null ? m_RowParent : (pickerGrid != null ? pickerGrid.parent : null); } }

        public bool ShopOpen { get { return m_ShopRoot != null && m_ShopRoot.activeSelf; } }
        public bool DebugOpen { get { return m_DebugRoot != null && m_DebugRoot.activeSelf; } }
        /// <summary>The level overview, the shop or the debug panel covers the board: the game ignores moves.</summary>
        public bool MenuOpen { get { return PickerOpen || ShopOpen || DebugOpen || SettingsOpen; } }

        void BuildMenus()
        {
            BuildShopButton();
            BuildSettingsButton();   // gear, top right (GameUI.Settings.cs)
            BuildDebugButton();
            BuildShop();
            Boosters.Changed += RefreshShop;
        }

        void OnDestroy()
        {
            Boosters.Changed -= RefreshShop;
        }

        // ---------------------------------------------------------------- buttons

        void BuildShopButton()
        {
            if (restartButton == null) return;
            GameObject go = Instantiate(restartButton.gameObject, restartButton.transform.parent, false);
            go.name = "Shop Button";
            var rt = (RectTransform)go.transform;
            var restartRt = (RectTransform)restartButton.transform;
            rt.anchoredPosition = restartRt.anchoredPosition - new Vector2(restartRt.sizeDelta.x + 18f, 0f);

            m_ShopButton = go.GetComponent<Button>();
            m_ShopButton.onClick = new Button.ButtonClickedEvent();
            m_ShopButton.onClick.AddListener(ToggleShop);
            Transform icon = go.transform.Find("Icon");
            if (icon != null)
            {
                icon.GetComponent<Image>().sprite = MenuArt.BagIcon();
                ((RectTransform)icon).sizeDelta = new Vector2(68f, 68f);
            }
            PressScale.AddTo(m_ShopButton);
            go.SetActive(shopButton);
        }

        void BuildDebugButton()
        {
            if (restartButton == null) return;
            var go = new GameObject("Debug Button", typeof(RectTransform));
            go.layer = restartButton.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(restartButton.transform.parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(30f, 74f);
            rt.sizeDelta = new Vector2(150f, 64f);
            var img = go.AddComponent<Image>();
            img.sprite = PanelSprite;
            img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 2f;
            img.color = new Color(1f, 1f, 1f, 0.8f);
            m_DebugButton = go.AddComponent<Button>();
            m_DebugButton.targetGraphic = img;
            m_DebugButton.onClick.AddListener(ToggleDebug);
            PressScale.AddTo(m_DebugButton);
            Text label = MenuText(rt, "DEBUG", 26, TextAnchor.MiddleCenter);
            label.color = new Color(PickerInk.r, PickerInk.g, PickerInk.b, 0.75f);
            go.SetActive(debugButton);
        }

        Sprite PanelSprite
        {
            get
            {
                Image panel = pickerGrid != null && pickerGrid.parent != null ? pickerGrid.parent.GetComponent<Image>() : null;
                if (panel != null && panel.sprite != null) return panel.sprite;
                Image card = winBanner != null ? winBanner.GetComponent<Image>() : null;
                return card != null ? card.sprite : null;
            }
        }

        // ---------------------------------------------------------------- overlays

        /// <summary>A dimmed full-screen layer with a white panel in the middle, like the level overview. A tap beside the panel closes it.</summary>
        GameObject NewOverlay(string name, string title, out RectTransform panel)
        {
            Transform root = pickerRoot != null ? pickerRoot.transform.parent : transform;
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = root.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            if (pickerRoot != null) rt.SetSiblingIndex(pickerRoot.transform.GetSiblingIndex() + 1);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var dim = go.AddComponent<Image>();
            dim.color = new Color(0.08f, 0.12f, 0.1f, 0.5f);
            var close = go.AddComponent<Button>();
            close.targetGraphic = dim;
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() => go.SetActive(false));

            var panelGo = new GameObject("Panel", typeof(RectTransform));
            panelGo.layer = go.layer;
            panel = (RectTransform)panelGo.transform;
            panel.SetParent(rt, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(900f, 400f);
            var img = panelGo.AddComponent<Image>();
            img.sprite = PanelSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var shadow = panelGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.16f);
            shadow.effectDistance = new Vector2(0f, -8f);
            // Taps on the panel itself stay on the panel (without this they would reach the close layer behind it).
            var swallow = panelGo.AddComponent<Button>();
            swallow.transition = Selectable.Transition.None;
            swallow.targetGraphic = img;

            var vlg = panelGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(50, 50, 40, 50);
            vlg.spacing = 26f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = panelGo.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Text titleText = MenuText(panel, title, 44, TextAnchor.MiddleCenter);
            titleText.name = "Title";
            titleText.font = TitleFont;
            if (titleFont != null) titleText.fontStyle = FontStyle.Normal;
            titleText.color = new Color(0.3f, 0.36f, 0.4f, 1f);
            titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            // Round close button in the panel's corner.
            var x = new GameObject("Close", typeof(RectTransform));
            x.layer = go.layer;
            var xrt = (RectTransform)x.transform;
            xrt.SetParent(panel, false);
            x.AddComponent<LayoutElement>().ignoreLayout = true;
            xrt.anchorMin = xrt.anchorMax = new Vector2(1f, 1f);
            xrt.pivot = new Vector2(1f, 1f);
            xrt.anchoredPosition = new Vector2(-22f, -22f);
            xrt.sizeDelta = new Vector2(84f, 84f);
            var ximg = x.AddComponent<Image>();
            ximg.sprite = pickerButtonSprite;
            ximg.color = BasicTile;
            var xbutton = x.AddComponent<Button>();
            xbutton.targetGraphic = ximg;
            xbutton.onClick.AddListener(() => go.SetActive(false));
            PressScale.AddTo(xbutton);
            Text cross = MenuText(xrt, "×", 60, TextAnchor.MiddleCenter);
            cross.rectTransform.offsetMin = new Vector2(0f, 6f);

            go.SetActive(false);
            return go;
        }

        Text MenuText(Transform parent, string value, int size, TextAnchor anchor)
        {
            Text text = PickerText(parent, UiFont, value, size);
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Scales a panel down when the screen is too short or too narrow for it (landscape, browser window).</summary>
        void FitOverlay(GameObject root, RectTransform panel)
        {
            if (root == null || panel == null || !root.activeSelf) return;
            m_MenuFitScreen = new Vector2Int(Screen.width, Screen.height);
            panel.localScale = Vector3.one;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            Rect area = ((RectTransform)root.transform).rect;
            float s = 1f;
            if (panel.rect.height > 0f) s = Mathf.Min(s, (area.height - 72f) / panel.rect.height);
            if (panel.rect.width > 0f) s = Mathf.Min(s, (area.width - 40f) / panel.rect.width);
            s = Mathf.Clamp(s, 0.4f, 1f);
            panel.localScale = new Vector3(s, s, 1f);
        }

        void UpdateMenus(float dt)
        {
            for (int i = m_Punches.Count - 1; i >= 0; i--)
            {
                Punch p = m_Punches[i];
                p.t = Mathf.MoveTowards(p.t, 0f, dt * 3.5f);
                if (p.rect != null) p.rect.localScale = Vector3.one * (1f + Mathf.Sin(p.t * Mathf.PI) * 0.3f);
                if (p.t <= 0f) m_Punches.RemoveAt(i);
            }
            if ((ShopOpen || DebugOpen || SettingsOpen) && (Screen.width != m_MenuFitScreen.x || Screen.height != m_MenuFitScreen.y))
            {
                FitOverlay(m_ShopRoot, m_ShopPanel);
                FitOverlay(m_DebugRoot, m_DebugPanel);
                FitOverlay(m_SettingsRoot, m_SettingsPanel);
            }
        }

        /// <summary>The restart button's icon hops: "this is the way out" (dead end).</summary>
        public void NudgeRestart()
        {
            if (restartButton == null || !restartButton.gameObject.activeInHierarchy) return;
            // The icon, not the button: PressScale owns the button's own scale.
            RectTransform icon = restartButton.transform.childCount > 0 ? restartButton.transform.GetChild(0) as RectTransform : null;
            if (icon != null) PunchRect(icon);
        }

        void PunchRect(RectTransform rect)
        {
            for (int i = 0; i < m_Punches.Count; i++)
                if (m_Punches[i].rect == rect) { m_Punches[i].t = 1f; return; }
            m_Punches.Add(new Punch { rect = rect, t = 1f });
        }

        // ---------------------------------------------------------------- debug panel

        void EnsureDebug()
        {
            if (m_DebugRoot != null) return;
            m_DebugRoot = NewOverlay("Debug", "DEBUG", out m_DebugPanel);
            m_DebugPanel.GetComponent<VerticalLayoutGroup>().spacing = 22f;
        }

        /// <summary>Adds an on/off row to the debug panel (testing options).</summary>
        public void AddDebugToggle(string label, Func<bool> isOn, Action toggle)
        {
            EnsureDebug();
            m_RowParent = m_DebugPanel;
            AddPickerToggle(label, isOn, toggle);
            m_RowParent = null;
        }

        /// <summary>Adds a row to the debug panel that steps through values on every tap.</summary>
        public void AddDebugChoice(string label, Func<string> value, Action next)
        {
            EnsureDebug();
            m_RowParent = m_DebugPanel;
            AddPickerChoice(label, value, next);
            m_RowParent = null;
        }

        public void ToggleDebug()
        {
            EnsureDebug();
            bool open = !m_DebugRoot.activeSelf;
            CloseMenus();
            if (!open) return;
            m_DebugRoot.SetActive(true);
            if (m_ToggleRefresh != null) m_ToggleRefresh();
            FitOverlay(m_DebugRoot, m_DebugPanel);
        }

        /// <summary>Closes the level overview, the shop, the settings and the debug panel.</summary>
        public void CloseMenus()
        {
            ClosePicker();
            if (m_ShopRoot != null) m_ShopRoot.SetActive(false);
            if (m_SettingsRoot != null) m_SettingsRoot.SetActive(false);
            if (m_DebugRoot != null) m_DebugRoot.SetActive(false);
        }

        // ---------------------------------------------------------------- shop

        public void ToggleShop()
        {
            if (m_ShopRoot == null) return;
            bool open = !m_ShopRoot.activeSelf;
            CloseMenus();
            if (!open) return;
            m_ShopRoot.SetActive(true);
            RefreshShop();
            FitOverlay(m_ShopRoot, m_ShopPanel);
        }

        void RefreshShop()
        {
            if (m_ShopRefresh != null && ShopOpen) m_ShopRefresh();
        }

        void BuildShop()
        {
            m_ShopRoot = NewOverlay("Shop", "SHOP", out m_ShopPanel);

            ShopHeading("SKINS");
            // Three cards to a row; a last row that is not full gets empty places, so every card keeps the same width.
            int rows = (ShopSkins.Length + ShopSkinsPerRow - 1) / ShopSkinsPerRow;
            for (int r = 0; r < rows; r++)
            {
                var row = new GameObject("Skins " + (r + 1), typeof(RectTransform));
                row.transform.SetParent(m_ShopPanel, false);
                var hlg = row.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 20f;
                hlg.childControlWidth = hlg.childControlHeight = true;
                hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;
                row.AddComponent<LayoutElement>().preferredHeight = 330f;
                for (int k = 0; k < ShopSkinsPerRow; k++)
                {
                    int i = r * ShopSkinsPerRow + k;
                    if (i < ShopSkins.Length) SkinCard(row.transform, ShopSkins[i]);
                    else
                    {
                        var empty = new GameObject("Empty place", typeof(RectTransform));
                        empty.transform.SetParent(row.transform, false);
                        empty.AddComponent<LayoutElement>().preferredWidth = 0f;
                    }
                }
            }

            ShopHeading("BOOSTERS");
            var list = new GameObject("Boosters", typeof(RectTransform));
            list.transform.SetParent(m_ShopPanel, false);
            var vlg = list.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            for (int i = 0; i < Boosters.All.Length; i++) BoosterRow(list.transform, Boosters.All[i]);
        }

        void ShopHeading(string value)
        {
            Text heading = MenuText(m_ShopPanel, value, 28, TextAnchor.MiddleLeft);
            heading.name = "Heading - " + value;
            Color c = PickerInk;
            c.a = 0.6f;
            heading.color = c;
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
        }

        Image RoundedImage(GameObject go, Color color, float cornerScale)
        {
            var img = go.AddComponent<Image>();
            img.sprite = PanelSprite;
            img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = cornerScale;
            img.color = color;
            return img;
        }

        void SkinCard(Transform row, SkinKind kind)
        {
            var go = new GameObject("Skin - " + kind, typeof(RectTransform));
            go.transform.SetParent(row, false);
            Image back = RoundedImage(go, BasicTile, 1f);
            go.AddComponent<LayoutElement>().preferredWidth = 0f;   // every place in a row gets the same share, empty ones too
            var button = go.AddComponent<Button>();
            button.targetGraphic = back;
            PressScale.AddTo(button);

            var art = new GameObject("Preview", typeof(RectTransform));
            art.transform.SetParent(go.transform, false);
            var art_rt = (RectTransform)art.transform;
            art_rt.anchorMin = art_rt.anchorMax = new Vector2(0.5f, 1f);
            art_rt.pivot = new Vector2(0.5f, 1f);
            art_rt.anchoredPosition = new Vector2(0f, -22f);
            art_rt.sizeDelta = new Vector2(176f, 176f);
            var raw = art.AddComponent<RawImage>();
            raw.texture = MenuArt.SkinPreview(kind);
            raw.raycastTarget = false;

            Text name = MenuText(go.transform, Skins.SkinLabel(kind), 30, TextAnchor.MiddleCenter);
            name.rectTransform.anchorMin = new Vector2(0f, 0f);
            name.rectTransform.anchorMax = new Vector2(1f, 0f);
            name.rectTransform.pivot = new Vector2(0.5f, 0f);
            name.rectTransform.offsetMin = new Vector2(0f, 84f);
            name.rectTransform.offsetMax = new Vector2(0f, 124f);

            var pill = new GameObject("State", typeof(RectTransform));
            pill.transform.SetParent(go.transform, false);
            var prt = (RectTransform)pill.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 20f);
            prt.sizeDelta = new Vector2(200f, 56f);
            Image pillImage = RoundedImage(pill, primaryButton, 2f);
            pillImage.raycastTarget = false;
            Text state = MenuText(prt, "SELECT", 24, TextAnchor.MiddleCenter);

            Action refresh = () =>
            {
                bool on = Skins.Skin == kind;
                back.color = on ? new Color(0.86f, 0.95f, 0.88f, 1f) : BasicTile;
                pillImage.color = on ? PickerInk : primaryButton;
                state.text = on ? "SELECTED" : "SELECT";
                state.color = Color.white;
            };
            button.onClick.AddListener(() =>
            {
                if (Skins.Skin == kind) return;
                Skins.Skin = kind;
                if (m_ShopRefresh != null) m_ShopRefresh();
                m_ShopRoot.SetActive(false);   // straight back to the board, in its new look
                if (SkinPicked != null) SkinPicked();
            });
            m_ShopRefresh += refresh;
            refresh();
        }

        void BoosterRow(Transform list, BoosterType type)
        {
            var go = new GameObject("Booster - " + type, typeof(RectTransform));
            go.transform.SetParent(list, false);
            Image back = RoundedImage(go, BasicTile, 1.4f);
            back.raycastTarget = false;
            go.AddComponent<LayoutElement>().preferredHeight = 116f;

            var disc = new GameObject("Icon Back", typeof(RectTransform));
            disc.transform.SetParent(go.transform, false);
            var drt = (RectTransform)disc.transform;
            drt.anchorMin = drt.anchorMax = new Vector2(0f, 0.5f);
            drt.pivot = new Vector2(0f, 0.5f);
            drt.anchoredPosition = new Vector2(18f, 0f);
            drt.sizeDelta = new Vector2(88f, 88f);
            var discImage = disc.AddComponent<Image>();
            discImage.sprite = pickerButtonSprite;
            discImage.color = Color.white;
            discImage.raycastTarget = false;

            var icon = new GameObject("Icon", typeof(RectTransform));
            icon.transform.SetParent(drt, false);
            var irt = (RectTransform)icon.transform;
            irt.sizeDelta = new Vector2(54f, 54f);
            var iconImage = icon.AddComponent<Image>();
            iconImage.sprite = BoosterIcons.Make(type);
            if (type == BoosterType.StepBack && undoButton != null)
            {
                // Same arrow as the booster bar: the old undo button's icon.
                foreach (var img in undoButton.GetComponentsInChildren<Image>(true))
                    if (img.gameObject != undoButton.gameObject && img.sprite != null) { iconImage.sprite = img.sprite; break; }
            }
            iconImage.color = PickerInk;
            iconImage.raycastTarget = false;

            Text title = MenuText(go.transform, Boosters.Title(type), 32, TextAnchor.LowerLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(126f, -2f);
            title.rectTransform.offsetMax = new Vector2(-260f, 0f);

            Text have = MenuText(go.transform, "", 24, TextAnchor.UpperLeft);
            have.rectTransform.anchorMin = new Vector2(0f, 0f);
            have.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            have.rectTransform.offsetMin = new Vector2(126f, 0f);
            have.rectTransform.offsetMax = new Vector2(-260f, -4f);
            Color soft = PickerInk;
            soft.a = 0.6f;
            have.color = soft;

            var buy = new GameObject("Buy", typeof(RectTransform));
            buy.transform.SetParent(go.transform, false);
            var brt = (RectTransform)buy.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(1f, 0.5f);
            brt.pivot = new Vector2(1f, 0.5f);
            brt.anchoredPosition = new Vector2(-18f, 0f);
            brt.sizeDelta = new Vector2(226f, 80f);
            Image buyImage = RoundedImage(buy, primaryButton, 1.6f);
            var button = buy.AddComponent<Button>();
            button.targetGraphic = buyImage;
            PressScale.AddTo(button);
            Text price = MenuText(brt, "+" + shopBoosterPack + "   FREE", 30, TextAnchor.MiddleCenter);
            price.color = Color.white;

            Action refresh = () =>
            {
                int n = Boosters.Count(type);
                have.text = "You have " + n;
            };
            button.onClick.AddListener(() =>
            {
                Boosters.Add(type, shopBoosterPack);   // raises Boosters.Changed: this row and the booster bar update
                PunchRect(drt);
                if (BoosterBought != null) BoosterBought(type);
            });
            m_ShopRefresh += refresh;
            refresh();
        }
    }

    /// <summary>Small pictures drawn in code for the shop: the bag icon and one preview blob per skin. Swap them for real art any time.</summary>
    public static class MenuArt
    {
        static Sprite s_Bag;
        static readonly Texture2D[] s_Skins = new Texture2D[Skins.SkinCount];

        static float Box(float x, float y, float halfX, float halfY, float r)
        {
            float qx = Mathf.Abs(x) - halfX + r, qy = Mathf.Abs(y) - halfY + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static float Cover(float d, float soft) { return Mathf.Clamp01(0.5f - d / soft); }

        /// <summary>0 below <paramref name="a"/>, 1 above <paramref name="b"/>, smooth in between.</summary>
        static float Ramp(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>A white shopping bag (the button tints it).</summary>
        public static Sprite BagIcon()
        {
            if (s_Bag != null) return s_Bag;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.name = "Shop icon";
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float body = Box(u, v + 0.2f, 0.62f, 0.52f, 0.16f);
                    // Handle: the top half of a ring standing on the bag.
                    float ring = Mathf.Abs(Mathf.Sqrt(u * u + (v - 0.3f) * (v - 0.3f)) - 0.3f) - 0.065f;
                    // Two dots where the handle meets the bag.
                    float holes = Mathf.Sqrt((Mathf.Abs(u) - 0.3f) * (Mathf.Abs(u) - 0.3f) + (v - 0.06f) * (v - 0.06f)) - 0.075f;
                    float a = Mathf.Max(Cover(body, 0.04f) * (1f - Cover(holes, 0.04f)), Cover(ring, 0.04f) * (v > 0.3f ? 1f : 0f));
                    px[y * S + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            s_Bag = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            s_Bag.name = "Shop icon";
            return s_Bag;
        }

        /// <summary>A one-cell blob in the look of the skin.</summary>
        public static Texture2D SkinPreview(SkinKind kind)
        {
            int slot = Mathf.Clamp((int)kind, 0, s_Skins.Length - 1);
            if (s_Skins[slot] != null) return s_Skins[slot];
            const int S = 176;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.name = "Skin preview " + kind;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    Color c = kind == SkinKind.Fruit ? FruitPixel(u, v) : kind == SkinKind.Watercolor ? DreamyPixel(u, v)
                        : kind == SkinKind.Symbols ? SymbolsPixel(u, v) : kind == SkinKind.Mono ? MonoPixel(u, v) : ClassicPixel(u, v);
                    px[y * S + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            s_Skins[slot] = tex;
            return tex;
        }

        static Color Over(Color under, Color top, float a)
        {
            float outA = a + under.a * (1f - a);
            if (outA <= 0f) return new Color(top.r, top.g, top.b, 0f);
            Color c = (top * a + under * under.a * (1f - a)) / outA;
            c.a = outA;
            return c;
        }

        /// <summary>The face every blob has: two dark eyes with a shine.</summary>
        static Color Eyes(Color c, float u, float v, float y)
        {
            float ex = Mathf.Abs(u) - 0.21f, ey = v - y;
            float d = Mathf.Sqrt(ex * ex / (0.085f * 0.085f) + ey * ey / (0.115f * 0.115f)) - 1f;
            c = Over(c, new Color(0.1f, 0.1f, 0.14f, 1f), Cover(d * 0.09f, 0.03f));
            float sx = Mathf.Abs(u) - 0.21f + (u > 0f ? 0.03f : -0.03f), sy = v - y - 0.045f;
            float sd = Mathf.Sqrt(sx * sx + sy * sy) - 0.028f;
            return Over(c, Color.white, Cover(sd, 0.02f));
        }

        static Color ClassicPixel(float u, float v)
        {
            Color c = new Color(1f, 1f, 1f, 0f);
            c = Over(c, MaterialFactory.Hex(0xC9403A), Cover(Box(u, v + 0.12f, 0.76f, 0.72f, 0.3f), 0.03f));   // side
            c = Over(c, MaterialFactory.Hex(0xFF5A4F), Cover(Box(u, v - 0.08f, 0.76f, 0.68f, 0.3f), 0.03f));   // top
            c = Over(c, new Color(1f, 1f, 1f, 1f), 0.22f * Cover(Box(u + 0.3f, v - 0.5f, 0.2f, 0.07f, 0.07f), 0.05f));   // shine
            return Eyes(c, u, v, -0.02f);
        }

        static Color FruitPixel(float u, float v)
        {
            Color c = new Color(1f, 1f, 1f, 0f);
            c = Over(c, MaterialFactory.Hex(0x3C8A2C), Cover(Box(u, v + 0.1f, 0.78f, 0.74f, 0.3f), 0.03f));   // rind, side
            c = Over(c, MaterialFactory.Hex(0x4FA53A), Cover(Box(u, v - 0.06f, 0.78f, 0.7f, 0.3f), 0.03f));   // rind
            c = Over(c, MaterialFactory.Hex(0xE9F5CF), Cover(Box(u, v - 0.06f, 0.68f, 0.6f, 0.24f), 0.03f));  // white band
            c = Over(c, MaterialFactory.Hex(0xFF6B6B), Cover(Box(u, v - 0.06f, 0.61f, 0.53f, 0.2f), 0.03f));  // flesh
            float[] seeds = { -0.4f, -0.36f, 0.42f, -0.3f, 0.02f, -0.44f, -0.42f, 0.3f, 0.4f, 0.26f };
            for (int i = 0; i < seeds.Length; i += 2)
            {
                float sx = u - seeds[i], sy = v - seeds[i + 1];
                float d = Mathf.Sqrt(sx * sx / (0.04f * 0.04f) + sy * sy / (0.065f * 0.065f)) - 1f;
                c = Over(c, MaterialFactory.Hex(0x3A1A1A), Cover(d * 0.04f, 0.025f));
            }
            return Eyes(c, u, v, 0f);
        }

        /// <summary>Symbols: a vermilion blob with its heart above the eyes.</summary>
        static Color SymbolsPixel(float u, float v)
        {
            Color c = new Color(1f, 1f, 1f, 0f);
            c = Over(c, MaterialFactory.Hex(0xA93A17), Cover(Box(u, v + 0.12f, 0.76f, 0.72f, 0.3f), 0.03f));   // side
            c = Over(c, MaterialFactory.Hex(0xE2572B), Cover(Box(u, v - 0.08f, 0.76f, 0.68f, 0.3f), 0.03f));               // top
            // Heart: the classic curve (x2 + y2 - 1)3 = x2 y3, drawn small above the eyes.
            float hx = u / 0.19f, hy = (v - 0.36f) / 0.19f;
            float k = hx * hx + hy * hy - 1f;
            float heart = k * k * k - hx * hx * hy * hy * hy;
            c = Over(c, Symbols.Marks[0], Mathf.Clamp01(0.5f - heart * 14f));
            for (int side = -1; side <= 1; side += 2)   // blush
            {
                float bx = u - side * 0.44f, by = v + 0.26f;
                c = Over(c, MaterialFactory.Hex(0xFF8FA3), 0.8f * Cover(Mathf.Sqrt(bx * bx / (0.11f * 0.11f) + by * by / (0.07f * 0.07f)) * 0.08f - 0.08f, 0.03f));
            }
            return Eyes(c, u, v, -0.16f);
        }

        /// <summary>Mono: a checker blob in ink, its face on a white patch.</summary>
        static Color MonoPixel(float u, float v)
        {
            Color c = new Color(1f, 1f, 1f, 0f);
            c = Over(c, MaterialFactory.Hex(0x0F0F11), Cover(Box(u, v + 0.12f, 0.76f, 0.72f, 0.3f), 0.03f));   // side
            c = Over(c, Monochrome.Ink, Cover(Box(u, v - 0.08f, 0.76f, 0.68f, 0.3f), 0.03f));                        // rim of the top
            bool dark = (Mathf.FloorToInt((u + 2f) * 2.6f) + Mathf.FloorToInt((v + 2f - 0.08f) * 2.6f)) % 2 == 0;
            c = Over(c, dark ? Monochrome.Ink : Monochrome.Paper, Cover(Box(u, v - 0.08f, 0.68f, 0.6f, 0.24f), 0.03f));
            float px = u / 0.5f, py = (v + 0.1f) / 0.3f;
            float patch = Mathf.Sqrt(px * px + py * py) - 1f;
            c = Over(c, Monochrome.Ink, Cover(patch * 0.3f - 0.045f, 0.03f));
            c = Over(c, Monochrome.Paper, Cover(patch * 0.3f, 0.03f));
            return Eyes(c, u, v, -0.08f);
        }

        static Color DreamyPixel(float u, float v)
        {
            float fray = (Mathf.PerlinNoise(u * 5f + 3.1f, v * 5f + 7.7f) - 0.5f) * 0.2f + (Mathf.PerlinNoise(u * 13f + 1.3f, v * 13f + 4.2f) - 0.5f) * 0.1f;
            float d = Box(u, v, 0.68f, 0.68f, 0.14f) + fray;
            Color c = new Color(1f, 1f, 1f, 0f);
            c = Over(c, new Color(1f, 0.98f, 0.9f, 1f), 0.5f * Cover(d - 0.1f, 0.22f));   // glow
            Color paint = Dreamy.Colors[0];
            float deep = Mathf.PerlinNoise(u * 1.6f + 11.3f, v * 1.6f + 2.4f);
            float rosy = Mathf.PerlinNoise(u * 1.9f + 5.6f, v * 1.9f + 9.1f);
            paint = Color.Lerp(paint, MaterialFactory.Hex(0xD1395D), Ramp(0.5f, 0.62f, rosy));
            paint = Color.Lerp(paint, MaterialFactory.Hex(0x741B34), Ramp(0.56f, 0.66f, deep) * 0.9f);
            paint *= 0.94f + 0.12f * Mathf.PerlinNoise(u * 9f, v * 9f);
            paint.a = 1f;
            // Faint grid lines through the middle, sparkles.
            float line = Mathf.Min(Mathf.Abs(u), Mathf.Abs(v));
            paint = Color.Lerp(paint, Color.white, 0.22f * (1f - Ramp(0.008f, 0.024f, line)));
            float[] stars = { -0.45f, 0.4f, 0.03f, 0.38f, -0.3f, 0.02f, 0.2f, 0.5f, 0.018f, -0.2f, -0.45f, 0.022f, 0.5f, 0.2f, 0.015f };
            for (int i = 0; i < stars.Length; i += 3)
            {
                float sx = u - stars[i], sy = v - stars[i + 1];
                paint = Color.Lerp(paint, Color.white, Cover(Mathf.Sqrt(sx * sx + sy * sy) - stars[i + 2], 0.03f));
            }
            c = Over(c, paint, Cover(d, 0.07f));
            return Eyes(c, u, v, 0f);
        }
    }
}
