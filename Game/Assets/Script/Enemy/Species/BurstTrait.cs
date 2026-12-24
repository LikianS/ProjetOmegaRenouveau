using System.Collections;
using UnityEngine;

/// <summary>La Fournaise court sur le héros, enfle et éclate. Son feu brûle aussi les siens ; la vaincre avant l'éteint.</summary>
public class BurstTrait : MonsterTrait
{
    private const float Radius = 3.3f, Delay = 1.25f, Swelling = 1.35f;
    private const int FriendlyFire = 35;

    private Vector3 size;

    protected override float Pause => 1.4f;
    protected override float Far => 2.8f;

    protected override IEnumerator Act()
    {
        size = transform.localScale;
        Watch(DangerZone.Warn(body, transform.position, Radius, Delay, body.damage * 3 / 2, Tint));
        Play("Cri", "Attack_2", 0.6f);
        for (float t = 0f; t < Delay + 0.1f; t += Time.deltaTime)
        {
            // Elle palpite de plus en plus vite.
            float swell = t / Delay;
            transform.localScale = size * (1f + (Swelling - 1f) * swell + 0.05f * Mathf.Sin(t * t * 30f));
            yield return null;
        }
        Effects.Burst(transform.position + Vector3.up, Tint, 4f, 70);
        Combat.HurtArea(transform.position, Radius, () => FriendlyFire, transform.position, 1.5f, 0f, transform);
        body.TakeDamage(body.maxHealth * 2);
    }

    protected override void Clean() => transform.localScale = size;
}
