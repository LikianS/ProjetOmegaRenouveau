using System.Globalization;
using UnityEngine;

public class AchievementPickup : MonoBehaviour
{
    [Tooltip("Coût en points d'achievement pour ramasser cet objet")]
    public int achievementCost = 1;

    /// <summary>Nombre d'objets de la scène, déjà ramassés compris.</summary>
    public static int Total { get; private set; }

    /// <summary>Nombre d'objets de la scène encore à ramasser.</summary>
    public static int Remaining { get; private set; }

    private string id;
    private bool counted;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCounters()
    {
        Total = 0;
        Remaining = 0;
    }

    private void Awake()
    {
        Vector3 p = transform.position;
        id = string.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2:F1},{3:F1},{4:F1}",
            gameObject.scene.name, name, p.x, p.y, p.z);
        Total++;
        if (GameProgress.Data.collectedPickups.Contains(id))
            gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        counted = true;
        Remaining++;
    }

    // Un objet désactivé dès Awake reçoit OnDisable sans avoir reçu OnEnable.
    private void OnDisable()
    {
        if (counted)
            Remaining--;
        counted = false;
    }

    private void OnDestroy() => Total--;

    public void Collect()
    {
        GameProgress.Data.collectedPickups.Add(id);
        gameObject.SetActive(false);
    }
}
