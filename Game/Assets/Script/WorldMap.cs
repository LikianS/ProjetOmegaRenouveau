using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Plan du monde, entièrement déduit de la graine : relief, biomes, sentiers et campements.
/// Il est calculé avant tout affichage. Les zones (WorldChunk) et l'horizon ne font que le lire,
/// donc deux zones voisines se raccordent toujours et un même monde se retrouve à l'identique.
/// </summary>
public class WorldMap
{
    public const float LiquidLevel = -2.5f;
    public const float VoidFloor = -20f;

    /// <summary>En dessous, on est dans l'eau, la lave ou le vide.</summary>
    public const float DryLevel = -1.2f;

    private const float TrailHalfWidth = 3.5f;
    private const float TrailShoulder = 9f;
    private const float TrailReach = 16f;
    private const float TrailMaxSlope = 0.3f;
    private const float CampRadius = 9f;
    private const float SiteRadius = 18f;
    private const float WallHalfWidth = 13f;
    private const float FieldStep = 2f;

    public const int SouvenirsPerLand = 3;
    public const int TrialsPerLand = 2;
    private const float TrialRadius = 7.5f, TrialAside = 11f;

    private const int Water = 0, Fire = 1, Earth = 2, Air = 3;

    /// <summary>Clairière gardée, avec un coffre, au bout d'un sentier secondaire.</summary>
    public struct Camp
    {
        public Vector3 position;
        public int biome;
    }

    /// <summary>Repère posé au bord d'un sentier.</summary>
    public struct Marker
    {
        public Vector3 position;
        public float angle;
    }

    /// <summary>Objet de la vraie vie, égaré à l'écart d'un sentier.</summary>
    public struct Souvenir
    {
        public Vector3 position;
        public float angle;
        public int biome;

        /// <summary>Rang dans sa terre, de 0 à 2.</summary>
        public int rank;
    }

    /// <summary>Cercle de pierres au bord d'un sentier, où attend une épreuve.</summary>
    public struct Trial
    {
        public Vector3 position;
        public int biome;

        /// <summary>L'émotion de la terre, ou son cauchemar.</summary>
        public int kind;
    }

    public struct Sample
    {
        public float height;
        public int biome;

        /// <summary>Distance au sentier le plus proche, plafonnée à 16 m.</summary>
        public float trail;
        public float site;
        public float camp;
        public float trial;

        /// <summary>Distance à la frontière du biome.</summary>
        public float border;
        public float radius;
    }

    public readonly int seed;
    public readonly float villageRadius;
    public readonly float limitRadius;
    public readonly List<DungeonSite> sites;
    public readonly List<Camp> camps = new List<Camp>();
    public readonly List<Marker> markers = new List<Marker>();
    public readonly List<Souvenir> souvenirs = new List<Souvenir>();
    public readonly List<Trial> trials = new List<Trial>();

    private readonly Vector2[] noiseOffsets = new Vector2[16];
    private readonly List<List<Vector3>> trails = new List<List<Vector3>>();
    private readonly float[,] trailDistance;
    private readonly float[,] trailHeight;
    private readonly float fieldHalf;

    /// <summary>Rayon au-delà duquel il n'y a plus que la muraille du bout du monde.</summary>
    public float OuterRadius => limitRadius + 50f;

    public WorldMap(int seed, float villageRadius, List<DungeonSite> sites)
    {
        this.seed = seed;
        this.villageRadius = villageRadius;
        this.sites = sites;
        limitRadius = sites.Max(s => Flat(s.position).magnitude) + 40f;

        // Décalages modestes : une graine multipliée jusqu'à 800 000 faisait perdre au bruit toute précision.
        var random = new System.Random(seed);
        for (int i = 0; i < noiseOffsets.Length; i++)
            noiseOffsets[i] = new Vector2(1000f + (float)random.NextDouble() * 1000f, 1000f + (float)random.NextDouble() * 1000f);

        fieldHalf = OuterRadius + 20f;
        int cells = Mathf.CeilToInt(fieldHalf * 2f / FieldStep) + 2;
        trailDistance = new float[cells, cells];
        trailHeight = new float[cells, cells];

        TraceMainTrails(random);
        PlaceCamps(random);
        PaintTrails();
        PlaceSouvenirs();
        PlaceTrials();
        PlaceMarkers();
    }

    // ---------------------------------------------------------------- Lecture

    public Sample At(float x, float z)
    {
        var s = new Sample { radius = Mathf.Sqrt(x * x + z * z) };

        // Frontières sinueuses, sauf au bord du village où les quatre biomes se rejoignent.
        float bend = 22f * Mathf.SmoothStep(0f, 1f, (s.radius - villageRadius - 5f) / 60f);
        float bx = x + (Noise(3, x, z, 0.014f) - 0.5f) * 2f * bend;
        float bz = z + (Noise(4, x, z, 0.014f) - 0.5f) * 2f * bend;
        s.biome = bx < 0f ? (bz < 0f ? Water : Air) : (bz < 0f ? Fire : Earth);
        s.border = Mathf.Min(Mathf.Abs(bx), Mathf.Abs(bz));

        float h = Relief(s.biome, x, z, s.radius);
        h = Mathf.Max(h, Walls(x, z, s.border, s.radius));

        ReadTrail(x, z, out s.trail, out float path);
        h = Mathf.Lerp(path, h, Mathf.SmoothStep(0f, 1f, (s.trail - TrailHalfWidth) / (TrailShoulder - TrailHalfWidth)));

        s.camp = float.MaxValue;
        foreach (Camp camp in camps)
        {
            float d = Distance(x, z, camp.position);
            s.camp = Mathf.Min(s.camp, d);
            if (d < CampRadius + 8f)
                h = Mathf.Lerp(camp.position.y, h, Mathf.SmoothStep(0f, 1f, (d - CampRadius) / 8f));
        }

        s.trial = float.MaxValue;
        foreach (Trial trial in trials)
        {
            float d = Distance(x, z, trial.position);
            s.trial = Mathf.Min(s.trial, d);
            if (d < TrialRadius + 6f)
                h = Mathf.Lerp(trial.position.y, h, Mathf.SmoothStep(0f, 1f, (d - TrialRadius) / 6f));
        }

        s.site = float.MaxValue;
        foreach (DungeonSite site in sites)
        {
            float d = Distance(x, z, site.position);
            s.site = Mathf.Min(s.site, d);
            if (d < SiteRadius + 20f)
                h = Mathf.Lerp(SiteHeight(site.biome), h, Mathf.SmoothStep(0f, 1f, (d - SiteRadius) / 20f));
        }

        // Raccord avec le sol du village.
        s.height = Mathf.Lerp(-0.33f, h, Mathf.SmoothStep(0f, 1f, (s.radius - villageRadius + 1f) / 15f));
        return s;
    }

    public static float SiteHeight(BiomeProfile.BiomeType biome)
    {
        switch (biome)
        {
            case BiomeProfile.BiomeType.Air: return 13f;
            case BiomeProfile.BiomeType.Water: return 2.2f;
            case BiomeProfile.BiomeType.Fire: return 1.5f;
            default: return 0.8f;
        }
    }

    /// <summary>Bruit de 0 à 1. Chaque couche a son propre décalage.</summary>
    public float Noise(int layer, float x, float z, float frequency)
    {
        Vector2 o = noiseOffsets[layer];
        return Mathf.Clamp01(Mathf.PerlinNoise(x * frequency + o.x, z * frequency + o.y));
    }

    /// <summary>Tirage reproductible, propre à une case du monde.</summary>
    public System.Random RandomFor(int x, int z, int purpose = 0) => new System.Random(Hash(x, z, purpose));

    // ---------------------------------------------------------------- Relief

    private float Fractal(int layer, float x, float z, float frequency)
    {
        return Noise(layer, x, z, frequency) * 0.6f
            + Noise(layer + 1, x, z, frequency * 2.3f) * 0.28f
            + Noise(layer + 2, x, z, frequency * 5.1f) * 0.12f;
    }

    private float Relief(int biome, float x, float z, float radius)
    {
        switch (biome)
        {
            case Water: return Islands(x, z);
            case Fire: return Volcano(x, z);
            case Earth: return Maze(x, z);
            default: return Plateaus(x, z, radius);
        }
    }

    /// <summary>Archipel : des plages en pente douce vers des collines.</summary>
    private float Islands(float x, float z)
    {
        float land = Fractal(5, x, z, 0.022f);
        float shore = Mathf.SmoothStep(0f, 1f, (land - 0.42f) / 0.12f);
        return Mathf.Lerp(-8f, 1.6f + Mathf.Max(0f, land - 0.54f) * 26f, shore);
    }

    /// <summary>Crêtes de roche brûlée et lacs de lave au fond des creux.</summary>
    private float Volcano(float x, float z)
    {
        float ridge = 1f - Mathf.Abs(Fractal(5, x, z, 0.02f) * 2f - 1f);
        float ground = 1f + ridge * ridge * ridge * 9f + Noise(8, x, z, 0.12f) * 1.2f;
        float lake = Mathf.SmoothStep(0f, 1f, (0.36f - Noise(9, x, z, 0.028f)) / 0.08f);
        return Mathf.Lerp(ground, -6f, lake);
    }

    /// <summary>
    /// Labyrinthe de haies de terre. Chaque case s'ouvre toujours vers le village (d'un côté au moins),
    /// donc aucune ne peut être fermée, sans avoir à garder le labyrinthe en mémoire.
    /// </summary>
    private float Maze(float x, float z)
    {
        const float cell = 16f, thickness = 4.5f;
        float mx = x + (Noise(5, x, z, 0.05f) - 0.5f) * 9f;
        float mz = z + (Noise(6, x, z, 0.05f) - 0.5f) * 9f;
        int cx = Mathf.FloorToInt(mx / cell), cz = Mathf.FloorToInt(mz / cell);
        float lx = mx - cx * cell, lz = mz - cz * cell;

        float floor = Noise(7, x, z, 0.15f) * 0.9f;
        bool nearX = lx < thickness, nearZ = lz < thickness;
        if (!nearX && !nearZ)
            return floor;

        int draw = (Hash(cx, cz, 1) & 0x7fffffff) % 100;
        bool openX = draw < 60, openZ = draw >= 35;
        if (cx <= 2) openZ = true;  // contre la frontière, on longe la muraille
        if (cz <= 2) openX = true;
        bool wall = nearX && nearZ || nearX && !openX || nearZ && !openZ;
        return wall ? 10f + Noise(8, x, z, 0.2f) * 3f : floor;
    }

    /// <summary>Plateaux suspendus au-dessus du vide, atteints par une longue rampe depuis le village.</summary>
    private float Plateaus(float x, float z, float radius)
    {
        float climb = Mathf.SmoothStep(0f, 1f, (radius - villageRadius - 5f) / 45f);
        float top = 13f + (Fractal(8, x, z, 0.02f) - 0.5f) * 12f;
        float solid = Fractal(5, x, z, 0.03f) + (1f - climb) * 0.5f;
        return solid > 0.47f ? top * climb : VoidFloor;
    }

    private float Walls(float x, float z, float border, float radius)
    {
        float rock = 0.65f + 0.35f * Noise(10, x, z, 0.09f);
        float height = -100f;
        if (border < WallHalfWidth)
        {
            // Une falaise, pas une colline : sur une pente douce, le relief laissait toujours un passage en biais.
            float cliff = Mathf.Clamp01((WallHalfWidth - border) / 4.5f);
            float rise = Mathf.SmoothStep(0f, 1f, (radius - villageRadius - 5f) / 12f);
            height = (cliff * 30f + (1f - border / WallHalfWidth) * 8f) * rock * rise;
        }
        if (radius > limitRadius)
            height = Mathf.Max(height, Mathf.Min((radius - limitRadius) * 9f, 54f) * rock + 2f);
        return height;
    }

    // ---------------------------------------------------------------- Sentiers

    private void TraceMainTrails(System.Random random)
    {
        // Du village au premier donjon de chaque biome, puis du premier au second.
        var nearest = new Dictionary<BiomeProfile.BiomeType, DungeonSite>();
        foreach (var group in sites.GroupBy(s => s.biome))
        {
            float turn = Range(random, -0.22f, 0.22f);
            Vector3 from = Vector3.zero;
            foreach (DungeonSite site in group.OrderBy(s => Flat(s.position).sqrMagnitude))
            {
                Vector3 to = Ground(site.position, SiteHeight(site.biome));
                if (from == Vector3.zero)
                {
                    nearest[site.biome] = site;
                    from = Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f) * Flat3(site.position).normalized * (villageRadius + 2f);
                }
                trails.Add(Trail(random, from, to));
                from = to;
            }
        }

        // Une boucle relie les quatre biomes par des cols percés dans les murailles.
        var loop = nearest.Values.OrderBy(s => Mathf.Atan2(s.position.z, s.position.x)).ToList();
        for (int i = 0; i < loop.Count && loop.Count > 2; i++)
            trails.Add(Arc(random, loop[i], loop[(i + 1) % loop.Count]));
    }

    private List<Vector3> Trail(System.Random random, Vector3 from, Vector3 to)
    {
        Vector3 along = Flat3(to - from);
        float length = along.magnitude;
        Vector3 side = Vector3.Cross(Vector3.up, along / length) * Mathf.Min(length * 0.13f, 18f);
        float a = Range(random, -1f, 1f), b = Range(random, -0.8f, 0.8f), c = Range(random, -0.4f, 0.4f);

        var points = new List<Vector3>();
        int steps = Mathf.Max(2, Mathf.CeilToInt(length * 1.15f));
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            points.Add(Vector3.Lerp(from, to, t) + side
                * (a * Mathf.Sin(Mathf.PI * t) + b * Mathf.Sin(2f * Mathf.PI * t) + c * Mathf.Sin(3f * Mathf.PI * t)));
        }
        return Level(points, from.y, to.y);
    }

    private List<Vector3> Arc(System.Random random, DungeonSite from, DungeonSite to)
    {
        float r0 = Flat(from.position).magnitude, r1 = Flat(to.position).magnitude;
        float a0 = Mathf.Atan2(from.position.z, from.position.x);
        float turn = Mathf.Repeat(Mathf.Atan2(to.position.z, to.position.x) - a0, 2f * Mathf.PI);
        float a = Range(random, -14f, 22f), b = Range(random, -14f, 14f);

        var points = new List<Vector3>();
        int steps = Mathf.CeilToInt(turn * Mathf.Max(r0, r1) * 1.15f);
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float r = Mathf.Lerp(r0, r1, t) + a * Mathf.Sin(Mathf.PI * t) + b * Mathf.Sin(2f * Mathf.PI * t);
            points.Add(new Vector3(Mathf.Cos(a0 + turn * t) * r, 0f, Mathf.Sin(a0 + turn * t) * r));
        }
        return Level(points, SiteHeight(from.biome), SiteHeight(to.biome));
    }

    /// <summary>Donne au sentier l'altitude du biome traversé, sans jamais dépasser une pente facile à marcher.</summary>
    private List<Vector3> Level(List<Vector3> points, float start, float end)
    {
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 p = points[i];
            p.y = TrailLevel(p.x, p.z);
            points[i] = p;
        }
        Pin(points, 0, start);
        for (int i = 1; i < points.Count; i++)
            Ease(points, i, i - 1);
        Pin(points, points.Count - 1, end);
        for (int i = points.Count - 2; i >= 0; i--)
            Ease(points, i, i + 1);
        return points;
    }

    private static void Pin(List<Vector3> points, int i, float height) =>
        points[i] = new Vector3(points[i].x, height, points[i].z);

    private static void Ease(List<Vector3> points, int i, int from)
    {
        float reach = Flat3(points[i] - points[from]).magnitude * TrailMaxSlope;
        Pin(points, i, Mathf.Clamp(points[i].y, points[from].y - reach, points[from].y + reach));
    }

    private float TrailLevel(float x, float z)
    {
        float bump = Noise(11, x, z, 0.04f) * 1.4f;
        if (x < 0f && z >= 0f)
            return (13f + bump) * Mathf.SmoothStep(0f, 1f, (Mathf.Sqrt(x * x + z * z) - villageRadius - 5f) / 45f);
        return bump + (z < 0f ? 1.2f : 0.3f);
    }

    private void PlaceCamps(System.Random random)
    {
        const int perBiome = 3;
        var main = trails.SelectMany(t => t).ToList();
        for (int biome = 0; biome < 4; biome++)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 150 && placed < perBiome; attempt++)
            {
                float angle = Range(random, 0f, Mathf.PI * 0.5f), r = Range(random, villageRadius + 50f, limitRadius - 25f);
                float sx = biome == Water || biome == Air ? -1f : 1f, sz = biome == Water || biome == Fire ? -1f : 1f;
                var p = new Vector3(Mathf.Cos(angle) * r * sx, 0f, Mathf.Sin(angle) * r * sz);
                if (Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.z)) < WallHalfWidth + 38f
                    || sites.Any(s => Distance(p.x, p.z, s.position) < SiteRadius + 32f)
                    || camps.Any(c => Distance(p.x, p.z, c.position) < 50f))
                    continue;

                Vector3 join = main.OrderBy(q => Flat3(q - p).sqrMagnitude).First();
                float detour = Flat3(join - p).magnitude;
                if (detour < 26f || detour > 70f)
                    continue;

                p.y = join.y + Mathf.Clamp(TrailLevel(p.x, p.z) - join.y, -detour * 0.2f, detour * 0.2f);
                trails.Add(Trail(random, join, p));
                camps.Add(new Camp { position = p, biome = biome });
                placed++;
            }
        }
    }

    /// <summary>Reporte les sentiers sur une grille, pour lire distance et altitude sans parcourir chaque point.</summary>
    private void PaintTrails()
    {
        int cells = trailDistance.GetLength(0);
        var weights = new float[cells, cells];
        for (int x = 0; x < cells; x++)
            for (int z = 0; z < cells; z++)
                trailDistance[x, z] = TrailReach;

        int reach = Mathf.CeilToInt(TrailReach / FieldStep);
        foreach (Vector3 p in trails.SelectMany(t => t))
        {
            int px = Mathf.RoundToInt((p.x + fieldHalf) / FieldStep), pz = Mathf.RoundToInt((p.z + fieldHalf) / FieldStep);
            for (int x = Mathf.Max(0, px - reach); x <= Mathf.Min(cells - 1, px + reach); x++)
            {
                for (int z = Mathf.Max(0, pz - reach); z <= Mathf.Min(cells - 1, pz + reach); z++)
                {
                    float dx = x * FieldStep - fieldHalf - p.x, dz = z * FieldStep - fieldHalf - p.z;
                    float squared = dx * dx + dz * dz;
                    trailDistance[x, z] = Mathf.Min(trailDistance[x, z], Mathf.Sqrt(squared));
                    // Le plus proche l'emporte, mais deux sentiers qui se rejoignent se fondent sans marche.
                    float weight = 1f / ((squared + 0.5f) * (squared + 0.5f));
                    weights[x, z] += weight;
                    trailHeight[x, z] += p.y * weight;
                }
            }
        }
        for (int x = 0; x < cells; x++)
            for (int z = 0; z < cells; z++)
                if (weights[x, z] > 0f)
                    trailHeight[x, z] /= weights[x, z];
    }

    private void ReadTrail(float x, float z, out float distance, out float height)
    {
        float fx = (x + fieldHalf) / FieldStep, fz = (z + fieldHalf) / FieldStep;
        int ix = Mathf.FloorToInt(fx), iz = Mathf.FloorToInt(fz), last = trailDistance.GetLength(0) - 1;
        distance = TrailReach;
        height = 0f;
        if (ix < 0 || iz < 0 || ix >= last || iz >= last)
            return;
        distance = Bilinear(trailDistance, ix, iz, fx - ix, fz - iz);
        height = Bilinear(trailHeight, ix, iz, fx - ix, fz - iz);
    }

    private void PlaceMarkers()
    {
        const int spacing = 34;
        foreach (List<Vector3> trail in trails)
        {
            for (int i = spacing / 2, n = 0; i < trail.Count - 8; i += spacing, n++)
            {
                Vector3 along = Flat3(trail[i + 1] - trail[i]).normalized;
                Vector3 p = trail[i] + Vector3.Cross(Vector3.up, along) * (n % 2 == 0 ? 3.6f : -3.6f);
                Sample s = At(p.x, p.z);
                if (s.site < SiteRadius || s.camp < CampRadius || s.trial < TrialRadius + 1f || s.radius < villageRadius + 6f)
                    continue;
                p.y = s.height;
                markers.Add(new Marker { position = p, angle = Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg });
            }
        }
    }

    /// <summary>Trois par terre, à quelques pas d'un sentier d'où l'on peut marcher tout droit jusqu'à eux.</summary>
    private void PlaceSouvenirs()
    {
        System.Random random = RandomFor(0, 0, 5);
        List<Vector3> main = trails.SelectMany(t => t.Zip(t.Skip(1), (a, b) => a)).ToList();
        for (int biome = 0; biome < 4; biome++)
        {
            int placed = 0;
            // Bien répartis d'abord ; si la terre est trop accidentée, on accepte de les rapprocher.
            for (int attempt = 0; attempt < 4000 && placed < SouvenirsPerLand; attempt++)
            {
                int i = random.Next(main.Count - 1);
                Vector3 from = main[i], along = Flat3(main[i + 1] - from).normalized;
                float side = random.Next(2) == 0 ? 1f : -1f, distance = Range(random, 8f, 14f), spacing = Mathf.Lerp(60f, 12f, attempt / 3000f);
                Vector3 step = Vector3.Cross(Vector3.up, along) * side, p = from + step * distance;
                if (biome != At(p.x, p.z).biome || !CanHoldSouvenir(from, step, distance)
                    || souvenirs.Any(s => Distance(p.x, p.z, s.position) < spacing))
                    continue;

                p.y = At(p.x, p.z).height;
                souvenirs.Add(new Souvenir
                {
                    position = p, biome = biome, rank = placed++,
                    angle = Mathf.Atan2(-step.x, -step.z) * Mathf.Rad2Deg + Range(random, -35f, 35f)
                });
            }
        }
    }

    /// <summary>
    /// Deux par terre. Le sol y est aplani à la hauteur du sentier tout proche, donc on y entre toujours à pied ;
    /// elles restent à l'écart de tout ce qui était déjà placé, qui ne bouge pas.
    /// </summary>
    private void PlaceTrials()
    {
        System.Random random = RandomFor(0, 0, 6);
        List<Vector3> main = trails.SelectMany(t => t.Zip(t.Skip(1), (a, b) => a)).ToList();
        for (int biome = 0; biome < 4; biome++)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 6000 && placed < TrialsPerLand; attempt++)
            {
                int i = random.Next(main.Count - 1);
                Vector3 from = main[i], along = Flat3(main[i + 1] - from).normalized;
                Vector3 p = from + Vector3.Cross(Vector3.up, along) * (random.Next(2) == 0 ? TrialAside : -TrialAside);
                float spacing = Mathf.Lerp(70f, 30f, attempt / 4000f);
                Sample s = At(p.x, p.z);
                if (s.biome != biome || s.border < WallHalfWidth + TrialRadius + 2f || s.site < SiteRadius + 18f || s.camp < CampRadius + 17f
                    || s.trail < TrialAside - 1.5f || s.radius < villageRadius + 28f || s.radius > limitRadius - 14f
                    || trials.Any(t => Distance(p.x, p.z, t.position) < spacing) || souvenirs.Any(o => Distance(p.x, p.z, o.position) < 18f))
                    continue;
                p.y = from.y;
                trials.Add(new Trial { position = p, biome = biome, kind = placed++ });
            }
        }
    }

    private bool CanHoldSouvenir(Vector3 from, Vector3 step, float distance)
    {
        Vector3 p = from + step * distance;
        Sample end = At(p.x, p.z);
        if (end.trail < 7f || end.border < WallHalfWidth + 3f || end.site < SiteRadius + 8f || end.camp < CampRadius + 8f
            || end.radius < villageRadius + 18f || end.radius > limitRadius - 8f)
            return false;

        // Un sol assez plat pour poser un meuble…
        for (int i = 0; i < 8; i++)
        {
            float h = At(p.x + Mathf.Cos(i * Mathf.PI / 4f) * 2f, p.z + Mathf.Sin(i * Mathf.PI / 4f) * 2f).height;
            if (Mathf.Abs(h - end.height) > 0.8f)
                return false;
        }
        // … et un accès sans falaise, ni eau, ni lave, ni vide.
        float last = At(from.x, from.z).height;
        for (float d = 1f; d <= distance; d++)
        {
            float h = At(from.x + step.x * d, from.z + step.z * d).height;
            if (h < DryLevel + 0.5f || Mathf.Abs(h - last) > 0.6f)
                return false;
            last = h;
        }
        return true;
    }

    // ---------------------------------------------------------------- Outils

    private int Hash(int x, int z, int purpose)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u + (uint)x * 668265263u + (uint)z * 2246822519u + (uint)purpose * 3266489917u;
            h = (h ^ (h >> 15)) * 2246822519u;
            h = (h ^ (h >> 13)) * 3266489917u;
            return (int)(h ^ (h >> 16));
        }
    }

    private static float Bilinear(float[,] f, int x, int z, float tx, float tz) => Mathf.Lerp(
        Mathf.Lerp(f[x, z], f[x + 1, z], tx), Mathf.Lerp(f[x, z + 1], f[x + 1, z + 1], tx), tz);

    private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
    private static Vector3 Flat3(Vector3 v) => new Vector3(v.x, 0f, v.z);
    private static Vector3 Ground(Vector3 v, float height) => new Vector3(v.x, height, v.z);

    private static float Distance(float x, float z, Vector3 p)
    {
        float dx = x - p.x, dz = z - p.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
}
