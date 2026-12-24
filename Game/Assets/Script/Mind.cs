using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Énergie mentale de celui qui joue au Refuge. Chaque réussite là-bas lui en rend un peu,
/// et l'aide à faire un pas dans sa vraie vie. Trop de donjons sans dormir la freinent.
/// </summary>
public static class Mind
{
    public const int Max = 100;
    public const int Seal = 5, Heart = 8, Friend = 1, Village = 4, Tidying = 5, Meal = 3, Call = 6, Memory = 1, AllMemories = 3, Trial = 1, Defeat = -3;

    /// <summary>Temps de jeu qui éloigne autant de la vraie vie qu'un donjon.</summary>
    private const float SecondsPerDrift = 1800f;

    /// <summary>Heures loin du jeu qui valent une vraie nuit.</summary>
    private const float HoursAwayToRest = 8f;

    private const int Start = 10;

    private static readonly (int energy, string text)[] Steps =
    {
        (15, "Aujourd'hui, j'ai réussi à ouvrir ma fenêtre."),
        (30, "J'ai répondu à un message."),
        (45, "J'ai cuisiné un vrai repas. Avec une casserole et tout."),
        (60, "J'ai rappelé maman. On a parlé une heure."),
        (75, "Je suis sorti acheter du pain. J'ai dit bonjour.")
    };

    public static int Energy
    {
        get
        {
            ProgressData data = GameProgress.Data;
            // Partie commencée avant l'énergie mentale : ses donjons comptent aussi.
            if (data.energy < 0)
                data.energy = Mathf.Min(Max, Start + data.completedDungeons.Count * (Seal + Heart) / 2);
            return data.energy;
        }
    }

    /// <summary>Fuite depuis la dernière nuit, de 0 à 3 : chaque donjon ou chaque demi-heure de jeu compte.</summary>
    private static int Drift => Mathf.Clamp(
        Mathf.Max(GameProgress.Data.dungeonsSinceRest, (int)(GameProgress.Data.playedSinceRest / SecondsPerDrift)), 0, 3);

    public static bool Tired => Drift == 3;

    /// <summary>À quel point les deux mondes se mélangent. Une fois sorti de chez lui, il ne fuit plus.</summary>
    public static int Blur => GameProgress.Data.wentOutside ? 0 : Drift;

    /// <summary>Ajoute ou retire de l'énergie. La fatigue divise les gains par deux.</summary>
    public static void Change(int amount)
    {
        int energy = Energy;
        if (amount > 0 && Tired)
            amount = (amount + 1) / 2;
        GameProgress.Data.energy = Mathf.Clamp(energy + amount, 0, Max);
    }

    public static void Rest()
    {
        GameProgress.Data.dungeonsSinceRest = 0;
        GameProgress.Data.playedSinceRest = 0f;
    }

    /// <summary>À l'ouverture du jeu : le temps passé ailleurs repose. Renvoie le nombre de jours d'absence.</summary>
    public static int WelcomeBack()
    {
        ProgressData data = GameProgress.Data;
        if (!System.DateTime.TryParse(data.lastPlayed, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out System.DateTime last))
            return 0;
        if ((GameClock.Now - last).TotalHours >= HoursAwayToRest)
            Rest();
        return Mathf.Max(0, (GameClock.Now.Date - last.Date).Days);
    }

    /// <summary>Pas franchis dans la vraie vie depuis la dernière fois, dans l'ordre.</summary>
    public static List<string> TakeNewSteps()
    {
        var steps = new List<string>();
        while (GameProgress.Data.stepsTaken < Steps.Length && Energy >= Steps[GameProgress.Data.stepsTaken].energy)
            steps.Add($"<color=#FFD166>{Steps[GameProgress.Data.stepsTaken++].text}</color>");
        return steps;
    }
}
