using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interface du Refuge : chaque information ne se montre que lorsqu'elle sert (coup reçu, course, or gagné, ennemi proche...).
/// La fiche du héros (Tab) les montre toutes.
/// </summary>
public class GameHud : MonoBehaviour
{
    private const float IntroTime = 5f, DangerDistance = 16f, BarsScale = 0.6f;

    private PlayerStats stats;
    private PlayerController player;
    private Canvas canvas;
    private Canvas questCanvas;
    private TextMeshProUGUI gold, points, weapon, skill;
    private Image skillIcon, skillWait, objectivePanel;
    private TextMeshProUGUI objective;
    private string shownHero;
    private ChunkManager world;
    private Reveal healthBar, staminaBar, purse, journal, arms, armsName;
    private int shownGold = -1, shownPoints = -1;
    private float shownHealth;
    private float nextLook;
    private bool introduced, danger;

    private void Start()
    {
        canvas = GetComponent<Canvas>();
        player = FindAnyObjectByType<PlayerController>();
        stats = FindAnyObjectByType<PlayerStats>();
        if (QuestManager.Instance != null)
            questCanvas = QuestManager.Instance.questNotificationPanel.GetComponentInParent<Canvas>(true);

        UITheme theme = UITheme.Get;
        var bars = GetComponent<HealthStaminaUI>();
        healthBar = Shrink(bars.healthSlider.gameObject, new Vector2(150f, -30f));
        staminaBar = Shrink(bars.staminaSlider.gameObject, new Vector2(150f, -66f));

        Image coins = UIKit.Image(transform, "Purse", UIKit.Round, UIKit.Shade);
        UIKit.Place(coins, new Vector2(0f, 1f), new Vector2(134f, -108f), new Vector2(228f, 38f));
        purse = Reveal.On(coins.gameObject);
        gold = AddCounter(coins, theme.chest, 26f);
        points = AddCounter(coins, theme.scales, 138f);

        // Compétence et son temps d'attente, en bas à droite ; le nom de l'arme seulement quand elle change.
        skillIcon = UIKit.Image(transform, "Skill", theme.sword, Color.white);
        UIKit.Place(skillIcon, new Vector2(1f, 0f), new Vector2(-62f, 82f), new Vector2(62f, 62f));
        arms = Reveal.On(skillIcon.gameObject);
        skillWait = UIKit.Image(skillIcon.transform, "Wait", theme.disc, new Color(0f, 0f, 0f, 0.72f));
        UIKit.Stretch(skillWait);
        skillWait.type = Image.Type.Filled;
        skillWait.fillMethod = Image.FillMethod.Radial360;
        skillWait.fillOrigin = (int)Image.Origin360.Top;
        Image key = UIKit.Image(skillIcon.transform, "Key", UIKit.Round, UIKit.Shade);
        UIKit.Place(key, new Vector2(0.5f, 0f), new Vector2(0f, -12f), Vector2.zero);
        skill = UIKit.Text(key.transform, "Text", "", 17f, UITheme.Gold);
        UIKit.Fit(key, 9, 2);
        Image name = UIKit.Image(transform, "WeaponName", UIKit.Round, UIKit.Shade);
        UIKit.Place(name, new Vector2(1f, 0f), new Vector2(-108f, 82f), Vector2.zero).pivot = new Vector2(1f, 0.5f);
        armsName = Reveal.On(name.gameObject);
        weapon = UIKit.Text(name.transform, "Text", "", 19f, UITheme.Cream, TextAlignmentOptions.Right);
        UIKit.Fit(name, 14, 7);

        // Minicarte plus petite.
        var map = (RectTransform)GetComponentInChildren<RawImage>(true).transform.parent;
        map.localScale = Vector3.one * 0.4f;
        map.anchoredPosition = new Vector2(-124f, -90f);
        map.gameObject.AddComponent<CanvasGroup>().alpha = 0.85f;

        if (QuestManager.Instance != null)
            LightenQuests(QuestManager.Instance);

        world = FindAnyObjectByType<ChunkManager>();
        if (world != null)
        {
            gameObject.AddComponent<GoalMarker>().Watch(world, player.transform);
            StartCoroutine(AnnounceLands());
            if (HomeLife.GiftToAnnounce)
                StartCoroutine(AnnounceGift());
        }
        if (InDungeon())
            BuildObjective();
    }

    private static bool InDungeon()
    {
        var end = FindAnyObjectByType<SceneEndChecker>();
        return end != null && end.nextSceneNames != null && end.nextSceneNames.Any();
    }

    private static Reveal Shrink(GameObject bar, Vector2 position)
    {
        var rect = (RectTransform)bar.transform;
        rect.localScale *= BarsScale;
        rect.anchoredPosition = position;
        return Reveal.On(bar);
    }

    private static TextMeshProUGUI AddCounter(Image plate, Sprite icon, float x)
    {
        Image image = UIKit.Image(plate.transform, "Icon", icon, Color.white);
        UIKit.Place(image, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(28f, 28f));
        TextMeshProUGUI label = UIKit.Text(plate.transform, "Counter", "", 20f, UITheme.Gold, TextAlignmentOptions.Left);
        UIKit.Place(label, new Vector2(0f, 0.5f), new Vector2(x + 54f, 0f), new Vector2(72f, 30f));
        return label;
    }

    /// <summary>Journal, annonces et récompenses : plus petits, sans cadre pour ceux qui ne font que passer.</summary>
    private void LightenQuests(QuestManager quests)
    {
        var list = (RectTransform)quests.questListContainer;
        list.pivot = new Vector2(0f, 1f);
        list.anchoredPosition = new Vector2(20f, -140f);
        list.localScale = Vector3.one * 0.75f;
        Soften(list.gameObject);
        journal = Reveal.On(list.gameObject);

        var notice = (RectTransform)quests.questNotificationPanel.transform;
        notice.localScale = Vector3.one * 0.7f;
        notice.anchoredPosition = new Vector2(0f, -120f);
        Soften(notice.gameObject);
        quests.rewardUI.transform.localScale = Vector3.one * 0.75f;
    }

    private static void Soften(GameObject panel)
    {
        var image = panel.GetComponent<Image>();
        image.sprite = UIKit.Round;
        image.type = Image.Type.Sliced;
        image.color = UIKit.Shade;
    }

    private void BuildObjective()
    {
        objectivePanel = UIKit.Image(transform, "Objective", UIKit.Round, UIKit.Shade);
        UIKit.Place(objectivePanel, new Vector2(0.5f, 1f), new Vector2(0f, -34f), Vector2.zero);
        objective = UIKit.Text(objectivePanel.transform, "Text", "", 21f, UITheme.Cream);
        UIKit.Fit(objectivePanel, 20, 8);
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
        bool inMenu = SceneManager.GetSceneByName("MenuScene").isLoaded;
        if (inMenu)
            introduced = false; // la présentation attend que le joueur regarde
        bool visible = !GameFlow.VictoryOpen && !ShopManager.IsOpen && !HeroSelect.IsOpen && !inMenu;
        canvas.enabled = visible;
        if (questCanvas != null)
            questCanvas.enabled = visible;
        if (!visible || stats == null || player == null)
            return;

        if (FinalWave.Running != null && objectivePanel == null)
            BuildObjective();

        Hero hero = Hero.Current;
        ShowWhatMatters();
        if (weapon.text != stats.equippedWeapon.weaponName)
        {
            weapon.text = stats.equippedWeapon.weaponName;
            armsName.Show(4f);
            arms.Show(4f);
        }

        if (shownHero != hero.id)
        {
            shownHero = hero.id;
            skillIcon.sprite = hero.skill == Hero.Skill.Whirlwind ? UITheme.Get.sword
                : hero.skill == Hero.Skill.Volley ? UITheme.Get.arrow : UITheme.Get.disc;
            skillIcon.preserveAspect = true;
        }

        string label = GameInput.SkillLabel;
        if (skill.text != label)
            skill.text = label;
        skillWait.fillAmount = player.SkillWait;
        bool ready = player.SkillWait <= 0f && stats.CurrentStamina >= hero.skillCost;
        Color color = hero.skill == Hero.Skill.FrostNova ? Effects.Frost : Color.white;
        skillIcon.color = ready ? color : Color.Lerp(color, Color.black, 0.5f);
    }

    private void ShowWhatMatters()
    {
        // En arrivant quelque part, tout se présente une fois ; ensuite, la fiche du héros le rappelle.
        bool all = PlayerStatsUIManager.IsOpen;
        if (!introduced || all)
        {
            float time = introduced ? 0.3f : IntroTime;
            foreach (Reveal part in new[] { healthBar, staminaBar, purse, journal, arms })
                if (part != null)
                    part.Show(time);
            introduced = true;
        }

        if (Time.time >= nextLook)
        {
            nextLook = Time.time + 0.3f;
            danger = EnemyNear();
        }
        if (danger)
        {
            healthBar.Show(3f);
            arms.Show(3f);
        }
        if (stats.CurrentHealth < stats.baseStats.maxHealth || stats.CurrentHealth != shownHealth)
            healthBar.Show(3f);
        shownHealth = stats.CurrentHealth;
        if (stats.CurrentStamina < stats.baseStats.maxStamina - 0.5f)
            staminaBar.Show(1f);
        if (player.SkillWait > 0f)
            arms.Show(1.5f);

        if (shownGold != stats.baseStats.gold || shownPoints != stats.baseStats.achievement)
        {
            shownGold = stats.baseStats.gold;
            shownPoints = stats.baseStats.achievement;
            gold.SetText("{0}", shownGold);
            points.SetText("{0}", shownPoints);
            purse.Show(4f);
        }
        if (journal != null && Time.unscaledTime - QuestManager.Instance.JournalChangedAt < 8f)
            journal.Show(0.3f);
    }

    private bool EnemyNear()
    {
        Vector3 here = player.transform.position;
        return FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None)
                .Any(e => !e.IsDead && Vector3.Distance(e.transform.position, here) < DangerDistance)
            || FindObjectsByType<EnemyController>(FindObjectsSortMode.None)
                .Any(e => !e.IsDead && Vector3.Distance(e.transform.position, here) < DangerDistance);
    }

    /// <summary>Le cadeau gagné en rangeant la maison se découvre au retour.</summary>
    private static IEnumerator AnnounceGift()
    {
        yield return new WaitForSeconds(7f);
        HomeLife.GiftToAnnounce = false;
        QuestManager.Instance.ShowQuestNotification($"Chez toi, tout est rangé\n+{HomeLife.TidyGold} or");
    }
}
