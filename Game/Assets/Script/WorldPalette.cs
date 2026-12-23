using System.Collections.Generic;
using UnityEngine;

/// <summary>Couleurs des terres. Les motifs du sol, eux, sont dessinés par le shader WorldGround.</summary>
public static class WorldPalette
{
    private static readonly Color Obsidian = new Color(0.17f, 0.17f, 0.22f).linear;
    private static readonly Color Sand = new Color(0.78f, 0.68f, 0.44f).linear;
    private static readonly Color SeaBed = new Color(0.12f, 0.3f, 0.36f).linear;
    private static readonly Color Burnt = new Color(0.1f, 0.02f, 0.02f).linear;
    private static readonly Color Abyss = new Color(0.3f, 0.38f, 0.5f).linear;

    public static readonly Color DistantWater = new Color(0.16f, 0.36f, 0.62f).linear;
    public static readonly Color DistantLava = new Color(0.9f, 0.36f, 0.08f).linear;

    /// <summary>Les teintes des biomes sont très vives : sous le soleil du jeu, elles brûlent l'image.</summary>
    private static Color Soften(Color color) => Color.Lerp(color, Color.white * color.grayscale, 0.3f) * 0.5f;

    /// <summary>Teinte des arbres et rochers, dans l'ordre Eau, Feu, Forêts, Air : les mêmes modèles, quatre paysages.</summary>
    private static readonly Color[] Tints =
    {
        new Color(0.85f, 1f, 1f), new Color(0.62f, 0.27f, 0.2f), new Color(1.25f, 0.92f, 0.6f), new Color(0.95f, 0.88f, 1.5f)
    };

    private static readonly Dictionary<(Material, int), Material> tinted = new Dictionary<(Material, int), Material>();

    public static Material Tinted(Material source, int land)
    {
        if (tinted.TryGetValue((source, land), out Material copy) && copy != null)
            return copy;
        copy = new Material(source) { name = $"{source.name} ({land})" };
        copy.SetColor("_BaseColor", source.GetColor("_BaseColor") * Tints[land]);
        return tinted[(source, land)] = copy;
    }

    /// <summary>Dit aux shaders la couleur de chaque terre, et lesquelles revivent depuis que leur Cœur bat.</summary>
    /// <param name="biomes">Dans l'ordre Eau, Feu, Terre, Air.</param>
    public static void ShowLands(BiomeProfile[] biomes)
    {
        var glow = new Vector4[biomes.Length];
        var life = new float[biomes.Length];
        for (int i = 0; i < biomes.Length; i++)
        {
            Story.Land land = Story.Of(biomes[i].type);
            glow[i] = land.color.linear;
            life[i] = land.HeartAwake ? 1f : 0f;
        }
        Shader.SetGlobalVectorArray("_LandGlow", glow);
        Shader.SetGlobalFloatArray("_LandLife", life);
    }

    public static Color Ground(WorldMap map, BiomeProfile biome, WorldMap.Sample s, float x, float z)
    {
        float grain = map.Noise(14, x, z, 0.35f), patch = map.Noise(15, x, z, 0.05f);
        Color color = Soften(biome.baseGroundColor) * Mathf.Lerp(0.7f, 1.15f, patch);

        bool wall = s.border < 12f || s.radius > map.limitRadius;
        if (s.height < WorldMap.LiquidLevel)
            color = biome.type == BiomeProfile.BiomeType.Water ? SeaBed : biome.type == BiomeProfile.BiomeType.Fire ? Burnt : Abyss;
        else if (wall && s.height > 2f)
            color = Obsidian * Mathf.Lerp(0.8f, 1.5f, Mathf.Clamp01(s.height / 38f));
        else if (biome.type == BiomeProfile.BiomeType.Water && s.height < 1.3f)
            color = Sand;

        color *= Mathf.Lerp(0.9f, 1.1f, grain);
        color.a = 1f;
        return color;
    }
}

/// <summary>Assemble un sol à facettes : quatre sommets par carré, donc une arête nette, mais des couleurs qui se fondent.</summary>
public class GroundBuilder
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<Vector4> data = new List<Vector4>();
    private readonly List<int> triangles = new List<int>();

    public bool IsEmpty => vertices.Count == 0;

    /// <summary>Ce que le shader du sol a besoin de savoir en un point.</summary>
    public struct Point
    {
        public float height;
        public Color color;
        public float trail, site, camp;

        public Point(WorldMap map, BiomeProfile[] biomes, WorldMap.Sample s, float x, float z)
        {
            height = s.height;
            color = WorldPalette.Ground(map, biomes[s.biome], s, x, z);
            // Pas de sentier dessiné sur la muraille du bout du monde.
            trail = s.radius < map.limitRadius ? s.trail : 100f;
            site = Mathf.Min(s.site, 100f);
            camp = Mathf.Min(s.camp, 100f);
        }
    }

    /// <summary>Carré uni, sans motif : l'eau et la lave vues de loin.</summary>
    public void Plain(float x, float z, float width, Point p00, Point p01, Point p11, Point p10, int land, Color color)
    {
        color.a = 0f;
        p00.color = p01.color = p11.color = p10.color = color;
        Quad(x, z, width, p00, p01, p11, p10, land);
    }

    public void Quad(float x, float z, float width, Point p00, Point p01, Point p11, Point p10, int land)
    {
        float h00 = p00.height, h01 = p01.height, h11 = p11.height, h10 = p10.height;
        int first = vertices.Count;
        vertices.Add(new Vector3(x, h00, z));
        vertices.Add(new Vector3(x, h01, z + width));
        vertices.Add(new Vector3(x + width, h11, z + width));
        vertices.Add(new Vector3(x + width, h10, z));
        Describe(p00, land);
        Describe(p01, land);
        Describe(p11, land);
        Describe(p10, land);
        AddTriangles(triangles, first);
    }

    private void Describe(Point point, int land)
    {
        colors.Add(point.color);
        data.Add(new Vector4(point.trail, point.site, point.camp, land));
    }

    public static void AddTriangles(List<int> list, int first)
    {
        list.Add(first); list.Add(first + 1); list.Add(first + 2);
        list.Add(first); list.Add(first + 2); list.Add(first + 3);
    }

    /// <summary>Pente d'un carré : 1 vaut 45°.</summary>
    public static float Steepness(float h00, float h01, float h11, float h10, float width) =>
        (Mathf.Max(h00, h01, Mathf.Max(h11, h10)) - Mathf.Min(h00, h01, Mathf.Min(h11, h10))) / (width * 1.414f);

    public Mesh ToMesh()
    {
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0, data);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
