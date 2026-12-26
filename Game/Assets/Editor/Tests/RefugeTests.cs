using System.Collections;
using System.Linq;
using Cinemachine;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

/// <summary>Le village qui revit, les services, la carte et le confort.</summary>
public partial class GameLoopTests
{
    private static ProgressData Data => GameProgress.Data;

    private static string TextOf(string name) => string.Join("\n", GameObject.Find(name).GetComponentsInChildren<TMP_Text>().Select(t => t.text));

    private static NPC Villager(string name) => Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Single(n => Story.NameOf(n) == name);

    private static void KnowEveryone()
    {
        QuestDataScriptable tour = Resources.LoadAll<QuestDataScriptable>("Quete").Single(q => q.questName == "Tour du monde");
        tour.isStarted = tour.isCompleted = true;
        tour.steps.ForEach(s => s.isStarted = s.isCompleted = true);
        Data.welcomed = true;
    }

    private static int Pieces(string name) => Object.FindAnyObjectByType<Refuge>().transform.Cast<Transform>().Count(t => t.name.StartsWith(name));

    [UnityTest, Timeout(240000)]
    public IEnumerator Village_ComesBackHeartByHeart() => Flatten(VillageSteps());

    private IEnumerator VillageSteps()
    {
        yield return Play(World);
        yield return StartGame();
        Assert.AreEqual(0, Object.FindAnyObjectByType<Refuge>().transform.childCount, "rien n'a encore changé");
        int people = Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Length;
        KnowEveryone();

        var added = new[] { ("Odon", "Lanterne", 6), ("Nell", "Bac", 5), ("Pim", "Mat", 4), ("Ivo", "Moulinet", 8) };
        for (int i = 0; i < added.Length; i++)
        {
            Data.completedDungeons.Add(Story.Lands[i].seal);
            Data.completedDungeons.Add(Story.Lands[i].heart);
            yield return Travel(World);
            (string who, string piece, int least) = added[i];
            Assert.AreEqual(people + i + 1, Object.FindObjectsByType<NPC>(FindObjectsSortMode.None).Length, who);
            Assert.GreaterOrEqual(Pieces(piece), least, piece);

            NPC back = Villager(who);
            Assert.AreEqual(back.transform.position.y, 0f, 0.6f, who + " au sol");
            foreach (Transform thing in Object.FindAnyObjectByType<Refuge>().transform)
                Assert.IsFalse(thing.name.StartsWith("Lanterne") && (thing.position - back.transform.position).magnitude < 1f, "personne dans une lanterne");
            Stats.currentHealth = 20f;
            yield return Talk(Object.FindAnyObjectByType<DialogueSystem>(), Player, back);
            if (who == "Odon")
                Assert.Greater(Stats.CurrentHealth, 40, "le pain chaud");

            // Une parole neuve par Cœur, dite une seule fois.
            Assert.IsNotNull(Refuge.NewsOf("Mira"), "Mira en parle");
            Refuge.HearNews("Mira");
            Assert.IsNull(Refuge.NewsOf("Mira"));
        }
        Assert.IsNull(Refuge.NewsOf("Kael"), "au dernier Cœur, Kael parle de la vague");
        // Annoncés l'un après l'autre, sans se bousculer.
        yield return Until(() => added.All(a => Data.newsHeard.Contains(a.Item1)), "retours annoncés", 50f);
        Assert.IsNull(Refuge.TakeArrival());
    }

    [UnityTest, Timeout(300000)]
    public IEnumerator Village_FavorsAreAskedDoneAndThanked() => Flatten(FavorSteps());

    private IEnumerator FavorSteps()
    {
        yield return Play(World);
        yield return StartGame();
        Assert.IsFalse(Favors.All.Any(f => Favors.Awaits(f.who)), "on ne demande rien à un inconnu");
        KnowEveryone();
        foreach (Story.Land land in Story.Lands.Take(3))
            Data.completedDungeons.Add(land.seal);
        Stats.ReceiveGifts();
        int health = Stats.baseStats.maxHealth;
        var dialogue = Object.FindAnyObjectByType<DialogueSystem>();

        foreach (Favors.Favor favor in Favors.All)
        {
            NPC friend = Villager(favor.who);
            Assert.IsTrue(Favors.Awaits(favor.who), favor.who + " demande");
            yield return Wait(0.6f);
            Assert.IsTrue(Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                .Any(s => s.name == "Signe" && s.enabled && Flat(s.transform.position - friend.transform.position) < 0.5f), "signe de " + favor.who);
            yield return Talk(dialogue, Player, friend);
            Assert.IsFalse(Favors.IsDone(favor.who));
            Assert.IsFalse(Favors.Awaits(favor.who));
            StringAssert.Contains(favor.who, Favors.Journal());
            Assert.IsNull(Favors.DialogueOf(favor.who), "il ne se répète pas");

            switch (favor.who)
            {
                case "Toren": Data.monstersSlain += 10; break;
                case "Elen": Data.plantsPicked += 3; break;
                case "Jarn": Data.blowsParried += 5; break;
                case "Bryn": Data.trials.Add("1/" + TrialSite.Emotion); break;
                case "Lysa": Data.callsAnswered++; break;
                case "Maela": Data.souvenirs.AddRange(new[] { "a", "b", "c" }); break;
                case "Varek": Data.collectedPickups.AddRange(new[] { "Design world/a", "Design world/b", "Design world/c" }); break;
                case "Syra": Data.trials.Add("2/" + TrialSite.Nightmare); break;
            }
            Assert.IsTrue(Favors.Awaits(favor.who), favor.who + " remercie");
            yield return Talk(dialogue, Player, friend);
            Assert.IsTrue(Favors.IsDone(favor.who), favor.who);
            Assert.IsNull(Favors.DialogueOf(favor.who));
            Assert.AreEqual(favor.memory, Favors.TakeMemory());
        }
        Assert.AreEqual("", Favors.Journal());
        Assert.AreEqual(health + Favors.ElenHealth, Stats.baseStats.maxHealth, "une seule fois");
        Assert.AreEqual(8, SaveManager.LoadGame().progress.favors.Count(f => f.done));

        // Les aides survivent au voyage sans s'ajouter.
        yield return Travel(World);
        Assert.AreEqual(health + Favors.ElenHealth, Stats.baseStats.maxHealth);

        // Varek relève une fois par donjon.
        GameProgress.CurrentDungeon = Story.Lands[0].seal;
        Assert.IsTrue(Favors.TakeSecondChance(Player.transform.position));
        Assert.IsFalse(Favors.TakeSecondChance(Player.transform.position));
        GameProgress.CurrentDungeon = null;
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Village_StepsAtHomeStrengthenTheHero() => Flatten(BoonSteps());

    private IEnumerator BoonSteps()
    {
        yield return Play(World);
        yield return StartGame();
        int health = Stats.baseStats.maxHealth;
        float speed = Stats.SpeedMultiplier;
        Data.stepsTaken = 5;
        yield return Travel(World);
        Assert.AreEqual(health + Boons.DinnerHealth, Stats.baseStats.maxHealth);
        Assert.Greater(Stats.SpeedMultiplier, speed);
        Assert.AreEqual(85, Boons.Price(100));
        yield return Travel(World);
        Assert.AreEqual(health + Boons.DinnerHealth, Stats.baseStats.maxHealth, "une seule fois");
        yield return Until(() => Data.boonsTold > 0, "force annoncée", 15f);
    }

    private static Key MapKey => Keyboard.current.FindKeyOnCurrentKeyboardLayout("m")?.keyCode ?? Key.M;

    [UnityTest, Timeout(240000)]
    public IEnumerator Map_FillsAsTheHeroWalks() => Flatten(MapSteps());

    private IEnumerator MapSteps()
    {
        yield return Play(World);
        yield return StartGame();
        yield return Wait(0.6f);
        int known = Data.seenLands.Count(c => c == '1');
        Assert.Greater(known, 0, "le village est connu");
        Assert.Less(known, Data.seenLands.Length / 4);

        yield return Press(MapKey);
        Assert.IsTrue(WorldMapScreen.IsOpen, "M ouvre la carte");
        Assert.AreEqual(0f, Time.timeScale);
        yield return Wait(0.3f);
        StringAssert.Contains("0/12", TextOf("WorldMapScreen"));
        Assert.IsNull(GameObject.Find("WorldMapScreen/Sheet/Map/Trial"), "épreuves inconnues");
        yield return Press(Key.Escape);
        yield return null;
        Assert.IsFalse(WorldMapScreen.IsOpen);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(SceneManager.GetSceneByName("PauseMenu").isLoaded, "Échap ne ferme que la carte");
        Assert.AreEqual("Player", GameInput.FindPlayerInput().currentActionMap.name);

        WorldMap.Trial trial = Lands.Map.trials[0];
        MovePlayer(trial.position + Vector3.up * 1.4f);
        yield return Settle();
        yield return Wait(0.6f);
        Assert.IsTrue(WorldAtlas.Instance.Knows(trial.position));
        Assert.Greater(Data.seenLands.Count(c => c == '1'), known);
        string seen = Data.seenLands;
        yield return Press(MapKey);
        Assert.IsNotNull(GameObject.Find("WorldMapScreen/Sheet/Map/Trial"), "épreuve vue");
        Assert.IsNotNull(GameObject.Find("WorldMapScreen/Sheet/Map/Hero"));
        yield return Press(MapKey);
        Assert.IsFalse(WorldMapScreen.IsOpen, "M la referme");

        // Depuis la pause, le temps reste arrêté.
        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause");
        yield return Wait(0.3f);
        var menu = Object.FindAnyObjectByType<PauseMenuManager>();
        menu.pauseMenuButtons.Single(b => b.name == "Carte").onClick.Invoke();
        yield return Wait(0.2f);
        Assert.IsTrue(WorldMapScreen.IsOpen);
        yield return Press(Key.Escape);
        Assert.IsFalse(WorldMapScreen.IsOpen);
        Assert.IsTrue(SceneManager.GetSceneByName("PauseMenu").isLoaded, "la pause reste ouverte");
        Assert.AreEqual(0f, Time.timeScale);
        yield return Press(Key.Escape);
        yield return Until(() => !SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause fermée");

        yield return Travel(House);
        Assert.IsNull(WorldAtlas.Instance, "pas de carte à la maison");
        yield return Press(MapKey);
        Assert.IsFalse(WorldMapScreen.IsOpen);
        yield return Travel(World);
        Assert.AreEqual(seen.Count(c => c == '1'), Data.seenLands.Zip(seen, (a, b) => a == '1' && b == '1').Count(b => b), "rien n'est oublié");
    }

    [Test]
    public void Comfort_KnowsModestCards()
    {
        foreach (string card in new[] { "Intel(R) UHD Graphics", "Intel(R) Iris(R) Xe Graphics", "AMD Radeon(TM) Graphics", "AMD Radeon 780M Graphics" })
            Assert.IsTrue(Comfort.IsModest(card), card);
        foreach (string card in new[] { "NVIDIA GeForce RTX 5070 Laptop GPU", "AMD Radeon RX 7800 XT", "Intel(R) Arc(TM) A770 Graphics" })
            Assert.IsFalse(Comfort.IsModest(card), card);
    }

    [UnityTest, Timeout(180000)]
    public IEnumerator Comfort_ChangesFromBothMenus() => Flatten(ComfortSteps());

    private IEnumerator ComfortSteps()
    {
        yield return Play(World);
        yield return Wait(0.4f);
        var menu = Object.FindAnyObjectByType<MenuAdditiveManager>();
        for (int i = 0; i < 4; i++)
        {
            yield return Press(Key.DownArrow);
            yield return Wait(0.4f);
        }
        yield return Press(Key.Enter);
        Assert.IsTrue(ComfortPanel.IsOpen, "« Confort » au menu principal");
        yield return Press(Key.RightArrow);
        Assert.IsTrue(Comfort.Easy);
        Assert.AreEqual(0.5f, Comfort.Harm);
        yield return Press(Key.DownArrow);
        yield return Press(Key.RightArrow);
        yield return Press(Key.RightArrow);
        Assert.AreEqual(1.4f, Comfort.Look, 0.01f);
        for (int i = 0; i < 2; i++)
            yield return Press(Key.UpArrow);
        for (int level = 0; level < 3; level++)
        {
            // Après « Belle », la liste reprend à « Légère ».
            yield return Press(Key.RightArrow);
            Assert.AreEqual(level, Comfort.Image, "l'image change");
            Assert.AreEqual(level, QualitySettings.GetQualityLevel(), "et s'applique aussitôt");
            Assert.That(TextOf("ComfortPanel"), Does.Contain(Comfort.Images[level]));
        }
        Comfort.SetImage(1);
        Comfort.Load();
        Assert.AreEqual(1, Comfort.Image, "elle est retenue d'une partie à l'autre");
        Comfort.SetImage(2);
        yield return Press(Key.Escape);
        yield return null;
        Assert.IsFalse(ComfortPanel.IsOpen);
        Assert.IsTrue(SceneManager.GetSceneByName("MenuScene").isLoaded);
        for (int i = 0; i < 4; i++)
        {
            yield return Wait(0.4f);
            yield return Press(Key.UpArrow);
        }
        yield return StartGame();

        var camera = Object.FindAnyObjectByType<CinemachineFreeLook>();
        float fast = camera.m_XAxis.m_MaxSpeed;
        Comfort.Set(false, 1f, true, false);
        Assert.AreEqual(fast, camera.m_XAxis.m_MaxSpeed * 1.4f, 0.5f, "réglée dès l'arrivée, sans s'ajouter");
        bool inverted = camera.m_YAxis.m_InvertInput;
        Comfort.Set(false, 1f, false, true);
        Assert.AreNotEqual(inverted, camera.m_YAxis.m_InvertInput);

        int courage = FinalWave.StartingCourage;
        yield return Press(Key.Escape);
        yield return Until(() => SceneManager.GetSceneByName("PauseMenu").isLoaded, "pause");
        yield return Wait(0.3f);
        Object.FindAnyObjectByType<PauseMenuManager>().pauseMenuButtons.Single(b => b.name == "Confort").onClick.Invoke();
        yield return Wait(0.2f);
        yield return Press(Key.Enter);
        Assert.IsTrue(Comfort.Easy, "changé pendant la partie");
        Assert.AreEqual(courage + Comfort.StoryCourage, FinalWave.StartingCourage);
        yield return Press(Key.Escape);
        Assert.IsTrue(SceneManager.GetSceneByName("PauseMenu").isLoaded);
    }
}
