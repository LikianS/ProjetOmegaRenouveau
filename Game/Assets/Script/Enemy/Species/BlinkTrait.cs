using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Le Sursaut disparaît et surgit dans le dos du héros. Se retourner et parer, ou s'écarter.</summary>
public class BlinkTrait : MonsterTrait
{
    private const float Gone = 0.4f, Behind = 2.2f, Radius = 3f, Arc = 130f, Delay = 0.8f;

    private Renderer skin;

    protected override float Pause => 6f;
    protected override float Far => 14f;

    protected override void Awake()
    {
        base.Awake();
        skin = TryGetComponent(out MonsterLook look) ? look.body : GetComponentInChildren<Renderer>();
    }

    protected override IEnumerator Act()
    {
        Effects.Burst(transform.position + Vector3.up, Tint, 1.5f, 40);
        skin.enabled = false;
        yield return Hold(Gone);

        Vector3 here = HeroGround;
        foreach (float turn in new[] { 180f, 140f, -140f, 90f, -90f })
        {
            Vector3 way = Quaternion.Euler(0f, hero.transform.eulerAngles.y + turn, 0f) * Vector3.forward;
            // Jamais derrière un mur ni au-delà d'une falaise.
            if (!Ground(here + way * Behind, out Vector3 spot, 1f) || NavMesh.Raycast(here, spot, out _, NavMesh.AllAreas))
                continue;
            body.agent.Warp(spot);
            break;
        }
        skin.enabled = true;
        Vector3 toHero = hero.transform.position - transform.position;
        toHero.y = 0f;
        if (toHero.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(toHero);
        Effects.Burst(transform.position + Vector3.up, Tint, 1.5f, 40);
        if (toHero.magnitude > Radius * 1.5f)
            yield break; // aucune place derrière lui : il est resté où il était

        Watch(DangerZone.Warn(body, transform.position, Radius, Delay, body.damage * 5 / 4, Tint, 0f, Arc, transform.eulerAngles.y));
        Play("Incantation", "Attack_2");
        yield return Hold(Delay);
        Thud();
        yield return Hold(0.5f);
    }

    protected override void Clean() => skin.enabled = true;
}
