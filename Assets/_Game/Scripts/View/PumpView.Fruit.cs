using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Fruit skin pump (concept A, "squeeze bulb"): a round soft bulb in the fruit's flesh with its skin
    /// round the bottom, a short neck into the usual nozzle, and no plunger. Every stroke squashes it flat
    /// and it springs back (the body squash in Update is stronger for a bulb). The supply blocks behind it
    /// stay cubes, with a skin layer round their bottom.
    /// </summary>
    public partial class PumpView
    {
        bool m_IsBulb;
        float m_SquashGain = 1f;
        int m_FruitColor = -1;
        GameTheme m_FruitTheme;
        Mesh m_SupplyRindMesh, m_SupplyBandMesh;

        const float BulbZ = -0.06f;

        /// <returns>False when this pump is not a fruit (classic skin): the normal body is built instead.</returns>
        bool BuildFruitBulb(GameTheme theme, int color, Material flesh)
        {
            m_FruitTheme = theme;
            FruitLook look;
            if (theme == null || !theme.TryFruit(color, out look)) return false;
            m_FruitColor = color;
            m_IsBulb = true;
            m_SquashGain = 2.2f;

            Material skin = theme.SkinMaterial(color);
            Vector3 c = new Vector3(0f, 0.27f, BulbZ);

            Transform bulb = FruitParts.Prim(PrimitiveType.Sphere, "Bulb", m_Body, flesh, c, new Vector3(0.66f, 0.54f, 0.66f));
            bulb.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            FruitParts.Prim(PrimitiveType.Sphere, "Bulb skin", m_Body, skin, new Vector3(0f, 0.15f, BulbZ), new Vector3(0.7f, 0.34f, 0.7f));
            if (look.kind == FruitKind.Watermelon)
                FruitParts.Prim(PrimitiveType.Cylinder, "Bulb band", m_Body, theme.BandMaterial(color), new Vector3(0f, 0.215f, BulbZ), new Vector3(0.69f, 0.012f, 0.69f));

            // Neck from the bulb into the nozzle.
            FruitParts.Prim(PrimitiveType.Cylinder, "Neck", m_Body, skin, new Vector3(0f, 0.14f, 0.25f), new Vector3(0.17f, 0.06f, 0.17f), new Vector3(90f, 0f, 0f));

            // Highlight: a soft shine on the upper left.
            FruitParts.Prim(PrimitiveType.Sphere, "Shine", m_Body, theme.eyeShine, OnBulb(c, 50f, 215f, 0.995f), new Vector3(0.11f, 0.03f, 0.06f), new Vector3(0f, 35f, 30f));

            switch (look.kind)
            {
                case FruitKind.Watermelon:
                    for (int k = 0; k < 5; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Seed", m_Body, theme.FruitPartMaterial(FruitPart.Seed),
                            OnBulb(c, 38f + (k % 2) * 16f, k * 72f + 20f, 0.99f), new Vector3(0.04f, 0.03f, 0.06f), new Vector3(0f, k * 72f, 0f));
                    break;
                case FruitKind.Kiwi:
                    FruitParts.Prim(PrimitiveType.Sphere, "Core", m_Body, theme.FruitPartMaterial(FruitPart.Cream),
                        c + Vector3.up * 0.262f, new Vector3(0.2f, 0.03f, 0.2f));
                    for (int k = 0; k < 6; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Seed", m_Body, theme.FruitPartMaterial(FruitPart.KiwiSeed),
                            OnBulb(c, 30f, k * 60f, 0.995f), new Vector3(0.03f, 0.02f, 0.05f), new Vector3(0f, 90f - k * 60f, 0f));
                    break;
                case FruitKind.Blueberry:
                    FruitParts.BlueberryTop(m_Body, theme, c + Vector3.up * 0.26f, 1.2f);
                    for (int k = 0; k < 3; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Speck", m_Body, theme.FruitPartMaterial(FruitPart.Speck),
                            OnBulb(c, 55f, k * 120f + 40f, 0.995f), new Vector3(0.05f, 0.012f, 0.05f));
                    break;
                case FruitKind.Banana:
                    FruitParts.BananaTop(m_Body, theme, c + Vector3.up * 0.26f, 1.2f);
                    for (int k = 0; k < 4; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Speck", m_Body, theme.FruitPartMaterial(FruitPart.BananaSpeck),
                            OnBulb(c, 40f + (k % 2) * 18f, k * 90f + 30f, 0.995f), new Vector3(0.035f, 0.012f, 0.045f), new Vector3(0f, k * 50f, 0f));
                    break;
                case FruitKind.Apricot:
                    FruitParts.ApricotTop(m_Body, theme, c + Vector3.up * 0.26f, 1.2f);
                    FruitParts.Prim(PrimitiveType.Sphere, "Sun cheek", m_Body, theme.FruitPartMaterial(FruitPart.ApricotCheek),
                        OnBulb(c, 70f, 290f, 0.86f), new Vector3(0.2f, 0.16f, 0.2f));
                    for (int k = 0; k < 4; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Fuzz", m_Body, theme.FruitPartMaterial(FruitPart.Fuzz),
                            OnBulb(c, 35f + (k % 2) * 20f, k * 90f + 10f, 0.998f), new Vector3(0.022f, 0.01f, 0.022f));
                    break;
                case FruitKind.Cherry:
                    FruitParts.CherryTop(m_Body, theme, c + Vector3.up * 0.265f, 1.2f, null);
                    break;
                default:
                    FruitParts.OrangeTop(m_Body, theme, c + Vector3.up * 0.26f, 1.2f);
                    for (int k = 0; k < 5; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Dimple", m_Body, theme.FruitPartMaterial(FruitPart.Dimple),
                            OnBulb(c, 45f + (k % 2) * 15f, k * 72f, 0.995f), new Vector3(0.035f, 0.01f, 0.035f));
                    break;
            }
            return true;
        }

        /// <summary>A point on the bulb's surface: <paramref name="fromTop"/> degrees down from the top, <paramref name="around"/> degrees round.</summary>
        static Vector3 OnBulb(Vector3 center, float fromTop, float around, float scale)
        {
            float p = fromTop * Mathf.Deg2Rad, a = around * Mathf.Deg2Rad;
            return center + new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.33f, Mathf.Cos(p) * 0.27f, Mathf.Sin(p) * Mathf.Sin(a) * 0.33f) * scale;
        }

        /// <summary>Fruit supply blocks get the fruit's skin round their bottom and its seeds, core or star on top.</summary>
        void FruitSupplyRind(Transform block)
        {
            if (m_FruitColor < 0 || m_FruitTheme == null) return;
            if (m_SupplyRindMesh == null)
            {
                m_SupplyRindMesh = CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.262f, 0.138f, 0f, 0.12f, 0.02f, false));
                m_SupplyRindMesh.name = "PumpSupplySkin";
            }
            var go = new GameObject("Skin");
            go.transform.SetParent(block, false);
            go.AddComponent<MeshFilter>().sharedMesh = m_SupplyRindMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m_FruitTheme.SkinMaterial(m_FruitColor);

            // The top of the block, like the little cubes in the concept.
            FruitLook look;
            if (!m_FruitTheme.TryFruit(m_FruitColor, out look)) return;
            const float top = 0.252f;
            switch (look.kind)
            {
                case FruitKind.Watermelon:
                    if (m_SupplyBandMesh == null)
                    {
                        m_SupplyBandMesh = CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.266f, 0.134f, 0f, 0.165f, 0.02f, false));
                        m_SupplyBandMesh.name = "PumpSupplyBand";
                    }
                    var band = new GameObject("Band");
                    band.transform.SetParent(block, false);
                    band.AddComponent<MeshFilter>().sharedMesh = m_SupplyBandMesh;
                    band.AddComponent<MeshRenderer>().sharedMaterial = m_FruitTheme.BandMaterial(m_FruitColor);
                    Material seed = m_FruitTheme.FruitPartMaterial(FruitPart.Seed);
                    FruitParts.Prim(PrimitiveType.Sphere, "Seed", block, seed, new Vector3(-0.065f, top, -0.03f), new Vector3(0.04f, 0.014f, 0.06f), new Vector3(0f, 12f, 0f));
                    FruitParts.Prim(PrimitiveType.Sphere, "Seed", block, seed, new Vector3(0.06f, top, 0.045f), new Vector3(0.04f, 0.014f, 0.06f), new Vector3(0f, -15f, 0f));
                    break;
                case FruitKind.Kiwi:
                    FruitParts.Prim(PrimitiveType.Cylinder, "Core", block, m_FruitTheme.FruitPartMaterial(FruitPart.Cream), new Vector3(0f, top, 0f), new Vector3(0.16f, 0.002f, 0.11f));
                    Material kiwiSeed = m_FruitTheme.FruitPartMaterial(FruitPart.KiwiSeed);
                    for (int k = 0; k < 4; k++)
                        FruitParts.Prim(PrimitiveType.Sphere, "Seed", block, kiwiSeed,
                            new Vector3(k % 2 == 0 ? -0.115f : 0.115f, top, k < 2 ? -0.085f : 0.085f), new Vector3(0.03f, 0.012f, 0.03f));
                    break;
                case FruitKind.Blueberry:
                    FruitShapes.Star("Star", block, m_FruitTheme.FruitPartMaterial(FruitPart.Crown), new Vector3(0f, top, 0f), 0.1f);
                    break;
                case FruitKind.Banana:
                    Material ridge = m_FruitTheme.FruitPartMaterial(FruitPart.BananaRidge);
                    FruitParts.Prim(PrimitiveType.Cube, "Ridge", block, ridge, new Vector3(-0.055f, top, 0f), new Vector3(0.022f, 0.003f, 0.3f));
                    FruitParts.Prim(PrimitiveType.Cube, "Ridge", block, ridge, new Vector3(0.055f, top, 0f), new Vector3(0.022f, 0.003f, 0.3f));
                    Material speck = m_FruitTheme.FruitPartMaterial(FruitPart.BananaSpeck);
                    FruitParts.Prim(PrimitiveType.Cylinder, "Speck", block, speck, new Vector3(-0.13f, top, 0.09f), new Vector3(0.03f, 0.002f, 0.036f));
                    FruitParts.Prim(PrimitiveType.Cylinder, "Speck", block, speck, new Vector3(0.13f, top, -0.1f), new Vector3(0.03f, 0.002f, 0.036f));
                    break;
                case FruitKind.Apricot:
                    FruitParts.Prim(PrimitiveType.Cube, "Seam", block, m_FruitTheme.FruitPartMaterial(FruitPart.ApricotSeam), new Vector3(-0.12f, top, 0f), new Vector3(0.022f, 0.003f, 0.28f));
                    FruitParts.Prim(PrimitiveType.Cylinder, "Sun cheek", block, m_FruitTheme.FruitPartMaterial(FruitPart.ApricotCheek), new Vector3(0.06f, top, -0.06f), new Vector3(0.16f, 0.002f, 0.13f));
                    break;
                case FruitKind.Cherry:
                    FruitParts.Prim(PrimitiveType.Sphere, "Shine", block, m_FruitTheme.FruitPartMaterial(FruitPart.CherryShine), new Vector3(-0.08f, top, 0.08f), new Vector3(0.13f, 0.008f, 0.045f), new Vector3(0f, -45f, 0f));
                    FruitParts.Prim(PrimitiveType.Cylinder, "Dimple", block, m_FruitTheme.FruitPartMaterial(FruitPart.CherryDimple), new Vector3(0.02f, top, -0.03f), new Vector3(0.06f, 0.002f, 0.035f));
                    FruitParts.Rod("Stem", block, m_FruitTheme.FruitPartMaterial(FruitPart.CherryStem), new Vector3(0.02f, top, -0.03f), new Vector3(0.07f, top + 0.08f, 0.02f), 0.018f);
                    break;
                default:
                    Material dimple = m_FruitTheme.FruitPartMaterial(FruitPart.Dimple);
                    FruitParts.Prim(PrimitiveType.Cylinder, "Dimple", block, dimple, new Vector3(-0.07f, top, 0.05f), new Vector3(0.035f, 0.002f, 0.035f));
                    FruitParts.Prim(PrimitiveType.Cylinder, "Dimple", block, dimple, new Vector3(0.08f, top, 0.0f), new Vector3(0.035f, 0.002f, 0.035f));
                    FruitParts.Prim(PrimitiveType.Cylinder, "Dimple", block, dimple, new Vector3(-0.01f, top, -0.08f), new Vector3(0.035f, 0.002f, 0.035f));
                    break;
            }
        }
    }
}
