using UnityEngine;

/// <summary>Flèche tirée par le joueur : file tout droit et blesse le premier ennemi touché.</summary>
public class Arrow : MonoBehaviour
{
    private const float Speed = 25f;
    private const float Radius = 0.15f;

    private float remaining;
    private PlayerStats shooter;
    private Vector3 shotFrom;

    public static void Shoot(Vector3 origin, Vector3 direction, float range, PlayerStats shooter, Vector3 shotFrom)
    {
        Arrow arrow = Instantiate(Resources.Load<Arrow>("Arrow"), origin, Quaternion.LookRotation(direction));
        // Un tir porte deux fois plus loin que le verrouillage.
        arrow.remaining = range * 2f;
        arrow.shooter = shooter;
        arrow.shotFrom = shotFrom;
    }

    private void Update()
    {
        float step = Mathf.Min(Speed * Time.deltaTime, remaining);
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, Radius, transform.forward, step, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<PlayerController>() != null)
                continue;
            Hit(hit.collider);
            Destroy(gameObject);
            return;
        }

        transform.position += transform.forward * step;
        remaining -= step;
        if (remaining <= 0f)
            Destroy(gameObject);
    }

    private void Hit(Collider other)
    {
        Vector3 push = other.transform.position - shotFrom;
        push.y = 0f;
        var melee = other.GetComponentInParent<MeleeEnemyController>();
        var enemy = other.GetComponentInParent<EnemyController>();
        if (melee != null)
            melee.TakeDamage(shooter.RollDamage(), push.normalized, 1f);
        else if (enemy != null)
            enemy.TakeDamage(shooter.RollDamage(), push.normalized, 1f);
    }
}
