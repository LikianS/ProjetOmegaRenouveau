using UnityEngine;

public class SceneTrigger : MonoBehaviour
{
    [Tooltip("Liste des noms de scènes à charger aléatoirement")]
    public string[] sceneNames;

    /// <summary>Identifiant du donjon, renseigné à la génération du monde. Vide pour un simple passage.</summary>
    [System.NonSerialized] public string dungeonId;

    private void OnTriggerEnter(Collider other)
    {
        if (ScreenFader.IsFading || !other.CompareTag("Player") || sceneNames == null || sceneNames.Length == 0)
            return;

        GameProgress.CurrentDungeon = dungeonId;
        string scene = string.IsNullOrEmpty(dungeonId)
            ? sceneNames[Random.Range(0, sceneNames.Length)]
            : GameProgress.PickRoom(sceneNames);
        ScreenFader.FadeAndLoadScene(scene, 1f);
    }
}
