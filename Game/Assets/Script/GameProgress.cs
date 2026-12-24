using System;
using System.Collections.Generic;

[Serializable]
public class ProgressData
{
    public List<string> completedDungeons = new List<string>();
    public List<string> completedRooms = new List<string>();
    public List<string> collectedPickups = new List<string>();
    public string heroClass;

    /// <summary>Souvenirs de la vraie vie retrouvés dans les quatre terres.</summary>
    public List<string> souvenirs = new List<string>();

    /// <summary>Épreuves gagnées dans les quatre terres.</summary>
    public List<string> trials = new List<string>();

    /// <summary>Services demandés par les habitants.</summary>
    public List<FavorState> favors = new List<FavorState>();

    /// <summary>Ce qu'ils ont déjà raconté depuis qu'un Cœur bat.</summary>
    public List<string> newsHeard = new List<string>();

    public int monstersSlain, blowsParried, plantsPicked;

    /// <summary>Parties du monde déjà vues, une par caractère (voir WorldAtlas).</summary>
    public string seenLands;

    public bool prologueRead;

    /// <summary>A écouté Kael, qui explique l'aventure.</summary>
    public bool welcomed;

    /// <summary>Sceau de la dernière terre visitée : le repère y mène.</summary>
    public string guidedLand;

    /// <summary>La maison est entièrement rangée.</summary>
    public bool homeTidied;

    /// <summary>Énergie mentale, -1 tant qu'elle n'a pas été calculée.</summary>
    public int energy = -1;

    /// <summary>Pas déjà franchis dans la vraie vie.</summary>
    public int stepsTaken;

    /// <summary>Forces nées de ces pas et déjà annoncées au Refuge.</summary>
    public int boonsTold;

    public int dungeonsSinceRest;
    public float playedSinceRest;

    /// <summary>Date et heure réelles de la dernière sauvegarde.</summary>
    public string lastPlayed;

    /// <summary>Jour du dernier repas en famille.</summary>
    public string lastMeal;

    /// <summary>Appels de la famille : ceux qui ont eu lieu, et parmi eux ceux auxquels il a répondu.</summary>
    public int callsReceived;
    public int callsAnswered;

    /// <summary>Temps passé loin de la maison depuis le dernier appel.</summary>
    public float awaySinceCall;

    /// <summary>Message laissé par le dernier appel manqué, vide une fois écouté.</summary>
    public string voicemail;

    public int wavesLost;
    public bool waveWon;

    /// <summary>La porte d'entrée a été ouverte : l'histoire est finie.</summary>
    public bool wentOutside;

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

    /// <summary>Retient qu'une salle est résolue, même si son donjon n'est pas fini.</summary>
    public static void CompleteRoom(string room)
    {
        if (!Data.completedRooms.Contains(room))
            Data.completedRooms.Add(room);
    }

    /// <summary>Valide le donjon en cours. Renvoie vrai s'il ne l'était pas déjà.</summary>
    public static bool CompleteCurrentDungeon(string room)
    {
        CompleteRoom(room);

        string dungeon = CurrentDungeon;
        CurrentDungeon = null;
        if (string.IsNullOrEmpty(dungeon) || Data.completedDungeons.Contains(dungeon))
            return false;

        Data.completedDungeons.Add(dungeon);
        Mind.Change(Story.IsHeart(dungeon) ? Mind.Heart : Mind.Seal);
        Data.dungeonsSinceRest++;
        return true;
    }
}
