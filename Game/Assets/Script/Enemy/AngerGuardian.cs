using System.Collections;
using UnityEngine;

/// <summary>La Colère : elle frappe le sol, bondit, et finit par faire pleuvoir des braises.</summary>
public class AngerGuardian : GuardianBoss
{
    [Header("Frappe au sol")]
    public float slamRadius = 4.5f;
    public float slamDelay = 1.35f;

    [Header("Saut écrasant")]
    public float leapRadius = 4f;
    public float leapDelay = 1.35f;
    [Tooltip("Au-delà de cette distance, il bondit au lieu de frapper le sol.")]
    public float leapDistance = 7f;

    [Header("Braises")]
    public float emberDelay = 1.4f;
    public float emberInterval = 2.6f;
    public float emberRadius = 1.8f;
    public int emberCount = 4;

    private const float SlamImpact = 0.85f; // moment de l'impact dans le geste, en secondes
    private const float ArenaReach = 8f;

    private bool leapNext;

    public override string Objective => Enraged ? "Le gardien s'embrase : fuis les cercles" : "Vaincs le gardien de la Colère";
    protected override Color Tint => new Color(1f, 0.16f, 0.05f);

    protected override IEnumerator Attack()
    {
        bool leap = leapNext || Distance() > leapDistance;
        leapNext = !leap;
        yield return leap ? Leap(leapRadius, leapDelay, body.damage * 5 / 4) : Slam();
        yield return Hold(0.35f);
    }

    private IEnumerator Slam()
    {
        DangerZone.Warn(body, transform.position, slamRadius, slamDelay, body.damage, Tint);
        Play("FrappeSol", SlamImpact / slamDelay);
        yield return Hold(slamDelay);
        Impact();
    }

    protected override void OnEnraged() => StartCoroutine(Embers());

    /// <summary>Des braises tombent autour du héros, l'une d'elles là où il se tient.</summary>
    private IEnumerator Embers()
    {
        while (!body.IsDead)
        {
            // Rien ne tombe quand il souffle : le héros peut enfin attaquer.
            while (Breathless)
                yield return null;
            Vector3 hero = HeroGround(emberDelay);
            for (int i = 0; i < emberCount; i++)
            {
                Vector2 gap = i == 0 ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range(emberRadius * 2f, ArenaReach);
                Drop(Ground(hero + new Vector3(gap.x, 0f, gap.y), hero), emberRadius, emberDelay, body.damage * 3 / 5);
            }
            yield return new WaitForSeconds(emberInterval);
        }
    }
}
