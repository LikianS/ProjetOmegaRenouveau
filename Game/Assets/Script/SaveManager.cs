using System;
using System.IO;
using UnityEngine;

public static class SaveManager
{
    /// <summary>Remplaçable par les tests pour ne pas toucher à la vraie sauvegarde.</summary>
    public static string FileName = "saveData.json";

    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    private static string BackupPath => SavePath + ".bak";

    public static void SaveGame(SaveData saveData)
    {
        saveData.currentSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        saveData.progress = GameProgress.Data;

        // Écriture dans un fichier temporaire : une coupure ne peut pas abîmer la sauvegarde existante.
        string tempPath = SavePath + ".tmp";
        try
        {
            File.WriteAllText(tempPath, JsonUtility.ToJson(saveData, true));
            if (File.Exists(SavePath))
                File.Replace(tempPath, SavePath, BackupPath);
            else
                File.Move(tempPath, SavePath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Erreur lors de la sauvegarde du jeu : " + ex.Message);
        }
    }

    /// <summary>Renvoie la sauvegarde, sa copie de secours si elle est illisible, ou null.</summary>
    public static SaveData LoadGame()
    {
        return Read(SavePath) ?? Read(BackupPath);
    }

    public static void DeleteSave()
    {
        try
        {
            File.Delete(SavePath);
            File.Delete(BackupPath);
        }
        catch (Exception ex)
        {
            Debug.LogError("Erreur lors de la suppression de la sauvegarde : " + ex.Message);
        }
    }

    private static SaveData Read(string path)
    {
        if (!File.Exists(path))
            return null;

        try
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return data != null && data.playerStats != null && data.playerStats.maxHealth > 0 ? data : null;
        }
        catch (Exception ex)
        {
            Debug.LogError($"Sauvegarde illisible ({Path.GetFileName(path)}) : {ex.Message}");
            return null;
        }
    }
}
