using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ce que le héros sait du monde : il dessine la carte en avançant. Le fond est peint une fois, quelques lignes par image,
/// et ce qui n'a pas été vu reste du parchemin vierge.
/// </summary>
public class WorldAtlas : MonoBehaviour
{
    public const int Size = 256;

    /// <summary>Le monde est découpé en cases, découvertes une à une.</summary>
    private const int Cells = 32;
    private const float Sight = 50f;
    private const int RowsPerFrame = 2;

    private static readonly Color[] Lands =
    {
        new Color(0.85f, 0.77f, 0.5f), new Color(0.66f, 0.44f, 0.34f), new Color(0.6f, 0.66f, 0.36f), new Color(0.74f, 0.69f, 0.82f)
    };
    private static readonly Color[] Depths =
    {
        new Color(0.42f, 0.62f, 0.7f), new Color(0.85f, 0.4f, 0.2f), new Color(0.42f, 0.62f, 0.7f), new Color(0.5f, 0.49f, 0.6f)
    };
    private static readonly Color Rock = new Color(0.4f, 0.31f, 0.24f), Path = new Color(0.97f, 0.91f, 0.74f), Village = new Color(0.9f, 0.76f, 0.54f);

    public static WorldAtlas Instance { get; private set; }

    public WorldMap Map { get; private set; }

    /// <summary>Distance du centre au bord de la carte : un peu au-delà des falaises.</summary>
    public float Reach => Map.limitRadius + 10f;

    private ChunkManager world;
    private readonly Color[] ground = new Color[Size * Size];
    private readonly bool[] seen = new bool[Cells * Cells];
    private Texture2D sheet;
    private PlayerInput input;
    private int row;
    private float nextLook;

    /// <summary>Recommence la carte pour le monde qui vient d'être créé.</summary>
    public static void Follow(ChunkManager world)
    {
        if (!world.TryGetComponent(out WorldAtlas atlas))
            atlas = world.gameObject.AddComponent<WorldAtlas>();
        Instance = atlas;
        atlas.world = world;
        atlas.Map = world.Map;
        atlas.row = 0;
        string known = GameProgress.Data.seenLands ?? "";
        for (int i = 0; i < atlas.seen.Length; i++)
            atlas.seen[i] = i < known.Length && known[i] == '1';
        atlas.Discover(Vector3.zero, world.villageRadius);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (sheet != null)
            Destroy(sheet);
    }

    private void Update()
    {
        for (int i = 0; i < RowsPerFrame && row < Size; i++)
            PaintRow(row++);
        if (world.player == null || Time.timeScale == 0f)
            return;
        if (Time.time >= nextLook)
        {
            nextLook = Time.time + 0.5f;
            Discover(world.player.position, Sight);
        }
        if (input == null)
            input = GameInput.FindPlayerInput();
        if (GameInput.MapPressed && !ScreenFader.IsFading && input != null && input.currentActionMap != null && input.currentActionMap.name == "Player")
            WorldMapScreen.Open();
    }

    // ---------------------------------------------------------------- Découverte

    private float CellSize => Reach * 2f / Cells;

    private Vector3 CenterOf(int x, int z) => new Vector3((x + 0.5f) * CellSize - Reach, 0f, (z + 0.5f) * CellSize - Reach);

    private void Discover(Vector3 from, float reach)
    {
        bool changed = false;
        for (int z = 0; z < Cells; z++)
        {
            for (int x = 0; x < Cells; x++)
            {
                Vector3 way = CenterOf(x, z) - from;
                way.y = 0f;
                if (seen[z * Cells + x] || way.magnitude > reach + CellSize * 0.3f)
                    continue;
                seen[z * Cells + x] = changed = true;
            }
        }
        if (changed)
            GameProgress.Data.seenLands = new string(seen.Select(s => s ? '1' : '0').ToArray());
    }

    public bool Knows(Vector3 place)
    {
        int x = Mathf.FloorToInt((place.x + Reach) / CellSize), z = Mathf.FloorToInt((place.z + Reach) / CellSize);
        return x >= 0 && z >= 0 && x < Cells && z < Cells && seen[z * Cells + x];
    }

    // ---------------------------------------------------------------- Dessin

    private void PaintRow(int z)
    {
        float step = Reach * 2f / Size;
        float before = 0f;
        for (int x = 0; x < Size; x++)
        {
            float wx = (x + 0.5f) * step - Reach, wz = (z + 0.5f) * step - Reach;
            Color color = Color.clear;
            if (wx * wx + wz * wz < Reach * Reach)
            {
                WorldMap.Sample s = Map.At(wx, wz);
                color = ColorOf(s) * (1f + Mathf.Clamp((s.height - before) * 0.05f, -0.16f, 0.16f));
                color.a = Mathf.Clamp01((Reach - s.radius) / 14f);
                before = s.height;
            }
            ground[z * Size + x] = color;
        }
    }

    private Color ColorOf(WorldMap.Sample s)
    {
        if (s.radius < Map.villageRadius)
            return s.radius > Map.villageRadius - 3f ? Rock : Village;
        if (s.trail < 2.6f && s.radius < Map.limitRadius)
            return Path;
        if (s.height < WorldMap.LiquidLevel)
            return Depths[s.biome];
        Color land = Lands[s.biome];
        if (s.border < 12f && s.height > 6f || s.radius > Map.limitRadius)
            return Rock;
        // Les haies du labyrinthe et les hauteurs ressortent en plus sombre.
        return Color.Lerp(land, Rock, Mathf.Clamp01((s.height - (s.biome == 3 ? 14f : 4f)) / 14f) * 0.75f);
    }

    /// <summary>La carte telle qu'elle est connue maintenant.</summary>
    public Texture2D Draw()
    {
        while (row < Size)
            PaintRow(row++);
        if (sheet == null)
            sheet = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Carte" };
        var pixels = new Color[ground.Length];
        for (int z = 0; z < Size; z++)
        {
            for (int x = 0; x < Size; x++)
            {
                Color color = ground[z * Size + x];
                // Un bord d'encre irrégulier entre le connu et le parchemin nu.
                float known = Clarity(x, z) + (Mathf.PerlinNoise(x * 0.09f, z * 0.09f) - 0.5f) * 0.35f;
                color = Color.Lerp(Rock, color, Mathf.Clamp01((known - 0.42f) * 6f) * 0.7f + 0.3f);
                color.a = ground[z * Size + x].a * Mathf.Clamp01((known - 0.35f) * 7f);
                pixels[z * Size + x] = color;
            }
        }
        sheet.SetPixels(pixels);
        sheet.Apply();
        return sheet;
    }

    private float Clarity(int px, int pz)
    {
        float fx = (px + 0.5f) * Cells / Size - 0.5f, fz = (pz + 0.5f) * Cells / Size - 0.5f;
        int x = Mathf.FloorToInt(fx), z = Mathf.FloorToInt(fz);
        return Mathf.Lerp(Mathf.Lerp(Lit(x, z), Lit(x + 1, z), fx - x), Mathf.Lerp(Lit(x, z + 1), Lit(x + 1, z + 1), fx - x), fz - z);
    }

    private float Lit(int x, int z) => seen[Mathf.Clamp(z, 0, Cells - 1) * Cells + Mathf.Clamp(x, 0, Cells - 1)] ? 1f : 0f;
}
