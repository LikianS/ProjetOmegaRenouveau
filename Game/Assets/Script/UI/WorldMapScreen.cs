using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>La grande carte : ce que le héros a vu des quatre terres, où il est et où il va. Le temps s'arrête pendant qu'il la lit.</summary>
public class WorldMapScreen : MonoBehaviour
{
    private const float MapSize = 900f;

    private static WorldMapScreen instance;
    private static int closedFrame = -1;
    private static Sprite pointer;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui ferme ne doit pas agir sur la pause.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

    private WorldAtlas atlas;
    private RectTransform sheet;
    private Image goal;
    private int openedFrame;
    private bool paused;
    private PlayerInput input;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        closedFrame = -1;
    }

    public static void Open()
    {
        if (instance != null || WorldAtlas.Instance == null)
            return;
        instance = UIKit.Canvas("WorldMapScreen", 500).gameObject.AddComponent<WorldMapScreen>();
        instance.Build(WorldAtlas.Instance);
    }

    private void Build(WorldAtlas atlas)
    {
        this.atlas = atlas;
        openedFrame = Time.frameCount;
        // Depuis la pause, le temps est déjà arrêté : elle le relancera elle-même.
        paused = Time.timeScale == 0f;
        if (!paused)
        {
            Time.timeScale = 0f;
            input = GameInput.FindPlayerInput();
            if (input != null)
                input.SwitchCurrentActionMap("UI");
        }
        SoundManager.Instance?.PlayUIOpen();

        Image shade = UIKit.Image(transform, "Shade", null, new Color(0.03f, 0.03f, 0.05f, 0.82f));
        UIKit.Stretch(shade);
        UIKit.Clickable(shade, Close);
        Image panel = UIKit.Image(transform, "Sheet", UITheme.Get.panel, Color.white);
        UIKit.Place(panel, Vector2.one * 0.5f, Vector2.zero, new Vector2(1500f, 1030f));

        var map = new GameObject("Map", typeof(RectTransform)).AddComponent<RawImage>();
        map.transform.SetParent(panel.transform, false);
        map.texture = atlas.Draw();
        map.raycastTarget = false;
        sheet = UIKit.Place(map, new Vector2(0f, 0.5f), new Vector2(530f, 0f), Vector2.one * MapSize);

        NameLands();
        AddPlaces();
        AddLegend(panel);
    }

    /// <summary>Le nom d'une terre s'écrit dans son coin dès qu'on y a mis le pied.</summary>
    private void NameLands()
    {
        foreach (DungeonSite site in atlas.Map.sites.GroupBy(s => s.biome).Select(g => g.First()))
        {
            var corner = new Vector2(Mathf.Sign(site.position.x), Mathf.Sign(site.position.z));
            // Assez loin du village pour que ses abords, connus d'avance, ne comptent pas.
            float from = atlas.Map.villageRadius + 60f;
            bool visited = Enumerable.Range(0, 200).Select(i => new Vector3(corner.x * (i % 20) * 20f, 0f, corner.y * (i / 10) * 20f))
                .Any(p => p.x != 0f && p.z != 0f && p.magnitude > from && atlas.Knows(p));
            if (!visited)
                continue;
            Story.Land land = Story.Of(site.biome);
            TextMeshProUGUI name = UIKit.Text(sheet, "Land", land.title, 27f, Color.Lerp(land.color, UITheme.Ink, 0.62f));
            name.fontStyle = FontStyles.Italic;
            UIKit.Place(name, Vector2.one * 0.5f, corner * MapSize * 0.43f, new Vector2(260f, 40f));
        }
    }

    private void AddPlaces()
    {
        UITheme theme = UITheme.Get;
        TextMeshProUGUI home = UIKit.Text(sheet, "Village", "Le Refuge", 25f, UITheme.Ink);
        UIKit.Place(home, Vector2.one * 0.5f, new Vector2(0f, 34f), new Vector2(200f, 34f));

        foreach (WorldMap.Camp camp in atlas.Map.camps.Where(c => atlas.Knows(c.position)))
            Mark("Camp", camp.position, theme.chest, Color.white, 34f, Emptied(camp));
        for (int i = 0; i < atlas.Map.trials.Count; i++)
        {
            WorldMap.Trial trial = atlas.Map.trials[i];
            if (atlas.Knows(trial.position))
                Mark("Trial", trial.position, theme.gem, TrialColor, 28f, GameProgress.Data.trials.Contains(trial.biome + "/" + trial.kind));
        }
        if (Favors.ShowsSouvenirs)
            foreach (WorldMap.Souvenir lost in atlas.Map.souvenirs)
                if (!Souvenir.IsFound(lost.biome, lost.rank))
                    UIKit.Place(UIKit.Text(sheet, "Souvenir", "*", 58f, UITheme.RedInk), Vector2.one * 0.5f, Spot(lost.position) - Vector2.up * 12f, new Vector2(50f, 60f));

        Story.Land guided = Story.Welcomed ? Story.Guided : null;
        foreach (DungeonSite site in atlas.Map.sites)
        {
            Story.Land land = Story.Of(site.biome);
            bool heart = land.heart == site.id, done = heart ? land.HeartAwake : land.SealBroken;
            bool target = land == guided && heart == land.SealBroken;
            if (!atlas.Knows(site.position) && !target)
                continue;
            if (target)
            {
                goal = UIKit.Image(sheet, "Goal", theme.gem, land.color);
                UIKit.Place(goal, Vector2.one * 0.5f, Spot(site.position), Vector2.one * 74f);
            }
            Mark(heart ? "Heart" : "Seal", site.position, heart ? theme.heart : theme.gate, Color.white, 46f, done && !heart);
        }

        var hero = FindAnyObjectByType<PlayerController>();
        if (hero == null)
            return;
        Image me = UIKit.Image(sheet, "Hero", Pointer, UITheme.RedInk);
        UIKit.Place(me, Vector2.one * 0.5f, Spot(hero.transform.position), Vector2.one * 40f);
        me.transform.localRotation = Quaternion.Euler(0f, 0f, -hero.transform.eulerAngles.y);
    }

    private static readonly Color TrialColor = new Color(0.72f, 0.5f, 0.95f);

    private void Mark(string name, Vector3 place, Sprite icon, Color color, float size, bool done)
    {
        color.a = done ? 0.4f : 1f;
        Image mark = UIKit.Image(sheet, name, icon, color);
        mark.preserveAspect = true;
        UIKit.Place(mark, Vector2.one * 0.5f, Spot(place), Vector2.one * size);
    }

    private Vector2 Spot(Vector3 place) => new Vector2(place.x, place.z) / atlas.Reach * MapSize * 0.5f;

    /// <summary>Le coffre de ce camp a été ouvert : son emplacement figure dans l'identifiant enregistré.</summary>
    private static bool Emptied(WorldMap.Camp camp) => GameProgress.Data.collectedPickups.Any(id =>
    {
        string[] place = id.Substring(id.LastIndexOf('/') + 1).Split(',');
        return id.StartsWith("Design world/") && place.Length == 3
            && float.TryParse(place[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
            && float.TryParse(place[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float z)
            && new Vector2(x - camp.position.x, z - camp.position.z).magnitude < 10f;
    });

    private void AddLegend(Image panel)
    {
        UITheme theme = UITheme.Get;
        var side = new Vector2(1f, 1f);
        UIKit.Place(UIKit.Text(panel.transform, "Title", "Carte", 52f, UITheme.RedInk), side, new Vector2(-270f, -120f), new Vector2(400f, 70f));
        var rows = new[]
        {
            (Pointer, UITheme.RedInk, "Toi"),
            (theme.gate, Color.white, $"Sceaux  {Story.SealsBroken}/{Story.Lands.Length}"),
            (theme.heart, Color.white, $"Cœurs  {Story.HeartsAwake}/{Story.Lands.Length}"),
            (theme.gem, TrialColor, $"Épreuves  {GameProgress.Data.trials.Count}/{atlas.Map.trials.Count}"),
            (theme.chest, Color.white, $"Camps  {Mathf.Min(Favors.CampChests, atlas.Map.camps.Count)}/{atlas.Map.camps.Count}"),
            ((Sprite)null, UITheme.RedInk, $"Souvenirs  {GameProgress.Data.souvenirs.Count}/{Souvenir.Count}")
        };
        float y = -235f;
        foreach ((Sprite icon, Color color, string text) in rows)
        {
            if (icon != null)
            {
                Image image = UIKit.Image(panel.transform, "Icon", icon, color);
                image.preserveAspect = true;
                UIKit.Place(image, side, new Vector2(-425f, y), Vector2.one * 42f);
            }
            else
            {
                UIKit.Place(UIKit.Text(panel.transform, "Star", "*", 60f, color), side, new Vector2(-425f, y - 13f), new Vector2(50f, 60f));
            }
            UIKit.Place(UIKit.Text(panel.transform, "Label", text, 30f, UITheme.Ink, TextAlignmentOptions.Left), side, new Vector2(-245f, y), new Vector2(290f, 44f));
            y -= 66f;
        }
        UIKit.Place(UIKit.Text(panel.transform, "Help", $"{GameInput.MapLabel} ou {GameInput.CancelLabel} : fermer", 24f, UITheme.PaleInk),
            new Vector2(1f, 0f), new Vector2(-270f, 105f), new Vector2(420f, 40f));
    }

    /// <summary>Une pointe tournée vers le haut.</summary>
    private static Sprite Pointer
    {
        get
        {
            if (pointer != null)
                return pointer;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float up = y / (size - 1f), aside = Mathf.Abs(x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float inside = Mathf.Min((1f - up) * 0.72f - aside, up - 0.28f * (1f - aside / 0.72f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(inside * 24f)));
                }
            }
            texture.Apply();
            pointer = Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f);
            pointer.hideFlags = HideFlags.HideAndDontSave;
            return pointer;
        }
    }

    private void Update()
    {
        if (goal != null)
            goal.rectTransform.localScale = Vector3.one * (1f + 0.14f * Mathf.Sin(Time.unscaledTime * 4f));
        if (Time.frameCount != openedFrame && (GameInput.CancelPressed || GameInput.SubmitPressed || GameInput.MapPressed))
            Close();
    }

    private void Close()
    {
        if (instance != this)
            return;
        SoundManager.Instance?.PlayUIClose();
        closedFrame = Time.frameCount;
        instance = null;
        if (!paused)
        {
            Time.timeScale = 1f;
            if (input != null)
                input.SwitchCurrentActionMap("Player");
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;
        // La scène change sans passer par Close : le temps ne doit pas rester arrêté.
        instance = null;
        if (!paused)
            Time.timeScale = 1f;
    }
}
