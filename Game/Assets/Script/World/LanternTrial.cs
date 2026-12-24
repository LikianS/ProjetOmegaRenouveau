using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>Tristesse : cinq lanternes qui s'éteignent si on les oublie. Il faut passer de l'une à l'autre jusqu'à toutes les voir briller.</summary>
public class LanternTrial : Trial
{
    private const int Count = 5;
    private const float BurnTime = 11f, Reach = 1.6f, Ring = 5.6f;

    private readonly float[] burning = new float[Count];
    private readonly ParticleSystem[] flames = new ParticleSystem[Count];
    private readonly MeshRenderer[] halos = new MeshRenderer[Count];

    public override string Objective => $"Rallume les lanternes avant qu'elles s'éteignent : {burning.Count(b => b > 0f)} sur {Count}";
    protected override string Thought => "Une lumière après l'autre. Personne ne m'a demandé d'aller vite.";

    /// <summary>Place d'une lanterne.</summary>
    public Vector3 Lantern(int index) => On(index * 360f / Count, Ring);

    protected override IEnumerator Play()
    {
        for (int i = 0; i < Count; i++)
        {
            var lamp = new GameObject("Lanterne");
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = Lantern(i) + Vector3.up * 1.1f;
            flames[i] = Effects.Orb(lamp.transform, Tint);
            halos[i] = DangerZone.Disc(transform, 1f, Tint, 0.5f);
            halos[i].transform.position = Lantern(i) + Vector3.up * 0.15f;
            Show(i);
        }
        while (burning.Any(b => b <= 0f))
        {
            for (int i = 0; i < Count; i++)
            {
                if (HeroDistance(Lantern(i)) < Reach)
                {
                    if (burning[i] <= 0f)
                    {
                        Chime(true);
                        Effects.Burst(Lantern(i) + Vector3.up, Tint, 1f, 20);
                    }
                    burning[i] = BurnTime;
                }
                else
                {
                    burning[i] = Mathf.Max(0f, burning[i] - Time.deltaTime);
                }
                Show(i);
            }
            yield return null;
        }
        Win();
    }

    private void Show(int index)
    {
        float life = burning[index] / BurnTime;
        ParticleSystem.MainModule main = flames[index].main;
        main.startSize = Mathf.Lerp(0.12f, 0.95f, life);
        halos[index].transform.localScale = new Vector3(0.3f + life * 1.2f, 1f, 0.3f + life * 1.2f);
    }
}
