using System;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>How the blob, its pumps and its colours are dressed.</summary>
    public enum SkinKind { Classic, Fruit, Watercolor }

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

    public enum FruitKind { Watermelon, Kiwi, Blueberry, Orange, Banana, Cherry, Apricot }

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
        /// <summary>Every fruit, indexed by <see cref="Slots"/>. Banana, cherry and apricot joined on 2026-12-03 (canvas artboard "New fruits").</summary>
        public static readonly FruitLook[] All =
        {
            new FruitLook(FruitKind.Watermelon, 0xFF6B6B, 0x4FA53A, 0xE9F5CF),
            new FruitLook(FruitKind.Kiwi,       0x86CF55, 0x8A5A34, 0x8A5A34),
            new FruitLook(FruitKind.Blueberry,  0x5960D8, 0x2E2F8A, 0x2E2F8A),
            new FruitLook(FruitKind.Orange,     0xFF9B2B, 0xE8780C, 0xE8780C),
            new FruitLook(FruitKind.Banana,     0xFFD84D, 0xD9A514, 0xD9A514),
            new FruitLook(FruitKind.Cherry,     0xB3102B, 0x6A0C1E, 0x6A0C1E),   // darker than the concept's #D7263D: the blob's lighting lifts it, and it must stay well apart from watermelon
            new FruitLook(FruitKind.Apricot,    0xFFAE62, 0xE9783F, 0xE9783F),   // deeper than the concept's #FFC88A: the blob's lighting washed that out to cream
        };

        /// <summary>
        /// The rotation, as slots of look-alike fruits. Cherry is close to watermelon and apricot close to orange,
        /// so each pair shares a slot and the two take turns: they are never on the board in the same level.
        /// Step s gives colour c the slot (c + s) % 5, and in that slot the fruit of pass (c + s) / 5.
        /// Step 0 is the original line-up: colour 0 watermelon, 1 kiwi, 2 blueberry, 3 orange.
        /// </summary>
        public static readonly int[][] Slots =
        {
            new[] { 0, 5 },   // watermelon / cherry
            new[] { 1 },      // kiwi
            new[] { 2 },      // blueberry
            new[] { 3 },      // orange (apricot, index 6, is out of the rotation for now: owner 2026-12-03; put it back as { 3, 6 })
            new[] { 4 },      // banana
        };

        /// <summary>Steps before the rotation repeats (5 slots, pairs take turns).</summary>
        public const int Period = 10;

        public static int Count { get { return All.Length; } }

        public static FruitLook Of(FruitKind kind)
        {
            for (int i = 0; i < All.Length; i++)
                if (All[i].kind == kind) return All[i];
            return All[0];
        }

        /// <summary>The fruit (index into <see cref="All"/>) worn by a colour at a rotation step, or -1 past the last slot.</summary>
        public static int At(int color, int step)
        {
            if (color < 0 || color >= Slots.Length) return -1;
            int s = color + Mathf.Max(0, step);
            int[] slot = Slots[s % Slots.Length];
            return slot[(s / Slots.Length) % slot.Length];
        }
    }

    /// <summary>
    /// The colours of the dreamy (watercolor) skin. Like the fruits they move on by one every
    /// <see cref="Skins.FruitEvery"/> levels: at step s colour c wears <c>Colors[(c + s) % Count]</c>, so a one-colour
    /// level is crimson, then green, violet, amber, azure, and crimson again. Neighbours in the list are far apart in
    /// hue, so the two to four colours of one level never look alike. Each colour stays in its own family on the
    /// blob (deeper and rosier splashes of itself, see the Watercolor Wash shader).
    /// </summary>
    public static class Dreamy
    {
        public static readonly Color[] Colors =
        {
            MaterialFactory.Hex(0xE8404F),   // crimson
            MaterialFactory.Hex(0x58B947),   // leaf green
            MaterialFactory.Hex(0x8D5CE0),   // violet
            MaterialFactory.Hex(0xF6A21E),   // amber
            MaterialFactory.Hex(0x2E9FE6),   // azure
        };

        public static int Count { get { return Colors.Length; } }

        public static Color At(int color, int step)
        {
            return Colors[(Mathf.Max(0, color) + Mathf.Max(0, step)) % Colors.Length];
        }
    }

    /// <summary>
    /// The player's look settings, saved on the device. Change them in the level overview
    /// (Skin / New fruit every / Targets) or in Tools > Expand Puzzle > Skin.
    /// </summary>
    public static class Skins
    {
        const string SkinKey = "ExpandPuzzle.Skin2";   // "2": Fruit became the default (owner's pick 2026-12-03)
        const string EveryKey = "ExpandPuzzle.Skin.FruitEvery2";   // "2": every level became the default (owner's pick 2026-12-03)
        const string DreamyWorldKey = "ExpandPuzzle.Skin.DreamyWorld2";   // "2": the normal world became the default (owner 2026-12-06)
        const string TargetKey = "ExpandPuzzle.Skin.Targets2";   // "2": Ghost became the default (owner's pick 2026-12-02)

        /// <summary>Choices offered for "New fruit every N levels".</summary>
        public static readonly int[] EveryChoices = { 1, 3, 5, 10, 20 };
        /// <summary>A new fruit every level (owner's pick 2026-12-03). With 1, Base level 9 (index 8, step 8) shows colour 1, its green chain, as banana.</summary>
        public const int DefaultEvery = 1;

        /// <summary>Raised after any setting changed.</summary>
        public static event Action Changed;

        public static SkinKind Skin
        {
            get { return (SkinKind)Mathf.Clamp(PlayerPrefs.GetInt(SkinKey, (int)SkinKind.Fruit), 0, 2); }
            set { PlayerPrefs.SetInt(SkinKey, (int)value); Save(); }
        }

        public static bool IsFruit { get { return Skin == SkinKind.Fruit; } }

        /// <summary>Flat painted blob with frayed edges, colours running into each other, sparkles and a glow (BlobView.Watercolor.cs).</summary>
        public static bool IsWatercolor { get { return Skin == SkinKind.Watercolor; } }

        /// <summary>
        /// Dreamy skin only: true = board, tiles and pumps are painted too (sky-wash board, soft clouds, painted pumps);
        /// false = the dreamy blob on the normal board with the normal toon pumps (they still wear the dreamy colours).
        /// A testing switch in the DEBUG panel and in Tools > Expand Puzzle > Skin. Default off: the normal world (owner's pick 2026-12-06).
        /// </summary>
        public static bool DreamyWorld
        {
            get { return PlayerPrefs.GetInt(DreamyWorldKey, 0) != 0; }
            set { PlayerPrefs.SetInt(DreamyWorldKey, value ? 1 : 0); Save(); }
        }

        /// <summary>The dreamy skin with its painted world (board, tiles, pumps) on.</summary>
        public static bool IsDreamyWorld { get { return IsWatercolor && DreamyWorld; } }

        public static string SkinLabel(SkinKind kind)
        {
            switch (kind)
            {
                case SkinKind.Fruit: return "FRUIT";
                case SkinKind.Watercolor: return "DREAMY";
                default: return "CLASSIC";
            }
        }

        /// <summary>Every this many levels the fruits (and the dreamy skin's colours) move on by one (colour 0 becomes the next fruit, and so on).</summary>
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

        public static void NextSkin() { Skin = (SkinKind)(((int)Skin + 1) % 3); }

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

        /// <summary>A cylinder from <paramref name="a"/> to <paramref name="b"/>.</summary>
        public static Transform Rod(string name, Transform parent, Material material, Vector3 a, Vector3 b, float thick)
        {
            Vector3 d = b - a;
            Transform t = Prim(PrimitiveType.Cylinder, name, parent, material, (a + b) * 0.5f, new Vector3(thick, d.magnitude * 0.5f, thick));
            t.localRotation = Quaternion.FromToRotation(Vector3.up, d);
            return t;
        }

        /// <summary>The banana's stubby green stem with its dark tip.</summary>
        public static void BananaTop(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Vector3 tip = at + new Vector3(0.035f, 0.12f, 0.055f) * size;
            Rod("Stem", parent, theme.FruitPartMaterial(FruitPart.BananaStem), at - Vector3.up * 0.01f, tip, 0.075f * size);
            Prim(PrimitiveType.Sphere, "Tip", parent, theme.FruitPartMaterial(FruitPart.BananaTip), tip, new Vector3(0.078f, 0.05f, 0.078f) * size);
        }

        /// <summary>The apricot's short stem with one small leaf (never two, so it is not the orange).</summary>
        public static void ApricotTop(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Stem(parent, theme, at, size);
            Leaf(parent, theme, at + Vector3.up * 0.05f * size, -25f, size * 0.95f, true);
        }

        /// <summary>
        /// The cherry's long thin stem and leaf. With <paramref name="twin"/> (base of a second cherry) a second
        /// stem rises from there and both meet under one leaf, like the 2 x 1 piece in the concept.
        /// </summary>
        public static void CherryTop(Transform parent, GameTheme theme, Vector3 at, float size, Vector3? twin)
        {
            Material stem = theme.FruitPartMaterial(FruitPart.CherryStem);
            Vector3 apex = twin.HasValue
                ? (at + twin.Value) * 0.5f + new Vector3(0f, 0.3f, 0.32f) * size     // leans up the screen, so it reads from the game camera
                : at + new Vector3(0.08f, 0.28f, 0.22f) * size;
            CherryStem(parent, theme, stem, at, apex, size);
            if (twin.HasValue) CherryStem(parent, theme, stem, twin.Value, apex, size);
            Leaf(parent, theme, apex, 25f, size * 1.05f, true);
        }

        static void CherryStem(Transform parent, GameTheme theme, Material stem, Vector3 from, Vector3 apex, float size)
        {
            // Rises steeply, then leans over to the apex.
            Vector3 bend = new Vector3(Mathf.Lerp(from.x, apex.x, 0.2f), Mathf.Lerp(from.y, apex.y, 0.62f), Mathf.Lerp(from.z, apex.z, 0.2f));
            float thick = 0.028f * size;
            Prim(PrimitiveType.Cylinder, "Dimple", parent, theme.FruitPartMaterial(FruitPart.CherryDimple), from, new Vector3(0.11f, 0.002f, 0.06f) * size);
            Rod("Stem", parent, stem, from, bend, thick);
            Rod("Stem", parent, stem, bend, apex, thick);
            Prim(PrimitiveType.Sphere, "Stem joint", parent, stem, bend, Vector3.one * thick);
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
