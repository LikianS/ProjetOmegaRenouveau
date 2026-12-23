using System.Collections;
using UnityEngine;

/// <summary>
/// Le Stress : un cadran où toutes les heures sonnent l'une après l'autre, sauf une plage libre,
/// et des échéances de plus en plus courtes. Seconde phase : les échéances tombent aussi pendant le cadran.
/// </summary>
public class StressGuardian : GuardianBoss
{
    private const int Hours = 12;

    [Header("Cadran")]
    public int freeHours = 2;
    public float dialReach = 11f;
    [Tooltip("Délai avant que sonne la première heure.")]
    public float dialDelay = 1.6f;
    public float hourInterval = 0.12f;

    [Header("Échéances")]
    public int deadlines = 5;
    public float deadlineRadius = 2f;
    public float firstDeadline = 1.3f;
    public float lastDeadline = 0.8f;
    public float deadlineInterval = 0.6f;

    private bool deadlinesNext;

    public override string Objective => Enraged ? "Tout sonne à la fois : une chose après l'autre" : "Vaincs le gardien du Stress : trouve l'heure creuse";
    protected override Color Tint => new Color(0.75f, 0.35f, 1f);

    protected override IEnumerator Attack()
    {
        yield return deadlinesNext ? Deadlines() : Dial();
        deadlinesNext = !deadlinesNext;
        yield return Hold(0.35f);
    }

    private IEnumerator Dial()
    {
        const float width = 360f / Hours;
        // La plage libre s'ouvre à côté du héros, d'un côté ou de l'autre, jamais sous ses pieds.
        int side = Random.value < 0.5f ? -1 : 1;
        float first = Heading() + side * width * 2f;
        int ringing = Hours - freeHours;
        for (int i = 0; i < ringing; i++)
            DangerZone.Warn(body, transform.position, dialReach, dialDelay + i * hourInterval, body.damage * 5 / 4, Tint,
                0f, width, first + side * (freeHours + i) * width);

        Play("Incantation", 1f);
        float length = dialDelay + (ringing - 1) * hourInterval;
        if (Enraged)
        {
            yield return Hold(length * 0.5f);
            if (!body.IsDead)
                Drop(HeroGround(firstDeadline), deadlineRadius * 0.7f, firstDeadline, body.damage * 3 / 5);
            yield return Hold(length * 0.5f);
        }
        else
        {
            yield return Hold(length);
        }
        Impact();
    }

    private IEnumerator Deadlines()
    {
        Play("Marée", 1f);
        for (int i = 0; i < deadlines && !body.IsDead; i++)
        {
            float delay = Mathf.Lerp(firstDeadline, lastDeadline, i / (deadlines - 1f));
            Drop(HeroGround(delay), deadlineRadius, delay, body.damage * 3 / 5);
            yield return Hold(deadlineInterval);
        }
        yield return Hold(Mathf.Max(0f, lastDeadline - deadlineInterval));
    }
}
