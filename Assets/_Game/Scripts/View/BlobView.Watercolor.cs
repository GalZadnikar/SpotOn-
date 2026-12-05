using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Watercolor skin of the blob (Skins.Skin = Watercolor), in two parts like the reference (Dream of Pixels):
    /// the jelly body is hidden and a stack of flat quads is drawn in its place with the "ExpandPuzzle/Watercolor Wash" shader.
    /// The top quad is the paint; the quads under it, down to the floor, are the same frayed paint dimmed a bit, so the
    /// piece has soft dark sides from whichever way the camera looks. The quad's texture holds the cells' colours run
    /// into each other (rgb) and a soft coverage of the shape (a, 0.5 on the outline); the shader frays the outline,
    /// mottles the paint and adds grid, sparkles, an under-wash and a glow. Rules, faces and marks are untouched.
    /// </summary>
    public partial class BlobView
    {
        /// <summary>Height of the block under the paint. Faces and marks sit on the paint.</summary>
        public const float WatercolorHeight = 0.55f;
        public const float WatercolorCorner = 0.1f;
        public const float WatercolorBevel = 0.04f;
        const int WashSideLayers = 6;       // dimmed layers under the paint; together they read as the piece's sides
        const float WashFloor = 0.03f;      // height of the lowest layer

        const int WashPad = 1;              // empty cells round the shape, room for the frayed edge and the glow
        const float WashFeather = 0.42f;    // cells from the outline to where the coverage reaches 0 (or 1)
        const float WashOverfill = 0f;      // the paint's outline against the edge of its cells (> 0 = runs over it)
        const float WashBleed = 0.55f;      // how far a colour runs into its neighbours (cells, sigma)

        MeshRenderer m_WashRenderer;
        Mesh m_WashMesh;
        Material m_WashMaterial;
        Texture2D m_WashTex;
        Color32[] m_WashPixels;
        float m_WashGlow, m_WashGlowShown = -1f;
        readonly Dictionary<Vector2Int, Color> m_WashColor = new Dictionary<Vector2Int, Color>();

        static readonly int WashCellsId = Shader.PropertyToID("_Cells");
        static readonly int WashGlowId = Shader.PropertyToID("_Glow");
        static readonly int WashMainTexId = Shader.PropertyToID("_MainTex");

        bool WatercolorOn { get { return m_Theme != null && m_Theme.WatercolorSkin && m_Theme.WashMaterial != null; } }

        /// <summary>Called at the end of <see cref="BuildMesh"/>: swaps the body for the painted quad, or back.</summary>
        void WatercolorAfterMesh(Vector2Int min, Vector2Int max)
        {
            bool on = WatercolorOn;
            m_Renderer.enabled = !on;
            if (!on)
            {
                if (m_WashRenderer != null) m_WashRenderer.gameObject.SetActive(false);
                return;
            }

            if (m_WashRenderer == null)
            {
                var go = new GameObject("Watercolor wash");
                go.transform.SetParent(m_MeshRoot, false);
                m_WashMesh = new Mesh { name = "Watercolor wash" };
                m_WashMesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = m_WashMesh;
                m_WashRenderer = go.AddComponent<MeshRenderer>();
                m_WashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_WashRenderer.receiveShadows = false;
                m_WashMaterial = new Material(m_Theme.WashMaterial) { name = "Watercolor wash (instance)" };
                m_WashRenderer.sharedMaterial = m_WashMaterial;
                WatercolorNoise.Ensure();
            }
            m_WashRenderer.gameObject.SetActive(true);

            int cellsX = max.x - min.x + 1 + 2 * WashPad, cellsY = max.y - min.y + 1 + 2 * WashPad;
            float x0 = min.x - 0.5f - WashPad, z0 = min.y - 0.5f - WashPad;
            float x1 = x0 + cellsX, z1 = z0 + cellsY;

            // Bottom layer first: the triangles of one mesh are drawn in order, so every layer paints over the one below.
            // Vertex colour r: 0 at the floor .. 1 for the paint on top (the shader dims everything below 1).
            int layers = WashSideLayers + 1;
            var verts = new Vector3[layers * 4];
            var uvs = new Vector2[layers * 4];
            var cols = new Color[layers * 4];
            var tris = new int[layers * 6];
            for (int l = 0; l < layers; l++)
            {
                float t = l / (float)WashSideLayers;
                float y = Mathf.Lerp(WashFloor, height, t);
                int v = l * 4;
                verts[v] = new Vector3(x0, y, z0); verts[v + 1] = new Vector3(x0, y, z1); verts[v + 2] = new Vector3(x1, y, z1); verts[v + 3] = new Vector3(x1, y, z0);
                uvs[v] = new Vector2(0f, 0f); uvs[v + 1] = new Vector2(0f, 1f); uvs[v + 2] = new Vector2(1f, 1f); uvs[v + 3] = new Vector2(1f, 0f);
                cols[v] = cols[v + 1] = cols[v + 2] = cols[v + 3] = new Color(t, t, t, 1f);
                int i = l * 6;
                tris[i] = v; tris[i + 1] = v + 1; tris[i + 2] = v + 2; tris[i + 3] = v; tris[i + 4] = v + 2; tris[i + 5] = v + 3;
            }
            m_WashMesh.Clear();
            m_WashMesh.SetVertices(verts);
            m_WashMesh.SetUVs(0, uvs);
            m_WashMesh.SetColors(cols);
            m_WashMesh.SetTriangles(tris, 0);
            m_WashMesh.RecalculateBounds();

            PaintWash(min, cellsX, cellsY);

            // The noise is anchored to the board cell of the head, so the paint keeps its pattern while the shape grows.
            m_WashMaterial.SetVector(WashCellsId, new Vector4(cellsX, cellsY, x0, z0));
            m_WashMaterial.SetTexture(WashMainTexId, m_WashTex);
        }

        void PaintWash(Vector2Int min, int cellsX, int cellsY)
        {
            int w = cellsX * TexelsPerCell, h = cellsY * TexelsPerCell;
            if (m_WashTex == null || m_WashTex.width != w || m_WashTex.height != h)
            {
                if (m_WashTex != null) Destroy(m_WashTex);
                m_WashTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                m_WashTex.name = "Watercolor wash";
                m_WashTex.wrapMode = TextureWrapMode.Clamp;
                m_WashTex.filterMode = FilterMode.Bilinear;
                m_WashPixels = new Color32[w * h];
            }

            m_WashColor.Clear();
            foreach (var c in m_RelColor) m_WashColor[c.Key] = m_Theme.CellColor(c.Value).linear;

            float inv2s2 = 1f / (2f * WashBleed * WashBleed);
            for (int ty = 0; ty < h; ty++)
            {
                float py = min.y - WashPad - 0.5f + (ty + 0.5f) / TexelsPerCell;
                int cy = Mathf.RoundToInt(py);
                for (int tx = 0; tx < w; tx++)
                {
                    float px = min.x - WashPad - 0.5f + (tx + 0.5f) / TexelsPerCell;
                    int cx = Mathf.RoundToInt(px);

                    bool inside = m_WashColor.ContainsKey(new Vector2Int(cx, cy));
                    float nearest = float.MaxValue;   // inside: to the nearest empty cell; outside: to the nearest cell of the shape
                    Color sum = Color.clear;
                    float weight = 0f;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            var cell = new Vector2Int(cx + dx, cy + dy);
                            Color col;
                            bool has = m_WashColor.TryGetValue(cell, out col);
                            float ox = px - cell.x, oy = py - cell.y;
                            if (has)
                            {
                                float wgt = Mathf.Exp(-(ox * ox + oy * oy) * inv2s2);
                                sum += col * wgt;
                                weight += wgt;
                            }
                            if (has != inside)
                            {
                                float bx = Mathf.Max(Mathf.Abs(ox) - 0.5f, 0f), by = Mathf.Max(Mathf.Abs(oy) - 0.5f, 0f);
                                float d = Mathf.Sqrt(bx * bx + by * by);
                                if (d < nearest) nearest = d;
                            }
                        }
                    }

                    float signed = (inside ? -nearest : nearest) - WashOverfill;   // > 0 outside the outline
                    float a = Mathf.Clamp01(0.5f - signed / (2f * WashFeather));
                    Color32 px32;
                    if (weight > 0f)
                    {
                        Color mixed = (sum / weight).gamma;
                        px32 = new Color32((byte)(Mathf.Clamp01(mixed.r) * 255f), (byte)(Mathf.Clamp01(mixed.g) * 255f), (byte)(Mathf.Clamp01(mixed.b) * 255f), (byte)(a * 255f));
                    }
                    else px32 = new Color32(255, 255, 255, 0);
                    m_WashPixels[ty * w + tx] = px32;
                }
            }
            m_WashTex.SetPixels32(m_WashPixels);
            m_WashTex.Apply(false);
        }

        /// <summary>A flash of the glow (the blob grew or was pushed).</summary>
        void WatercolorPulse(float amount)
        {
            m_WashGlow = Mathf.Max(m_WashGlow, amount);
        }

        void WatercolorUpdate(float dt)
        {
            if (m_WashMaterial == null || m_WashRenderer == null || !m_WashRenderer.gameObject.activeSelf) return;
            m_WashGlow = Mathf.Lerp(m_WashGlow, 0f, 1f - Mathf.Exp(-2.2f * dt));
            float glow = m_Theme.washIdleGlow + m_WashGlow * m_Theme.washPulseGlow + Mathf.Sin(Time.time * 1.7f) * 0.04f;
            if (Mathf.Abs(glow - m_WashGlowShown) < 0.002f) return;
            m_WashGlowShown = glow;
            m_WashMaterial.SetFloat(WashGlowId, glow);
        }

        void WatercolorOnDestroy()
        {
            if (m_WashMesh != null) Destroy(m_WashMesh);
            if (m_WashTex != null) Destroy(m_WashTex);
            if (m_WashMaterial != null) Destroy(m_WashMaterial);
        }
    }

    /// <summary>
    /// The tiling noise the watercolor shader reads (global texture _WatercolorNoise), made once in code:
    /// r, g = big soft blotches, b = paper fibres, a = fine grain.
    /// </summary>
    public static class WatercolorNoise
    {
        const int Size = 128;
        static Texture2D s_Tex;

        public static void Ensure()
        {
            if (s_Tex != null) return;
            s_Tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true);
            s_Tex.name = "Watercolor noise";
            s_Tex.wrapMode = TextureWrapMode.Repeat;
            s_Tex.filterMode = FilterMode.Bilinear;
            s_Tex.hideFlags = HideFlags.HideAndDontSave;

            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size;
                    float r = Fbm(u, v, 3, 11);
                    float g = Fbm(u, v, 4, 23);
                    float b = Fbm(u, v, 12, 37);
                    float a = Fbm(u, v, 32, 51);
                    px[y * Size + x] = new Color32(B(r), B(g), B(b), B(a));
                }
            }
            s_Tex.SetPixels32(px);
            s_Tex.Apply(true);
            Shader.SetGlobalTexture("_WatercolorNoise", s_Tex);
        }

        static byte B(float v) { return (byte)(Mathf.Clamp01(v) * 255f); }

        /// <summary>Three octaves of value noise that tiles over 0..1, stretched to use the whole 0..1 range.</summary>
        static float Fbm(float u, float v, int cells, int seed)
        {
            float sum = 0f, amp = 0.55f, norm = 0f;
            for (int o = 0; o < 3; o++)
            {
                sum += Value(u * cells, v * cells, cells, seed + o * 7) * amp;
                norm += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            return Mathf.Clamp01((sum / norm - 0.5f) * 1.7f + 0.5f);
        }

        static float Value(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0 % period, y0 % period, seed), b = Hash((x0 + 1) % period, y0 % period, seed);
            float c = Hash(x0 % period, (y0 + 1) % period, seed), d = Hash((x0 + 1) % period, (y0 + 1) % period, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }
    }
}
