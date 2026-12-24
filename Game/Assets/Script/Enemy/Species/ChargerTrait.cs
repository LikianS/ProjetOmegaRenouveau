using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Le Fonceur trace son couloir, s'y jette, puis reste sonné : c'est le moment de frapper.</summary>
public class ChargerTrait : MonsterTrait
{
    private const float Length = 9f, Shortest = 3f, Width = 2.2f, Delay = 1f, RushTime = 0.32f, Dazed = 1.5f;

    protected override float Pause => 6f;
    protected override float Far => 11f;

    protected override IEnumerator Act()
    {
        yield return Face(0.35f);
        Vector3 from = transform.position, way = hero.transform.position - from;
        way.y = 0f;
        way = way.sqrMagnitude > 0.01f ? way.normalized : transform.forward;
        // Son élan s'arrête au premier mur ou au bord du sol.
        float length = NavMesh.Raycast(from, from + way * Length, out NavMeshHit edge, NavMesh.AllAreas) ? edge.distance : Length;
        if (length < Shortest)
            yield break;

        transform.rotation = Quaternion.LookRotation(way);
        Watch(DangerZone.WarnLane(body, from, length, Width, Delay, body.damage * 3 / 2, Tint, Quaternion.LookRotation(way).eulerAngles.y));
        Play("Cri", "Attack_2");
        yield return Hold(Delay);

        Thud();
        Play("Marche", "Walk", 2.5f);
        for (float done = 0f; done < 1f;)
        {
            float step = Mathf.Min(Time.deltaTime / RushTime, 1f - done);
            done += step;
            if (body.agent.isOnNavMesh)
                body.agent.Move(way * (length * step));
            yield return null;
        }
        body.Steady = false;
        Play("Sonné", "Idle");
        yield return Hold(Dazed);
    }
}
