using UnityEngine;

/// <summary>
/// Zone annoncée au sol : un disque se remplit, puis frappe le héros s'il s'y trouve encore.
/// On y échappe en sortant du cercle ou en esquivant ; la garde n'arrête que la moitié du coup.
/// </summary>
public class DangerZone : MonoBehaviour
{
    private const int Segments = 48;
    private const float Lift = 0.08f, Height = 2.5f;

    private static Mesh disc, edge;

    private Transform fill;
    private Color color;
    private float radius, delay, age;
    private int damage;
    private MeleeEnemyController owner;

    /// <summary>Annonce une frappe. Elle s'éteint sans blesser si son auteur meurt avant.</summary>
    public static DangerZone Warn(MeleeEnemyController owner, Vector3 ground, float radius, float delay, int damage, Color color)
    {
        var zone = new GameObject("Zone de danger").AddComponent<DangerZone>();
        zone.transform.position = ground + Vector3.up * Lift;
        zone.owner = owner;
        zone.radius = radius;
        zone.delay = delay;
        zone.damage = damage;
        zone.color = color;

        if (disc == null)
        {
            disc = Band(0f, 1f);
            edge = Band(0.94f, 1f);
        }
        zone.Layer("Fond", disc, 0.28f).localScale = Vector3.one * radius;
        zone.Layer("Bord", edge, 1f).localScale = Vector3.one * radius;
        zone.fill = zone.Layer("Remplissage", disc, 0.4f);
        zone.fill.localScale = Vector3.zero;
        return zone;
    }

    private void Update()
    {
        if (owner == null || owner.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        age += Time.deltaTime;
        fill.localScale = Vector3.one * (radius * Mathf.Clamp01(age / delay));
        if (age >= delay)
            Strike();
    }

    private void Strike()
    {
        Effects.Ring(transform.position, color, radius);
        Effects.Burst(transform.position + Vector3.up * 0.3f, color, Mathf.Min(radius, 3f));
        Destroy(gameObject);

        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && !player.IsDashing && Contains(player.transform.position))
            player.TakeDamage(damage, true);
    }

    public bool Contains(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        return Mathf.Abs(offset.y) < Height && new Vector2(offset.x, offset.z).magnitude <= radius;
    }

    private Transform Layer(string name, Mesh mesh, float alpha)
    {
        var layer = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        layer.transform.SetParent(transform, false);
        layer.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = layer.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Effects.Glow;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
        renderer.SetPropertyBlock(tint);
        return layer.transform;
    }

    /// <summary>Couronne à plat, de rayon 1, tournée vers le ciel.</summary>
    private static Mesh Band(float inner, float outer)
    {
        var points = new Vector3[Segments * 2];
        var uv = new Vector2[points.Length];
        var colors = new Color[points.Length];
        var triangles = new int[Segments * 6];
        for (int i = 0; i < Segments; i++)
        {
            float angle = i * Mathf.PI * 2f / Segments;
            var way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            points[i * 2] = way * inner;
            points[i * 2 + 1] = way * outer;
            int a = i * 2, b = (i + 1) % Segments * 2;
            new[] { a, a + 1, b + 1, a, b + 1, b }.CopyTo(triangles, i * 6);
        }
        // Le matériau est un halo : son milieu donne une teinte unie.
        System.Array.Fill(uv, Vector2.one * 0.5f);
        System.Array.Fill(colors, Color.white);
        return new Mesh { name = "Zone", vertices = points, uv = uv, colors = colors, triangles = triangles, hideFlags = HideFlags.DontSave };
    }
}
