using UnityEngine;

/// <summary>Le squelette : il fait sa ronde, poursuit le héros et frappe de près.</summary>
public class MeleeEnemyController : EnemyBody
{
    public float chaseSpeed = 4f;

    private enum EnemyState { Idle, Patrol, Wait, Chase, MeleeAttack, Stunned, Dead }
    private EnemyState currentState;

    private static readonly int SpeedId = Animator.StringToHash("speed"), AttackId = Animator.StringToHash("isAttacking"),
        HitId = Animator.StringToHash("isHit"), StunId = Animator.StringToHash("isStunned"), DieId = Animator.StringToHash("Die");

    public override bool IsDead => currentState == EnemyState.Dead;
    public override bool IsStunned => currentState == EnemyState.Stunned;
    protected override float HitDuration => 0.75f;

    protected override void StartPatrol() => ChangeState(EnemyState.Patrol);

    protected override void StopMoving()
    {
        animator.SetFloat(SpeedId, 0f);
        animator.SetBool(AttackId, false);
    }

    protected override void Resume()
    {
        animator.CrossFadeInFixedTime("Attente", 0.2f);
        currentState = EnemyState.Idle; // il reprend la poursuite dès l'image suivante
    }

    protected override void PlayHit() => animator.SetTrigger(HitId);

    protected override void EnterStun() => ChangeState(EnemyState.Stunned);

    protected override void LeaveStun() => ChangeState(EnemyState.Chase);

    protected override void Fall()
    {
        currentState = EnemyState.Dead;
        animator.SetTrigger(DieId);
        Destroy(gameObject, 3f);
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
                else
                    animator.SetFloat(SpeedId, agent.velocity.magnitude);
                break;

            case EnemyState.Wait:
                patrolWaitTimer -= Time.deltaTime;
                if (seen)
                    ChangeState(EnemyState.Chase);
                else if (patrolWaitTimer <= 0f)
                    ChangeState(EnemyState.Patrol);
                break;

            case EnemyState.Chase:
                Chase(distanceToPlayer, seen);
                break;

            case EnemyState.MeleeAttack:
                Strike(distanceToPlayer);
                break;
        }
    }

    private void Chase(float distanceToPlayer, bool seen)
    {
        if (!seen)
        {
            ChangeState(EnemyState.Patrol);
            return;
        }
        if (distanceToPlayer <= meleeAttackRange)
        {
            ChangeState(EnemyState.MeleeAttack);
            return;
        }
        agent.isStopped = false;
        agent.SetDestination(playerTransform.position);
        FaceHero();
        animator.SetFloat(SpeedId, agent.velocity.magnitude);
    }

    private void Strike(float distanceToPlayer)
    {
        if (distanceToPlayer > meleeAttackRange)
        {
            ChangeState(EnemyState.Chase);
            return;
        }
        agent.isStopped = true;
        FaceHero();
        attackTimer -= Time.deltaTime;
        bool now = attackTimer <= 0f;
        animator.SetBool(AttackId, now);
        if (!now)
            return;
        attackTimer = attackCooldown;
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayEnemyAttackMelee(transform.position);
    }

    private void ChangeState(EnemyState newState)
    {
        if (currentState == newState || currentState == EnemyState.Dead || !agent.isOnNavMesh)
            return;

        agent.isStopped = newState != EnemyState.Patrol && newState != EnemyState.Chase;
        agent.speed = newState == EnemyState.Chase ? chaseSpeed : defaultSpeed;
        if (agent.isStopped)
            animator.SetFloat(SpeedId, 0f);
        animator.SetBool(AttackId, false);
        SoundManager sound = SoundManager.Instance;

        switch (newState)
        {
            case EnemyState.Patrol:
                if (sound != null)
                    sound.PlayEnemyWalk(transform.position);
                GetNewPatrolPoint();
                break;

            case EnemyState.Wait:
                patrolWaitTimer = Random.Range(minPatrolWaitTime, maxPatrolWaitTime);
                break;

            case EnemyState.Chase:
                if (sound != null)
                    sound.PlayEnemyRun(transform.position);
                break;

            case EnemyState.MeleeAttack:
                attackTimer = attackCooldown;
                break;

            case EnemyState.Stunned:
                animator.SetTrigger(StunId);
                break;
        }
        currentState = newState;
    }
}
