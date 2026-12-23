using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Le monde entier en version grossière et sans collision, pour voir au loin.
/// Les carrés couverts par une zone chargée sont retirés, donc rien ne se superpose.
/// </summary>
public class WorldHorizon : MonoBehaviour
{
    public const int CellSize = 5;

    private readonly Dictionary<Vector2Int, List<int>> quadsByChunk = new Dictionary<Vector2Int, List<int>>();
    private readonly List<int> triangles = new List<int>();
    private Mesh mesh;

    public void Build(WorldMap map, BiomeProfile[] biomes, int chunkSize, Material material)
    {
        int half = Mathf.CeilToInt(map.OuterRadius / chunkSize) * chunkSize / CellSize, count = half * 2;
        var samples = new WorldMap.Sample[count + 1, count + 1];
        var points = new GroundBuilder.Point[count + 1, count + 1];
        for (int x = 0; x <= count; x++)
            for (int z = 0; z <= count; z++)
            {
                samples[x, z] = map.At((x - half) * CellSize, (z - half) * CellSize);
                samples[x, z].height = Mathf.Max(samples[x, z].height, samples[x, z].biome == 3 ? WorldMap.VoidFloor : WorldMap.LiquidLevel);
                points[x, z] = new GroundBuilder.Point(map, biomes, samples[x, z], (x - half) * CellSize, (z - half) * CellSize);
            }

        var builder = new GroundBuilder();
        int quads = 0;
        for (int x = 0; x < count; x++)
        {
            for (int z = 0; z < count; z++)
            {
                WorldMap.Sample s = samples[x, z];
                if (s.radius < map.villageRadius + CellSize || s.radius > map.OuterRadius)
                    continue;
                float a = s.height, b = samples[x, z + 1].height, c = samples[x + 1, z + 1].height, d = samples[x + 1, z].height;
                int wx = (x - half) * CellSize, wz = (z - half) * CellSize;
                bool liquid = (a + b + c + d) * 0.25f < WorldMap.LiquidLevel + 0.8f && s.biome < 2;
                GroundBuilder.Point p00 = points[x, z], p01 = points[x, z + 1], p11 = points[x + 1, z + 1], p10 = points[x + 1, z];
                if (liquid)
                    builder.Plain(wx, wz, CellSize, p00, p01, p11, p10, s.biome, s.biome == 1 ? WorldPalette.DistantLava : WorldPalette.DistantWater);
                else
                    builder.Quad(wx, wz, CellSize, p00, p01, p11, p10, s.biome);

                var chunk = new Vector2Int(Mathf.FloorToInt(wx / (float)chunkSize), Mathf.FloorToInt(wz / (float)chunkSize));
                if (!quadsByChunk.TryGetValue(chunk, out List<int> list))
                    quadsByChunk[chunk] = list = new List<int>();
                list.Add(quads++ * 4);
            }
        }

        mesh = builder.ToMesh();
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var view = gameObject.AddComponent<MeshRenderer>();
        view.sharedMaterial = material;
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void HideUnder(ICollection<Vector2Int> loaded)
    {
        triangles.Clear();
        foreach (KeyValuePair<Vector2Int, List<int>> chunk in quadsByChunk)
        {
            if (loaded.Contains(chunk.Key))
                continue;
            foreach (int first in chunk.Value)
                GroundBuilder.AddTriangles(triangles, first);
        }
        mesh.SetTriangles(triangles, 0, false);
    }

    private void OnDestroy() => Destroy(mesh);
}
