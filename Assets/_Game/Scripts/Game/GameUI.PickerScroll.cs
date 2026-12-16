using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Level overview on any screen shape: the panel sits in a vertical ScrollRect (finger drag, mouse
    /// wheel), and on short screens (landscape phone, browser window) it is scaled down a little so the
    /// level grid and the page tabs fit; the options under them are reached by scrolling.
    /// Built at runtime, no scene change needed.
    /// </summary>
    public partial class GameUI
    {
        [Header("Level overview scrolling")]
        [Tooltip("Gap (canvas units) kept above and below the level overview while it rests.")]
        public float pickerMargin = 36f;
        [Tooltip("The overview panel is never scaled below this to fit a short screen.")]
        public float pickerMinScale = 0.7f;

        ScrollRect m_PickerScroll;
        RectTransform m_PickerPanel;
        Vector2Int m_PickerFitScreen;

        void BuildPickerScroll()
        {
            if (pickerRoot == null || pickerGrid == null) return;
            m_PickerPanel = pickerGrid.parent as RectTransform;
            if (m_PickerPanel == null || m_PickerPanel.parent != pickerRoot.transform) return;

            var go = new GameObject("Scroll", typeof(RectTransform));
            go.layer = pickerRoot.layer;
            var view = (RectTransform)go.transform;
            view.SetParent(pickerRoot.transform, false);
            view.SetSiblingIndex(m_PickerPanel.GetSiblingIndex());
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(0f, pickerMargin);
            view.offsetMax = new Vector2(0f, -pickerMargin);

            // Invisible surface: drags beside the panel scroll too, a plain tap there closes the overview.
            var surface = go.AddComponent<Image>();
            surface.color = new Color(0f, 0f, 0f, 0f);
            go.AddComponent<PickerBackdrop>().closed = ClosePicker;

            m_PickerPanel.SetParent(view, false);
            // A tap on the panel itself (not on a button) must not close the overview.
            if (m_PickerPanel.GetComponent<ClickSwallow>() == null) m_PickerPanel.gameObject.AddComponent<ClickSwallow>();

            m_PickerScroll = go.AddComponent<ScrollRect>();
            m_PickerScroll.viewport = view;
            m_PickerScroll.content = m_PickerPanel;
            m_PickerScroll.horizontal = false;
            m_PickerScroll.vertical = true;
            m_PickerScroll.movementType = ScrollRect.MovementType.Elastic;
            m_PickerScroll.elasticity = 0.1f;
            m_PickerScroll.inertia = true;
            m_PickerScroll.decelerationRate = 0.135f;
            m_PickerScroll.scrollSensitivity = 40f;   // mouse wheel / trackpad
        }

        /// <summary>Scales the panel to the screen and, when <paramref name="toTop"/>, scrolls back to the top.</summary>
        void FitPicker(bool toTop)
        {
            if (m_PickerScroll == null || m_PickerPanel == null || !PickerOpen) return;
            m_PickerFitScreen = new Vector2Int(Screen.width, Screen.height);

            Canvas.ForceUpdateCanvases();
            float viewHeight = m_PickerScroll.viewport.rect.height;
            float need = PickerHeightThroughTabs();
            float s = need > 0f && viewHeight > 0f ? Mathf.Clamp(viewHeight / need, Mathf.Min(1f, pickerMinScale), 1f) : 1f;
            m_PickerPanel.localScale = new Vector3(s, s, 1f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(m_PickerPanel);

            m_PickerScroll.StopMovement();
            if (toTop) m_PickerScroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>
        /// Height of the panel from its top down to the page tabs with a full page of levels (canvas units, unscaled).
        /// Uses the full page so the scale does not jump between pages.
        /// </summary>
        float PickerHeightThroughTabs()
        {
            var vlg = m_PickerPanel.GetComponent<VerticalLayoutGroup>();
            var grid = pickerGrid.GetComponent<GridLayoutGroup>();
            if (vlg == null || grid == null) return 0f;

            int columns = grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount ? Mathf.Max(1, grid.constraintCount) : 5;
            int rows = Mathf.CeilToInt(PerPage / (float)columns);
            float height = vlg.padding.top + vlg.padding.bottom;
            height += rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y + grid.padding.vertical;

            int parts = 1;
            foreach (RectTransform child in m_PickerPanel)
            {
                if (child == pickerGrid || !child.gameObject.activeSelf) continue;
                if (child.name != "Title" && child.name != "Pages") continue;
                height += LayoutUtility.GetPreferredHeight(child);
                parts++;
            }
            return height + (parts - 1) * vlg.spacing;
        }

        /// <summary>
        /// Every page is as tall as a full one, so the page tabs stay where they are when a short page
        /// (the last few levels) is shown: they used to jump up under the finger.
        /// </summary>
        void KeepPickerHeight()
        {
            if (pickerGrid == null) return;
            var grid = pickerGrid.GetComponent<GridLayoutGroup>();
            if (grid == null) return;
            int columns = grid.constraint == GridLayoutGroup.Constraint.FixedColumnCount ? Mathf.Max(1, grid.constraintCount) : 5;
            int rows = Mathf.CeilToInt(PerPage / (float)columns);
            var size = pickerGrid.GetComponent<LayoutElement>();
            if (size == null) size = pickerGrid.gameObject.AddComponent<LayoutElement>();
            size.layoutPriority = 2;   // wins over the grid's own height
            size.minHeight = size.preferredHeight = rows * grid.cellSize.y + Mathf.Max(0, rows - 1) * grid.spacing.y + grid.padding.vertical;
        }

        /// <summary>
        /// Unity's default drag threshold is 10 pixels, which on a phone is well under a millimetre: a tap
        /// that slides a little became a scroll and the button under it never got its click.
        /// </summary>
        static void FitDragThreshold()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null || Screen.dpi <= 0f) return;
            es.pixelDragThreshold = Mathf.Max(es.pixelDragThreshold, Mathf.RoundToInt(Screen.dpi * 0.07f));   // about 1.8 mm
        }

        /// <summary>Re-fits the open overview when the screen turns or the browser window is resized.</summary>
        void UpdatePickerFit()
        {
            if (PickerOpen && (Screen.width != m_PickerFitScreen.x || Screen.height != m_PickerFitScreen.y)) FitPicker(false);
        }
    }
}
