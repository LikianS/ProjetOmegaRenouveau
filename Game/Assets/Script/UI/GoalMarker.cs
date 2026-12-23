using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Le prochain but de l'aventure : Kael d'abord, puis un Sceau ou un Cœur.
/// Une seule barre le nomme, et une gemme de la même couleur flotte dans sa direction.
/// </summary>
public class GoalMarker : MonoBehaviour
{
    private const float HideDistance = 10f, HideNearKael = 3f;

    // Marges qui laissent libres les barres, la minicarte et les annonces.
    private const float SideMargin = 110f, TopMargin = 270f, BottomMargin = 230f, SidePanels = 620f;

    /// <summary>Position visée, ou null quand il n'y a plus rien à trouver.</summary>
    public Vector3? Target { get; private set; }

    private ChunkManager world;
    private Transform player;
    private Transform kael;
    private const float BarHeight = 78f;

    private Image bar, barGem, gem;
    private TextMeshProUGUI title, distance;
    private int shownMeters;
    private string shownGoal;
    private Camera eye;
    private bool towardsKael;

    public void Watch(ChunkManager world, Transform player)
    {
        this.world = world;
        this.player = player;
        NPC npc = FindObjectsByType<NPC>(FindObjectsSortMode.None).FirstOrDefault(Story.IsWelcomer);
        kael = npc != null ? npc.transform : null;
        UITheme theme = UITheme.Get;
        bar = UIKit.Image(transform, "GoalBar", theme.gemBar, Color.white);
        bar.pixelsPerUnitMultiplier = theme.gemBar.rect.height / BarHeight;
        UIKit.Place(bar, new Vector2(0f, 1f), new Vector2(26f, -62f), new Vector2(300f, BarHeight)).pivot = new Vector2(0f, 0.5f);
        barGem = UIKit.Image(bar.transform, "Gem", theme.gem, Color.white);
        UIKit.Place(barGem, new Vector2(0f, 0.5f), new Vector2(BarHeight * 0.535f, 0f), Vector2.one * BarHeight * 0.66f);
        title = UIKit.Text(bar.transform, "Text", "", 25f, UITheme.Cream, TextAlignmentOptions.Left);
        UIKit.Stretch(title).offsetMin = new Vector2(BarHeight * 1.12f, 0f);

        gem = UIKit.Image(transform, "Goal", theme.gem, Color.white);
        UIKit.Place(gem, Vector2.zero, Vector2.zero, Vector2.one * 38f);
        gem.transform.SetAsFirstSibling();
        Image tag = UIKit.Image(gem.transform, "Tag", theme.plank, Color.white);
        tag.pixelsPerUnitMultiplier = 1.8f;
        UIKit.Place(tag, new Vector2(0.5f, 0f), new Vector2(0f, -20f), Vector2.zero);
        distance = UIKit.Text(tag.transform, "Text", "", 20f, UITheme.Cream);
        UIKit.Fit(tag, 13, 5);
    }

    private void LateUpdate()
    {
        string goal = FindGoal();
        if (eye == null)
            eye = Camera.main;
        bool guided = Target != null && eye != null && player != null;
        bar.gameObject.SetActive(guided);
        gem.gameObject.SetActive(guided);
        if (!guided)
            return;

        Vector3 way = Target.Value - player.position;
        way.y = 0f;
        bool far = way.magnitude > (towardsKael ? HideNearKael : HideDistance);
        gem.gameObject.SetActive(far);
        gem.rectTransform.anchoredPosition = ScreenPlace(Target.Value);
        gem.color = barGem.color;

        int meters = far ? Mathf.Max(5, Mathf.RoundToInt(way.magnitude / 5f) * 5) : 0;
        if (goal == shownGoal && meters == shownMeters)
            return;
        shownGoal = goal;
        shownMeters = meters;
        distance.text = meters + " m";
        title.text = far ? $"{goal} · {meters} m" : goal;
        // La barre épouse son texte, pointe comprise.
        bar.rectTransform.sizeDelta = new Vector2(BarHeight * 1.12f + title.preferredWidth + BarHeight * 0.6f, BarHeight);
    }

    private string FindGoal()
    {
        Target = null;
        if (FinalWave.Running != null)
            return "";
        towardsKael = kael != null && (!Story.Welcomed || Story.WaveReady || Story.DoorReady);
        if (towardsKael)
        {
            Target = kael.position + Vector3.up * 2.2f;
            barGem.color = UITheme.Gold;
            return "Parle à " + Story.Welcomer;
        }

        Story.Land land = Story.Guided;
        if (land == null)
            return "";
        string dungeon = land.SealBroken ? land.heart : land.seal;
        DungeonSite site = world.Sites().First(s => s.id == dungeon);
        Target = new Vector3(site.position.x, WorldMap.SiteHeight(site.biome) + 7f, site.position.z);
        barGem.color = Color.Lerp(land.color, Color.white, 0.15f);
        return (land.SealBroken ? "Cœur " : "Sceau ") + land.of;
    }

    /// <summary>Position sur le HUD ; hors champ, le repère reste au bord, du côté où tourner.</summary>
    private Vector2 ScreenPlace(Vector3 target)
    {
        Vector2 size = ((RectTransform)transform).rect.size;
        Vector3 view = eye.WorldToViewportPoint(target);
        if (view.z < 0f)
        {
            view.x = view.x < 0.5f ? 1f : 0f;
            view.y = 0.35f;
        }
        float x = Mathf.Clamp(view.x * size.x, SideMargin, size.x - SideMargin);
        // Sur les côtés, il reste sous la liste des quêtes et la minicarte.
        float top = x < SidePanels || x > size.x - SidePanels ? size.y * 0.5f : size.y - TopMargin;
        return new Vector2(x, Mathf.Clamp(view.y * size.y, BottomMargin, top));
    }
}
