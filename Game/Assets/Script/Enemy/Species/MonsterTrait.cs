using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ce qui distingue une espèce : de temps en temps, elle interrompt sa conduite ordinaire pour une attaque à elle.
/// Un étourdissement (parade, givre, arme lourde) l'arrête net, et ses zones s'éteignent.
/// </summary>
[RequireComponent(typeof(EnemyBody))]
public abstract class MonsterTrait : MonoBehaviour
{
    private const float MaxHeightGap = 3f;

    protected EnemyBody body;
    protected PlayerController hero;
    private readonly List<DangerZone> zones = new List<DangerZone>();
    private bool busy;

    public Color Tint { get; set; } = Color.white;
    /// <summary>Vrai pendant son attaque.</summary>
    public bool Busy => busy;
    /// <summary>Nombre d'attaques menées à bout.</summary>
    public int Done { get; private set; }

    /// <summary>Secondes entre deux attaques.</summary>
    protected abstract float Pause { get; }
    /// <summary>Distance du héros en deçà de laquelle elle attaque, même au corps à corps.</summary>
    protected abstract float Far { get; }
    /// <summary>Le moindre coup l'interrompt.</summary>
    protected virtual bool Fragile => false;
    protected virtual bool Wants => true;

    protected abstract IEnumerator Act();
    /// <summary>Remet en ordre ce qu'une interruption a laissé en plan.</summary>
    protected virtual void Clean() { }
    protected virtual void OnDied() { }

    protected virtual void Awake()
    {
        body = GetComponent<EnemyBody>();
        body.Stunned += Interrupt;
        body.Hurt += OnHurt;
        body.Died += Fall;
    }

    protected virtual void OnDestroy()
    {
        if (body == null)
            return;
        body.Stunned -= Interrupt;
        body.Hurt -= OnHurt;
        body.Died -= Fall;
    }

    private void Fall()
    {
        Interrupt();
        StopAllCoroutines();
        OnDied();
    }

    private void Start() => StartCoroutine(Live());

    private IEnumerator Live()
    {
        yield return new WaitForSeconds(Random.Range(0.3f, 1f)); // elle se présente par son attaque
        while (!body.IsDead)
        {
            while (!Ready())
                yield return null;
            busy = true;
            body.Steady = !Fragile;
            body.BeginAction();
            yield return Act();
            Done++;
            Finish();
            yield return new WaitForSeconds(Pause * Random.Range(0.85f, 1.15f));
        }
    }

    private bool Ready()
    {
        if (hero == null)
            hero = FindAnyObjectByType<PlayerController>();
        if (hero == null || !hero.enabled || hero.inDialogueMode || !body.enabled || body.IsStunned || body.IsActing || body.IsStaggered
            || !body.agent.isOnNavMesh)
            return false;
        Vector3 way = hero.transform.position - transform.position;
        float distance = new Vector2(way.x, way.z).magnitude;
        return distance <= Far && Mathf.Abs(way.y) < MaxHeightGap && Wants;
    }

    private void OnHurt()
    {
        if (busy && Fragile)
            Interrupt();
    }

    protected virtual void Interrupt()
    {
        if (!busy)
            return;
        StopAllCoroutines();
        foreach (DangerZone zone in zones)
        {
            if (zone != null)
                Destroy(zone.gameObject);
        }
        Clean();
        Finish();
        if (!body.IsDead)
            StartCoroutine(Live());
    }

    private void Finish()
    {
        busy = false;
        zones.Clear();
        body.Steady = false;
        body.EndAction();
    }

    // ---------------------------------------------------------------- Outils

    protected bool Walks => body is MeleeEnemyController;

    /// <summary>Joue un geste : le premier nom pour ceux qui marchent debout, le second pour les autres.</summary>
    protected void Play(string upright, string crawling, float speed = 1f)
    {
        body.animator.speed = speed;
        body.animator.CrossFadeInFixedTime(Walks ? upright : crawling, 0.12f);
    }

    protected IEnumerator Hold(float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
            yield return null;
    }

    protected IEnumerator Face(float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            body.FaceHero(10f);
            yield return null;
        }
    }

    protected DangerZone Watch(DangerZone zone)
    {
        zones.Add(zone);
        return zone;
    }

    protected static bool Ground(Vector3 wanted, out Vector3 ground, float reach = 2.5f)
    {
        bool found = NavMesh.SamplePosition(wanted, out NavMeshHit hit, reach, NavMesh.AllAreas);
        ground = found ? hit.position : wanted;
        return found;
    }

    protected Vector3 HeroGround => Ground(hero.transform.position, out Vector3 ground) ? ground : hero.transform.position + Vector3.down;

    protected void Thud()
    {
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
    }
}
