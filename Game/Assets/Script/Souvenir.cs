using System.Linq;
using UnityEngine;

/// <summary>
/// Un objet de sa vraie maison, égaré dans une terre du jeu. S'en approcher suffit : il se souvient,
/// et y gagne un peu d'énergie mentale.
/// </summary>
public class Souvenir : MonoBehaviour
{
    private const float Reach = 3f, ReadingTime = 8f;

    // Un modèle (Resources/Souvenirs) et une pensée par rang, dans l'ordre Eau, Feu, Forêts, Air.
    private static readonly (string model, string thought)[][] Thoughts =
    {
        new[]
        {
            ("Baignoire", "Le seul endroit où personne ne me demandait si ça allait."),
            ("Lampe", "Je la laissais allumée toute la nuit. Comme si quelqu'un allait rentrer."),
            ("Lit", "Certains jours, je n'en sortais pas. Ici, la mer vient jusqu'au bord.")
        },
        new[]
        {
            ("Porte", "La dernière fois que je l'ai claquée, je ne l'ai plus rouverte."),
            ("Borne", "Je criais dessus quand je perdais. Personne ne m'en a jamais voulu."),
            ("Chaise", "Je me suis levé de table sans un mot. Elle est restée comme ça.")
        },
        new[]
        {
            ("Fauteuil", "Lysa s'endormait dedans, un livre sur le nez."),
            ("Echecs", "Maman me laissait gagner. Je l'ai compris des années après."),
            ("Table", "Le dimanche, il manquait toujours une chaise. On se serrait.")
        },
        new[]
        {
            ("Bureau", "Tous ces messages sans réponse. Le vent les a emportés."),
            ("Frigo", "La liste des choses à faire était collée dessus. Elle est blanche, maintenant."),
            ("Miroir", "Je ne me regardais plus. Ici, mon reflet a l'air moins fatigué.")
        }
    };

    public static int Count => Thoughts.Sum(l => l.Length);

    private Story.Land land;
    private string id, thought;
    private int landIndex;
    private ParticleSystem shimmer;
    private Transform player;

    public bool Found => GameProgress.Data.souvenirs.Contains(id);

    public static void Place(Transform parent, WorldMap.Souvenir spot, Story.Land land)
    {
        (string model, string thought) = Thoughts[spot.biome][spot.rank];
        var prefab = Resources.Load<GameObject>("Souvenirs/" + model);
        GameObject body = Instantiate(prefab, spot.position, Quaternion.Euler(0f, spot.angle, 0f) * prefab.transform.rotation, parent);
        body.name = "Souvenir_" + model;
        var souvenir = body.AddComponent<Souvenir>();
        souvenir.land = land;
        souvenir.landIndex = spot.biome;
        souvenir.id = IdOf(spot.biome, spot.rank);
        souvenir.thought = thought;
        if (!souvenir.Found)
            souvenir.shimmer = Effects.Shimmer(parent, spot.position, land.color);
    }

    public static bool IsFound(int landIndex, int rank) => GameProgress.Data.souvenirs.Contains(IdOf(landIndex, rank));

    private static string IdOf(int landIndex, int rank) => landIndex + "/" + Thoughts[landIndex][rank].model;

    private void Update()
    {
        if (shimmer == null)
            return;
        if (player == null)
        {
            var hero = FindAnyObjectByType<PlayerController>();
            if (hero == null)
                return;
            player = hero.transform;
        }
        if ((player.position - transform.position).sqrMagnitude < Reach * Reach)
            Remember();
    }

    private void Remember()
    {
        shimmer.Stop();
        Destroy(shimmer.gameObject, 3f);
        shimmer = null;

        GameProgress.Data.souvenirs.Add(id);
        Favors.Refresh();
        Mind.Change(Mind.Memory);
        int found = Enumerable.Range(0, Thoughts[landIndex].Length).Count(rank => GameProgress.Data.souvenirs.Contains(IdOf(landIndex, rank)));
        bool all = found == Thoughts[landIndex].Length;
        if (all)
            Mind.Change(Mind.AllMemories);

        Effects.Ring(transform.position + Vector3.up * 0.2f, land.color, 3f);
        QuestManager.Instance?.ShowQuestNotification($"« {thought} »\n<size=75%><color=#8F330F>"
            + (all ? $"{land.title} n'a plus rien à cacher. Tu te sens plus léger." : $"Souvenir {found}/{Thoughts[landIndex].Length} : {land.title}")
            + "</color></size>", ReadingTime);
        GameManager.Instance?.SaveGame();
    }
}
