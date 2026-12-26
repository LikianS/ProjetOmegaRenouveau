using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>
/// Joue réellement le jeu dans l'éditeur, au clavier et sans manette.
/// Toute exception ou erreur dans la console fait échouer le test.
/// </summary>
public partial class GameLoopTests
{
    private const string World = "Design world";
    private const string House = "House Interior";
    private static readonly string[] Dungeons = Story.Lands.SelectMany(l => new[] { l.seal, l.heart }).ToArray();
    private static readonly string[] Rooms = Dungeons.Select(Story.RoomOf).ToArray();

    private bool optionsEnabled;
    private EnterPlayModeOptions options;
    private string saveFile;
    private Keyboard keyboard;
    private string spoken = "";
    private InputSettings.BackgroundBehavior background;
    private InputSettings.EditorInputBehaviorInPlayMode editorInput;

    private IEnumerator Play(string scene)
    {
        optionsEnabled = EditorSettings.enterPlayModeOptionsEnabled;
        options = EditorSettings.enterPlayModeOptions;
        // Sans rechargement du domaine, le test garde son état et la sauvegarde de test reste sélectionnée.
        EditorSettings.enterPlayModeOptionsEnabled = true;
        EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        saveFile = SaveManager.FileName;
        SaveManager.FileName = "saveData.test.json";
        SaveManager.DeleteSave();
        // Les réglages du joueur sur cette machine ne changent ni ne subissent rien.
        Comfort.Profile = "Test.";
        Comfort.Set(false, 1f, false, true);
        Comfort.SetImage(2);
        background = InputSystem.settings.backgroundBehavior;
        editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;

        EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
        yield return new EnterPlayMode();
        keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
        yield return Until(() => SceneManager.GetSceneByName("MenuScene").isLoaded, "menu affiché");
        yield return null;
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Time.timeScale = 1f;
        if (EditorApplication.isPlaying)
            yield return new ExitPlayMode();
        if (saveFile != null)
        {
            SaveManager.DeleteSave();
            SaveManager.FileName = saveFile;
            Comfort.Set(false, 1f, false, true);
            Comfort.SetImage(2);
            Comfort.Profile = "";
            Comfort.Load();
            EditorSettings.enterPlayModeOptions = options;
            EditorSettings.enterPlayModeOptionsEnabled = optionsEnabled;
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        }
        // Les quêtes sont des assets modifiés en jeu : on leur rend leur état initial.
        foreach (var quest in Resources.LoadAll<QuestDataScriptable>("Quete"))
        {
            quest.isStarted = quest.isCompleted = false;
            foreach (QuestStep step in quest.steps)
                step.isStarted = step.isCompleted = false;
        }
    }

    /// <summary>EnterPlayMode n'est accepté qu'au premier niveau : on déroule les étapes imbriquées.</summary>
    private static IEnumerator Flatten(IEnumerator root)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            if (!stack.Peek().MoveNext())
                stack.Pop();
            else if (stack.Peek().Current is IEnumerator nested)
                stack.Push(nested);
            else
                yield return stack.Peek().Current;
        }
    }

    private static IEnumerator Until(Func<bool> condition, string what, float timeout = 20f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, end, $"délai dépassé : {what}");
            yield return null;
        }
    }

    private static IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end)
            yield return null;
    }

    private void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    private IEnumerator Press(Key key)
    {
        Hold(key);
        yield return null;
        yield return null;
        Hold();
        yield return null;
        yield return null;
    }

    private IEnumerator StartGame()
    {
        string scene = SceneManager.GetActiveScene().name;
        yield return Press(Key.Enter);
        if (HeroSelect.IsOpen)
            yield return Press(Key.Enter); // première partie : valide le chevalier
        yield return LeaveOpening(scene);
        yield return Until(() => !SceneManager.GetSceneByName("MenuScene").isLoaded, "menu fermé");
        Assert.AreEqual("Player", GameInput.FindPlayerInput().currentActionMap.name);
    }

    /// <summary>Une nouvelle partie commence dans la chambre : on rejoint la scène à tester.</summary>
    private IEnumerator LeaveOpening(string scene)
    {
        if (!GameFlow.Opening)
            yield break;
        yield return Until(() => SceneManager.GetActiveScene().name == House && !ScreenFader.IsFading, "début dans la chambre");
        ScreenFader.FadeAndLoadScene(scene, 0.05f);
        yield return Until(() => SceneManager.GetActiveScene().name == scene && !ScreenFader.IsFading, "départ de la chambre");
        yield return Wait(0.3f);
    }

    private IEnumerator ReadInterlude()
    {
        for (int page = 0; page < 5 && Interlude.IsOpen; page++)
            yield return Press(Key.Enter);
        Assert.IsFalse(Interlude.IsOpen, "l'épilogue se termine");
    }

    /// <summary>Change de scène comme en jeu, puis referme le menu que GameStartup rouvre éventuellement.</summary>
    private IEnumerator Travel(string scene)
    {
        yield return Until(() => !ScreenFader.IsFading, "fondu terminé");
        ScreenFader.FadeAndLoadScene(scene, 0.05f);
        yield return Arrive(scene);
    }

    private IEnumerator Arrive(string scene)
    {
        yield return Until(() => SceneManager.GetActiveScene().name == scene && !ScreenFader.IsFading, $"arrivée dans {scene}");
        yield return Wait(0.5f);
        if (SceneManager.GetSceneByName("MenuScene").isLoaded)
            yield return StartGame();
    }

    private static PlayerStats Stats => Object.FindAnyObjectByType<PlayerStats>();

    [UnityTest, Timeout(180000)]
    public IEnumerator Menu_ShowsCredits_AndComesBack() => Flatten(CreditsSteps());

    private IEnumerator CreditsSteps()
    {
        yield return Play(World);
        yield return Wait(0.4f);
        var menu = Object.FindAnyObjectByType<MenuAdditiveManager>();
        Assert.AreEqual(8, menu.menuButtons.Count);
        yield return Press(Key.UpArrow); // la dernière ligne : Quitter
        yield return Wait(0.4f);
        yield return Press(Key.UpArrow);
        yield return Press(Key.Enter);
        Assert.IsTrue(CreditsPanel.IsOpen, "Entrée sur « Crédits » ouvre l'écran");

        string shown = string.Join("\n", GameObject.Find("CreditsPanel").GetComponentsInChildren<TMPro.TMP_Text>().Select(t => t.text));
        foreach (string owed in new[] { "Stefan Grossmann", "Marty Opsahl", "megapixelmusic", "NenadSimic", "by/4.0", "by/3.0", "Kalinowski" })
            StringAssert.Contains(owed, shown);

        yield return Press(Key.Escape);
        Assert.IsFalse(CreditsPanel.IsOpen, "Échap ferme l'écran");
        yield return Press(Key.Enter);
        Assert.IsTrue(CreditsPanel.IsOpen, "le menu reste sur « Crédits »");
        yield return Press(Key.Enter);
        Assert.IsFalse(CreditsPanel.IsOpen);
        menu.menuButtons[6].onClick.Invoke();
        Assert.IsTrue(CreditsPanel.IsOpen, "la souris l'ouvre aussi");
        yield return Press(Key.Escape);
        yield return StartGameFromTop(menu);
    }

    private IEnumerator StartGameFromTop(MenuAdditiveManager menu)
    {
        for (int i = 0; i < 2; i++)
        {
            yield return Wait(0.4f);
            yield return Press(Key.DownArrow);
        }
        yield return StartGame();
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Keyboard_MovesPlayerAndPauses() => Flatten(Keyboard_MovesPlayerAndPausesSteps());

    private IEnumerator Keyboard_MovesPlayerAndPausesSteps()
    {
        yield return Play(World);
        Assert.IsNull(Gamepad.current, "le test doit tourner sans manette");
        yield return StartGame();

        Transform player = Object.FindAnyObjectByType<PlayerController>().transform;
        Vector3 start = player.position;
        Hold(Key.W);
        yield return Wait(1f);
        Hold();
        Vector3 walked = player.position - start;
        walked.y = 0f;
        Assert.Greater(walked.magnitude, 0.5f, "Z/W doit faire avancer le joueur");

        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause ouverte");
        yield return Wait(0.3f);
        Assert.AreEqual(0f, Time.timeScale);
        yield return Press(Key.Escape);
        yield return Until(() => !SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause fermée");
        Assert.AreEqual(1f, Time.timeScale);
        yield return null;
        Assert.AreEqual("Player", GameInput.FindPlayerInput().currentActionMap.name);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Gold_SurvivesEveryScene_AndResetIsPermanent() => Flatten(Gold_SurvivesEveryScene_AndResetIsPermanentSteps());

    private IEnumerator Gold_SurvivesEveryScene_AndResetIsPermanentSteps()
    {
        yield return Play(World);
        yield return StartGame();
        int gold = Stats.baseStats.gold;

        foreach (string scene in new[] { House, World, "Armure enigme", House, "DonjonMob", "MirrorScene 1", "MirrorScene 2" })
        {
            Stats.AddGold(10);
            gold += 10;
            yield return Travel(scene);
            Assert.AreEqual(gold, Stats.baseStats.gold, $"or perdu en entrant dans {scene}");
        }

        GameManager.Instance.ResetProgress();
        int initial = Stats.baseStats.gold;
        Assert.Less(initial, gold);
        GameManager.Instance.SaveGame();
        yield return Travel(House);
        Assert.AreEqual(initial, SaveManager.LoadGame().playerStats.gold);
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator VillageQuest_CanBeCompleted() => Flatten(VillageQuest_CanBeCompletedSteps());

    private IEnumerator VillageQuest_CanBeCompletedSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var dialogue = Object.FindAnyObjectByType<DialogueSystem>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var quest = Resources.LoadAll<QuestDataScriptable>("Quete").Single(q => q.questName == "Tour du monde");
        int gold = Stats.baseStats.gold;
        Assert.IsFalse(quest.isStarted, "une nouvelle partie commence sans quête");

        NPC[] npcs = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None);
        NPC lysa = npcs.Single(n => n.dialogueGroups.Count == 2);
        yield return Talk(dialogue, player, lysa);
        Assert.IsTrue(quest.isStarted, spoken);
        foreach (NPC npc in npcs.Where(n => n != lysa))
            yield return Talk(dialogue, player, npc);
        Assert.IsFalse(quest.isCompleted);
        yield return Talk(dialogue, player, lysa);

        Assert.IsTrue(quest.isCompleted, "étapes restantes : " + string.Join(", ", quest.steps.Where(s => !s.isCompleted).Select(s => s.stepDescription)) + spoken);
        Assert.AreEqual(gold + quest.goldReward, Stats.baseStats.gold);
        yield return Talk(dialogue, player, lysa);
        Assert.AreEqual(gold + quest.goldReward, Stats.baseStats.gold, "récompense versée une seule fois");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Dialogue_StaysOnScreenAndCanBeCancelled() => Flatten(Dialogue_StaysOnScreenAndCanBeCancelledSteps());

    private IEnumerator Dialogue_StaysOnScreenAndCanBeCancelledSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var dialogue = Object.FindAnyObjectByType<DialogueSystem>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var quest = Resources.LoadAll<QuestDataScriptable>("Quete").Single(q => q.questName == "Tour du monde");
        NPC[] npcs = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None);
        NPC lysa = npcs.Single(n => n.dialogueGroups.Count == 2);
        NPC bryn = npcs.Single(n => n.dialogueGroups[0].dialogueData.dialogueLines[0].speakerName.Trim() == "Bryn");
        NPC kael = npcs.Single(n => n.dialogueGroups[0].dialogueData.dialogueLines[0].speakerName == "Kael");

        yield return Talk(dialogue, player, bryn);
        Assert.IsFalse(quest.isStarted);
        yield return Talk(dialogue, player, lysa);
        Assert.IsTrue(quest.isStarted);
        Assert.IsTrue(quest.steps[0].isCompleted, "un PNJ vu avant la quête compte");
        string text = string.Join("\n", QuestManager.Instance.questListContainer.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t => t.text));
        StringAssert.Contains("Les quatre Cœurs", text, "l'aventure principale reste affichée");
        StringAssert.Contains("(1/8)", text);
        StringAssert.DoesNotContain("Bryn", text);

        dialogue.typingSpeed = 0.001f;
        player.characterController.enabled = false;
        player.transform.position = kael.transform.position + kael.transform.forward * 1.2f + Vector3.up * 0.2f;
        Physics.SyncTransforms();
        player.characterController.enabled = true;
        yield return Until(() => Get<NPC>(dialogue, "currentNPC") == kael, "Kael à portée");
        yield return Press(Key.E);
        var corners = new Vector3[4];
        while (dialogue.IsInDialogue && !dialogue.choicesPanel.activeSelf)
        {
            yield return null;
            AssertOnScreen(dialogue.dialoguePanel, corners);
            yield return Press(Key.Space);
            yield return Wait(0.1f);
        }
        yield return null;
        AssertOnScreen(dialogue.choicesPanel, corners);
        float choicesBottom = corners[0].y;
        AssertOnScreen(dialogue.dialoguePanel, corners);
        Assert.GreaterOrEqual(choicesBottom, corners[1].y - 1f, "les réponses ne cachent pas le texte");

        yield return Press(Key.Escape);
        Assert.IsFalse(dialogue.IsInDialogue, "Échap ferme le dialogue");
        Assert.IsTrue(player.characterController.enabled);
        Assert.IsFalse(SceneManager.GetSceneByName("PauseMenu").isLoaded, "Échap n'ouvre pas aussi la pause");

        // Une zone de dialogue fige le joueur, répond aux touches et rend la main.
        var zone = new GameObject("zone", typeof(BoxCollider)).AddComponent<DialogueZone>();
        zone.GetComponent<Collider>().isTrigger = true;
        zone.dialogueData = lysa.dialogueGroups[0].dialogueData;
        zone.transform.position = player.transform.position;
        yield return Until(() => dialogue.IsInDialogue, "zone déclenchée");
        Assert.IsFalse(player.characterController.enabled);
        for (int i = 0; i < 10 && dialogue.IsInDialogue; i++)
        {
            yield return Press(Key.Space);
            yield return Wait(0.1f);
        }
        Assert.IsFalse(dialogue.IsInDialogue);
        Assert.IsTrue(player.characterController.enabled);
    }

    private static void AssertOnScreen(GameObject panel, Vector3[] corners)
    {
        ((RectTransform)panel.transform).GetWorldCorners(corners);
        Assert.IsTrue(corners.All(c => c.x >= -1f && c.y >= -1f && c.x <= Screen.width + 1f && c.y <= Screen.height + 1f),
            $"{panel.name} hors de l'écran : {corners[0]} {corners[2]} sur {Screen.width}x{Screen.height}");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator QuestRules_AndShopPricesAreFair() => Flatten(QuestRules_AndShopPricesAreFairSteps());

    private IEnumerator QuestRules_AndShopPricesAreFairSteps()
    {
        yield return Play(World);
        yield return StartGame();

        var quest = ScriptableObject.CreateInstance<QuestDataScriptable>();
        quest.questName = "Chasse";
        quest.goldReward = 7;
        for (int i = 0; i < 2; i++)
            quest.steps.Add(new QuestStep { stepId = i, stepDescription = "Chasser", stepType = QuestStep.QuestStepType.KillMonsters, targetKillCount = 1 });
        QuestManager.Instance.AddQuest(quest);
        QuestManager.Instance.RegisterKill(quest.steps[0].targetEnemyType);
        Assert.IsTrue(quest.steps[0].isCompleted);
        Assert.AreEqual(0, quest.steps[1].currentKillCount, "un ennemi ne compte que pour une étape");
        int gold = Stats.baseStats.gold;
        QuestManager.Instance.RegisterKill(quest.steps[0].targetEnemyType);
        QuestManager.Instance.CompleteQuest(quest);
        Assert.AreEqual(gold + 7, Stats.baseStats.gold, "récompense versée une seule fois");

        // Près du plafond, on ne paie que ce qu'on obtient.
        ShopManager shop = ShopManager.Instance;
        var sword = shop.shopConfigurations.Single(c => c.shopType == "Sword");
        ShopItem speed = sword.items.Single(i => i.targetStatName == "attackspeed");
        WeaponStats weapon = Stats.GetWeaponByName(sword.targetWeaponName);
        weapon.attackSpeed = weapon.maxAttackSpeed - speed.Gain / 2f;
        shop.OpenShop("Sword");
        Assert.That(shop.Cost(speed), Is.InRange(speed.price / 2, speed.price / 2 + 1));
        Stats.baseStats.gold = speed.price;
        int left = speed.price - shop.Cost(speed);
        shop.BuyItem(speed);
        Assert.AreEqual(left, Stats.baseStats.gold);
        Assert.AreEqual(weapon.maxAttackSpeed, weapon.attackSpeed, 0.001f);

        // Les achats mènent jusqu'aux plafonds, pas au-delà.
        Stats.baseStats.gold = 100000;
        ShopItem damage = sword.items.Single(i => i.targetStatName == "damage");
        for (int i = 0; i < 20; i++)
            shop.BuyItem(damage);
        Assert.AreEqual(weapon.maxDamage, weapon.damage);
        shop.CloseShop();
        shop.OpenShop("Shop des Stastitiques");
        ShopItem health = shop.shopConfigurations.Single(c => c.shopType == "Shop des Stastitiques").items.Single(i => i.targetStatName == "health");
        for (int i = 0; i < 30; i++)
            shop.BuyItem(health);
        Assert.AreEqual(300, Stats.baseStats.maxHealth);
        shop.CloseShop();
        shop.OpenShop("Sword");

        // Des appuis brefs et rapprochés comptent tous.
        int index = Get<int>(shop, "currentItemIndex");
        for (int i = 1; i <= 7; i++)
        {
            yield return Press(Key.DownArrow);
            Assert.AreEqual((index + i) % 4, Get<int>(shop, "currentItemIndex"), $"appui {i}");
        }
        shop.CloseShop();
    }

    private IEnumerator Talk(DialogueSystem dialogue, PlayerController player, NPC npc)
    {
        yield return Until(() => !ShopManager.IsOpen && Get<bool>(dialogue, "isInDialogue") == false, "dialogue précédent terminé");
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position = npc.transform.position + npc.transform.forward * 1.2f + Vector3.up * 0.2f;
        Physics.SyncTransforms();
        body.enabled = true;
        yield return Until(() => Get<NPC>(dialogue, "currentNPC") == npc, $"{npc.name} à portée");
        yield return Press(Key.E);
        Assert.IsTrue(Get<bool>(dialogue, "isInDialogue"), $"{npc.name} doit répondre");

        spoken += $"\n{npc.name}";
        for (int i = 0; i < 60 && Get<bool>(dialogue, "isInDialogue"); i++)
        {
            // Dernière réponse : « plus tard ». La première relancerait le dialogue ou ouvrirait la boutique.
            var line = Get<DialogueLine>(dialogue, "currentLine");
            spoken += $" > {line.id}";
            if (dialogue.choicesPanel.activeSelf)
            {
                yield return Wait(0.25f);
                if (line.choices[0].nextDialogueId >= 0 || line.choices[0].opensShop)
                    yield return Press(Key.DownArrow);
            }
            yield return Press(Key.Space);
            yield return Wait(0.2f);
        }
        Assert.IsFalse(Get<bool>(dialogue, "isInDialogue"), $"dialogue de {npc.name} sans fin");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Shops_SellEveryItemAndRefuseWhenBroke() => Flatten(Shops_SellEveryItemAndRefuseWhenBrokeSteps());

    private IEnumerator Shops_SellEveryItemAndRefuseWhenBrokeSteps()
    {
        yield return Play(World);
        yield return StartGame();
        ShopManager shop = ShopManager.Instance;
        foreach (var config in shop.shopConfigurations)
        {
            shop.OpenShop(config.shopType);
            yield return null;
            Assert.IsTrue(ShopManager.IsOpen);
            // Une arme en vente s'achète avant de s'améliorer.
            if (config.targetType == ShopManager.ShopConfiguration.TargetType.WeaponStats && !Stats.Owns(config.targetWeaponName))
            {
                Stats.ChooseHero(Hero.All.First(h => h.CanUse(config.targetWeaponName)).id);
                Stats.baseStats.gold = WeaponKind.Of(config.targetWeaponName).price;
                yield return Press(Key.E);
                Assert.IsTrue(Stats.Owns(config.targetWeaponName), config.targetWeaponName);
                Assert.AreEqual(0, Stats.baseStats.gold);
            }
            foreach (ShopItem item in config.items)
            {
                string before = JsonUtility.ToJson(Stats.baseStats) + string.Concat(Stats.availableWeapons.Select(w => JsonUtility.ToJson(w)));
                Stats.baseStats.gold = item.price - 1;
                shop.BuyItem(item);
                Assert.AreEqual(0, item.currentPurchases, "achat sans or");

                int price = item.price;
                Stats.baseStats.gold = price;
                shop.BuyItem(item);
                Assert.AreEqual(0, Stats.baseStats.gold);
                Assert.AreEqual(1, item.currentPurchases);
                Assert.Greater(item.price, price);
                string after = JsonUtility.ToJson(Stats.baseStats) + string.Concat(Stats.availableWeapons.Select(w => JsonUtility.ToJson(w)));
                Assert.AreNotEqual(before, after, $"{config.shopType} / {item.itemName} n'a aucun effet");
            }
            yield return Press(Key.Escape);
            Assert.IsFalse(ShopManager.IsOpen);
        }

        yield return Travel(House);
        Assert.IsTrue(ShopManager.Instance.shopConfigurations.All(c => c.items.All(i => i.currentPurchases == 1)), "achats conservés");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator ArmorPuzzle_OpensDoorsWithKeyboard() => Flatten(ArmorPuzzle_OpensDoorsWithKeyboardSteps());

    private IEnumerator ArmorPuzzle_OpensDoorsWithKeyboardSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel("Armure enigme");
        var player = Object.FindAnyObjectByType<PlayerInteractionArmor>();
        foreach (PuzzleManager puzzle in Object.FindObjectsByType<PuzzleManager>(FindObjectsSortMode.None))
        {
            for (int i = 0; i < puzzle.armorSlots.Length; i++)
            {
                for (int n = 0; puzzle.armorSlots[i].GetCurrentWeapon() != puzzle.correctWeapons[i]; n++)
                {
                    Assert.Less(n, 10, "arme introuvable");
                    player.currentPuzzleManager = puzzle;
                    player.currentArmorSlot = puzzle.armorSlots[i];
                    yield return Press(Key.Q);
                }
                for (int n = 0; puzzle.armorSlots[i].GetCurrentCrest() != puzzle.correctCrests[i]; n++)
                {
                    Assert.Less(n, 10, "blason introuvable");
                    player.currentPuzzleManager = puzzle;
                    player.currentArmorSlot = puzzle.armorSlots[i];
                    yield return Press(Key.R);
                }
            }
            puzzle.CheckSolution();
            Assert.Greater(puzzle.doors.Length, 0);
            foreach (DoorController door in puzzle.doors)
                Assert.IsTrue(Get<bool>(door, "isOpening"), $"{door.name} fermée");
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator MirrorRoom1_IsSolvable() => Flatten(MirrorRoomSteps("MirrorScene 1"));

    [UnityTest, Timeout(180000)]
    public IEnumerator MirrorRoom2_IsSolvable() => Flatten(MirrorRoomSteps("MirrorScene 2"));

    private IEnumerator MirrorRoomSteps(string scene)
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel(scene);
        var mirrors = new Queue<MirrorPlacer>(Object.FindObjectsByType<MirrorPlacer>(FindObjectsSortMode.None).Where(m => m.transform.position.y < 1.5f));
        foreach (MirrorPlacer mirror in mirrors)
            mirror.GetComponent<Collider>().enabled = false;
        var hand = new GameObject("Main").transform;

        // Les scènes contiennent aussi un vieux montage d'essai hors de la salle (2 m de haut, sans porte).
        foreach (LaserBeam laser in Object.FindObjectsByType<LaserBeam>(FindObjectsSortMode.None).Where(l => l.transform.position.y < 1.5f))
        {
            var solution = SolveLaser(laser, mirrors.Count, out Receiver receiver);
            Assert.IsNotNull(solution, $"{laser.name} n'atteint aucun récepteur");
            foreach ((Vector3 position, int steps) in solution)
            {
                MirrorPlacer mirror = mirrors.Dequeue();
                hand.position = position - hand.forward * 0.1f;
                mirror.GetComponent<Collider>().enabled = true;
                mirror.PickUp(hand);
                for (int i = 0; i < steps; i++)
                    mirror.Rotate();
                yield return null;
                yield return null;
                mirror.TryPlace();
            }
            Assert.Greater(receiver.doors.Length, 0);
            foreach (DoorController door in receiver.doors)
            {
                Quaternion closed = door.transform.rotation;
                yield return Until(() => Quaternion.Angle(closed, door.transform.rotation) > 20f || Get<bool>(door, "isOpening"),
                    $"{door.name} ouverte par {laser.name}", 5f);
            }
        }
    }

    /// <summary>Cherche où poser des miroirs (grille de 0,5 m, pas de 45°) pour guider le laser jusqu'à un récepteur.</summary>
    private static List<(Vector3, int)> SolveLaser(LaserBeam laser, int available, out Receiver receiver)
    {
        receiver = null;
        var seen = new HashSet<string>();
        var queue = new Queue<(Vector3 from, Vector3 dir, List<(Vector3, int)> path)>();
        queue.Enqueue((laser.transform.position, laser.transform.forward, new List<(Vector3, int)>()));
        while (queue.Count > 0)
        {
            var (from, dir, path) = queue.Dequeue();
            float length = laser.maxDistance;
            if (Physics.Raycast(from, dir, out RaycastHit hit, laser.maxDistance))
            {
                length = hit.distance;
                if (hit.collider.CompareTag("Receiver"))
                {
                    receiver = hit.collider.GetComponent<Receiver>();
                    return path;
                }
            }
            if (path.Count >= Mathf.Min(available, laser.maxReflections - 1))
                continue;

            for (float d = 1f; d < Mathf.Min(length, 40f) - 0.8f; d += 0.5f)
            {
                Vector3 p = from + dir * d;
                var center = new Vector3(Mathf.Round(p.x * 2f) / 2f, 0.9f, Mathf.Round(p.z * 2f) / 2f);
                if (Mathf.Abs(p.y - center.y) > 0.45f)
                    continue;
                foreach (int steps in new[] { 1, 3 })
                {
                    // La face réfléchissante est perpendiculaire à l'axe X du miroir, épais de 0,1.
                    Vector3 normal = Quaternion.Euler(0f, steps * 45f, 0f) * Vector3.right;
                    if (Vector3.Dot(normal, dir) > 0f)
                        normal = -normal;
                    var face = new Plane(normal, center + normal * 0.05f);
                    if (!face.Raycast(new Ray(from, dir), out float reach))
                        continue;
                    Vector3 point = from + dir * reach;
                    if (new Vector2(point.x - center.x, point.z - center.z).magnitude > 0.4f)
                        continue;
                    Vector3 reflected = Vector3.Reflect(dir, normal);
                    if (seen.Add($"{center} {Mathf.Round(reflected.x)} {Mathf.Round(reflected.z)}"))
                        queue.Enqueue((point, reflected, new List<(Vector3, int)>(path) { (center, steps) }));
                }
            }
        }
        return null;
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator World_EveryDungeonCanBeEntered() => Flatten(World_EveryDungeonCanBeEnteredSteps());

    private IEnumerator World_EveryDungeonCanBeEnteredSteps()
    {
        yield return Play(World);
        yield return StartGame();
        foreach (string dungeon in Dungeons)
        {
            var world = Object.FindAnyObjectByType<ChunkManager>();
            Vector3 entrance = (Vector3)typeof(ChunkManager).GetField("dungeon" + dungeon).GetValue(world);
            float worst = 0f, start = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            MovePlayer(entrance - entrance.normalized * 15f + Vector3.up * 4f);

            SceneTrigger trigger = null;
            yield return Until(() =>
            {
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
                trigger = Object.FindObjectsByType<SceneTrigger>(FindObjectsSortMode.None).FirstOrDefault(s => s.dungeonId == dungeon);
                return trigger != null && Get<List<Vector2Int>>(world, "pendingChunks").Count == 0;
            }, $"donjon {dungeon} généré");
            Debug.Log($"[monde] {dungeon} : {Time.frameCount - frames} images en {Time.realtimeSinceStartup - start:F2} s, pire image {worst * 1000f:F0} ms");

            Story.Land land = Story.LandOf(dungeon);
            Vector3 door = trigger.GetComponent<Collider>().bounds.center;
            if (dungeon == land.heart)
            {
                MovePlayer(door);
                yield return Wait(1.5f);
                Assert.AreEqual(World, SceneManager.GetActiveScene().name, $"{dungeon} reste scellé");
                Assert.IsNull(GameProgress.CurrentDungeon);
                GameProgress.Data.completedDungeons.Add(land.seal);
                MovePlayer(door - door.normalized * 15f + Vector3.up * 4f);
                yield return Wait(0.3f);
            }
            MovePlayer(door);
            yield return Until(() => SceneManager.GetActiveScene().name == Story.RoomOf(dungeon) && !ScreenFader.IsFading, $"entrée du donjon {dungeon}");
            Assert.AreEqual(dungeon, GameProgress.CurrentDungeon);
            GameProgress.CurrentDungeon = null;
            yield return Travel(World);
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_IsRememberedAndCampsPayOnce() => Flatten(WorldMemorySteps());

    private IEnumerator WorldMemorySteps()
    {
        yield return Play(World);
        yield return StartGame();
        var world = Object.FindAnyObjectByType<ChunkManager>();
        int seed = world.seed;
        WorldMap.Camp camp = world.Map.camps[0];
        MovePlayer(camp.position + Vector3.up * 1.3f);
        yield return Until(() => Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None).Length >= 2, "gardes du campement");
        Assert.AreEqual(1, Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None)
            .Count(e => (e.Title ?? "").EndsWith("meneur") && (e.transform.position - camp.position).magnitude < 25f), "un meneur");
        yield return Wait(0.5f);
        foreach (var agent in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None))
            Assert.IsTrue(agent.isOnNavMesh, agent.name + " posé sur la navigation");

        Collectible Chest() => Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None)
            .FirstOrDefault(c => (c.transform.position - camp.position).magnitude < 8f);
        int gold = Stats.baseStats.gold;
        Chest().Collect(Stats);
        Assert.AreEqual(gold + world.campChestGold, Stats.baseStats.gold);

        // Les gardes vaincus ne reviennent pas quand on s'éloigne puis revient.
        // Un rôdeur isolé (numéro 100) peut passer à 20 m du camp : ce n'est pas un garde.
        int Guards() => Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)
            .Count(t => t.name.StartsWith("Enemy_") && !t.name.EndsWith("_100") && (t.position - camp.position).magnitude < 25f);
        yield return Until(() =>
        {
            KillAll();
            return Guards() == 0;
        }, "gardes vaincus", 8f);
        MovePlayer(-camp.position + Vector3.up * 30f);
        yield return Wait(1f);
        MovePlayer(camp.position + Vector3.up * 1.3f);
        yield return Wait(3f);
        Assert.AreEqual(0, Guards(), "gardes toujours vaincus");

        // Même monde au retour, coffre déjà pris.
        yield return Travel(House);
        yield return Travel(World);
        world = Object.FindAnyObjectByType<ChunkManager>();
        Assert.AreEqual(seed, world.seed);
        MovePlayer(camp.position + Vector3.up * 1.3f);
        yield return Wait(2f);
        Assert.IsTrue(Chest() == null, "coffre déjà vidé");

        // Une nouvelle partie change de monde et ne garde rien de l'ancien.
        GameManager.Instance.ResetProgress();
        Assert.AreNotEqual(seed, world.seed);
        Assert.AreEqual(world.seed, SaveManager.LoadGame().progress.worldSeed);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_SouvenirsAreFoundOnceAndKept() => Flatten(SouvenirSteps());

    private IEnumerator SouvenirSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var world = Object.FindAnyObjectByType<ChunkManager>();
        List<WorldMap.Souvenir> spots = world.Map.souvenirs.Where(s => s.biome == 2).ToList();
        int energy = Mind.Energy;
        for (int i = 0; i < spots.Count; i++)
        {
            Vector3 front = Quaternion.Euler(0f, spots[i].angle, 0f) * Vector3.forward;
            MovePlayer(spots[i].position + front * 6f + Vector3.up * 1.3f);
            Souvenir Near() => Object.FindObjectsByType<Souvenir>(FindObjectsSortMode.None)
                .FirstOrDefault(s => (s.transform.position - spots[i].position).magnitude < 0.1f);
            yield return Until(() => Near() != null, "souvenir posé");
            yield return Wait(0.3f);
            Assert.IsFalse(Near().Found, "il faut s'approcher");
            MovePlayer(spots[i].position + front * 2.5f + Vector3.up * 1.3f);
            yield return Until(() => Near().Found, "souvenir retrouvé");
        }
        int gain = 3 * Mind.Memory + Mind.AllMemories;
        Assert.AreEqual(energy + gain, Mind.Energy);
        Assert.AreEqual(3, SaveManager.LoadGame().progress.souvenirs.Count);

        // Au retour, ils sont toujours là, et ne rapportent plus rien.
        yield return Travel(House);
        yield return Travel(World);
        MovePlayer(spots[2].position + Vector3.forward * 2.5f + Vector3.up * 1.3f);
        yield return Wait(1f);
        Assert.AreEqual(3, GameProgress.Data.souvenirs.Count);
        Assert.AreEqual(energy + gain, Mind.Energy);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_LandsAreAlive() => Flatten(LifeSteps());

    private IEnumerator LifeSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var world = Object.FindAnyObjectByType<ChunkManager>();
        Assert.IsTrue(world.terrainMaterial.shader.isSupported && Resources.Load<Material>("Flore").shader.isSupported, "shaders utilisables");
        var life = world.GetComponent<WorldLife>();
        int Plants() => Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(m => m.name == "Flora").Sum(m => m.sharedMesh.vertexCount);

        // Chaque terre a son air et ses plantes.
        for (int land = 0; land < 4; land++)
        {
            MovePlayer(world.Map.souvenirs.First(s => s.biome == land).position + Vector3.right * 4f + Vector3.up * 2f);
            yield return Until(() => life.Current == land && Get<List<Vector2Int>>(world, "pendingChunks").Count == 0, $"air de la terre {land}");
            Assert.Greater(Plants(), 0, $"plantes de la terre {land}");
        }

        // Les oiseaux s'envolent à l'approche du héros.
        Critters flock = null;
        foreach (WorldMap.Souvenir spot in world.Map.souvenirs)
        {
            MovePlayer(spot.position + Vector3.right * 4f + Vector3.up * 2f);
            yield return Wait(0.3f);
            yield return Until(() => Get<List<Vector2Int>>(world, "pendingChunks").Count == 0, "zones chargées");
            flock = Object.FindObjectsByType<Critters>(FindObjectsSortMode.None).FirstOrDefault(c => c.name == "Oiseaux" && !c.Startled);
            if (flock != null)
                break;
        }
        Assert.IsNotNull(flock, "des oiseaux quelque part");
        MovePlayer(flock.transform.position + Vector3.up * 1.3f);
        yield return Until(() => flock.Startled, "envol", 3f);

        // Un Cœur ranimé fait refleurir sa terre, sans changer le monde.
        MovePlayer(Vector3.up * 1.3f);
        yield return Wait(0.3f);
        world.Generate();
        yield return null; // l'ancien monde disparaît à la fin de l'image
        int before = Plants();
        foreach (Story.Land land in Story.Lands)
            GameProgress.Data.completedDungeons.Add(land.heart);
        yield return null;
        world.Generate();
        yield return null;
        Assert.Greater(Plants(), before * 1.3f, "plus de plantes");
    }

    private static void MovePlayer(Vector3 position)
    {
        var body = Object.FindAnyObjectByType<PlayerController>().GetComponent<CharacterController>();
        body.enabled = false;
        body.transform.position = position;
        Physics.SyncTransforms();
        body.enabled = true;
    }

    [UnityTest, Timeout(400000)]
    public IEnumerator EveryDungeon_LeadsToVictory() => Flatten(EveryDungeon_LeadsToVictorySteps());

    private IEnumerator EveryDungeon_LeadsToVictorySteps()
    {
        yield return Play(World);
        yield return StartGame();

        // Un coffre déjà vidé reste présent (la salle en dépend) mais ne rapporte plus rien.
        yield return Travel("DonjonMob");
        int chests = CollectAll();
        Assert.Greater(chests, 0);
        int gold = Stats.baseStats.gold;
        yield return Travel(World);
        yield return Travel("DonjonMob");
        Assert.AreEqual(chests, CollectAll(), "les coffres vidés restent en place");
        Assert.AreEqual(gold, Stats.baseStats.gold, "un coffre ne paie qu'une fois");
        yield return Travel(World);

        for (int i = 0; i < Rooms.Length; i++)
        {
            GameProgress.CurrentDungeon = Dungeons[i];
            yield return Travel(Rooms[i]);
            yield return ReachGoals();
            KillAll();
            CollectAll();
            gold = Stats.baseStats.gold;
            Story.Land land = Story.LandOf(Dungeons[i]);
            if (GlobalEmotionManager.Instance != null)
                Assert.AreEqual(land.emotion, GlobalEmotionManager.Instance.currentDungeonEmotion, "la salle porte l'émotion de sa terre");
            if (Dungeons[i] == land.heart)
            {
                if (Rooms[i] != Story.Arena)
                {
                    // L'énigme résolue mène au gardien de cette émotion, seul dans l'arène.
                    yield return Arrive(Story.Arena);
                    Assert.AreEqual(Dungeons[i], GameProgress.CurrentDungeon);
                    Assert.AreEqual(Story.Arena, Story.RoomOf(Dungeons[i]), "vaincu, il reviendrait droit au gardien");
                    yield return Until(() => Object.FindAnyObjectByType<GuardianBoss>() != null, $"gardien {land.of}", 10f);
                    var guardian = Object.FindAnyObjectByType<GuardianBoss>();
                    Assert.AreSame(guardian.GetComponent<MonsterLook>().GuardianOf(land.emotion), guardian.GetComponent<MonsterLook>().body.sharedMesh);
                    StringAssert.Contains(land.of, RoomGoal.Current.Objective);
                    Assert.AreEqual(land.emotion, GlobalEmotionManager.Instance.currentDungeonEmotion);
                    KillAll();
                }
                yield return Until(() => RoomGoal.Current is BiomeHeart, $"Cœur de {Rooms[i]}", 30f);
                yield return Press(land.emotion == Emotion.Colere ? Key.Digit2 : Key.Digit1);
                yield return Wait(2.5f);
                Assert.IsNotNull(RoomGoal.Current, "une autre émotion ne ranime pas le Cœur");
                yield return Press(Key.Digit1 + System.Array.IndexOf(Story.Lands, land));
            }
            yield return Arrive(House);
            Assert.AreEqual(gold + GameProgress.DungeonGold, Stats.baseStats.gold, "prime du donjon");
            Assert.AreEqual(i + 1, GameProgress.Data.completedDungeons.Count, Rooms[i]);
            Assert.IsNull(GameProgress.CurrentDungeon);
            Assert.AreEqual(Dungeons[i], GameFlow.ReturningFrom, "la maison sait d'où rentre le héros");
            Assert.AreEqual(Dungeons[i] == land.heart, Story.HasGift(land.emotion), "seul le Cœur donne sa force");
        }

        Assert.IsTrue(Story.WaveReady);
        yield return Travel(World);
        yield return Wait(1.5f);
        Assert.IsFalse(GameFlow.VictoryOpen, "les Cœurs ne suffisent pas : la vague vient ensuite");

        // Tout se joue par le dialogue de Kael : prêt, puis la vague jusqu'au bout.
        yield return Answer(Story.IsWelcomer, 0);
        yield return Until(() => FinalWave.Running != null, "vague lancée");
        float limit = Time.realtimeSinceStartup + 120f;
        int fought = 0;
        while (!GameFlow.VictoryOpen && Time.realtimeSinceStartup < limit)
        {
            fought = Mathf.Max(fought, Object.FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None).Length);
            Stats.currentHealth = Stats.baseStats.maxHealth;
            KillAll();
            yield return Wait(0.3f);
        }
        Assert.IsTrue(GameFlow.VictoryOpen, "la vague est repoussée");
        Assert.Greater(fought, 0);
        yield return Wait(1.2f);
        yield return Press(Key.Enter);
        yield return Arrive(House);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsTrue(Story.DoorReady);

        // La dernière porte est dans la vraie vie, et le chemin jusqu'à elle est ouvert.
        Assert.IsTrue(HomeLife.Instance.doors.All(d => !d.activeSelf), "la chambre est ouverte");
        Object.FindObjectsByType<HomeSpot>(FindObjectsSortMode.None).Single(h => h.isFrontDoor).Use();
        yield return null;
        yield return ReadInterlude();
        Assert.IsTrue(SaveManager.LoadGame().progress.wentOutside);
        Assert.AreEqual("Player", GameInput.FindPlayerInput().currentActionMap.name);
        Assert.AreEqual(13 * 100 + Rooms.Length * GameProgress.DungeonGold, Stats.baseStats.gold, "or total des donjons");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_MarkerLeadsFromKaelToEachGoal() => Flatten(MarkerSteps());

    private IEnumerator MarkerSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var marker = Object.FindAnyObjectByType<GoalMarker>();
        var world = Object.FindAnyObjectByType<ChunkManager>();
        NPC kael = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Single(Story.IsWelcomer);
        yield return null;
        Assert.Less(Vector3.Distance(marker.Target.Value, kael.transform.position), 4f, "Kael d'abord");

        var dialogue = Object.FindAnyObjectByType<DialogueSystem>();
        typeof(DialogueSystem).GetField("currentNPC", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(dialogue, kael);
        typeof(DialogueSystem).GetMethod("StartDialogue", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(dialogue, null);
        dialogue.EndDialogue();
        yield return null;
        Assert.IsTrue(Story.Welcomed);
        Assert.Less(Flat(marker.Target.Value - world.dungeonDeepFire), 1f, "puis un premier Sceau");

        // Entrer dans une autre terre change de but ; briser son Sceau mène à son Cœur.
        MovePlayer(world.dungeonDeepWater * 0.7f + Vector3.up * 15f);
        yield return Until(() => Story.Guided.seal == "DeepWater", "terre suivie");
        yield return null;
        Assert.Less(Flat(marker.Target.Value - world.dungeonDeepWater), 1f);
        GameProgress.Data.completedDungeons.Add("DeepWater");
        yield return null;
        yield return null;
        Assert.Less(Flat(marker.Target.Value - world.dungeonWater), 1f);

        foreach (Story.Land land in Story.Lands)
            GameProgress.Data.completedDungeons.Add(land.heart);
        yield return null;
        yield return null;
        Assert.Less(Vector3.Distance(marker.Target.Value, kael.transform.position), 4f, "Kael lance la vague finale");
        GameProgress.Data.waveWon = GameProgress.Data.wentOutside = true;
        yield return null;
        yield return null;
        Assert.IsNull(marker.Target, "plus de repère à la fin");
    }

    /// <summary>Parle à un habitant et donne la réponse voulue à la première question.</summary>
    private IEnumerator Answer(Func<NPC, bool> who, int choice)
    {
        var dialogue = Object.FindAnyObjectByType<DialogueSystem>();
        const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(DialogueSystem).GetField("currentNPC", hidden).SetValue(dialogue, Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Single(who));
        typeof(DialogueSystem).GetMethod("StartDialogue", hidden).Invoke(dialogue, null);
        var line = typeof(DialogueSystem).GetField("currentLine", hidden);
        while (dialogue.IsInDialogue && ((DialogueLine)line.GetValue(dialogue)).choices.Count == 0)
        {
            int next = ((DialogueLine)line.GetValue(dialogue)).nextDialogueId;
            typeof(DialogueSystem).GetMethod("StopTyping", hidden).Invoke(dialogue, null);
            typeof(DialogueSystem).GetMethod("ShowDialogueLine", hidden).Invoke(dialogue, new object[] { next });
            yield return null;
        }
        typeof(DialogueSystem).GetMethod("StopTyping", hidden).Invoke(dialogue, null);
        if (dialogue.IsInDialogue)
            typeof(DialogueSystem).GetMethod("SelectChoice", hidden).Invoke(dialogue, new object[] { choice });
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_FamilyMealAndLostWave() => Flatten(FamilySteps());

    private IEnumerator FamilySteps()
    {
        yield return Play(World);
        yield return StartGame();
        GameClock.Source = () => new DateTime(2026, 1, 5, 15, 0, 0);
        int energy = Mind.Energy;
        yield return Answer(n => n.npcName == Story.Mother, 0);
        Assert.AreEqual(energy, Mind.Energy, "pas de repas à 15 h");
        GameClock.Source = () => new DateTime(2026, 1, 5, 19, 30, 0);
        Stats.currentHealth = 10f;
        yield return Answer(n => n.npcName == Story.Mother, 0);
        Assert.AreEqual(energy + Mind.Meal, Mind.Energy);
        Assert.AreEqual(Stats.baseStats.maxHealth, Stats.CurrentHealth, "un repas soigne");
        yield return Answer(n => n.npcName == Story.Mother, 0);
        Assert.AreEqual(energy + Mind.Meal, Mind.Energy, "un seul repas par jour");

        // Sans défense, les ennemis marchent d'eux-mêmes jusqu'au centre et le Refuge finit par tomber.
        foreach (Story.Land land in Story.Lands)
            GameProgress.Data.completedDungeons.Add(land.heart);
        yield return Answer(Story.IsWelcomer, 1);
        Assert.IsNull(FinalWave.Running, "on peut attendre");
        Object.FindAnyObjectByType<DialogueSystem>().EndDialogue();
        yield return Answer(Story.IsWelcomer, 0);
        yield return null;
        yield return null;
        FinalWave wave = FinalWave.Running;
        Assert.AreEqual(FinalWave.StartingCourage, wave.Courage, 1f);
        Assert.IsFalse(WayHome.Allowed, "on ne quitte pas le Refuge pendant la vague");
        MovePlayer(new Vector3(0f, 60f, 0f));
        Object.FindAnyObjectByType<PlayerController>().enabled = false;
        float full = wave.Courage;
        yield return Until(() => wave.Courage < full, "ennemis au centre", 60f);
        typeof(FinalWave).GetProperty("Courage").GetSetMethod(true).Invoke(wave, new object[] { 1f });
        yield return Arrive(House);
        Assert.AreEqual(1, GameProgress.Data.wavesLost);
        Assert.IsTrue(Story.WaveReady, "une autre chance");
        Assert.IsFalse(GameProgress.Data.waveWon);
        Assert.AreEqual(60 + Mind.Energy + 20, FinalWave.StartingCourage, "la défaite rend plus fort");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator House_ShowsEachStep_AndWorldsMix() => Flatten(MixSteps());

    private IEnumerator MixSteps()
    {
        yield return Play(World);
        yield return StartGame();
        var blur = Object.FindAnyObjectByType<Blur>();
        Assert.IsTrue(blur.levels.All(l => l.intruders.All(i => !i.activeSelf)), "reposé, le Refuge n'est que le Refuge");

        // Deux donjons sans dormir : des cartons traînent ; pas encore de porte.
        GameProgress.Data.dungeonsSinceRest = 2;
        GameProgress.Data.energy = 10;
        blur.Refresh(true);
        Assert.IsTrue(blur.levels[0].intruders.Concat(blur.levels[1].intruders).All(i => i.activeSelf));
        Assert.IsTrue(blur.levels[2].intruders.All(i => !i.activeSelf));
        var carton = blur.levels[1].intruders[0].GetComponent<Intruder>();
        Assert.IsFalse(carton.Noticed);
        MovePlayer(carton.transform.position + new Vector3(1.8f, 1f, 0f));
        yield return Until(() => carton.Noticed, "carton remarqué");

        // Chez lui, rien n'a encore bougé, mais l'herbe pousse et la musique traverse le mur.
        yield return Travel(House);
        yield return Wait(0.5f);
        var life = Object.FindAnyObjectByType<RealLife>();
        blur = HomeLife.Instance.blur;
        Assert.AreEqual(0, life.Shown);
        Assert.AreEqual(0f, life.Opening);
        Assert.IsTrue(life.steps.All(s => s.before.All(g => g.activeSelf) && s.after.All(g => !g.activeSelf)));
        Assert.IsTrue(blur.levels[1].intruders.All(i => i.activeSelf));
        Assert.IsTrue(blur.otherWorld.isPlaying && blur.otherWorld.volume > 0f);

        // L'ombre n'apparaît qu'au bout de la fuite, et s'efface quand on l'approche.
        GameObject shade = blur.levels[2].intruders[0];
        Assert.IsFalse(shade.activeSelf);
        GameProgress.Data.dungeonsSinceRest = 3;
        blur.Refresh(true);
        Assert.IsTrue(shade.activeSelf);
        var walker = Object.FindAnyObjectByType<DualAnimPlayerController>();
        yield return null;
        walker.GetComponent<CharacterController>().enabled = false;
        walker.enabled = false;
        walker.transform.position = shade.transform.position + new Vector3(-0.5f, 0f, 1f);
        yield return Until(() => shade.GetComponentsInChildren<Renderer>().All(r => !r.enabled), "ombre dissipée");

        // Dormir remet chaque monde à sa place.
        HomeLife.Instance.Rest();
        yield return Until(() => Mind.Blur == 0 && blur.levels.All(l => l.intruders.All(i => !i.activeSelf)), "chambre redevenue normale");
        yield return Wait(3f);

        // Trois pas d'un coup : chacun change la maison, l'un après l'autre.
        yield return Travel(World);
        Assert.AreEqual(SoundManager.Instance.MusicVolume, SoundManager.Instance.ambientSource.volume, 0.001f, "musique du Refuge intacte");
        GameProgress.Data.energy = 46;
        yield return Travel(House);
        life = Object.FindAnyObjectByType<RealLife>();
        Assert.AreEqual(0, life.Shown, "rien avant qu'il y pense");
        Time.timeScale = 5f;
        yield return Until(() => life.Shown == 1, "fenêtre");
        yield return Until(() => life.Opening == 1f, "volets ouverts");
        Assert.Greater(life.sunbeam.intensity, 0f);
        // Une autre pensée coupe la file : les pas annoncés ont lieu quand même.
        HomeLife.Instance.Think("...");
        Assert.AreEqual(3, life.Shown);
        Assert.IsTrue(life.steps[2].after.All(g => g.activeSelf) && life.steps[2].before.All(g => !g.activeSelf));
        Assert.IsTrue(life.steps[3].after.All(g => !g.activeSelf));
        Time.timeScale = 1f;

        // Et cela reste, au retour suivant.
        yield return Travel(World);
        yield return Travel(House);
        life = Object.FindAnyObjectByType<RealLife>();
        Assert.AreEqual(3, life.Shown);
        Assert.AreEqual(1f, life.Opening);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator House_OpensTheStory_WithAPhoneHeCannotAnswer() => Flatten(OpeningSteps());

    private IEnumerator OpeningSteps()
    {
        yield return Play(World);
        yield return Press(Key.Enter);
        yield return Press(Key.Enter);
        yield return Until(() => SceneManager.GetActiveScene().name == House && !ScreenFader.IsFading, "début dans la chambre");
        Assert.AreEqual("Player", GameInput.FindPlayerInput().currentActionMap.name);
        yield return Until(() => FamilyCall.Ringing, "le téléphone sonne");
        yield return Wait(0.3f);
        HomeSpot phone = Object.FindObjectsByType<HomeSpot>(FindObjectsSortMode.None).Single(h => h.isPhone);
        StringAssert.Contains("répondre", phone.Action);
        yield return Press(Key.E);
        Assert.IsFalse(ScreenFader.IsFading);
        Assert.IsTrue(FamilyCall.Ringing, "il n'arrive pas à répondre");
        yield return Until(() => !FamilyCall.Ringing, "le téléphone se tait");
        Assert.AreEqual(0, GameProgress.Data.callsReceived, "cet appel ne compte pas");
        Assert.IsTrue(string.IsNullOrEmpty(GameProgress.Data.voicemail));

        // Le bureau mène au Refuge, et le début ne se rejoue pas.
        yield return Press(Key.E);
        yield return Arrive(World);
        yield return Travel(House);
        yield return Wait(2.5f);
        Assert.IsFalse(FamilyCall.Ringing);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator House_FamilyCalls_AreAnsweredOrMissed() => Flatten(CallSteps());

    private IEnumerator CallSteps()
    {
        yield return Play(World);
        yield return StartGame();
        GameProgress.Data.welcomed = true;
        GameClock.Source = () => new DateTime(2026, 1, 5, 3, 0, 0);
        GameProgress.Data.awaySinceCall = FamilyCall.FirstDelay;
        yield return Wait(0.5f);
        Assert.IsFalse(FamilyCall.Ringing, "personne n'appelle à 3 h du matin");
        GameClock.Source = () => new DateTime(2026, 1, 5, 15, 0, 0);
        yield return Until(() => FamilyCall.Ringing, "premier appel");
        Assert.AreEqual("maman", FamilyCall.Caller);

        // Un appui bref ne suffit pas ; maintenir ramène à la maison, où ça sonne encore.
        yield return Press(Key.H);
        yield return Wait(0.3f);
        Assert.IsFalse(ScreenFader.IsFading);
        Hold(Key.H);
        yield return Until(() => ScreenFader.IsFading, "retour choisi");
        Hold();
        yield return Arrive(House);
        Assert.IsTrue(FamilyCall.Ringing);
        int energy = Mind.Energy;
        HomeSpot phone = Object.FindObjectsByType<HomeSpot>(FindObjectsSortMode.None).Single(h => h.isPhone);
        Assert.AreEqual("répondre à maman", phone.Action);
        // Dès l'arrivée, devant le bureau, la touche décroche au lieu de renvoyer au Refuge.
        yield return Press(Key.E);
        Assert.IsFalse(ScreenFader.IsFading);
        Assert.IsFalse(FamilyCall.Ringing);
        Assert.AreEqual(1, GameProgress.Data.callsAnswered);
        Assert.AreEqual(energy + Mind.Call, Mind.Energy);
        Assert.AreEqual(phone.action, phone.Action);

        // La même touche fait avancer la conversation, sans la couper ni renvoyer au Refuge.
        Assert.IsTrue(HomeLife.Instance.Talking);
        for (int i = 0; i < 12 && HomeLife.Instance.Talking; i++)
        {
            Assert.IsFalse(ScreenFader.IsFading);
            yield return Press(Key.E);
            yield return Wait(0.9f);
        }
        Assert.IsFalse(HomeLife.Instance.Talking, "conversation terminée");
        Assert.IsFalse(ScreenFader.IsFading);

        // Rester au Refuge : l'appel suivant est perdu, il n'en reste qu'un message.
        yield return Travel(World);
        FamilyCall.Instance.Ring();
        Assert.AreEqual("ma sœur", FamilyCall.Caller);
        Time.timeScale = 15f;
        yield return Until(() => !FamilyCall.Ringing, "appel manqué");
        Time.timeScale = 1f;
        Assert.AreEqual(2, GameProgress.Data.callsReceived);
        Assert.AreEqual(1, GameProgress.Data.callsAnswered);
        Assert.AreEqual(energy + Mind.Call, Mind.Energy, "manquer un appel n'est pas puni");
        StringAssert.Contains("ma sœur", GameProgress.Data.voicemail);

        // Rentrer en plein donjon, par la pause : le donjon n'est pas validé.
        GameProgress.CurrentDungeon = Story.Lands[2].seal;
        yield return Travel(Story.Lands[2].sealRoom);
        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause");
        yield return Wait(0.3f);
        var menu = Object.FindAnyObjectByType<PauseMenuManager>();
        Assert.IsFalse(menu.pauseMenuButtons.Any(b => b.name == "Carte"), "pas de carte dans un donjon");
        menu.pauseMenuButtons.Single(b => b.name == "Rentrer chez moi").onClick.Invoke();
        yield return Arrive(House);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsNull(GameProgress.CurrentDungeon);
        Assert.IsEmpty(GameProgress.Data.completedDungeons);
        Assert.IsTrue(string.IsNullOrEmpty(GameProgress.Data.voicemail), "message écouté");
        Assert.IsFalse(WayHome.Allowed, "déjà chez lui");
    }

    private static float Alpha(string name) => GameObject.Find(name).GetComponent<CanvasGroup>().alpha;

    [UnityTest, Timeout(180000)]
    public IEnumerator House_InterfaceShowsOnlyWhatMatters() => Flatten(HouseInterfaceSteps());

    private IEnumerator HouseInterfaceSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel(House);
        Assert.IsNull(Object.FindAnyObjectByType<GameHud>(), "ni vie, ni or, ni arme chez lui");
        Assert.AreEqual(0f, Alpha("State"), "rien de permanent à l'écran");

        // La touche des statistiques montre où il en est, puis l'écran se vide.
        yield return Press(Key.Tab);
        yield return Wait(0.5f);
        Assert.AreEqual(1f, Alpha("State"));
        Assert.IsFalse(PlayerStatsUIManager.IsOpen, "pas de fiche de combat");
        yield return Wait(6.5f);
        Assert.AreEqual(0f, Alpha("State"));

        // Ranger la montre aussi.
        var pickup = Object.FindAnyObjectByType<AchievementPickup>();
        pickup.Collect();
        HomeLife.Instance.OnTidied(pickup.transform.position);
        yield return Wait(0.5f);
        Assert.AreEqual(1f, Alpha("State"));

        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause");
        yield return Wait(0.3f);
        Object.FindAnyObjectByType<PauseMenuManager>().OnControlsButton();
        yield return Wait(0.2f);
        foreach (var label in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
        {
            if (!label.GetComponentInParent<Canvas>().isActiveAndEnabled)
                continue;
            Assert.AreEqual(RealStyle.Font, label.font, $"police du Refuge chez lui : {label.name}");
            StringAssert.DoesNotContain("Attaquer", label.text);
        }
        foreach (var image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsSortMode.None))
            Assert.IsFalse(image.GetComponentInParent<Canvas>().isActiveAndEnabled && image.sprite != null && (image.sprite == UITheme.Get.panel || image.sprite == UITheme.Get.plank),
                $"cadre du Refuge chez lui : {image.name}");
        yield return Press(Key.Escape);
        yield return Press(Key.Escape);
        yield return Until(() => !SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause fermée");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator World_InterfaceAppearsOnlyWhenUseful() => Flatten(WorldInterfaceSteps());

    private IEnumerator WorldInterfaceSteps()
    {
        yield return Play(World);
        yield return Wait(6f); // un vrai joueur s'attarde sur le menu
        yield return StartGame();
        yield return Until(() => Alpha("HP") == 1f && Alpha("Purse") == 1f, "tout se présente en arrivant", 2f);
        string[] all = { "HP", "Stamina", "Purse", "Skill", "Activequest" };
        yield return Until(() => all.All(n => Alpha(n) == 0f), "au calme, tout s'efface", 20f);

        // Un nom pend à l'enseigne ; une pensée s'écrit sur le parchemin.
        var notice = QuestManager.Instance.questNotificationPanel.GetComponent<UnityEngine.UI.Image>();
        QuestManager.Instance.ShowQuestNotification("« Une chose à la fois. C'est tout ce que j'avais à faire : une chose à la fois. »");
        Assert.AreEqual(UITheme.Get.panel, notice.sprite);
        QuestManager.Instance.ShowQuestNotification("Annonce");
        Assert.AreEqual(UITheme.Get.sign, notice.sprite);
        StringAssert.StartsWith("Parle à " + Story.Welcomer, GameObject.Find("GoalBar").GetComponentInChildren<TMPro.TMP_Text>().text,
            "une seule ligne dit quoi faire");
        yield return Wait(3f);
        Assert.AreEqual(1f, Alpha("Notification"), "une annonce reste nette le temps d'être lue");
        yield return Wait(2.5f);
        Assert.AreEqual(0f, Alpha("Notification"));

        Stats.AddGold(10);
        yield return Wait(0.5f);
        Assert.AreEqual(1f, Alpha("Purse"), "l'or gagné se montre");
        Assert.AreEqual(0f, Alpha("HP"));

        Stats.currentHealth = 40f;
        yield return Wait(0.5f);
        Assert.AreEqual(1f, Alpha("HP"), "blessé, il voit sa vie");
        yield return Wait(4f);
        Assert.AreEqual(1f, Alpha("HP"), "et tant qu'il l'est");
        Stats.currentHealth = Stats.baseStats.maxHealth;
        yield return Until(() => all.All(n => Alpha(n) == 0f), "guéri", 12f);

        yield return Press(Key.Tab);
        yield return Wait(0.5f);
        Assert.IsTrue(PlayerStatsUIManager.IsOpen);
        Assert.IsTrue(all.All(n => Alpha(n) == 1f), "la fiche du héros montre tout");
        yield return Press(Key.Tab);
        yield return Until(() => all.All(n => Alpha(n) == 0f), "fiche fermée", 5f);
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    private static void KillAll()
    {
        for (int pass = 0; pass < 2; pass++) // la Ribambelle laisse des petites
            foreach (var enemy in Object.FindObjectsByType<EnemyBody>(FindObjectsSortMode.None))
                enemy.TakeDamage(100000);
    }

    /// <summary>Rend leur conduite ordinaire aux espèces de la salle.</summary>
    private static void Calm()
    {
        foreach (var trait in Object.FindObjectsByType<MonsterTrait>(FindObjectsSortMode.None))
            Object.DestroyImmediate(trait);
    }

    /// <summary>Accomplit l'objectif de la salle par ses propres règles : vagues, cristaux ou runes.</summary>
    private IEnumerator ReachGoals()
    {
        RoomGoal goal = RoomGoal.Current;
        if (goal == null)
            yield break;

        if (goal.reward != null)
            Assert.IsFalse(goal.reward.activeInHierarchy, "le coffre reste caché jusqu'à la fin");
        if (goal is RuneSequence runes)
        {
            // Une erreur réveille un gardien et recommence la manche, sans bloquer l'énigme.
            yield return Until(() => runes.Expected >= 0, "runes montrées");
            MovePlayer(runes.plates[(runes.Expected + 1) % runes.plates.Length].transform.position + Vector3.up * 1.2f);
            yield return Until(() => runes.Expected < 0, "erreur signalée");
            yield return Wait(0.2f);
            Assert.AreEqual(1, Object.FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None).Length, "gardien réveillé");
        }

        float limit = Time.realtimeSinceStartup + 90f;
        while (!goal.IsDone && Time.realtimeSinceStartup < limit)
        {
            if (goal is WaveArena)
                KillAll();
            else if (goal is CrystalGate)
                MovePlayer(Object.FindAnyObjectByType<Crystal>().transform.position);
            else if (goal is RuneSequence puzzle && puzzle.Expected >= 0)
                MovePlayer(puzzle.plates[puzzle.Expected].transform.position + Vector3.up * 1.2f);
            Stats.currentHealth = Stats.baseStats.maxHealth;
            yield return Wait(0.3f);
        }
        Assert.IsTrue(goal.IsDone, goal.Objective);
        if (goal.reward != null)
            Assert.IsTrue(goal.reward.activeInHierarchy, "coffre révélé");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator TrapRoom_HurtsButCanBeDashed() => Flatten(TrapSteps());

    private IEnumerator TrapSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel("DonjonPieges");
        Assert.Greater(Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).Length, 10);
        var player = Object.FindAnyObjectByType<PlayerController>();

        Hazard spikes = Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None).First(h => h.snaps);
        Vector3 tile = spikes.transform.position;
        int health = Stats.CurrentHealth;
        MovePlayer(new Vector3(tile.x, 1.2f, tile.z));
        yield return Until(() => Stats.CurrentHealth < health, "piqué par les pics", 6f);
        Assert.AreEqual(health - Mathf.RoundToInt(spikes.damage * (1f - Hero.Current.armor)), Stats.CurrentHealth);

        // Les ennemis et les coffres de la salle sont accessibles depuis l'entrée.
        MovePlayer(new Vector3(0f, 1.2f, 0f));
        var path = new UnityEngine.AI.NavMeshPath();
        foreach (var chest in Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
        {
            UnityEngine.AI.NavMesh.SamplePosition(chest.transform.position, out var end, 3f, UnityEngine.AI.NavMesh.AllAreas);
            UnityEngine.AI.NavMesh.SamplePosition(Vector3.zero, out var start, 3f, UnityEngine.AI.NavMesh.AllAreas);
            UnityEngine.AI.NavMesh.CalculatePath(start.position, end.position, UnityEngine.AI.NavMesh.AllAreas, path);
            Assert.AreEqual(UnityEngine.AI.NavMeshPathStatus.PathComplete, path.status);
        }
        Assert.IsFalse(player.IsDashing);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Heroes_FightWithTheirOwnWeaponAndSkill() => Flatten(HeroSteps());

    private IEnumerator HeroSteps()
    {
        yield return Play(World);
        yield return Press(Key.Enter);
        Assert.IsTrue(HeroSelect.IsOpen, "le choix du héros précède la première partie");
        yield return Press(Key.RightArrow);
        yield return Press(Key.Enter);
        Assert.IsTrue(GameFlow.Opening, "une nouvelle partie commence dans la chambre");
        yield return LeaveOpening(World);
        yield return Until(() => !SceneManager.GetSceneByName("MenuScene").isLoaded, "menu fermé");
        Assert.AreEqual(Hero.Archer, Hero.Current.id);
        Assert.AreEqual("Arc", Stats.equippedWeapon.weaponName);

        yield return Travel("DonjonMob");
        Assert.AreEqual(Hero.Archer, Hero.Current.id, "la classe suit le joueur");
        foreach (var other in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            other.gameObject.SetActive(false);
        Calm();
        var enemies = Object.FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None);
        foreach (var other in enemies.Skip(1))
            other.gameObject.SetActive(false);
        MeleeEnemyController target = enemies[0];
        target.agent.enabled = false;
        target.enabled = false;
        var health = typeof(MeleeEnemyController).GetField("currentHealth", BindingFlags.Instance | BindingFlags.NonPublic);
        health.SetValue(target, 100000);

        // L'espace le plus dégagé autour du joueur, pour que rien n'arrête les tirs.
        var player = Object.FindAnyObjectByType<PlayerController>();
        Vector3 ahead = Enumerable.Range(0, 16).Select(i => Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward)
            .OrderByDescending(d => Physics.SphereCast(player.transform.position + d, 0.3f, d, out var wall, 12f) ? wall.distance : 12f).First();
        foreach (Hero hero in Hero.All)
        {
            Stats.ChooseHero(hero.id);
            Assert.AreEqual(hero.weapons[0], Stats.equippedWeapon.weaponName);
            yield return Wait(0.3f);
            Assert.AreEqual(1, player.GetComponentsInChildren<HeroRig>().Length, "un seul modèle affiché");
            Stats.currentStamina = Stats.baseStats.maxStamina;
            foreach (bool skill in new[] { false, true })
            {
                target.transform.position = player.transform.position + ahead * 1.8f - Vector3.up;
                player.transform.rotation = Quaternion.LookRotation(ahead);
                Physics.SyncTransforms();
                int before = (int)health.GetValue(target);
                if (skill)
                {
                    typeof(PlayerController).GetField("skillReadyTime", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, 0f);
                    Assert.IsTrue(player.UseSkill(), $"compétence de {hero.id}");
                    Assert.IsFalse(player.UseSkill(), "pas deux fois de suite");
                }
                else
                {
                    typeof(PlayerController).GetMethod("HandleAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
                }
                yield return Until(() => (int)health.GetValue(target) < before, $"{hero.id} touche (compétence : {skill})", 3f);
                yield return Wait(1.2f);
            }
            foreach (string name in hero.weapons.Skip(1))
            {
                Stats.EquipWeapon(Stats.GetWeaponByName(name));
                Assert.AreEqual(name, Stats.equippedWeapon.weaponName);
                Stats.currentStamina = Stats.baseStats.maxStamina;
                target.transform.position = player.transform.position + ahead * 1.8f - Vector3.up;
                player.transform.rotation = Quaternion.LookRotation(ahead);
                Physics.SyncTransforms();
                yield return Wait(0.3f);
                int before = (int)health.GetValue(target);
                typeof(PlayerController).GetMethod("HandleAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
                yield return Until(() => (int)health.GetValue(target) < before, $"{name} touche", 3f);
                yield return Wait(1.2f);
            }
        }
    }

    private static int CollectAll()
    {
        Collectible[] items = Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None);
        foreach (Collectible item in items)
            item.Collect(Stats);
        return items.Length;
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Sound_SurvivesEveryScene_AndVolumesAreIndependent() => Flatten(SoundSteps());

    private IEnumerator SoundSteps()
    {
        yield return Play(World);
        yield return StartGame();
        SoundManager sound = SoundManager.Instance;
        float music = sound.MusicVolume, effects = sound.EffectsVolume, voice = sound.VoiceVolume;
        try
        {
            Assert.AreEqual(4, new[] { sound.ambientSource, sound.musicSource, sound.effectsSource, sound.voiceSource }.Distinct().Count());
            sound.SetEffectsVolume(0.8f);
            sound.SetVoiceVolume(0.6f);
            sound.SetMusicVolume(0f);
            Assert.AreEqual(0f, sound.ambientSource.volume);
            Assert.AreEqual(0.8f, sound.effectsSource.volume, 0.001f, "couper la musique ne doit pas couper les bruitages");
            Assert.AreEqual(0.6f, sound.voiceSource.volume, 0.001f);
        }
        finally
        {
            sound.SetMusicVolume(music);
            sound.SetEffectsVolume(effects);
            sound.SetVoiceVolume(voice);
        }

        foreach (var clip in typeof(SoundManager).GetFields().Where(f => f.FieldType == typeof(AudioClip)))
            Assert.IsTrue((AudioClip)clip.GetValue(sound), $"son absent : {clip.Name}");

        foreach (string scene in new[] { House, World, "Armure enigme", "DonjonMob", "MirrorScene 1", "MirrorScene 2", House })
        {
            yield return Travel(scene);
            sound = SoundManager.Instance;
            Assert.IsTrue(sound && sound.effectsSource && sound.voiceSource, $"sources détruites dans {scene}");
            Assert.IsTrue(sound.ambientSource.isPlaying && sound.ambientSource.clip != null, $"pas de musique dans {scene}");
        }
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator House_PauseSaves_AndPickupCounterStaysRight() => Flatten(HouseSteps());

    private IEnumerator HouseSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel(House);
        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause ouverte dans la maison");
        yield return Wait(0.3f);
        var menu = Object.FindAnyObjectByType<PauseMenuManager>();
        var label = menu.pauseMenuButtons[3].GetComponentInChildren<TMPro.TMP_Text>();
        string text = label.text;
        menu.OnSaveButton();
        yield return null;
        Assert.AreNotEqual(text, label.text, "la sauvegarde doit être confirmée à l'écran");
        yield return Until(() => label.text == text, "fin du message", 4f);
        yield return Press(Key.Escape);
        yield return Until(() => !SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause fermée");

        var pickups = Object.FindObjectsByType<AchievementPickup>(FindObjectsSortMode.None);
        int left = pickups.Length;
        Assert.AreEqual(left, AchievementPickup.Remaining);
        foreach (var pickup in pickups.Take(7))
            pickup.Collect();
        yield return Travel(World);
        yield return Travel(House);
        Assert.AreEqual(left - 7, Object.FindObjectsByType<AchievementPickup>(FindObjectsSortMode.None).Length);
        Assert.AreEqual(left - 7, AchievementPickup.Remaining);

        // La moitié rangée ouvre les portes, tout ranger rapporte la récompense une seule fois.
        HomeLife home = HomeLife.Instance;
        Assert.IsTrue(home.doors.All(d => d.activeSelf), "portes fermées au début");
        int gold = Stats.baseStats.gold;
        foreach (var pickup in Object.FindObjectsByType<AchievementPickup>(FindObjectsSortMode.None))
        {
            pickup.Collect();
            home.OnTidied(pickup.transform.position);
        }
        Assert.IsTrue(home.doors.All(d => !d.activeSelf), "portes ouvertes");
        Assert.AreEqual(gold + HomeLife.TidyGold, Stats.baseStats.gold);
        home.OnTidied(Vector3.zero);
        Assert.AreEqual(gold + HomeLife.TidyGold, Stats.baseStats.gold);

        // Le lit : repos valable pour la sortie suivante.
        home.Rest();
        yield return Until(() => GameProgress.Data.rested, "repos", 4f);
        yield return Wait(2.2f);
        yield return Travel(World);
        Assert.IsTrue(GameProgress.Data.rested);
        yield return Travel(House);
        Assert.IsFalse(GameProgress.Data.rested);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Combat_GuardHitsStunAndLock() => Flatten(CombatSteps());

    private IEnumerator CombatSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel("DonjonMob");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var melees = Object.FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None);
        var spider = Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None)[0];
        Assert.Greater(Object.FindObjectsByType<MonsterTrait>(FindObjectsSortMode.None).Length, 1, "des espèces de la terre dans la salle");
        Calm();

        // Garde : bloque dès le premier coup, plus rien une fois relâchée.
        int hit = Mathf.RoundToInt(10 * (1f - Hero.Current.armor));
        Assert.Less(hit, 10, "l'armure du chevalier absorbe une part du coup");
        int health = Stats.CurrentHealth;
        Assert.IsFalse(player.TakeDamage(10));
        Assert.AreEqual(health - hit, Stats.CurrentHealth);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
        yield return Until(() => Get<bool>(player, "isParrying"), "garde levée");
        health = Stats.CurrentHealth;
        typeof(PlayerController).GetField("parryStartTime", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, Time.time);
        Assert.IsTrue(player.TakeDamage(10), "un coup reçu juste après la garde est paré");
        yield return Wait(0.7f);
        Assert.IsFalse(player.TakeDamage(10), "trop tard pour parer, mais bloqué");
        Assert.GreaterOrEqual(Stats.CurrentHealth, health);
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return Until(() => !Get<bool>(player, "isParrying"), "garde baissée");
        health = Stats.CurrentHealth;
        player.TakeDamage(10);
        Assert.AreEqual(health - hit, Stats.CurrentHealth, "la garde relâchée ne protège plus");
        InputSystem.RemoveDevice(mouse);

        // Un tir ne blesse qu'une fois, même s'il touche plusieurs colliders du joueur.
        yield return Wait(0.8f);
        health = Stats.CurrentHealth;
        var shot = Object.Instantiate(spider.projectilePrefab, player.transform.position, Quaternion.identity).GetComponent<Projectile>();
        int shotDamage = Mathf.RoundToInt(shot.damage * (1f - Hero.Current.armor));
        yield return Until(() => shot == null, "tir reçu", 3f);
        Assert.AreEqual(health - shotDamage, Stats.CurrentHealth);

        // Deux coups rapprochés ne figent pas l'ennemi.
        MeleeEnemyController first = melees[0];
        float speed = first.agent.speed;
        first.TakeDamage(1, Vector3.forward, 0.1f);
        yield return Wait(0.2f);
        first.TakeDamage(1, Vector3.forward, 0.1f);
        yield return Wait(1.3f);
        Assert.Greater(first.agent.speed, 0f, $"vitesse initiale {speed}");
        Assert.IsFalse(Get<bool>(first, "isInKnockback"));

        // Un ennemi tué pendant son étourdissement reste mort.
        first.Stun(0.5f);
        yield return Wait(0.1f);
        first.TakeDamage(100000);
        yield return Wait(1f);
        Assert.IsTrue(first.IsDead);

        // Verrouillage : la mort de la cible passe à la suivante, puis libère.
        MeleeEnemyController[] near = { melees[1], melees[2] };
        foreach (var other in melees.Skip(3))
            other.gameObject.SetActive(false);
        foreach (var other in Object.FindObjectsByType<EnemyController>(FindObjectsSortMode.None))
            other.gameObject.SetActive(false);
        Vector3 ahead = Camera.main.transform.forward;
        ahead.y = 0f;
        for (int i = 0; i < near.Length; i++)
        {
            near[i].agent.enabled = false;
            near[i].enabled = false;
            near[i].transform.position = player.transform.position + ahead.normalized * (3f + i) - Vector3.up;
        }
        Physics.SyncTransforms();
        yield return null;
        yield return Press(Key.F);
        Assert.IsNotNull(player.currentTarget, "cible verrouillée");
        Assert.IsNotNull(Object.FindAnyObjectByType<LockMarker>(), "repère visible");
        var locked = player.currentTarget.GetComponent<MeleeEnemyController>();
        locked.gameObject.SetActive(false);
        Object.Destroy(locked.gameObject);
        yield return Wait(0.1f);
        var next = near.Single(e => e != null);
        Assert.AreEqual(next.transform, player.currentTarget, "passe à l'ennemi suivant");
        Object.Destroy(next.gameObject);
        yield return Wait(0.1f);
        Assert.IsNull(player.currentTarget);
        Assert.IsNull(Object.FindAnyObjectByType<LockMarker>(), "repère masqué");
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Guardian_WarnsStrikesAndIgnites() => Flatten(GuardianSteps());

    private IEnumerator GuardianSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel("DonjonArene");
        var arena = Object.FindAnyObjectByType<WaveArena>();
        arena.waves = new[] { new WaveArena.Wave { guardian = true } };
        yield return Until(() => Object.FindAnyObjectByType<GuardianBoss>() != null, "gardien apparu");
        var boss = Object.FindAnyObjectByType<GuardianBoss>();
        var body = boss.GetComponent<MeleeEnemyController>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        Stats.baseStats.maxHealth = 100000;
        Stats.currentHealth = 100000f;

        // Une zone laisse le temps de fuir, blesse qui reste, épargne qui sort ou esquive.
        boss.StopAllCoroutines();
        body.agent.enabled = false;
        body.enabled = false;
        boss.transform.position += Vector3.up * 50f;
        yield return Wait(1f);
        foreach (DangerZone old in Object.FindObjectsByType<DangerZone>(FindObjectsSortMode.None))
            Object.Destroy(old.gameObject);
        IEnumerator Zone(Vector3 away, float delay = 0.4f)
        {
            yield return Wait(0.7f); // la courte invulnérabilité du coup précédent
            Stats.currentHealth = 100000f;
            DangerZone zone = DangerZone.Warn(body, player.transform.position - Vector3.up + away, 3f, delay, 1000, Color.red);
            yield return Wait(delay * 0.5f);
            Assert.AreEqual(100000, Stats.CurrentHealth, "rien avant la fin de l'annonce");
            yield return Until(() => zone == null, "zone éclatée", 5f);
        }
        int whole = 100000 - Mathf.RoundToInt(1000 * (1f - Hero.Current.armor));
        int half = 100000 - Mathf.RoundToInt(500 * (1f - Hero.Current.armor));
        yield return Zone(Vector3.zero);
        Assert.AreEqual(whole, Stats.CurrentHealth, 1, "au centre");
        yield return Zone(Vector3.right * 4f);
        Assert.AreEqual(100000, Stats.CurrentHealth, "hors du cercle");
        FieldInfo dashing = typeof(PlayerController).GetField("isDashing", BindingFlags.Instance | BindingFlags.NonPublic);
        dashing.SetValue(player, true);
        yield return Zone(Vector3.zero);
        Assert.AreEqual(100000, Stats.CurrentHealth, "pendant une esquive");
        dashing.SetValue(player, false);
        Mouse mouse = InputSystem.AddDevice<Mouse>();
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Right));
        yield return Until(() => Get<bool>(player, "isParrying"), "garde levée");
        yield return Zone(Vector3.zero);
        Assert.AreEqual(half, Stats.CurrentHealth, 1, "la garde n'arrête que la moitié");
        InputSystem.QueueStateEvent(mouse, new MouseState());
        yield return Until(() => !Get<bool>(player, "isParrying"), "garde baissée");
        InputSystem.RemoveDevice(mouse);
        Object.Destroy(boss.gameObject);

        // Le combat : annonces, résistance, essoufflement, embrasement, puis la mort éteint tout.
        // Une arène neuve : la première est gagnée dès que son gardien disparaît.
        GameProgress.CurrentDungeon = null;
        yield return Travel(World);
        yield return Travel("DonjonArene");
        Object.FindAnyObjectByType<WaveArena>().waves = new[] { new WaveArena.Wave { guardian = true } };
        yield return Until(() => Object.FindAnyObjectByType<GuardianBoss>() != null, "second gardien");
        boss = Object.FindAnyObjectByType<GuardianBoss>();
        body = boss.GetComponent<MeleeEnemyController>();
        Stats.baseStats.maxHealth = 100000;
        Stats.currentHealth = 100000f;
        Assert.AreEqual(1f, body.HealthRatio, "toute sa vie au départ");
        Assert.AreEqual(1200, body.maxHealth, "le premier gardien");
        Assert.AreEqual(20, body.damage);
        body.TakeDamage(1, Vector3.forward, 1f);
        Assert.IsFalse(Get<bool>(body, "isInKnockback"), "un coup ordinaire ne l'arrête pas");
        yield return Until(() => Object.FindAnyObjectByType<DangerZone>() != null, "première annonce", 10f);
        body.Stun(1f);
        yield return null;
        Assert.IsFalse(body.IsStunned, "une attaque lancée ne s'arrête plus");
        yield return Until(() => boss.Breathless, "essoufflé", 10f);
        body.TakeDamage(1, Vector3.forward, 0.1f);
        Assert.IsTrue(Get<bool>(body, "isInKnockback"), "à bout de souffle, il encaisse");
        Assert.IsFalse(boss.Enraged);
        body.TakeDamage(Mathf.CeilToInt(body.maxHealth * 0.5f));
        yield return Until(() => boss.Enraged, "embrasé à mi-vie", 10f);
        StringAssert.Contains("cercles", RoomGoal.Current.Objective);
        yield return Until(() => Object.FindObjectsByType<DangerZone>(FindObjectsSortMode.None).Length >= ((AngerGuardian)boss).emberCount, "braises annoncées", 10f);
        yield return Until(() => boss.Breathless, "il souffle encore après l'enchaînement", 15f);
        Assert.IsTrue(body.agent.isOnNavMesh, "il est bien retombé au sol");
        body.TakeDamage(100000);
        yield return Wait(0.3f);
        Assert.IsNull(Object.FindAnyObjectByType<DangerZone>(), "les zones s'éteignent avec lui");
        yield return Until(() => Object.FindAnyObjectByType<WaveArena>().IsDone, "arène gagnée", 10f);
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator Camera_KeepsHeroInSight_AgainstWalls() => Flatten(CameraWallSteps());

    private IEnumerator CameraWallSteps()
    {
        yield return Play(World);
        yield return StartGame();
        foreach (string room in new[] { Story.Arena, "DonjonCristaux" })
        {
            yield return Travel(room);
            WaveArena arena = Object.FindAnyObjectByType<WaveArena>();
            if (arena != null)
                arena.StopAllCoroutines();
            foreach (var enemy in Object.FindObjectsByType<UnityEngine.AI.NavMeshAgent>(FindObjectsSortMode.None))
                enemy.gameObject.SetActive(false);
            yield return null;
            Transform hero = Object.FindAnyObjectByType<PlayerController>().transform;
            Vector3 start = hero.position;
            Assert.AreEqual(CameraClearFlags.SolidColor, Camera.main.clearFlags, $"{room} : pas de ciel derrière les murs");
            for (int angle = 0; angle < 360; angle += 90)
            {
                // Dos au mur, la caméra derrière lui.
                Vector3 back = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Assert.IsTrue(Physics.Raycast(start, back, out RaycastHit wall, 80f, 1, QueryTriggerInteraction.Ignore), $"{room} : mur à {angle}°");
                Vector3 spot = wall.point - back * 0.8f;
                spot.y = start.y;
                MovePlayer(spot);
                var lens = Object.FindAnyObjectByType<Cinemachine.CinemachineFreeLook>();
                lens.ForceCameraPosition(spot + back * 5f + Vector3.up * 2.5f, Quaternion.LookRotation(-back));
                yield return Wait(1.2f);
                Assert.IsTrue(hero != null, $"{room}, {angle}° : toujours dans la salle, pas dans {SceneManager.GetActiveScene().name}");
                Vector3 eye = Camera.main.transform.position, toHero = hero.position + Vector3.up * 0.3f - eye;
                Assert.Greater(toHero.magnitude, 2.2f, $"{room}, {angle}° : la caméra ne se colle pas au héros");
                bool hidden = Physics.Raycast(eye, toHero, out RaycastHit cover, toHero.magnitude - 0.6f, 1, QueryTriggerInteraction.Ignore)
                    && !cover.collider.CompareTag("Player");
                Assert.IsFalse(hidden, $"{room}, {angle}° : {(hidden ? cover.collider.name : "")} cache le héros");
            }
        }
    }

    [UnityTest, Timeout(120000)]
    public IEnumerator Guardian_PouncesOnWhoStaysFar() => Flatten(PounceSteps());

    private IEnumerator PounceSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Travel(Story.Arena);
        Object.FindAnyObjectByType<WaveArena>().waves = new[] { new WaveArena.Wave { guardian = true } };
        yield return Until(() => Object.FindAnyObjectByType<GuardianBoss>() != null, "gardien apparu", 10f);
        var boss = Object.FindAnyObjectByType<GuardianBoss>();
        boss.farPatience = 0.5f;
        Vector3 far = Vector3.zero;
        for (int a = 0; a < 360 && far == Vector3.zero; a += 15)
            if (UnityEngine.AI.NavMesh.SamplePosition(boss.transform.position + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 11f, out var hit, 0.5f, UnityEngine.AI.NavMesh.AllAreas))
                far = hit.position;
        Assert.AreNotEqual(Vector3.zero, far);
        MovePlayer(far + Vector3.up * 1.2f);
        yield return Until(() => Object.FindAnyObjectByType<DangerZone>() != null, "bond annoncé", 3f);
        var zone = Object.FindAnyObjectByType<DangerZone>();
        Assert.AreEqual(boss.pounceRadius, zone.Radius, "un bond, avant même sa première attaque");
        Assert.IsTrue(zone.Contains(Stats.transform.position), "il vise le héros");
        yield return Until(() => zone == null, "retombé", 3f);
        Assert.Less(Vector3.Distance(boss.transform.position, Stats.transform.position), 4f, "la distance ne protège plus");
    }

    [UnityTest, Timeout(240000)]
    public IEnumerator Guardian_OfEachEmotion_HasItsOwnAttacks([Values(1, 2, 3)] int land) => Flatten(EmotionGuardianSteps(Story.Lands[land]));

    private IEnumerator EmotionGuardianSteps(Story.Land land)
    {
        yield return Play(World);
        yield return StartGame();
        GameProgress.CurrentDungeon = land.heart;
        GameProgress.CompleteRoom(land.heartRoom);
        // Un, deux, puis trois Cœurs déjà ranimés.
        int hearts = Array.IndexOf(Story.Lands, land);
        foreach (Story.Land before in Story.Lands.Take(hearts))
            GameProgress.Data.completedDungeons.Add(before.heart);
        yield return Travel(Story.RoomOf(land.heart));
        Assert.IsNull(RoomGoal.Current.reward, "le coffre revient à la Colère");
        yield return Until(() => Object.FindAnyObjectByType<GuardianBoss>() != null, "gardien apparu", 10f);
        var boss = Object.FindAnyObjectByType<GuardianBoss>();
        var body = boss.GetComponent<MeleeEnemyController>();
        Assert.AreEqual(1200 + 300 * hearts, body.maxHealth, "plus fort à chaque Cœur");
        Assert.AreEqual(20 + 2 * hearts, body.damage);
        Stats.baseStats.maxHealth = 100000;
        Stats.currentHealth = 100000f;
        StringAssert.Contains(land.of, boss.Objective);

        // Chaque attaque laisse toujours, au moment où elle s'annonce, un endroit sûr à portée de course.
        var seen = new HashSet<DangerZone>();
        var shapes = new HashSet<string>();
        int groups = 0;
        IEnumerator Watch(System.Func<bool> until, float limit)
        {
            float end = Time.time + limit;
            while (!until() && Time.time < end)
            {
                Stats.currentHealth = 100000f;
                DangerZone[] zones = Object.FindObjectsByType<DangerZone>(FindObjectsSortMode.None);
                if (zones.Any(z => !seen.Contains(z)))
                {
                    groups++;
                    foreach (DangerZone z in zones)
                    {
                        seen.Add(z);
                        shapes.Add($"{Get<float>(z, "inner") > 0f} {Get<float>(z, "arc")}");
                    }
                    Vector3 hero = Stats.transform.position;
                    float nearest = 100f;
                    for (float r = 0f; r <= 9f; r += 0.5f)
                        for (int a = 0; a < 360; a += 10)
                        {
                            Vector3 place = hero + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                            if (r < nearest && !zones.Any(z => z.Contains(place))
                                && UnityEngine.AI.NavMesh.SamplePosition(place - Vector3.up, out _, 0.5f, UnityEngine.AI.NavMesh.AllAreas))
                                nearest = r;
                        }
                    Assert.Less(nearest, 7.5f, "aucun abri à portée");
                }
                yield return null;
            }
            Assert.IsTrue(until(), "le combat avance");
        }

        yield return Watch(() => boss.Breathless, 15f);
        yield return Watch(() => !boss.Breathless, 5f);
        yield return Watch(() => boss.Breathless, 15f);
        Assert.IsFalse(boss.Enraged);
        Assert.AreEqual(2, shapes.Count, "deux attaques différentes : " + string.Join(", ", shapes));
        body.TakeDamage(Mathf.CeilToInt(body.maxHealth * 0.5f));
        yield return Watch(() => boss.Enraged, 10f);
        StringAssert.DoesNotContain("Vaincs", boss.Objective);
        yield return Watch(() => boss.Breathless, 25f);
        Assert.IsTrue(body.agent.isOnNavMesh);
        Assert.Greater(groups, 3);

        body.TakeDamage(100000);
        yield return Wait(0.3f);
        Assert.IsNull(Object.FindAnyObjectByType<DangerZone>(), "les zones s'éteignent avec lui");
        yield return Until(() => RoomGoal.Current is BiomeHeart, "le Cœur se montre", 15f);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Weapons_CanBeEquippedAndUpgradesMatter() => Flatten(WeaponSteps());

    private IEnumerator WeaponSteps()
    {
        yield return Play(World);
        yield return StartGame();
        ShopManager shop = ShopManager.Instance;
        var visual = Stats.GetComponent<HeroVisual>();
        yield return Wait(0.3f); // délai de répétition de la navigation
        foreach (var config in shop.shopConfigurations.Where(c => c.targetType == ShopManager.ShopConfiguration.TargetType.WeaponStats && c.shopType != "Sword"))
        {
            string user = Hero.All.First(h => h.CanUse(config.targetWeaponName)).id;
            Stats.ChooseHero(Hero.All.First(h => !h.CanUse(config.targetWeaponName)).id);
            Stats.baseStats.gold = 0;
            bool sold = WeaponKind.Of(config.targetWeaponName).price > 0;
            Assert.AreEqual(!sold, Stats.Owns(config.targetWeaponName));
            shop.OpenShop(config.shopType);
            yield return null;
            if (!sold)
                yield return Press(Key.UpArrow); // dernière ligne : équiper ; une arme à acheter y est déjà
            yield return Press(Key.E);
            Assert.AreNotEqual(config.targetWeaponName, Stats.equippedWeapon.weaponName, "arme d'une autre classe refusée");
            yield return Press(Key.Escape);
            yield return Wait(0.25f);

            Stats.ChooseHero(user);
            Stats.EquipWeapon(Stats.GetWeaponByName(Hero.Current.weapons.First(w => w != config.targetWeaponName)));
            shop.OpenShop(config.shopType);
            yield return null;
            if (sold)
            {
                yield return Press(Key.E);
                Assert.IsFalse(Stats.Owns(config.targetWeaponName), "pas d'arme sans or");
                int damage = Stats.GetWeaponByName(config.targetWeaponName).damage;
                Stats.baseStats.gold = 1000;
                shop.BuyItem(config.items[0]);
                Assert.AreEqual(damage, Stats.GetWeaponByName(config.targetWeaponName).damage, "rien à améliorer avant l'achat");
                Assert.AreEqual(1000, Stats.baseStats.gold);
            }
            else
            {
                yield return Press(Key.UpArrow);
            }
            yield return Press(Key.E);
            Assert.AreEqual(config.targetWeaponName, Stats.equippedWeapon.weaponName);
            Assert.AreEqual(sold ? 1000 - WeaponKind.Of(config.targetWeaponName).price : 0, Stats.baseStats.gold);
            Assert.IsNotNull(Get<GameObject>(visual, "model"), $"modèle de {config.targetWeaponName}");
            yield return Press(Key.Escape);
            yield return Wait(0.25f);
        }

        // Le marchand présente ses armes rayon par rayon, et une touche passe de l'une à l'autre en jeu.
        shop.OpenShop("Bow");
        yield return null;
        yield return Press(Key.RightArrow);
        StringAssert.Contains("Arc long", shop.shopTitleText.text);
        yield return Press(Key.Escape);
        yield return Wait(0.25f);
        Stats.ChooseHero(Hero.Archer);
        Assert.AreEqual(5, Stats.UsableWeapons.Count);
        var seen = new HashSet<string>();
        for (int i = 0; i < 5; i++)
        {
            yield return Press(Key.X);
            seen.Add(Stats.equippedWeapon.weaponName);
        }
        CollectionAssert.AreEquivalent(Hero.Current.weapons, seen);

        // Les achats survivent à la sauvegarde.
        var saved = new SaveData();
        Stats.SavePlayerStats(saved);
        Stats.ResetToDefaults();
        Assert.AreEqual(2, Stats.UsableWeapons.Count);
        Stats.LoadPlayerStats(saved);
        Assert.AreEqual(5, Stats.UsableWeapons.Count);

        Stats.ChooseHero(Hero.Archer);
        WeaponStats bow = Stats.GetWeaponByName("Arc");
        Stats.EquipWeapon(bow);
        bow.criticalHitRate = 1f;
        Assert.AreEqual(bow.damage * PlayerStats.CriticalMultiplier, Stats.RollDamage());
        bow.criticalHitRate = 0f;
        Assert.AreEqual(bow.damage, Stats.RollDamage());
        bow.staminaCostReduction = 0.4f;
        Assert.AreEqual(Stats.attackStaminaCost * 0.6f, Stats.AttackCost, 0.001f);

        yield return Travel("DonjonMob");
        Stats.equippedWeapon.criticalHitRate = 0f;
        Assert.AreEqual("Arc", Stats.equippedWeapon.weaponName, "arme conservée");
        var player = Object.FindAnyObjectByType<PlayerController>();
        var enemy = Object.FindObjectsByType<MeleeEnemyController>(FindObjectsSortMode.None)[0];
        enemy.agent.enabled = false;
        enemy.enabled = false;
        // Une direction dégagée : le joueur arrive au milieu de couloirs.
        enemy.gameObject.SetActive(false);
        Vector3 direction = Enumerable.Range(0, 16).Select(i => Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward)
            .First(d => !Physics.SphereCast(player.transform.position + Vector3.up * 0.3f + d, 0.3f, d, out _, 4f));
        enemy.gameObject.SetActive(true);
        player.transform.rotation = Quaternion.LookRotation(direction);
        enemy.transform.position = player.transform.position + direction * 3f - Vector3.up;
        Physics.SyncTransforms();
        int life = Get<int>(enemy, "currentHealth");
        typeof(PlayerController).GetMethod("HandleAttack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
        yield return Until(() => Get<int>(enemy, "currentHealth") < life, "flèche reçue", 3f);
        yield return Wait(0.3f);
        Assert.AreEqual(life - Stats.equippedWeapon.damage, Get<int>(enemy, "currentHealth"), "une flèche ne blesse qu'une fois");
    }

    private static T Get<T>(object target, string field)
    {
        return (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(target);
    }
}
