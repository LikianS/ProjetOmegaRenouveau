using System;
using UnityEngine;

/// <summary>Un petit groupe d'oiseaux qui picorent, ou de papillons. Les oiseaux s'envolent quand le héros approche.</summary>
public class Critters : MonoBehaviour
{
    private const float FleeDistance = 6f, FlightTime = 7f;

    // Corps puis ailes, dans l'ordre Eau, Feu, Forêts, Air.
    private static readonly Color[] Bodies =
    {
        new Color(0.95f, 0.96f, 1f), new Color(0.09f, 0.08f, 0.1f), new Color(0.75f, 0.3f, 0.12f), new Color(0.7f, 0.68f, 0.9f)
    };
    private static readonly Color[] Wings =
    {
        new Color(0.6f, 0.68f, 0.8f), new Color(0.16f, 0.12f, 0.14f), new Color(0.35f, 0.24f, 0.16f), new Color(0.95f, 0.93f, 1f)
    };
    private static readonly Color[] Butterflies =
    {
        new Color(0.35f, 0.6f, 1f), new Color(1f, 0.4f, 0.1f), new Color(1f, 0.8f, 0.2f), new Color(0.8f, 0.65f, 1f)
    };

    private static readonly Mesh[] birdBody = new Mesh[4], birdWing = new Mesh[4], butterflyWing = new Mesh[4];

    private class Animal
    {
        public Transform body, left, right;
        public Vector3 home, velocity;
        public float phase, nextHop, flight = -1f;
    }

    private Animal[] animals;
    private bool birds;
    private Func<Vector3, float> ground;
    private Transform player;

    /// <summary>Au moins un oiseau du groupe s'est envolé.</summary>
    public bool Startled { get; private set; }

    /// <param name="ground">Altitude du sol à cette position.</param>
    public void Release(int land, bool birds, System.Random random, Func<Vector3, float> ground)
    {
        this.birds = birds;
        this.ground = ground;
        animals = new Animal[birds ? 3 + random.Next(4) : 2 + random.Next(3)];
        for (int i = 0; i < animals.Length; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f, distance = 0.5f + (float)random.NextDouble() * 2.2f;
            Vector3 home = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
            home.y = ground(home);
            var animal = new Animal { home = home, phase = (float)random.NextDouble() * 10f };
            animal.body = Part(transform, birds ? BodyMesh(land) : null);
            animal.left = Part(animal.body, birds ? WingMesh(land) : ButterflyMesh(land));
            animal.right = Part(animal.body, animal.left.GetComponent<MeshFilter>().sharedMesh);
            animal.right.localScale = new Vector3(-1f, 1f, 1f);
            animal.body.position = home;
            animal.body.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg * 3f, 0f);
            animal.body.localScale = Vector3.one * (0.85f + (float)random.NextDouble() * 0.4f);
            if (birds)
                animal.left.localPosition = animal.right.localPosition = new Vector3(0f, 0.16f, 0f);
            animals[i] = animal;
        }
    }

    private void Update()
    {
        if (player == null)
        {
            var hero = FindAnyObjectByType<PlayerController>();
            if (hero == null)
                return;
            player = hero.transform;
        }
        foreach (Animal animal in animals)
        {
            if (!birds)
                Flutter(animal);
            else if (animal.flight >= 0f)
                Fly(animal);
            else
                Peck(animal);
        }
    }

    private void Peck(Animal bird)
    {
        Vector3 away = bird.body.position - player.position;
        // Chacun réagit à sa distance : l'envol se propage dans le groupe au lieu d'être simultané.
        if (away.sqrMagnitude < Mathf.Pow(FleeDistance - bird.phase * 0.15f, 2f))
        {
            away.y = 0f;
            bird.velocity = Quaternion.Euler(0f, Mathf.Sin(bird.phase * 7f) * 35f, 0f) * away.normalized * (4f + bird.phase * 0.2f);
            bird.flight = 0f;
            Startled = true;
            return;
        }

        float t = Time.time + bird.phase;
        float dip = Mathf.Max(0f, Mathf.Sin(t * 2.3f)) * Mathf.Max(0f, Mathf.Sin(t * 0.7f)) * 45f;
        if (Time.time > bird.nextHop)
        {
            bird.nextHop = Time.time + 1.5f + Mathf.Repeat(bird.phase * 13f + Time.time, 3f);
            Vector3 to = bird.home + Quaternion.Euler(0f, t * 97f, 0f) * Vector3.forward * 0.8f;
            Vector3 way = to - bird.body.position;
            bird.velocity = new Vector3(way.x, 0f, way.z);
        }
        // Un saut : l'essentiel du trajet dans la première demi-seconde.
        Vector3 p = bird.body.position + bird.velocity * (Time.deltaTime * 2f);
        float hop = Mathf.Clamp01(bird.velocity.magnitude) * 0.12f;
        bird.velocity = Vector3.MoveTowards(bird.velocity, Vector3.zero, Time.deltaTime * 2.5f);
        p.y = ground(p) + hop;
        bird.body.position = p;
        float yaw = bird.velocity.sqrMagnitude > 0.05f ? Mathf.Atan2(bird.velocity.x, bird.velocity.z) * Mathf.Rad2Deg : bird.body.eulerAngles.y;
        bird.body.rotation = Quaternion.Euler(dip, yaw, 0f);
        Fold(bird);
    }

    private static void Fly(Animal bird)
    {
        bird.flight += Time.deltaTime;
        if (bird.flight > FlightTime)
        {
            bird.body.gameObject.SetActive(false);
            return;
        }
        if (!bird.body.gameObject.activeSelf)
            return;
        Vector3 velocity = Quaternion.Euler(0f, bird.flight * 12f, 0f) * bird.velocity * Mathf.Min(1f + bird.flight, 2.2f);
        velocity.y = Mathf.Lerp(4.5f, 2.5f, bird.flight / 3f);
        bird.body.position += velocity * Time.deltaTime;
        bird.body.rotation = Quaternion.Slerp(bird.body.rotation, Quaternion.LookRotation(velocity), Time.deltaTime * 8f);
        // Ils rapetissent au loin, plutôt que de disparaître d'un coup.
        bird.body.localScale = Vector3.one * Mathf.Clamp01((FlightTime - bird.flight) / 1.5f);
        Spread(bird, Mathf.Sin((bird.flight + bird.phase) * 26f) * 50f);
    }

    private void Flutter(Animal butterfly)
    {
        float t = Time.time * 0.7f + butterfly.phase * 5f;
        Vector3 to = butterfly.home + new Vector3(Mathf.Sin(t) + Mathf.Sin(t * 2.3f) * 0.6f, 0f, Mathf.Cos(t * 1.2f) + Mathf.Sin(t * 1.7f) * 0.6f) * 1.6f;
        Vector3 away = to - player.position;
        away.y = 0f;
        if (away.magnitude < 2f)
            to += away.normalized * (2f - away.magnitude);
        to.y = ground(to) + 0.9f + Mathf.Sin(t * 3.1f) * 0.3f;
        Vector3 way = to - butterfly.body.position;
        butterfly.body.position += Vector3.ClampMagnitude(way, Time.deltaTime * 3f);
        way.y = 0f;
        if (way.sqrMagnitude > 0.0001f)
            butterfly.body.rotation = Quaternion.Slerp(butterfly.body.rotation, Quaternion.LookRotation(way), Time.deltaTime * 6f);
        Spread(butterfly, 25f + Mathf.Sin(Time.time * 19f + butterfly.phase) * 50f);
    }

    /// <summary>Ailes ramenées vers la queue, le long du corps.</summary>
    private static void Fold(Animal bird)
    {
        bird.left.localRotation = Quaternion.Euler(0f, -78f, 0f) * Quaternion.Euler(0f, 0f, 12f);
        bird.right.localRotation = Quaternion.Euler(0f, 78f, 0f) * Quaternion.Euler(0f, 0f, -12f);
    }

    private static void Spread(Animal animal, float angle)
    {
        animal.left.localRotation = Quaternion.Euler(0f, 0f, angle);
        animal.right.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    // ---------------------------------------------------------------- Modèles

    private static Transform Part(Transform parent, Mesh mesh)
    {
        var part = new GameObject("Animal").transform;
        part.SetParent(parent, false);
        if (mesh == null)
            return part;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var view = part.gameObject.AddComponent<MeshRenderer>();
        view.sharedMaterial = WorldFlora.Material;
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return part;
    }

    private static Mesh BodyMesh(int land)
    {
        if (birdBody[land] != null)
            return birdBody[land];
        var shape = new WorldFlora.Shape(1);
        Color color = Bodies[land], beak = new Color(0.95f, 0.6f, 0.1f);
        Vector3 head = new Vector3(0f, 0.24f, 0.15f), tail = new Vector3(0f, 0.17f, -0.24f), belly = new Vector3(0f, 0.05f, 0f), back = new Vector3(0f, 0.2f, -0.03f);
        Vector3 l = new Vector3(-0.075f, 0.13f, 0.02f), r = new Vector3(0.075f, 0.13f, 0.02f);
        foreach (Vector3 side in new[] { l, r })
        {
            shape.Face(head, side, back, color, 0f);
            shape.Face(head, belly, side, color * 1.1f, 0f);
            shape.Face(tail, back, side, color * 0.8f, 0f);
            shape.Face(tail, side, belly, color * 0.85f, 0f);
        }
        shape.Cone(new Vector3(0f, 0.2f, 0.14f), 0.055f, 0.11f, 6, color, 0f, 0f);
        shape.Face(new Vector3(-0.02f, 0.235f, 0.17f), new Vector3(0.02f, 0.235f, 0.17f), new Vector3(0f, 0.22f, 0.26f), beak, 0f);
        shape.Face(tail, new Vector3(-0.05f, 0.18f, -0.34f), new Vector3(0.05f, 0.18f, -0.34f), Wings[land], 0f);
        return birdBody[land] = shape.ToMesh();
    }

    private static Mesh WingMesh(int land)
    {
        if (birdWing[land] != null)
            return birdWing[land];
        var shape = new WorldFlora.Shape(1);
        shape.Face(new Vector3(0f, 0f, 0.07f), new Vector3(-0.17f, 0f, 0.05f), new Vector3(0f, 0f, -0.09f), Wings[land], 0f);
        shape.Face(new Vector3(-0.17f, 0f, 0.05f), new Vector3(-0.33f, 0f, -0.08f), new Vector3(0f, 0f, -0.09f), Wings[land] * 0.8f, 0f);
        return birdWing[land] = shape.ToMesh();
    }

    private static Mesh ButterflyMesh(int land)
    {
        if (butterflyWing[land] != null)
            return butterflyWing[land];
        var shape = new WorldFlora.Shape(1);
        float glow = land == 1 || land == 3 ? 1f : 0.2f;
        shape.Face(Vector3.zero, new Vector3(-0.12f, 0f, 0.11f), new Vector3(-0.13f, 0f, -0.01f), Butterflies[land], 0f, glow);
        shape.Face(Vector3.zero, new Vector3(-0.1f, 0f, -0.02f), new Vector3(-0.06f, 0f, -0.11f), Butterflies[land] * 0.75f, 0f, glow);
        return butterflyWing[land] = shape.ToMesh();
    }
}
