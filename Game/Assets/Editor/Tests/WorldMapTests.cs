using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

/// <summary>Règles du monde généré, vérifiées sur le plan seul (sans scène, donc sur beaucoup de mondes).</summary>
public class WorldMapTests
{
    private const float Village = 59f;

    public static List<DungeonSite> Sites()
    {
        var sites = new List<DungeonSite>();
        foreach (float d in new[] { 100f, 200f })
        {
            string prefix = d < 150f ? "Deep" : "";
            sites.Add(new DungeonSite(prefix + "Fire", BiomeProfile.BiomeType.Fire, new Vector3(d, 0f, -d)));
            sites.Add(new DungeonSite(prefix + "Water", BiomeProfile.BiomeType.Water, new Vector3(-d, 0f, -d)));
            sites.Add(new DungeonSite(prefix + "Earth", BiomeProfile.BiomeType.Earth, new Vector3(d, 0f, d)));
            sites.Add(new DungeonSite(prefix + "Air", BiomeProfile.BiomeType.Air, new Vector3(-d, 0f, d)));
        }
        return sites;
    }

    /// <summary>Tout ce qu'on atteint à pied depuis le village : pente de 45° au plus, sans toucher eau, lave ni vide.</summary>
    public static bool[,] Walk(WorldMap map, out float[,] heights)
    {
        int half = Mathf.CeilToInt(map.OuterRadius), size = 2 * half + 1;
        heights = new float[size, size];
        for (int x = 0; x < size; x++)
            for (int z = 0; z < size; z++)
                heights[x, z] = map.At(x - half, z - half).height;

        var seen = new bool[size, size];
        var queue = new Queue<Vector2Int>();
        for (int i = 0; i < 360; i++)
        {
            var p = new Vector2Int(half + Mathf.RoundToInt(Mathf.Cos(i * Mathf.Deg2Rad) * (Village + 1f)),
                half + Mathf.RoundToInt(Mathf.Sin(i * Mathf.Deg2Rad) * (Village + 1f)));
            if (seen[p.x, p.y])
                continue;
            seen[p.x, p.y] = true;
            queue.Enqueue(p);
        }

        var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (queue.Count > 0)
        {
            Vector2Int p = queue.Dequeue();
            foreach (Vector2Int step in steps)
            {
                Vector2Int q = p + step;
                if (q.x < 0 || q.y < 0 || q.x >= size || q.y >= size || seen[q.x, q.y])
                    continue;
                if (new Vector2(q.x - half, q.y - half).magnitude < Village - 1f)
                    continue;
                if (heights[q.x, q.y] < WorldMap.DryLevel || heights[q.x, q.y] > heights[p.x, p.y] && Slope(heights, p, q) > 1f)
                    continue;
                seen[q.x, q.y] = true;
                queue.Enqueue(q);
            }
        }
        return seen;
    }

    /// <summary>
    /// Pente du sol le long d'un pas : la plus douce des deux faces qui le bordent. Regarder seulement la hauteur
    /// gagnée laisserait monter une falaise en la longeant, ce que le personnage ne peut pas faire.
    /// </summary>
    private static float Slope(float[,] h, Vector2Int p, Vector2Int q)
    {
        Vector2Int step = q - p, side = new Vector2Int(step.y, step.x);
        float along = h[q.x, q.y] - h[p.x, p.y], best = float.MaxValue;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            int x = p.x + side.x * sign, z = p.y + side.y * sign;
            if (x < 0 || z < 0 || x >= h.GetLength(0) || z >= h.GetLength(1))
                continue;
            float across = h[x, z] - h[p.x, p.y];
            best = Mathf.Min(best, Mathf.Sqrt(along * along + across * across));
        }
        return best;
    }

    [Test]
    public void EveryDungeonAndCamp_CanBeReachedOnFoot([Values(7, 1234, 20011, 48213, 77777, 99001, 3, 555, 31337, 64000)] int seed)
    {
        var map = new WorldMap(seed, Village, Sites());
        bool[,] seen = Walk(map, out _);
        int half = Mathf.CeilToInt(map.OuterRadius);
        foreach (DungeonSite site in map.sites)
            Assert.IsTrue(seen[half + (int)site.position.x, half + (int)site.position.z], $"donjon {site.id}");
        foreach (WorldMap.Camp camp in map.camps)
            Assert.IsTrue(seen[half + Mathf.RoundToInt(camp.position.x), half + Mathf.RoundToInt(camp.position.z)], $"campement {camp.position}");
        Assert.GreaterOrEqual(map.camps.Count, 8, "campements placés");

        // Les souvenirs : trois par terre, tous accessibles, à l'écart des combats.
        for (int land = 0; land < 4; land++)
            Assert.AreEqual(WorldMap.SouvenirsPerLand, map.souvenirs.Count(s => s.biome == land), $"souvenirs de la terre {land}");
        foreach (WorldMap.Souvenir souvenir in map.souvenirs)
        {
            Assert.IsTrue(seen[half + Mathf.RoundToInt(souvenir.position.x), half + Mathf.RoundToInt(souvenir.position.z)], $"souvenir {souvenir.position}");
            Assert.AreEqual(souvenir.biome, map.At(souvenir.position.x, souvenir.position.z).biome);
            Assert.Greater(map.At(souvenir.position.x, souvenir.position.z).camp, 15f, "loin des campements");
        }

        // Les épreuves : une émotion et un cauchemar par terre, sur un sol plat où l'on entre à pied.
        for (int land = 0; land < 4; land++)
            CollectionAssert.AreEqual(new[] { 0, 1 }, map.trials.Where(t => t.biome == land).Select(t => t.kind), $"épreuves de la terre {land}");
        foreach (WorldMap.Trial trial in map.trials)
        {
            Vector3 p = trial.position;
            WorldMap.Sample middle = map.At(p.x, p.z);
            Assert.IsTrue(seen[half + Mathf.RoundToInt(p.x), half + Mathf.RoundToInt(p.z)], $"épreuve {p}");
            Assert.AreEqual(trial.biome, middle.biome);
            Assert.Greater(middle.camp, 20f, "loin des campements");
            Assert.Greater(middle.site, 25f, "loin des donjons");
            Assert.IsTrue(map.souvenirs.All(s => Vector2.Distance(new Vector2(s.position.x, s.position.z), new Vector2(p.x, p.z)) > 15f), "loin des souvenirs");
            for (int i = 0; i < 12; i++)
            {
                Vector3 edge = p + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * TrialSite.Radius;
                Assert.AreEqual(p.y, map.At(edge.x, edge.z).height, 0.35f, "sol plat");
            }
        }

        // On passe d'un biome à l'autre par les cols, pas en escaladant.
        for (int x = -half; x <= half; x++)
            for (int z = -half; z <= half; z++)
                if (seen[half + x, half + z] && map.At(x, z).border < 6f)
                    Assert.Less(map.At(x, z).height, 20f, $"crête accessible en {x}, {z}");

        // La muraille du bout du monde ne se franchit pas.
        for (int i = 0; i < 720; i++)
        {
            float a = i * 0.5f * Mathf.Deg2Rad, r = map.OuterRadius - 3f;
            Assert.IsFalse(seen[half + Mathf.RoundToInt(Mathf.Cos(a) * r), half + Mathf.RoundToInt(Mathf.Sin(a) * r)], "sortie du monde");
        }
    }

    [Test]
    public void SameSeed_GivesTheSameWorld_AndOthersDiffer()
    {
        var a = new WorldMap(4242, Village, Sites());
        var b = new WorldMap(4242, Village, Sites());
        var c = new WorldMap(4243, Village, Sites());
        int different = 0;
        for (int i = 0; i < 400; i++)
        {
            float x = i % 20 * 27f - 260f, z = i / 20 * 27f - 260f;
            Assert.AreEqual(a.At(x, z).height, b.At(x, z).height);
            if (Mathf.Abs(a.At(x, z).height - c.At(x, z).height) > 0.05f)
                different++;
        }
        Assert.Greater(different, 200);
        CollectionAssert.AreEqual(a.camps.Select(p => p.position), b.camps.Select(p => p.position));
        CollectionAssert.AreEqual(a.souvenirs.Select(p => p.position), b.souvenirs.Select(p => p.position));
        CollectionAssert.AreEqual(a.trials.Select(p => p.position), b.trials.Select(p => p.position));
    }
}
