using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Target tiles in three looks (Skins.Targets), so they can be compared in play:
    /// Default = cream tile with a coloured dot; Socket = cream tile with a sunken pit in the colour it wants;
    /// Ghost = pale tile in that colour with a dashed outline of a piece and a happy face (the default).
    /// Each returns the part that pulses as the "last open target" hint as <c>dot</c>.
    /// </summary>
    public partial class BoardView
    {
        readonly Dictionary<int, Material> m_TargetTints = new Dictionary<int, Material>();
        Mesh m_SocketMesh;

        Transform BuildTarget(Transform tiles, Mesh tileMesh, Mesh dotMesh, int need, out Transform dot)
        {
            Transform tile;
            if (need >= 0 && (m_Theme.SymbolsSkin || m_Theme.MonoSkin)) return BuildSkinTarget(tiles, tileMesh, need, out dot);
            TargetStyle style = Skins.Targets;
            if (style == TargetStyle.Default)
            {
                tile = Part("Target", tiles, tileMesh, m_Theme.target);
                dot = Part("Dot", tile, dotMesh, m_Theme.MarkMaterial(need));
                return tile;
            }

            // "Any colour" targets (need < 0) use the yellow of the default mark.
            Color c = need >= 0 ? m_Theme.CellColor(need) : MaterialFactory.Hex(0xFFC62E);

            if (style == TargetStyle.Socket)
            {
                tile = Part("Target", tiles, tileMesh, m_Theme.target);
                var socket = new GameObject("Socket").transform;
                socket.SetParent(tile, false);
                dot = socket;

                if (m_SocketMesh == null)
                    m_SocketMesh = Keep(CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.17f, 0.15f, 0f, 0.008f, 0.003f, false)), "Socket");
                // Pit floor: a light tint of the colour; the far wall of the pit is a darker strip, so it reads as sunk in.
                Part("Pit", socket, m_SocketMesh, Tint(c, 0.42f, 1f)).localPosition = new Vector3(0f, 0.047f, 0f);
                FruitParts.Prim(PrimitiveType.Cube, "Pit wall", socket, Tint(c, 0f, 0.74f), new Vector3(0f, 0.0565f, 0.28f), new Vector3(0.44f, 0.004f, 0.06f));
                FruitParts.Prim(PrimitiveType.Cube, "Pit lip", socket, Tint(c, 0.85f, 1f), new Vector3(0f, 0.0565f, -0.3f), new Vector3(0.44f, 0.004f, 0.03f));
                return tile;
            }

            // Ghost
            tile = Part("Target", tiles, tileMesh, Tint(c, 0.72f, 1f));
            var ghost = new GameObject("Ghost").transform;
            ghost.SetParent(tile, false);
            ghost.localPosition = new Vector3(0f, 0.05f, 0f);
            dot = ghost;

            Material ink = Tint(c, 0f, 0.82f);
            const int dashes = 12;
            const float half = 0.3f, radius = 0.11f;
            float perimeter = 8f * (half - radius) + 2f * Mathf.PI * radius;
            for (int i = 0; i < dashes; i++)
            {
                Vector2 p, t;
                RoundedRectPoint((i + 0.5f) / dashes * perimeter, half, radius, out p, out t);
                FruitParts.Prim(PrimitiveType.Cube, "Dash", ghost, ink, new Vector3(p.x, 0.004f, p.y),
                    new Vector3(perimeter / dashes * 0.55f, 0.008f, 0.045f), new Vector3(0f, -Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg, 0f));
            }
            // Happy face like the concept: two smiling closed eyes and a smile.
            FruitShapes.Smile("Eye", ghost, ink, new Vector3(-0.115f, 0.004f, 0.035f), 0.12f, 0.034f);
            FruitShapes.Smile("Eye", ghost, ink, new Vector3(0.115f, 0.004f, 0.035f), 0.12f, 0.034f);
            FruitShapes.Smile("Mouth", ghost, ink, new Vector3(0f, 0.004f, -0.115f), 0.11f, 0.034f);
            return tile;
        }

        Mesh m_ChipMesh;

        /// <summary>
        /// Symbols and Mono skins: a pale tile with the dashed outline of a piece, like Ghost, and in its middle what
        /// the tile wants: the colour's shape (Symbols) or a little chip of its pattern (Mono).
        /// </summary>
        Transform BuildSkinTarget(Transform tiles, Mesh tileMesh, int need, out Transform dot)
        {
            bool mono = m_Theme.MonoSkin;
            Color c = m_Theme.CellColor(need);
            Transform tile = Part("Target", tiles, tileMesh, mono ? Tint(Monochrome.Paper, 0f, 1f) : Tint(c, 0.78f, 1f));
            var ghost = new GameObject("Ghost").transform;
            ghost.SetParent(tile, false);
            ghost.localPosition = new Vector3(0f, 0.05f, 0f);
            dot = ghost;

            Material ink = Tint(mono ? Monochrome.Ink : Symbols.InkOf(need), 0f, 1f);
            const int dashes = 12;
            const float half = 0.3f, radius = 0.11f;
            float perimeter = 8f * (half - radius) + 2f * Mathf.PI * radius;
            for (int i = 0; i < dashes; i++)
            {
                Vector2 p, t;
                RoundedRectPoint((i + 0.5f) / dashes * perimeter, half, radius, out p, out t);
                FruitParts.Prim(PrimitiveType.Cube, "Dash", ghost, ink, new Vector3(p.x, 0.004f, p.y),
                    new Vector3(perimeter / dashes * 0.55f, 0.008f, 0.045f), new Vector3(0f, -Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg, 0f));
            }

            if (mono)
            {
                if (m_ChipMesh == null)
                    m_ChipMesh = Keep(CellMesh.Build(new[] { Vector2Int.zero }, CellMesh.Settings.Create(0.31f, 0.09f, 0f, 0.014f, 0.006f, false)), "Pattern chip");
                Part("Pattern", ghost, m_ChipMesh, m_Theme.MonoChipMaterial(need));
            }
            else
            {
                SkinShapes.Place("Shape", ghost, ink, Symbols.KindOf(need), new Vector3(0f, 0.005f, 0f), 0.17f);
            }
            return tile;
        }

        /// <summary>
        /// Point and direction at distance <paramref name="s"/> along a rounded square (half size <paramref name="half"/>,
        /// corner <paramref name="radius"/>), going round counter-clockwise from the bottom edge. x, y = tile x, z.
        /// </summary>
        static void RoundedRectPoint(float s, float half, float radius, out Vector2 p, out Vector2 t)
        {
            float straight = 2f * (half - radius);
            float arc = Mathf.PI * 0.5f * radius;
            float side = straight + arc;
            s = Mathf.Repeat(s, side * 4f);
            int k = Mathf.Min(3, (int)(s / side));
            float u = s - k * side;
            if (u < straight)
            {
                p = new Vector2(-half + radius + u, -half);
                t = new Vector2(1f, 0f);
            }
            else
            {
                float a = -Mathf.PI * 0.5f + (u - straight) / radius;
                p = new Vector2(half - radius, -half + radius) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                t = new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
            }
            for (int i = 0; i < k; i++)
            {
                p = new Vector2(-p.y, p.x);
                t = new Vector2(-t.y, t.x);
            }
        }

        /// <summary>A copy of the target tile material in <paramref name="c"/>, eased towards white and scaled in brightness. Shared per board.</summary>
        Material Tint(Color c, float towardWhite, float brightness)
        {
            Color col = Color.Lerp(c, Color.white, towardWhite) * brightness;
            col.a = 1f;
            int key = ((int)(col.r * 255f) << 16) | ((int)(col.g * 255f) << 8) | (int)(col.b * 255f);
            Material m;
            if (m_TargetTints.TryGetValue(key, out m)) return m;
            m = new Material(m_Theme.target) { name = "Target tint" };
            MaterialFactory.Tint(m, col);
            m_TargetTints[key] = m;
            return m;
        }

        void DestroyTargetMaterials()
        {
            foreach (var m in m_TargetTints.Values)
                if (m != null) Destroy(m);
            m_TargetTints.Clear();
        }
    }
}
