using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

/// <summary>
/// Ce que tous les ennemis ont en commun : santé, coups reçus, recul, étourdissement et ronde.
/// Aucun ne quitte le sol où il marche ; s'il s'en trouve chassé, il y revient seul.
/// </summary>
public abstract class EnemyBody : MonoBehaviour
{
    [Header("Références")]
    public Animator animator;
    public NavMeshAgent agent;

    [Header("Statistiques")]
    public int maxHealth = 100;
    public EnemyType enemyType;
    public int damage = 10;
    public float meleeAttackRange = 3f;
    public float detectionRange = 15f;
    public float attackCooldown = 2f;

    [Header("Patrouille")]
    public Vector3 patrolCenter;
    public float patrolRadius = 10f;
    public float minPatrolWaitTime = 2f;
    public float maxPatrolWaitTime = 5f;
    public GameObject damageTextPrefab;

    private const float KnockbackTime = 0.15f;
    private const float LostTime = 0.5f, LostReach = 6f;

    protected int currentHealth;
    protected Transform playerTransform;
    protected float attackTimer, patrolWaitTimer;
    protected float defaultSpeed;
    protected bool isInKnockback;

    /// <summary>Vrai pendant une attaque spéciale, dirigée par un autre composant.</summary>
    protected bool acting;

    // Un éclair blanc sur le corps, à chaque coup reçu.
    private const float FlashTime = 0.09f;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static MaterialPropertyBlock white;
    private Renderer[] skins;
    private float flashEnd;

    private Coroutine hitCoroutine, stunCoroutine;
    private float lostTime;

    public abstract bool IsDead { get; }
    public abstract bool IsStunned { get; }
    public float HealthRatio => (float)currentHealth / Mathf.Max(1, maxHealth);
    public bool IsActing => acting;
    /// <summary>Encore sous le choc du dernier coup.</summary>
    public bool IsStaggered => isInKnockback;

    /// <summary>Nom affiché au-dessus de sa vie, vide pour un ennemi ordinaire.</summary>
    public string Title { get; set; }

    /// <summary>Les coups ordinaires le blessent sans l'interrompre ni le repousser.</summary>
    public bool Steady { get; set; }

    /// <summary>Une attaque spéciale de gardien, une fois lancée, ne s'arrête plus. Celle des autres cède à un étourdissement.</summary>
    public bool Unstoppable { get; set; }

    public event Action Hurt, Stunned, Died;

    /// <summary>Durée du geste de douleur, pendant lequel il ne fait rien d'autre.</summary>
    protected abstract float HitDuration { get; }

    protected abstract void StopMoving();
    protected abstract void EnterStun();
    protected abstract void LeaveStun();
    /// <summary>Reprend sa conduite habituelle après une attaque spéciale.</summary>
    protected abstract void Resume();
    protected abstract void PlayHit();
    /// <summary>Tombe : geste, état et retrait du corps.</summary>
    protected abstract void Fall();
    protected abstract void Think(float distanceToPlayer);
    protected abstract void StartPatrol();

    protected virtual void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
        currentHealth = maxHealth;
        if (patrolCenter == Vector3.zero)
            patrolCenter = transform.position;
        defaultSpeed = agent.speed;
        FindHero();
        StartPatrol();
    }

    private bool FindHero()
    {
        if (playerTransform != null)
            return true;
        var hero = FindAnyObjectByType<PlayerController>(); // le bouclier porte aussi le tag Player
        if (hero != null)
            playerTransform = hero.transform;
        return hero != null;
    }

    private void OnDisable()
    {
        if (flashEnd > 0f)
            Paint(null);
        flashEnd = 0f;
    }

    private void Flash()
    {
        if (!isActiveAndEnabled)
            return;
        if (white == null)
        {
            white = new MaterialPropertyBlock();
            white.SetColor(BaseColor, new Color(3f, 2.8f, 2.5f));
        }
        skins ??= GetComponentsInChildren<SkinnedMeshRenderer>();
        flashEnd = Time.time + FlashTime;
        Paint(white);
    }

    private void Paint(MaterialPropertyBlock block)
    {
        foreach (Renderer skin in skins)
        {
            if (skin != null)
                skin.SetPropertyBlock(block);
        }
    }

    private void Update()
    {
        if (flashEnd > 0f && Time.time >= flashEnd)
        {
            flashEnd = 0f;
            Paint(null);
        }
        if (IsDead || !FindHero() || acting || !KeepOnGround() || isInKnockback)
            return;
        Think(Vector3.Distance(transform.position, playerTransform.position));
    }

    /// <summary>Un ennemi hors de la navigation ne pourrait plus ni bouger ni être rejoint : il retourne au sol le plus proche.</summary>
    private bool KeepOnGround()
    {
        if (agent.isOnNavMesh)
        {
            lostTime = 0f;
            return true;
        }
        if (!agent.enabled)
            return false;
        lostTime += Time.deltaTime;
        if (lostTime < LostTime)
            return false;
        lostTime = 0f;
        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, LostReach, NavMesh.AllAreas)
            && !NavMesh.SamplePosition(patrolCenter, out hit, LostReach, NavMesh.AllAreas))
            return false; // la navigation se construit encore : il réessaiera
        agent.Warp(hit.position);
        return agent.isOnNavMesh;
    }

    // ---------------------------------------------------------------- Attaques spéciales

    /// <summary>Suspend sa conduite habituelle, le temps d'une attaque spéciale.</summary>
    public void BeginAction()
    {
        acting = true;
        HaltAgent();
        StopMoving();
    }

    /// <summary>Lui rend sa conduite habituelle.</summary>
    public void EndAction()
    {
        acting = false;
        animator.speed = 1f;
        if (!IsDead && !IsStunned)
            Resume();
    }

    // ---------------------------------------------------------------- Santé

    /// <summary>Change la santé d'un ennemi déjà apparu.</summary>
    public void SetHealth(int health) => maxHealth = currentHealth = Mathf.Max(1, health);

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        EnemyHealthBar.Show(this, currentHealth, maxHealth);
    }

    public virtual void TakeDamage(int damage, Vector3 hitDirection = default, float knockbackForce = 0f)
    {
        if (IsDead)
            return;

        currentHealth -= damage;
        EnemyHealthBar.Show(this, currentHealth, maxHealth);
        ShowDamageText(damage);
        Flash();
        if (currentHealth <= 0)
        {
            CameraShake.Kick(0.3f, 0.15f);
            Die();
            return;
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyHurt(transform.position);
        Hurt?.Invoke();
        if (Steady || IsDead)
            return;
        PlayHit();
        if (hitCoroutine != null)
            StopCoroutine(hitCoroutine);
        hitCoroutine = StartCoroutine(Stagger(hitDirection, knockbackForce));
    }

    private void Die()
    {
        StopAllCoroutines(); // la fin d'un étourdissement ne doit pas le relever
        HaltAgent();
        animator.speed = 1f;
        Fall();
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyDeath(transform.position);
        if (QuestManager.Instance != null)
            QuestManager.Instance.RegisterKill(enemyType);
        Died?.Invoke();
    }

    /// <summary>Recule sans jamais sortir du sol ni traverser un mur, puis se remet.</summary>
    private IEnumerator Stagger(Vector3 direction, float force)
    {
        isInKnockback = true;
        // La vitesse n'est pas modifiée : deux coups rapprochés la laisseraient à zéro.
        HaltAgent();
        direction.y = 0f;
        if (direction != Vector3.zero && force > 0f)
        {
            Vector3 push = direction.normalized * force;
            for (float done = 0f; done < 1f;)
            {
                float step = Mathf.Min(Time.deltaTime / KnockbackTime, 1f - done);
                done += step;
                if (agent.isOnNavMesh)
                    agent.Move(push * step);
                yield return null;
            }
        }
        yield return new WaitForSeconds(HitDuration);

        if (!IsDead && !IsStunned && !acting && agent.isOnNavMesh)
            agent.isStopped = false;
        isInKnockback = false;
    }

    public void Stun(float duration)
    {
        if (IsDead || acting && Unstoppable)
            return;
        if (stunCoroutine != null)
            StopCoroutine(stunCoroutine);
        stunCoroutine = StartCoroutine(StayStunned(duration));
    }

    private IEnumerator StayStunned(float duration)
    {
        EnterStun();
        Stunned?.Invoke();
        if (!IsStunned)
            EnterStun(); // surpris en plein bond, il vient seulement de toucher le sol
        yield return new WaitForSeconds(duration);
        if (IsStunned)
            LeaveStun();
    }

    private void ShowDamageText(int damage)
    {
        if (damageTextPrefab == null)
            return;
        GameObject text = Instantiate(damageTextPrefab, transform.position + Vector3.up * 1.9f, Quaternion.identity);
        if (text.TryGetComponent(out DamageText label))
            label.SetDamageText(damage.ToString());
    }

    // ---------------------------------------------------------------- Déplacements

    protected void HaltAgent()
    {
        if (!agent.isOnNavMesh)
            return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }

    /// <summary>Se tourne vers le héros. Exactement au-dessus ou au-dessous de lui, il ne tourne pas.</summary>
    public void FaceHero(float speed = 5f)
    {
        if (playerTransform == null)
            return;
        Vector3 way = playerTransform.position - transform.position;
        way.y = 0f;
        if (way.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), Time.deltaTime * speed);
    }

    /// <summary>Envoie l'ennemi vers un lieu, au lieu de sa ronde.</summary>
    public void MarchOn(Vector3 center, float radius, float speed)
    {
        patrolCenter = center;
        patrolRadius = radius;
        minPatrolWaitTime = maxPatrolWaitTime = 0.2f;
        agent.speed = defaultSpeed = speed;
        if (agent.isOnNavMesh)
            GetNewPatrolPoint(); // tout de suite, sans finir la ronde commencée
    }

    protected bool PatrolIsOver => !agent.pathPending && (!agent.hasPath || agent.remainingDistance < 0.5f);

    protected void GetNewPatrolPoint()
    {
        Vector2 way = Random.insideUnitCircle * patrolRadius;
        if (NavMesh.SamplePosition(patrolCenter + new Vector3(way.x, 0f, way.y), out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeAttackRange);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(patrolCenter, patrolRadius);
    }
}
