using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Charge autour du joueur les zones du monde décrit par WorldMap, et tient la navigation à jour.</summary>
public class ChunkManager : MonoBehaviour
{
    [Header("Configuration Chunks")]
    public Transform player;
    [Tooltip("Taille d'une zone en mètres, multiple de 5")]
    public int chunkSize = 20;
    [Tooltip("Nombre de zones chargées dans chaque direction")]
    public int loadRadius = 4;
    [Tooltip("Distance, en zones, jusqu'où l'herbe est dessinée")]
    public int detailRadius = 2;

    [Header("Paramètres Monde")]
    public float villageRadius = 15f;
    public int seed = 12345;
    [Tooltip("Un monde au hasard par partie. Il est enregistré : on retrouve le même en revenant.")]
    public bool useRandomSeed = true;

    [Header("Biomes (ORDRE IMPORTANT: Water, Fire, Earth, Air)")]
    public BiomeProfile biomeWater;
    public BiomeProfile biomeFire;
    public BiomeProfile biomeEarth;
    public BiomeProfile biomeAir;

    [Header("Rendu")]
    public Material terrainMaterial; // doit supporter les Vertex Colors

    [Header("Campements et sentiers")]
    public GameObject campfirePrefab;
    public GameObject chestPrefab;
    public GameObject markerPrefab;
    public int campChestGold = 40;

    [Header("Positions des Donjons")]
    public Vector3 dungeonFire = new Vector3(60, 0, -60);
    public Vector3 dungeonWater = new Vector3(-60, 0, -60);
    public Vector3 dungeonEarth = new Vector3(60, 0, 60);
    public Vector3 dungeonAir = new Vector3(-60, 0, 60);

    [Header("Seconds donjons, un par biome")]
    public Vector3 dungeonDeepFire = new Vector3(100, 0, -100);
    public Vector3 dungeonDeepWater = new Vector3(-100, 0, -100);
    public Vector3 dungeonDeepEarth = new Vector3(100, 0, 100);
    public Vector3 dungeonDeepAir = new Vector3(-100, 0, 100);

    public WorldMap Map { get; private set; }

    /// <summary>Plan du monde ouvert où l'on se trouve, null dans une salle ou à la maison.</summary>
    public static WorldMap CurrentMap => current != null ? current.Map : null;
    private static ChunkManager current;

    private void Awake() => current = this;

    private readonly Dictionary<Vector2Int, WorldChunk> activeChunks = new Dictionary<Vector2Int, WorldChunk>();
    private readonly List<Vector2Int> pendingChunks = new List<Vector2Int>();
    private readonly HashSet<Vector3Int> defeatedEnemies = new HashSet<Vector3Int>();
    private Vector2Int lastPlayerChunk;
    private BiomeProfile[] biomes;
    private WorldHorizon horizon;
    private Refuge refuge;

    private NavMeshData navMesh;
    private NavMeshDataInstance navMeshInstance;
    private AsyncOperation navMeshUpdate;
    private bool navMeshOutdated;
    private bool villageOpen;
    private readonly List<WorldChunk> awaitingEnemies = new List<WorldChunk>();
    private readonly List<WorldChunk> coveredByUpdate = new List<WorldChunk>();

    /// <summary>Profil du biome qui porte ce numéro dans le plan du monde.</summary>
    public BiomeProfile BiomeAt(int index) => biomes[index];

    public BiomeProfile BiomeOf(BiomeProfile.BiomeType type) => biomes.First(b => b.type == type);

    /// <summary>Laisse les ennemis entrer dans le village, d'ordinaire hors de leur portée.</summary>
    public void OpenVillage()
    {
        villageOpen = true;
        navMeshOutdated = true;
    }

    private void Start()
    {
        biomes = new[] { biomeWater, biomeFire, biomeEarth, biomeAir };
        navMesh = new NavMeshData(NavMesh.GetSettingsByID(0).agentTypeID);
        navMeshInstance = NavMesh.AddNavMeshData(navMesh);
        Generate();
        gameObject.AddComponent<WorldLife>();
    }

    /// <summary>Construit le monde de la partie en cours, en remplaçant celui affiché.</summary>
    public void Generate()
    {
        foreach (Vector2Int coord in activeChunks.Keys.ToList())
            Unload(coord);
        if (horizon != null)
            Destroy(horizon.gameObject);
        pendingChunks.Clear();
        awaitingEnemies.Clear();
        coveredByUpdate.Clear();
        defeatedEnemies.Clear();

        if (useRandomSeed)
        {
            if (GameProgress.Data.worldSeed == 0)
                GameProgress.Data.worldSeed = Random.Range(1, 1000000);
            seed = GameProgress.Data.worldSeed;
        }
        Map = new WorldMap(seed, villageRadius, Sites());

        WorldPalette.ShowLands(biomes);
        horizon = new GameObject("Horizon").AddComponent<WorldHorizon>();
        horizon.transform.SetParent(transform, false);
        horizon.Build(Map, biomes, chunkSize, terrainMaterial);
        // Un Cœur ranimé se voit de partout.
        foreach (Story.Land land in Story.Lands.Where(l => l.HeartAwake))
            Effects.Beam(horizon.transform, Sites().First(s => s.id == land.heart).position, land.color);

        if (refuge != null)
            Destroy(refuge.gameObject);
        refuge = new GameObject("Refuge").AddComponent<Refuge>();
        WorldAtlas.Follow(this);

        lastPlayerChunk = CoordOf(player.position);
        RefreshChunks();
        while (pendingChunks.Count > 0)
            LoadNextChunk();
    }

    public List<DungeonSite> Sites() => new List<DungeonSite>
    {
        new DungeonSite("Fire", BiomeProfile.BiomeType.Fire, dungeonFire),
        new DungeonSite("Water", BiomeProfile.BiomeType.Water, dungeonWater),
        new DungeonSite("Earth", BiomeProfile.BiomeType.Earth, dungeonEarth),
        new DungeonSite("Air", BiomeProfile.BiomeType.Air, dungeonAir),
        new DungeonSite("DeepFire", BiomeProfile.BiomeType.Fire, dungeonDeepFire),
        new DungeonSite("DeepWater", BiomeProfile.BiomeType.Water, dungeonDeepWater),
        new DungeonSite("DeepEarth", BiomeProfile.BiomeType.Earth, dungeonDeepEarth),
        new DungeonSite("DeepAir", BiomeProfile.BiomeType.Air, dungeonDeepAir)
    };

    private void Update()
    {
        if (player == null || Map == null)
            return;

        Vector2Int current = CoordOf(player.position);
        if (current != lastPlayerChunk)
        {
            lastPlayerChunk = current;
            RefreshChunks();
        }

        // Une seule zone par image pour éviter les à-coups.
        if (pendingChunks.Count > 0)
            LoadNextChunk();
        else
            UpdateNavigation();
    }

    // ---------------------------------------------------------------- Zones

    private Vector2Int CoordOf(Vector3 position) =>
        new Vector2Int(Mathf.FloorToInt(position.x / chunkSize), Mathf.FloorToInt(position.z / chunkSize));

    private void RefreshChunks()
    {
        pendingChunks.Clear();
        for (int x = -loadRadius; x <= loadRadius; x++)
        {
            for (int z = -loadRadius; z <= loadRadius; z++)
            {
                Vector2Int coord = lastPlayerChunk + new Vector2Int(x, z);
                if (new Vector2(x, z).magnitude <= loadRadius + 0.5f && !activeChunks.ContainsKey(coord) && HasGround(coord))
                    pendingChunks.Add(coord);
            }
        }
        pendingChunks.Sort((a, b) => (a - lastPlayerChunk).sqrMagnitude.CompareTo((b - lastPlayerChunk).sqrMagnitude));

        // Une zone de marge, pour ne pas charger et décharger en boucle sur une limite.
        foreach (Vector2Int coord in activeChunks.Keys.Where(c => Vector2Int.Distance(c, lastPlayerChunk) > loadRadius + 1.5f).ToList())
            Unload(coord);
        foreach (WorldChunk chunk in activeChunks.Values)
            chunk.ShowDetails(IsNear(chunk.Coord));
    }

    private bool IsNear(Vector2Int coord) => Vector2Int.Distance(coord, lastPlayerChunk) <= detailRadius + 0.5f;

    /// <summary>Faux pour une zone entièrement dans le village ou hors du monde.</summary>
    private bool HasGround(Vector2Int coord)
    {
        Vector2 center = (new Vector2(coord.x, coord.y) + Vector2.one * 0.5f) * chunkSize;
        float corner = chunkSize * 0.7072f;
        return center.magnitude + corner > villageRadius && center.magnitude - corner < Map.OuterRadius;
    }

    private void LoadNextChunk()
    {
        Vector2Int coord = pendingChunks[0];
        pendingChunks.RemoveAt(0);

        var chunk = new GameObject($"Chunk_{coord.x}_{coord.y}").AddComponent<WorldChunk>();
        chunk.transform.SetParent(transform, false);
        chunk.Build(Map, biomes, coord, chunkSize, terrainMaterial);
        chunk.Furnish(campfirePrefab, chestPrefab, markerPrefab, campChestGold);
        chunk.Plant(defeatedEnemies);
        chunk.ShowDetails(IsNear(coord));
        activeChunks[coord] = chunk;
        awaitingEnemies.Add(chunk);
        navMeshOutdated = true;

        if (pendingChunks.Count == 0)
            horizon.HideUnder(activeChunks.Keys);
    }

    private void Unload(Vector2Int coord)
    {
        WorldChunk chunk = activeChunks[coord];
        chunk.RememberDefeated(defeatedEnemies);
        awaitingEnemies.Remove(chunk);
        coveredByUpdate.Remove(chunk);
        activeChunks.Remove(coord);
        Destroy(chunk.gameObject);
        navMeshOutdated = true;
    }

    // ---------------------------------------------------------------- Navigation

    /// <summary>Une seule surface pour tout ce qui est chargé : les ennemis passent d'une zone à l'autre.</summary>
    private void UpdateNavigation()
    {
        if (navMeshUpdate != null)
        {
            if (!navMeshUpdate.isDone)
                return;
            navMeshUpdate = null;
            foreach (WorldChunk chunk in coveredByUpdate)
            {
                chunk.SpawnEnemies(defeatedEnemies);
                awaitingEnemies.Remove(chunk);
            }
            coveredByUpdate.Clear();
        }
        if (!navMeshOutdated || activeChunks.Count == 0)
            return;
        navMeshOutdated = false;

        float extent = (loadRadius + 2.5f) * chunkSize * 2f;
        Vector3 center = new Vector3((lastPlayerChunk.x + 0.5f) * chunkSize, 0f, (lastPlayerChunk.y + 0.5f) * chunkSize);
        List<NavMeshBuildSource> sources = activeChunks.Values.SelectMany(c => c.navSources).ToList();
        if (villageOpen)
            sources.AddRange(VillageSources());
        // Rien sous la surface des liquides ni au fond du vide.
        sources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.ModifierBox,
            size = new Vector3(extent, 30f, extent),
            transform = Matrix4x4.Translate(center + Vector3.up * (WorldMap.DryLevel - 15f)),
            area = 1
        });

        NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
        settings.agentRadius = 0.5f;
        settings.agentHeight = 2f;
        settings.agentClimb = 0.4f;
        settings.agentSlope = 45f;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.25f;
        settings.overrideTileSize = true;
        settings.tileSize = 128;
        coveredByUpdate.AddRange(awaitingEnemies);
        navMeshUpdate = NavMeshBuilder.UpdateNavMeshDataAsync(navMesh, settings, sources, new Bounds(center, new Vector3(extent, 120f, extent)));
    }

    private List<NavMeshBuildSource> VillageSources()
    {
        var sources = new List<NavMeshBuildSource>();
        // Les personnages bougent, et les zones chargées sont déjà comptées.
        List<NavMeshBuildMarkup> ignored = FindObjectsByType<NPC>(FindObjectsSortMode.None).Select(n => n.transform)
            .Append(player).Append(transform)
            .Select(t => new NavMeshBuildMarkup { root = t, ignoreFromBuild = true }).ToList();
        NavMeshBuilder.CollectSources(new Bounds(Vector3.up * 5f, new Vector3(villageRadius * 2f, 30f, villageRadius * 2f)),
            ~0, NavMeshCollectGeometry.PhysicsColliders, 0, ignored, sources);

        // Dans le jeu construit, la forme des maisons n'est plus lisible : une boîte de même taille la remplace.
        for (int i = 0; i < sources.Count; i++)
        {
            NavMeshBuildSource source = sources[i];
            if (source.shape != NavMeshBuildSourceShape.Mesh || !(source.sourceObject is Mesh mesh) || mesh.isReadable)
                continue;
            source.shape = NavMeshBuildSourceShape.Box;
            source.size = mesh.bounds.size;
            source.transform *= Matrix4x4.Translate(mesh.bounds.center);
            source.sourceObject = null;
            sources[i] = source;
        }
        return sources;
    }

    private void OnDestroy()
    {
        if (navMeshUpdate != null && !navMeshUpdate.isDone)
            NavMeshBuilder.Cancel(navMesh);
        if (navMeshInstance.valid)
            NavMesh.RemoveNavMeshData(navMeshInstance);
        Destroy(navMesh);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, villageRadius);
        Gizmos.color = Color.red;
        foreach (DungeonSite site in Sites())
            Gizmos.DrawWireSphere(site.position, 5f);
    }
}
