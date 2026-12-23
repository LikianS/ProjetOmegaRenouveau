using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Complète les barres de vie et d'endurance : chiffres, or, succès, arme et compétence.</summary>
public class GameHud : MonoBehaviour
{
    private const float IntroTime = 5f;

    private PlayerStats stats;
    private PlayerController player;
    private Canvas canvas;
    private Canvas questCanvas;
    private TextMeshProUGUI health, stamina, gold, points, weapon, skill;
    private Image skillIcon, skillWait, objectivePanel;
    private TextMeshProUGUI objective;
    private string shownHero;
    private ChunkManager world;

    private void Start()
    {
        canvas = GetComponent<Canvas>();
        player = FindAnyObjectByType<PlayerController>();
        stats = FindAnyObjectByType<PlayerStats>();
        if (QuestManager.Instance != null)
            questCanvas = QuestManager.Instance.questNotificationPanel.GetComponentInParent<Canvas>(true);

        UITheme theme = UITheme.Get;
        health = AddNumber(new Vector2(275f, -50f));
        stamina = AddNumber(new Vector2(275f, -118f));
        Image purse = UIKit.Image(transform, "Purse", theme.panel, new Color(1f, 1f, 1f, 0.92f));
        UIKit.Place(purse, new Vector2(0f, 1f), new Vector2(235f, -187f), new Vector2(430f, 66f));
        gold = AddCounter(theme.chest, 62f);
        points = AddCounter(theme.scales, 262f);

        // Arme et compétence, en bas à droite.
        Image panel = UIKit.Image(transform, "Weapon", theme.panel, new Color(1f, 1f, 1f, 0.92f));
        UIKit.Place(panel, new Vector2(1f, 0f), new Vector2(-230f, 85f), new Vector2(420f, 130f));
        skillIcon = UIKit.Image(panel.transform, "SkillIcon", theme.sword, Color.white);
        UIKit.Place(skillIcon, new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(92f, 92f));
        skillWait = UIKit.Image(skillIcon.transform, "Wait", theme.disc, new Color(0f, 0f, 0f, 0.72f));
        UIKit.Stretch(skillWait);
        skillWait.type = Image.Type.Filled;
        skillWait.fillMethod = Image.FillMethod.Radial360;
        skillWait.fillOrigin = (int)Image.Origin360.Top;
        weapon = UIKit.Text(panel.transform, "WeaponName", "", 26f, UITheme.Cream, TextAlignmentOptions.Left);
        UIKit.Place(weapon, new Vector2(0f, 0.5f), new Vector2(270f, 26f), new Vector2(270f, 40f));
        skill = UIKit.Text(panel.transform, "SkillName", "", 24f, UITheme.Gold, TextAlignmentOptions.Left);
        UIKit.Place(skill, new Vector2(0f, 0.5f), new Vector2(270f, -20f), new Vector2(270f, 40f));

        world = FindAnyObjectByType<ChunkManager>();
        if (world != null)
        {
            gameObject.AddComponent<GoalMarker>().Watch(world, player.transform);
            StartCoroutine(AnnounceLands());
        }
        if (InDungeon())
            BuildObjective();
    }

    private static bool InDungeon()
    {
        var end = FindAnyObjectByType<SceneEndChecker>();
        return end != null && end.nextSceneNames != null && end.nextSceneNames.Any();
    }

    private TextMeshProUGUI AddNumber(Vector2 position)
    {
        TextMeshProUGUI label = UIKit.Text(transform, "Number", "", 24f, Color.white);
        label.fontStyle = FontStyles.Bold;
        UIKit.Place(label, new Vector2(0f, 1f), position, new Vector2(260f, 36f));
        return label;
    }

    private TextMeshProUGUI AddCounter(Sprite icon, float x)
    {
        Image image = UIKit.Image(transform, "Icon", icon, Color.white);
        UIKit.Place(image, new Vector2(0f, 1f), new Vector2(x, -187f), new Vector2(46f, 46f));
        TextMeshProUGUI label = UIKit.Text(transform, "Counter", "", 30f, UITheme.Gold, TextAlignmentOptions.Left);
        UIKit.Place(label, new Vector2(0f, 1f), new Vector2(x + 105f, -187f), new Vector2(140f, 44f));
        return label;
    }

    private void BuildObjective()
    {
        objectivePanel = UIKit.Image(transform, "Objective", UITheme.Get.panel, new Color(1f, 1f, 1f, 0.92f));
        UIKit.Place(objectivePanel, new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(980f, 66f));
        objective = UIKit.Text(objectivePanel.transform, "Text", "", 28f, UITheme.Cream);
        UIKit.Stretch(objective, 10f);
        StartCoroutine(WatchObjective());
    }

    /// <summary>Présente la salle, puis rappelle ce qu'il reste à faire pour en sortir.</summary>
    private IEnumerator WatchObjective()
    {
        string intro = Story.Introduce(SceneManager.GetActiveScene().name);
        if (intro != null)
        {
            objective.text = intro;
            yield return new WaitForSeconds(IntroTime);
        }

        var wait = new WaitForSeconds(0.25f);
        while (true)
        {
            RoomGoal goal = RoomGoal.Current;
            objective.text = goal != null ? goal.Objective : world != null ? "" : DescribeRemaining();
            objectivePanel.gameObject.SetActive(objective.text.Length > 0);
            yield return wait;
        }
    }

    /// <summary>Présente chaque terre quand le héros y entre.</summary>
    private IEnumerator AnnounceLands()
    {
        var wait = new WaitForSeconds(0.5f);
        Story.Land current = null;
        while (true)
        {
            yield return wait;
            if (world.Map == null || player == null)
                continue;
            Vector3 p = player.transform.position;
            WorldMap.Sample here = world.Map.At(p.x, p.z);
            if (here.radius < world.villageRadius + 20f)
            {
                current = null;
                continue;
            }
            // Pas d'annonce en longeant une frontière.
            Story.Land land = Story.Of(world.BiomeAt(here.biome).type);
            if (land == current || here.border < 8f)
                continue;
            current = land;
            if (!land.HeartAwake && Story.Guided != land)
            {
                GameProgress.Data.guidedLand = land.seal;
                QuestManager.Instance.UpdateQuestUI();
            }
            string state = land.HeartAwake ? "Son Cœur bat à nouveau" : land.SealBroken ? "Son Cœur attend, au loin" : "Son Cœur est scellé";
            QuestManager.Instance.ShowQuestNotification($"{land.title}\n{state}");
        }
    }

    private static string DescribeRemaining()
    {
        int enemies = FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None).Count(e => !e.IsDead)
            + FindObjectsByType<EnemyController>(FindObjectsSortMode.None).Count(e => !e.IsDead);
        int chests = GameObject.FindGameObjectsWithTag("Collectible").Length;
        if (enemies == 0)
            return chests == 0 ? "" : $"Coffres à ouvrir : {chests}";
        return chests == 0 ? $"Ennemis à vaincre : {enemies}" : $"Ennemis à vaincre : {enemies}     Coffres à ouvrir : {chests}";
    }

    private void Update()
    {
        // Rien derrière le menu principal ni les écrans plein cadre.
        bool visible = !GameFlow.VictoryOpen && !ShopManager.IsOpen && !HeroSelect.IsOpen && !SceneManager.GetSceneByName("MenuScene").isLoaded;
        canvas.enabled = visible;
        if (questCanvas != null)
            questCanvas.enabled = visible;
        if (!visible || stats == null || player == null)
            return;

        if (FinalWave.Running != null && objectivePanel == null)
            BuildObjective();

        Hero hero = Hero.Current;
        health.SetText("{0} / {1}", stats.CurrentHealth, stats.baseStats.maxHealth);
        stamina.SetText("{0} / {1}", Mathf.RoundToInt(stats.CurrentStamina), Mathf.RoundToInt(stats.baseStats.maxStamina));
        gold.SetText("{0}", stats.baseStats.gold);
        points.SetText("{0}", stats.baseStats.achievement);
        if (weapon.text != stats.equippedWeapon.weaponName)
            weapon.text = stats.equippedWeapon.weaponName;

        if (shownHero != hero.id)
        {
            shownHero = hero.id;
            skillIcon.sprite = hero.skill == Hero.Skill.Whirlwind ? UITheme.Get.sword
                : hero.skill == Hero.Skill.Volley ? UITheme.Get.arrow : UITheme.Get.disc;
            skillIcon.preserveAspect = true;
        }

        string label = $"{hero.skillName} <color=#B8AD99>[{GameInput.SkillLabel}]</color>";
        if (skill.text != label)
            skill.text = label;
        skillWait.fillAmount = player.SkillWait;
        bool ready = player.SkillWait <= 0f && stats.CurrentStamina >= hero.skillCost;
        Color color = hero.skill == Hero.Skill.FrostNova ? Effects.Frost : Color.white;
        skillIcon.color = ready ? color : Color.Lerp(color, Color.black, 0.5f);
    }
}
