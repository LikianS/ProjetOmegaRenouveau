using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Arène : des vagues d'ennemis de plus en plus fortes, puis le gardien de la Colère.
/// Les autres émotions y attirent le héros après leur énigme, et leur gardien l'attend seul.
/// </summary>
public class WaveArena : RoomGoal
{
    [Serializable]
    public class Wave
    {
        public int skeletons;
        public int spiders;
        public bool guardian;
    }

    private const float FirstDelay = 3f, WaveDelay = 2.5f;

    /// <summary>Le héros se renforce à chaque Cœur ranimé : le gardien suivant aussi.</summary>
    private const float HealthPerHeart = 0.25f, DamagePerHeart = 0.1f;

    public GameObject skeletonPrefab;
    public GameObject spiderPrefab;
    public Transform[] spawnPoints;
    public Wave[] waves;

    [Header("Gardien")]
    public int guardianHealth = 1200;
    public int guardianDamage = 20;
    public float guardianScale = 1.7f;

    private readonly List<GameObject> alive = new List<GameObject>();
    private int current = -1;
    private GuardianBoss boss;
    private Emotion emotion;

    public override string Objective =>
        current < 0 ? "Prépare-toi, ils arrivent..."
        : waves[current].guardian ? boss.Objective
        : $"Vague {current + 1} sur {waves.Length} : {alive.Count(IsAlive)} ennemis";

    private void Awake()
    {
        Story.Land land = Story.LandOfRoom(gameObject.scene.name);
        emotion = land.emotion;
        if (emotion == Emotion.Colere)
            return;
        waves = new[] { new Wave { guardian = true } };
        reward = null; // le coffre de l'arène revient à la Colère
        // La lumière rouge de la salle s'éteindrait sous les teintes froides : elle prend celle de l'émotion.
        RenderSettings.ambientLight = Color.Lerp(land.color, Color.white, 0.5f);
        RenderSettings.fogColor = land.color * 0.2f;
    }

    private IEnumerator Start()
    {
        yield return new WaitForSeconds(FirstDelay);
        for (current = 0; current < waves.Length; current++)
        {
            Spawn(waves[current]);
            var check = new WaitForSeconds(0.3f);
            while (alive.Any(IsAlive))
                yield return check;
            if (current == waves.Length - 1)
                break;
            yield return new WaitForSeconds(WaveDelay);
        }
        Complete();
    }

    private static bool IsAlive(GameObject enemy) =>
        enemy != null && Combat.LivingEnemy(enemy.transform) != null;

    private void Spawn(Wave wave)
    {
        alive.Clear();
        int spot = UnityEngine.Random.Range(0, spawnPoints.Length);
        for (int i = 0; i < wave.skeletons; i++)
            Mix(Place(skeletonPrefab, spot++), i);
        for (int i = 0; i < wave.spiders; i++)
            Mix(Place(spiderPrefab, spot++), i);
        if (!wave.guardian)
            return;

        var guardian = Place(skeletonPrefab, spot).GetComponent<MeleeEnemyController>();
        guardian.name = "Gardien";
        int hearts = Story.Lands.Count(l => l.HeartAwake && l.emotion != emotion);
        guardian.SetHealth(Mathf.RoundToInt(guardianHealth * (1f + HealthPerHeart * hearts)));
        guardian.damage = Mathf.RoundToInt(guardianDamage * (1f + DamagePerHeart * hearts));
        guardian.meleeAttackRange *= guardianScale;
        guardian.transform.localScale *= guardianScale;
        guardian.detectionRange = 60f; // il ne perd jamais le héros de vue dans son arène
        boss = GuardianBoss.Awaken(guardian.gameObject, emotion);
    }

    /// <summary>Un ennemi sur deux de chaque sorte appartient à une espèce de la terre.</summary>
    private void Mix(GameObject enemy, int rank)
    {
        if (rank % 2 == 1)
            Species.Of(emotion, enemy.GetComponent<EnemyController>() != null).Turn(enemy);
    }

    private GameObject Place(GameObject prefab, int index)
    {
        Transform spot = spawnPoints[index % spawnPoints.Length];
        GameObject enemy = Instantiate(prefab, spot.position, spot.rotation);
        alive.Add(enemy);
        Effects.Burst(spot.position + Vector3.up, Effects.Fire, 1.5f);
        return enemy;
    }
}
