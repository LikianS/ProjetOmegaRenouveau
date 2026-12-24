using UnityEngine;
using UnityEngine.AI;

public enum EnemyType
{
    Squelette,
    Araignee
}

/// <summary>L'araignée : elle tire de loin, mord de près, appelle les siennes et s'enfuit une fois quand elle va mal.</summary>
public class EnemyController : EnemyBody
{
    [Header("Zones d'attaque")]
    public float rangedAttackRange = 15f;
    public float loseTargetRange = 25f;
    public float meleeTransitionRange = 10f;
    public float chaseSpeed = 5f;

    [Header("Projectile Settings")]
    public GameObject projectilePrefab;
    public Transform projectileSpawnPoint;

    [Header("Fuite")]
    public float fleeThreshold = 0.3f;
    public float fleeDistance = 10f;
    public float fleeSpeed = 7f;

    [Header("Effets Sonores")]
    public AudioClip meleeAttackSound;
    public AudioClip rangedAttackSound;
    public AudioClip hitSound;
    public AudioClip deathSound;

    private const float ShotSpeed = 10f, BackupReach = 15f;
    // Elle fuit un moment, puis revient se battre : sinon, coincée contre un mur, elle ne ferait plus rien.
    private const float FleeTime = 4f, FleeThought = 0.3f;

    private enum EnemyState { Idle, Patrol, Wait, Chase, MeleeAttack, RangedAttack, Flee, Stunned, Dead }
    private EnemyState currentState;

    private static readonly int MovingId = Animator.StringToHash("isMoving"), BiteId = Animator.StringToHash("isAttackingM"),
        ShootId = Animator.StringToHash("isAttackingD"), HitId = Animator.StringToHash("isHit"),
        DeadId = Animator.StringToHash("isDead"), StunId = Animator.StringToHash("isStunned");

    private bool hasCalledForBackup, hasFled;
    private float fleeEnd, nextFleeThought;
    private AudioSource audioSource;

    public override bool IsDead => currentState == EnemyState.Dead;
    public override bool IsStunned => currentState == EnemyState.Stunned;
    protected override float HitDuration => 0.5f;

    protected override void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        base.Awake();
    }

    protected override void StartPatrol() => ChangeState(EnemyState.Patrol);

    protected override void StopMoving()
    {
        animator.SetBool(MovingId, false);
        animator.SetBool(BiteId, false);
        animator.SetBool(ShootId, false);
    }

    protected override void Resume()
    {
        animator.CrossFadeInFixedTime("Idle", 0.2f);
        currentState = EnemyState.Idle;
    }

    protected override void PlayHit() => animator.SetTrigger(HitId);

    protected override void EnterStun() => ChangeState(EnemyState.Stunned);

    protected override void LeaveStun() => ChangeState(EnemyState.Chase);

    protected override void Fall()
    {
        currentState = EnemyState.Dead;
        StopMoving();
        animator.SetTrigger(DeadId);
        Destroy(gameObject, 2f);
    }

    public override void TakeDamage(int damage, Vector3 hitDirection = default, float knockbackForce = 0f)
    {
        base.TakeDamage(damage, hitDirection, knockbackForce);
        if (!IsDead && TryGetComponent(out HitFeedback feedback))
            feedback.PlayHitFeedback();
        if (!IsDead && !acting && !hasFled && HealthRatio <= fleeThreshold)
            ChangeState(EnemyState.Flee);
    }

    protected override void Think(float distanceToPlayer)
    {
        bool seen = distanceToPlayer <= detectionRange;
        switch (currentState)
        {
            case EnemyState.Idle:
                ChangeState(seen ? EnemyState.Chase : EnemyState.Patrol);
                break;

            case EnemyState.Patrol:
                if (seen)
                    ChangeState(EnemyState.Chase);
                else if (PatrolIsOver)
                    ChangeState(EnemyState.Wait);
                break;

            case EnemyState.Wait:
                patrolWaitTimer -= Time.deltaTime;
                if (seen)
                    ChangeState(EnemyState.Chase);
                else if (patrolWaitTimer <= 0f)
                    ChangeState(EnemyState.Patrol);
                break;

            case EnemyState.Chase:
                CallForBackup();
                if (distanceToPlayer > loseTargetRange)
                    ChangeState(EnemyState.Patrol);
                else if (distanceToPlayer <= meleeTransitionRange)
                    ChangeState(EnemyState.MeleeAttack);
                else if (distanceToPlayer <= rangedAttackRange)
                    ChangeState(EnemyState.RangedAttack);
                else
                    Approach();
                break;

            case EnemyState.MeleeAttack:
                if (distanceToPlayer > meleeTransitionRange)
                    ChangeState(distanceToPlayer <= rangedAttackRange ? EnemyState.RangedAttack : seen ? EnemyState.Chase : EnemyState.Patrol);
                else if (distanceToPlayer > meleeAttackRange)
                    Approach();
                else
                    Attack(BiteId);
                break;

            case EnemyState.RangedAttack:
                if (distanceToPlayer <= meleeTransitionRange)
                    ChangeState(EnemyState.MeleeAttack);
                else if (distanceToPlayer > rangedAttackRange)
                    ChangeState(seen ? EnemyState.Chase : EnemyState.Patrol);
                else
                    Attack(ShootId);
                break;

            case EnemyState.Flee:
                Flee(distanceToPlayer);
                break;
        }
    }

    private void Approach()
    {
        agent.isStopped = false;
        agent.SetDestination(playerTransform.position);
        animator.SetBool(BiteId, false);
        animator.SetBool(MovingId, true);
    }

    /// <summary>Mord ou tire, sur place, face au héros.</summary>
    private void Attack(int gesture)
    {
        agent.isStopped = true;
        animator.SetBool(MovingId, false);
        FaceHero();
        attackTimer -= Time.deltaTime;
        bool now = attackTimer <= 0f;
        animator.SetBool(gesture, now);
        if (!now)
            return;

        attackTimer = attackCooldown;
        bool bite = gesture == BiteId;
        if (!bite)
            LaunchProjectile();
        if (SoundManager.Instance != null)
        {
            if (bite)
                SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
            else
                SoundManager.Instance?.PlayEnemyAttackRanged(transform.position);
        }
        AudioClip clip = bite ? meleeAttackSound : rangedAttackSound;
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    public void LaunchProjectile()
    {
        if (projectilePrefab == null || projectileSpawnPoint == null || playerTransform == null)
            return;
        GameObject shot = Instantiate(projectilePrefab, projectileSpawnPoint.position, Quaternion.identity);
        if (shot.TryGetComponent(out Projectile projectile))
            projectile.Initialize(playerTransform.position, ShotSpeed);
    }

    private void Flee(float distanceToPlayer)
    {
        if (Time.time >= fleeEnd || distanceToPlayer >= loseTargetRange)
        {
            ChangeState(EnemyState.Idle);
            return;
        }
        if (Time.time < nextFleeThought)
            return;
        nextFleeThought = Time.time + FleeThought;
        Vector3 away = transform.position - playerTransform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f)
            away = -transform.forward;
        if (NavMesh.SamplePosition(transform.position + away.normalized * fleeDistance, out NavMeshHit hit, fleeDistance, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    public void CallForBackup()
    {
        if (hasCalledForBackup)
            return;
        hasCalledForBackup = true;
        foreach (Collider part in Physics.OverlapSphere(transform.position, BackupReach))
        {
            if (part.TryGetComponent(out EnemyController ally) && ally != this)
                ally.ReceiveBackupCall();
        }
    }

    public void ReceiveBackupCall()
    {
        if (currentState == EnemyState.Patrol || currentState == EnemyState.Wait)
            ChangeState(EnemyState.Chase);
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState || currentState == EnemyState.Dead || !agent.isOnNavMesh)
            return;

        StopMoving();
        bool moves = newState == EnemyState.Patrol || newState == EnemyState.Chase || newState == EnemyState.MeleeAttack || newState == EnemyState.Flee;
        agent.isStopped = !moves;
        agent.stoppingDistance = 0f;
        animator.SetBool(MovingId, moves);
        SoundManager sound = SoundManager.Instance;

        switch (newState)
        {
            case EnemyState.Patrol:
                agent.speed = defaultSpeed;
                if (sound != null)
                    sound.PlayEnemyWalk(transform.position);
                GetNewPatrolPoint();
                break;

            case EnemyState.Wait:
                patrolWaitTimer = Random.Range(minPatrolWaitTime, maxPatrolWaitTime);
                break;

            case EnemyState.Chase:
                agent.speed = chaseSpeed;
                agent.stoppingDistance = Mathf.Min(meleeTransitionRange, rangedAttackRange) * 0.9f;
                if (sound != null)
                    sound.PlayEnemyRun(transform.position);
                break;

            case EnemyState.MeleeAttack:
                agent.speed = chaseSpeed;
                agent.stoppingDistance = meleeAttackRange * 0.9f;
                attackTimer = attackCooldown;
                break;

            case EnemyState.RangedAttack:
                attackTimer = attackCooldown;
                break;

            case EnemyState.Flee:
                hasFled = true;
                fleeEnd = Time.time + FleeTime;
                nextFleeThought = 0f;
                agent.speed = fleeSpeed;
                break;

            case EnemyState.Stunned:
                animator.SetTrigger(StunId);
                break;
        }
        currentState = newState;
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, rangedAttackRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, meleeTransitionRange);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, loseTargetRange);
    }
}
