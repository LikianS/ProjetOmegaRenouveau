using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Collections;
using System;

public class QuestManager : MonoBehaviour
{
    public List<QuestDataScriptable> activeQuests = new List<QuestDataScriptable>();
    public GameObject questUI;
    public Transform questListContainer;
    public GameObject questItemPrefab;
    public GameObject rewardUI;
    public TextMeshProUGUI rewardText;
    public GameObject questNotificationPanel;
    public TextMeshProUGUI notificationText;

    private PlayerStats playerStats;
    private AudioSource audioSource;
    private Coroutine rewardRoutine;
    private const float NoticeTime = 4f;
    private Reveal notice;
    /// <summary>Vraiment null quand il n'existe pas ou plus : « ?. » suffit alors à s'en passer.</summary>
    public static QuestManager Instance { get => instance != null ? instance : null; private set => instance = value; }
    private static QuestManager instance;

    private void Start()
    {
        playerStats = FindAnyObjectByType<PlayerStats>();
        questUI.SetActive(true);
        rewardUI.SetActive(false);
        questNotificationPanel.SetActive(false);

        // PlayerStats déclenche aussi ce chargement, mais l'ordre des Start n'est pas garanti.
        LoadQuestData(SaveManager.LoadGame() ?? new SaveData());
    }



    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        notificationText = questNotificationPanel.GetComponentInChildren<TextMeshProUGUI>();
        // L'ancienne animation s'estompait dès l'apparition : l'annonce reste nette le temps d'être lue.
        if (questNotificationPanel.TryGetComponent(out Animator oldFade))
            oldFade.enabled = false;
        notice = Reveal.On(questNotificationPanel);
        audioSource = GetComponent<AudioSource>();
    }

    public void AddQuest(QuestDataScriptable quest)
    {
        if (quest.isCompleted)
        {
            Debug.LogWarning($"La quête '{quest.questName}' a déjà été terminée.");
            return;
        }

        if (quest.isStarted)
        {
            Debug.LogWarning($"La quête '{quest.questName}' est déjà en cours.");
            return;
        }

        // Les PNJ rencontrés avant de prendre la quête restent validés.
        foreach (var step in quest.steps)
        {
            step.isStarted = false;
            step.currentKillCount = 0;
        }

        StartNextStep(quest);
        quest.isStarted = true;
        activeQuests.Add(quest);

        Save();
        UpdateQuestUI();
        ShowQuestNotification($"Nouvelle quête\n{quest.questName}");
    }

    public void UpdateQuestStep(QuestDataScriptable quest, int stepId)
    {
        if (quest.isCompleted)
            return;

        QuestStep step = quest.steps.Find(s => s.stepId == stepId);

        // Rencontre faite avant de prendre la quête : on la retient sans rien annoncer.
        if (!quest.isStarted)
        {
            if (step != null && !step.isCompleted && step.stepType == QuestStep.QuestStepType.TalkToNPC)
            {
                step.isCompleted = true;
                Mind.Change(Mind.Friend);
                Save();
            }
            return;
        }

        if (step != null && !step.isCompleted)
        {
            step.isCompleted = true;
            if (step.stepType == QuestStep.QuestStepType.TalkToNPC)
                Mind.Change(Mind.Friend);

            StartNextStep(quest);
            if (quest.steps.TrueForAll(s => s.isCompleted))
            {
                CompleteQuest(quest);
            }
            else
            {
                UpdateQuestUI();
                Save();
            }
        }
    }


    private static void StartNextStep(QuestDataScriptable quest)
    {
        QuestStep next = quest.steps.Find(s => !s.isCompleted);
        if (next != null)
            next.isStarted = true;
    }

    public void CompleteQuest(QuestDataScriptable quest)
    {
        if (quest.isCompleted)
            return;

        activeQuests.Remove(quest);
        quest.isCompleted = true;
        Mind.Change(Mind.Village);

        playerStats.AddGold(quest.goldReward);
        playerStats.AddAchievement(quest.achievementPointsReward);
        foreach (var reward in quest.statRewards)
        {
            playerStats.IncreaseStat(reward.statName, reward.value);
        }

        rewardText.text = $"Récompenses :\nOr : {quest.goldReward}\nSuccès : {quest.achievementPointsReward}";
        foreach (var reward in quest.statRewards)
        {
            rewardText.text += $"\n{reward.statName} : +{reward.value}";
        }
        rewardUI.SetActive(true);

        ShowQuestNotification($"Quête terminée\n{quest.questName}");

        if (rewardRoutine != null)
            StopCoroutine(rewardRoutine);
        rewardRoutine = StartCoroutine(HideRewardUIAfterDelay(5f));

        UpdateQuestUI();
        Save();
    }

    private static void Save()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    private IEnumerator HideRewardUIAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        rewardUI.SetActive(false); 
    }

    /// <summary>Moment du dernier changement du journal : il ne s'affiche qu'à cette occasion.</summary>
    public float JournalChangedAt { get; private set; } = float.NegativeInfinity;
    private string journal = "";

    public void UpdateQuestUI()
    {
        if (questListContainer == null)
            return;

        List<Transform> children = new List<Transform>();
        foreach (Transform child in questListContainer)
        {
            if (child != null)
                children.Add(child);
        }

        foreach (Transform child in children)
        {
            if (child != null && child.gameObject != null)
                Destroy(child.gameObject);
        }

        // Pas de cadre vide quand aucune quête n'est en cours.
        bool inWorld = FindAnyObjectByType<ChunkManager>() != null;
        questListContainer.gameObject.SetActive(inWorld || activeQuests.Count > 0);
        if (inWorld)
            Instantiate(questItemPrefab, questListContainer).GetComponentInChildren<TextMeshProUGUI>().text = Story.Journal();
        string favors = Favors.Journal();
        if (inWorld && favors.Length > 0)
            Instantiate(questItemPrefab, questListContainer).GetComponentInChildren<TextMeshProUGUI>().text = favors;

        foreach (var quest in activeQuests)
        {
            if (questItemPrefab == null || questListContainer == null)
                continue;

            GameObject questItem = Instantiate(questItemPrefab, questListContainer);
            TextMeshProUGUI questText = questItem.GetComponentInChildren<TextMeshProUGUI>();

            if (questText != null)
                questText.text = Describe(quest);
        }

        // Le but de l'aventure a déjà sa barre à l'écran : seules les quêtes du village rouvrent le journal.
        string now = favors + string.Concat(activeQuests.ConvertAll(Describe));
        if (now == journal)
            return;
        journal = now;
        JournalChangedAt = Time.unscaledTime;
    }


    /// <summary>Titre, avancement et ce qu'il reste à faire.</summary>
    private static string Describe(QuestDataScriptable quest)
    {
        List<QuestStep> remaining = quest.steps.FindAll(s => !s.isCompleted);
        string title = $"<color=#8F330F><b>{quest.questName}</b></color> ({quest.steps.Count - remaining.Count}/{quest.steps.Count})\n";
        if (remaining.Count == 0)
            return title + "Terminé";

        QuestStep step = remaining[0];
        if (step.stepType == QuestStep.QuestStepType.KillMonsters)
            return title + $"{step.stepDescription} ({step.currentKillCount}/{step.targetKillCount})";
        if (remaining.Count == 1)
            return title + step.stepDescription;

        // Les PNJ se rencontrent dans n'importe quel ordre : on les nomme tous, sans leur titre.
        List<string> names = new List<string>();
        foreach (QuestStep s in remaining)
        {
            if (s.stepType != QuestStep.QuestStepType.TalkToNPC)
                break;
            names.Add(s.stepDescription.Split(',')[0]);
        }
        return title + "Reste : " + string.Join(", ", names);
    }

    public void ShowQuestNotification(string message, float seconds = NoticeTime)
    {
        // Un texte caché ne sait pas encore mesurer sa place.
        questNotificationPanel.SetActive(true);
        notificationText.text = message;
        if (questNotificationPanel.TryGetComponent(out HangingSign sign))
            sign.Write(message);
        SoundManager.Instance?.PlayDialogueSound();
        notice.Show(seconds);
    }

    public void SaveQuestData(SaveData saveData)
    {
        saveData.quests.Clear();
        QuestDataScriptable[] allQuests = Resources.LoadAll<QuestDataScriptable>("Quete");
        foreach (var quest in allQuests)
        {
            QuestSaveData questSave = new QuestSaveData
            {
                questName = quest.questName,
                isStarted = quest.isStarted,
                isCompleted = quest.isCompleted,
                stepsCompleted = new List<bool>(),
                stepsStarted = new List<bool>()
            };

            foreach (var step in quest.steps)
            {
                questSave.stepsCompleted.Add(step.isCompleted);
                questSave.stepsStarted.Add(step.isStarted);
                questSave.stepsCurrentKillCount.Add(step.currentKillCount);
            }

            saveData.quests.Add(questSave);
        }
    }

    public void LoadQuestData(SaveData saveData)
    {
        activeQuests.Clear();

        QuestDataScriptable[] allQuests = Resources.LoadAll<QuestDataScriptable>("Quete");

        Dictionary<string, QuestDataScriptable> questDictionary = new Dictionary<string, QuestDataScriptable>();
        foreach (var quest in allQuests)
        {
            questDictionary[quest.questName] = quest;

            // Les quêtes sont des assets partagés : sans remise à zéro, l'état d'une partie fuit dans la suivante.
            quest.isStarted = false;
            quest.isCompleted = false;
            foreach (var step in quest.steps)
            {
                step.isStarted = false;
                step.isCompleted = false;
                step.currentKillCount = 0;
            }
        }

        foreach (var questSave in saveData.quests)
        {
            if (questDictionary.TryGetValue(questSave.questName, out QuestDataScriptable quest))
            {
                quest.isStarted = questSave.isStarted;
                quest.isCompleted = questSave.isCompleted;

                for (int i = 0; i < quest.steps.Count; i++)
                {
                    if (i < questSave.stepsCompleted.Count)
                    {
                        quest.steps[i].isCompleted = questSave.stepsCompleted[i];
                    }
                    if (i < questSave.stepsStarted.Count)
                    {
                        quest.steps[i].isStarted = questSave.stepsStarted[i];
                    }
                    if (i < questSave.stepsCurrentKillCount.Count)
                    {
                        quest.steps[i].currentKillCount = questSave.stepsCurrentKillCount[i];
                    }
                }
                if (quest.isStarted && !quest.isCompleted)
                {
                    activeQuests.Add(quest);
                }
            }
        }

        UpdateQuestUI();
    }

    public List<QuestData> GetQuestData()
    {
        List<QuestData> questDataList = new List<QuestData>();
        foreach (var quest in activeQuests)
        {
            questDataList.Add(new QuestData
            {
                questName = quest.questName,
                isCompleted = quest.isCompleted
            });
        }
        return questDataList;
    }
    public void RegisterKill(EnemyType enemyType)
    {
        GameProgress.Data.monstersSlain++;
        Favors.Refresh();
        // Copie : terminer une quête la retire de activeQuests.
        foreach (var quest in activeQuests.ToArray())
        {
            // Une seule étape par ennemi : la valider démarre la suivante, qui ne doit pas compter le même.
            QuestStep step = quest.steps.Find(s => s.stepType == QuestStep.QuestStepType.KillMonsters
                && s.isStarted && !s.isCompleted && s.targetEnemyType == enemyType);
            if (step == null)
                continue;

            step.currentKillCount++;
            if (step.currentKillCount >= step.targetKillCount)
                UpdateQuestStep(quest, step.stepId);
            else
                UpdateQuestUI();
        }
    }

}
