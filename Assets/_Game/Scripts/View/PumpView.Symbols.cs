using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Pumps in the Symbols and Mono skins: the same soft squeeze bulb as the fruit skin (no plunger).
    /// Symbols: the colour's shape lies on top of the bulb and of every spare block.
    /// Mono: the bulb and the blocks wear the colour's pattern (their material draws it), on an ink base.
    /// </summary>
    public partial class PumpView
    {
        int m_SkinColor = -1;
        GameTheme m_SkinTheme;

        /// <returns>False in the other skins: the normal body is built instead.</returns>
        bool BuildSkinBulb(GameTheme theme, int color, Material body)
        {
            if (theme == null || !(theme.SymbolsSkin || theme.MonoSkin)) return false;
            m_SkinTheme = theme;
            m_SkinColor = color;
            m_IsBulb = true;
            m_SquashGain = 2.2f;

            bool mono = theme.MonoSkin;
            Material under = mono ? theme.MonoInkMaterial : theme.SkinMaterial(color);
            Vector3 c = new Vector3(0f, 0.27f, BulbZ);

            Transform bulb = FruitParts.Prim(PrimitiveType.Sphere, "Bulb", m_Body, body, c, new Vector3(0.66f, 0.54f, 0.66f));
            bulb.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            FruitParts.Prim(PrimitiveType.Sphere, "Bulb base", m_Body, under, new Vector3(0f, 0.15f, BulbZ), new Vector3(0.7f, 0.34f, 0.7f));
            FruitParts.Prim(PrimitiveType.Cylinder, "Neck", m_Body, under, new Vector3(0f, 0.14f, 0.25f), new Vector3(0.17f, 0.06f, 0.17f), new Vector3(90f, 0f, 0f));

            if (!mono)
            {
                FruitParts.Prim(PrimitiveType.Sphere, "Shine", m_Body, theme.eyeShine, OnBulb(c, 50f, 215f, 0.995f), new Vector3(0.11f, 0.03f, 0.06f), new Vector3(0f, 35f, 30f));
                // The shape stays upright on screen whichever way the pump points.
                SkinShapes.Place("Shape", m_Body, theme.SymbolMarkMaterial(color), Symbols.KindOf(color), c + Vector3.up * 0.273f, 0.125f).rotation = Quaternion.identity;
            }
            return true;
        }

        /// <summary>The spare blocks: a darker base, and in the Symbols skin the colour's shape on top.</summary>
        void SkinSupplyTop(Transform block)
        {
            if (m_SkinColor < 0 || m_SkinTheme == null) return;
            if (m_SupplyRindMesh == null)
            {
                m_SupplyRindMesh = CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.262f, 0.138f, 0f, 0.12f, 0.02f, false));
                m_SupplyRindMesh.name = "PumpSupplySkin";
            }
            bool mono = m_SkinTheme.MonoSkin;
            var go = new GameObject("Base");
            go.transform.SetParent(block, false);
            go.AddComponent<MeshFilter>().sharedMesh = m_SupplyRindMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mono ? m_SkinTheme.MonoInkMaterial : m_SkinTheme.SkinMaterial(m_SkinColor);
            if (!mono)
                SkinShapes.Place("Shape", block, m_SkinTheme.SymbolMarkMaterial(m_SkinColor), Symbols.KindOf(m_SkinColor), new Vector3(0f, 0.254f, 0f), 0.09f).rotation = Quaternion.identity;
        }
    }
}
