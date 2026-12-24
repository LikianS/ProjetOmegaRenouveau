using UnityEngine;

public class EnemyAttackCollider : MonoBehaviour
{
    public EnemyController enemyController;
    public MeleeEnemyController meleeEnemyController;

    // Le joueur a plusieurs colliders : une même attaque ne doit le toucher qu'une fois.
    private const float HitInterval = 0.4f;
    private float lastHitTime = float.NegativeInfinity;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || Time.time - lastHitTime < HitInterval)
            return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null)
            return;

        lastHitTime = Time.time;
        EnemyBody body = enemyController != null ? enemyController : meleeEnemyController;
        if (body != null && !body.IsDead && player.TakeDamage(body.damage))
            body.Stun(PlayerController.ParryStunDuration);
    }
}
