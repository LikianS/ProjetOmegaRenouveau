using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>La Pleureuse console les siens et leur rend de la santé. N'importe quel coup la fait taire : à vaincre d'abord.</summary>
public class HealerTrait : MonsterTrait
{
    private const float Reach = 10f, Delay = 1.6f, Share = 0.3f, Worry = 0.85f;

    protected override float Pause => 5f;
    protected override float Far => 25f;
    protected override bool Fragile => true;
    protected override bool Wants => Family().Any(e => e.HealthRatio < Worry);

    private IEnumerable<EnemyBody> Family() => FindObjectsByType<EnemyBody>(FindObjectsSortMode.None)
        .Where(e => !e.IsDead && Vector3.Distance(e.transform.position, transform.position) < Reach);

    protected override IEnumerator Act()
    {
        Play("Incantation", "Attack_2");
        Effects.Ring(transform.position + Vector3.up * 0.2f, Tint, Reach * 0.5f);
        yield return Hold(Delay);
        Effects.Ring(transform.position + Vector3.up * 0.2f, Tint, Reach);
        foreach (EnemyBody one in Family().Where(e => e.HealthRatio < 1f).ToList())
        {
            one.Heal(Mathf.CeilToInt(one.maxHealth * Share));
            Effects.Burst(one.transform.position + Vector3.up, Tint, 0.8f, 16);
        }
    }
}
