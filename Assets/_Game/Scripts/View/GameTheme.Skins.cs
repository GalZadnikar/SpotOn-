using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>Little decorations of the fruit skin, each with one shared material.</summary>
    public enum FruitPart { Seed, KiwiSeed, Cream, Leaf, LeafLight, Stem, Crown, CrownDark, CrownLight, Blush, Moustache, Speck, Dimple,
        BananaRidge, BananaSpeck, BananaTip, BananaStem, BananaGroove, BananaGrooveLight, BananaCrown, SleepyLine, KiwiHalo, ApricotSeam, ApricotCheek1, ApricotCheek2, ApricotCheek3, ApricotCheek4, ApricotCheek5, ApricotCheek, ApricotFreckle, Fuzz, CherryShine, CherryStem, CherryDimple }

    /// <summary>
    /// The skin: in the fruit skin every colour is worn by a fruit (see <see cref="Fruits"/>). Colour stays
    /// what the rules look at, so blob, pumps, targets and marks all switch together through the same
    /// per-colour materials. <see cref="ApplySkin"/> runs at every level start, right after the palette.
    /// </summary>
    public partial class GameTheme
    {
        [System.NonSerialized] bool m_FruitOn;
        [System.NonSerialized] int m_FruitShift;
        [System.NonSerialized] Material[] m_SkinByColor;
        [System.NonSerialized] Material[] m_BandByColor;
        [System.NonSerialized] Dictionary<FruitPart, Material> m_FruitParts;

        [System.NonSerialized] bool m_WatercolorOn;
        [System.NonSerialized] Material m_Wash;

        /// <summary>Watercolor skin: how strongly the blob glows at rest, and how much a grow or bump adds for a moment.</summary>
        [System.NonSerialized] public float washIdleGlow = 0.12f;
        [System.NonSerialized] public float washPulseGlow = 0.7f;

        /// <summary>True while the watercolor skin is on for the current level.</summary>
        public bool WatercolorSkin { get { return m_WatercolorOn; } }

        /// <summary>The painted blob's material (Assets/Resources/Skins/WatercolorWash.mat, tune the look there). Null when missing: the blob then stays classic.</summary>
        public Material WashMaterial
        {
            get
            {
                if (m_Wash == null) m_Wash = Resources.Load<Material>("Skins/WatercolorWash");
                return m_Wash;
            }
        }

        /// <summary>True while the fruit skin is on for the current level.</summary>
        public bool FruitSkin { get { return m_FruitOn; } }

        /// <summary>Index into <see cref="Fruits.All"/> for a colour, or -1 when that colour is not a fruit (classic skin, or more colours than rotation slots).</summary>
        public int FruitIndexOf(int color)
        {
            if (!m_FruitOn) return -1;
            return Fruits.At(color, m_FruitShift);
        }

        public bool TryFruit(int color, out FruitLook look)
        {
            int f = FruitIndexOf(color);
            look = f >= 0 ? Fruits.All[f] : default(FruitLook);
            return f >= 0;
        }

        /// <summary>The colour a colour index is shown in right now: its fruit's flesh, or the classic colour.</summary>
        public Color EffectiveColor(int color)
        {
            int f = FruitIndexOf(color);
            if (f >= 0) return Fruits.All[f].flesh;
            if (cellColors == null || cellColors.Length == 0) return Color.white;
            return cellColors[Mathf.Clamp(color, 0, cellColors.Length - 1)];
        }

        /// <summary>Sides of the blob in the fruit skin (rind, peel), one per colour.</summary>
        public Material[] SkinMaterials { get { return m_SkinByColor; } }
        /// <summary>A stripe between flesh and skin (the white of a watermelon), one per colour.</summary>
        public Material[] BandMaterials { get { return m_BandByColor; } }

        public Material SkinMaterial(int color)
        {
            return m_SkinByColor[Mathf.Clamp(color, 0, m_SkinByColor.Length - 1)];
        }

        public Material BandMaterial(int color)
        {
            return m_BandByColor[Mathf.Clamp(color, 0, m_BandByColor.Length - 1)];
        }

        /// <summary>The apricot's flesh, <paramref name="rosy"/> of the way to the red of its sun side.</summary>
        static Material Cheek(float rosy)
        {
            return MaterialFactory.Toon(Color.Lerp(Fruits.Of(FruitKind.Apricot).flesh, MaterialFactory.Hex(0xF8402E), rosy), 0f, 0f);
        }

        public Material FruitPartMaterial(FruitPart part)
        {
            if (m_FruitParts == null) m_FruitParts = new Dictionary<FruitPart, Material>();
            Material m;
            if (m_FruitParts.TryGetValue(part, out m) && m != null) return m;
            switch (part)
            {
                case FruitPart.Seed:      m = MaterialFactory.Toon(MaterialFactory.Hex(0x3A1A1A), 0.3f, 0f); break;
                case FruitPart.KiwiSeed:  m = MaterialFactory.Toon(MaterialFactory.Hex(0x1E2A12), 0.3f, 0f); break;
                case FruitPart.Cream:     m = MaterialFactory.Toon(MaterialFactory.Hex(0xE9F3C8), 0f, 0f); break;
                case FruitPart.Leaf:      m = MaterialFactory.Toon(MaterialFactory.Hex(0x3FA34D), 0.15f, 0f); break;
                case FruitPart.LeafLight: m = MaterialFactory.Toon(MaterialFactory.Hex(0x56BE5E), 0.15f, 0f); break;
                case FruitPart.Stem:      m = MaterialFactory.Toon(MaterialFactory.Hex(0x6B3F12), 0f, 0f); break;
                case FruitPart.Crown:     m = MaterialFactory.Unlit(MaterialFactory.Hex(0x23246B)); break;
                case FruitPart.CrownDark: m = MaterialFactory.Unlit(MaterialFactory.Hex(0x1D1E5C)); break;
                case FruitPart.CrownLight: m = MaterialFactory.Unlit(MaterialFactory.Hex(0x3C3D96)); break;
                case FruitPart.Blush:     m = MaterialFactory.Unlit(MaterialFactory.Hex(0xFF8FA3)); break;
                case FruitPart.Moustache: m = MaterialFactory.Toon(MaterialFactory.Hex(0x1B1C4D), 0.2f, 0f); break;
                case FruitPart.Speck:     m = MaterialFactory.Unlit(MaterialFactory.Hex(0xA3A9F7)); break;
                case FruitPart.BananaRidge:  m = MaterialFactory.Toon(MaterialFactory.Hex(0xEDB928), 0f, 0f); break;
                case FruitPart.BananaSpeck:  m = MaterialFactory.Toon(MaterialFactory.Hex(0x8A5A1E), 0.2f, 0f); break;
                case FruitPart.BananaTip:    m = MaterialFactory.Toon(MaterialFactory.Hex(0x4A3418), 0.2f, 0f); break;
                case FruitPart.BananaStem:   m = MaterialFactory.Toon(MaterialFactory.Hex(0x9AA83A), 0.15f, 0f); break;
                case FruitPart.BananaGroove: m = MaterialFactory.Toon(MaterialFactory.Hex(0xDDA20C), 0f, 0f); break;
                case FruitPart.BananaGrooveLight: m = MaterialFactory.Toon(MaterialFactory.Hex(0xFFE680), 0f, 0f); break;
                case FruitPart.BananaCrown:  m = MaterialFactory.Toon(MaterialFactory.Hex(0x7E8C2C), 0.1f, 0f); break;
                case FruitPart.SleepyLine:   m = MaterialFactory.Unlit(MaterialFactory.Hex(0x6B4A08)); break;
                case FruitPart.KiwiHalo:     m = MaterialFactory.Toon(MaterialFactory.Hex(0xA3DD74), 0f, 0f); break;
                case FruitPart.ApricotSeam:  m = MaterialFactory.Toon(Color.Lerp(Fruits.Of(FruitKind.Apricot).flesh, MaterialFactory.Hex(0xD9703A), 0.55f), 0f, 0f); break;
                // The sun cheek is a soft blush: six rings, each a little rosier, from nearly the flesh colour (1) to its middle.
                case FruitPart.ApricotCheek1: m = Cheek(0.05f); break;
                case FruitPart.ApricotCheek2: m = Cheek(0.1f); break;
                case FruitPart.ApricotCheek3: m = Cheek(0.15f); break;
                case FruitPart.ApricotCheek4: m = Cheek(0.2f); break;
                case FruitPart.ApricotCheek5: m = Cheek(0.25f); break;
                case FruitPart.ApricotCheek:  m = Cheek(0.3f); break;
                case FruitPart.ApricotFreckle: m = Cheek(0.75f); break;
                case FruitPart.Fuzz:         m = MaterialFactory.Toon(Color.Lerp(Fruits.Of(FruitKind.Apricot).flesh, Color.white, 0.42f), 0f, 0f); break;
                case FruitPart.CherryShine:  m = MaterialFactory.Unlit(MaterialFactory.Hex(0xF5B3BC)); break;
                case FruitPart.CherryStem:   m = MaterialFactory.Toon(MaterialFactory.Hex(0x3F7A2A), 0.15f, 0f); break;
                case FruitPart.CherryDimple: m = MaterialFactory.Toon(MaterialFactory.Hex(0xA8182E), 0f, 0f); break;
                default:                  m = MaterialFactory.Toon(MaterialFactory.Hex(0xE07210), 0f, 0f); break;   // orange peel dimple
            }
            m.name = "Fruit " + part;
            m_FruitParts[part] = m;
            return m;
        }

        /// <summary>
        /// Switches the per-colour materials to the skin for this level. In the fruit skin the fruits move on
        /// by one step every <see cref="Skins.FruitEvery"/> levels (see <see cref="Fruits.Slots"/>). Classic puts the original colours back.
        /// </summary>
        public void ApplySkin(int levelIndex)
        {
            Prepare();
            m_FruitOn = Skins.IsFruit;
            m_WatercolorOn = Skins.IsWatercolor;
            m_FruitShift = m_FruitOn ? (Mathf.Max(0, levelIndex) / Skins.FruitEvery) % Fruits.Period : 0;

            int n = ColorCount;
            if (m_SkinByColor == null || m_SkinByColor.Length != n)
            {
                m_SkinByColor = new Material[n];
                m_BandByColor = new Material[n];
                for (int i = 0; i < n; i++)
                {
                    m_SkinByColor[i] = new Material(blob) { name = "Blob skin " + i };
                    m_BandByColor[i] = new Material(blob) { name = "Blob band " + i };
                }
            }

            Color shadeSum = Color.clear;
            for (int i = 0; i < n; i++)
            {
                Color c = EffectiveColor(i);
                MaterialFactory.Tint(m_BlobByColor[i], c);
                MaterialFactory.Tint(m_MarkByColor[i], c);
                MaterialFactory.Tint(m_PumpByColor[i], c);

                float h, s, v;
                Color.RGBToHSV(c, out h, out s, out v);
                MaterialFactory.Tint(m_GrooveByColor[i], Color.HSVToRGB(h, Mathf.Clamp01(s * 1.1f), v * 0.6f));
                MaterialFactory.Tint(m_GrooveEdgeByColor[i], Color.Lerp(c, Color.white, 0.5f));

                FruitLook look;
                Color skin = TryFruit(i, out look) ? look.skin : MaterialFactory.Shade(c);
                Color band = TryFruit(i, out look) ? look.band : skin;
                MaterialFactory.Tint(m_SkinByColor[i], skin);
                MaterialFactory.Tint(m_BandByColor[i], band);

                shadeSum += MaterialFactory.ShadeTint(c);
            }

            if (m_BlobBlend != null && m_BlobBlend.HasProperty("_SColor"))
            {
                shadeSum /= n;
                shadeSum.a = 1f;
                m_BlobBlend.SetColor("_SColor", shadeSum);
            }
        }
    }
}
