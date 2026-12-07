using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Flat 2D shapes on a top surface (x = right, y = up on screen, both in cells), collected per material and
    /// turned into one mesh each. The fruit skin draws ridges, seams, speckles and blush with it, so a big piece
    /// costs a handful of meshes instead of hundreds of little objects, and lines get round ends and corners.
    /// <paramref name="height"/> lifts a shape a hair above the surface; a higher shape covers a lower one.
    /// </summary>
    public class FlatBatch
    {
        class Part
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
        }

        readonly Dictionary<Material, Part> m_Parts = new Dictionary<Material, Part>();
        readonly List<Material> m_Order = new List<Material>();

        Part For(Material material)
        {
            Part part;
            if (m_Parts.TryGetValue(material, out part)) return part;
            part = new Part();
            m_Parts[material] = part;
            m_Order.Add(material);
            return part;
        }

        /// <summary>An ellipse, <paramref name="rx"/> by <paramref name="ry"/> (radii), turned by <paramref name="turn"/> degrees.</summary>
        public void Ellipse(Material material, Vector2 centre, float rx, float ry, float turn, float height)
        {
            Part part = For(material);
            int steps = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(rx, ry) * 110f), 10, 32);
            float cos = Mathf.Cos(turn * Mathf.Deg2Rad), sin = Mathf.Sin(turn * Mathf.Deg2Rad);
            int first = part.vertices.Count;
            part.vertices.Add(new Vector3(centre.x, height, centre.y));
            for (int i = 0; i < steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * rx, y = Mathf.Sin(a) * ry;
                part.vertices.Add(new Vector3(centre.x + x * cos - y * sin, height, centre.y + x * sin + y * cos));
            }
            for (int i = 0; i < steps; i++)
            {
                part.triangles.Add(first);
                part.triangles.Add(first + 1 + (i + 1) % steps);
                part.triangles.Add(first + 1 + i);
            }
        }

        public void Dot(Material material, Vector2 centre, float radius, float height)
        {
            Ellipse(material, centre, radius, radius, 0f, height);
        }

        /// <summary>A straight line with round ends.</summary>
        public void Line(Material material, Vector2 a, Vector2 b, float width, float height)
        {
            Segment(material, a, b, width, height);
            Dot(material, a, width * 0.5f, height);
            Dot(material, b, width * 0.5f, height);
        }

        /// <summary>A line through all points, with round ends and round corners.</summary>
        public void Path(Material material, IList<Vector2> points, float width, float height)
        {
            for (int i = 0; i < points.Count; i++)
            {
                Dot(material, points[i], width * 0.5f, height);
                if (i > 0) Segment(material, points[i - 1], points[i], width, height);
            }
        }

        /// <summary>A filled outline. Works for shapes that are seen whole from their middle (leaves, drops).</summary>
        public void Polygon(Material material, IList<Vector2> points, float height)
        {
            Part part = For(material);
            Vector2 mid = Vector2.zero;
            float area = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector2 p = points[i], q = points[(i + 1) % points.Count];
                mid += p;
                area += p.x * q.y - q.x * p.y;
            }
            mid /= points.Count;
            int first = part.vertices.Count;
            part.vertices.Add(new Vector3(mid.x, height, mid.y));
            for (int i = 0; i < points.Count; i++) part.vertices.Add(new Vector3(points[i].x, height, points[i].y));
            for (int i = 0; i < points.Count; i++)
            {
                int p = first + 1 + i, q = first + 1 + (i + 1) % points.Count;
                part.triangles.Add(first);
                part.triangles.Add(area > 0f ? q : p);
                part.triangles.Add(area > 0f ? p : q);
            }
        }

        /// <summary>Ready-made triangles (see SkinShapes), scaled by <paramref name="size"/> and moved to <paramref name="centre"/>.</summary>
        public void Shape(Material material, IList<Vector2> points, IList<int> triangles, Vector2 centre, float size, float height)
        {
            Part part = For(material);
            int first = part.vertices.Count;
            for (int i = 0; i < points.Count; i++)
                part.vertices.Add(new Vector3(centre.x + points[i].x * size, height, centre.y + points[i].y * size));
            for (int i = 0; i < triangles.Count; i++) part.triangles.Add(first + triangles[i]);
        }

        void Segment(Material material, Vector2 a, Vector2 b, float width, float height)
        {
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-10f) return;
            d.Normalize();
            Vector2 n = new Vector2(-d.y, d.x) * (width * 0.5f);
            Part part = For(material);
            int k = part.vertices.Count;
            part.vertices.Add(new Vector3(a.x + n.x, height, a.y + n.y));
            part.vertices.Add(new Vector3(a.x - n.x, height, a.y - n.y));
            part.vertices.Add(new Vector3(b.x - n.x, height, b.y - n.y));
            part.vertices.Add(new Vector3(b.x + n.x, height, b.y + n.y));
            part.triangles.Add(k); part.triangles.Add(k + 2); part.triangles.Add(k + 1);
            part.triangles.Add(k); part.triangles.Add(k + 3); part.triangles.Add(k + 2);
        }

        /// <summary>Points along a cubic curve from <paramref name="a"/> to <paramref name="d"/> (b and c pull it).</summary>
        public static List<Vector2> Curve(Vector2 a, Vector2 b, Vector2 c, Vector2 d, int steps)
        {
            var points = new List<Vector2>(steps + 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, u = 1f - t;
                points.Add(a * (u * u * u) + b * (3f * u * u * t) + c * (3f * u * t * t) + d * (t * t * t));
            }
            return points;
        }

        /// <summary>The mesh of one material's shapes (null when nothing was drawn with it).</summary>
        public Mesh MeshOf(Material material)
        {
            Part part;
            if (!m_Parts.TryGetValue(material, out part) || part.triangles.Count == 0) return null;
            var mesh = new Mesh();
            if (part.vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(part.vertices);
            var normals = new Vector3[part.vertices.Count];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            mesh.SetTriangles(part.triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Makes one object per material under <paramref name="parent"/>. The meshes are added to
        /// <paramref name="owned"/>: whoever built the batch destroys them when the shapes are rebuilt.
        /// </summary>
        public void Build(Transform parent, List<Mesh> owned)
        {
            for (int i = 0; i < m_Order.Count; i++)
            {
                Mesh mesh = MeshOf(m_Order[i]);
                if (mesh == null) continue;
                mesh.name = "Flat " + m_Order[i].name;
                owned.Add(mesh);
                var go = new GameObject(mesh.name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m_Order[i];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }
}
