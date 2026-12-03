using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExpandPuzzle
{
    /// <summary>
    /// Flat 2D icons that lie on a top surface (x = right, z = up on screen, facing +y): the smile of a fruit
    /// face and of a ghost target, the blueberry's crown, the star on a blueberry supply block.
    /// Meshes are built once and shared.
    /// </summary>
    public static class FruitShapes
    {
        static readonly Dictionary<string, Mesh> s_Meshes = new Dictionary<string, Mesh>();

        /// <summary>
        /// A smile: the lower part of a circle with round ends. <paramref name="at"/> is its lowest point,
        /// <paramref name="width"/> the distance between its two ends, <paramref name="stroke"/> the line thickness.
        /// </summary>
        public static Transform Smile(string name, Transform parent, Material material, Vector3 at, float width, float stroke)
        {
            const float half = 58f;
            float radius = width * 0.5f / Mathf.Sin(half * Mathf.Deg2Rad);
            string key = "smile " + radius.ToString("0.000") + " " + stroke.ToString("0.000");
            Mesh mesh = Cached(key, () => ArcMesh(radius, 270f - half, 270f + half, stroke));
            return Place(name, parent, material, mesh, at, Vector3.one);
        }

        /// <summary>A five-point star, <paramref name="radius"/> to its tips.</summary>
        public static Transform Star(string name, Transform parent, Material material, Vector3 at, float radius)
        {
            return Place(name, parent, material, Cached("star", StarMesh), at, new Vector3(radius, 1f, radius));
        }

        /// <summary>
        /// The blueberry's crown as a flat icon: a dark zigzag crown on an oval base, <paramref name="width"/> wide.
        /// <paramref name="at"/> is the middle of its base.
        /// </summary>
        public static void Crown(Transform parent, GameTheme theme, Vector3 at, float width)
        {
            Place("Crown", parent, theme.FruitPartMaterial(FruitPart.Crown), Cached("crown", CrownMesh), at, new Vector3(width, 1f, width));
            FruitParts.Prim(PrimitiveType.Cylinder, "Crown base", parent, theme.FruitPartMaterial(FruitPart.CrownDark),
                at + new Vector3(0f, 0.001f, 0f), new Vector3(width, 0.0015f, width * 0.28f));
            FruitParts.Prim(PrimitiveType.Cylinder, "Crown eye", parent, theme.FruitPartMaterial(FruitPart.CrownLight),
                at + new Vector3(0f, 0.003f, 0.004f * width), new Vector3(width * 0.42f, 0.0015f, width * 0.13f));
        }

        /// <summary>
        /// The banana's stem as a flat icon, like the concept art: a stubby green stroke leaning right with a dark
        /// round tip. <paramref name="at"/> is its foot, <paramref name="size"/> 1 = the art's size on a one-cell piece.
        /// </summary>
        public static void BananaStem(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Material green = theme.FruitPartMaterial(FruitPart.BananaStem);
            Mesh stem = Cached("banana stem", () =>
            {
                var batch = new FlatBatch();
                batch.Path(green, FlatBatch.Curve(new Vector2(0f, 0f), new Vector2(0f, 0.083f), new Vector2(0.021f, 0.146f), new Vector2(0.073f, 0.198f), 8), 0.078f, 0f);
                return batch.MeshOf(green);
            });
            Vector3 scale = new Vector3(size, 1f, size);
            Place("Stem", parent, green, stem, at, scale);
            Material brown = theme.FruitPartMaterial(FruitPart.BananaTip);
            Mesh tip = Cached("banana stem tip", () =>
            {
                var batch = new FlatBatch();
                batch.Dot(brown, Vector2.zero, 0.05f, 0f);
                return batch.MeshOf(brown);
            });
            Place("Stem tip", parent, brown, tip, at + new Vector3(0.08f * size, 0.001f, 0.206f * size), scale);
        }

        /// <summary>The apricot's short brown stem with one leaf pointing right, flat, like the concept art.</summary>
        public static void ApricotLeaf(Transform parent, GameTheme theme, Vector3 at, float size)
        {
            Material brown = theme.FruitPartMaterial(FruitPart.Stem);
            Material green = theme.FruitPartMaterial(FruitPart.LeafLight);
            Material dark = theme.FruitPartMaterial(FruitPart.Leaf);
            Mesh stem = Cached("apricot stem", () =>
            {
                var batch = new FlatBatch();
                batch.Line(brown, new Vector2(0f, 0f), new Vector2(0.004f, 0.1f), 0.044f, 0f);
                return batch.MeshOf(brown);
            });
            Mesh leaf = Cached("leaf", () =>
            {
                var outline = FlatBatch.Curve(new Vector2(0f, 0f), new Vector2(0.0625f, 0.135f), new Vector2(0.208f, 0.156f), new Vector2(0.271f, 0.083f), 10);
                var back = FlatBatch.Curve(new Vector2(0.271f, 0.083f), new Vector2(0.1875f, 0.021f), new Vector2(0.083f, 0f), new Vector2(0f, 0f), 10);
                for (int i = 1; i < back.Count - 1; i++) outline.Add(back[i]);
                var batch = new FlatBatch();
                batch.Polygon(green, outline, 0f);
                return batch.MeshOf(green);
            });
            Mesh rib = Cached("leaf rib", () =>
            {
                var batch = new FlatBatch();
                batch.Path(dark, FlatBatch.Curve(new Vector2(0.03f, 0.022f), new Vector2(0.1f, 0.066f), new Vector2(0.17f, 0.088f), new Vector2(0.225f, 0.083f), 6), 0.016f, 0f);
                return batch.MeshOf(dark);
            });
            Vector3 scale = new Vector3(size, 1f, size);
            Vector3 foot = at + new Vector3(0.004f, 0f, 0.085f) * size;
            Place("Leaf", parent, green, leaf, foot + Vector3.up * 0.001f, scale);
            Place("Leaf rib", parent, dark, rib, foot + Vector3.up * 0.002f, scale);
            Place("Stem", parent, brown, stem, at + Vector3.up * 0.003f, scale);
        }

        // ---------------------------------------------------------------- meshes

        static Mesh Cached(string key, Func<Mesh> make)
        {
            Mesh mesh;
            if (s_Meshes.TryGetValue(key, out mesh) && mesh != null) return mesh;
            mesh = make();
            mesh.name = "Fruit " + key;
            mesh.hideFlags = HideFlags.HideAndDontSave;
            s_Meshes[key] = mesh;
            return mesh;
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

        /// <summary>Turns 2D triangles (x, z) into a flat mesh that shows from both sides.</summary>
        static Mesh Flat(List<Vector2> points, List<int> triangles)
        {
            var vertices = new Vector3[points.Count];
            var normals = new Vector3[points.Count];
            for (int i = 0; i < points.Count; i++)
            {
                vertices[i] = new Vector3(points[i].x, 0f, points[i].y);
                normals[i] = Vector3.up;
            }
            var tris = new int[triangles.Count * 2];
            for (int i = 0; i < triangles.Count; i += 3)
            {
                tris[i] = triangles[i]; tris[i + 1] = triangles[i + 1]; tris[i + 2] = triangles[i + 2];
                int j = triangles.Count + i;
                tris[j] = triangles[i]; tris[j + 1] = triangles[i + 2]; tris[j + 2] = triangles[i + 1];
            }
            var mesh = new Mesh();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A ribbon along a circle (centre straight above its lowest point, which is the origin), with round ends.</summary>
        static Mesh ArcMesh(float radius, float fromDeg, float toDeg, float stroke)
        {
            const int steps = 14, capSteps = 6;
            var p = new List<Vector2>();
            var t = new List<int>();
            Vector2 centre = new Vector2(0f, radius);
            float h = stroke * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)steps) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                p.Add(centre + dir * (radius - h));
                p.Add(centre + dir * (radius + h));
                if (i == 0) continue;
                int k = i * 2;
                t.Add(k - 2); t.Add(k - 1); t.Add(k);
                t.Add(k); t.Add(k - 1); t.Add(k + 1);
            }
            for (int end = 0; end < 2; end++)
            {
                float a = (end == 0 ? fromDeg : toDeg) * Mathf.Deg2Rad;
                Vector2 radial = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 away = new Vector2(-Mathf.Sin(a), Mathf.Cos(a)) * (end == 0 ? -1f : 1f);
                Vector2 mid = centre + radial * radius;
                int c = p.Count;
                p.Add(mid);
                for (int i = 0; i <= capSteps; i++)
                {
                    float f = i / (float)capSteps * Mathf.PI;
                    p.Add(mid + (radial * Mathf.Cos(f) + away * Mathf.Sin(f)) * h);
                    if (i > 0) { t.Add(c); t.Add(c + i); t.Add(c + i + 1); }
                }
            }
            return Flat(p, t);
        }

        static Mesh StarMesh()
        {
            var p = new List<Vector2> { Vector2.zero };
            var t = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad;
                p.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? 1f : 0.46f));
            }
            for (int i = 0; i < 10; i++) { t.Add(0); t.Add(1 + i); t.Add(1 + (i + 1) % 10); }
            return Flat(p, t);
        }

        /// <summary>Crown outline from the concept art, 1 wide, base on z = 0, three tall points and two low ones.</summary>
        static Mesh CrownMesh()
        {
            // x, height pairs along the top edge (art units: 24 wide, base at 6, tallest point at -7)
            float[] art = { 42f, 6f, 43.5f, -4f, 48f, 1.5f, 50f, -7f, 54f, 0.5f, 58f, -7f, 60f, 1.5f, 64.5f, -4f, 66f, 6f };
            var p = new List<Vector2>();
            var t = new List<int>();
            for (int i = 0; i < art.Length; i += 2)
            {
                float x = (art[i] - 54f) / 24f;
                p.Add(new Vector2(x, 0f));
                p.Add(new Vector2(x, (6f - art[i + 1]) / 24f));
                if (i == 0) continue;
                int k = i;   // two points per step
                t.Add(k - 2); t.Add(k - 1); t.Add(k);
                t.Add(k); t.Add(k - 1); t.Add(k + 1);
            }
            return Flat(p, t);
        }
    }
}
