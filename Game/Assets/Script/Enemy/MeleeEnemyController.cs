using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class MeleeEnemyController : MonoBehaviour
{
    [Header("Références")]
    public Animator animator;
    public NavMeshAgent agent;

    [Header("Statistiques")]
    public int maxHealth = 100;
    public EnemyType enemyType;
    private int currentHealth;
    public int damage = 10;
    public float meleeAttackRange = 3f;
    public float detectionRange = 15f;
    public float attackCooldown = 2f;
    public float chaseSpeed = 4f;

    [Header("Patrouille")]
    public Vector3 patrolCenter;
    public float patrolRadius = 10f;
    public float minPatrolWaitTime = 2f;
    public float maxPatrolWaitTime = 5f;

    private enum EnemyState { Idle, Patrol, Wait, Chase, MeleeAttack, Stunned, Dead }
    private EnemyState currentState;

    private Transform playerTransform;
    private float attackTimer;
    private float patrolWaitTimer;
    private Vector3 nextPatrolPoint;
    private float defaultSpeed;

    private int animIDIsDead;

    public GameObject damageTextPrefab;

    private Coroutine hitCoroutine;
    private Coroutine stunCoroutine;
    private bool isInKnockback = false;

    public bool IsDead => currentState == EnemyState.Dead;
    public bool IsStunned => currentState == EnemyState.Stunned;
    public float HealthRatio => (float)currentHealth / maxHealth;

    /// <summary>Les coups ordinaires le blessent sans l'interrompre ni le repousser.</summary>
    public bool Steady { get; set; }

    /// <summary>Vrai pendant une attaque spéciale, dirigée par un autre composant.</summary>
    private bool acting;

    /// <summary>Suspend sa conduite habituelle, le temps d'une attaque spéciale.</summary>
    public void BeginAction()
    {
        acting = true;
        HaltAgent();
        animator.SetFloat("speed", 0f);
        animator.SetBool("isAttacking", false);
    }

    /// <summary>Lui rend sa conduite habituelle.</summary>
    public void EndAction()
    {
        acting = false;
        animator.speed = 1f;
        if (IsDead || IsStunned)
            return;
        animator.CrossFadeInFixedTime("Attente", 0.2f);
        currentState = EnemyState.Idle; // il reprend la poursuite dès l'image suivante
    }

    /// <summary>Change la santé d'un ennemi déjà apparu.</summary>
    public void SetHealth(int health) => maxHealth = currentHealth = health;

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

    private void Awake()
    {
        if (agent == null)
            agent = GetComponent<NavMeshAgent>();

        if (animator == null)
            animator = GetComponent<Animator>();

        currentHealth = maxHealth;

        if (patrolCenter == Vector3.zero)
            patrolCenter = transform.position;

        playerTransform = FindAnyObjectByType<PlayerController>().transform; // le bouclier porte aussi le tag Player

        AssignAnimationIDs();
        defaultSpeed = agent.speed;

        ChangeState(EnemyState.Patrol);
    }

    private void AssignAnimationIDs()
    {
        animIDIsDead = Animator.StringToHash("Die");
    }

    private void Update()
    {
        if (currentState == EnemyState.Dead)
            return;

        if (isInKnockback || acting)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdleState(distanceToPlayer);
                break;

            case EnemyState.Patrol:
                HandlePatrolState(distanceToPlayer);
                break;

            case EnemyState.Chase:
                HandleChaseState(distanceToPlayer);
                break;

            case EnemyState.MeleeAttack:
                HandleMeleeAttackState(distanceToPlayer);
                break;

            case EnemyState.Wait:
                HandleWaitState(distanceToPlayer);
                break;

            case EnemyState.Stunned:
                break;
        }
    }

    private void HandleIdleState(float distanceToPlayer)
    {
        if (distanceToPlayer <= detectionRange)
        {
            ChangeState(EnemyState.Chase);
        }
        else
        {
            ChangeState(EnemyState.Patrol);
        }
    }
    private void HandleWaitState(float distanceToPlayer)
    {
        patrolWaitTimer -= Time.deltaTime;

        if (patrolWaitTimer <= 0)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        if (distanceToPlayer <= detectionRange)
        {
            ChangeState(EnemyState.Chase);
        }
    }

    private void HandlePatrolState(float distanceToPlayer)
    {
        if (!agent.pathPending && (!agent.hasPath || agent.remainingDistance < 0.5f))
        {
            ChangeState(EnemyState.Wait);
            return;
        }

        if (distanceToPlayer <= detectionRange)
        {
            ChangeState(EnemyState.Chase);
        }

        float currentSpeed = agent.velocity.magnitude;
        animator.SetFloat("speed", currentSpeed);
    }
    private void HandleChaseState(float distanceToPlayer)
    {
        if (distanceToPlayer > detectionRange)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }
        else if (distanceToPlayer <= meleeAttackRange)
        {
            ChangeState(EnemyState.MeleeAttack);
            return;
        }

        agent.isStopped = false;
        agent.SetDestination(playerTransform.position);

        FaceTarget();

        float currentSpeed = agent.velocity.magnitude;
        animator.SetFloat("speed", currentSpeed);
    }

    private void HandleMeleeAttackState(float distanceToPlayer)
    {
        if (distanceToPlayer > meleeAttackRange)
        {
            ChangeState(EnemyState.Chase);
            return;
        }

        agent.isStopped = true;

        FaceTarget();

        attackTimer -= Time.deltaTime;

        if (attackTimer <= 0f)
        {
            animator.SetBool("isAttacking", true);
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
            attackTimer = attackCooldown;
        }
        else
        {
            animator.SetBool("isAttacking", false);
        }
    }

    public void TakeDamage(int damage, Vector3 hitDirection = default, float knockbackForce = 100f)
    {
        if (currentState == EnemyState.Dead)
            return;

        currentHealth -= damage;
        EnemyHealthBar.Show(this, currentHealth, maxHealth);
        ShowDamageText(damage);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            SoundManager.Instance.PlayEnemyHurt(transform.position);
            if (Steady)
                return;
            animator.SetTrigger("isHit");
            if (hitCoroutine != null)
                StopCoroutine(hitCoroutine);
            hitCoroutine = StartCoroutine(HitStunAndKnockbackCoroutine(hitDirection, knockbackForce));
        }
    }

    private IEnumerator HitStunAndKnockbackCoroutine(Vector3 hitDirection, float knockbackForce)
    {
        isInKnockback = true;
        // La vitesse n'est pas modifiée : deux coups rapprochés la laisseraient à zéro.
        HaltAgent();

        // Knockback
        if (hitDirection != Vector3.zero && knockbackForce > 0f)
        {
            float knockbackTime = 0.15f;
            Vector3 start = transform.position;
            Vector3 end = start + hitDirection.normalized * knockbackForce;
            float elapsed = 0f;
            while (elapsed < knockbackTime)
            {
                transform.position = Vector3.Lerp(start, end, elapsed / knockbackTime);
                elapsed += Time.deltaTime;
                yield return null;
            }
            transform.position = end;
        }

        // Attendre un temps fixe pour simuler la durée de l'animation de hit
        float hitAnimationDuration = 0.75f; // Durée de l'animation de hit en secondes
        yield return new WaitForSeconds(hitAnimationDuration);

        // === RESTAURE LA VITESSE ET LE MOUVEMENT ===
        if (currentState != EnemyState.Dead && currentState != EnemyState.Stunned && !acting && agent.isOnNavMesh)
            agent.isStopped = false;
        isInKnockback = false;
    }

    private void HaltAgent()
    {
        if (!agent.isOnNavMesh)
            return;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
    }


    private void Die()
    {
        currentState = EnemyState.Dead;
        StopAllCoroutines(); // la fin d'un étourdissement ne doit pas le relever
        HaltAgent();
        animator.speed = 1f;
        animator.SetTrigger(animIDIsDead);
        Destroy(gameObject, 3f);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyDeath(transform.position);
        if (QuestManager.Instance != null)
            QuestManager.Instance.RegisterKill(enemyType);
    }
    private void FaceTarget()
    {
        if (isInKnockback) return; // Ne pas tourner pendant le knockback
        Vector3 direction = (playerTransform.position - transform.position).normalized;
        Quaternion lookRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.z));
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 5f);
    }

    private void GetNewPatrolPoint()
    {
        Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
        Vector3 randomDirection = new Vector3(randomCircle.x, 0, randomCircle.y);

        Vector3 targetPosition = patrolCenter + randomDirection;

        if (NavMesh.SamplePosition(targetPosition, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
        {
            nextPatrolPoint = hit.position;
            agent.SetDestination(nextPatrolPoint);
        }
        else
        {
            nextPatrolPoint = transform.position;
        }
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState || currentState == EnemyState.Dead)
            return;
        
        // Safety check: ensure agent is enabled before trying to control it
        if (agent == null || !agent.isOnNavMesh || !agent.enabled)
            return;

        switch (newState)
        {
            case EnemyState.Idle:
                agent.isStopped = true;
                agent.speed = defaultSpeed;
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayEnemyWalk(transform.position);
                animator.SetFloat("speed", 0f);
                break;

            case EnemyState.Patrol:
                agent.isStopped = false;
                agent.speed = defaultSpeed;
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayEnemyWalk(transform.position);
                GetNewPatrolPoint();
                break;

            case EnemyState.Wait:
                agent.isStopped = true;
                agent.speed = defaultSpeed;
                patrolWaitTimer = Random.Range(minPatrolWaitTime, maxPatrolWaitTime);
                animator.SetFloat("speed", 0f);
                break;

            case EnemyState.Chase:
                agent.speed = chaseSpeed;
                agent.isStopped = false;
                if (SoundManager.Instance != null)
                    SoundManager.Instance.PlayEnemyRun(transform.position);
                break;

            case EnemyState.MeleeAttack:
                agent.isStopped = true;
                agent.speed = defaultSpeed;
                attackTimer = attackCooldown;
                animator.SetFloat("speed", 0f);
                break;

            case EnemyState.Dead:
                agent.isStopped = true;
                agent.speed = defaultSpeed;
                SoundManager.Instance.PlayEnemyDeath(transform.position);
                animator.SetTrigger(animIDIsDead);
                break;

            case EnemyState.Stunned:
                agent.isStopped = true;
                agent.speed = 0f;
                animator.SetFloat("speed", 0f);
                animator.SetTrigger("isStunned");
                break;
        }

        currentState = newState;
    }
    public void Stun(float duration)
    {
        // Une attaque spéciale lancée ne s'arrête plus.
        if (currentState == EnemyState.Dead || acting && Steady)
            return;

        if (stunCoroutine != null)
            StopCoroutine(stunCoroutine);
        stunCoroutine = StartCoroutine(StunCoroutine(duration));
    }

    private IEnumerator StunCoroutine(float duration)
    {
        ChangeState(EnemyState.Stunned);

        yield return new WaitForSeconds(duration);
        if (currentState == EnemyState.Stunned)
            ChangeState(EnemyState.Chase);
    }
    private void ShowDamageText(int damage)
    {
        if (damageTextPrefab != null)
        {
            GameObject damageTextInstance = Instantiate(damageTextPrefab, transform.position + Vector3.up * 2f, Quaternion.identity);

            DamageText damageText = damageTextInstance.GetComponent<DamageText>();
            if (damageText != null)
            {
                damageText.SetDamageText(damage.ToString());
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeAttackRange);

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(patrolCenter, patrolRadius);
    }
}
