using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Repère à l'écran vers le prochain but de l'aventure : Kael d'abord, puis un Sceau ou un Cœur.</summary>
public class GoalMarker : MonoBehaviour
{
    private const float HideDistance = 10f, HideNearKael = 3f;

    // Marges qui laissent libres les barres, la minicarte et les annonces.
    private const float SideMargin = 170f, TopMargin = 270f, BottomMargin = 230f, SidePanels = 620f;

    /// <summary>Position visée, ou null quand il n'y a plus rien à trouver.</summary>
    public Vector3? Target { get; private set; }

    private ChunkManager world;
    private Transform player;
    private Transform kael;
    private Image plate, icon;
    private TextMeshProUGUI label;
    private Camera eye;
    private bool towardsKael;

    public void Watch(ChunkManager world, Transform player)
    {
        this.world = world;
        this.player = player;
        NPC npc = FindObjectsByType<NPC>(FindObjectsSortMode.None).FirstOrDefault(Story.IsWelcomer);
        kael = npc != null ? npc.transform : null;
        // Une étiquette encadrée, lisible sur le ciel comme sur la lave, avec une pastille à la couleur de la terre.
        plate = UIKit.Image(transform, "Goal", UITheme.Get.panel, new Color(1f, 1f, 1f, 0.92f));
        UIKit.Place(plate, Vector2.zero, Vector2.zero, new Vector2(300f, 84f));
        plate.transform.SetAsFirstSibling();
        icon = UIKit.Image(plate.transform, "Color", UITheme.Get.disc, Color.white);
        UIKit.Place(icon, new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector2(30f, 30f));
        label = UIKit.Text(plate.transform, "Text", "", 23f, UITheme.Cream);
        UIKit.Stretch(label, 8f);
    }

    private void LateUpdate()
    {
        string goal = FindGoal();
        if (eye == null)
            eye = Camera.main;
        if (Target == null || eye == null || player == null)
        {
            plate.gameObject.SetActive(false);
            return;
        }

        Vector3 way = Target.Value - player.position;
        way.y = 0f;
        plate.gameObject.SetActive(way.magnitude > (towardsKael ? HideNearKael : HideDistance));
        label.text = $"{goal}\n{Mathf.RoundToInt(way.magnitude / 5f) * 5} m";
        plate.rectTransform.anchoredPosition = ScreenPlace(Target.Value);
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
            icon.color = UITheme.Gold;
            return "Parle à " + Story.Welcomer;
        }

        Story.Land land = Story.Guided;
        if (land == null)
            return "";
        string dungeon = land.SealBroken ? land.heart : land.seal;
        DungeonSite site = world.Sites().First(s => s.id == dungeon);
        Target = new Vector3(site.position.x, WorldMap.SiteHeight(site.biome) + 7f, site.position.z);
        icon.color = Color.Lerp(land.color, Color.white, 0.3f);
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
