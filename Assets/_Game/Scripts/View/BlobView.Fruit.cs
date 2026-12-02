using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Fruit skin of the blob (Skins.Skin = Fruit). The jelly keeps its shape and rules; on top of it:
    /// - the sides wear the fruit's skin: two low layers just outside the body (rind, and the white band of a watermelon),
    /// - the top gets seeds or specks on every cell that has no face,
    /// - every face gets blush, the blueberry a moustache and its crown, the orange its stem and leaves.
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
                    DecorateCell(c.Key, look.kind);
                }
            }

            DressFaces(on);
        }

        void DecorateCell(Vector2Int rel, FruitKind kind)
        {
            Vector3 at = new Vector3(rel.x, 0.004f, rel.y);
            switch (kind)
            {
                case FruitKind.Watermelon:
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (Rand(rel, k) * 70f + k * 120f) * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Seed(at + dir * (0.2f + Rand(rel, k + 7) * 0.06f), dir, FruitPart.Seed, new Vector3(0.05f, 0.02f, 0.075f));
                    }
                    break;

                case FruitKind.Kiwi:
                    float turn = Rand(rel, 3) * 60f;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = (turn + k * 60f) * Mathf.Deg2Rad;
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        Seed(at + dir * 0.23f, dir, FruitPart.KiwiSeed, new Vector3(0.032f, 0.018f, 0.06f));
                    }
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
                    if (kind == FruitKind.Blueberry) FruitParts.BlueberryTop(ff.topper, m_Theme, Vector3.zero, 1.3f);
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
