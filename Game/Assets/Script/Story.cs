using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Le scénario : quatre terres reliées par un équilibre fragile, chacune façonnée par une émotion.
/// Dans chaque terre, un premier donjon garde le Sceau ; le briser ouvre le donjon du Cœur, qu'il faut ranimer.
/// </summary>
public static class Story
{
    public class Land
    {
        public BiomeProfile.BiomeType biome;
        public Emotion emotion;

        /// <summary>« de la Colère », pour écrire « le Cœur de la Colère ».</summary>
        public string of;
        public string title;
        public Color color;

        // Identifiants des deux donjons ; ils figurent dans les sauvegardes.
        public string seal, heart;
        public string sealRoom, heartRoom;

        public bool SealBroken => Done(seal) || HeartAwake;
        public bool HeartAwake => Done(heart);

        private static bool Done(string dungeon) => GameProgress.Data.completedDungeons.Contains(dungeon);
    }

    public static readonly Land[] Lands =
    {
        new Land
        {
            biome = BiomeProfile.BiomeType.Fire, emotion = Emotion.Colere, of = "de la Colère", title = "La terre de feu",
            color = new Color(1f, 0.35f, 0.1f),
            seal = "DeepFire", sealRoom = "DonjonPieges", heart = "Fire", heartRoom = "DonjonArene"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Water, emotion = Emotion.Tristesse, of = "de la Tristesse", title = "La terre d'eau",
            color = new Color(0.25f, 0.55f, 1f),
            seal = "DeepWater", sealRoom = "DonjonCristaux", heart = "Water", heartRoom = "DonjonRunes"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Earth, emotion = Emotion.Joie, of = "de la Joie", title = "La terre des forêts",
            color = new Color(1f, 0.85f, 0.25f),
            seal = "DeepEarth", sealRoom = "DonjonMob", heart = "Earth", heartRoom = "Armure enigme"
        },
        new Land
        {
            biome = BiomeProfile.BiomeType.Air, emotion = Emotion.Stress, of = "du Stress", title = "La terre d'air",
            color = new Color(0.75f, 0.6f, 1f),
            seal = "DeepAir", sealRoom = "MirrorScene 1", heart = "Air", heartRoom = "MirrorScene 2"
        }
    };

    private static readonly Dictionary<string, string> rooms = new Dictionary<string, string>
    {
        { "DonjonPieges", "Salle des Pièges : Observe leur rythme avant d'avancer" },
        { "DonjonArene", "Arène de la Colère : Tiens bon jusqu'au gardien" },
        { "DonjonCristaux", "Salle des Cristaux : Rassemble-les pour ouvrir la grille" },
        { "DonjonRunes", "Salle des Souvenirs : Retiens l'ordre des runes" },
        { "DonjonMob", "Salle des Gardiens : Vaincs-les et ouvre leurs coffres" },
        { "Armure enigme", "Salle des Blasons : Le tableau au mur guide tes choix" },
        { "MirrorScene 1", "Salle des Reflets : Guide la lumière jusqu'au récepteur" },
        { "MirrorScene 2", "Salle des Reflets : Guide la lumière jusqu'au récepteur" }
    };

    public static int HeartsAwake => Lands.Count(l => l.HeartAwake);
    public static int SealsBroken => Lands.Count(l => l.SealBroken);

    public static Land Of(BiomeProfile.BiomeType biome) => Lands.First(l => l.biome == biome);

    /// <summary>Terre à laquelle appartient ce donjon, ou null hors d'un donjon.</summary>
    public static Land LandOf(string dungeon) => Lands.FirstOrDefault(l => l.seal == dungeon || l.heart == dungeon);

    public static bool IsHeart(string dungeon) => Lands.Any(l => l.heart == dungeon);

    /// <summary>Le donjon du Cœur reste fermé tant que le Sceau de sa terre tient.</summary>
    public static bool IsSealed(string dungeon) => IsHeart(dungeon) && !LandOf(dungeon).SealBroken;

    /// <summary>Salle propre à ce donjon.</summary>
    public static string RoomOf(string dungeon)
    {
        Land land = LandOf(dungeon);
        return land == null ? null : land.seal == dungeon ? land.sealRoom : land.heartRoom;
    }

    /// <summary>Nom de la salle et conseil, affichés en y entrant.</summary>
    public static string Introduce(string scene) => rooms.TryGetValue(scene, out string text) ? text : null;

    public static string Announce(string dungeon)
    {
        Land land = LandOf(dungeon);
        if (land == null)
            return "Donjon terminé";
        return land.heart == dungeon ? $"Cœur {land.of} ranimé : {HeartsAwake}/{Lands.Length}" : $"Sceau {land.of} brisé\nLe donjon du Cœur est ouvert";
    }

    /// <summary>Avancement de l'aventure, pour la liste des quêtes.</summary>
    public static string Journal()
    {
        string title = $"<color=#FFD166><b>Les quatre Cœurs</b></color> ({HeartsAwake}/{Lands.Length})\n";
        if (HeartsAwake == Lands.Length)
            return title + "L'équilibre est rétabli";
        return title + string.Join("\n", Lands.Where(l => !l.HeartAwake)
            .Select(l => (l.SealBroken ? "Ranime le Cœur " : "Brise le Sceau ") + l.of));
    }
}
