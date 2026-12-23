using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Zone annoncée au sol : disque, anneau ou part de disque, elle se remplit puis frappe le héros s'il s'y trouve encore.
/// On y échappe en en sortant ou en esquivant ; la garde n'arrête que la moitié du coup.
/// </summary>
public class DangerZone : MonoBehaviour
{
    private const float Lift = 0.08f, Height = 2.5f, Border = 0.14f;

    private readonly List<Mesh> meshes = new List<Mesh>();
    private Mesh fill;
    private Color color;
    private float inner, radius, arc, delay, age;
    private int damage;
    private MeleeEnemyController owner;

    public float Radius => radius;

    /// <summary>Annonce une frappe. Elle s'éteint sans blesser si son auteur meurt avant.</summary>
    /// <param name="inner">Rayon épargné au centre, pour un anneau.</param>
    /// <param name="arc">Ouverture en degrés, pour une part de disque.</param>
    /// <param name="heading">Direction du milieu de cette part, en degrés.</param>
    public static DangerZone Warn(MeleeEnemyController owner, Vector3 ground, float radius, float delay, int damage, Color color,
        float inner = 0f, float arc = 360f, float heading = 0f)
    {
        var zone = new GameObject("Zone de danger").AddComponent<DangerZone>();
        zone.transform.SetPositionAndRotation(ground + Vector3.up * Lift, Quaternion.Euler(0f, heading, 0f));
        zone.owner = owner;
        zone.inner = inner;
        zone.radius = radius;
        zone.arc = arc;
        zone.delay = delay;
        zone.damage = damage;
        zone.color = color;
        zone.Draw();
        return zone;
    }

    private void Draw()
    {
        Layer("Fond", Band(inner, radius), 0.28f);
        Layer("Bord", Band(radius - Border, radius), 1f);
        if (inner > 0f)
            Layer("Bord", Band(inner, inner + Border), 1f);
        if (arc < 360f)
        {
            Layer("Bord", Side(-0.5f), 1f);
            Layer("Bord", Side(0.5f), 1f);
        }
        fill = Band(inner, inner);
        Layer("Remplissage", fill, 0.4f);
    }

    private void Update()
    {
        if (owner == null || owner.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        age += Time.deltaTime;
        fill.vertices = Points(inner, Mathf.Lerp(inner, radius, age / delay));
        if (age >= delay)
            Strike();
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in meshes)
            Destroy(mesh);
    }

    private void Strike()
    {
        if (inner == 0f && arc >= 360f)
        {
            Effects.Ring(transform.position, color, radius);
            Effects.Burst(transform.position + Vector3.up * 0.3f, color, Mathf.Min(radius, 3f));
        }
        else
        {
            Effects.Spray(Scatter(Mathf.CeilToInt(arc * 0.5f)), color);
        }
        Destroy(gameObject);

        var player = FindAnyObjectByType<PlayerController>();
        if (player != null && !player.IsDashing && Contains(player.transform.position))
            player.TakeDamage(damage, true);
    }

    public bool Contains(Vector3 position)
    {
        Vector3 offset = position - transform.position;
        float distance = new Vector2(offset.x, offset.z).magnitude;
        if (Mathf.Abs(offset.y) >= Height || distance > radius || distance < inner)
            return false;
        offset.y = 0f;
        return arc >= 360f || Vector3.Angle(transform.forward, offset) <= arc * 0.5f;
    }

    /// <summary>Points au hasard, répartis également sur la zone.</summary>
    private IEnumerable<Vector3> Scatter(int count)
    {
        for (int i = 0; i < count; i++)
        {
            float distance = Mathf.Sqrt(Random.Range(inner * inner, radius * radius));
            yield return transform.TransformPoint(Way(Random.Range(-0.5f, 0.5f)) * distance);
        }
    }

    /// <summary>Direction dans la zone, de -0,5 (un côté) à 0,5 (l'autre).</summary>
    private Vector3 Way(float part) => Quaternion.Euler(0f, part * arc, 0f) * Vector3.forward;

    private void Layer(string name, Mesh mesh, float alpha)
    {
        meshes.Add(mesh);
        var layer = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        layer.transform.SetParent(transform, false);
        layer.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = layer.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Effects.Glow;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
        renderer.SetPropertyBlock(tint);
    }

    private Mesh Band(float from, float to) => Strip(Points(from, to));

    /// <summary>Paires de points, du bord intérieur au bord extérieur, le long de l'arc.</summary>
    private Vector3[] Points(float from, float to)
    {
        int segments = Mathf.CeilToInt(arc / 7.5f);
        var points = new Vector3[(segments + 1) * 2];
        for (int i = 0; i <= segments; i++)
        {
            Vector3 way = Way((float)i / segments - 0.5f);
            points[i * 2] = way * from;
            points[i * 2 + 1] = way * to;
        }
        return points;
    }

    /// <summary>Trait le long d'un côté de la part, tracé vers l'intérieur.</summary>
    private Mesh Side(float part)
    {
        Vector3 way = Way(part), across = Quaternion.Euler(0f, part < 0f ? 90f : -90f, 0f) * way * Border;
        var points = part < 0f
            ? new[] { way * inner, way * radius, way * inner + across, way * radius + across }
            : new[] { way * inner + across, way * radius + across, way * inner, way * radius };
        return Strip(points);
    }

    /// <summary>Ruban à plat, tourné vers le ciel.</summary>
    private static Mesh Strip(Vector3[] points)
    {
        var uv = new Vector2[points.Length];
        var colors = new Color[points.Length];
        // Le matériau est un halo : son milieu donne une teinte unie.
        System.Array.Fill(uv, Vector2.one * 0.5f);
        System.Array.Fill(colors, Color.white);
        var triangles = new int[(points.Length / 2 - 1) * 6];
        for (int i = 0, a = 0; i < triangles.Length; i += 6, a += 2)
            new[] { a, a + 1, a + 3, a, a + 3, a + 2 }.CopyTo(triangles, i);
        var mesh = new Mesh { name = "Zone", vertices = points, uv = uv, colors = colors, triangles = triangles, hideFlags = HideFlags.DontSave };
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 40f); // le remplissage grandit sans les recalculer
        return mesh;
    }
}
