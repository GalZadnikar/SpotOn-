using System;
using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    public partial class GameUI
    {
        /// <summary>
        /// Adds a row under the level buttons that shows "Label:  VALUE" and moves to the next value on every tap
        /// (like <see cref="AddPickerToggle"/>, for settings with more than two choices).
        /// </summary>
        public void AddPickerChoice(string label, Func<string> value, Action next)
        {
            if (pickerGrid == null || pickerGrid.parent == null) return;

            var go = new GameObject("Choice - " + label, typeof(RectTransform));
            go.transform.SetParent(pickerGrid.parent, false);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.86f, 0.9f, 1f, 1f);
            var layout = go.AddComponent<LayoutElement>();
            layout.preferredHeight = 96f;
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(go.transform, false);
            var rt = textGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = font != null ? font : (levelLabel != null ? levelLabel.font : null);
            text.fontSize = 34;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.2f, 0.26f, 0.3f, 1f);
            text.raycastTarget = false;

            Action refresh = () => { text.text = label + ":  " + value(); };
            button.onClick.AddListener(() => { next(); refresh(); });
            m_ToggleRefresh += refresh;
            refresh();
        }
    }
}
