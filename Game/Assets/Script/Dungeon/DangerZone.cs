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
    private float inner, radius, arc, width, heading, delay, age;
    private int damage;
    private EnemyBody owner;
    private bool owned;

    public float Radius => radius;

    /// <summary>Annonce une frappe. Elle s'éteint sans blesser si son auteur meurt avant.</summary>
    /// <param name="inner">Rayon épargné au centre, pour un anneau.</param>
    /// <param name="arc">Ouverture en degrés, pour une part de disque.</param>
    /// <param name="heading">Direction du milieu de cette part, en degrés.</param>
    public static DangerZone Warn(EnemyBody owner, Vector3 ground, float radius, float delay, int damage, Color color,
        float inner = 0f, float arc = 360f, float heading = 0f) => Create(owner, ground, radius, delay, damage, color, inner, arc, heading, 0f);

    /// <summary>Annonce un couloir : il part de ce point et suit cette direction.</summary>
    public static DangerZone WarnLane(EnemyBody owner, Vector3 ground, float length, float width, float delay, int damage, Color color, float heading) =>
        Create(owner, ground, length, delay, damage, color, 0f, 0f, heading, width);

    /// <param name="owner">Auteur de la frappe, ou null si elle vient du lieu lui-même.</param>
    private static DangerZone Create(EnemyBody owner, Vector3 ground, float radius, float delay, int damage, Color color,
        float inner, float arc, float heading, float width)
    {
        var zone = new GameObject("Zone de danger").AddComponent<DangerZone>();
        Lay(zone.transform, ground, radius, heading);
        zone.owner = owner;
        zone.owned = owner != null;
        zone.width = width;
        zone.heading = heading;
        zone.inner = inner;
        zone.radius = radius;
        zone.arc = arc;
        zone.delay = delay;
        zone.damage = damage;
        zone.color = color;
        zone.Draw();
        return zone;
    }

    /// <summary>Pose un dessin sur le sol, incliné comme lui : dans le monde ouvert, une pente le cacherait à moitié.</summary>
    internal static void Lay(Transform zone, Vector3 ground, float radius, float heading = 0f)
    {
        Quaternion turn = Quaternion.Euler(0f, heading, 0f);
        float lift = Lift;
        WorldMap map = ChunkManager.CurrentMap;
        if (map != null && new Vector2(ground.x, ground.z).magnitude > map.villageRadius)
        {
            float Height(Vector3 way) => map.At(ground.x + way.x * radius, ground.z + way.z * radius).height;
            const float part = 0.7f;
            float right = Height(Vector3.right * part), left = Height(Vector3.left * part), front = Height(Vector3.forward * part), back = Height(Vector3.back * part);
            var normal = new Vector3(left - right, 2f * part * radius, back - front);
            if (normal.y > 0f && Vector3.Angle(normal, Vector3.up) < 35f)
            {
                turn = Quaternion.FromToRotation(Vector3.up, normal) * turn;
                float middle = map.At(ground.x, ground.z).height;
                lift += Mathf.Clamp((right + left + front + back) * 0.25f - middle, 0f, 0.5f);
            }
        }
        zone.SetPositionAndRotation(ground + Vector3.up * lift, turn);
    }

    private void Draw()
    {
        Layer("Fond", Band(inner, radius), 0.28f);
        Layer("Bord", Band(radius - Border, radius), 1f);
        if (inner > 0f)
            Layer("Bord", Band(inner, inner + Border), 1f);
        if (width > 0f)
        {
            float edge = width * 0.5f - Border;
            Layer("Bord", Strip(new[] { new Vector3(-edge - Border, 0f, 0f), new Vector3(-edge - Border, 0f, radius), new Vector3(-edge, 0f, 0f), new Vector3(-edge, 0f, radius) }), 1f);
            Layer("Bord", Strip(new[] { new Vector3(edge, 0f, 0f), new Vector3(edge, 0f, radius), new Vector3(edge + Border, 0f, 0f), new Vector3(edge + Border, 0f, radius) }), 1f);
        }
        else if (arc < 360f)
        {
            Layer("Bord", Side(-0.5f), 1f);
            Layer("Bord", Side(0.5f), 1f);
        }
        fill = Band(inner, inner);
        Layer("Remplissage", fill, 0.4f);
    }

    private void Update()
    {
        if (owned && (owner == null || owner.IsDead))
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
        if (inner == 0f && arc >= 360f && width == 0f)
        {
            Effects.Ring(transform.position, color, radius);
            Effects.Burst(transform.position + Vector3.up * 0.3f, color, Mathf.Min(radius, 3f));
        }
        else
        {
            Effects.Spray(Scatter(width > 0f ? Mathf.CeilToInt(radius * 8f) : Mathf.CeilToInt(arc * 0.5f)), color);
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
        if (width > 0f)
        {
            Vector3 along = Quaternion.Euler(0f, -heading, 0f) * new Vector3(offset.x, 0f, offset.z);
            return Mathf.Abs(offset.y) < Height && along.z >= -0.5f && along.z <= radius && Mathf.Abs(along.x) <= width * 0.5f;
        }
        if (Mathf.Abs(offset.y) >= Height || distance > radius || distance < inner)
            return false;
        offset.y = 0f;
        return arc >= 360f || Vector3.Angle(Quaternion.Euler(0f, heading, 0f) * Vector3.forward, offset) <= arc * 0.5f;
    }

    /// <summary>Points au hasard, répartis également sur la zone.</summary>
    private IEnumerable<Vector3> Scatter(int count)
    {
        for (int i = 0; i < count; i++)
        {
            if (width > 0f)
            {
                yield return transform.TransformPoint(new Vector3(Random.Range(-0.5f, 0.5f) * width, 0f, Random.Range(0f, radius)));
                continue;
            }
            float distance = Mathf.Sqrt(Random.Range(inner * inner, radius * radius));
            yield return transform.TransformPoint(Way(Random.Range(-0.5f, 0.5f)) * distance);
        }
    }

    /// <summary>Direction dans la zone, de -0,5 (un côté) à 0,5 (l'autre).</summary>
    private Vector3 Way(float part) => Quaternion.Euler(0f, part * arc, 0f) * Vector3.forward;

    private void Layer(string name, Mesh mesh, float alpha)
    {
        meshes.Add(mesh);
        Paint(transform, name, mesh, color, alpha);
    }

    /// <summary>Disque de lumière à plat, qui dure autant que son parent.</summary>
    internal static MeshRenderer Disc(Transform parent, float radius, Color color, float alpha)
    {
        if (disc == null)
        {
            const int segments = 48;
            var points = new Vector3[(segments + 1) * 2];
            for (int i = 0; i <= segments; i++)
                points[i * 2 + 1] = Quaternion.Euler(0f, i * 360f / segments, 0f) * Vector3.forward;
            disc = Strip(points);
        }
        MeshRenderer view = Paint(parent, "Disque", disc, color, alpha);
        view.transform.localScale = new Vector3(radius, 1f, radius);
        return view;
    }

    private static Mesh disc;

    private static MeshRenderer Paint(Transform parent, string name, Mesh mesh, Color color, float alpha)
    {
        var layer = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        layer.transform.SetParent(parent, false);
        layer.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = layer.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = Effects.Glow;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var tint = new MaterialPropertyBlock();
        tint.SetColor("_BaseColor", new Color(color.r, color.g, color.b, alpha));
        renderer.SetPropertyBlock(tint);
        return renderer;
    }

    private Mesh Band(float from, float to) => Strip(Points(from, to));

    /// <summary>Paires de points, du bord intérieur au bord extérieur, le long de l'arc.</summary>
    private Vector3[] Points(float from, float to)
    {
        if (width > 0f)
        {
            Vector3 side = Vector3.right * (width * 0.5f);
            return new[] { Vector3.forward * from - side, Vector3.forward * to - side, Vector3.forward * from + side, Vector3.forward * to + side };
        }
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
