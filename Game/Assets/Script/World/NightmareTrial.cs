using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Le cauchemar d'une terre : deux vagues de ses propres monstres, la seconde menée par un meneur.</summary>
public class NightmareTrial : Trial
{
    private const float Breath = 2f;

    private readonly List<EnemyBody> alive = new List<EnemyBody>();
    private int wave;

    public override string Objective
    {
        get
        {
            int left = Left.Count();
            return $"Le cauchemar {site.Land.of}, vague {Mathf.Min(wave, 1) + 1} sur 2 : " + (left == 0 ? "ils arrivent..." : left == 1 ? "1 restant" : left + " restants");
        }
    }
    protected override string Thought => "Je les ai regardés en face. De près, ils étaient moins grands.";
    protected override float Leash => 24f;

    // Les petites d'une Ribambelle comptent aussi : elles apparaissent sous le même parent.
    private IEnumerable<EnemyBody> Left => GetComponentsInChildren<EnemyBody>().Where(e => !e.IsDead);

    protected override IEnumerator Play()
    {
        Species[] kinds = Species.Of(site.Land.emotion);
        for (wave = 0; wave < 2; wave++)
        {
            yield return new WaitForSeconds(Breath);
            float turn = Random.Range(0f, 360f);
            Spawn(kinds[0], turn, wave == 1);
            Spawn(kinds[1], turn + 120f, false);
            if (wave == 1)
                Spawn(null, turn + 240f, false);
            var check = new WaitForSeconds(0.3f);
            do
                yield return check;
            while (Left.Any());
        }
        wave = 1;
        Win();
    }

    private void Spawn(Species kind, float angle, bool leads)
    {
        GameObject body = kind != null ? kind.BodyAmong(site.Biome.enemies) : site.Biome.enemies.FirstOrDefault(p => p != null && p.GetComponent<EnemyBody>() != null);
        if (body == null || !NavMesh.SamplePosition(On(angle, TrialSite.Radius - 1f), out NavMeshHit hit, 4f, NavMesh.AllAreas))
            return;
        GameObject enemy = WorldChunk.Summon(body, hit.position, Quaternion.LookRotation(Center - hit.position + Vector3.forward * 0.01f), transform, site.Biome);
        if (kind != null)
            kind.Turn(enemy);
        if (leads)
            Species.Promote(enemy, Tint);
        enemy.GetComponent<EnemyBody>().detectionRange = 30f;
        Effects.Burst(hit.position + Vector3.up, Tint, 2f);
    }
}
