using System.Collections.Generic;
using UnityEngine;

/// <summary>Couleur du sol selon le biome, la pente, l'altitude et les sentiers.</summary>
public static class WorldPalette
{
    private static readonly Color Obsidian = new Color(0.17f, 0.17f, 0.22f).linear;
    private static readonly Color Path = new Color(0.52f, 0.4f, 0.26f).linear;
    private static readonly Color Sand = new Color(0.78f, 0.68f, 0.44f).linear;
    private static readonly Color SeaBed = new Color(0.12f, 0.3f, 0.36f).linear;
    private static readonly Color Burnt = new Color(0.1f, 0.02f, 0.02f).linear;
    private static readonly Color Abyss = new Color(0.3f, 0.38f, 0.5f).linear;

    public static readonly Color DistantWater = new Color(0.16f, 0.36f, 0.62f).linear;
    public static readonly Color DistantLava = new Color(0.9f, 0.36f, 0.08f).linear;

    /// <summary>Les teintes des biomes sont très vives : sous le soleil du jeu, elles brûlent l'image.</summary>
    private static Color Soften(Color color) => Color.Lerp(color, Color.white * color.grayscale, 0.3f) * 0.5f;

    public static Color Ground(WorldMap map, BiomeProfile biome, WorldMap.Sample s, float x, float z, float steepness)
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
        else if (steepness > 1.1f)
            color = Color.Lerp(color, Color.grey, 0.35f) * 0.62f;

        // Bords irréguliers : le grain décale légèrement chaque limite.
        float ragged = (grain - 0.5f) * 3f;
        if (s.site + ragged * 2f < 16f)
            color = Soften(biome.dungeonZoneColor);
        else if (s.camp + ragged < 7f)
            color = Color.Lerp(Path, Soften(biome.eventZoneColor), 0.4f);
        else if (s.trail + ragged < 2.7f && s.radius < map.limitRadius)
            color = Path * Mathf.Lerp(0.85f, 1.1f, patch);

        color *= Mathf.Lerp(0.9f, 1.1f, grain);
        color.a = 1f;
        return color;
    }
}

/// <summary>Assemble un sol à facettes : quatre sommets par carré, donc une couleur nette par carré.</summary>
public class GroundBuilder
{
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> triangles = new List<int>();

    public bool IsEmpty => vertices.Count == 0;

    public void Quad(float x, float z, float width, float h00, float h01, float h11, float h10, Color color)
    {
        int first = vertices.Count;
        vertices.Add(new Vector3(x, h00, z));
        vertices.Add(new Vector3(x, h01, z + width));
        vertices.Add(new Vector3(x + width, h11, z + width));
        vertices.Add(new Vector3(x + width, h10, z));
        for (int i = 0; i < 4; i++)
            colors.Add(color);
        AddTriangles(triangles, first);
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
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
