using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Le gardien de la Colère. Entre ses coups, il frappe le sol ou bondit sur le héros, toujours après l'avoir annoncé,
/// puis reprend son souffle : c'est le moment de l'attaquer. À mi-vie il s'embrase et enchaîne.
/// </summary>
[RequireComponent(typeof(MeleeEnemyController))]
public class GuardianBoss : MonoBehaviour
{
    [Header("Frappe au sol")]
    public float slamRadius = 5f;
    public float slamDelay = 1.1f;

    [Header("Saut écrasant")]
    public float leapRadius = 4f;
    public float leapDelay = 1.2f;
    [Tooltip("Au-delà de cette distance, il bondit au lieu de marcher.")]
    public float leapDistance = 7f;

    [Header("Rythme")]
    public float rest = 4f;
    public float breathless = 2.2f;

    [Header("Seconde phase")]
    public float enragedRest = 2.4f;
    public float emberDelay = 1.4f;
    public float emberInterval = 2.6f;
    public float emberRadius = 1.8f;
    public int emberCount = 4;

    // Moment de l'impact dans chaque geste, en secondes.
    private const float SlamImpact = 0.85f, LeapLanding = 1.9f;
    private const float LeapHeight = 3.5f, ArenaReach = 8f;

    private static readonly Color Warning = new Color(1f, 0.16f, 0.05f);

    private MeleeEnemyController body;
    private PlayerController player;
    private bool leapNext;

    public bool Enraged { get; private set; }
    /// <summary>Vrai quand il reprend son souffle : ses défenses sont baissées.</summary>
    public bool Breathless { get; private set; }

    private void Awake()
    {
        body = GetComponent<MeleeEnemyController>();
        body.Steady = true;
        player = FindAnyObjectByType<PlayerController>();
    }

    private void Start() => StartCoroutine(Fight());

    private IEnumerator Fight()
    {
        yield return Rest(rest * 0.5f);
        while (!body.IsDead)
        {
            if (!Enraged && body.HealthRatio <= 0.5f)
                yield return Ignite();

            yield return Strike();
            if (Enraged && !body.IsDead)
                yield return Strike();
            yield return CatchBreath();
            yield return Rest(Enraged ? enragedRest : rest);
        }
    }

    /// <summary>Il marche et frappe comme les autres. Un étourdissement retarde la suite.</summary>
    private IEnumerator Rest(float duration)
    {
        while (duration > 0f && !body.IsDead && (Enraged || body.HealthRatio > 0.5f))
        {
            if (!body.IsStunned)
                duration -= Time.deltaTime;
            yield return null;
        }
        while (body.IsStunned && !body.IsDead)
            yield return null;
    }

    private IEnumerator Strike()
    {
        if (body.IsDead)
            yield break;
        bool leap = leapNext || Distance() > leapDistance;
        leapNext = !leap;
        body.BeginAction();
        yield return leap ? Leap() : Slam();
        body.EndAction();
    }

    private IEnumerator Slam()
    {
        DangerZone.Warn(body, transform.position, slamRadius, slamDelay, body.damage * 5 / 4, Warning);
        Play("FrappeSol", SlamImpact / slamDelay);
        yield return Hold(slamDelay);
        Impact();
        yield return Hold(0.35f);
    }

    private IEnumerator Leap()
    {
        // Il retombe juste devant le héros, pour ne pas finir dans le même espace que lui.
        Vector3 from = transform.position, way = player.transform.position - from;
        way.y = 0f;
        Vector3 to = Ground(from + way.normalized * Mathf.Max(0f, way.magnitude - 1.2f), from);
        DangerZone.Warn(body, to, leapRadius, leapDelay, body.damage * 3 / 2, Warning);
        Play("Saut", LeapLanding / leapDelay);
        if (way.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(way);

        body.agent.enabled = false;
        const float crouch = 0.18f; // part du geste où il prend son élan
        // Même tué en plein vol, il retombe au sol.
        for (float t = 0f; t < leapDelay; t += Time.deltaTime)
        {
            float fly = Mathf.Clamp01((t / leapDelay - crouch) / (1f - crouch));
            transform.position = Vector3.Lerp(from, to, fly) + Vector3.up * (4f * LeapHeight * fly * (1f - fly));
            yield return null;
        }
        transform.position = to;
        body.agent.enabled = true;
        Impact();
        yield return Hold(0.35f);
    }

    private IEnumerator CatchBreath()
    {
        if (body.IsDead)
            yield break;
        body.BeginAction();
        body.Steady = false;
        Breathless = true;
        Play("Sonné", 1f);
        yield return Hold(breathless);
        Breathless = false;
        body.Steady = true;
        body.EndAction();
    }

    private IEnumerator Ignite()
    {
        Enraged = true;
        body.BeginAction();
        Play("Cri", 1f);
        Effects.Burst(transform.position + Vector3.up * 2f, Effects.Fire, 4f, 60);
        Effects.Ring(transform.position + Vector3.up * 0.1f, Effects.Fire, 6f);
        Effects.Orb(transform, Effects.Fire).transform.position += Vector3.up * 1.6f;
        yield return Hold(1.2f);
        body.EndAction();
        StartCoroutine(Embers());
    }

    /// <summary>Des braises tombent autour du héros, l'une d'elles là où il se tient.</summary>
    private IEnumerator Embers()
    {
        while (!body.IsDead)
        {
            // Rien ne tombe quand il souffle : le héros peut enfin attaquer.
            while (Breathless)
                yield return null;
            Vector3 hero = Ground(player.transform.position, transform.position);
            for (int i = 0; i < emberCount; i++)
            {
                Vector2 gap = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(emberRadius * 2f, ArenaReach);
                Vector3 spot = Ground(hero + new Vector3(gap.x, 0f, gap.y), hero);
                DangerZone.Warn(body, spot, emberRadius, emberDelay, body.damage * 3 / 5, Effects.Fire);
                StartCoroutine(Fall(spot));
            }
            yield return new WaitForSeconds(emberInterval);
        }
    }

    private IEnumerator Fall(Vector3 spot)
    {
        const float height = 9f;
        var ember = new GameObject("Braise");
        ember.transform.position = spot + Vector3.up * height;
        Effects.Orb(ember.transform, Effects.Fire);
        for (float t = 0f; t < emberDelay && !body.IsDead; t += Time.deltaTime)
        {
            float fall = t / emberDelay;
            ember.transform.position = spot + Vector3.up * (height * (1f - fall * fall));
            yield return null;
        }
        Destroy(ember);
    }

    private void OnDestroy() => StopAllCoroutines();

    private void Impact()
    {
        if (body.IsDead)
            return;
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraShake shake))
            shake.ShakeCamera(1.5f, 0.3f);
    }

    private IEnumerator Hold(float duration)
    {
        for (float t = 0f; t < duration && !body.IsDead; t += Time.deltaTime)
            yield return null;
    }

    private void Play(string gesture, float speed)
    {
        body.animator.speed = speed;
        body.animator.CrossFadeInFixedTime(gesture, 0.12f);
    }

    private float Distance() => Vector3.Distance(transform.position, player.transform.position);

    private static Vector3 Ground(Vector3 wanted, Vector3 otherwise) =>
        NavMesh.SamplePosition(wanted, out NavMeshHit hit, 2.5f, NavMesh.AllAreas) ? hit.position : otherwise;
}
