using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Petites plantes de chaque terre, modelées ici : quelques facettes chacune, balancées par le vent (shader WorldFlora).
/// </summary>
public static class WorldFlora
{
    private static Mesh[][] lands;
    private static Mesh[] shore;
    private static Material material;

    public static Material Material => material != null ? material : material = Resources.Load<Material>("Flore");

    /// <param name="land">Eau, Feu, Forêts, Air.</param>
    /// <param name="kind">Tirage de 0 à 1.</param>
    public static Mesh Pick(int land, float height, double kind)
    {
        // Les meshes créés en jeu disparaissent quand on quitte le mode Play de l'éditeur.
        if (lands == null || lands[0][0] == null)
            Grow();
        Mesh[] list = land == 0 && height < 1.4f ? shore : lands[land];
        return list[Mathf.Min((int)(kind * list.Length), list.Length - 1)];
    }

    private static void Grow()
    {
        Color leaf = new Color(0.2f, 0.42f, 0.1f), pale = new Color(0.62f, 0.66f, 0.8f), char_ = new Color(0.07f, 0.055f, 0.06f);
        lands = new[]
        {
            new[]
            {
                Flower(leaf, new Color(0.95f, 0.95f, 1f), new Color(1f, 0.75f, 0.15f), 3, 0f),
                Flower(leaf, new Color(0.3f, 0.45f, 0.95f), new Color(1f, 0.95f, 0.7f), 4, 0f),
                Flower(leaf, new Color(0.95f, 0.5f, 0.7f), new Color(1f, 0.85f, 0.4f), 2, 0f),
                Tuft(leaf, new Color(0.45f, 0.75f, 0.2f), 9, 0.45f)
            },
            new[]
            {
                Crystal(char_, new Color(1f, 0.35f, 0.06f), 0f, 2.2f),
                Tuft(char_, new Color(0.9f, 0.28f, 0.05f), 7, 0.4f, 1.6f),
                Flower(char_, new Color(0.85f, 0.12f, 0.05f), new Color(1f, 0.6f, 0.1f), 2, 1.4f),
                Tuft(char_, new Color(0.2f, 0.16f, 0.16f), 8, 0.5f)
            },
            new[]
            {
                Mushrooms(new Color(0.8f, 0.13f, 0.08f)),
                Mushrooms(new Color(0.75f, 0.45f, 0.15f)),
                Fern(new Color(0.16f, 0.4f, 0.1f), new Color(0.4f, 0.65f, 0.15f)),
                Fern(new Color(0.4f, 0.3f, 0.06f), new Color(0.85f, 0.5f, 0.1f)),
                Flower(leaf, new Color(1f, 0.8f, 0.15f), new Color(0.7f, 0.35f, 0.05f), 3, 0f)
            },
            new[]
            {
                Flower(pale * 0.7f, new Color(0.7f, 0.55f, 1f), Color.white, 3, 1.1f),
                Tuft(pale * 0.6f, new Color(0.85f, 0.88f, 1f), 11, 0.6f),
                FloatingStones(new Color(0.42f, 0.42f, 0.55f), new Color(0.7f, 0.55f, 1f)),
                Tuft(pale * 0.55f, new Color(0.7f, 0.65f, 0.95f), 8, 0.4f)
            }
        };
        shore = new[]
        {
            Reeds(new Color(0.3f, 0.42f, 0.14f), new Color(0.3f, 0.17f, 0.07f)),
            Tuft(new Color(0.42f, 0.44f, 0.18f), new Color(0.75f, 0.7f, 0.35f), 8, 0.5f),
            Shells(new Color(0.95f, 0.8f, 0.72f))
        };
    }

    // ---------------------------------------------------------------- Modèles

    private static Mesh Flower(Color stem, Color petal, Color heart, int count, float glow)
    {
        var shape = new Shape(count);
        for (int i = 0; i < count; i++)
        {
            Vector3 foot = shape.Around(0.28f), top = foot + new Vector3(shape.Range(-0.08f, 0.08f), shape.Range(0.3f, 0.5f), shape.Range(-0.08f, 0.08f));
            shape.Blade(foot, top, 0.018f, stem, stem * 1.4f, 0.8f);
            shape.Blade(foot, foot + shape.Around(0.12f) + Vector3.up * 0.16f, 0.03f, stem, stem * 1.5f, 0.3f);
            for (int p = 0; p < 5; p++)
            {
                Quaternion turn = Quaternion.Euler(0f, p * 72f + i * 30f, 0f);
                Vector3 a = top + turn * new Vector3(-0.05f, 0.03f, 0.075f), b = top + turn * new Vector3(0.05f, 0.03f, 0.075f), c = top + turn * new Vector3(0f, 0.045f, 0.13f);
                shape.Face(top, a, c, petal, 0.8f, glow);
                shape.Face(top, c, b, petal * 0.88f, 0.8f, glow);
            }
            for (int p = 0; p < 4; p++)
            {
                Quaternion turn = Quaternion.Euler(0f, p * 90f, 0f);
                shape.Face(top + Vector3.up * 0.055f, top + turn * new Vector3(0.035f, 0.02f, 0.035f), top + turn * new Vector3(-0.035f, 0.02f, 0.035f), heart, 0.8f, glow);
            }
        }
        return shape.ToMesh();
    }

    private static Mesh Tuft(Color foot, Color tip, int blades, float height, float glow = 0f)
    {
        var shape = new Shape(blades + (int)(height * 100f));
        for (int i = 0; i < blades; i++)
        {
            Vector3 p = shape.Around(0.16f);
            shape.Blade(p, p * 2.2f + Vector3.up * shape.Range(height * 0.55f, height), 0.028f, foot, tip, 1f, glow);
        }
        return shape.ToMesh();
    }

    private static Mesh Reeds(Color blade, Color head)
    {
        var shape = new Shape(5);
        for (int i = 0; i < 7; i++)
        {
            Vector3 p = shape.Around(0.25f), top = p * 1.25f + Vector3.up * shape.Range(0.8f, 1.35f);
            shape.Blade(p, top, 0.03f, blade, blade * 1.5f, 0.9f);
            if (i % 2 == 0)
                shape.Cone(top - Vector3.up * 0.2f, 0.035f, 0.26f, 5, head, 0.8f, 0f);
        }
        return shape.ToMesh();
    }

    private static Mesh Shells(Color color)
    {
        var shape = new Shape(8);
        for (int i = 0; i < 4; i++)
            shape.Cone(shape.Around(0.35f) + Vector3.up * 0.02f, shape.Range(0.05f, 0.09f), 0.05f, 6, color * shape.Range(0.8f, 1.05f), 0f, 0f);
        return shape.ToMesh();
    }

    private static Mesh Crystal(Color stone, Color ember, float sway, float glow)
    {
        var shape = new Shape(12);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = shape.Around(0.24f), lean = p * 0.9f;
            float radius = shape.Range(0.06f, 0.12f), height = shape.Range(0.25f, 0.65f);
            for (int k = 0; k < 5; k++)
            {
                Vector3 a = p + Quaternion.Euler(0f, k * 72f, 0f) * Vector3.forward * radius, b = p + Quaternion.Euler(0f, k * 72f + 72f, 0f) * Vector3.forward * radius;
                bool hot = (k + i) % 3 == 0;
                shape.Face(a, p + lean + Vector3.up * height, b, hot ? ember : stone * shape.Range(0.8f, 1.6f), sway, hot ? glow : 0f);
            }
        }
        return shape.ToMesh();
    }

    private static Mesh Mushrooms(Color cap)
    {
        var shape = new Shape(3);
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = shape.Around(0.24f);
            float height = shape.Range(0.1f, 0.26f), radius = height * 0.55f;
            shape.Cone(p, height * 0.22f, height * 1.3f, 5, new Color(0.88f, 0.82f, 0.7f), 0f, 0f);
            shape.Cone(p + Vector3.up * height * 0.8f, radius, height * 0.55f, 7, cap, 0f, 0f);
            for (int k = 0; k < 3; k++)
                shape.Cone(p + new Vector3(0f, height * 0.97f, 0f) + Quaternion.Euler(0f, k * 120f + i * 40f, 0f) * Vector3.forward * radius * 0.62f,
                    radius * 0.17f, radius * 0.16f, 4, new Color(0.95f, 0.92f, 0.85f), 0f, 0f);
        }
        return shape.ToMesh();
    }

    private static Mesh Fern(Color foot, Color tip)
    {
        var shape = new Shape(6);
        for (int i = 0; i < 7; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 51f + shape.Range(-12f, 12f), 0f) * Vector3.forward * shape.Range(0.3f, 0.48f);
            Vector3 middle = way * 0.55f + Vector3.up * shape.Range(0.26f, 0.36f), end = way + Vector3.up * 0.16f, side = Vector3.Cross(way, Vector3.up).normalized * 0.075f;
            shape.Face(Vector3.zero, middle - side, middle + side, Color.Lerp(foot, tip, 0.35f), 0.4f, 0f);
            shape.Face(middle - side, end, middle + side, tip, 0.6f, 0f);
        }
        return shape.ToMesh();
    }

    private static Mesh FloatingStones(Color stone, Color light)
    {
        var shape = new Shape(9);
        for (int i = 0; i < 3; i++)
        {
            Vector3 p = shape.Around(0.35f) + Vector3.up * shape.Range(0.45f, 1.1f);
            float radius = shape.Range(0.07f, 0.17f);
            shape.Cone(p, radius, radius * 0.9f, 5, stone * 1.25f, -1f, 0f);
            shape.Cone(p, radius, -radius * 1.8f, 5, i == 1 ? light : stone * 0.8f, -1f, i == 1 ? 1.2f : 0f);
        }
        return shape.ToMesh();
    }

    /// <summary>Assemble des facettes. Chaque sommet porte sa couleur, sa souplesse au vent et sa lueur.</summary>
    public class Shape
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<Vector2> motion = new List<Vector2>();
        private readonly System.Random random;

        public Shape(int seed) => random = new System.Random(seed);

        public float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public Vector3 Around(float radius) =>
            Quaternion.Euler(0f, Range(0f, 360f), 0f) * Vector3.forward * (radius * Mathf.Sqrt(Range(0.05f, 1f)));

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color color, float sway, float glow = 0f)
        {
            Add(a, color, sway, glow);
            Add(b, color, sway, glow);
            Add(c, color, sway, glow);
        }

        public void Blade(Vector3 foot, Vector3 tip, float width, Color low, Color high, float sway, float glow = 0f)
        {
            Vector3 side = Vector3.Cross(tip - foot, Quaternion.Euler(0f, Range(0f, 180f), 0f) * Vector3.forward).normalized * width;
            Add(foot - side, low, sway, 0f);
            Add(tip, high, sway, glow);
            Add(foot + side, low, sway, 0f);
        }

        public void Cone(Vector3 foot, float radius, float height, int sides, Color color, float sway, float glow)
        {
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = foot + Quaternion.Euler(0f, i * 360f / sides, 0f) * Vector3.forward * radius;
                Vector3 b = foot + Quaternion.Euler(0f, (i + 1) * 360f / sides, 0f) * Vector3.forward * radius;
                Vector3 top = foot + Vector3.up * height;
                if (height > 0f)
                    Face(a, top, b, color, sway, glow);
                else
                    Face(a, b, top, color, sway, glow);
            }
        }

        private void Add(Vector3 p, Color color, float sway, float glow)
        {
            vertices.Add(p);
            color = color.linear;
            color.a = 1f;
            colors.Add(color);
            // Le pied reste planté ; une souplesse négative fait flotter l'ensemble.
            motion.Add(new Vector2(sway < 0f ? sway : sway * Mathf.Clamp01(p.y * 2f), glow));
        }

        public Mesh ToMesh()
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = i;
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, motion);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
