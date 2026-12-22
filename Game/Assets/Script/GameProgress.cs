using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class ProgressData
{
    public List<string> completedDungeons = new List<string>();
    public List<string> completedRooms = new List<string>();
    public List<string> collectedPickups = new List<string>();
    public bool victoryShown;
    public string heroClass;

    /// <summary>A dormi : endurance récupérée plus vite jusqu'au retour à la maison.</summary>
    public bool rested;

    /// <summary>Graine du monde de cette partie, 0 tant qu'il n'a pas été créé.</summary>
    public int worldSeed;
}

/// <summary>Progression globale de la partie, écrite avec chaque sauvegarde.</summary>
public static class GameProgress
{
    public const int DungeonCount = 8;

    /// <summary>Or versé la première fois qu'un donjon est terminé.</summary>
    public const int DungeonGold = 400;

    private static ProgressData data;

    /// <summary>Donjon en cours, vide hors d'un donjon. Volontairement non sauvegardé.</summary>
    public static string CurrentDungeon { get; set; }

    public static ProgressData Data
    {
        get
        {
            if (data == null)
                data = SaveManager.LoadGame()?.progress ?? new ProgressData();
            return data;
        }
    }

    public static bool AllDungeonsCompleted => Data.completedDungeons.Count >= DungeonCount;

    public static void Reset()
    {
        data = new ProgressData();
        CurrentDungeon = null;
    }

    /// <summary>Oublie l'état en mémoire : il sera relu depuis la sauvegarde.</summary>
    public static void Reload()
    {
        data = null;
        CurrentDungeon = null;
    }

    /// <summary>Tire une salle au hasard, en privilégiant celles qui ne sont pas encore terminées.</summary>
    public static string PickRoom(string[] rooms)
    {
        string[] remaining = rooms.Where(r => !Data.completedRooms.Contains(r)).ToArray();
        string[] pool = remaining.Length > 0 ? remaining : rooms;
        return pool[UnityEngine.Random.Range(0, pool.Length)];
    }

    /// <summary>Valide le donjon en cours. Renvoie vrai s'il ne l'était pas déjà.</summary>
    public static bool CompleteCurrentDungeon(string room)
    {
        if (!Data.completedRooms.Contains(room))
            Data.completedRooms.Add(room);

        string dungeon = CurrentDungeon;
        CurrentDungeon = null;
        if (string.IsNullOrEmpty(dungeon) || Data.completedDungeons.Contains(dungeon))
            return false;

        Data.completedDungeons.Add(dungeon);
        return true;
    }
}
