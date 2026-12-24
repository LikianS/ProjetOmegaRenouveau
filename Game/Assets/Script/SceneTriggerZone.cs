using System.Linq;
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

        // L'eau et le vide rechargeaient tout le monde pour y ramener le héros : sa dernière terre ferme suffit.
        if (string.IsNullOrEmpty(dungeonId) && sceneNames.Contains(gameObject.scene.name))
        {
            var safe = other.GetComponentInParent<SafeGround>();
            if (safe != null && safe.Rescue())
                return;
        }

        if (Story.IsSealed(dungeonId))
        {
            QuestManager.Instance?.ShowQuestNotification($"Le Cœur {Story.LandOf(dungeonId).of} est scellé\nBrise d'abord son Sceau, plus près du Refuge");
            return;
        }

        GameProgress.CurrentDungeon = dungeonId;
        string scene = Story.RoomOf(dungeonId) ?? sceneNames[Random.Range(0, sceneNames.Length)];
        ScreenFader.FadeAndLoadScene(scene, 1f);
    }
}
