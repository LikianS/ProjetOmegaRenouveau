using UnityEngine;

/// <summary>Effets visuels brefs : gerbe d'étincelles et onde au sol.</summary>
public static class Effects
{
    public static readonly Color Fire = new Color(1f, 0.45f, 0.1f);
    public static readonly Color Frost = new Color(0.45f, 0.85f, 1f);
    public static readonly Color Steel = new Color(1f, 0.9f, 0.6f);
    public static readonly Color Soul = new Color(0.7f, 0.45f, 1f);
    public static readonly Color Gold = new Color(1f, 0.8f, 0.25f);

    private static Material glow;
    internal static Material Glow => glow != null ? glow : glow = Resources.Load<Material>("Glow");

    /// <summary>Gerbe de particules dans toutes les directions.</summary>
    public static void Burst(Vector3 position, Color color, float radius, int count = 30)
    {
        ParticleSystem system = Create("Burst", position, color);
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(radius, radius * 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;
        system.Emit(count);
        AddLight(system.transform, color, radius * 2f);
    }

    /// <summary>Gerbe qui jaillit du sol en chacun de ces points.</summary>
    public static void Spray(System.Collections.Generic.IEnumerable<Vector3> points, Color color)
    {
        ParticleSystem system = Create("Spray", Vector3.zero, color);
        foreach (Vector3 point in points)
        {
            system.Emit(new ParticleSystem.EmitParams
            {
                position = point,
                velocity = Vector3.up * Random.Range(2f, 6f),
                startSize = Random.Range(0.3f, 0.7f),
                startLifetime = Random.Range(0.3f, 0.6f)
            }, 1);
        }
    }

    /// <summary>Anneau qui s'élargit au sol jusqu'au rayon demandé.</summary>
    public static void Ring(Vector3 position, Color color, float radius)
    {
        ParticleSystem system = Create("Ring", position, color);
        const float life = 0.4f;
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = radius / life;
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
        main.startLifetime = life;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        system.Emit(90);
        AddLight(system.transform, color, radius * 1.5f);
    }

    /// <summary>Sphère d'énergie qui brûle sur place, avec sa lumière.</summary>
    public static ParticleSystem Orb(Transform parent, Color color)
    {
        ParticleSystem system = Create("Orb", parent.position, color, false);
        system.transform.SetParent(parent, true);
        ParticleSystem.MainModule main = system.main;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy; // taille réelle, même sous un objet agrandi
        main.startSpeed = 0.3f;
        main.startSize = 0.8f;
        main.startLifetime = 0.8f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.15f;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 40f;
        system.Play();

        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(system.transform, false);
        light.color = color;
        light.range = 8f;
        light.intensity = 2f;
        return system;
    }

    /// <summary>Fines particules qui flottent dans l'air, tout autour de cet objet.</summary>
    public static ParticleSystem Air(Transform parent, string name, Color color)
    {
        ParticleSystem system = Float(parent, name, parent.position, color, 6f);
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(24f, 6f, 24f);
        shape.position = Vector3.up * 2.2f;
        system.Play();
        return system;
    }

    /// <summary>Scintillement qui monte du sol et signale une trouvaille.</summary>
    public static ParticleSystem Shimmer(Transform parent, Vector3 foot, Color color)
    {
        ParticleSystem system = Float(parent, "Scintillement", foot, color, 3f);
        ParticleSystem.MainModule main = system.main;
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.55f);
        main.gravityModifier = -0.06f;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = 22f;
        ParticleSystem.ShapeModule shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 1.4f;
        shape.rotation = new Vector3(90f, 0f, 0f);
        BeamLayer(system.transform, foot, color, 2.4f, 16f);
        system.Play();
        return system;
    }

    private static ParticleSystem Float(Transform parent, string name, Vector3 position, Color color, float life)
    {
        ParticleSystem system = Create(name, position, color, false);
        system.transform.SetParent(parent, true);
        ParticleSystem.MainModule main = system.main;
        main.startSpeed = 0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.maxParticles = 200;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        // Naître et s'éteindre en douceur.
        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.3f, 1f), new Keyframe(0.7f, 1f), new Keyframe(1f, 0f)));
        return system;
    }

    /// <summary>Colonne de lumière visible de loin.</summary>
    public static void Beam(Transform parent, Vector3 foot, Color color)
    {
        // Un halo large et un cœur clair, assez vifs pour se détacher du ciel.
        BeamLayer(parent, foot, color, 26f);
        BeamLayer(parent, foot, color, 16f);
        BeamLayer(parent, foot, Color.Lerp(color, Color.white, 0.5f), 7f);
    }

    private static void BeamLayer(Transform parent, Vector3 foot, Color color, float width, float height = 300f)
    {
        var line = new GameObject("Beam").AddComponent<LineRenderer>();
        line.transform.SetParent(parent, false);
        line.sharedMaterial = Glow;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        // La texture est la plus vive en son milieu : la moitié basse reste sous le sol.
        line.SetPositions(new[] { foot + Vector3.down * height, foot + Vector3.up * height });
    }

    private static ParticleSystem Create(string name, Vector3 position, Color color, bool brief = true)
    {
        var host = new GameObject(name);
        host.transform.position = position;
        var system = host.AddComponent<ParticleSystem>();
        system.Stop();
        ParticleSystem.MainModule main = system.main;
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        ParticleSystem.EmissionModule emission = system.emission;
        emission.enabled = false;
        ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        host.GetComponent<ParticleSystemRenderer>().sharedMaterial = Glow;
        if (brief)
            Object.Destroy(host, 1f);
        return system;
    }

    private static void AddLight(Transform parent, Color color, float range)
    {
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = Vector3.up;
        light.color = color;
        light.range = range;
        light.intensity = 3f;
        Object.Destroy(light.gameObject, 0.15f);
    }
}
