using System.Linq;
using UnityEngine;

/// <summary>
/// Cercle de pierres dans une terre : le héros y entre s'il le veut, et y vit une épreuve.
/// L'une dit l'émotion de la terre, l'autre fait venir ses monstres. Chacune ne se gagne qu'une fois.
/// </summary>
public class TrialSite : MonoBehaviour
{
    public const float Radius = 7f;
    public const int Emotion = 0, Nightmare = 1;
    private const float Reach = 2.6f;
    private const int Stones = 9;

    public Story.Land Land { get; private set; }
    public int Kind { get; private set; }
    public Trial Running { get; private set; }
    public BiomeProfile Biome { get; private set; }

    private int landIndex;
    private PlayerController hero;
    private ParticleSystem shimmer;
    private Prompt prompt;

    private string Id => landIndex + "/" + Kind;
    public bool Won => GameProgress.Data.trials.Contains(Id);

    public static TrialSite Place(Transform parent, WorldMap map, WorldMap.Trial spot, BiomeProfile biome)
    {
        var site = new GameObject("Épreuve").AddComponent<TrialSite>();
        site.transform.SetParent(parent, false);
        site.transform.position = spot.position;
        site.landIndex = spot.biome;
        site.Kind = spot.kind;
        site.Biome = biome;
        site.Land = Story.Of(biome.type);
        site.Build(map, map.RandomFor(spot.kind, spot.biome, 8));
        return site;
    }

    private void Build(WorldMap map, System.Random random)
    {
        GameObject[] rocks = (Biome.rocks ?? new GameObject[0]).Where(r => r != null && r.GetComponent<MeshFilter>() != null).ToArray();
        for (int i = 0; i < Stones && rocks.Length > 0; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 360f / Stones, 0f) * Vector3.forward;
            // Les pierres du cauchemar penchent vers le centre, comme des dents.
            AddStone(map, rocks[random.Next(rocks.Length)], transform.position + way * (Radius + 0.6f), Quaternion.LookRotation(way)
                * Quaternion.Euler(Kind == Nightmare ? -20f : 0f, random.Next(-30, 30), 0f), 1.5f + (float)random.NextDouble() * 0.7f);
        }
        if (rocks.Length > 0)
            AddStone(map, rocks[0], transform.position, Quaternion.Euler(0f, random.Next(360), 0f), 0.9f);
        for (int i = 0; i < 5; i++)
        {
            Vector3 way = Quaternion.Euler(0f, i * 72f + 20f, 0f) * Vector3.forward * 1.1f;
            var plant = new GameObject("Fleur", typeof(MeshFilter), typeof(MeshRenderer));
            plant.transform.SetParent(transform, false);
            plant.transform.localPosition = way;
            plant.transform.localScale = Vector3.one * 1.6f;
            plant.GetComponent<MeshFilter>().sharedMesh = WorldFlora.Pick(landIndex, 5f, random.NextDouble());
            plant.GetComponent<MeshRenderer>().sharedMaterial = WorldFlora.Material;
        }
        if (!Won)
            shimmer = Effects.Shimmer(transform, transform.position, Kind == Nightmare ? Color.Lerp(Land.color, new Color(0.5f, 0.1f, 0.5f), 0.45f) : Land.color);
    }

    private void AddStone(WorldMap map, GameObject rock, Vector3 position, Quaternion turn, float height)
    {
        Mesh mesh = rock.GetComponent<MeshFilter>().sharedMesh;
        Vector3 size = mesh.bounds.size;
        float width = 0.9f / Mathf.Max(0.1f, Mathf.Max(size.x, size.z)), tall = height / Mathf.Max(0.1f, size.y);
        var stone = new GameObject("Pierre dressée", typeof(MeshFilter), typeof(MeshRenderer));
        stone.transform.SetParent(transform, false);
        position.y = map.At(position.x, position.z).height - 0.15f;
        stone.transform.SetPositionAndRotation(position - Vector3.up * (mesh.bounds.min.y * tall), turn);
        stone.transform.localScale = new Vector3(width, tall, width);
        stone.GetComponent<MeshFilter>().sharedMesh = mesh;
        stone.GetComponent<MeshRenderer>().sharedMaterial = WorldPalette.Tinted(rock.GetComponent<MeshRenderer>().sharedMaterial, landIndex);
    }

    private void Update()
    {
        if (Won || Running != null)
        {
            prompt.Show(false, null, default);
            return;
        }
        if (hero == null)
            hero = FindAnyObjectByType<PlayerController>();
        if (hero == null)
            return;
        bool near = hero.enabled && !hero.inDialogueMode && FinalWave.Running == null && RoomGoal.Current == null
            && (hero.transform.position - transform.position).sqrMagnitude < Reach * Reach;
        prompt.Show(near, Kind == Nightmare ? $"affronter le cauchemar {Land.of}" : $"entrer dans l'épreuve {Land.of}", transform.position + Vector3.up * 1.8f);
        if (near && GameInput.InteractPressed && Time.timeScale > 0f)
            Begin();
    }

    public Trial Begin()
    {
        prompt.Show(false, null, default);
        var host = new GameObject("Épreuve en cours");
        host.transform.SetParent(transform, false);
        host.SetActive(false); // elle connaît son cercle avant de commencer
        Running = (Trial)host.AddComponent(Kind == Nightmare ? typeof(NightmareTrial) : Land.emotion switch
        {
            global::Emotion.Colere => typeof(EmberTrial),
            global::Emotion.Tristesse => typeof(LanternTrial),
            global::Emotion.Joie => typeof(FireflyTrial),
            _ => typeof(OrderTrial)
        });
        Running.Open(this, hero != null ? hero : FindAnyObjectByType<PlayerController>());
        host.SetActive(true);
        Effects.Ring(transform.position + Vector3.up * 0.2f, Land.color, Radius);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayDialogueSound();
        return Running;
    }

    /// <summary>L'épreuve s'achève. Gagnée, elle paie une fois et laisse une pensée.</summary>
    internal void End(bool won, string thought)
    {
        Running = null;
        if (!won || Won)
        {
            Intruder.Say(thought);
            return;
        }
        GameProgress.Data.trials.Add(Id);
        Favors.Refresh();
        Mind.Change(Mind.Trial);
        int gold = Kind == Nightmare ? Trial.NightmareGold : Trial.EmotionGold;
        if (hero == null)
            hero = FindAnyObjectByType<PlayerController>();
        hero.playerStats.AddGold(gold);
        if (shimmer != null)
        {
            shimmer.Stop();
            Destroy(shimmer.gameObject, 3f);
        }
        Effects.Burst(transform.position + Vector3.up, Land.color, 4f, 80);
        Effects.Ring(transform.position + Vector3.up * 0.2f, Effects.Gold, Radius);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayShopBuy();
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification($"« {thought} »\n<size=75%><color=#8F330F>+{gold} or     Épreuves {WonIn(landIndex)}/{WorldMap.TrialsPerLand} : {Land.title}</color></size>", 8f);
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    public static int WonIn(int land) => GameProgress.Data.trials.Count(t => t.StartsWith(land + "/"));

    private void OnDisable() => prompt.Show(false, null, default);
}
