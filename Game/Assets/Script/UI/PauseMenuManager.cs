using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class PauseMenuManager : MonoBehaviour
{
    [Header("UI")]
    public GameObject pauseMenuPanel;
    public List<Button> pauseMenuButtons;
    public RectTransform selectionArrow;
    public GameObject controlsPanel;
    public GameObject soundPanel;
    public ControlsPanelUI controlsPanelUI;
    public SoundPanelUI soundPanelUI;
    private float navCooldown = 0.25f;
    private float lastNavTime = 0f;
    private int currentIndex = 0;
    private bool closing;

    private PlayerInput playerInput;
    private Coroutine saveFeedback;

    public static void Open()
    {
        if (!ScreenFader.IsFading && !SceneManager.GetSceneByName("PauseMenu").isLoaded)
            SceneManager.LoadScene("PauseMenu", LoadSceneMode.Additive);
    }

    private void Highlight()
    {
        if (RealStyle.Active)
            RealStyle.Highlight(pauseMenuButtons, currentIndex);
        else
            UIKit.Highlight(pauseMenuButtons, currentIndex, selectionArrow);
    }

    private void Start()
    {
        currentIndex = 0;
        if (RealStyle.Active)
        {
            RealStyle.Apply(gameObject);
            selectionArrow.gameObject.SetActive(false);
        }
        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && pauseMenuButtons[0] != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[0].gameObject);

        playerInput = GameInput.FindPlayerInput();
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("UI");

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);

        if (controlsPanel != null)
            controlsPanel.SetActive(false);
        if (soundPanel != null)
            soundPanel.SetActive(false);

        if (controlsPanelUI != null)
            controlsPanelUI.menuPanel = pauseMenuPanel;
        if (soundPanelUI != null)
            soundPanelUI.menuPanel = pauseMenuPanel;

        if (pauseMenuButtons != null && pauseMenuButtons.Count >= 5)
        {
            pauseMenuButtons[0].onClick.AddListener(ResumeGame);
            pauseMenuButtons[1].onClick.AddListener(OnControlsButton);
            pauseMenuButtons[2].onClick.AddListener(OnSoundButton);
            pauseMenuButtons[3].onClick.AddListener(OnSaveButton);
            pauseMenuButtons[4].onClick.AddListener(OnQuitButton);
            AddButtons();
        }

        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && pauseMenuButtons[0] != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[0].gameObject);

        Time.timeScale = 0f;
    }

    /// <summary>Avant « Quitter » : la carte dans le monde ouvert, le confort, et le retour chez soi quand il est possible.</summary>
    private void AddButtons()
    {
        var panel = (RectTransform)pauseMenuPanel.transform;
        if (WorldAtlas.Instance != null)
            UIKit.InsertButton(pauseMenuButtons, 4, "Carte", WorldMapScreen.Open, panel);
        UIKit.InsertButton(pauseMenuButtons, pauseMenuButtons.Count - 1, "Confort", ComfortPanel.Open, panel);
        if (WayHome.Allowed)
            UIKit.InsertButton(pauseMenuButtons, pauseMenuButtons.Count - 1, "Rentrer chez moi", OnHomeButton, panel);
    }

    public void OnHomeButton()
    {
        if (closing)
            return;
        ResumeGame();
        WayHome.Go();
    }

    private void OnEnable()
    {
        currentIndex = 0;
        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && pauseMenuButtons[0] != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[0].gameObject);

        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && pauseMenuButtons[0] != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[0].gameObject);

        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && selectionArrow != null)
        {
            Highlight();
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
    }

    private void Update()
    {
        GameInput.ReleaseSelectedButton();
        if (closing || WorldMapScreen.IsOpen || ComfortPanel.IsOpen)
            return;

        // Sous-panneau ouvert : seul Annuler agit, il ramène au menu.
        if (IsOpen(controlsPanel) || IsOpen(soundPanel))
        {
            if (GameInput.CancelPressed)
            {
                if (controlsPanel != null) controlsPanel.SetActive(false);
                if (soundPanel != null) soundPanel.SetActive(false);
                pauseMenuPanel.SetActive(true);
                SelectCurrentButton();
            }
            return;
        }

        if (pauseMenuButtons == null || pauseMenuButtons.Count == 0)
            return;

        bool moved = false;
        if (Time.unscaledTime - lastNavTime > navCooldown)
        {
            int nav = GameInput.MenuVertical;

            if (nav > 0 && currentIndex > 0)
            {
                currentIndex--;
                moved = true;
            }
            else if (nav < 0 && currentIndex < pauseMenuButtons.Count - 1)
            {
                currentIndex++;
                moved = true;
            }

            if (moved)
            {
                lastNavTime = Time.unscaledTime;
                if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && pauseMenuButtons[currentIndex] != null && UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[currentIndex].gameObject);
            }
        }

        if (pauseMenuButtons != null && pauseMenuButtons.Count > 0 && selectionArrow != null)
        {
            Highlight();
        }

        if (GameInput.CancelPressed)
            ResumeGame();
        else if (GameInput.SubmitPressed)
            pauseMenuButtons[currentIndex].onClick.Invoke();
    }

    private static bool IsOpen(GameObject panel)
    {
        return panel != null && panel.activeSelf;
    }

    private void SelectCurrentButton()
    {
        if (pauseMenuButtons != null && currentIndex < pauseMenuButtons.Count && pauseMenuButtons[currentIndex] != null
            && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(pauseMenuButtons[currentIndex].gameObject);
    }

    public void ResumeGame()
    {
        if (closing)
            return;
        closing = true;

        Time.timeScale = 1f;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
        if (selectionArrow != null)
            selectionArrow.gameObject.SetActive(false);
        SceneManager.UnloadSceneAsync("PauseMenu");
    }

    public void OnControlsButton()
    {
        if (controlsPanelUI != null)
            controlsPanelUI.menuPanel = pauseMenuPanel;
        pauseMenuPanel.SetActive(false);
        controlsPanel.SetActive(true);
    }

    public void OnSoundButton()
    {
        if (soundPanelUI != null)
            soundPanelUI.menuPanel = pauseMenuPanel;
        pauseMenuPanel.SetActive(false);
        soundPanel.SetActive(true);

        if (soundPanelUI != null && soundPanelUI.musicSlider != null && UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(soundPanelUI.musicSlider.gameObject);
    }


    public void OnSaveButton()
    {
        GameManager.Instance?.SaveGame();
        if (saveFeedback == null)
            saveFeedback = StartCoroutine(ShowSaved());
    }

    private IEnumerator ShowSaved()
    {
        var label = pauseMenuButtons[3].GetComponentInChildren<TMP_Text>();
        string text = label.text;
        label.text = "Sauvegardé !";
        yield return new WaitForSecondsRealtime(1.5f);
        label.text = text;
        saveFeedback = null;
    }

    public void OnQuitButton()
    {
        Time.timeScale = 1f;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
        if (selectionArrow != null)
            selectionArrow.gameObject.SetActive(false);
        Application.Quit();
    }
}

