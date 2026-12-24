using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// La vague finale : les peurs du joueur marchent sur le Refuge. Sa résistance dépend de l'énergie mentale,
/// et les habitants rencontrés se battent à ses côtés.
/// </summary>
public class FinalWave : RoomGoal
{
    private static readonly (string name, int enemies)[] Waves =
        { ("Les regards", 6), ("Les reproches", 8), ("Les souvenirs", 10), ("La peur de sortir", 5) };

    private const float FirstDelay = 6f, WaveDelay = 5f;
    private const float HeartRadius = 12f, MarchSpeed = 3f;
    private const float AllyDelay = 3f;
    private const int AllyDamage = 25;
    private const int GiantHealth = 900, GiantDamage = 22;
    private const float GiantScale = 1.8f;

    public static FinalWave Running { get; private set; }

    /// <summary>Quand il tombe à zéro, le Refuge est perdu.</summary>
    public float Courage { get; private set; }

    private readonly List<GameObject> alive = new List<GameObject>();
    private readonly List<(Vector3 place, Story.Land land)> gates = new List<(Vector3, Story.Land)>();
    private ChunkManager world;
    private int current = -1;

    public static int StartingCourage => 60 + Mind.Energy + Story.Allies * 5 + GameProgress.Data.wavesLost * 20 + Comfort.Courage;

    public override string Objective => (current < 0
            ? "Ils arrivent. Tiens-toi au centre du Refuge"
            : $"{Waves[current].name} : {alive.Count(IsAlive)}")
        + $"     Courage du Refuge : {Mathf.CeilToInt(Courage)}";

    public static void Begin()
    {
        if (Running == null && Story.WaveReady)
            new GameObject(nameof(FinalWave)).AddComponent<FinalWave>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Running = this;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (Running == this)
            Running = null;
    }

    private IEnumerator Start()
    {
        Courage = StartingCourage;
        world = FindAnyObjectByType<ChunkManager>();
        world.OpenVillage();
        int allies = Story.Allies;
        QuestManager.Instance?.UpdateQuestUI();
        QuestManager.Instance?.ShowQuestNotification(allies > 0
            ? $"La vague arrive\n{allies} habitants se battent à tes côtés"
            : "La vague arrive\nLes volets se ferment, un à un");
        yield return new WaitForSeconds(FirstDelay);
        while (!FindGates())
            yield return new WaitForSeconds(0.5f);
        StartCoroutine(Defend(allies));

        for (current = 0; current < Waves.Length; current++)
        {
            Spawn(Waves[current].enemies, current == Waves.Length - 1);
            QuestManager.Instance?.ShowQuestNotification(Waves[current].name);
            var check = new WaitForSeconds(0.3f);
            while (alive.Any(IsAlive))
                yield return check;
            if (current == Waves.Length - 1)
                break;
            yield return new WaitForSeconds(WaveDelay);
        }

        Complete();
        StopAllCoroutines();
        GameProgress.Data.waveWon = true;
        GameFlow.CelebrateRefuge();
    }

    private static bool IsAlive(GameObject enemy) => enemy != null && Combat.LivingEnemy(enemy.transform) != null;

    /// <summary>Entrées du village d'où l'on peut rejoindre le centre à pied, du côté de chaque terre.</summary>
    private bool FindGates()
    {
        gates.Clear();
        if (!NavMesh.SamplePosition(Vector3.zero, out NavMeshHit center, HeartRadius, NavMesh.AllAreas))
            return false;
        var path = new NavMeshPath();
        for (int i = 0; i < 24; i++)
        {
            Vector3 place = Quaternion.Euler(0f, i * 15f, 0f) * Vector3.forward * (world.villageRadius - 12f);
            if (!NavMesh.SamplePosition(place, out NavMeshHit hit, 6f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(hit.position, center.position, NavMesh.AllAreas, path)
                || path.status != NavMeshPathStatus.PathComplete)
                continue;
            gates.Add((hit.position, Story.Of(world.BiomeAt(world.Map.At(place.x, place.z).biome).type)));
        }
        return gates.Count > 0;
    }

    private void Spawn(int count, bool giant)
    {
        alive.Clear();
        int first = Random.Range(0, gates.Count);
        for (int i = 0; i < count; i++)
        {
            (Vector3 place, Story.Land land) = gates[(first + i * gates.Count / count) % gates.Count];
            // Rien que des monstres : les listes des terres contiennent aussi un coffre.
            GameObject[] prefabs = world.BiomeOf(land.biome).enemies.Where(p => p != null && p.GetComponent<EnemyBody>() != null).ToArray();
            GameObject enemy = Instantiate(prefabs[i % prefabs.Length], place, Quaternion.LookRotation(-new Vector3(place.x, 0f, place.z)));
            foreach (ParticleSystem aura in enemy.GetComponentsInChildren<ParticleSystem>(true))
                aura.gameObject.SetActive(aura.name.Contains(land.biome.ToString()));
            MonsterLook.Dress(enemy, land.emotion);
            // Une espèce de chaque terre se mêle aux rangs ; la Ribambelle, elle, laisserait des petites égarées.
            Species kind = Species.Of(land.emotion, enemy.GetComponent<EnemyController>() != null);
            if (i % 3 == 1 && kind.trait != typeof(SplitterTrait))
                kind.Turn(enemy, false);
            March(enemy);
            if (giant && i == 0)
                Enlarge(enemy);
            alive.Add(enemy);
            Effects.Burst(place + Vector3.up, land.color, 2f);
        }
    }

    /// <summary>Leur ronde passe par le centre du Refuge ; ils n'attaquent le héros que s'il est proche.</summary>
    private static void March(GameObject enemy)
    {
        if (enemy.TryGetComponent(out EnemyBody body))
            body.MarchOn(Vector3.zero, HeartRadius * 0.6f, MarchSpeed);
    }

    private static void Enlarge(GameObject enemy)
    {
        enemy.transform.localScale *= GiantScale;
        if (!enemy.TryGetComponent(out EnemyBody body))
            return;
        body.SetHealth(GiantHealth);
        body.damage = GiantDamage;
        if (body is MeleeEnemyController)
            body.meleeAttackRange *= GiantScale;
    }

    /// <summary>Les ennemis au centre entament le courage ; les habitants ripostent.</summary>
    private IEnumerator Defend(int allies)
    {
        var second = new WaitForSeconds(1f);
        for (int time = 1; ; time++)
        {
            yield return second;
            List<Transform> enemies = alive.Where(IsAlive).Select(e => e.transform).ToList();
            Courage -= enemies.Count(e => new Vector2(e.position.x, e.position.z).magnitude < HeartRadius);
            if (Courage <= 0f)
            {
                Lose();
                yield break;
            }
            if (time % (int)AllyDelay != 0)
                continue;
            for (int i = 0; i < (allies + 2) / 3 && enemies.Count > 0; i++)
            {
                Transform target = enemies[Random.Range(0, enemies.Count)];
                enemies.Remove(target);
                Effects.Burst(target.position + Vector3.up, Effects.Steel, 1f, 15);
                Combat.Hurt(target, AllyDamage, Vector3.zero, 0.5f);
            }
        }
    }

    private void Lose()
    {
        StopAllCoroutines();
        GameFlow.FallBack();
        ScreenFader.FadeAndLoadScene("House Interior", 1f);
    }
}
