/// <summary>
/// Ce que chaque pas franchi dans la vraie vie donne au héros. L'aide va dans les deux sens :
/// le Refuge l'aide à ouvrir sa fenêtre, et la fenêtre ouverte éclaire les nuits du Refuge.
/// </summary>
public static class Boons
{
    private const int Window = 0, Message = 1, Dinner = 2, Mother = 3, Bread = 4;

    public const int DinnerHealth = 20;

    // Dans l'ordre des pas de Mind.
    private static readonly (string home, string gift)[] All =
    {
        ("La fenêtre est ouverte", "Les nuits sont plus claires, courir fatigue moins"),
        ("Un message est parti", "Les marchands baissent leurs prix de 15 %"),
        ("Un vrai repas", "+20 points de santé"),
        ("Une heure au téléphone", "La santé revient plus tôt après un coup"),
        ("Du pain frais", "5 % de vitesse en plus")
    };

    public static int Count => All.Length;

    private static bool Has(int step) => GameProgress.Data.stepsTaken > step;

    public static bool ClearNights => Has(Window);
    public static float RunCost => Has(Window) ? 0.8f : 1f;
    public static float Prices => Has(Message) ? 0.85f : 1f;
    public static int Health => Has(Dinner) ? DinnerHealth : 0;
    public static float HealingDelay => Has(Mother) ? 0.6f : 1f;
    public static float Speed => Has(Bread) ? 1.05f : 1f;

    /// <summary>Prix demandé par les marchands.</summary>
    public static int Price(int price) => UnityEngine.Mathf.CeilToInt(price * Prices);

    /// <summary>Force encore jamais annoncée au Refuge, ou null.</summary>
    public static string TakeNews()
    {
        ProgressData data = GameProgress.Data;
        if (data.boonsTold >= data.stepsTaken || data.boonsTold >= All.Length)
            return null;
        (string home, string gift) = All[data.boonsTold++];
        return $"{home}\n<size=75%><color=#8F330F>{gift}</color></size>";
    }

    /// <summary>Les forces reçues, pour la fiche du héros.</summary>
    public static string Gift(int step) => Has(step) ? All[step].gift : null;
}
