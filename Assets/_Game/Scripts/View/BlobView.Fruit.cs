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
    /// - kiwi (flat 2D shapes): one big kiwi slice. A pale core line down the middle of the shape (joined lines at a T or L),
    ///   a paler band round it and two rows of seeds hugging it (canvas artboard "Big kiwi pieces").
    /// - banana (flat 2D shapes, FlatBatch): a bunch. Every straight row of the piece is one banana with two ridges,
    ///   speckles and a dark tip; grooves between them; each extra banana has a sleeping face (only the real face is
    ///   awake); their stems meet in one crown above the piece (canvas artboard "Big banana pieces", option A).
    /// - apricot (flat 2D shapes): a curved seam down each left side, a soft rosy sun cheek with freckles in the bottom-right cell, fuzz, a flat leaf on the face.
    /// - cherry: a shine in the top-left cell, a long stem and leaf on the face; next to a second cell the stems pair up.
    /// Everything here is built after the mesh / faces change and follows squash and stretch (children of the body).
    /// </summary>
    public partial class BlobView
    {
        Mesh m_RindMesh, m_BandMesh;
        MeshRenderer m_RindRenderer, m_BandRenderer;
        Transform m_FruitDecor;
        FlatBatch m_Flat;                                           // flat shapes of the decor being built
        readonly List<Mesh> m_FlatMeshes = new List<Mesh>();        // built from m_Flat; destroyed with the decor

        /// <summary>A banana's sleeping face: looks only, the rules know one face per colour.</summary>
        class SleepyFace
        {
            public Vector2Int rel;
            public GameObject root;
        }

        readonly List<SleepyFace> m_Sleepy = new List<SleepyFace>();
        readonly HashSet<int> m_BananaBunch = new HashSet<int>();   // banana colours split into two or more bananas
        readonly HashSet<Vector2Int> m_MarkedCells = new HashSet<Vector2Int>();

        class FruitFace
        {
            public int fruit = -2;      // -2 = not dressed yet, -1 = no fruit
            public Transform root;
            public Transform topper;    // crown or leaves: shrinks away while a mark sits on the face's cell
            public float topperScale = 1f;
            public int twin = -1;       // cherry: which side the second stem comes from (-1 none)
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
            DestroyFlatMeshes();
            m_Sleepy.Clear();
            m_BananaBunch.Clear();

            bool on = m_Theme != null && m_Theme.FruitSkin;
            if (on)
            {
                var go = new GameObject("Fruit decor");
                m_FruitDecor = go.transform;
                m_FruitDecor.SetParent(m_MeshRoot, false);
                m_FruitDecor.localPosition = new Vector3(0f, height, 0f);
                m_Flat = new FlatBatch();

                foreach (var c in m_RelColor)
                {
                    FruitLook look;
                    if (!m_Theme.TryFruit(c.Value, out look)) continue;
                    if (FaceOn(c.Key) != null) continue;   // a face keeps its cell clear
                    DecorateCell(c.Key, look.kind, c.Value);
                }

                // Banana is drawn per piece, not per cell: it needs the whole shape to split it into a bunch.
                var bananas = new HashSet<int>();
                foreach (var c in m_RelColor)
                {
                    FruitLook look;
                    if (m_Theme.TryFruit(c.Value, out look) && look.kind == FruitKind.Banana) bananas.Add(c.Value);
                }
                foreach (int color in bananas) BananaBunch(color);

                // Kiwi too: its core runs down the middle of the whole shape.
                var kiwis = new HashSet<int>();
                foreach (var c in m_RelColor)
                {
                    FruitLook look;
                    if (m_Theme.TryFruit(c.Value, out look) && look.kind == FruitKind.Kiwi) kiwis.Add(c.Value);
                }
                foreach (int color in kiwis) KiwiSlice(color);

                m_Flat.Build(m_FruitDecor, m_FlatMeshes);
                m_Flat = null;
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

                case FruitKind.Kiwi:     // drawn per piece, see KiwiSlice
                    break;

                case FruitKind.Blueberry:
                    for (int k = 0; k < 2; k++)
                    {
                        float a = (Rand(rel, k) * 90f + k * 180f) * Mathf.Deg2Rad;
                        FruitParts.Prim(PrimitiveType.Cylinder, "Speck", m_FruitDecor, m_Theme.FruitPartMaterial(FruitPart.Speck),
                            at + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.22f, new Vector3(0.07f, 0.004f, 0.07f));
                    }
                    break;

                case FruitKind.Banana:   // drawn per piece, see BananaBunch
                    break;

                case FruitKind.Apricot:
                    ApricotCell(rel, color);
                    break;

                case FruitKind.Cherry:
                    CherryCell(rel, at, color);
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

        /// <summary>The cell of this colour furthest towards (sx, sz) on screen that has no face (x right, z up).</summary>
        bool IsCorner(Vector2Int rel, int color, int sx, int sz)
        {
            int best = int.MinValue;
            Vector2Int pick = rel;
            foreach (var c in m_RelColor)
            {
                if (c.Value != color || FaceOn(c.Key) != null) continue;
                int score = c.Key.x * sx + c.Key.y * sz;
                if (score > best || (score == best && c.Key.x * sx > pick.x * sx)) { best = score; pick = c.Key; }
            }
            return best != int.MinValue && pick == rel;
        }

        // ---------------------------------------------------------------- kiwi (flat shapes)

        /// <summary>A stretch of the kiwi's core: a straight line from <c>a</c> to <c>b</c> (in cells, x right and y up on screen).</summary>
        struct CoreLine
        {
            public Vector2 a, b;
            public CoreLine(Vector2 a, Vector2 b) { this.a = a; this.b = b; }
        }

        static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return Vector2.Distance(p, a + d * t);
        }

        static Vector2 NearestOnLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, d) / d.sqrMagnitude);
            return a + d * t;
        }

        /// <summary>Every separate piece of this kiwi colour is drawn as one kiwi slice.</summary>
        void KiwiSlice(int color)
        {
            var left = new HashSet<Vector2Int>();
            foreach (var c in m_RelColor) if (c.Value == color) left.Add(c.Key);
            var queue = new Queue<Vector2Int>();
            while (left.Count > 0)
            {
                var piece = new List<Vector2Int>();
                var e = left.GetEnumerator();
                e.MoveNext();
                queue.Enqueue(e.Current);
                left.Remove(e.Current);
                while (queue.Count > 0)
                {
                    Vector2Int p = queue.Dequeue();
                    piece.Add(p);
                    for (int d = 0; d < 4; d++)
                        if (left.Remove(p + s_Sides[d])) queue.Enqueue(p + s_Sides[d]);
                }
                KiwiPiece(piece);
            }
        }

        /// <summary>
        /// One kiwi slice (canvas artboard "Big kiwi pieces", always lines: owner 2026-12-03, no oval). The piece is cut into
        /// rectangles, biggest first. Every rectangle gets a straight core along its middle and its longer side (in a two-high
        /// bar that is the line between the rows; a square goes the way that keeps further from the face), and each later
        /// rectangle's core runs on into the one it touches, so a T or an L is one branching core. The core keeps clear of the face; a lone cell with a face stays plain.
        /// Under the core lies a paler band; dark seeds sit along both sides of it in two staggered rows, pointing outward.
        /// </summary>
        void KiwiPiece(List<Vector2Int> cells)
        {
            var set = new HashSet<Vector2Int>(cells);
            bool hasFace = false;
            Vector2 face = Vector2.zero;
            for (int i = 0; i < cells.Count; i++)
                if (FaceOn(cells[i]) != null) { hasFace = true; face = new Vector2(cells[i].x, cells[i].y); }
            if (cells.Count == 1 && hasFace) return;

            // Rectangles, biggest first (then the thicker one).
            var free = new HashSet<Vector2Int>(cells);
            var rects = new List<RectInt>();
            while (free.Count > 0)
            {
                RectInt best = new RectInt();
                int bestScore = -1;
                foreach (var c in free)
                {
                    for (int w = 1; free.Contains(c + new Vector2Int(w - 1, 0)); w++)
                        for (int h = 1; ; h++)
                        {
                            bool row = true;
                            for (int x = 0; x < w && row; x++) row = free.Contains(c + new Vector2Int(x, h - 1));
                            if (!row) break;
                            int score = w * h * 100 + Mathf.Min(w, h) * 10 + (w >= h ? 1 : 0);
                            if (score > bestScore) { bestScore = score; best = new RectInt(c.x, c.y, w, h); }
                        }
                }
                rects.Add(best);
                for (int x = 0; x < best.width; x++)
                    for (int y = 0; y < best.height; y++) free.Remove(new Vector2Int(best.x + x, best.y + y));
            }

            Material halo = m_Theme.FruitPartMaterial(FruitPart.KiwiHalo);
            Material cream = m_Theme.FruitPartMaterial(FruitPart.Cream);
            Material seed = m_Theme.FruitPartMaterial(FruitPart.KiwiSeed);
            const float coreWide = 0.2f, haloWide = 0.56f;

            // ---- lines down the middle of every rectangle
            var own = new CoreLine[rects.Count];
            var horizontal = new bool[rects.Count];
            for (int r = 0; r < rects.Count; r++)
            {
                RectInt q = rects[r];
                Vector2 mid = new Vector2(q.x + (q.width - 1) * 0.5f, q.y + (q.height - 1) * 0.5f);
                horizontal[r] = q.width > q.height;
                if (q.width == q.height)
                {
                    // A square: the way that keeps the line further from the face (across if it makes no difference).
                    float half0 = (q.width - 0.9f) * 0.5f;
                    float across = hasFace ? DistanceToLine(face, mid - Vector2.right * half0, mid + Vector2.right * half0) : 1f;
                    float down = hasFace ? DistanceToLine(face, mid - Vector2.up * half0, mid + Vector2.up * half0) : 1f;
                    horizontal[r] = across >= down - 0.01f;
                }
                float half = Mathf.Max(0f, ((horizontal[r] ? q.width : q.height) - 0.9f) * 0.5f);
                Vector2 axis = horizontal[r] ? Vector2.right : Vector2.up;
                own[r] = new CoreLine(mid - axis * half, mid + axis * half);
            }

            var lines = new List<CoreLine>();
            for (int r = 0; r < rects.Count; r++)
            {
                if (r == 0) { lines.Add(own[r]); continue; }

                // The earlier rectangle this one touches, and which way.
                int to = -1;
                Vector2Int step = Vector2Int.zero;
                for (int i = 0; i < r && to < 0; i++)
                    for (int x = 0; x < rects[r].width && to < 0; x++)
                        for (int y = 0; y < rects[r].height && to < 0; y++)
                            for (int d = 0; d < 4; d++)
                                if (rects[i].Contains(new Vector2Int(rects[r].x + x, rects[r].y + y) + s_Sides[d])) { to = i; step = s_Sides[d]; break; }
                if (to < 0) { lines.Add(own[r]); continue; }

                // A one-cell rectangle points at the one it touches.
                if (rects[r].width == 1 && rects[r].height == 1)
                {
                    horizontal[r] = step.x != 0;
                    Vector2 c = new Vector2(rects[r].x, rects[r].y), axis = horizontal[r] ? Vector2.right : Vector2.up;
                    own[r] = new CoreLine(c - axis * 0.05f, c + axis * 0.05f);
                }
                CoreLine mine = own[r], theirs = own[to];
                bool across = horizontal[r] == (step.x != 0);   // my line runs into the other rectangle
                if (across)
                {
                    // Run the near end on into the other rectangle, to its core (and along it if it ends short of me).
                    int k = horizontal[r] ? 0 : 1;
                    Vector2 near = (step[k] > 0) == (mine.b[k] > mine.a[k]) ? mine.b : mine.a;
                    Vector2 far = near == mine.b ? mine.a : mine.b;
                    Vector2 hit = near;
                    bool theirsAcross = horizontal[to] != horizontal[r];
                    hit[k] = theirsAcross ? theirs.a[k] : Mathf.Clamp(near[k] + step[k] * 1f, Mathf.Min(theirs.a[k], theirs.b[k]), Mathf.Max(theirs.a[k], theirs.b[k]));
                    lines.Add(new CoreLine(far, hit));
                    Vector2 join = NearestOnLine(hit, theirs.a, theirs.b);
                    if ((join - hit).sqrMagnitude > 1e-4f) lines.Add(new CoreLine(hit, join));
                }
                else
                {
                    // Lying alongside: my own line, and a short bridge from its middle to the other core.
                    lines.Add(mine);
                    Vector2 m = (mine.a + mine.b) * 0.5f;
                    Vector2 join = NearestOnLine(m, theirs.a, theirs.b);
                    Vector2 corner = horizontal[to] ? new Vector2(m.x, join.y) : new Vector2(join.x, m.y);
                    lines.Add(new CoreLine(m, corner));
                    if ((join - corner).sqrMagnitude > 1e-4f) lines.Add(new CoreLine(corner, join));
                }
            }

            // Keep clear of the face: cut out what passes close to it.
            if (hasFace)
            {
                var kept = new List<CoreLine>();
                const float r0 = 0.62f;
                for (int i = 0; i < lines.Count; i++)
                {
                    CoreLine l = lines[i];
                    if (DistanceToLine(face, l.a, l.b) >= 0.45f) { kept.Add(l); continue; }
                    Vector2 d = l.b - l.a;
                    float len = d.magnitude;
                    if (len < 1e-4f) continue;
                    Vector2 u = d / len;
                    float t0 = Vector2.Dot(face - l.a, u);
                    float off = DistanceToLine(face, l.a - u * 100f, l.b + u * 100f);
                    float half = Mathf.Sqrt(Mathf.Max(0f, r0 * r0 - off * off));
                    if (t0 - half > 0.02f) kept.Add(new CoreLine(l.a, l.a + u * Mathf.Min(len, t0 - half)));
                    if (t0 + half < len - 0.02f) kept.Add(new CoreLine(l.a + u * Mathf.Max(0f, t0 + half), l.b));
                }
                lines = kept;
            }
            if (lines.Count == 0) return;

            for (int i = 0; i < lines.Count; i++) m_Flat.Line(halo, lines[i].a, lines[i].b, haloWide, 0.002f);
            for (int i = 0; i < lines.Count; i++) m_Flat.Line(cream, lines[i].a, lines[i].b, coreWide, 0.003f);

            // Seeds along both sides, staggered, pointing outward; never on the core, near the face or off the flat top.
            for (int i = 0; i < lines.Count; i++)
            {
                Vector2 d = lines[i].b - lines[i].a;
                float len = d.magnitude;
                if (len < 0.05f) continue;
                Vector2 u = d / len, n = new Vector2(-u.y, u.x);
                int count = Mathf.Max(1, Mathf.RoundToInt(len / 0.2f));
                for (int k = 0; k <= count; k++)
                {
                    Vector2 p0 = lines[i].a + u * (len * k / count);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float off = (k % 2 == 0) == (side > 0) ? 0.21f : 0.28f;
                        Vector2 p = p0 + n * (side * off);
                        if (hasFace && Vector2.Distance(p, face) < 0.44f) continue;
                        bool onCore = false;
                        for (int j = 0; j < lines.Count && !onCore; j++) onCore = DistanceToLine(p, lines[j].a, lines[j].b) < 0.17f;
                        if (onCore || !OnFlatTop(p, set)) continue;
                        m_Flat.Ellipse(seed, p, 0.054f, 0.027f, Mathf.Atan2(n.y, n.x) * Mathf.Rad2Deg, 0.004f);
                    }
                }
            }
        }

        /// <summary>True when a point lies on the flat top of the piece, not on its rounded rim.</summary>
        static bool OnFlatTop(Vector2 p, HashSet<Vector2Int> set)
        {
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
            if (!set.Contains(cell)) return false;
            Vector2 local = p - new Vector2(cell.x, cell.y);
            const float flat = 0.3f;
            if (local.x > flat && !set.Contains(cell + Vector2Int.right)) return false;
            if (local.x < -flat && !set.Contains(cell + Vector2Int.left)) return false;
            if (local.y > flat && !set.Contains(cell + Vector2Int.up)) return false;
            if (local.y < -flat && !set.Contains(cell + Vector2Int.down)) return false;
            return true;
        }

        // ---------------------------------------------------------------- banana, apricot (flat shapes)

        /// <summary>
        /// Banana, as a bunch (canvas artboard "Big banana pieces", option A). Every column of the piece is one banana
        /// standing up the screen; a flat one-cell-high piece is one banana lying down.
        /// Each banana gets two ridges, 2 speckles per cell and a dark tip at its far end. With two or more bananas:
        /// grooves between them, a sleeping face on every banana without the real face (in the real face's row, or as
        /// close as it can), and their stems curving to one crown beyond the piece's top (or right) edge.
        /// One banana alone looks like before: ridges, tip, and the stem icon on its face (DressFaces).
        /// </summary>
        void BananaBunch(int color)
        {
            // Bananas stand up the screen, like the concept; only a flat row (no cell has one above it) lies down as one banana.
            bool flat = true;
            foreach (var c in m_RelColor)
                if (c.Value == color && SameColor(c.Key + Vector2Int.up, color)) flat = false;
            bool alongX = flat;
            Vector2Int step = alongX ? Vector2Int.right : Vector2Int.up, perp = alongX ? Vector2Int.up : Vector2Int.right;
            Vector2 stepV = new Vector2(step.x, step.y), perpV = new Vector2(perp.x, perp.y);
            System.Func<Vector2Int, int> along = r => alongX ? r.x : r.y;
            System.Func<Vector2Int, int> across = r => alongX ? r.y : r.x;

            // The bananas, each from its low end to its stem end.
            var bananas = new List<List<Vector2Int>>();
            var bananaOf = new Dictionary<Vector2Int, int>();
            foreach (var c in m_RelColor)
            {
                if (c.Value != color || SameColor(c.Key - step, color)) continue;
                var cells = new List<Vector2Int>();
                for (Vector2Int p = c.Key; SameColor(p, color); p += step) { bananaOf[p] = bananas.Count; cells.Add(p); }
                bananas.Add(cells);
            }
            bananas.Sort((a, b) => across(a[0]).CompareTo(across(b[0])));
            bananaOf.Clear();
            for (int b = 0; b < bananas.Count; b++)
                for (int i = 0; i < bananas[b].Count; i++) bananaOf[bananas[b][i]] = b;
            bool bunch = bananas.Count >= 2;
            if (bunch) m_BananaBunch.Add(color);

            // Faces: the real one, and a sleeping one on every other banana in the same row if it can.
            var faces = new HashSet<Vector2Int>();
            int row = int.MinValue;
            foreach (var c in m_RelColor)
                if (c.Value == color && FaceOn(c.Key) != null) { faces.Add(c.Key); row = along(c.Key); }
            if (row == int.MinValue) foreach (var c in m_RelColor) if (c.Value == color) row = Mathf.Max(row, along(c.Key));
            var sleepy = new List<Vector2Int>();
            if (bunch)
                for (int b = 0; b < bananas.Count; b++)
                {
                    bool hasReal = false;
                    for (int i = 0; i < bananas[b].Count; i++) if (faces.Contains(bananas[b][i])) hasReal = true;
                    if (hasReal) continue;
                    Vector2Int pick = bananas[b][0];
                    for (int i = 1; i < bananas[b].Count; i++)
                        if (Mathf.Abs(along(bananas[b][i]) - row) <= Mathf.Abs(along(pick) - row)) pick = bananas[b][i];
                    sleepy.Add(pick);
                    faces.Add(pick);
                }

            Material ridge = m_Theme.FruitPartMaterial(FruitPart.BananaRidge);
            Material speck = m_Theme.FruitPartMaterial(FruitPart.BananaSpeck);
            Material tip = m_Theme.FruitPartMaterial(FruitPart.BananaTip);
            const float off = 0.17f, wide = 0.05f, lift = 0.003f;

            for (int b = 0; b < bananas.Count; b++)
            {
                List<Vector2Int> cells = bananas[b];
                for (int i = 0; i < cells.Count; i++)
                {
                    Vector2Int rel = cells[i];
                    if (faces.Contains(rel)) continue;
                    Vector2 c = new Vector2(rel.x, rel.y);
                    float back = i == 0 ? 0.25f : faces.Contains(cells[i - 1]) ? 0.43f : 0.5f;
                    float forward = i == cells.Count - 1 ? 0.25f : faces.Contains(cells[i + 1]) ? 0.43f : 0.5f;
                    m_Flat.Line(ridge, c - stepV * back - perpV * off, c + stepV * forward - perpV * off, wide, lift);
                    m_Flat.Line(ridge, c - stepV * back + perpV * off, c + stepV * forward + perpV * off, wide, lift);
                    for (int k = 0; k < 2; k++)
                    {
                        float size = 0.75f + Rand(rel, 63 + k * 4) * 0.6f;
                        Vector2 p = new Vector2((Rand(rel, 61 + k * 4) - 0.5f) * 0.6f, (Rand(rel, 62 + k * 4) - 0.5f) * 0.6f);
                        m_Flat.Ellipse(speck, c + p, 0.023f * size, 0.032f * size, Rand(rel, 64 + k * 4) * 180f, lift + 0.001f);
                    }
                }

                // The dark tip at the low end (a lying banana's face would be in the way of it on a one-cell banana).
                Vector2Int low = cells[0];
                if (!(alongX && faces.Contains(low)))
                    m_Flat.Ellipse(tip, new Vector2(low.x, low.y) - stepV * 0.36f, alongX ? 0.054f : 0.107f, alongX ? 0.107f : 0.054f, 0f, lift + 0.001f);
            }

            if (!bunch) return;

            // Grooves where two bananas touch: a dark line on the boundary with a light one beside it.
            Material groove = m_Theme.FruitPartMaterial(FruitPart.BananaGroove);
            Material light = m_Theme.FruitPartMaterial(FruitPart.BananaGrooveLight);
            foreach (var pair in bananaOf)
            {
                Vector2Int a = pair.Key, n = a + perp;
                if (!SameColor(n, color)) continue;
                float forward = SameColor(a + step, color) && SameColor(n + step, color) ? 0.5f : 0.29f;
                float back = SameColor(a - step, color) && SameColor(n - step, color) ? 0.5f : 0.29f;
                Vector2 edge = new Vector2(a.x, a.y) + perpV * 0.5f;
                m_Flat.Line(groove, edge - stepV * back, edge + stepV * forward, 0.054f, lift + 0.0005f);
                m_Flat.Line(light, edge + perpV * 0.046f - stepV * (back - 0.035f), edge + perpV * 0.046f + stepV * (forward - 0.035f), 0.029f, lift + 0.0005f);
            }

            // Stems: the bananas that reach the top row curve to one crown beyond the edge, over their middle.
            // A shorter banana (the arm of an L) gets a little stem of its own instead of one across the piece.
            int end = int.MinValue;
            for (int b = 0; b < bananas.Count; b++) end = Mathf.Max(end, along(bananas[b][bananas[b].Count - 1]));
            var joining = new List<int>();
            float mid = 0f;
            for (int b = 0; b < bananas.Count; b++)
                if (along(bananas[b][bananas[b].Count - 1]) == end) { joining.Add(b); mid += across(bananas[b][0]); }
            if (joining.Count < 2) joining.Clear();
            else mid /= joining.Count;

            float rim = end + 0.5f;
            System.Func<float, float, Vector2> at = (a, x) => alongX ? new Vector2(a, x) : new Vector2(x, a);
            Material stem = m_Theme.FruitPartMaterial(FruitPart.BananaStem);
            for (int b = 0; b < bananas.Count; b++)
            {
                Vector2Int top = bananas[b][bananas[b].Count - 1];
                float x = across(top);
                var path = new List<Vector2>();
                if (joining.Contains(b))
                {
                    Vector2 p0 = at(along(top) + 0.34f, x), p1 = at(rim + 0.14f, x), p2 = at(rim + 0.21f, mid);
                    for (int k = 0; k <= 10; k++)
                    {
                        float t = k / 10f, u = 1f - t;
                        path.Add(p0 * (u * u) + p1 * (2f * u * t) + p2 * (t * t));
                    }
                    m_Flat.Path(stem, path, 0.08f, lift + 0.002f);
                }
                else
                {
                    // Like the stem icon: a stubby stroke leaning over, with a dark round tip.
                    path = FlatBatch.Curve(at(along(top) + 0.25f, x), at(along(top) + 0.33f, x), at(along(top) + 0.39f, x + 0.02f), at(along(top) + 0.44f, x + 0.07f), 8);
                    m_Flat.Path(stem, path, 0.078f, lift + 0.002f);
                    m_Flat.Dot(tip, at(along(top) + 0.45f, x + 0.08f), 0.05f, lift + 0.003f);
                }
            }
            if (joining.Count >= 2)
            {
                Vector2 crown = at(rim + 0.28f, mid);
                m_Flat.Line(m_Theme.FruitPartMaterial(FruitPart.BananaCrown), crown - perpV * 0.045f, crown + perpV * 0.045f, 0.2f, lift + 0.003f);
                m_Flat.Line(tip, crown + stepV * 0.065f - perpV * 0.1f, crown + stepV * 0.065f + perpV * 0.1f, 0.07f, lift + 0.004f);
            }

            for (int i = 0; i < sleepy.Count; i++) SleepingFace(sleepy[i]);
        }

        /// <summary>Closed smiling eyes, a smile and blush, where the real face would sit on that cell.</summary>
        void SleepingFace(Vector2Int rel)
        {
            var go = new GameObject("Sleeping face");
            go.transform.SetParent(m_FruitDecor, false);
            go.transform.localPosition = new Vector3(rel.x, 0.004f, rel.y + 0.02f);
            Material line = m_Theme.FruitPartMaterial(FruitPart.SleepyLine);
            FruitShapes.Smile("Eye", go.transform, line, new Vector3(-0.155f, 0.004f, -0.035f), 0.13f, 0.034f);
            FruitShapes.Smile("Eye", go.transform, line, new Vector3(0.155f, 0.004f, -0.035f), 0.13f, 0.034f);
            FruitShapes.Smile("Mouth", go.transform, line, new Vector3(0f, 0.004f, -0.155f), 0.11f, 0.028f);
            Material blush = m_Theme.FruitPartMaterial(FruitPart.Blush);
            FruitParts.Prim(PrimitiveType.Sphere, "Blush", go.transform, blush, new Vector3(-0.27f, 0.002f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));
            FruitParts.Prim(PrimitiveType.Sphere, "Blush", go.transform, blush, new Vector3(0.27f, 0.002f, -0.07f), new Vector3(0.11f, 0.008f, 0.065f));
            go.SetActive(!m_MarkedCells.Contains(rel));
            m_Sleepy.Add(new SleepyFace { rel = rel, root = go });
        }

        /// <summary>A mark on a cell hides the sleeping face there (the real face steps aside instead).</summary>
        void FruitAfterBadges(List<BadgeInfo> infos)
        {
            m_MarkedCells.Clear();
            for (int i = 0; i < infos.Count; i++)
                if (infos[i].status != CellStatus.Plain) m_MarkedCells.Add(infos[i].cell - m_Head);
            for (int i = 0; i < m_Sleepy.Count; i++)
                if (m_Sleepy[i].root != null) m_Sleepy[i].root.SetActive(!m_MarkedCells.Contains(m_Sleepy[i].rel));
        }

        /// <summary>A cell on the left side of an apricot that carries its seam.</summary>
        bool SeamCell(Vector2Int rel, int color)
        {
            return SameColor(rel, color) && !SameColor(rel + Vector2Int.left, color) && FaceOn(rel) == null;
        }

        bool Plain(Vector2Int rel, int color)
        {
            return SameColor(rel, color) && FaceOn(rel) == null;
        }

        /// <summary>
        /// Apricot: velvety skin. One curved seam, like a bracket, down every left side of the piece (as long as that
        /// side is); the sun cheek in its bottom-right cell, soft at the rim, bigger when the piece has room for it,
        /// with a few freckles; and light fuzz on every cell.
        /// </summary>
        void ApricotCell(Vector2Int rel, int color)
        {
            Vector2 c = new Vector2(rel.x, rel.y);

            Material fuzz = m_Theme.FruitPartMaterial(FruitPart.Fuzz);
            for (int k = 0; k < 4; k++)
                m_Flat.Dot(fuzz, c + new Vector2((Rand(rel, 70 + k) - 0.5f) * 0.58f, (Rand(rel, 80 + k) - 0.5f) * 0.58f),
                    0.01f + Rand(rel, 90 + k) * 0.006f, 0.007f);

            // The seam starts at the top cell of a left side and runs down to its last cell in one line.
            if (SeamCell(rel, color) && !SeamCell(rel + Vector2Int.up, color))
            {
                int cells = 1;
                while (SeamCell(rel + Vector2Int.down * cells, color)) cells++;
                float x = rel.x - 0.29f, tip = rel.x - 0.12f, top = rel.y + 0.3f, bottom = rel.y - (cells - 1) - 0.3f;
                var line = FlatBatch.Curve(new Vector2(tip, top), new Vector2(x + 0.04f, top - 0.02f), new Vector2(x, top - 0.1f), new Vector2(x, top - 0.27f), 8);
                line.AddRange(FlatBatch.Curve(new Vector2(x, bottom + 0.27f), new Vector2(x, bottom + 0.1f), new Vector2(x + 0.04f, bottom + 0.02f), new Vector2(tip, bottom), 8));
                m_Flat.Path(m_Theme.FruitPartMaterial(FruitPart.ApricotSeam), line, 0.04f, 0.006f);
            }

            if (IsCorner(rel, color, 1, -1))
            {
                // Grow into the piece where there is room; stay on the flat top towards the rim.
                bool left = Plain(rel + Vector2Int.left, color), up = Plain(rel + Vector2Int.up, color);
                bool block = left && up && Plain(rel + Vector2Int.left + Vector2Int.up, color);
                bool big = block;   // a 3 x 3 corner of plain cells: room for a really big cheek
                for (int x = 0; x < 3 && big; x++)
                    for (int y = 0; y < 3 && big; y++)
                        big = Plain(rel + new Vector2Int(-x, y), color);
                Vector2 at = big ? new Vector2(-0.3f, 0.26f) : block ? new Vector2(-0.1f, 0.08f) : left ? new Vector2(-0.12f, -0.02f) : up ? new Vector2(0.03f, 0.08f) : new Vector2(0.04f, -0.03f);
                float rx = big ? 0.6f : block ? 0.4f : left ? 0.36f : up ? 0.27f : 0.26f;
                float ry = big ? 0.5f : block ? 0.32f : left ? 0.25f : up ? 0.32f : 0.22f;
                for (int ring = 0; ring < 6; ring++)   // rings 1..5, then the middle
                    m_Flat.Ellipse(m_Theme.FruitPartMaterial(ring < 5 ? FruitPart.ApricotCheek1 + ring : FruitPart.ApricotCheek),
                        c + at, rx * (1f - ring * 0.13f), ry * (1f - ring * 0.13f), 0f, 0.002f + ring * 0.0006f);

                Material freckle = m_Theme.FruitPartMaterial(FruitPart.ApricotFreckle);
                for (int k = 0; k < 6; k++)
                {
                    float a = (k * 60f + Rand(rel, 100 + k) * 50f) * Mathf.Deg2Rad, far = 0.25f + Rand(rel, 110 + k) * 0.6f;
                    m_Flat.Dot(freckle, c + at + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry) * far, 0.01f + Rand(rel, 120 + k) * 0.008f, 0.006f);
                }
            }
        }

        /// <summary>Cherry: smooth and glossy, with one bright shine in the piece's top-left cell.</summary>
        void CherryCell(Vector2Int rel, Vector3 at, int color)
        {
            if (!IsCorner(rel, color, -1, 1)) return;
            Material shine = m_Theme.FruitPartMaterial(FruitPart.CherryShine);
            FruitParts.Prim(PrimitiveType.Sphere, "Shine", m_FruitDecor, shine, at + new Vector3(-0.16f, 0.002f, 0.16f),
                new Vector3(0.24f, 0.012f, 0.07f), new Vector3(0f, -45f, 0f));
            FruitParts.Prim(PrimitiveType.Cylinder, "Shine dot", m_FruitDecor, shine, at + new Vector3(0.03f, 0.002f, 0.29f), new Vector3(0.045f, 0.002f, 0.045f));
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
                int twin = -1;
                if (fruit >= 0 && Fruits.All[fruit].kind == FruitKind.Banana && m_BananaBunch.Contains(face.color)) twin = 9;   // a bunch: stems go to the crown, none on the face
                if (fruit >= 0 && Fruits.All[fruit].kind == FruitKind.Cherry)
                    for (int d = 0; d < 3 && twin < 0; d++)   // right, up, left: a second cherry below would cross the face
                        if (SameColor(face.rel + s_Sides[d], face.color) && FaceOn(face.rel + s_Sides[d]) == null) twin = d;
                if (fruit == ff.fruit && twin == ff.twin) continue;
                ff.fruit = fruit;
                ff.twin = twin;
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

                if (kind != FruitKind.Watermelon && kind != FruitKind.Kiwi)
                {
                    var top = new GameObject("Topper");
                    ff.topper = top.transform;
                    ff.topper.SetParent(ff.root, false);
                    ff.topper.localPosition = new Vector3(0f, 0.012f, 0.25f);
                    if (kind == FruitKind.Blueberry) FruitShapes.Crown(ff.topper, m_Theme, new Vector3(0f, 0.004f, -0.05f), 0.32f);   // flat icon, no leaf
                    else if (kind == FruitKind.Orange) FruitParts.OrangeTop(ff.topper, m_Theme, Vector3.zero, 1.3f);
                    else if (kind == FruitKind.Banana) { if (twin < 0) FruitShapes.BananaStem(ff.topper, m_Theme, new Vector3(0f, 0.004f, -0.07f), 1.25f); }     // flat icons, like the crown
                    else if (kind == FruitKind.Apricot) FruitShapes.ApricotLeaf(ff.topper, m_Theme, new Vector3(0f, 0.004f, -0.08f), 1.2f);
                    else
                    {
                        // The second stem starts at the same spot of the neighbouring cell (the topper sits 0.25 up the face's cell).
                        Vector3? other = null;
                        if (twin >= 0) other = new Vector3(s_Sides[twin].x, 0f, s_Sides[twin].y);
                        FruitParts.CherryTop(ff.topper, m_Theme, Vector3.zero, 1.1f, other);
                    }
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

        void DestroyFlatMeshes()
        {
            for (int i = 0; i < m_FlatMeshes.Count; i++)
                if (m_FlatMeshes[i] != null) Destroy(m_FlatMeshes[i]);
            m_FlatMeshes.Clear();
        }

        void FruitOnDestroy()
        {
            DestroyFlatMeshes();
            if (m_RindMesh != null) Destroy(m_RindMesh);
            if (m_BandMesh != null) Destroy(m_BandMesh);
        }
    }
}
