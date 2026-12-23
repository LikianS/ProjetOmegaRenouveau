using System.Collections.Generic;
using UnityEngine;

/// <summary>Projectile du joueur : flèche, éclat, ou boule qui explose à l'impact.</summary>
public class Arrow : MonoBehaviour
{
    private const float Speed = 25f;
    private const float Radius = 0.15f;

    [Tooltip("Rayon de l'explosion à l'impact, 0 pour une flèche")]
    public float explosionRadius;

    [Tooltip("Couleur de la gerbe à l'impact")]
    public Color burst = new Color(1f, 0.45f, 0.1f);

    private readonly HashSet<Transform> touched = new HashSet<Transform>();
    private WeaponKind weapon;
    private float stun;
    private float share;
    private float remaining;
    private PlayerStats shooter;
    private Vector3 shotFrom;

    public static void Shoot(Vector3 origin, Vector3 direction, WeaponStats stats, PlayerStats shooter, Vector3 shotFrom,
        float stun = 0f, float share = 1f)
    {
        WeaponKind weapon = WeaponKind.Of(stats.weaponName);
        Arrow arrow = Instantiate(Resources.Load<Arrow>(weapon.projectile), origin, Quaternion.LookRotation(direction));
        // Un tir porte deux fois plus loin que le verrouillage.
        arrow.remaining = stats.range * 2f;
        arrow.weapon = weapon;
        arrow.stun = stun;
        arrow.share = share;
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
            Transform enemy = Combat.LivingEnemy(hit.collider);
            if (enemy != null && touched.Contains(enemy))
                continue;
            if (enemy != null && weapon.pierces)
            {
                // La flèche traverse et poursuit sa route.
                touched.Add(enemy);
                Combat.Hurt(enemy, Damage(), shotFrom, weapon.push * 0.5f, stun);
                continue;
            }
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

    private int Damage() => Mathf.Max(1, Mathf.RoundToInt(shooter.RollDamage() * share));

    private void Hit(Collider other)
    {
        Transform enemy = other != null ? Combat.LivingEnemy(other) : null;
        if (enemy != null)
            Combat.Hurt(enemy, Damage(), shotFrom, weapon.guard == WeaponKind.Guard.Crossbow ? weapon.push : 1f, stun);
        if (explosionRadius <= 0f)
            return;

        // La cible directe a déjà reçu le plein effet ; ses voisins en prennent les deux tiers.
        Combat.HurtArea(transform.position, explosionRadius, () => Damage() * 2 / 3, transform.position, 1f, stun, enemy);
        Effects.Burst(transform.position, burst, explosionRadius);
    }
}
