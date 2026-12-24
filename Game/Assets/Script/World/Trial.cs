using System.Collections;
using UnityEngine;

/// <summary>Une épreuve en cours dans un cercle de pierres. S'éloigner l'abandonne, sans autre peine.</summary>
public abstract class Trial : RoomGoal
{
    public const int EmotionGold = 80, NightmareGold = 120;
    private const float GiveUpTime = 3f;

    protected TrialSite site;
    protected PlayerController hero;
    private float away;
    private bool over;

    protected Vector3 Center => site.transform.position;
    protected Color Tint => site.Land.color;

    /// <summary>Distance au centre au-delà de laquelle il renonce.</summary>
    protected virtual float Leash => TrialSite.Radius + 5f;

    /// <summary>Ce qu'il en retient.</summary>
    protected abstract string Thought { get; }
    protected abstract IEnumerator Play();

    internal void Open(TrialSite owner, PlayerController player)
    {
        site = owner;
        hero = player;
    }

    private void Start() => StartCoroutine(Play());

    protected virtual void Update()
    {
        if (over)
            return;
        if (hero == null || !hero.enabled)
        {
            Lose("Pas aujourd'hui.");
            return;
        }
        away = HeroDistance(Center) > Leash ? away + Time.deltaTime : 0f;
        if (away > GiveUpTime)
            Lose("Tu t'éloignes. L'épreuve t'attendra.");
    }

    protected float HeroDistance(Vector3 place)
    {
        Vector3 way = hero.transform.position - place;
        return new Vector2(way.x, way.z).magnitude;
    }

    protected void Win() => Finish(true, Thought);

    protected void Lose(string why) => Finish(false, why);

    private void Finish(bool won, string words)
    {
        if (over)
            return;
        over = true;
        StopAllCoroutines();
        Clear();
        Complete();
        site.End(won, words);
        Destroy(gameObject);
    }

    /// <summary>Retire ce que l'épreuve a posé hors de son cercle.</summary>
    protected virtual void Clear() { }

    protected Vector3 On(float angle, float distance) => Center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;

    protected static void Chime(bool good)
    {
        if (SoundManager.Instance == null)
            return;
        if (good)
            SoundManager.Instance?.PlayUIClick();
        else
            SoundManager.Instance?.PlayShopRefuse();
    }
}
