using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Fruit skin of the blob (Skins.Skin = Fruit). The jelly keeps its shape and rules; on top of it:
    /// - the sides wear the fruit's skin: two low layers just outside the body (rind, and the white band of a watermelon),
    /// - the top gets seeds or specks on every cell that has no face,
    /// - every face gets blush and a smile, the blueberry a moustache and a flat crown icon, the orange its stem and leaves.
    /// - watermelon: seeds scattered at random; kiwi: a pale core through the middle of the piece with seeds beside it.
    /// Everything here is built after the mesh / faces change and follows squash and stretch (children of the body).
    /// </summary>
    public partial class BlobView
    {
        Mesh m_RindMesh, m_BandMesh;
        MeshRenderer m_RindRenderer, m_BandRenderer;
        Transform m_FruitDecor;

        class FruitFace
        {
            public int fruit = -2;      // -2 = not dressed yet, -1 = no fruit
            public Transform root;
            public Transform topper;    // crown or leaves: shrinks away while a mark sits on the face's cell
            public float topperScale = 1f;
        }

        readonly Dictionary<Face, FruitFace> m_FruitFaces = new Dictionary<Face, FruitFace>();

        // ---------------------------------------------------------------- skin layers

        void FruitAfterMesh()
        {
            bool on = m_Theme != null && m_Theme.FruitSkin && m_Theme.SkinMaterials != null;
            if (!on)
            {
                if (m_RindRenderer != null) m_RindRenderer.gameObject.SetActive(false);
                if (m_BandRenderer != null) m_BandRenderer.gameObject.SetActive(false);
                return;
            }

            if (m_BandRenderer == null) m_BandRenderer = MakeLayer("Fruit band", out m_BandMesh);
            if (m_RindRenderer == null) m_RindRenderer = MakeLayer("Fruit skin", out m_RindMesh);

            // Stay below the rounded top edge, so the flesh keeps the whole top and its bevel.
            float top = Mathf.Max(0.06f, height - bevel);
            BuildLayer(m_BandMesh, top * 0.92f, 0.007f);
            BuildLayer(m_RindMesh, top * 0.58f, 0.014f);
            m_BandRenderer.sharedMaterials = m_Theme.BandMaterials;
            m_RindRenderer.sharedMaterials = m_Theme.SkinMaterials;
            m_BandRenderer.gameObject.SetActive(true);
            m_RindRenderer.gameObject.SetActive(true);

            if (m_FruitDecor != null) m_FruitDecor.localPosition = new Vector3(0f, height, 0f);
        }

        MeshRenderer MakeLayer(string name, out Mesh mesh)
        {
            var go = new GameObject(name);
            go.transform.SetParent(m_MeshRoot, false);
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            return go.AddComponent<MeshRenderer>();
        }

        /// <summary>A low copy of the body, <paramref name="grow"/> wider all round, so it shows as a stripe on the sides.</summary>
        void BuildLayer(Mesh mesh, float topY, float grow)
        {
            var s = CellMesh.Settings.Create(Mathf.Max(0f, margin - grow), cornerRadius + grow, 0f, topY, 0.02f, true);
            s.cornerSegments = 8;
            s.bevelSegments = 2;
            s.splitGroups = m_Theme.colorSeam == ColorSeam.Edge;
            s.seamMargin = Mathf.Max(0f, m_Theme.seamGap - grow);
            s.seamRadius = m_Theme.seamCorner;
            s.seamBevel = Mathf.Min(m_Theme.seamBevel, 0.02f);
            CellMesh.Build(m_Rel, s, mesh, m_RelColor, m_Theme.ColorCount);
        }

        // ---------------------------------------------------------------- seeds and faces

        void FruitAfterShape()
        {
            if (m_FruitDecor != null)
            {
                Destroy(m_FruitDecor.gameObject);
                m_FruitDecor = null;
            }

            bool on = m_Theme != null && m_Theme.FruitSkin;
            if (on)
            {
                var go = new GameObject("Fruit decor");
                m_FruitDecor = go.transform;
                m_FruitDecor.SetParent(m_MeshRoot, false);
                m_FruitDecor.localPosition = new Vector3(0f, height, 0f);

                foreach (var c in m_RelColor)
                {
                    FruitLook look;
                    if (!m_Theme.TryFruit(c.Value, out look)) continue;
                    if (FaceOn(c.Key) != null) continue;   // a face keeps its cell clear
                    DecorateCell(c.Key, look.kind, c.Value);
                }
            }

            DressFaces(on);
        }

        void DecorateCell(Vector2Int rel, FruitKind kind, int color)
        {
            Vector3 at = new Vector3(rel.x, 0.004f, rel.y);
            switch (kind)
            {
                case FruitKind.Watermelon:
                    WatermelonCell(rel, at, color);
                    break;

                case FruitKind.Kiwi:
                    KiwiCell(rel, at, color);
                    break;

                case FruitKind.Blueberry:
                    for (int k = 0; k < 2; k++)
                    {
                        float a = (Rand(rel, k) * 90f + k * 180f) * Mathf.Deg2Rad;
                        FruitParts.Prim(PrimitiveType.Cylinder, "Speck", m_FruitDecor, m_Theme.FruitPartMaterial(FruitPart.Speck),
                            at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.22f, new Vector3(0.07f, 0.004f, 0.07f));
                    }
                    break;

                default:   // orange: peel dimples
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (Rand(rel, k) * 80f + k * 120f) * Mathf.Deg2Rad;
                        FruitParts.Prim(PrimitiveType.Cylinder, "Dimple", m_FruitDecor, m_Theme.FruitPartMaterial(FruitPart.Dimple),
                            at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (0.18f + Rand(rel, k + 5) * 0.08f), new Vector3(0.05f, 0.004f, 0.05f));
                    }
                    break;
            }
        }

        static readonly Vector2Int[] s_Sides = { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        bool SameColor(Vector2Int rel, int color)
        {
            int c;
            return m_RelColor.TryGetValue(rel, out c) && c == color;
        }

        /// <summary>Watermelon: 2 to 5 seeds per cell, anywhere on it, each turned and sized its own way.</summary>
        void WatermelonCell(Vector2Int rel, Vector3 at, int color)
        {
            // Stay off the rounded rim where the piece ends; run right up to a neighbour of the same fruit.
            float x0 = SameColor(rel + Vector2Int.left, color) ? -0.46f : -0.3f, x1 = SameColor(rel + Vector2Int.right, color) ? 0.46f : 0.3f;
            float z0 = SameColor(rel + Vector2Int.down, color) ? -0.46f : -0.3f, z1 = SameColor(rel + Vector2Int.up, color) ? 0.46f : 0.3f;
            int count = 2 + Mathf.Min(3, (int)(Rand(rel, 40) * 4f));
            var placed = new List<Vector2>();
            for (int tries = 0; placed.Count < count && tries < 30; tries++)
            {
                int k = 50 + tries * 4;
                Vector2 p = new Vector2(Mathf.Lerp(x0, x1, Rand(rel, k)), Mathf.Lerp(z0, z1, Rand(rel, k + 1)));
                bool free = true;
                for (int i = 0; i < placed.Count; i++)
                    if ((placed[i] - p).sqrMagnitude < 0.16f * 0.16f) free = false;
                if (!free) continue;
                placed.Add(p);
                float size = 0.8f + Rand(rel, k + 2) * 0.45f;
                FruitParts.Prim(PrimitiveType.Sphere, "Seed", m_FruitDecor, m_Theme.FruitPartMaterial(FruitPart.Seed),
                    at + new Vector3(p.x, 0f, p.y), new Vector3(0.045f, 0.02f, 0.07f) * size, new Vector3(0f, Rand(rel, k + 3) * 360f, 0f));
            }
        }

        /// <summary>How many cells of this colour lie in one line through <paramref name="rel"/> (along x or along z).</summary>
        int Run(Vector2Int rel, Vector2Int step, int color)
        {
            int n = 1;
            for (Vector2Int p = rel + step; SameColor(p, color); p += step) n++;
            for (Vector2Int p = rel - step; SameColor(p, color); p -= step) n++;
            return n;
        }

        /// <summary>
        /// True when the kiwi's pale core runs from this cell to its neighbour. One cell wide = always (so it follows
        /// every bend, like the L-shape in the concept). In a block it only runs along the block's longer side.
        /// </summary>
        bool KiwiLink(Vector2Int rel, Vector2Int dir, int color)
        {
            Vector2Int other = rel + dir;
            if (!SameColor(other, color)) return false;
            Vector2Int side = new Vector2Int(dir.y, dir.x);
            bool inBlock = (SameColor(rel + side, color) && SameColor(other + side, color))
                        || (SameColor(rel - side, color) && SameColor(other - side, color));
            if (!inBlock) return true;
            int along = Mathf.Min(Run(rel, dir, color), Run(other, dir, color));
            int across = Mathf.Max(Run(rel, side, color), Run(other, side, color));
            return dir.x != 0 ? along >= across : along > across;
        }

        /// <summary>Kiwi: a pale core through the middle of the piece, with seeds along both sides of it.</summary>
        void KiwiCell(Vector2Int rel, Vector3 at, int color)
        {
            Material cream = m_Theme.FruitPartMaterial(FruitPart.Cream);
            const float wide = 0.2f;
            int links = 0;
            for (int d = 0; d < 4; d++)
            {
                Vector2Int dir = s_Sides[d];
                if (!KiwiLink(rel, dir, color)) continue;
                links++;
                bool toFace = FaceOn(rel + dir) != null;      // stop short of a face, with a round end
                float length = toFace ? 0.3f : 0.5f;
                Vector3 along = new Vector3(dir.x, 0f, dir.y);
                FruitParts.Prim(PrimitiveType.Cube, "Core", m_FruitDecor, cream, at + along * (length * 0.5f),
                    dir.x != 0 ? new Vector3(length, 0.004f, wide) : new Vector3(wide, 0.004f, length));
                if (toFace) FruitParts.Prim(PrimitiveType.Cylinder, "Core end", m_FruitDecor, cream, at + along * length, new Vector3(wide, 0.002f, wide));
            }
            FruitParts.Prim(PrimitiveType.Cylinder, "Core", m_FruitDecor, cream, at,
                links == 0 ? new Vector3(0.36f, 0.002f, 0.24f) : new Vector3(wide, 0.002f, wide));

            for (int k = 0; k < 4; k++)
            {
                Vector3 p = new Vector3((k % 2 == 0 ? -0.29f : 0.29f) + (Rand(rel, 20 + k) - 0.5f) * 0.07f, 0.002f,
                                        (k < 2 ? -0.29f : 0.29f) + (Rand(rel, 30 + k) - 0.5f) * 0.07f);
                Seed(at + p, p.normalized, FruitPart.KiwiSeed, new Vector3(0.034f, 0.018f, 0.062f));
            }
        }

        /// <summary>A flat drop lying on the top, its long side pointing out from the middle of the cell.</summary>
        void Seed(Vector3 at, Vector3 dir, FruitPart part, Vector3 size)
        {
            FruitParts.Prim(PrimitiveType.Sphere, "Seed", m_FruitDecor, m_Theme.FruitPartMaterial(part), at, size,
                new Vector3(0f, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f));
        }

        /// <summary>Repeatable 0..1 noise per cell, so seeds stay put while the blob walks and grows.</summary>
        static float Rand(Vector2Int c, int k)
        {
            unchecked
            {
                int h = c.x * 73856093 ^ c.y * 19349663 ^ (k + 1) * 83492791;
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return (h & 0xFFFF) / 65535f;
            }
        }

        void DressFaces(bool on)
        {
            for (int i = 0; i < m_Faces.Count; i++)
            {
                Face face = m_Faces[i];
                FruitFace ff;
                if (!m_FruitFaces.TryGetValue(face, out ff))
                {
                    ff = new FruitFace();
                    m_FruitFaces[face] = ff;
                }

                int fruit = on && face.root.gameObject.activeSelf ? m_Theme.FruitIndexOf(face.color) : -1;
                if (fruit == ff.fruit) continue;
                ff.fruit = fruit;
                if (ff.root != null) Destroy(ff.root.gameObject);
                ff.root = null;
                ff.topper = null;
                if (fruit < 0) continue;

                FruitKind kind = Fruits.All[fruit].kind;
                var go = new GameObject("Fruit face");
                ff.root = go.transform;
                ff.root.SetParent(face.root, false);

                // The face root sits 0.012 under the top surface.
                Material blush = m_Theme.FruitPartMaterial(FruitPart.Blush);
                FruitParts.Prim(PrimitiveType.Sphere, "Blush", ff.root, blush, new Vector3(-0.27f, 0.014f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));
                FruitParts.Prim(PrimitiveType.Sphere, "Blush", ff.root, blush, new Vector3(0.27f, 0.014f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));

                // Mouth: a little smile under the eyes (the blueberry wears its moustache there instead).
                if (kind != FruitKind.Blueberry)
                    FruitShapes.Smile("Mouth", ff.root, m_Theme.eye, new Vector3(0f, 0.016f, -0.155f), 0.11f, 0.028f);

                if (kind == FruitKind.Blueberry)
                {
                    Material tache = m_Theme.FruitPartMaterial(FruitPart.Moustache);
                    FruitParts.Prim(PrimitiveType.Sphere, "Moustache", ff.root, tache, new Vector3(-0.065f, 0.018f, -0.12f), new Vector3(0.13f, 0.014f, 0.055f), new Vector3(0f, -16f, 0f));
                    FruitParts.Prim(PrimitiveType.Sphere, "Moustache", ff.root, tache, new Vector3(0.065f, 0.018f, -0.12f), new Vector3(0.13f, 0.014f, 0.055f), new Vector3(0f, 16f, 0f));
                }

                if (kind == FruitKind.Blueberry || kind == FruitKind.Orange)
                {
                    var top = new GameObject("Topper");
                    ff.topper = top.transform;
                    ff.topper.SetParent(ff.root, false);
                    ff.topper.localPosition = new Vector3(0f, 0.012f, 0.25f);
                    if (kind == FruitKind.Blueberry) FruitShapes.Crown(ff.topper, m_Theme, new Vector3(0f, 0.004f, -0.05f), 0.32f);   // flat icon, no leaf
                    else FruitParts.OrangeTop(ff.topper, m_Theme, Vector3.zero, 1.3f);
                    ff.topperScale = 1f;
                }
            }
        }

        void FruitUpdateFace(Face face, float dt)
        {
            FruitFace ff;
            if (!m_FruitFaces.TryGetValue(face, out ff) || ff.topper == null) return;
            ff.topperScale = Mathf.Lerp(ff.topperScale, face.hasBadge ? 0f : 1f, 1f - Mathf.Exp(-14f * dt));
            ff.topper.localScale = Vector3.one * ff.topperScale;
        }

        void FruitOnDestroy()
        {
            if (m_RindMesh != null) Destroy(m_RindMesh);
            if (m_BandMesh != null) Destroy(m_BandMesh);
        }
    }
}
