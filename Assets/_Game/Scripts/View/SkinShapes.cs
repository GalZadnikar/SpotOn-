using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// The four shapes of the Symbols skin (heart, moon, star, drop) as flat triangles in a square of about -1..1
    /// (x = right, y = up on screen), plus small helpers to put flat shapes on a top surface.
    /// Many at once go into a <see cref="FlatBatch"/> (one mesh for a whole blob); single ones are placed as objects.
    /// </summary>
    public static class SkinShapes
    {
        class Shape
        {
            public readonly List<Vector2> points = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();
            public Mesh mesh;
        }

        static readonly Shape[] s_Shapes = new Shape[4];
        static readonly Dictionary<string, Mesh> s_Ovals = new Dictionary<string, Mesh>();

        static Shape Of(SymbolKind kind)
        {
            int i = Mathf.Clamp((int)kind, 0, s_Shapes.Length - 1);
            if (s_Shapes[i] != null) return s_Shapes[i];
            var s = new Shape();
            switch ((SymbolKind)i)
            {
                case SymbolKind.Heart: Heart(s); break;
                case SymbolKind.Moon: Moon(s); break;
                case SymbolKind.Star: Star(s); break;
                default: Drop(s); break;
            }
            FaceUp(s);
            s_Shapes[i] = s;
            return s;
        }

        /// <summary>Adds a shape to a batch: <paramref name="radius"/> is half its size, in cells.</summary>
        public static void Add(FlatBatch batch, Material material, SymbolKind kind, Vector2 centre, float radius, float height)
        {
            Shape s = Of(kind);
            batch.Shape(material, s.points, s.triangles, centre, radius, height);
        }

        /// <summary>One shape as an object of its own, lying flat at <paramref name="at"/>.</summary>
        public static Transform Place(string name, Transform parent, Material material, SymbolKind kind, Vector3 at, float radius)
        {
            Shape s = Of(kind);
            if (s.mesh == null) s.mesh = Flat(s.points, s.triangles, "Symbol " + kind);
            return Place(name, parent, material, s.mesh, at, new Vector3(radius, 1f, radius));
        }

        /// <summary>A flat oval, <paramref name="rx"/> by <paramref name="ry"/> (radii).</summary>
        public static Transform Oval(string name, Transform parent, Material material, Vector3 at, float rx, float ry)
        {
            string key = rx.ToString("0.000") + " " + ry.ToString("0.000");
            Mesh mesh;
            if (!s_Ovals.TryGetValue(key, out mesh) || mesh == null)
            {
                var s = new Shape();
                const int steps = 32;
                s.points.Add(Vector2.zero);
                for (int i = 0; i < steps; i++)
                {
                    float a = i / (float)steps * Mathf.PI * 2f;
                    s.points.Add(new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry));
                }
                for (int i = 0; i < steps; i++) { s.triangles.Add(0); s.triangles.Add(1 + i); s.triangles.Add(1 + (i + 1) % steps); }
                FaceUp(s);
                mesh = Flat(s.points, s.triangles, "Oval " + key);
                s_Ovals[key] = mesh;
            }
            return Place(name, parent, material, mesh, at, Vector3.one);
        }

        static Transform Place(string name, Transform parent, Material material, Mesh mesh, Vector3 at, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go.transform;
        }

        static Mesh Flat(List<Vector2> points, List<int> triangles, string name)
        {
            var vertices = new Vector3[points.Count];
            var normals = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                vertices[i] = new Vector3(points[i].x, 0f, points[i].y);
                normals[i] = Vector3.up;
            }
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Turns every triangle so it shows from above (clockwise when seen from +y).</summary>
        static void FaceUp(Shape s)
        {
            for (int i = 0; i + 2 < s.triangles.Count; i += 3)
            {
                Vector2 a = s.points[s.triangles[i]], b = s.points[s.triangles[i + 1]], c = s.points[s.triangles[i + 2]];
                float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (cross > 0f)
                {
                    int t = s.triangles[i + 1];
                    s.triangles[i + 1] = s.triangles[i + 2];
                    s.triangles[i + 2] = t;
                }
            }
        }

        /// <summary>A fan round <paramref name="middle"/>: fine for outlines that are seen whole from that point.</summary>
        static void Fan(Shape s, List<Vector2> outline, Vector2 middle)
        {
            int first = s.points.Count;
            s.points.Add(middle);
            s.points.AddRange(outline);
            for (int i = 0; i < outline.Count; i++)
            {
                s.triangles.Add(first);
                s.triangles.Add(first + 1 + i);
                s.triangles.Add(first + 1 + (i + 1) % outline.Count);
            }
        }

        static void Heart(Shape s)
        {
            var outline = new List<Vector2>();
            const int steps = 44;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps * Mathf.PI * 2f;
                float sin = Mathf.Sin(t);
                float x = 16f * sin * sin * sin;
                float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                outline.Add(new Vector2(x / 16.5f, y / 16.5f + 0.14f));
            }
            Fan(s, outline, new Vector2(0f, 0.14f));
        }

        static void Star(Shape s)
        {
            // A chubby five-point star: short arms, and every tip and notch rounded off by a few extra points.
            var outline = new List<Vector2>();
            for (int k = 0; k < 10; k++)
            {
                bool tip = k % 2 == 0;
                float mid = (90f + k * 36f) * Mathf.Deg2Rad;
                float r = tip ? 1f : 0.56f;
                float spread = (tip ? 5f : 9f) * Mathf.Deg2Rad;
                for (int j = -1; j <= 1; j++)
                {
                    float a = mid + j * spread;
                    float rr = j == 0 ? r : (tip ? r * 0.955f : r * 1.03f);
                    outline.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr - 0.04f));
                }
            }
            Fan(s, outline, new Vector2(0f, -0.04f));
        }

        static void Drop(Shape s)
        {
            var outline = new List<Vector2>();
            const int steps = 40;
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)steps * Mathf.PI * 2f;
                outline.Add(new Vector2(0.98f * Mathf.Sin(t) * Mathf.Sin(t * 0.5f), Mathf.Cos(t) * 0.96f + 0.04f));
            }
            Fan(s, outline, new Vector2(0f, -0.3f));
        }

        static void Moon(Shape s)
        {
            // A big circle with a smaller one bitten out of its upper right. Built as a band between the two arcs.
            const float turn = 35f * Mathf.Deg2Rad;     // where the bite is
            const float far = 0.5f, small = 0.8f;       // the bite's middle and radius (the big circle is 1)
            float outer = Mathf.Acos((far * far + 1f - small * small) / (2f * far));
            float inner = Mathf.Acos((far * far + small * small - 1f) / (2f * far * small));
            Vector2 bite = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * far;
            Vector2 shift = -new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 0.02f + new Vector2(0.06f, 0.04f);
            const int steps = 30;
            for (int i = 0; i <= steps; i++)
            {
                float k = i / (float)steps;
                float a = turn + Mathf.Lerp(outer, Mathf.PI * 2f - outer, k);
                float b = turn + Mathf.Lerp(inner, Mathf.PI * 2f - inner, k);
                s.points.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.9f + shift);
                s.points.Add((bite + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * small) * 0.9f + shift);
            }
            for (int i = 0; i < steps; i++)
            {
                int p = i * 2;
                s.triangles.Add(p); s.triangles.Add(p + 1); s.triangles.Add(p + 2);
                s.triangles.Add(p + 1); s.triangles.Add(p + 3); s.triangles.Add(p + 2);
            }
        }
    }
}
