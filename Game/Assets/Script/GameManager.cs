using System.Collections;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    /// <summary>Vraiment null quand il n'existe pas ou plus : « ?. » suffit alors à s'en passer.</summary>
    public static GameManager Instance { get => instance != null ? instance : null; private set => instance = value; }
    private static GameManager instance;

    public PlayerStats playerStats;
    public QuestManager questManager;
    public ShopManager shopManager;

    public float autoSaveInterval = 30f;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        StartCoroutine(AutoSaveRoutine());
    }

    private void OnApplicationQuit()
    {
        SaveGame();
    }

    private IEnumerator AutoSaveRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Mathf.Max(1f, autoSaveInterval));
            SaveGame();
        }
    }

    public void SaveGame()
    {
        ResolveReferences();

        // Tant que les statistiques n'ont pas été chargées, elles ne contiennent que des valeurs par défaut.
        if (playerStats == null || !playerStats.IsLoaded)
            return;

        GameProgress.Data.lastPlayed = GameClock.Now.ToString("s");
        SaveData saveData = SaveManager.LoadGame() ?? new SaveData();
        playerStats.SavePlayerStats(saveData);
        if (questManager != null)
            questManager.SaveQuestData(saveData);
        if (shopManager != null)
            shopManager.SaveShopData(saveData);

        SaveManager.SaveGame(saveData);
    }

    public void LoadGame()
    {
        ResolveReferences();
        SaveData saveData = SaveManager.LoadGame();

        if (playerStats != null)
        {
            if (saveData != null)
                playerStats.LoadPlayerStats(saveData);
            else
                playerStats.ResetToDefaults();
        }

        if (questManager != null)
            questManager.LoadQuestData(saveData ?? new SaveData());
        if (shopManager != null)
            shopManager.LoadShopData(saveData ?? new SaveData());
    }

    /// <summary>Efface toute la progression, sur le disque comme en mémoire.</summary>
    public void ResetProgress()
    {
        SaveManager.DeleteSave();
        GameProgress.Reset();
        ChunkManager world = FindAnyObjectByType<ChunkManager>();
        if (world != null)
            world.Generate(); // une nouvelle partie, un nouveau monde
        LoadGame();
        SaveGame();
    }

    private void ResolveReferences()
    {
        if (playerStats == null)
            playerStats = FindAnyObjectByType<PlayerStats>();
        if (questManager == null)
            questManager = FindAnyObjectByType<QuestManager>();
        if (shopManager == null)
            shopManager = FindAnyObjectByType<ShopManager>();
    }
}
