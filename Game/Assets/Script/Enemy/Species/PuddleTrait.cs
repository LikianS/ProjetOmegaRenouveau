using System.Collections;
using UnityEngine;

/// <summary>L'Outre crache son eau : la flaque qui reste ralentit qui y marche.</summary>
public class PuddleTrait : MonsterTrait
{
    private const float Radius = 2.6f, Delay = 1.1f, Height = 4f, PuddleLife = 6f;

    private GameObject drop;

    protected override float Pause => 6f;
    protected override float Far => 13f;

    protected override IEnumerator Act()
    {
        yield return Face(0.3f);
        Vector3 spot = HeroGround, from = transform.position + Vector3.up * 1.6f;
        Watch(DangerZone.Warn(body, spot, Radius, Delay, body.damage * 2 / 3, Tint));
        Play("Incantation", "Attack_2");
        drop = new GameObject("Paquet d'eau");
        drop.transform.position = from;
        Effects.Orb(drop.transform, Tint);
        for (float t = 0f; t < Delay; t += Time.deltaTime)
        {
            float fly = t / Delay;
            drop.transform.position = Vector3.Lerp(from, spot, fly) + Vector3.up * (4f * Height * fly * (1f - fly));
            yield return null;
        }
        Clean();
        Puddle.Spill(spot, Radius, PuddleLife, Tint);
        yield return Hold(0.2f);
    }

    protected override void Clean()
    {
        if (drop != null)
            Destroy(drop);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Clean();
    }
}
