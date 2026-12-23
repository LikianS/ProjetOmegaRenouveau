using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Recherche d'ennemis et dégâts de zone, communs aux armes et aux compétences.</summary>
public static class Combat
{
    /// <summary>Ennemi vivant auquel appartient ce collider, ou null.</summary>
    public static Transform LivingEnemy(Component part)
    {
        var melee = part.GetComponentInParent<MeleeEnemyController>();
        if (melee != null)
            return melee.IsDead ? null : melee.transform;
        var enemy = part.GetComponentInParent<EnemyController>();
        return enemy != null && !enemy.IsDead ? enemy.transform : null;
    }

    public static void Hurt(Transform enemy, int damage, Vector3 from, float push, float stun = 0f)
    {
        Vector3 direction = enemy.position - from;
        direction.y = 0f;
        direction.Normalize();

        if (enemy.TryGetComponent(out MeleeEnemyController melee))
        {
            melee.TakeDamage(damage, direction, push);
            if (stun > 0f && !melee.IsDead)
                melee.Stun(stun);
        }
        else if (enemy.TryGetComponent(out EnemyController other))
        {
            other.TakeDamage(damage, direction, push);
            if (stun > 0f && !other.IsDead)
                other.Stun(stun);
        }
    }

    /// <summary>Blesse une fois chaque ennemi de la zone. Renvoie le nombre d'ennemis touchés.</summary>
    public static int HurtArea(Vector3 center, float radius, Func<int> damage, Vector3 from, float push,
        float stun = 0f, Transform except = null)
    {
        return HurtAll(Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore), damage, from, push, stun, except);
    }

    /// <summary>Blesse une fois chaque ennemi sur le trajet d'un coup d'estoc.</summary>
    public static int HurtLine(Vector3 start, Vector3 end, float radius, Func<int> damage, Vector3 from, float push, float stun = 0f) =>
        HurtAll(Physics.OverlapCapsule(start, end, radius, ~0, QueryTriggerInteraction.Ignore), damage, from, push, stun, null);

    private static int HurtAll(Collider[] parts, Func<int> damage, Vector3 from, float push, float stun, Transform except)
    {
        var touched = new HashSet<Transform>();
        foreach (Collider part in parts)
        {
            Transform enemy = LivingEnemy(part);
            if (enemy != null && enemy != except && touched.Add(enemy))
                Hurt(enemy, damage(), from, push, stun);
        }
        return touched.Count;
    }
}
