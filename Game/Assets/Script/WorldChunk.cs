using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Une zone carrée du monde : sol, décors, coffres et ennemis, lus sur le plan (WorldMap).</summary>
public class WorldChunk : MonoBehaviour
{
    private const int NotWalkable = 1;

    public Vector2Int Coord { get; private set; }

    /// <summary>Sources de navigation : le sol, puis les troncs et rochers à contourner.</summary>
    public readonly List<NavMeshBuildSource> navSources = new List<NavMeshBuildSource>();

    private WorldMap map;
    private BiomeProfile[] biomes;
    private int size;
    private Vector2 origin;
    private float[,] heights;

    private readonly Dictionary<(GameObject, int), List<CombineInstance>> props = new Dictionary<(GameObject, int), List<CombineInstance>>();
    private readonly List<CombineInstance> flora = new List<CombineInstance>();
    private readonly List<Mesh> meshes = new List<Mesh>();
    private readonly List<GameObject> details = new List<GameObject>();
    private readonly List<GameObject> enemies = new List<GameObject>();
    private readonly List<int> enemyIds = new List<int>();
    private bool enemiesSpawned;

    /// <param name="biomes">Dans l'ordre Eau, Feu, Terre, Air.</param>
    public void Build(WorldMap map, BiomeProfile[] biomes, Vector2Int coord, int size, Material ground)
    {
        this.map = map;
        this.biomes = biomes;
        this.size = size;
        Coord = coord;
        origin = new Vector2(coord.x * size, coord.y * size);
        transform.position = new Vector3(origin.x, 0f, origin.y);

        BuildGround(ground);
        BuildEntrances();
        ScatterProps(map.RandomFor(coord.x, coord.y));
        GrowFlora(map.RandomFor(coord.x, coord.y, 3));
        CombineProps();
        ReleaseCritters(map.RandomFor(coord.x, coord.y, 4));
    }

    // ---------------------------------------------------------------- Sol

    private void BuildGround(Material material)
    {
        var samples = new WorldMap.Sample[size + 1, size + 1];
        var points = new GroundBuilder.Point[size + 1, size + 1];
        heights = new float[size + 1, size + 1];
        for (int x = 0; x <= size; x++)
        {
            for (int z = 0; z <= size; z++)
            {
                samples[x, z] = map.At(origin.x + x, origin.y + z);
                heights[x, z] = samples[x, z].height;
                points[x, z] = new GroundBuilder.Point(map, biomes, samples[x, z], origin.x + x, origin.y + z);
            }
        }

        var builder = new GroundBuilder();
        bool water = false, lava = false, abyss = false;
        for (int x = 0; x < size; x++)
        {
            for (int z = 0; z < size; z++)
            {
                WorldMap.Sample s = samples[x, z];
                if (s.radius < map.villageRadius)
                    continue;

                float low = Mathf.Min(heights[x, z], heights[x + 1, z], Mathf.Min(heights[x, z + 1], heights[x + 1, z + 1]));
                if (low < WorldMap.LiquidLevel)
                {
                    BiomeProfile.BiomeType type = biomes[s.biome].type;
                    water |= type == BiomeProfile.BiomeType.Water;
                    lava |= type == BiomeProfile.BiomeType.Fire;
                    abyss |= type == BiomeProfile.BiomeType.Air;
                }

                builder.Quad(x, z, 1f, points[x, z], points[x, z + 1], points[x + 1, z + 1], points[x + 1, z], s.biome);
            }
        }
        if (builder.IsEmpty)
            return;

        Mesh mesh = builder.ToMesh();
        meshes.Add(mesh);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        navSources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.Mesh,
            sourceObject = mesh,
            transform = transform.localToWorldMatrix
        });

        if (water)
            Pour(BiomeProfile.BiomeType.Water);
        if (lava)
            Pour(BiomeProfile.BiomeType.Fire);
        if (abyss)
            OpenAbyss();
    }

    private void Pour(BiomeProfile.BiomeType type)
    {
        GameObject prefab = BiomeOf(type).liquidSurfacePrefab;
        if (prefab == null)
            return;
        GameObject liquid = Instantiate(prefab, transform);
        liquid.transform.localPosition = new Vector3(size / 2f, WorldMap.LiquidLevel, size / 2f);
        liquid.transform.localScale = new Vector3(size / 10f, 1f, size / 10f);
        liquid.name = type + "_Surface";
    }

    /// <summary>Un seul déclencheur au fond du vide pour toute la zone.</summary>
    private void OpenAbyss()
    {
        GameObject prefab = BiomeOf(BiomeProfile.BiomeType.Air).voidZonePrefab;
        if (prefab == null)
            return;
        GameObject zone = Instantiate(prefab, transform);
        zone.transform.localPosition = new Vector3(size / 2f, WorldMap.VoidFloor + 1f, size / 2f);
        zone.transform.localScale = new Vector3(size / 4.8f, 3f, size / 4.8f);
    }

    private void BuildEntrances()
    {
        foreach (DungeonSite site in map.sites)
        {
            if (!Contains(site.position))
                continue;
            GameObject prefab = BiomeOf(site.biome).dungeonPrefab;
            if (prefab == null)
                continue;

            var position = new Vector3(site.position.x, WorldMap.SiteHeight(site.biome), site.position.z);
            GameObject entrance = Instantiate(prefab, position,
                Quaternion.LookRotation(-new Vector3(position.x, 0f, position.z)), transform);
            foreach (SceneTrigger trigger in entrance.GetComponentsInChildren<SceneTrigger>(true))
            {
                trigger.dungeonId = site.id;
                if (Story.IsSealed(site.id))
                    ShowSeal(trigger, Story.LandOf(site.id).color);
            }
        }
    }

    /// <summary>Lueur dans l'encadrement de la porte, tant que le Sceau tient.</summary>
    private static void ShowSeal(SceneTrigger door, Color color)
    {
        ParticleSystem glow = Effects.Orb(door.transform, color);
        glow.transform.position = door.GetComponent<Collider>().bounds.center;
        ParticleSystem.MainModule main = glow.main;
        main.startSize = 2.5f;
    }

    // ---------------------------------------------------------------- Décors

    /// <summary>Forêts, sous-bois, rochers et herbes suivent des bruits lents : on voit des bosquets, pas un semis uniforme.</summary>
    private void ScatterProps(System.Random random)
    {
        Scatter(random, 5, (biome, s, slope, x, z) =>
        {
            float forest = Mathf.SmoothStep(0f, 1f, (map.Noise(12, x, z, 0.03f) - 0.42f) / 0.25f);
            return slope < 0.7f && s.trail > 5.5f && Chance(random, forest * Mathf.Clamp01(biome.vegetationDensity * 8f)) ? biome.trees : null;
        }, 0.9f, 1.5f, 0.45f);

        Scatter(random, 3, (biome, s, slope, x, z) =>
        {
            float edge = 1f - Mathf.Clamp01(Mathf.Abs(map.Noise(12, x, z, 0.03f) - 0.5f) / 0.12f);
            return slope < 0.9f && s.trail > 4.2f && Chance(random, 0.05f + edge * 0.35f) ? biome.bushes : null;
        }, 1f, 2f, 0f);

        Scatter(random, 6, (biome, s, slope, x, z) =>
        {
            float stony = 0.1f + Mathf.Clamp01(1f - (s.border - 13f) / 10f) * 0.35f + Mathf.Clamp01(slope) * 0.2f;
            return slope < 1.2f && s.trail > 4.5f && Chance(random, stony) ? biome.rocks : null;
        }, 0.6f, 2f, 0.7f);

        Scatter(random, 1, (biome, s, slope, x, z) =>
        {
            float meadow = Mathf.SmoothStep(0f, 1f, (map.Noise(13, x, z, 0.06f) - 0.4f) / 0.2f);
            return slope < 0.8f && s.trail > 2.5f && Chance(random, meadow * 0.85f) ? biome.twigs : null;
        }, 0.8f, 1.5f, 0f);
    }

    private delegate GameObject[] Pick(BiomeProfile biome, WorldMap.Sample s, float slope, float x, float z);

    /// <summary>Un essai par case de <paramref name="step"/> mètres, décalé au hasard dans sa case.</summary>
    private void Scatter(System.Random random, int step, Pick pick, float minScale, float maxScale, float obstacle)
    {
        for (int cx = 0; cx < size; cx += step)
        {
            for (int cz = 0; cz < size; cz += step)
            {
                float lx = Mathf.Min(cx + (float)random.NextDouble() * step, size - 0.01f);
                float lz = Mathf.Min(cz + (float)random.NextDouble() * step, size - 0.01f);
                float x = origin.x + lx, z = origin.y + lz;
                float height = HeightAt(lx, lz, out float slope);
                if (height < -0.8f)
                    continue;
                WorldMap.Sample s = map.At(x, z);
                if (s.radius < map.villageRadius + 3f || s.radius > map.limitRadius || s.border < 6f || s.site < 17f || s.camp < 8.5f || s.trial < 9f
                    || NearSouvenir(x, z))
                    continue;

                GameObject[] list = pick(biomes[s.biome], s, slope, x, z);
                if (list == null || list.Length == 0)
                    continue;
                GameObject prefab = list[random.Next(list.Length)];
                float scale = Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());
                AddProp(prefab, s.biome, new Vector3(lx, height - 0.04f, lz), (float)random.NextDouble() * 360f, scale, obstacle);
            }
        }
    }

    private void AddProp(GameObject prefab, int land, Vector3 position, float angle, float scale, float obstacle)
    {
        if (prefab == null)
            return;
        Mesh mesh = prefab.GetComponent<MeshFilter>().sharedMesh;
        if (!props.TryGetValue((prefab, land), out List<CombineInstance> batch))
            props[(prefab, land)] = batch = new List<CombineInstance>();
        batch.Add(new CombineInstance
        {
            mesh = mesh,
            transform = Matrix4x4.TRS(position, Quaternion.Euler(0f, angle, 0f), Vector3.one * scale)
        });
        if (obstacle <= 0f)
            return;

        // Un cylindre par tronc ou rocher : bien moins lourd qu'un collider épousant tout le feuillage.
        float height = mesh.bounds.max.y * scale;
        var body = gameObject.AddComponent<CapsuleCollider>();
        body.radius = obstacle * scale;
        body.height = Mathf.Max(height, body.radius * 2f);
        body.center = position + Vector3.up * (body.height * 0.5f - Mathf.Min(0.3f, body.radius));
        navSources.Add(new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.ModifierBox,
            size = new Vector3(body.radius * 2f, 4f, body.radius * 2f),
            transform = Matrix4x4.Translate(transform.position + position),
            area = NotWalkable
        });
    }

    private void CombineProps()
    {
        foreach (KeyValuePair<(GameObject prefab, int land), List<CombineInstance>> entry in props)
        {
            GameObject prefab = entry.Key.prefab;
            MeshRenderer view = Combine(prefab.name + "_Batch", entry.Value,
                WorldPalette.Tinted(prefab.GetComponent<MeshRenderer>().sharedMaterial, entry.Key.land));
            if (System.Array.IndexOf(biomes[entry.Key.land].twigs, prefab) >= 0)
                details.Add(view.gameObject);
        }
        props.Clear();

        if (flora.Count > 0)
        {
            MeshRenderer view = Combine("Flora", flora, WorldFlora.Material);
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            details.Add(view.gameObject);
        }
        flora.Clear();
    }

    private MeshRenderer Combine(string title, List<CombineInstance> parts, Material material)
    {
        var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), true, true);
        meshes.Add(mesh);

        var holder = new GameObject(title);
        holder.transform.SetParent(transform, false);
        holder.AddComponent<MeshFilter>().sharedMesh = mesh;
        var view = holder.AddComponent<MeshRenderer>();
        view.sharedMaterial = material;
        return view;
    }

    /// <summary>Petites plantes propres à chaque terre, en bouquets. Une terre au Cœur ranimé en porte deux fois plus.</summary>
    private void GrowFlora(System.Random random)
    {
        const int step = 2;
        for (int cx = 0; cx < size; cx += step)
        {
            for (int cz = 0; cz < size; cz += step)
            {
                // Tous les tirages d'abord : ranimer un Cœur ajoute des plantes sans déplacer les autres.
                float lx = cx + (float)random.NextDouble() * step, lz = cz + (float)random.NextDouble() * step;
                double chance = random.NextDouble(), kind = random.NextDouble();
                float angle = (float)random.NextDouble() * 360f, scale = Mathf.Lerp(0.75f, 1.35f, (float)random.NextDouble());

                float x = origin.x + lx, z = origin.y + lz, height = HeightAt(lx, lz, out float slope);
                WorldMap.Sample s = map.At(x, z);
                if (height < -0.7f || slope > 0.8f || s.trail < 2.8f || s.site < 17f || s.camp < 8f || s.trial < 7f || s.border < 7f
                    || s.radius < map.villageRadius + 2f || s.radius > map.limitRadius)
                    continue;

                float cluster = Mathf.SmoothStep(0f, 1f, (map.Noise(0, x, z, 0.09f) - 0.3f) / 0.35f);
                bool awake = Story.Of(biomes[s.biome].type).HeartAwake;
                if (chance > (0.08f + cluster * 0.42f) * (awake ? 2f : 1f))
                    continue;
                flora.Add(new CombineInstance
                {
                    mesh = WorldFlora.Pick(s.biome, height, kind),
                    transform = Matrix4x4.TRS(new Vector3(lx, height - 0.03f, lz), Quaternion.Euler(0f, angle, 0f), Vector3.one * scale)
                });
            }
        }
    }

    /// <summary>Oiseaux et papillons, là où il y a de la place. Ils reviennent en nombre quand le Cœur bat.</summary>
    private void ReleaseCritters(System.Random random)
    {
        for (int i = 0; i < 2; i++)
        {
            float lx = 3f + (float)random.NextDouble() * (size - 6f), lz = 3f + (float)random.NextDouble() * (size - 6f);
            double chance = random.NextDouble();
            int variant = random.Next();
            WorldMap.Sample s = map.At(origin.x + lx, origin.y + lz);
            float height = HeightAt(lx, lz, out float slope);
            if (chance > (Story.Of(biomes[s.biome].type).HeartAwake ? 0.85f : 0.5f) || height < 0f || slope > 0.6f || s.border < 14f
                || s.site < 20f || s.camp < 16f || s.trial < 14f || s.radius < map.villageRadius + 6f || s.radius > map.limitRadius - 6f)
                continue;
            var group = new GameObject(i == 0 ? "Oiseaux" : "Papillons");
            group.transform.SetParent(transform, false);
            group.transform.localPosition = new Vector3(lx, height, lz);
            group.AddComponent<Critters>().Release(s.biome, i == 0, new System.Random(variant), p =>
            {
                Vector3 local = p - transform.position;
                return HeightAt(Mathf.Clamp(local.x, 0f, size - 0.01f), Mathf.Clamp(local.z, 0f, size - 0.01f), out _);
            });
            details.Add(group);
        }
    }

    /// <summary>Les herbes, trop petites pour se voir de loin, ne sont dessinées que près du joueur.</summary>
    public void ShowDetails(bool visible)
    {
        foreach (GameObject detail in details)
            detail.SetActive(visible);
    }

    // ---------------------------------------------------------------- Campements et ennemis

    /// <summary>Feu, coffre et repères : seulement ceux dont la position tombe dans cette zone.</summary>
    public void Furnish(GameObject campfire, GameObject chest, GameObject marker, int chestGold)
    {
        foreach (WorldMap.Marker m in map.markers)
        {
            if (marker != null && Contains(m.position))
                Instantiate(marker, m.position, Quaternion.Euler(0f, m.angle, 0f), transform);
        }
        foreach (WorldMap.Souvenir souvenir in map.souvenirs)
        {
            if (Contains(souvenir.position))
                Souvenir.Place(transform, souvenir, Story.Of(biomes[souvenir.biome].type));
        }
        foreach (WorldMap.Trial trial in map.trials)
        {
            if (Contains(trial.position))
                TrialSite.Place(transform, map, trial, biomes[trial.biome]);
        }
        foreach (WorldMap.Camp camp in map.camps)
        {
            if (!Contains(camp.position))
                continue;
            if (campfire != null)
                Instantiate(campfire, camp.position, Quaternion.identity, transform);
            if (chest == null)
                continue;

            Vector3 away = new Vector3(camp.position.x, 0f, camp.position.z).normalized * 4f;
            GameObject box = Instantiate(chest, camp.position + away + Vector3.up * 0.5f, Quaternion.LookRotation(-away), transform);
            Collectible content = box.GetComponent<Collectible>();
            if (content.IsEmpty)
                Destroy(box);
            else
                content.goldAmount = chestGold;
        }
    }

    private const int RemedyId = 200;

    /// <summary>Une plante à cueillir de temps en temps, sur un sol où l'on marche. Celles déjà prises ne repoussent qu'à la sortie suivante.</summary>
    public void Plant(HashSet<Vector3Int> taken)
    {
        System.Random random = map.RandomFor(Coord.x, Coord.y, 7);
        var id = new Vector3Int(Coord.x, Coord.y, RemedyId);
        if (random.NextDouble() > 0.5 || taken.Contains(id))
            return;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            float lx = 1f + (float)random.NextDouble() * (size - 2f), lz = 1f + (float)random.NextDouble() * (size - 2f);
            float height = HeightAt(lx, lz, out float slope);
            WorldMap.Sample s = map.At(origin.x + lx, origin.y + lz);
            if (height < 0f || slope > 0.45f || s.trail < 3f || s.trail > 13f || s.border < 16f || s.site < 20f || s.camp < 11f || s.trial < 10f
                || s.radius < map.villageRadius + 8f || s.radius > map.limitRadius - 6f || NearSouvenir(origin.x + lx, origin.y + lz))
                continue;
            Remedy.Grow(transform, new Vector3(origin.x + lx, height, origin.y + lz), s.biome, Story.Of(biomes[s.biome].type).color, () => taken.Add(id));
            return;
        }
    }

    /// <summary>À appeler une fois la navigation prête. Les ennemis déjà vaincus pendant cette sortie ne reviennent pas.</summary>
    public void SpawnEnemies(HashSet<Vector3Int> defeated)
    {
        if (enemiesSpawned)
            return;
        enemiesSpawned = true;

        System.Random random = map.RandomFor(Coord.x, Coord.y, 2);
        for (int i = 0; i < map.camps.Count; i++)
        {
            WorldMap.Camp camp = map.camps[i];
            if (!Contains(camp.position))
                continue;
            float turn = (float)random.NextDouble() * 360f;
            int guards = biomes[camp.biome].campGuards;
            // Un meneur et un second, chacun de son espèce ; les autres restent tirés au hasard.
            int leader = map.RandomFor(i, camp.biome, 9).Next(2);
            Species[] kinds = Species.Of(Story.Of(biomes[camp.biome].type).emotion);
            for (int g = 0; g < guards; g++)
                SpawnEnemy(random, defeated, g, biomes[camp.biome],
                    camp.position + Quaternion.Euler(0f, turn + g * 360f / guards, 0f) * Vector3.forward * 5.5f,
                    g < 2 ? kinds[(leader + g) % kinds.Length] : null, g == 0);
        }

        // Rôdeurs isolés, au plus un par zone.
        float lx = (float)random.NextDouble() * (size - 1), lz = (float)random.NextDouble() * (size - 1);
        double draw = random.NextDouble();
        WorldMap.Sample s = map.At(origin.x + lx, origin.y + lz);
        BiomeProfile biome = biomes[s.biome];
        float height = HeightAt(lx, lz, out float slope);
        if (draw < biome.enemyDensity * size * size && s.radius > biome.minVillageDistance && s.radius < map.limitRadius - 3f
            && s.border > 15f && s.site > 25f && s.camp > 20f && s.trial > 20f && height > 0f && height < 25f && slope < 0.7f
            && !(biome.type == BiomeProfile.BiomeType.Earth && height > 4f))
            SpawnEnemy(random, defeated, 100, biome, new Vector3(origin.x + lx, height, origin.y + lz),
                WandererKind(biome), false);
    }

    /// <summary>Deux rôdeurs sur trois appartiennent à une espèce de leur terre.</summary>
    private Species WandererKind(BiomeProfile biome)
    {
        int draw = map.RandomFor(Coord.x, Coord.y, 9).Next(3);
        return draw < 2 ? Species.Of(Story.Of(biome.type).emotion)[draw] : null;
    }

    private void SpawnEnemy(System.Random random, HashSet<Vector3Int> defeated, int id, BiomeProfile biome, Vector3 position, Species kind, bool leads)
    {
        if (biome.enemies == null || biome.enemies.Length == 0)
            return;
        GameObject prefab = biome.enemies[random.Next(biome.enemies.Length)];
        if (kind != null)
            prefab = kind.BodyAmong(biome.enemies) ?? prefab;
        float angle = (float)random.NextDouble() * 360f;
        if (prefab == null || defeated.Contains(new Vector3Int(Coord.x, Coord.y, id))
            || !NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            return;

        GameObject enemy = Summon(prefab, hit.position, Quaternion.Euler(0f, angle, 0f), transform, biome);
        enemy.name = $"Enemy_{biome.type}_{id}";
        if (enemy.GetComponent<EnemyBody>() != null)
        {
            kind?.Turn(enemy);
            if (leads)
                Species.Promote(enemy, Story.Of(biome.type).color);
        }
        enemies.Add(enemy);
        enemyIds.Add(id);
    }

    /// <summary>Fait apparaître un ennemi aux couleurs d'une terre.</summary>
    public static GameObject Summon(GameObject prefab, Vector3 position, Quaternion turn, Transform parent, BiomeProfile biome)
    {
        GameObject enemy = Instantiate(prefab, position, turn, parent);
        MonsterLook.Dress(enemy, Story.Of(biome.type).emotion);
        foreach (ParticleSystem aura in enemy.GetComponentsInChildren<ParticleSystem>(true))
        {
            bool matches = aura.name.Contains(biome.type.ToString());
            aura.gameObject.SetActive(matches);
            if (matches)
                aura.Play();
        }
        return enemy;
    }

    /// <summary>Note les ennemis disparus avant que la zone soit retirée.</summary>
    public void RememberDefeated(HashSet<Vector3Int> defeated)
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] == null)
                defeated.Add(new Vector3Int(Coord.x, Coord.y, enemyIds[i]));
        }
    }

    // ---------------------------------------------------------------- Outils

    private bool Contains(Vector3 p) =>
        Mathf.FloorToInt(p.x / size) == Coord.x && Mathf.FloorToInt(p.z / size) == Coord.y;

    private bool NearSouvenir(float x, float z)
    {
        foreach (WorldMap.Souvenir souvenir in map.souvenirs)
        {
            float dx = souvenir.position.x - x, dz = souvenir.position.z - z;
            if (dx * dx + dz * dz < 16f)
                return true;
        }
        return false;
    }

    private BiomeProfile BiomeOf(BiomeProfile.BiomeType type) => System.Array.Find(biomes, b => b.type == type);

    private static bool Chance(System.Random random, float probability) => random.NextDouble() < probability;

    private float HeightAt(float lx, float lz, out float slope)
    {
        int x = Mathf.Min((int)lx, size - 1), z = Mathf.Min((int)lz, size - 1);
        float a = heights[x, z], b = heights[x + 1, z], c = heights[x, z + 1], d = heights[x + 1, z + 1];
        slope = GroundBuilder.Steepness(a, c, d, b, 1f);
        return Mathf.Lerp(Mathf.Lerp(a, b, lx - x), Mathf.Lerp(c, d, lx - x), lz - z);
    }

    private void OnDestroy()
    {
        // Les meshes créés par script ne sont pas libérés avec leur GameObject.
        foreach (Mesh mesh in meshes)
            Destroy(mesh);
    }
}
