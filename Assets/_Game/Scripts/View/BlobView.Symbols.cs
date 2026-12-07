using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// The blob in the Symbols skin and in the Mono skin.
    /// Symbols (Skins.Skin = Symbols, for colour-blind players): every cell wears its colour's shape, tone on tone,
    /// so a colour can be told by shape alone. A cell with a mark keeps a small shape in its corner; a face keeps a
    /// little one above its eyes, with blush and a smile.
    /// Mono (Skins.Skin = Mono): the patterns are drawn by the blob's materials (GameTheme.Skins.cs); here every
    /// face on a pattern gets a white patch with an ink rim, so its eyes stay readable.
    /// </summary>
    public partial class BlobView
    {
        Transform m_SkinDecor;
        readonly List<Mesh> m_SkinMeshes = new List<Mesh>();
        readonly HashSet<Vector2Int> m_SkinMarked = new HashSet<Vector2Int>();

        class SkinFace
        {
            public int look = -2;       // -2 = not dressed yet, -1 = plain
            public Transform root;
            public Transform topper;    // the small shape above the eyes: shrinks away while a mark sits on the face's cell
            public float topperScale = 1f;
        }

        readonly Dictionary<Face, SkinFace> m_SkinFaces = new Dictionary<Face, SkinFace>();

        Transform m_MonoPlates;
        string m_MonoPlateKey = "";

        const float SymbolSize = 0.19f;         // half the size of a shape on a free cell
        const float SymbolCornerSize = 0.075f;  // ... and in the corner of a marked cell

        void SkinAfterShape()
        {
            BuildSymbols();
            DressSkinFaces();
        }

        void SkinAfterMesh()
        {
            if (m_SkinDecor != null) m_SkinDecor.localPosition = new Vector3(0f, height, 0f);
            if (m_MonoPlates != null) m_MonoPlates.localPosition = new Vector3(0f, height, 0f);
        }

        /// <summary>Marks changed: the shapes under them move to the corner (and come back when the mark goes).</summary>
        void SkinAfterBadges(List<BadgeInfo> infos)
        {
            if (m_Theme != null && m_Theme.MonoSkin) MonoPlates(infos);
            if (m_Theme == null || !m_Theme.SymbolsSkin) return;
            bool changed = false;
            var now = new HashSet<Vector2Int>();
            for (int i = 0; i < infos.Count; i++)
                if (infos[i].status != CellStatus.Plain) now.Add(infos[i].cell - m_Head);
            if (now.Count != m_SkinMarked.Count) changed = true;
            else foreach (var c in now) if (!m_SkinMarked.Contains(c)) { changed = true; break; }
            if (!changed) return;
            m_SkinMarked.Clear();
            foreach (var c in now) m_SkinMarked.Add(c);
            BuildSymbols();
        }

        /// <summary>
        /// Mono skin: a mark pressed into a busy pattern would be lost, so on checker, stripes and dots it sits on a
        /// small white plate with an ink rim (like the patch behind a face).
        /// </summary>
        void MonoPlates(List<BadgeInfo> infos)
        {
            var key = new System.Text.StringBuilder();
            for (int i = 0; i < infos.Count; i++)
            {
                if (infos[i].status == CellStatus.Plain) continue;
                MonoPattern p = Monochrome.PatternOf(infos[i].cellColor);
                if (p == MonoPattern.Ink || p == MonoPattern.Paper) continue;
                Vector2Int rel = infos[i].cell - m_Head;
                key.Append(rel.x).Append(',').Append(rel.y).Append(FaceOn(rel) != null ? 'f' : 'c').Append(';');
            }
            string now = key.ToString();
            if (now == m_MonoPlateKey && (m_MonoPlates != null || now.Length == 0)) return;
            m_MonoPlateKey = now;
            if (m_MonoPlates != null) Destroy(m_MonoPlates.gameObject);
            m_MonoPlates = null;
            if (now.Length == 0) return;

            var go = new GameObject("Mark plates");
            m_MonoPlates = go.transform;
            m_MonoPlates.SetParent(m_MeshRoot, false);
            m_MonoPlates.localPosition = new Vector3(0f, height, 0f);
            for (int i = 0; i < infos.Count; i++)
            {
                if (infos[i].status == CellStatus.Plain) continue;
                MonoPattern p = Monochrome.PatternOf(infos[i].cellColor);
                if (p == MonoPattern.Ink || p == MonoPattern.Paper) continue;
                Vector2Int rel = infos[i].cell - m_Head;
                bool onFace = FaceOn(rel) != null;   // the mark is smaller there and sits above the eyes
                float r = onFace ? 0.17f : 0.27f;
                Vector3 at = new Vector3(rel.x, 0f, rel.y + (onFace ? 0.2f : 0f));
                SkinShapes.Oval("Plate rim", m_MonoPlates, m_Theme.MonoInkMaterial, at + Vector3.up * 0.0015f, r + 0.035f, r + 0.035f);
                SkinShapes.Oval("Plate", m_MonoPlates, m_Theme.MonoPaperMaterial, at + Vector3.up * 0.0025f, r, r);
            }
        }

        void BuildSymbols()
        {
            if (m_SkinDecor != null)
            {
                Destroy(m_SkinDecor.gameObject);
                m_SkinDecor = null;
            }
            DestroySkinMeshes();
            if (m_Theme == null || !m_Theme.SymbolsSkin) return;

            var go = new GameObject("Symbols");
            m_SkinDecor = go.transform;
            m_SkinDecor.SetParent(m_MeshRoot, false);
            m_SkinDecor.localPosition = new Vector3(0f, height, 0f);

            var flat = new FlatBatch();
            foreach (var c in m_RelColor)
            {
                if (FaceOn(c.Key) != null) continue;   // the face wears its own little shape
                Material mark = m_Theme.SymbolMarkMaterial(c.Value);
                SymbolKind kind = Symbols.KindOf(c.Value);
                if (m_SkinMarked.Contains(c.Key))
                    SkinShapes.Add(flat, mark, kind, new Vector2(c.Key.x - 0.25f, c.Key.y + 0.25f), SymbolCornerSize, 0.004f);
                else
                    SkinShapes.Add(flat, mark, kind, new Vector2(c.Key.x, c.Key.y), SymbolSize, 0.004f);
            }
            flat.Build(m_SkinDecor, m_SkinMeshes);
        }

        void DressSkinFaces()
        {
            bool symbols = m_Theme != null && m_Theme.SymbolsSkin;
            bool mono = m_Theme != null && m_Theme.MonoSkin;
            for (int i = 0; i < m_Faces.Count; i++)
            {
                Face face = m_Faces[i];
                SkinFace sf;
                if (!m_SkinFaces.TryGetValue(face, out sf))
                {
                    sf = new SkinFace();
                    m_SkinFaces[face] = sf;
                }

                int look = -1;
                if (face.root.gameObject.activeSelf)
                {
                    if (symbols) look = (int)Symbols.KindOf(face.color);
                    else if (mono) look = 100 + (int)Monochrome.PatternOf(face.color);
                }
                if (look == sf.look) continue;
                sf.look = look;
                if (sf.root != null) Destroy(sf.root.gameObject);
                sf.root = null;
                sf.topper = null;
                if (look < 0) continue;

                var go = new GameObject(symbols ? "Symbol face" : "Mono face");
                sf.root = go.transform;
                sf.root.SetParent(face.root, false);

                // The face root sits 0.012 under the top surface.
                if (symbols)
                {
                    Material blush = m_Theme.FruitPartMaterial(FruitPart.Blush);
                    FruitParts.Prim(PrimitiveType.Sphere, "Blush", sf.root, blush, new Vector3(-0.27f, 0.014f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));
                    FruitParts.Prim(PrimitiveType.Sphere, "Blush", sf.root, blush, new Vector3(0.27f, 0.014f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));
                    FruitShapes.Smile("Mouth", sf.root, m_Theme.eye, new Vector3(0f, 0.016f, -0.155f), 0.11f, 0.028f);

                    var top = new GameObject("Topper");
                    sf.topper = top.transform;
                    sf.topper.SetParent(sf.root, false);
                    sf.topper.localPosition = new Vector3(0f, 0.012f, 0.25f);
                    SkinShapes.Place("Shape", sf.topper, m_Theme.SymbolMarkMaterial(face.color), Symbols.KindOf(face.color), new Vector3(0f, 0.004f, 0f), 0.085f);
                    sf.topperScale = 1f;
                }
                else
                {
                    if (Monochrome.PatternOf(face.color) != MonoPattern.Paper)
                    {
                        // A white patch with an ink rim, like a mask: eyes and smile stay readable on any pattern.
                        SkinShapes.Oval("Patch rim", sf.root, m_Theme.MonoInkMaterial, new Vector3(0f, 0.0135f, -0.045f), 0.335f, 0.235f);
                        SkinShapes.Oval("Patch", sf.root, m_Theme.MonoPaperMaterial, new Vector3(0f, 0.015f, -0.045f), 0.3f, 0.2f);
                    }
                    FruitShapes.Smile("Mouth", sf.root, m_Theme.eye, new Vector3(0f, 0.0165f, -0.155f), 0.11f, 0.028f);
                }
            }
        }

        void SkinUpdateFace(Face face, float dt)
        {
            SkinFace sf;
            if (!m_SkinFaces.TryGetValue(face, out sf) || sf.topper == null) return;
            sf.topperScale = Mathf.Lerp(sf.topperScale, face.hasBadge ? 0f : 1f, 1f - Mathf.Exp(-14f * dt));
            sf.topper.localScale = Vector3.one * sf.topperScale;
        }

        void DestroySkinMeshes()
        {
            for (int i = 0; i < m_SkinMeshes.Count; i++)
                if (m_SkinMeshes[i] != null) Destroy(m_SkinMeshes[i]);
            m_SkinMeshes.Clear();
        }

        void SkinOnDestroy()
        {
            DestroySkinMeshes();
        }
    }

    /// <summary>Symbols skin: the body lying on the floor keeps its shapes too, so its colours can still be told apart.</summary>
    public partial class PiecesView
    {
        Transform m_LooseSymbols;
        readonly List<Mesh> m_LooseSymbolMeshes = new List<Mesh>();

        void SkinLoose(Dictionary<Vector2Int, int> loose)
        {
            if (m_LooseSymbols != null)
            {
                Destroy(m_LooseSymbols.gameObject);
                m_LooseSymbols = null;
            }
            SkinLooseDestroy();
            if (loose == null || m_Theme == null || !m_Theme.SymbolsSkin || m_Loose == null) return;

            var go = new GameObject("Symbols");
            m_LooseSymbols = go.transform;
            m_LooseSymbols.SetParent(m_Loose, false);
            m_LooseSymbols.localPosition = new Vector3(0f, m_Theme.blobHeight * 0.7f, 0f);
            var flat = new FlatBatch();
            foreach (var c in loose)
                SkinShapes.Add(flat, m_Theme.SymbolMarkMaterial(c.Value), Symbols.KindOf(c.Value), new Vector2(c.Key.x, c.Key.y), 0.17f, 0.004f);
            flat.Build(m_LooseSymbols, m_LooseSymbolMeshes);
        }

        void SkinLooseDestroy()
        {
            for (int i = 0; i < m_LooseSymbolMeshes.Count; i++)
                if (m_LooseSymbolMeshes[i] != null) Destroy(m_LooseSymbolMeshes[i]);
            m_LooseSymbolMeshes.Clear();
        }
    }
}
