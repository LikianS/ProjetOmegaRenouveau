using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using UnityEngine.InputSystem;

public class DialogueSystem : MonoBehaviour
{
    [Header("References")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueText;
    public GameObject choicesPanel;
    public Transform choicesContainer;
    public GameObject choicePrefab;
    public Transform playerTransform;

    [Header("Settings")]
    public float typingSpeed = 0.03f;
    public float minDistance = 2.0f;

    private Camera mainCamera;
    private PlayerController playerController;
    private DualAnimPlayerController dualAnimPlayerController;
    private NPC currentNPC;
    private DialogueData currentDialogue;
    private DialogueLine currentLine;
    private bool isInDialogue = false;
    private bool isTyping = false;
    private int currentChoiceIndex = 0;
    private List<GameObject> choiceObjects = new List<GameObject>();
    private PlayerInput playerInput;
    private Coroutine typingRoutine;
    private Vector3 bubbleTarget;

    public bool IsInDialogue => isInDialogue;

    private string CurrentText => GameInput.InsertControls(currentLine.dialogueText);

    [Header("Selection Indicator")]
    public GameObject selectionArrow;
    private const float ChoicesBorder = 60f;
    private float inputCooldown = 0.2f;
    private float lastInputTime = float.NegativeInfinity;

    public Color normalColor = Color.white;

    private float choiceAppearTime = 0f;
    private float minChoiceDisplayTime = 0.15f;
    private bool justDisplayedChoices = false;


    private void Start()
    {
        mainCamera = Camera.main;
        playerController = FindAnyObjectByType<PlayerController>();
        dualAnimPlayerController = FindAnyObjectByType<DualAnimPlayerController>();
        playerInput = GameInput.FindPlayerInput();
        InteractionManager.Instance.HideInteraction();
        dialoguePanel.SetActive(false);
        choicesPanel.SetActive(false);
    }


    public void OnInteract(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            if (ShopManager.IsOpen || ScreenFader.IsFading)
                return;

            if (currentNPC != null && !isInDialogue)
            {
                StartDialogue();
            }
            else if (isInDialogue)
            {
                if (isTyping)
                {
                    StopTyping();
                    dialogueText.text = CurrentText;

                    if (currentLine.choices.Count > 0)
                    {
                        ShowChoices();
                    }
                }
                else if (choicesPanel.activeSelf)
                {
                    if (justDisplayedChoices)
                    {
                        justDisplayedChoices = false;
                        return;
                    }
                    if (Time.unscaledTime - choiceAppearTime < minChoiceDisplayTime)
                        return;
                    SelectChoice(currentChoiceIndex);
                }
                else if (currentLine.choices.Count == 0)
                {
                    ProgressDialogue();
                }
            }
        }
    }

    private void ProgressDialogue()
    {
        // Copie locale : ouvrir une boutique met fin au dialogue et efface currentLine.
        DialogueLine line = currentLine;
        ApplyQuestEffects(line);

        if (line.opensShop && ShopManager.Instance != null)
        {
            EndDialogue();
            ShopManager.Instance.OpenShop(line.shopType);
            return;
        }

        if (line.nextDialogueId >= 0)
            ShowDialogueLine(line.nextDialogueId);
        else
            EndDialogue();
    }

    private static void ApplyQuestEffects(DialogueLine line)
    {
        if (line.quest == null || QuestManager.Instance == null)
            return;

        if (line.opensQuest)
            QuestManager.Instance.AddQuest(line.quest);
        if (line.updatesQuestStep)
            QuestManager.Instance.UpdateQuestStep(line.quest, line.questStepId);
    }

    private void Update()
    {
        if (!isInDialogue && !ShopManager.IsOpen)
        {
            CheckForNearbyNPC();
        }
        else if (isInDialogue && currentLine != null && GameInput.CancelPressed && !ScreenFader.IsFading)
        {
            // La réplique a été vue : elle compte pour les quêtes même si le joueur abrège.
            ApplyQuestEffects(currentLine);
            EndDialogue();
        }
    }

    // La caméra peut bouger pendant le dialogue.
    private void LateUpdate()
    {
        if (isInDialogue && dialoguePanel.activeSelf)
            PlacePanels();
    }

    /// <summary>Bulle au-dessus de celui qui parle, réponses juste au-dessus, le tout dans l'écran.</summary>
    private void PlacePanels()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        var bubble = (RectTransform)dialoguePanel.transform;
        var choices = (RectTransform)choicesPanel.transform;
        Vector2 bubbleHalf = InteractionManager.HalfSize(bubble);
        Vector2 choicesHalf = choicesPanel.activeSelf ? InteractionManager.HalfSize(choices) : Vector2.zero;

        Vector2 center = InteractionManager.ScreenPoint(mainCamera, bubbleTarget) + Vector2.up * bubbleHalf.y;
        center = InteractionManager.ClampToScreen(center, bubbleHalf, bubbleHalf + Vector2.up * choicesHalf.y * 2f);
        bubble.position = center;

        if (choicesPanel.activeSelf)
        {
            choices.position = center + Vector2.up * (bubbleHalf.y + choicesHalf.y);
            PlaceArrow();
        }
    }

    private void PlaceArrow()
    {
        if (selectionArrow == null || currentChoiceIndex < 0 || currentChoiceIndex >= choiceObjects.Count)
            return;

        var option = (RectTransform)choiceObjects[currentChoiceIndex].transform;
        var arrow = (RectTransform)selectionArrow.transform;
        float offset = InteractionManager.HalfSize(option).x + InteractionManager.HalfSize(arrow).x;
        arrow.position = option.position + Vector3.left * offset;
    }

    private void CheckForNearbyNPC()
    {
        Collider[] colliders = Physics.OverlapSphere(playerTransform.position, minDistance);
        NPC nearestNPC = null;
        float nearestDistance = float.MaxValue;

        foreach (var collider in colliders)
        {
            NPC npc = collider.GetComponent<NPC>();
            if (npc != null)
            {
                float distance = Vector3.Distance(playerTransform.position, npc.transform.position);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestNPC = npc;
                }
            }
        }

        if (nearestNPC != null)
        {
            if (currentNPC != nearestNPC)
            {
                if (currentNPC != null)
                {
                    InteractionManager.Instance.HideInteraction();
                }

                currentNPC = nearestNPC;
                InteractionManager.Instance.ShowInteraction($"Appuyer sur {GameInput.InteractLabel} pour parler");
                InteractionManager.Instance.PositionInteractionUI(currentNPC.transform.position + Vector3.up * 2.0f);
            }
        }
        else
        {
            if (currentNPC != null)
            {
                InteractionManager.Instance.HideInteraction();
                currentNPC = null;
            }
        }
    }

    private void StartDialogue()
    {
        if (currentNPC == null) return;

        DialogueData validDialogue = GetValidDialogueData(currentNPC);
        if (validDialogue == null)
        {
            return;
        }

        if (!GameProgress.Data.welcomed && Story.IsWelcomer(currentNPC))
        {
            GameProgress.Data.welcomed = true;
            QuestManager.Instance.UpdateQuestUI();
        }

        Story.Meet(currentNPC);

        // Seulement une fois le dialogue trouvé : sinon le joueur resterait bloqué.
        BeginDialogue(validDialogue);
        ShowDialogueLine(currentDialogue.startDialogueId);
    }

    private void BeginDialogue(DialogueData data)
    {
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Dialogue");

        currentDialogue = data;
        isInDialogue = true;

        if (playerController != null)
            playerController.SetDialogueMode(true);
        if (dualAnimPlayerController != null)
            dualAnimPlayerController.SetDialogueMode(true);

        InteractionManager.Instance.HideInteraction();
    }

    private void ShowDialogueLine(int dialogueId)
    {
        currentLine = currentDialogue.dialogueLines.Find(line => line.id == dialogueId);

        if (currentLine == null)
        {
            EndDialogue();
            return;
        }

        if (currentLine.disableDialogueGroups != null && currentLine.disableDialogueGroups.Count > 0)
        {
            foreach (int groupIndex in currentLine.disableDialogueGroups)
            {
                SetDialogueGroupActive(currentNPC, groupIndex, false);
            }
        }

        if (!currentLine.isActive)
        {
            if (currentLine.fallbackDialogueId != -1)
            {
                ShowDialogueLine(currentLine.fallbackDialogueId); 
            }
            else
            {
                EndDialogue();
            }
            return;
        }

        if (currentLine.disableDialogueId != -1)
        {
            SetDialogueActive(currentLine.disableDialogueId, false);
        }

        if (!AreConditionsMet(currentLine))
        {
            if (currentLine.fallbackDialogueId != -1)
            {
                ShowDialogueLine(currentLine.fallbackDialogueId);
            }
            else
            {
                EndDialogue();
            }
            return;
        }

        Transform speaker = currentLine.isPlayerSpeaking || currentNPC == null ? playerTransform : currentNPC.transform;
        bubbleTarget = speaker.position + Vector3.up * 1.6f;

        dialoguePanel.SetActive(true);
        PlacePanels();
        speakerNameText.text = currentLine.speakerName;

        StopTyping();
        typingRoutine = StartCoroutine(TypeDialogue(CurrentText));
    }
    public void SetDialogueActive(int dialogueId, bool isActive)
    {
        DialogueLine line = currentDialogue.dialogueLines.Find(l => l.id == dialogueId);
        if (line != null)
        {
            line.isActive = isActive;
        }
    }

    private IEnumerator TypeDialogue(string text)
    {
        isTyping = true;
        dialogueText.text = "";

        foreach (char letter in text.ToCharArray())
        {
            dialogueText.text += letter;
            SoundManager.Instance.PlayPlayerDialogueLetter(); 
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;

        if (currentLine.choices.Count > 0)
        {
            ShowChoices();
        }
    }

    private void ShowChoices()
    {
        foreach (var choice in choiceObjects)
        {
            Destroy(choice);
        }
        choiceObjects.Clear();
        selectionArrow.SetActive(false);

        for (int i = 0; i < currentLine.choices.Count; i++)
        {
            GameObject choiceObj = Instantiate(choicePrefab, choicesContainer);
            TextMeshProUGUI choiceText = choiceObj.GetComponentInChildren<TextMeshProUGUI>();
            choiceText.text = currentLine.choices[i].choiceText;

            int choiceIndex = i;
            Button button = choiceObj.GetComponent<Button>();
            button.onClick.AddListener(() => SelectChoice(choiceIndex));

            choiceObjects.Add(choiceObj);
        }

        // Le cadre s'adapte au nombre de réponses.
        var container = (RectTransform)choicesContainer;
        float height = currentLine.choices.Count * ((RectTransform)choicePrefab.transform).rect.height;
        container.anchorMin = container.anchorMax = container.pivot = new Vector2(0.5f, 0.5f);
        container.anchoredPosition = Vector2.zero;
        container.sizeDelta = new Vector2(container.sizeDelta.x, height);
        var panel = (RectTransform)choicesPanel.transform;
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, height + ChoicesBorder);

        choicesPanel.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        currentChoiceIndex = 0;
        HighlightChoice(currentChoiceIndex);
        PlacePanels();

        choiceAppearTime = Time.unscaledTime;
        justDisplayedChoices = true;

    }


    private void HighlightChoice(int index)
    {
        for (int i = 0; i < choiceObjects.Count; i++)
        {
            choiceObjects[i].GetComponent<Image>().color = normalColor;
        }

        if (selectionArrow != null && index >= 0 && index < choiceObjects.Count)
        {
            selectionArrow.SetActive(true);
            PlaceArrow();
        }
    }

    private void SelectChoice(int index)
    {
        choicesPanel.SetActive(false);

        DialogueChoice choice = currentLine.choices[index];
        SoundManager.Instance.PlayUIClick();
        ApplyQuestEffects(currentLine);

        if (choice.opensShop && ShopManager.Instance != null)
        {
            EndDialogue();
            ShopManager.Instance.OpenShop(choice.shopType);
            return;
        }

        if (choice.storyEvent != Story.Event.None)
        {
            EndDialogue();
            Story.Trigger(choice.storyEvent);
            return;
        }

        if (choice.nextDialogueId >= 0)
        {
            ShowDialogueLine(choice.nextDialogueId);
        }
        else
        {
            EndDialogue();
        }
    }

    private void StopTyping()
    {
        if (typingRoutine != null)
            StopCoroutine(typingRoutine);
        typingRoutine = null;
        isTyping = false;
    }

    public void EndDialogue()
    {
        StopTyping();
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
        dialoguePanel.SetActive(false);
        choicesPanel.SetActive(false);

        if (selectionArrow != null)
            selectionArrow.SetActive(false);

        isInDialogue = false;
        currentLine = null;
        currentNPC = null; // l'invite réapparaît si le joueur est toujours à portée
        if (playerController != null)
            playerController.SetDialogueMode(false);
        if (dualAnimPlayerController != null)
            dualAnimPlayerController.SetDialogueMode(false);

    }

    private bool AreConditionsMet(DialogueLine line)
    {
        QuestManager questManager = QuestManager.Instance;
        if (questManager == null)
        {
            return false;
        }

        foreach (var condition in line.requiredQuests)
        {
            if (condition.quest == null)
            {
                return false;
            }

            switch (condition.conditionType)
            {
                case QuestCondition.QuestConditionType.Completed:
                    if (!condition.quest.isCompleted)
                    {
                        return false;
                    }
                    break;

                case QuestCondition.QuestConditionType.InProgress:
                    if (!condition.quest.isStarted || condition.quest.isCompleted)
                    {
                        return false;
                    }
                    break;

                case QuestCondition.QuestConditionType.NotStarted:
                    if (condition.quest.isStarted)
                    {
                        return false;
                    }
                    break;

                case QuestCondition.QuestConditionType.IsStarted:
                    if (!condition.quest.isStarted)
                    {
                        return false;
                    }
                    break;

                default:
                    break;
            }

            if (condition.requiredStepId != -1)
            {
                QuestStep step = condition.quest.steps.Find(s => s.stepId == condition.requiredStepId);
                if (step == null || !step.isCompleted)
                {
                    return false;
                }
            }
        }
        return true;
    }


    private DialogueData GetValidDialogueData(NPC npc)
    {
        QuestManager questManager = QuestManager.Instance;
        PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
        if (questManager == null) return null;

        DialogueData moment = Story.DialogueOfTheMoment(npc);
        if (moment != null)
            return moment;

        foreach (var group in npc.dialogueGroups)
        {
            if (!group.isActive) continue;

            if (playerStats.baseStats.achievement < group.requiredAchievementPoints)
            {
                continue;
            }

            bool conditionsMet = true;

            foreach (var condition in group.conditions)
            {
                if (condition.quest == null)
                {
                    conditionsMet = false;
                    break;
                }

                QuestDataScriptable quest = condition.quest;

                switch (condition.conditionType)
                {
                    case QuestCondition.QuestConditionType.Completed:
                        if (!quest.isCompleted)
                        {
                            conditionsMet = false;
                        }
                        break;

                    case QuestCondition.QuestConditionType.InProgress:
                        if (!quest.isStarted || quest.isCompleted)
                        {
                            conditionsMet = false;
                        }
                        else if (condition.requiredStepId != -1)
                        {
                            QuestStep currentStep = quest.GetCurrentStep();
                            if (currentStep == null || currentStep.stepId != condition.requiredStepId)
                            {
                                conditionsMet = false;
                            }
                        }
                        break;

                    case QuestCondition.QuestConditionType.NotStarted:
                        if (quest.isStarted)
                        {
                            conditionsMet = false;
                        }
                        break;

                    case QuestCondition.QuestConditionType.IsStarted:
                        if (!quest.isStarted)
                        {
                            conditionsMet = false;
                        }
                        break;

                    default:
                        break;
                }

                if (!conditionsMet) break;
            }

            if (conditionsMet) return group.dialogueData;
        }

        return null;
    }

    public void SetDialogueGroupActive(NPC npc, int groupIndex, bool isActive)
    {
        if (npc == null || groupIndex < 0 || groupIndex >= npc.dialogueGroups.Count) return;

        npc.dialogueGroups[groupIndex].isActive = isActive;
    }

    public void StartDialogueFromData(DialogueData data, System.Action onEnd = null)
    {
        if (data == null || isInDialogue) return;

        currentNPC = null;
        currentLine = null;
        BeginDialogue(data);

        DialogueLine startLine = currentDialogue.dialogueLines.Find(line => line.id == currentDialogue.startDialogueId);
        if (startLine == null)
        {
            Debug.LogError($"Aucune ligne de dialogue avec l'ID {currentDialogue.startDialogueId} dans {currentDialogue.name}");
            EndDialogue();
            return;
        }

        ShowDialogueLine(currentDialogue.startDialogueId);

        if (onEnd != null)
        {
            StartCoroutine(WaitForDialogueEnd(onEnd));
        }
    }

    private System.Collections.IEnumerator WaitForDialogueEnd(System.Action onEnd)
    {
        while (isInDialogue)
            yield return null;
        onEnd?.Invoke();
    }

    public void OnDialogueNext(InputAction.CallbackContext context)
    {
        if (!isInDialogue || choicesPanel.activeSelf)
            return;

        if (context.performed)
        {
            if (isTyping)
            {
                StopTyping();
                dialogueText.text = CurrentText;

                if (currentLine.choices.Count > 0)
                {
                    ShowChoices();
                }
            }
            else
            {
                ProgressDialogue();
            }
        }
    }


    public void OnDialogueChoice(InputAction.CallbackContext context)
    {
        if (!isInDialogue || !choicesPanel.activeSelf)
            return;

        Vector2 input = context.ReadValue<Vector2>();
        // Touche relâchée : l'appui suivant compte tout de suite.
        if (Mathf.Abs(input.y) < 0.3f)
            lastInputTime = float.NegativeInfinity;
        if (Time.time - lastInputTime < inputCooldown)
            return;

        if (input.y > 0.7f)
        {
            currentChoiceIndex = (currentChoiceIndex - 1 + choiceObjects.Count) % choiceObjects.Count;
            HighlightChoice(currentChoiceIndex);
            lastInputTime = Time.time;
            SoundManager.Instance.PlayUIMove();
        }
        else if (input.y < -0.7f)
        {
            currentChoiceIndex = (currentChoiceIndex + 1) % choiceObjects.Count;
            HighlightChoice(currentChoiceIndex);
            lastInputTime = Time.time;
            SoundManager.Instance.PlayUIMove();
        }
    }

    public void OnDialogueSelect(InputAction.CallbackContext context)
    {
        if (!isInDialogue || !choicesPanel.activeSelf)
            return;

        // Le même appui affiche les choix (DialogueNext) : il ne doit pas aussi en valider un.
        if (context.performed && Time.unscaledTime - choiceAppearTime >= minChoiceDisplayTime)
        {
            SelectChoice(currentChoiceIndex);
        }
    }


}
