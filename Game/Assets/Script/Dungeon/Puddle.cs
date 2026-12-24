using UnityEngine;

/// <summary>Flaque qui ralentit le héros tant qu'il y marche, puis sèche.</summary>
public class Puddle : MonoBehaviour
{
    private const float Slowness = 0.5f, Height = 1.8f, DryTime = 1f;

    private float radius, end;
    private PlayerController hero;
    private Vector3 size = Vector3.one;

    public static Puddle Spill(Vector3 ground, float radius, float life, Color color)
    {
        var puddle = new GameObject("Flaque").AddComponent<Puddle>();
        puddle.radius = radius;
        puddle.end = Time.time + life;
        puddle.hero = FindAnyObjectByType<PlayerController>();
        DangerZone.Lay(puddle.transform, ground, radius);
        DangerZone.Disc(puddle.transform, radius, color, 0.5f);
        DangerZone.Disc(puddle.transform, radius * 0.7f, Color.Lerp(color, Color.white, 0.4f), 0.35f);
        return puddle;
    }

    private void Update()
    {
        float left = end - Time.time;
        if (left <= 0f)
        {
            Destroy(gameObject);
            return;
        }
        transform.localScale = size * Mathf.Clamp01(left / DryTime);
        if (hero == null)
            return;
        Vector3 way = hero.transform.position - transform.position;
        if (new Vector2(way.x, way.z).magnitude < radius && Mathf.Abs(way.y) < Height)
            hero.Slow(Slowness, 0.2f);
    }
}
