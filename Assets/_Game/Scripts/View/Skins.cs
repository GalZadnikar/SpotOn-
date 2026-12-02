using System;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>How the blob, its pumps and its colours are dressed.</summary>
    public enum SkinKind { Classic, Fruit }

    /// <summary>How a target tile shows that a piece has to cover it.</summary>
    public enum TargetStyle
    {
        /// <summary>Cream tile with a coloured dot (the original look).</summary>
        Default,
        /// <summary>A sunken pit in the colour it wants, like a mould waiting for its piece.</summary>
        Socket,
        /// <summary>Pale tile with a dashed outline of the piece and a happy face. The owner's pick, and the default.</summary>
        Ghost
    }

    public enum FruitKind { Watermelon, Kiwi, Blueberry, Orange }

    /// <summary>The colours of one fruit. Flesh = top of the piece, skin = its sides, band = a stripe between them.</summary>
    public struct FruitLook
    {
        public FruitKind kind;
        public Color flesh;
        public Color skin;
        public Color band;

        public FruitLook(FruitKind kind, int flesh, int skin, int band)
        {
            this.kind = kind;
            this.flesh = MaterialFactory.Hex(flesh);
            this.skin = MaterialFactory.Hex(skin);
            this.band = MaterialFactory.Hex(band);
        }
    }

    public static class Fruits
    {
        /// <summary>
        /// In colour order: colour 0 (coral) is a watermelon, 1 (green) a kiwi, 2 (purple) a blueberry, 3 (orange) an orange.
        /// Every few levels the whole list turns by one, so the same colour becomes another fruit.
        /// </summary>
        public static readonly FruitLook[] All =
        {
            new FruitLook(FruitKind.Watermelon, 0xFF6B6B, 0x4FA53A, 0xE9F5CF),
            new FruitLook(FruitKind.Kiwi,       0x86CF55, 0x8A5A34, 0x8A5A34),
            new FruitLook(FruitKind.Blueberry,  0x5960D8, 0x2E2F8A, 0x2E2F8A),
            new FruitLook(FruitKind.Orange,     0xFF9B2B, 0xE8780C, 0xE8780C),
        };

        public static int Count { get { return All.Length; } }
    }

    /// <summary>
    /// The player's look settings, saved on the device. Change them in the level overview
    /// (Skin / New fruit every / Targets) or in Tools > Expand Puzzle > Skin.
    /// </summary>
    public static class Skins
    {
        const string SkinKey = "ExpandPuzzle.Skin";
        const string EveryKey = "ExpandPuzzle.Skin.FruitEvery";
        const string TargetKey = "ExpandPuzzle.Skin.Targets2";   // "2": Ghost became the default (owner's pick 2026-12-02)

        /// <summary>Choices offered for "New fruit every N levels".</summary>
        public static readonly int[] EveryChoices = { 1, 3, 5, 10, 20 };
        public const int DefaultEvery = 5;

        /// <summary>Raised after any setting changed.</summary>
        public static event Action Changed;

        public static SkinKind Skin
        {
            get { return (SkinKind)Mathf.Clamp(PlayerPrefs.GetInt(SkinKey, (int)SkinKind.Classic), 0, 1); }
            set { PlayerPrefs.SetInt(SkinKey, (int)value); Save(); }
        }

        public static bool IsFruit { get { return Skin == SkinKind.Fruit; } }

        /// <summary>Every this many levels the fruits move on by one (colour 0 becomes the next fruit, and so on).</summary>
        public static int FruitEvery
        {
            get { return Mathf.Max(1, PlayerPrefs.GetInt(EveryKey, DefaultEvery)); }
            set { PlayerPrefs.SetInt(EveryKey, Mathf.Max(1, value)); Save(); }
        }

        public static TargetStyle Targets
        {
            get { return (TargetStyle)Mathf.Clamp(PlayerPrefs.GetInt(TargetKey, (int)TargetStyle.Ghost), 0, 2); }
            set { PlayerPrefs.SetInt(TargetKey, (int)value); Save(); }
        }

        public static void NextSkin() { Skin = Skin == SkinKind.Classic ? SkinKind.Fruit : SkinKind.Classic; }

        public static void NextTargets() { Targets = (TargetStyle)(((int)Targets + 1) % 3); }

        public static void NextEvery()
        {
            int now = FruitEvery;
            for (int i = 0; i < EveryChoices.Length; i++)
                if (EveryChoices[i] > now) { FruitEvery = EveryChoices[i]; return; }
            FruitEvery = EveryChoices[0];
        }

        public static string TargetsLabel(TargetStyle style)
        {
            switch (style)
            {
                case TargetStyle.Socket: return "SOCKET";
                case TargetStyle.Ghost: return "GHOST";
                default: return "DEFAULT";
            }
        }

        static void Save()
        {
            PlayerPrefs.Save();
            if (Changed != null) Changed();
        }
    }

    /// <summary>Small decorations shared by the fruit blob and the fruit pumps: seeds, leaves, the blueberry crown.</summary>
    public static class FruitParts
    {
        public static Transform Prim(PrimitiveType type, string name, Transform parent, Material material,
            Vector3 position, Vector3 scale, Vector3 euler)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            BoardView.StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        public static Transform Prim(PrimitiveType type, string name, Transform parent, Material material, Vector3 position, Vector3 scale)
        {
            return Prim(type, name, parent, material, position, scale, Vector3.zero);
        }

        /// <summary>A leaf on a short stem, pointing along <paramref name="yaw"/> (0 = +x), its tip lifted a little.</summary>
        public static void Leaf(Transform parent, GameTheme theme, Vector3 at, float yaw, float size, bool light)
        {
            Vector3 along = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Prim(PrimitiveType.Sphere, "Leaf", parent, theme.FruitPartMaterial(light ? FruitPart.LeafLight : FruitPart.Leaf),
                at + along * 0.085f * size + Vector3.up * 0.045f * size,
                new Vector3(0.17f, 0.028f, 0.08f) * size, new Vector3(0f, yaw, 18f));
        }

        public static void Stem(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Prim(PrimitiveType.Cylinder, "Stem", parent, theme.FruitPartMaterial(FruitPart.Stem),
                at + Vector3.up * 0.03f * size, new Vector3(0.03f, 0.035f, 0.03f) * size);
        }

        /// <summary>The orange's stem with two leaves.</summary>
        public static void OrangeTop(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Stem(parent, theme, at, size);
            Leaf(parent, theme, at + Vector3.up * 0.05f * size, 200f, size, false);
            Leaf(parent, theme, at + Vector3.up * 0.05f * size, -20f, size * 1.1f, true);
        }

        /// <summary>The blueberry's dark five-point crown in 3D (on the pump bulb; the blob wears the flat icon, FruitShapes.Crown).</summary>
        public static void BlueberryTop(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Material crown = theme.FruitPartMaterial(FruitPart.Crown);
            Prim(PrimitiveType.Cylinder, "Crown", parent, crown, at + Vector3.up * 0.008f * size, new Vector3(0.17f, 0.012f, 0.17f) * size);
            for (int k = 0; k < 5; k++)
            {
                float a = k * 72f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Prim(PrimitiveType.Sphere, "Sepal", parent, crown,
                    at + (dir * 0.07f + Vector3.up * 0.03f) * size, new Vector3(0.05f, 0.075f, 0.05f) * size,
                    new Vector3(dir.z * 28f, 0f, -dir.x * 28f));
            }
        }
    }
}
