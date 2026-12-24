using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneEndChecker : MonoBehaviour
{
    [Tooltip("Liste des scènes à charger aléatoirement quand tout est terminé")]
    public string[] nextSceneNames;

    private const float CheckInterval = 0.5f, CallTime = 2.5f;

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
            Story.Land land = Story.LandOf(GameProgress.CurrentDungeon);
            string room = SceneManager.GetActiveScene().name;
            if (room != Story.Arena)
            {
                // L'énigme est résolue ; le gardien attend dans l'arène, même si le héros doit s'y reprendre.
                GameProgress.CompleteRoom(room);
                QuestManager.Instance?.ShowQuestNotification($"Le gardien {land.of} t'a entendu\nIl t'attire dans son arène");
                yield return new WaitForSeconds(CallTime);
                ScreenFader.FadeAndLoadScene(Story.Arena, 1f);
                yield break;
            }

            BiomeHeart heart = BiomeHeart.Appear(land);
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
