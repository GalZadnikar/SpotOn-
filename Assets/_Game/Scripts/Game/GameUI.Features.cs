using UnityEngine;
using UnityEngine.UI;

namespace ExpandPuzzle
{
    /// <summary>
    /// Level overview colours: a basic level has a white button, every feature has its own colour
    /// (<see cref="FeatureColor"/>). A level with several features wears the colour of its most special one
    /// (<see cref="LevelFeatures.Main"/>) and shows the others as small dots in its top right corner.
    /// A legend under the page tabs names the colours.
    /// </summary>
    public partial class GameUI
    {
        static readonly Color BasicTile = new Color(0.93f, 0.95f, 0.97f, 1f);

        /// <summary>Button colour of a level whose main feature is <paramref name="feature"/>.</summary>
        public static Color FeatureColor(LevelFeature feature)
        {
            switch (feature)
            {
                case LevelFeature.Forbidden: return new Color(1f, 0.86f, 0.86f, 1f);      // rose
                case LevelFeature.MultiColor: return new Color(0.78f, 0.95f, 0.8f, 1f);   // green (the owner's pick)
                case LevelFeature.MovableWall: return new Color(0.82f, 0.88f, 1f, 1f);    // blue
                case LevelFeature.LooseBody: return new Color(1f, 0.93f, 0.66f, 1f);      // yellow
                case LevelFeature.Trap: return new Color(0.91f, 0.83f, 1f, 1f);           // purple
                case LevelFeature.LinkedPumps: return new Color(0.74f, 0.94f, 0.96f, 1f); // cyan
                default: return BasicTile;
            }
        }

        /// <summary>The same colour, strong enough for a small dot.</summary>
        public static Color FeatureDot(LevelFeature feature)
        {
            switch (feature)
            {
                case LevelFeature.Forbidden: return new Color(0.93f, 0.4f, 0.4f, 1f);
                case LevelFeature.MultiColor: return new Color(0.25f, 0.72f, 0.4f, 1f);
                case LevelFeature.MovableWall: return new Color(0.36f, 0.5f, 0.92f, 1f);
                case LevelFeature.LooseBody: return new Color(0.94f, 0.7f, 0.1f, 1f);
                case LevelFeature.Trap: return new Color(0.62f, 0.4f, 0.92f, 1f);
                case LevelFeature.LinkedPumps: return new Color(0.12f, 0.7f, 0.78f, 1f);
                default: return new Color(0.72f, 0.75f, 0.78f, 1f);
            }
        }

        /// <summary>Dots for every feature of the level except the one that colours its button.</summary>
        Image[] BuildPips(Transform button, LevelFeature features)
        {
            LevelFeature main = LevelFeatures.Main(features);
            var pips = new System.Collections.Generic.List<Image>();
            for (int i = LevelFeatures.All.Length - 1; i >= 0; i--)
            {
                LevelFeature f = LevelFeatures.All[i];
                if (f == main || (features & f) == 0) continue;
                var go = new GameObject("Feature " + f, typeof(RectTransform));
                go.transform.SetParent(button, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.sizeDelta = new Vector2(20f, 20f);
                rt.anchoredPosition = new Vector2(-12f - pips.Count * 24f, -12f);
                var img = go.AddComponent<Image>();
                img.sprite = pickerButtonSprite;
                img.color = FeatureDot(f);
                img.raycastTarget = false;
                pips.Add(img);
            }
            return pips.ToArray();
        }

        /// <summary>A row under the page tabs: one dot and name per colour that some level uses.</summary>
        void BuildLegend(Transform panel, Font useFont)
        {
            if (panel == null) return;
            LevelFeature used = LevelFeature.None;
            for (int i = 0; i < m_Entries.Count; i++) used |= m_Entries[i].features;

            var row = new GameObject("Legend", typeof(RectTransform));
            row.transform.SetParent(panel, false);
            Transform pages = panel.Find("Pages");
            row.transform.SetSiblingIndex((pages != null ? pages.GetSiblingIndex() : pickerGrid.GetSiblingIndex()) + 1);
            var grid = row.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(190f, 40f);
            grid.spacing = new Vector2(12f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.childAlignment = TextAnchor.UpperCenter;

            LegendChip(row.transform, useFont, LevelFeature.None);
            for (int i = 0; i < LevelFeatures.All.Length; i++)
                if ((used & LevelFeatures.All[i]) != 0) LegendChip(row.transform, useFont, LevelFeatures.All[i]);
        }

        void LegendChip(Transform row, Font useFont, LevelFeature feature)
        {
            var chip = new GameObject("Legend - " + feature, typeof(RectTransform));
            chip.transform.SetParent(row, false);

            var sw = new GameObject("Colour", typeof(RectTransform));
            sw.transform.SetParent(chip.transform, false);
            var srt = (RectTransform)sw.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 0.5f);
            srt.pivot = new Vector2(0f, 0.5f);
            srt.sizeDelta = new Vector2(34f, 34f);
            var img = sw.AddComponent<Image>();
            Image panelImage = pickerGrid.parent.GetComponent<Image>();
            img.sprite = panelImage != null ? panelImage.sprite : pickerButtonSprite;
            img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 3f;   // small swatch: tighter corners than the big buttons
            img.color = FeatureColor(feature);
            img.raycastTarget = false;
            var outline = sw.AddComponent<Outline>();   // the white of a basic level would vanish on the white panel
            outline.effectColor = new Color(PickerInk.r, PickerInk.g, PickerInk.b, 0.18f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            Text label = PickerText(chip.transform, useFont, LevelFeatures.Title(feature), 24);
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(44f, 0f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            Color c = PickerInk;
            c.a = 0.75f;
            label.color = c;
        }
    }
}
