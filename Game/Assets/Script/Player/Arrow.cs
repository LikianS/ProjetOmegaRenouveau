using UnityEngine;

/// <summary>Projectile du joueur : flèche, ou boule de feu qui explose à l'impact.</summary>
public class Arrow : MonoBehaviour
{
    private const float Speed = 25f;
    private const float Radius = 0.15f;

    [Tooltip("Rayon de l'explosion à l'impact, 0 pour une flèche")]
    public float explosionRadius;

    private float remaining;
    private PlayerStats shooter;
    private Vector3 shotFrom;

    public static void Shoot(Vector3 origin, Vector3 direction, WeaponStats weapon, PlayerStats shooter, Vector3 shotFrom)
    {
        Arrow arrow = Instantiate(Resources.Load<Arrow>(weapon.weaponName == "Bâton" ? "Fireball" : "Arrow"), origin, Quaternion.LookRotation(direction));
        // Un tir porte deux fois plus loin que le verrouillage.
        arrow.remaining = weapon.range * 2f;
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
            transform.position += transform.forward * hit.distance;
            Hit(hit.collider);
            Destroy(gameObject);
            return;
        }

        transform.position += transform.forward * step;
        remaining -= step;
        if (remaining <= 0f)
        {
            Hit(null);
            Destroy(gameObject);
        }
    }

    private void Hit(Collider other)
    {
        Transform enemy = other != null ? Combat.LivingEnemy(other) : null;
        if (enemy != null)
            Combat.Hurt(enemy, shooter.RollDamage(), shotFrom, 1f);
        if (explosionRadius <= 0f)
            return;

        // La cible directe a déjà reçu le plein effet ; ses voisins en prennent les deux tiers.
        Combat.HurtArea(transform.position, explosionRadius, () => shooter.RollDamage() * 2 / 3, transform.position, 1f, 0f, enemy);
        Effects.Burst(transform.position, Effects.Fire, explosionRadius);
    }
}
