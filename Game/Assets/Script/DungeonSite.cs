using UnityEngine;

/// <summary>Emplacement d'une entrée de donjon dans le monde.</summary>
public class DungeonSite
{
    public readonly string id;
    public readonly BiomeProfile.BiomeType biome;
    public readonly Vector3 position;

    public DungeonSite(string id, BiomeProfile.BiomeType biome, Vector3 position)
    {
        this.id = id;
        this.biome = biome;
        this.position = position;
    }
}
