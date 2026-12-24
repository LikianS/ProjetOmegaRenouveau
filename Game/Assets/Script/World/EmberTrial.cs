using System.Collections;
using UnityEngine;

/// <summary>Colère : des braises pleuvent sur le cercle. On ne les combat pas, on les laisse passer.</summary>
public class EmberTrial : Trial
{
    private const float Length = 22f, SlowPace = 1.1f, FastPace = 0.55f, Delay = 1.15f, Size = 1.9f;
    private const int Damage = 9;

    private float left = Length;

    public override string Objective => $"Laisse passer la colère, sans quitter le cercle : {Mathf.CeilToInt(left)} s";
    protected override string Thought => "La colère passe. Il suffit de ne pas la suivre.";
    protected override float Leash => TrialSite.Radius + 1.5f;

    protected override void Update()
    {
        left = Mathf.Max(0f, left - Time.deltaTime);
        base.Update();
    }

    protected override IEnumerator Play()
    {
        yield return new WaitForSeconds(1f);
        for (int i = 0; left > 0f; i++)
        {
            // Une sur deux vise le héros ; les autres l'obligent à choisir où aller.
            Vector3 spot = i % 2 == 0 && HeroDistance(Center) < TrialSite.Radius ? hero.transform.position : On(Random.Range(0f, 360f), Random.Range(1f, TrialSite.Radius - 1f));
            spot.y = Center.y;
            DangerZone.Warn(null, spot, Size, Delay, Damage, Tint).transform.SetParent(transform, true);
            yield return new WaitForSeconds(Mathf.Lerp(FastPace, SlowPace, left / Length));
        }
        Win();
    }
}
