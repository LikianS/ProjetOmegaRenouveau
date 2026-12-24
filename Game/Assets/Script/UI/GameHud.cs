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
    private const float IntroTime = 5f, DangerDistance = 16f;

    private PlayerStats stats;
    private PlayerController player;
    private Canvas canvas;
    private Canvas questCanvas;
    private HealthStaminaUI bars;
    private Image health, stamina;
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
        bars = GetComponent<HealthStaminaUI>();
        // Sous la barre d'objectif, qui reste seule à l'écran quand tout va bien.
        healthBar = Carve(bars.healthSlider, new Vector2(26f, -142f), theme.heart, theme.healthFill, 290f, out health);
        staminaBar = Carve(bars.staminaSlider, new Vector2(26f, -210f), theme.bolt, theme.staminaFill, 220f, out stamina);

        Image coins = UIKit.Image(transform, "Purse", theme.plank, Color.white);
        UIKit.Place(coins, new Vector2(0f, 1f), new Vector2(156f, -274f), new Vector2(256f, 48f));
        purse = Reveal.On(coins.gameObject);
        gold = AddCounter(coins, theme.coin, 34f);
        points = AddCounter(coins, theme.scales, 154f);

        // Compétence et son temps d'attente, en bas à droite ; le nom de l'arme seulement quand elle change.
        Image badge = UIKit.Image(transform, "Skill", theme.round, Color.white);
        UIKit.Place(badge, new Vector2(1f, 0f), new Vector2(-86f, 98f), new Vector2(112f, 112f));
        arms = Reveal.On(badge.gameObject);
        skillIcon = UIKit.Image(badge.transform, "Icon", theme.sword, Color.white);
        UIKit.Place(skillIcon, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 58f);
        skillWait = UIKit.Image(badge.transform, "Wait", theme.disc, new Color(0.08f, 0.04f, 0.02f, 0.72f));
        UIKit.Place(skillWait, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 82f);
        skillWait.type = Image.Type.Filled;
        skillWait.fillMethod = Image.FillMethod.Radial360;
        skillWait.fillOrigin = (int)Image.Origin360.Top;
        Image key = UIKit.Image(badge.transform, "Key", theme.plank, Color.white);
        key.pixelsPerUnitMultiplier = 1.8f;
        UIKit.Place(key, new Vector2(0.5f, 0f), new Vector2(0f, -2f), Vector2.zero);
        skill = UIKit.Text(key.transform, "Text", "", 19f, UITheme.Cream);
        UIKit.Fit(key, 14, 5);
        Image name = UIKit.Image(transform, "WeaponName", theme.plank, Color.white);
        UIKit.Place(name, new Vector2(1f, 0f), new Vector2(-150f, 98f), Vector2.zero).pivot = new Vector2(1f, 0.5f);
        armsName = Reveal.On(name.gameObject);
        weapon = UIKit.Text(name.transform, "Text", "", 23f, UITheme.Cream, TextAlignmentOptions.Right);
        UIKit.Fit(name, 24, 11);

        FrameMap();

        if (QuestManager.Instance != null)
            LightenQuests(QuestManager.Instance);

        world = FindAnyObjectByType<ChunkManager>();
        if (world != null)
        {
            gameObject.AddComponent<GoalMarker>().Watch(world, player.transform);
            StartCoroutine(AnnounceLands());
            if (HomeLife.GiftToAnnounce)
                StartCoroutine(AnnounceGift());
            StartCoroutine(AnnounceBoons());
        }
        if (InDungeon())
            BuildObjective();
    }

    private static bool InDungeon()
    {
        var end = FindAnyObjectByType<SceneEndChecker>();
        return end != null && end.nextSceneNames != null && end.nextSceneNames.Any();
    }

    /// <summary>Remplace l'habillage d'une jauge par une barre de bois et son médaillon.</summary>
    private static Reveal Carve(Slider slider, Vector2 position, Sprite icon, Sprite fill, float width, out Image gauge)
    {
        foreach (Transform child in slider.transform)
            child.gameObject.SetActive(false);
        var rect = (RectTransform)slider.transform;
        rect.localScale = Vector3.one;
        UIKit.Place(slider, new Vector2(0f, 1f), position, new Vector2(width, 60f)).pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        gauge = UIKit.Gauge(rect, icon, fill, width);
        return Reveal.On(slider.gameObject);
    }

    /// <summary>La minicarte, ronde, dans son anneau de bois.</summary>
    private void FrameMap()
    {
        const float size = 178f;
        var map = GetComponentInChildren<RawImage>(true);
        GameObject old = map.transform.parent.gameObject;
        Image hole = UIKit.Image(transform, "Map", UITheme.Get.disc, Color.white);
        UIKit.Place(hole, Vector2.one, new Vector2(-114f, -108f), Vector2.one * size * 0.8f);
        hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        float ratio = map.rectTransform.rect.width / map.rectTransform.rect.height;
        map.transform.SetParent(hole.transform, false);
        map.transform.localScale = Vector3.one;
        UIKit.Place(map, Vector2.one * 0.5f, Vector2.zero, new Vector2(size * 0.8f * ratio, size * 0.8f));
        old.SetActive(false);
        UIKit.Place(UIKit.Image(transform, "MapRing", UITheme.Get.ring, Color.white), Vector2.one, new Vector2(-114f, -108f), Vector2.one * size);
    }

    private static TextMeshProUGUI AddCounter(Image plate, Sprite icon, float x)
    {
        Image image = UIKit.Image(plate.transform, "Icon", icon, Color.white);
        UIKit.Place(image, new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(40f, 40f));
        TextMeshProUGUI label = UIKit.Text(plate.transform, "Counter", "", 23f, UITheme.Cream, TextAlignmentOptions.Left);
        UIKit.Place(label, new Vector2(0f, 0.5f), new Vector2(x + 62f, 0f), new Vector2(72f, 30f));
        return label;
    }

    /// <summary>Le journal se range sous la minicarte ; les annonces pendent à leurs cordes.</summary>
    private void LightenQuests(QuestManager quests)
    {
        var list = (RectTransform)quests.questListContainer;
        list.pivot = Vector2.one;
        list.anchorMin = list.anchorMax = Vector2.one;
        list.anchoredPosition = new Vector2(-22f, -220f);
        list.localScale = Vector3.one * 0.85f;
        journal = Reveal.On(list.gameObject);

        HangingSign.On(quests.questNotificationPanel);
        quests.rewardUI.transform.localScale = Vector3.one * 0.85f;
        UIKit.Stretch(quests.rewardText, 50f);
        quests.rewardText.margin = Vector4.zero;
        quests.rewardText.alignment = TextAlignmentOptions.Center;
    }

    private void BuildObjective()
    {
        objectivePanel = UIKit.Image(transform, "Objective", UITheme.Get.plank, Color.white);
        UIKit.Place(objectivePanel, new Vector2(0.5f, 1f), new Vector2(0f, -46f), Vector2.zero);
        objective = UIKit.Text(objectivePanel.transform, "Text", "", 25f, UITheme.Cream);
        UIKit.Fit(objectivePanel, 32, 14);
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
                QuestManager.Instance?.UpdateQuestUI();
            }
            string state = land.HeartAwake ? "Son Cœur bat à nouveau" : land.SealBroken ? "Son Cœur attend, au loin" : "Son Cœur est scellé";
            QuestManager.Instance?.ShowQuestNotification($"{land.title}\n{state}");
        }
    }

    private static string DescribeRemaining()
    {
        int enemies = FindObjectsByType<EnemyBody>(FindObjectsSortMode.None).Count(e => !e.IsDead);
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
        bool visible = !GameFlow.VictoryOpen && !ShopManager.IsOpen && !HeroSelect.IsOpen && !WorldMapScreen.IsOpen && !inMenu;
        canvas.enabled = visible;
        if (questCanvas != null)
            questCanvas.enabled = visible;
        if (!visible || stats == null || player == null)
            return;

        if ((FinalWave.Running != null || RoomGoal.Current != null) && objectivePanel == null)
            BuildObjective();

        Hero hero = Hero.Current;
        ShowWhatMatters();
        health.fillAmount = bars.healthSlider.normalizedValue;
        stamina.fillAmount = bars.staminaSlider.normalizedValue;
        string held = stats.equippedWeapon.weaponName;
        if (stats.UsableWeapons.Count > 1)
            held += $"  <color=#F5C451>[{GameInput.SwapLabel}]</color>";
        if (weapon.text != held)
        {
            weapon.text = held;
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
        if (journal != null && QuestManager.Instance != null && Time.unscaledTime - QuestManager.Instance.JournalChangedAt < 8f)
            journal.Show(0.3f);
    }

    private bool EnemyNear()
    {
        Vector3 here = player.transform.position;
        return FindObjectsByType<EnemyBody>(FindObjectsSortMode.None)
            .Any(e => !e.IsDead && Vector3.Distance(e.transform.position, here) < DangerDistance);
    }

    /// <summary>Ce qui a changé chez lui se fait sentir ici, une nouvelle à la fois.</summary>
    private static IEnumerator AnnounceBoons()
    {
        yield return new WaitUntil(() => !SceneManager.GetSceneByName("MenuScene").isLoaded);
        yield return new WaitForSeconds(HomeLife.GiftToAnnounce ? 13f : 7f);
        while (FinalWave.Running == null && QuestManager.Instance != null)
        {
            string news = Refuge.TakeArrival() ?? Boons.TakeNews();
            if (news == null)
                yield break;
            QuestManager.Instance.ShowQuestNotification(news, 5f);
            yield return new WaitForSeconds(7f);
        }
    }

    /// <summary>Le cadeau gagné en rangeant la maison se découvre au retour.</summary>
    private static IEnumerator AnnounceGift()
    {
        yield return new WaitForSeconds(7f);
        HomeLife.GiftToAnnounce = false;
        QuestManager.Instance?.ShowQuestNotification($"Chez toi, tout est rangé\n+{HomeLife.TidyGold} or");
    }
}
