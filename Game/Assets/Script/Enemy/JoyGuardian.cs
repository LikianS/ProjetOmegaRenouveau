using System.Collections;
using UnityEngine;

/// <summary>
/// La Joie forcée : elle tournoie en fleur, dont seuls les creux sont sûrs, et rebondit sans fin sur le héros.
/// Seconde phase : une autre fleur s'ouvre dans les creux de la première, et ses bonds sèment des confettis.
/// </summary>
public class JoyGuardian : GuardianBoss
{
    [Header("Fleur")]
    public int petals = 5;
    public float petalWidth = 38f;
    public float petalLength = 10f;
    public float bloomDelay = 1.4f;
    public float secondBloomDelay = 1.2f;

    [Header("Ronde de bonds")]
    public int hops = 3;
    public float hopRadius = 2.5f;
    public float hopDelay = 1.15f;

    [Header("Confettis")]
    public int confetti = 3;
    public float confettiRadius = 1.4f;
    public float confettiDelay = 1.2f;

    private bool hopNext;

    public override string Objective => Enraged ? "La fête s'emballe : change de creux entre les pétales" : "Vaincs le gardien de la Joie : glisse-toi entre les pétales";
    protected override Color Tint => new Color(1f, 0.35f, 0.65f);

    protected override IEnumerator Attack()
    {
        yield return hopNext ? Hops() : Flower();
        hopNext = !hopNext;
        yield return Hold(0.35f);
    }

    private IEnumerator Flower()
    {
        // Un pétale vise le héros : rester sur place ne suffit jamais.
        float heading = Heading();
        yield return Bloom(heading, bloomDelay);
        if (Enraged && !body.IsDead)
            yield return Bloom(heading + 180f / petals, secondBloomDelay);
    }

    private IEnumerator Bloom(float heading, float delay)
    {
        for (int i = 0; i < petals; i++)
            DangerZone.Warn(body, transform.position, petalLength, delay, body.damage * 5 / 4, Tint, 0f, petalWidth, heading + i * 360f / petals);
        Play("Toupie", 1f);
        yield return Hold(delay);
        Impact();
    }

    private IEnumerator Hops()
    {
        for (int i = 0; i < hops && !body.IsDead; i++)
        {
            yield return Leap(hopRadius, hopDelay, body.damage * 3 / 5);
            if (Enraged && !body.IsDead)
                Scatter();
            yield return Hold(0.15f);
        }
    }

    private void Scatter()
    {
        float turn = Random.value * 360f;
        for (int i = 0; i < confetti; i++)
        {
            Vector3 way = Quaternion.Euler(0f, turn + i * 360f / confetti, 0f) * Vector3.forward;
            Drop(Ground(transform.position + way * (hopRadius + confettiRadius), transform.position), confettiRadius, confettiDelay, body.damage * 3 / 5);
        }
    }
}
