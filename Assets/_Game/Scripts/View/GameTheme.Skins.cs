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
        [System.NonSerialized] bool m_SymbolsOn, m_MonoOn;
        [System.NonSerialized] int m_DreamShift;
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

        // ---------------------------------------------------------------- watercolor world

        [System.NonSerialized] Material m_Solid;
        [System.NonSerialized] Dictionary<Material, Shader> m_ToonShaders;

        static readonly int SkyId = Shader.PropertyToID("_Sky");
        static readonly int SoftShadeId = Shader.PropertyToID("_SoftShade");

        /// <summary>The painted look of everything solid (Assets/Resources/Skins/WatercolorSolid.mat, tune the look there).</summary>
        Material SolidMaterial
        {
            get
            {
                if (m_Solid == null) m_Solid = Resources.Load<Material>("Skins/WatercolorSolid");
                return m_Solid;
            }
        }

        /// <summary>
        /// Watercolor skin: board, tiles and pumps switch from the toon shader to the painted one (and back in the
        /// other skins). The materials stay the same objects, so every tint the game makes keeps working.
        /// <paramref name="sky"/>: how much of the pale drifting clouds the material shows (the board's top has them all).
        /// </summary>
        void Paint(Material m, bool on, float sky, float shade)
        {
            if (m == null) return;
            if (m_ToonShaders == null) m_ToonShaders = new Dictionary<Material, Shader>();
            Material solid = SolidMaterial;
            if (on && solid != null)
            {
                if (!m_ToonShaders.ContainsKey(m)) m_ToonShaders[m] = m.shader;
                if (m.shader != solid.shader)
                {
                    m.shader = solid.shader;
                    // Take the painted look's settings one by one: the toon shader's own values stay stored on the
                    // material, so switching back to another skin restores it exactly.
                    Shader sh = solid.shader;
                    for (int p = 0; p < sh.GetPropertyCount(); p++)
                    {
                        string prop = sh.GetPropertyName(p);
                        if (prop == "_BaseColor") continue;
                        var type = sh.GetPropertyType(p);
                        if (type == UnityEngine.Rendering.ShaderPropertyType.Color) m.SetColor(prop, solid.GetColor(prop));
                        else if (type == UnityEngine.Rendering.ShaderPropertyType.Float || type == UnityEngine.Rendering.ShaderPropertyType.Range) m.SetFloat(prop, solid.GetFloat(prop));
                    }
                }
                m.SetFloat(SkyId, sky);
                m.SetFloat(SoftShadeId, shade);
            }
            else
            {
                Shader toon;
                if (m_ToonShaders.TryGetValue(m, out toon) && toon != null && m.shader != toon) m.shader = toon;
            }
        }

        void ApplyWatercolorWorld(bool on)
        {
            if (on) WatercolorNoise.Ensure();
            Paint(boardSurface, on, 1f, 0.16f);
            Paint(boardPit, on, 0.45f, 0.16f);
            Paint(floorPad, on, 0.7f, 0.12f);
            Paint(target, on, 0.3f, 0.12f);
            Paint(targetMark, on, 0f, 0.1f);
            Paint(forbidden, on, 0f, 0.15f);
            Paint(forbiddenMark, on, 0f, 0.1f);
            Paint(pumpBody, on, 0f, 0.34f);
            Paint(pumpNozzle, on, 0f, 0.34f);
            Paint(pumpKnob, on, 0f, 0.34f);
            for (int i = 0; i < m_PumpByColor.Length; i++) Paint(m_PumpByColor[i], on, 0f, 0.34f);
            for (int i = 0; i < m_MarkByColor.Length; i++) Paint(m_MarkByColor[i], on, 0f, 0.1f);
        }

        // ---------------------------------------------------------------- symbols and mono skins

        [System.NonSerialized] Material[] m_SymbolMarks;
        [System.NonSerialized] Material[] m_MonoChips;
        [System.NonSerialized] Material m_MonoBase, m_MonoInk, m_MonoPaper;
        [System.NonSerialized] Dictionary<Material, Color> m_OwnColors;

        static readonly int PatternId = Shader.PropertyToID("_Pattern");
        static readonly int SquaresId = Shader.PropertyToID("_Squares");
        static readonly int TopMinId = Shader.PropertyToID("_TopMin");
        static readonly int AnchorId = Shader.PropertyToID("_Anchor");
        static readonly int InkId = Shader.PropertyToID("_Ink");
        static readonly int PaperId = Shader.PropertyToID("_Paper");

        /// <summary>True while the Symbols skin (a shape on every colour) is on for the current level.</summary>
        public bool SymbolsSkin { get { return m_SymbolsOn; } }

        /// <summary>True while the Mono skin (patterns instead of colours) is on for the current level.</summary>
        public bool MonoSkin { get { return m_MonoOn; } }

        /// <summary>The pattern look (Assets/Resources/Skins/MonoPattern.mat, shader ExpandPuzzle/Mono Pattern). Null when missing: Mono then falls back to plain greys.</summary>
        Material MonoBase
        {
            get
            {
                if (m_MonoBase == null) m_MonoBase = Resources.Load<Material>("Skins/MonoPattern");
                return m_MonoBase;
            }
        }

        /// <summary>Symbols skin: the flat colour a colour's shape is drawn in on the blob and the pumps.</summary>
        public Material SymbolMarkMaterial(int color)
        {
            if (m_SymbolMarks == null) m_SymbolMarks = new Material[Symbols.Count];
            int i = ((color % Symbols.Count) + Symbols.Count) % Symbols.Count;
            if (m_SymbolMarks[i] == null)
            {
                m_SymbolMarks[i] = MaterialFactory.Toon(Symbols.Marks[i], 0f, 0f);
                m_SymbolMarks[i].name = "Symbol mark " + i;
            }
            return m_SymbolMarks[i];
        }

        public Material MonoInkMaterial
        {
            get
            {
                if (m_MonoInk == null) { m_MonoInk = MaterialFactory.Unlit(Monochrome.Ink); m_MonoInk.name = "Mono ink"; }
                return m_MonoInk;
            }
        }

        public Material MonoPaperMaterial
        {
            get
            {
                if (m_MonoPaper == null) { m_MonoPaper = MaterialFactory.Unlit(Monochrome.Paper); m_MonoPaper.name = "Mono paper"; }
                return m_MonoPaper;
            }
        }

        /// <summary>Mono skin: a small sample of a colour's pattern, shown on its target tiles.</summary>
        public Material MonoChipMaterial(int color)
        {
            if (m_MonoChips == null) m_MonoChips = new Material[Monochrome.PatternCount];
            int i = (int)Monochrome.PatternOf(color);
            if (m_MonoChips[i] == null)
            {
                Material source = MonoBase;
                if (source == null) return MonoInkMaterial;
                m_MonoChips[i] = new Material(source) { name = "Mono chip " + Monochrome.PatternOf(color) };
                SetPattern(m_MonoChips[i], Monochrome.PatternOf(color), 10f, 0.9f, 0f);
            }
            return m_MonoChips[i];
        }

        static void SetPattern(Material m, MonoPattern pattern, float squaresPerCell, float topMin, float anchor)
        {
            m.SetFloat(PatternId, (float)pattern);
            m.SetFloat(SquaresId, squaresPerCell);
            m.SetFloat(TopMinId, topMin);
            m.SetFloat(AnchorId, anchor);
            m.SetColor(InkId, Monochrome.Ink);
            m.SetColor(PaperId, Monochrome.Paper);
        }

        /// <summary>
        /// Mono skin: a per-colour material draws its pattern instead of its colour (and goes back to the toon look in
        /// the other skins). <paramref name="topMin"/>: how far a face has to point up to carry the pattern; everything
        /// below it is ink, which gives every piece its dark sides and outline.
        /// </summary>
        void Pattern(Material m, bool on, int color, float squaresPerCell, float topMin, float anchor)
        {
            if (m == null) return;
            if (m_ToonShaders == null) m_ToonShaders = new Dictionary<Material, Shader>();
            Material source = MonoBase;
            if (on && source != null)
            {
                if (!m_ToonShaders.ContainsKey(m)) m_ToonShaders[m] = m.shader;
                if (m.shader != source.shader) m.shader = source.shader;
                SetPattern(m, Monochrome.PatternOf(color), squaresPerCell, topMin, anchor);
            }
            else if (source != null && m.shader == source.shader)
            {
                Shader toon;
                if (m_ToonShaders.TryGetValue(m, out toon) && toon != null) m.shader = toon;
            }
        }

        /// <summary>A material wears a skin's own colour while that skin is on, and gets its own colour back afterwards.</summary>
        void Wear(Material m, bool on, Color color)
        {
            if (m == null) return;
            if (m_OwnColors == null) m_OwnColors = new Dictionary<Material, Color>();
            Color own;
            bool worn = m_OwnColors.TryGetValue(m, out own);
            if (on)
            {
                if (!worn) m_OwnColors[m] = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                MaterialFactory.Tint(m, color);
            }
            else if (worn)
            {
                MaterialFactory.Tint(m, own);
                m_OwnColors.Remove(m);
            }
        }

        /// <summary>The small parts that do not follow a colour index: forbidden tiles and the pumps' nozzles and knobs.</summary>
        void ApplySkinWorld()
        {
            bool any = m_SymbolsOn || m_MonoOn;
            Wear(forbidden, any, m_MonoOn ? Monochrome.Ink : MaterialFactory.Hex(0x5A5F7A));
            Wear(forbiddenMark, any, m_MonoOn ? Monochrome.Paper : MaterialFactory.Hex(0xF2F3F8));
            Wear(pumpNozzle, any, m_MonoOn ? Monochrome.Ink : MaterialFactory.Hex(0x4A4F6B));
            Wear(pumpKnob, m_MonoOn, MaterialFactory.Hex(0xF3F0E8));
            Wear(target, m_MonoOn, Monochrome.Paper);

            for (int i = 0; i < m_BlobByColor.Length; i++)
            {
                Pattern(m_BlobByColor[i], m_MonoOn, i, 4f, 0.92f, 0f);    // blob: squares a quarter of a cell wide, flat top only
                Pattern(m_PumpByColor[i], m_MonoOn, i, 8f, 0.3f, 1f);     // pumps and their spare blocks: finer, and round the bulb's shoulders
                if (!m_MonoOn) continue;
                // Marks pressed into a pattern: ink with a white far edge (white with a grey edge on solid ink).
                bool ink = Monochrome.PatternOf(i) == MonoPattern.Ink;
                MaterialFactory.Tint(m_GrooveByColor[i], ink ? Monochrome.Paper : Monochrome.Ink);
                MaterialFactory.Tint(m_GrooveEdgeByColor[i], ink ? MaterialFactory.Hex(0x5A5A60) : Monochrome.Paper);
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
            if (m_WatercolorOn) return Dreamy.At(color, m_DreamShift);   // dreamy skin: its own colours, a new one every level
            if (m_SymbolsOn) return Symbols.ColorOf(color);              // symbols skin: four colours that also differ in lightness
            if (m_MonoOn) return Monochrome.GreyOf(color);                     // mono skin: the pattern does the work, this is its stand-in grey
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
            m_SymbolsOn = Skins.IsSymbols;
            m_MonoOn = Skins.IsMono && MonoBase != null;
            ApplyWatercolorWorld(m_WatercolorOn && Skins.DreamyWorld);   // board, tiles and pumps: painted, or toon (also with Dreamy world off)
            if (!m_MonoOn)   // leaving Mono: the toon shaders come back before the colours are set, so their shade tint is set too
                for (int i = 0; i < m_BlobByColor.Length; i++)
                {
                    Pattern(m_BlobByColor[i], false, i, 4f, 0.92f, 0f);
                    Pattern(m_PumpByColor[i], false, i, 8f, 0.3f, 1f);
                }
            m_FruitShift = m_FruitOn ? (Mathf.Max(0, levelIndex) / Skins.FruitEvery) % Fruits.Period : 0;
            m_DreamShift = m_WatercolorOn ? (Mathf.Max(0, levelIndex) / Skins.FruitEvery) % Dreamy.Count : 0;
            // Symbols and Mono: a new character (shape / pattern) for every colour as the levels go on, like the fruits
            Symbols.Shift = m_SymbolsOn ? (Mathf.Max(0, levelIndex) / Skins.FruitEvery) % Symbols.Count : 0;
            Monochrome.Shift = m_MonoOn ? (Mathf.Max(0, levelIndex) / Skins.FruitEvery) % Monochrome.PatternCount : 0;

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

            ApplySkinWorld();   // after the watercolor world above: it hands the toon shaders back first

            if (m_BlobBlend != null && m_BlobBlend.HasProperty("_SColor"))
            {
                shadeSum /= n;
                shadeSum.a = 1f;
                m_BlobBlend.SetColor("_SColor", shadeSum);
            }
        }
    }
}
