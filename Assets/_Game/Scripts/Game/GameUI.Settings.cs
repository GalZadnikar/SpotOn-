using System;
using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Settings: a gear button in the top right corner (title row, above restart) that opens a small panel with
    /// the player's switches (sound, vibration). They used to sit at the bottom of the level overview.
    /// Add rows with <see cref="AddSettingsToggle"/>; the gear only shows once there is a row.
    /// </summary>
    public partial class GameUI
    {
        Button m_SettingsButton;
        GameObject m_SettingsRoot;
        RectTransform m_SettingsPanel;

        public bool SettingsOpen { get { return m_SettingsRoot != null && m_SettingsRoot.activeSelf; } }

        void BuildSettingsButton()
        {
            if (restartButton == null) return;
            GameObject go = Instantiate(restartButton.gameObject, restartButton.transform.parent, false);
            go.name = "Settings Button";
            var rt = (RectTransform)go.transform;
            var restartRt = (RectTransform)restartButton.transform;
            const float size = 100f;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(size, size);
            // Same column as restart (centred over it), in the row of the level name.
            rt.anchoredPosition = new Vector2(restartRt.anchoredPosition.x - (restartRt.sizeDelta.x - size) * 0.5f, -30f);

            m_SettingsButton = go.GetComponent<Button>();
            m_SettingsButton.onClick = new Button.ButtonClickedEvent();
            m_SettingsButton.onClick.AddListener(ToggleSettings);
            Transform icon = go.transform.Find("Icon");
            if (icon != null)
            {
                icon.GetComponent<Image>().sprite = SettingsArt.GearIcon();
                ((RectTransform)icon).sizeDelta = new Vector2(62f, 62f);
            }
            PressScale.AddTo(m_SettingsButton);
            go.SetActive(false);   // until a row is added
        }

        void EnsureSettings()
        {
            if (m_SettingsRoot != null) return;
            m_SettingsRoot = NewOverlay("Settings", "SETTINGS", out m_SettingsPanel);
            m_SettingsPanel.sizeDelta = new Vector2(700f, m_SettingsPanel.sizeDelta.y);
            m_SettingsPanel.GetComponent<VerticalLayoutGroup>().spacing = 22f;
        }

        /// <summary>Adds an on/off row to the settings panel (player options; testing options go to <see cref="AddDebugToggle"/>).</summary>
        public void AddSettingsToggle(string label, Func<bool> isOn, Action toggle)
        {
            EnsureSettings();
            m_RowParent = m_SettingsPanel;
            AddPickerToggle(label, isOn, toggle);
            m_RowParent = null;
            // Rounded corners like the shop rows.
            Image row = m_SettingsPanel.GetChild(m_SettingsPanel.childCount - 1).GetComponent<Image>();
            if (row != null && PanelSprite != null)
            {
                row.sprite = PanelSprite;
                row.type = PanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                row.pixelsPerUnitMultiplier = 1.4f;
            }
            if (m_SettingsButton != null) m_SettingsButton.gameObject.SetActive(true);
        }

        public void ToggleSettings()
        {
            EnsureSettings();
            bool open = !m_SettingsRoot.activeSelf;
            CloseMenus();
            if (!open) return;
            m_SettingsRoot.SetActive(true);
            if (m_ToggleRefresh != null) m_ToggleRefresh();
            FitOverlay(m_SettingsRoot, m_SettingsPanel);
        }
    }

    /// <summary>The gear icon, drawn in code like the shop bag (white, the button tints it).</summary>
    public static class SettingsArt
    {
        static Sprite s_Gear;

        public static Sprite GearIcon()
        {
            if (s_Gear != null) return s_Gear;
            const int S = 128;
            const int Teeth = 8;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.name = "Settings icon";
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
            {
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u) + Mathf.PI / Teeth;   // a tooth points straight up
                    float tooth = Mathf.Clamp01((Mathf.Cos(a * Teeth) + 0.05f) * 2.6f);
                    float outer = Mathf.Lerp(0.66f, 0.92f, tooth);
                    float d = Mathf.Max(r - outer, 0.3f - r);   // ring with teeth, hole in the middle
                    float alpha = Mathf.Clamp01(0.5f - d / 0.035f);
                    px[y * S + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            s_Gear = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            s_Gear.name = "Settings icon";
            return s_Gear;
        }
    }
}
