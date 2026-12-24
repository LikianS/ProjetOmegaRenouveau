using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Un gardien d'arène. Entre ses coups, il lance des attaques de zone, toujours annoncées au sol,
/// puis reprend son souffle : c'est le moment de l'attaquer. À mi-vie il s'embrase.
/// Chaque émotion a les siennes.
/// </summary>
[RequireComponent(typeof(MeleeEnemyController))]
public abstract class GuardianBoss : MonoBehaviour
{
    [Header("Rythme")]
    public float rest = 4f;
    public float enragedRest = 2.4f;
    public float breathless = 2.2f;

    [Header("Contre qui reste loin")]
    [Tooltip("Au-delà de cette distance, le héros finit par le voir bondir sur lui.")]
    public float farDistance = 4.5f;
    public float farPatience = 1.5f;
    public float pounceRadius = 3f;
    public float pounceDelay = 1f;
    [Tooltip("De loin, ses zones visent où le héros court : part de l'annonce qu'il anticipe.")]
    [Range(0f, 1f)] public float foresight = 0.7f;
    public float chaseSpeed = 5f;

    // Moment où il retombe dans le geste du saut, en secondes.
    private const float LeapLanding = 1.9f;
    private const float LeapHeight = 3.5f;

    protected MeleeEnemyController body;
    protected PlayerController player;

    public bool Enraged { get; private set; }
    /// <summary>Vrai quand il reprend son souffle : ses défenses sont baissées.</summary>
    public bool Breathless { get; private set; }

    /// <summary>Ce que le joueur doit savoir du combat.</summary>
    public abstract string Objective { get; }
    /// <summary>Couleur de ses zones et de ses éclats.</summary>
    protected abstract Color Tint { get; }
    /// <summary>Attaques enchaînées avant de souffler.</summary>
    protected virtual int Combo => Enraged ? 2 : 1;

    /// <summary>Une attaque de zone, de l'annonce à l'impact.</summary>
    protected abstract IEnumerator Attack();
    /// <summary>Ce qui commence avec la seconde phase, en plus des attaques.</summary>
    protected virtual void OnEnraged() { }

    /// <summary>Fait de cet ennemi le gardien d'une émotion.</summary>
    public static GuardianBoss Awaken(GameObject enemy, Emotion emotion)
    {
        MonsterLook.Crown(enemy, emotion);
        return emotion switch
        {
            Emotion.Tristesse => enemy.AddComponent<SadnessGuardian>(),
            Emotion.Joie => enemy.AddComponent<JoyGuardian>(),
            Emotion.Stress => enemy.AddComponent<StressGuardian>(),
            _ => enemy.AddComponent<AngerGuardian>()
        };
    }

    private void Awake()
    {
        body = GetComponent<MeleeEnemyController>();
        body.Steady = body.Unstoppable = true;
        body.chaseSpeed = chaseSpeed;
        player = FindAnyObjectByType<PlayerController>();
    }

    private void Start() => StartCoroutine(Fight());

    private void OnDestroy() => StopAllCoroutines();

    private IEnumerator Fight()
    {
        yield return Rest(rest * 0.5f);
        while (!body.IsDead)
        {
            if (!Enraged && body.HealthRatio <= 0.5f)
                yield return Ignite();

            for (int i = 0; i < Combo && !body.IsDead; i++)
            {
                body.BeginAction();
                yield return Attack();
                body.EndAction();
            }
            yield return CatchBreath();
            yield return Rest(Enraged ? enragedRest : rest);
        }
    }

    /// <summary>
    /// Il marche et frappe comme les autres, et bondit sur qui garde trop longtemps ses distances.
    /// Un étourdissement retarde la suite.
    /// </summary>
    private IEnumerator Rest(float duration)
    {
        float far = 0f;
        while (duration > 0f && !body.IsDead && (Enraged || body.HealthRatio > 0.5f))
        {
            if (!body.IsStunned)
            {
                duration -= Time.deltaTime;
                far = Mathf.Max(0f, far + (Distance() > farDistance ? Time.deltaTime : -Time.deltaTime));
            }
            if (far >= farPatience)
            {
                far = 0f;
                body.BeginAction();
                yield return Leap(pounceRadius, pounceDelay, body.damage);
                body.EndAction();
            }
            yield return null;
        }
        while (body.IsStunned && !body.IsDead)
            yield return null;
    }

    private IEnumerator CatchBreath()
    {
        if (body.IsDead)
            yield break;
        body.BeginAction();
        body.Steady = false;
        body.Unstoppable = false;
        Breathless = true;
        Play("Sonné", 1f);
        yield return Hold(breathless);
        Breathless = false;
        body.Steady = body.Unstoppable = true;
        body.EndAction();
    }

    private IEnumerator Ignite()
    {
        Enraged = true;
        body.BeginAction();
        Play("Cri", 1f);
        Effects.Burst(transform.position + Vector3.up * 2f, Tint, 4f, 60);
        Effects.Ring(transform.position + Vector3.up * 0.1f, Tint, 6f);
        Effects.Orb(transform, Tint).transform.position += Vector3.up * 1.6f;
        yield return Hold(1.2f);
        body.EndAction();
        OnEnraged();
    }

    /// <summary>Bondit sur le héros et retombe dans un cercle annoncé.</summary>
    protected IEnumerator Leap(float radius, float delay, int damage)
    {
        // Il retombe juste devant le héros, pour ne pas finir dans le même espace que lui.
        Vector3 from = transform.position, way = Target(delay) - from;
        way.y = 0f;
        Vector3 to = Ground(from + way.normalized * Mathf.Max(0f, way.magnitude - 1.2f), from);
        DangerZone.Warn(body, to, radius, delay, damage, Tint);
        Play("Saut", LeapLanding / delay);
        if (way.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(way);

        body.agent.enabled = false;
        const float crouch = 0.18f; // part du geste où il prend son élan
        // Même tué en plein vol, il retombe au sol.
        for (float t = 0f; t < delay; t += Time.deltaTime)
        {
            float fly = Mathf.Clamp01((t / delay - crouch) / (1f - crouch));
            transform.position = Vector3.Lerp(from, to, fly) + Vector3.up * (4f * LeapHeight * fly * (1f - fly));
            yield return null;
        }
        transform.position = to;
        body.agent.enabled = true;
        Impact();
    }

    /// <summary>Une boule de lumière tombe du ciel sur un cercle annoncé.</summary>
    protected void Drop(Vector3 spot, float radius, float delay, int damage)
    {
        DangerZone.Warn(body, spot, radius, delay, damage, Tint);
        StartCoroutine(Fall(spot, delay));
    }

    private IEnumerator Fall(Vector3 spot, float delay)
    {
        const float height = 9f;
        var drop = new GameObject("Éclat");
        drop.transform.position = spot + Vector3.up * height;
        Effects.Orb(drop.transform, Tint);
        for (float t = 0f; t < delay && !body.IsDead; t += Time.deltaTime)
        {
            float fall = t / delay;
            drop.transform.position = spot + Vector3.up * (height * (1f - fall * fall));
            yield return null;
        }
        Destroy(drop);
    }

    protected void Impact()
    {
        if (body.IsDead)
            return;
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraShake shake))
            shake.ShakeCamera(1.5f, 0.3f);
    }

    protected IEnumerator Hold(float duration)
    {
        for (float t = 0f; t < duration && !body.IsDead; t += Time.deltaTime)
            yield return null;
    }

    protected void Play(string gesture, float speed)
    {
        body.animator.speed = speed;
        body.animator.CrossFadeInFixedTime(gesture, 0.12f);
    }

    protected float Distance() => Vector3.Distance(transform.position, player.transform.position);

    /// <summary>Direction du héros, en degrés autour de la verticale.</summary>
    protected float Heading()
    {
        Vector3 way = player.transform.position - transform.position;
        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }

    /// <summary>Où frapper le héros : là où il est de près, là où il court de loin.</summary>
    private Vector3 Target(float delay)
    {
        Vector3 hero = player.transform.position;
        if (Distance() <= farDistance)
            return hero;
        Vector3 run = player.characterController.velocity;
        run.y = 0f;
        // Une esquive est un sursaut, pas une course.
        return hero + Vector3.ClampMagnitude(run, player.walkSpeed) * (delay * foresight);
    }

    /// <summary>Sol à l'endroit où frapper le héros dans ce délai.</summary>
    protected Vector3 HeroGround(float delay) => Ground(Target(delay), Ground(player.transform.position, transform.position));

    protected static Vector3 Ground(Vector3 wanted, Vector3 otherwise) =>
        NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2.5f, NavMesh.AllAreas) ? hit.position : otherwise;
}
