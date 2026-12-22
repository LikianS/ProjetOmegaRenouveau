using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneEndChecker : MonoBehaviour
{
    [Tooltip("Liste des scènes à charger aléatoirement quand tout est terminé")]
    public string[] nextSceneNames;

    private const float CheckInterval = 0.5f;

    private IEnumerator Start()
    {
        var wait = new WaitForSeconds(CheckInterval);
        do
        {
            yield return wait;
        }
        while (ScreenFader.IsFading
               || RoomGoal.Current != null
               || GameObject.FindWithTag("Enemy") != null
               || GameObject.FindWithTag("Collectible") != null);

        if (nextSceneNames == null || nextSceneNames.Length == 0)
            yield break;

        if (Story.IsHeart(GameProgress.CurrentDungeon))
        {
            BiomeHeart heart = BiomeHeart.Appear(Story.LandOf(GameProgress.CurrentDungeon));
            yield return new WaitUntil(() => heart.IsDone);
        }

        bool firstTime = GameProgress.CompleteCurrentDungeon(SceneManager.GetActiveScene().name);
        GameFlow.AnnounceDungeon = firstTime;
        var stats = FindAnyObjectByType<PlayerStats>();
        if (firstTime && stats != null)
            stats.AddGold(GameProgress.DungeonGold); // enregistré par le changement de scène

        ScreenFader.FadeAndLoadScene(nextSceneNames[Random.Range(0, nextSceneNames.Length)], 1f);
    }
}
