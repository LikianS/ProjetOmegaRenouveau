using System;
using UnityEngine;

/// <summary>Le Refuge vit à l'heure réelle : celle de l'ordinateur du joueur.</summary>
public static class GameClock
{
    // Le soleil se lève à 7 h et se couche à 21 h.
    private const float Sunrise = 7f, Sunset = 21f;

    /// <summary>Remplaçable par les tests.</summary>
    public static Func<DateTime> Source = () => DateTime.Now;

    public static DateTime Now => Source();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSource() => Source = () => DateTime.Now;

    /// <summary>Position du soleil : 0 à minuit, 0,25 au lever, 0,5 au zénith, 0,75 au coucher.</summary>
    public static float TimeOfDay
    {
        get
        {
            float hour = (float)Now.TimeOfDay.TotalHours;
            if (hour >= Sunrise && hour < Sunset)
                return 0.25f + 0.5f * (hour - Sunrise) / (Sunset - Sunrise);
            float night = (hour - Sunset + 24f) % 24f / (24f - Sunset + Sunrise);
            return (0.75f + 0.5f * night) % 1f;
        }
    }

    /// <summary>À table de midi à 14 h, puis de 19 h à 22 h.</summary>
    public static bool IsMealTime => Now.Hour == 12 || Now.Hour == 13 || Now.Hour >= 19 && Now.Hour < 22;

    public static string Today => Now.ToString("yyyy-MM-dd");
}
