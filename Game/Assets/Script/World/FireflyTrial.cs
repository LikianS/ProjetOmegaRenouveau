using System.Collections;
using UnityEngine;

/// <summary>Joie : une luciole danse dans le cercle. On la rejoint, elle s'enfuit plus loin, et on recommence.</summary>
public class FireflyTrial : Trial
{
    private const int Goal = 9, Misses = 3;
    private const float FirstTime = 3.2f, LastTime = 2f, Reach = 1.5f;

    private int caught, missed;
    private Transform firefly;

    public override string Objective => $"Attrape la luciole : {caught} sur {Goal}" + (missed > 0 ? $"     Échappées : {missed} sur {Misses}" : "");
    protected override string Thought => "Je courais après une lumière, et je riais. Je ne sais plus quand j'avais arrêté.";

    public Vector3 Firefly => firefly != null ? firefly.position : Center;

    protected override IEnumerator Play()
    {
        firefly = new GameObject("Luciole").transform;
        firefly.SetParent(transform, false);
        firefly.position = Center + Vector3.up * 1.2f;
        Effects.Orb(firefly, Tint);
        float angle = Random.Range(0f, 360f);
        while (caught < Goal)
        {
            angle += Random.Range(80f, 280f);
            Vector3 from = firefly.position, to = On(angle, Random.Range(2.5f, TrialSite.Radius - 1f)) + Vector3.up * 1.2f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                firefly.position = Vector3.Lerp(from, to, t);
                yield return null;
            }
            bool got = false;
            for (float left = Mathf.Lerp(FirstTime, LastTime, (float)caught / Goal); left > 0f && !got; left -= Time.deltaTime)
            {
                firefly.position = to + Vector3.up * (0.25f * Mathf.Sin(Time.time * 6f));
                got = HeroDistance(to) < Reach;
                yield return null;
            }
            Chime(got);
            if (got)
            {
                caught++;
                Effects.Burst(to, Tint, 1.2f, 25);
            }
            else if (++missed >= Misses)
            {
                Lose("La luciole s'est envolée. Elle reviendra jouer.");
            }
        }
        Win();
    }
}
