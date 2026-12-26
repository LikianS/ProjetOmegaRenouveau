using UnityEngine;

/// <summary>L'air de chaque terre autour du héros : braises, embruns, pollen et lucioles, poussière d'étoiles.</summary>
public class WorldLife : MonoBehaviour
{
    private static readonly int HeroPosition = Shader.PropertyToID("_HeroPosition");

    private ChunkManager world;
    private readonly ParticleSystem[] airs = new ParticleSystem[4];
    private ParticleSystem[] leaves;
    private Color[] leafColors;
    private float nextLook;

    /// <summary>Terre dont l'air entoure le héros, -1 au village.</summary>
    public int Current { get; private set; } = -1;

    private void Start()
    {
        world = GetComponent<ChunkManager>();
        leaves = System.Array.FindAll(FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None), p => p.name.StartsWith("LeafEmitter"));
        leafColors = System.Array.ConvertAll(leaves, l => l.main.startColor.color);
        // Une feuille qui frôle la caméra ne doit pas barrer l'écran.
        foreach (ParticleSystem system in leaves)
            system.GetComponent<ParticleSystemRenderer>().maxParticleSize = 0.05f;
    }

    private void Update()
    {
        if (world.player == null || world.Map == null)
            return;
        Vector3 hero = world.player.position;
        Shader.SetGlobalVector(HeroPosition, hero);
        if (Current >= 0)
            airs[Current].transform.position = hero;
        if (Time.time < nextLook)
            return;
        nextLook = Time.time + 0.5f;
        for (int i = 0; i < leaves.Length; i++)
        {
            // Leur matière ignore la lumière : la nuit, elles s'assombrissent ici.
            Color shade = Color.Lerp(new Color(0.22f, 0.28f, 0.42f), Color.white, DayNightCycle.Daylight);
            ParticleSystem.MainModule main = leaves[i].main;
            main.startColor = leafColors[i] * shade;
        }

        WorldMap.Sample here = world.Map.At(hero.x, hero.z);
        int land = here.radius < world.villageRadius ? -1 : here.biome;
        if (land == Current && land < 0)
            return;
        if (land != Current && Current >= 0)
            Emit(airs[Current], 0f);
        if (land != Current)
        {
            // Rien ne pousse dans la cendre ni au-dessus du vide : les feuilles restent aux prés et aux bois.
            foreach (ParticleSystem system in leaves)
            {
                ParticleSystem.EmissionModule emission = system.emission;
                emission.enabled = land != 1 && land != 3;
            }
            Current = land;
        }
        if (land < 0)
            return;

        if (airs[land] == null)
            airs[land] = Create(land);
        airs[land].transform.position = hero;
        bool awake = Story.Of(world.BiomeAt(land).type).HeartAwake;
        Emit(airs[land], awake ? 34f : 20f);
        if (land == 2)
            Fireflies(airs[land], GameClock.TimeOfDay < 0.25f || GameClock.TimeOfDay > 0.75f);
    }

    private static void Emit(ParticleSystem system, float rate)
    {
        ParticleSystem.EmissionModule emission = system.emission;
        emission.rateOverTime = rate;
    }

    private ParticleSystem Create(int land)
    {
        Color color = land == 0 ? new Color(0.75f, 0.92f, 1f, 0.55f) : land == 1 ? new Color(1f, 0.45f, 0.12f)
            : land == 2 ? new Color(1f, 0.9f, 0.5f, 0.6f) : new Color(0.85f, 0.75f, 1f, 0.9f);
        ParticleSystem system = Effects.Air(transform, "Air de " + Story.Of(world.BiomeAt(land).type).title, color);
        ParticleSystem.MainModule main = system.main;
        main.startSize = land == 1 ? new ParticleSystem.MinMaxCurve(0.08f, 0.24f) : new ParticleSystem.MinMaxCurve(0.09f, 0.2f);
        ParticleSystem.VelocityOverLifetimeModule wind = system.velocityOverLifetime;
        wind.enabled = true;
        wind.space = ParticleSystemSimulationSpace.World;
        Vector3 low = land == 1 ? new Vector3(-0.3f, 0.5f, -0.3f) : land == 3 ? new Vector3(1.6f, -0.1f, 1f) : new Vector3(-0.2f, -0.05f, -0.2f);
        Vector3 high = land == 1 ? new Vector3(0.5f, 1.5f, 0.5f) : land == 3 ? new Vector3(3.2f, 0.4f, 2f) : new Vector3(0.4f, 0.2f, 0.3f);
        wind.x = new ParticleSystem.MinMaxCurve(low.x, high.x);
        wind.y = new ParticleSystem.MinMaxCurve(low.y, high.y);
        wind.z = new ParticleSystem.MinMaxCurve(low.z, high.z);
        return system;
    }

    private static void Fireflies(ParticleSystem system, bool night)
    {
        ParticleSystem.MainModule main = system.main;
        main.startColor = night ? new Color(0.75f, 1f, 0.25f) : new Color(1f, 0.9f, 0.5f, 0.6f);
        main.startSize = night ? new ParticleSystem.MinMaxCurve(0.3f, 0.6f) : new ParticleSystem.MinMaxCurve(0.09f, 0.2f);
    }
}
