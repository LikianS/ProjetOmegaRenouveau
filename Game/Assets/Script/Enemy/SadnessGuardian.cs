using System.Collections;
using UnityEngine;

/// <summary>
/// La Tristesse : sa marée épargne qui ose rester près d'elle, et ses larmes suivent qui s'arrête.
/// Seconde phase : la marée reflue, il faut alors s'écarter.
/// </summary>
public class SadnessGuardian : GuardianBoss
{
    [Header("Marée")]
    public float tideShelter = 3.6f;
    public float tideReach = 12f;
    public float tideDelay = 1.7f;
    public float ebbDelay = 1.3f;

    [Header("Larmes")]
    public int tearCount = 4;
    public int enragedTearCount = 6;
    public float tearRadius = 2f;
    public float tearDelay = 1.1f;
    public float tearInterval = 0.55f;

    private bool tearsNext;

    public override string Objective => Enraged ? "La marée reflue : approche, puis écarte-toi" : "Vaincs le gardien de la Tristesse : contre lui, la marée t'épargne";
    protected override Color Tint => new Color(0.2f, 0.75f, 1f);

    protected override IEnumerator Attack()
    {
        yield return tearsNext ? Tears() : Tide();
        tearsNext = !tearsNext;
        yield return Hold(0.35f);
    }

    private IEnumerator Tide()
    {
        DangerZone.Warn(body, transform.position, tideReach, tideDelay, body.damage * 5 / 4, Tint, tideShelter);
        Play("Marée", 1f);
        yield return Hold(tideDelay);
        Impact();
        if (!Enraged || body.IsDead)
            yield break;

        // Le reflux noie l'abri.
        DangerZone.Warn(body, transform.position, tideShelter, ebbDelay, body.damage * 5 / 4, Tint);
        Play("Marée", 1.2f);
        yield return Hold(ebbDelay);
        Impact();
    }

    private IEnumerator Tears()
    {
        Play("Incantation", 1f);
        for (int i = Enraged ? enragedTearCount : tearCount; i > 0 && !body.IsDead; i--)
        {
            Drop(HeroGround(tearDelay), tearRadius, tearDelay, body.damage * 3 / 5);
            yield return Hold(tearInterval);
        }
        yield return Hold(tearDelay - tearInterval);
    }
}
