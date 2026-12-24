using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Les espèces de monstres : deux par terre, en plus du squelette et de l'araignée que toutes partagent.
/// Chacune a sa silhouette, son caractère et une attaque qui dit son émotion, toujours annoncée au sol.
/// </summary>
public class Species
{
    public string name;
    public Emotion emotion;

    /// <summary>Vrai pour celles qui ont des pattes d'araignée.</summary>
    public bool crawls;

    /// <summary>Part de la santé, des dégâts et de la taille de l'ennemi ordinaire.</summary>
    public float health = 1f, damage = 1f, scale = 1f;

    /// <summary>Vitesse de poursuite, ou 0 pour garder celle d'origine.</summary>
    public float speed;
    /// <summary>Ne garde jamais ses distances pour tirer.</summary>
    public bool rushes;
    public Type trait;

    public static readonly Species[] All =
    {
        // La Colère fonce et éclate.
        new Species { name = "Fonceur", emotion = Emotion.Colere, health = 1.2f, scale = 1.08f, trait = typeof(ChargerTrait) },
        new Species { name = "Fournaise", emotion = Emotion.Colere, crawls = true, health = 0.6f, scale = 0.85f, speed = 5.5f, rushes = true, trait = typeof(BurstTrait) },
        // La Tristesse se console et retient.
        new Species { name = "Pleureuse", emotion = Emotion.Tristesse, health = 0.8f, damage = 0.7f, speed = 3f, trait = typeof(HealerTrait) },
        new Species { name = "Outre", emotion = Emotion.Tristesse, crawls = true, health = 1.1f, trait = typeof(PuddleTrait) },
        // La Joie bondit et se multiplie.
        new Species { name = "Ribambelle", emotion = Emotion.Joie, health = 0.8f, trait = typeof(SplitterTrait) },
        new Species { name = "Farceur", emotion = Emotion.Joie, crawls = true, health = 0.9f, scale = 0.9f, trait = typeof(BouncerTrait) },
        // Le Stress surgit et compte.
        new Species { name = "Sursaut", emotion = Emotion.Stress, health = 0.8f, speed = 4.5f, trait = typeof(BlinkTrait) },
        new Species { name = "Minuteur", emotion = Emotion.Stress, crawls = true, health = 1.1f, trait = typeof(CountdownTrait) }
    };

    // Mesuré en duel avec les trois héros : sans cela, elles tombent avant d'avoir montré leur attaque.
    private const float Toughness = 2f, Strength = 1.5f;

    private const float LeaderHealth = 1.8f, LeaderDamage = 1.2f, LeaderScale = 1.22f;

    public Mesh Model => Resources.Load<Mesh>("Monstres/" + name);

    public static Species[] Of(Emotion emotion) => All.Where(s => s.emotion == emotion).ToArray();

    public static Species Of(Emotion emotion, bool crawls) => All.FirstOrDefault(s => s.emotion == emotion && s.crawls == crawls);

    /// <summary>Le modèle ordinaire qui a le corps de cette espèce, ou null.</summary>
    public GameObject BodyAmong(IEnumerable<GameObject> prefabs) =>
        prefabs.FirstOrDefault(p => p != null && (crawls ? p.GetComponent<EnemyController>() != null : p.GetComponent<MeleeEnemyController>() != null));

    /// <summary>Fait d'un ennemi ordinaire un membre de cette espèce.</summary>
    /// <param name="hardened">Faux dans la vague finale : le nombre y suffit, et chaque seconde coûte du courage.</param>
    public MonsterTrait Turn(GameObject enemy, bool hardened = true)
    {
        var body = enemy.GetComponent<EnemyBody>();
        if (enemy.TryGetComponent(out MonsterLook look) && Model != null)
            look.Become(Model);
        body.Title = name;
        body.SetHealth(Mathf.RoundToInt(body.maxHealth * health * (hardened ? Toughness : 1f)));
        body.damage = Mathf.Max(1, Mathf.RoundToInt(body.damage * damage * (hardened ? Strength : 1f)));
        enemy.transform.localScale *= scale;
        if (body is MeleeEnemyController walker && speed > 0f)
            walker.chaseSpeed = speed;
        if (body is EnemyController crawler)
        {
            if (speed > 0f)
                crawler.chaseSpeed = speed;
            if (rushes)
            {
                crawler.meleeTransitionRange = crawler.loseTargetRange;
                crawler.fleeThreshold = 0f;
            }
        }
        var added = (MonsterTrait)enemy.AddComponent(trait);
        Story.Land land = Story.Lands.First(l => l.emotion == emotion);
        added.Tint = land.color;
        return added;
    }

    /// <summary>Le meneur d'un groupe : plus grand, plus solide, un feu de sa couleur dans la poitrine.</summary>
    public static void Promote(GameObject enemy, Color color)
    {
        var body = enemy.GetComponent<EnemyBody>();
        body.Title = string.IsNullOrEmpty(body.Title) ? "Meneur" : body.Title + " meneur";
        body.SetHealth(Mathf.RoundToInt(body.maxHealth * LeaderHealth));
        body.damage = Mathf.RoundToInt(body.damage * LeaderDamage);
        body.meleeAttackRange *= LeaderScale;
        enemy.transform.localScale *= LeaderScale;
        ParticleSystem fire = Effects.Orb(enemy.transform, color);
        fire.transform.position += Vector3.up * 1.2f;
        ParticleSystem.EmissionModule emission = fire.emission;
        emission.rateOverTime = 14f;
    }

    /// <summary>Dans une salle de donjon, un ennemi sur trois appartient à une espèce de sa terre.</summary>
    public static void SettleRoom(Story.Land land)
    {
        EnemyBody[] placed = UnityEngine.Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None)
            .OrderBy(e => e.transform.position.x).ThenBy(e => e.transform.position.z).ToArray();
        for (int i = 1; i < placed.Length; i += 3)
            Of(land.emotion, placed[i] is EnemyController).Turn(placed[i].gameObject);
    }
}
