using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using Cinemachine;
using System.Collections.Generic;

public class MenuAdditiveManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject menuPanel;
    public List<Button> menuButtons;
    public RectTransform selectionArrow;
    public GameObject controlsPanel;
    public GameObject soundPanel;

    [Header("Cameras")]
    public CinemachineVirtualCamera menuVirtualCamera;
    public CinemachineVirtualCamera gameplayVirtualCamera;

    [Header("Nom de la scène menu")]
    public string menuSceneName = "MenuScene";

    private const int HeroIndex = 1;
    private const int ComfortIndex = 4;
    private const int ResetIndex = 5;
    private const int CreditsIndex = 6;
    private const int QuitIndex = 7;

    private int currentIndex = 0;
    private bool confirmReset;
    private bool closing;
    private float inputCooldown = 0.3f;
    private float lastInputTime = 0f;

    private PlayerController playerController;
    private DualAnimPlayerController dualAnimController;
    private PlayerInput playerInput;

    public ControlsPanelUI controlsPanelUI;
    public SoundPanelUI soundPanelUI;


    private void Start()
    {

        Transform menuCamPosition = GameObject.Find("MenuCamPosition")?.transform;
        if (menuCamPosition != null && menuVirtualCamera != null)
        {
            menuVirtualCamera.Follow = menuCamPosition;
            menuVirtualCamera.LookAt = menuCamPosition;
            menuVirtualCamera.transform.position = menuCamPosition.position;
            menuVirtualCamera.transform.rotation = menuCamPosition.rotation;
            var group = menuVirtualCamera.GetComponent<CinemachineTargetGroup>();
            if (group != null) group.gameObject.SetActive(false);
        }

        menuVirtualCamera.Priority = 20;
        if (gameplayVirtualCamera != null)
            gameplayVirtualCamera.Priority = 0;


        playerController = FindAnyObjectByType<PlayerController>();
        dualAnimController = FindAnyObjectByType<DualAnimPlayerController>();

        if (playerController != null)
            playerController.enabled = false;
        if (dualAnimController != null)
            dualAnimController.enabled = false;


        if (menuPanel != null)
            menuPanel.SetActive(true);

        playerInput = GameInput.FindPlayerInput();
        if (playerInput != null && !playerInput.enabled)
            playerInput.enabled = true;

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("UI");

        UIKit.InsertButton(menuButtons, ComfortIndex, "Confort", null, menuPanel.transform as RectTransform);
        HighlightButton(currentIndex);

        // Souris : un clic sélectionne le bouton puis exécute la même action qu'au clavier ou à la manette.
        for (int i = 0; i < menuButtons.Count; i++)
        {
            int index = i;
            menuButtons[i].onClick.AddListener(() =>
            {
                currentIndex = index;
                HighlightButton(index);
                ValidateSelection();
            });
        }
    }

    private void Update()
    {
        GameInput.ReleaseSelectedButton();
        if (closing || HeroSelect.IsOpen || Interlude.IsOpen || CreditsPanel.IsOpen || ComfortPanel.IsOpen)
            return;

        // Sous-panneau ouvert : seul Annuler agit, il ramène au menu.
        if (IsOpen(controlsPanel) || IsOpen(soundPanel))
        {
            if (GameInput.CancelPressed)
            {
                if (controlsPanel != null) controlsPanel.SetActive(false);
                if (soundPanel != null) soundPanel.SetActive(false);
                menuPanel.SetActive(true);
                HighlightButton(currentIndex);
            }
            return;
        }

        int nav = GameInput.MenuVertical;
        if (nav != 0 && Time.unscaledTime - lastInputTime > inputCooldown)
        {
            MoveSelection(-nav);
            lastInputTime = Time.unscaledTime;
        }

        if (GameInput.SubmitPressed)
        {
            ValidateSelection();
        }
    }

    private static bool IsOpen(GameObject panel)
    {
        return panel != null && panel.activeSelf;
    }

    private void MoveSelection(int direction)
    {
        SoundManager.Instance?.PlayUIMove();
        currentIndex = (currentIndex + direction + menuButtons.Count) % menuButtons.Count;
        HighlightButton(currentIndex);
    }

    private void HighlightButton(int index)
    {
        if (index != ResetIndex)
            confirmReset = false;
        SetLabel(HeroIndex, $"Héros : {(Hero.IsChosen ? Hero.Current.id : "à choisir")}");
        SetLabel(ResetIndex, confirmReset ? "Tout effacer ?" : "Nouvelle partie");
        UIKit.Highlight(menuButtons, index, selectionArrow);
    }

    private void SetLabel(int index, string text)
    {
        menuButtons[index].GetComponentInChildren<TMP_Text>().text = text;
    }


    private void ValidateSelection()
    {
        SoundManager.Instance?.PlayUIMove();
        switch (currentIndex)
        {
            case 0:
                OnPlayButton();
                break;
            case HeroIndex:
                OnHeroButton();
                break;
            case 2:
                OnControlsButton();
                break;
            case 3:
                OnSoundButton();
                break;
            case ResetIndex:
                OnResetSaveButton();
                break;
            case CreditsIndex:
                CreditsPanel.Open();
                break;
            case ComfortIndex:
                ComfortPanel.Open();
                break;
            case QuitIndex:
                OnQuitButton();
                break;
        }
    }

    public void OnPlayButton()
    {
        if (closing)
            return;

        // Première partie : on choisit sa classe avant d'entrer dans le monde.
        if (!Hero.IsChosen && FindAnyObjectByType<PlayerController>() != null)
        {
            HeroSelect.Open(true, OnPlayButton);
            return;
        }
        if (!GameProgress.Data.prologueRead && GameProgress.Data.completedDungeons.Count == 0 && FindAnyObjectByType<PlayerController>() != null)
        {
            // L'histoire commence dans la chambre : c'est elle qui raconte.
            closing = true;
            GameProgress.Data.prologueRead = true;
            GameFlow.Opening = true;
            ScreenFader.FadeAndLoadScene(WayHome.Scene, 1f);
            return;
        }
        closing = true;

        if (playerController == null)
            playerController = FindAnyObjectByType<PlayerController>();
        if (dualAnimController == null)
            dualAnimController = FindAnyObjectByType<DualAnimPlayerController>();

        if (playerController != null)
            playerController.enabled = true;
        if (dualAnimController != null)
            dualAnimController.enabled = true;

        if (menuVirtualCamera != null)
            menuVirtualCamera.Priority = 0;
        if (gameplayVirtualCamera != null)
            gameplayVirtualCamera.Priority = 20;

        playerInput = GameInput.FindPlayerInput();
        if (playerInput != null && !playerInput.enabled)
            playerInput.enabled = true;

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");

        if (menuPanel != null)
            menuPanel.SetActive(false);

        if (selectionArrow != null)
            selectionArrow.gameObject.SetActive(false);
        SceneManager.UnloadSceneAsync(menuSceneName);
    }

    public void OnHeroButton()
    {
        HeroSelect.Open(true, () => HighlightButton(currentIndex));
    }

    public void OnControlsButton()
    {
        if (controlsPanelUI == null)
            controlsPanelUI = controlsPanel.GetComponent<ControlsPanelUI>();
        if (controlsPanelUI != null)
            controlsPanelUI.menuPanel = menuPanel;
        menuPanel.SetActive(false);
        controlsPanel.SetActive(true);
    }

    public void OnSoundButton()
    {
        if (soundPanelUI == null)
            soundPanelUI = soundPanel.GetComponent<SoundPanelUI>();
        if (soundPanelUI != null)
            soundPanelUI.menuPanel = menuPanel;
        menuPanel.SetActive(false);
        soundPanel.SetActive(true);

        if (soundPanelUI != null && soundPanelUI.musicSlider != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(soundPanelUI.musicSlider.gameObject);
    }


    public void OnQuitButton()
    {
        if (selectionArrow != null)
            selectionArrow.gameObject.SetActive(false);
        Application.Quit();
    }
    /// <summary>Efface la partie au second appui seulement.</summary>
    public void OnResetSaveButton()
    {
        confirmReset = !confirmReset;
        HighlightButton(currentIndex);
        if (confirmReset)
            return;

        if (GameManager.Instance != null)
            GameManager.Instance.ResetProgress();
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification("Progression réinitialisée");
        HighlightButton(currentIndex);
    }
}
