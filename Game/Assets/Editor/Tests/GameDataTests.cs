using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

/// <summary>Règles et données du jeu, sans lancer de scène.</summary>
public class GameDataTests
{
    private const string TestSave = "saveData.test.json";
    private string originalFile;

    [SetUp]
    public void SetUp()
    {
        originalFile = SaveManager.FileName;
        SaveManager.FileName = TestSave;
        SaveManager.DeleteSave();
        GameProgress.Reset();
    }

    [TearDown]
    public void TearDown()
    {
        SaveManager.DeleteSave();
        SaveManager.FileName = originalFile;
        GameProgress.Reload();
    }

    private static SaveData NewSave(int gold)
    {
        var data = new SaveData();
        data.playerStats.maxHealth = 100;
        data.playerStats.gold = gold;
        return data;
    }

    private static List<T> LoadAll<T>(string folder) where T : Object
    {
        return AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { folder })
            .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();
    }

    [Test]
    public void SaveThenLoad_KeepsGoldAndProgress()
    {
        GameProgress.CurrentDungeon = "Fire";
        Assert.IsTrue(GameProgress.CompleteCurrentDungeon("DonjonMob"));
        SaveManager.SaveGame(NewSave(42));
        GameProgress.Reload();

        Assert.AreEqual(42, SaveManager.LoadGame().playerStats.gold);
        CollectionAssert.AreEqual(new[] { "Fire" }, GameProgress.Data.completedDungeons);
    }

    [Test]
    public void CorruptedSave_FallsBackToBackup()
    {
        SaveManager.SaveGame(NewSave(1));
        SaveManager.SaveGame(NewSave(2));
        File.WriteAllText(Path.Combine(Application.persistentDataPath, TestSave), "{ cassé");

        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Sauvegarde illisible"));
        Assert.AreEqual(1, SaveManager.LoadGame().playerStats.gold);
    }

    [Test]
    public void EveryLand_HasASealThenAHeart_EachWithItsOwnRoom()
    {
        string[] dungeons = Story.Lands.SelectMany(l => new[] { l.seal, l.heart }).ToArray();
        string[] rooms = dungeons.Select(Story.RoomOf).ToArray();
        Assert.AreEqual(GameProgress.DungeonCount, rooms.Distinct().Count());
        CollectionAssert.IsSubsetOf(rooms, EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)));
        Assert.AreEqual(4, Story.Lands.Select(l => l.emotion).Distinct().Count());

        foreach (string dungeon in dungeons)
        {
            Story.Land land = Story.LandOf(dungeon);
            Assert.IsFalse(Story.IsSealed(dungeon), $"{dungeon} ouvert à son tour");
            Assert.AreEqual(dungeon == land.seal, Story.IsSealed(land.heart), "le Cœur attend que le Sceau soit brisé");
            Assert.IsNotNull(Story.Introduce(Story.RoomOf(dungeon)));
            Assert.IsFalse(GameProgress.AllDungeonsCompleted);
            GameProgress.CurrentDungeon = dungeon;
            Assert.IsTrue(GameProgress.CompleteCurrentDungeon(Story.RoomOf(dungeon)));
            GameProgress.CurrentDungeon = dungeon;
            Assert.IsFalse(GameProgress.CompleteCurrentDungeon("A"), "un donjon ne compte qu'une fois");
        }
        Assert.IsTrue(GameProgress.AllDungeonsCompleted);
        Assert.AreEqual(4, Story.HeartsAwake);
        Assert.IsNull(Story.Guided);
        Assert.IsTrue(Story.Lands.All(l => Story.HasGift(l.emotion) && !string.IsNullOrEmpty(l.gift) && !string.IsNullOrEmpty(l.thought)));
    }

    [Test]
    public void ShopPrice_IsRebuiltFromPurchaseCount()
    {
        var item = new ShopItem { price = 100, value = 5, targetStatName = "damage" };
        item.CaptureBaseValues();
        item.SetPurchases(2);
        Assert.AreEqual(7, item.value);
        Assert.That(item.price, Is.InRange(121, 122));
        item.SetPurchases(0);
        Assert.AreEqual(100, item.price);
        Assert.AreEqual(5, item.value);
    }

    [Test]
    public void QuestSteps_AreUniqueAndReachableByDialogue()
    {
        List<DialogueLine> lines = LoadAll<DialogueData>("Assets/Dialogue").SelectMany(d => d.dialogueLines).ToList();
        var quest = Resources.LoadAll<QuestDataScriptable>("Quete").Single(q => q.questName == "Tour du monde");

        CollectionAssert.AllItemsAreUnique(quest.steps.Select(s => s.stepId));
        foreach (QuestStep step in quest.steps)
            Assert.IsTrue(lines.Any(l => l.updatesQuestStep && l.quest == quest && l.questStepId == step.stepId),
                $"aucun dialogue ne valide l'étape « {step.stepDescription} »");
    }

    [Test]
    public void Dialogues_LeadOnlyToExistingLines()
    {
        foreach (DialogueData data in LoadAll<DialogueData>("Assets/Dialogue"))
        {
            string name = AssetDatabase.GetAssetPath(data);
            List<int> ids = data.dialogueLines.Select(l => l.id).ToList();
            CollectionAssert.AllItemsAreUnique(ids, name);
            CollectionAssert.Contains(ids, data.startDialogueId, name);
            foreach (int next in data.dialogueLines.SelectMany(l => l.choices.Select(c => c.nextDialogueId)
                         .Append(l.nextDialogueId).Append(l.fallbackDialogueId)).Where(id => id >= 0))
                CollectionAssert.Contains(ids, next, name);
        }
    }

    [Test]
    public void EveryAction_HasKeyboardOrMouseBinding()
    {
        var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/New Controls.inputactions");
        foreach (InputAction action in asset.Where(a => a.name != "Cancel" || a.actionMap.name != "Player"))
        {
            Assert.IsTrue(action.bindings.Any(b => b.path.StartsWith("<Keyboard>") || b.path.StartsWith("<Mouse>")), action.name);
            Assert.IsTrue(action.bindings.Any(b => b.path.StartsWith("<Gamepad>")), action.name);
        }
    }
}
