using System.Collections;
using UnityEngine;

/// <summary>Le Farceur saute sur le héros, puis recommence aussitôt : le second bond est plus court.</summary>
public class BouncerTrait : MonsterTrait
{
    private const float Radius = 2.3f, FirstDelay = 1f, SecondDelay = 0.75f, Height = 3f, Reach = 9f;

    protected override float Pause => 5.5f;
    protected override float Far => 10f;

    protected override IEnumerator Act()
    {
        yield return Bounce(FirstDelay);
        yield return Hold(0.25f);
        yield return Bounce(SecondDelay);
        yield return Hold(0.7f);
    }

    private IEnumerator Bounce(float delay)
    {
        Vector3 from = transform.position, way = hero.transform.position - from;
        way.y = 0f;
        way = Vector3.ClampMagnitude(way, Reach);
        // Il retombe juste devant le héros, sur un sol où il pourra marcher.
        if (!Ground(from + way.normalized * Mathf.Max(0f, way.magnitude - 1f), out Vector3 to) || Mathf.Abs(to.y - from.y) > 3f)
            yield break;
        Watch(DangerZone.Warn(body, to, Radius, delay, body.damage, Tint));
        Play("Saut", "Walk", 2f);
        if (way.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(way);
        body.agent.enabled = false;
        const float crouch = 0.3f;
        for (float t = 0f; t < delay; t += Time.deltaTime)
        {
            float fly = Mathf.Clamp01((t / delay - crouch) / (1f - crouch));
            transform.position = Vector3.Lerp(from, to, fly) + Vector3.up * (4f * Height * fly * (1f - fly));
            yield return null;
        }
        transform.position = to;
        body.agent.enabled = true;
        Play("Attente", "Idle");
        Thud();
    }

    /// <summary>Arrêté en plein vol, il retombe au sol.</summary>
    protected override void Clean()
    {
        if (body.agent.enabled)
            return;
        if (Ground(transform.position, out Vector3 ground, 6f))
            transform.position = ground;
        body.agent.enabled = true;
    }
}
