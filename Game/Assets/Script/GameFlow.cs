using System.Collections;
using System.Linq;
using Cinemachine;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Présent pendant toute la partie : gère le curseur, annonce les donjons terminés
/// et affiche l'écran de fin quand ils le sont tous.
/// </summary>
public class GameFlow : MonoBehaviour
{
    /// <summary>Vrai si le retour dans la prochaine scène doit annoncer un donjon terminé.</summary>
    public static bool AnnounceDungeon { get; set; }

    public static bool VictoryOpen { get; private set; }

    private PlayerInput playerInput;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        AnnounceDungeon = false;
        VictoryOpen = false;
        GameProgress.Reload();
        var host = new GameObject(nameof(GameFlow));
        DontDestroyOnLoad(host);
        host.AddComponent<GameFlow>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        InputSystem.onDeviceChange -= OnDeviceChange;
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (change == InputDeviceChange.Added)
            PairDevices();
    }

    /// <summary>
    /// Associe tous les périphériques au joueur, y compris une manette branchée en cours de partie :
    /// sans « control scheme », PlayerInput ne le fait pas lui-même.
    /// </summary>
    private void PairDevices()
    {
        if (playerInput == null || !playerInput.user.valid)
            return;

        foreach (InputDevice device in InputSystem.devices)
        {
            if ((device is Keyboard || device is Mouse || device is Gamepad) && !playerInput.devices.Contains(device))
                InputUser.PerformPairingWithDevice(device, playerInput.user);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        playerInput = GameInput.FindPlayerInput();
        PairDevices();
        if (scene.name != "Design world")
            KeepCameraInsideRoom();

        // Les salles des miroirs n'ont pas d'EventSystem : la souris et les réglages du son y seraient inertes.
        if (mode == LoadSceneMode.Single && FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        if (mode == LoadSceneMode.Single && AnnounceDungeon)
        {
            AnnounceDungeon = false;
            StartCoroutine(AnnounceProgress());
        }
    }

    /// <summary>Dans les donjons, rapproche la caméra du joueur au lieu de la laisser dans un mur.</summary>
    private static void KeepCameraInsideRoom()
    {
        foreach (CinemachineFreeLook camera in FindObjectsByType<CinemachineFreeLook>(FindObjectsSortMode.None))
        {
            if (camera.GetComponent<CinemachineCollider>() != null)
                continue;

            var walls = camera.gameObject.AddComponent<CinemachineCollider>();
            walls.m_IgnoreTag = "Player";
            walls.m_Strategy = CinemachineCollider.ResolutionStrategy.PullCameraForward;
            walls.m_MinimumDistanceFromTarget = 0.5f;
            walls.m_CameraRadius = 0.2f;
            walls.m_Damping = 0.3f;
            camera.AddExtension(walls);
        }
    }

    private void Update()
    {
        if (playerInput == null || playerInput.currentActionMap == null)
            return;

        bool playing = !VictoryOpen && Time.timeScale > 0f && playerInput.currentActionMap.name == "Player";
        CursorLockMode mode = playing ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != mode)
            Cursor.lockState = mode;
        if (Cursor.visible == playing)
            Cursor.visible = !playing;
    }

    private IEnumerator AnnounceProgress()
    {
        yield return new WaitForSecondsRealtime(1f);

        if (GameProgress.AllDungeonsCompleted && !GameProgress.Data.victoryShown)
        {
            yield return ShowVictory();
        }
        else if (QuestManager.Instance != null)
        {
            QuestManager.Instance.ShowQuestNotification(
                $"Donjon terminé : {GameProgress.Data.completedDungeons.Count}/{GameProgress.DungeonCount}\n+{GameProgress.DungeonGold} or");
        }
    }

    private IEnumerator ShowVictory()
    {
        VictoryOpen = true;
        GameProgress.Data.victoryShown = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("UI");
        Time.timeScale = 0f;
        GameObject screen = BuildVictoryScreen();

        // Évite qu'un appui en cours ne ferme l'écran avant qu'il ait été vu.
        yield return new WaitForSecondsRealtime(1f);
        while (!GameInput.SubmitPressed)
        {
            if (GameInput.CancelPressed)
                Application.Quit();
            yield return null;
        }

        Destroy(screen);
        Time.timeScale = 1f;
        VictoryOpen = false;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
    }

    private static GameObject BuildVictoryScreen()
    {
        var root = new GameObject("VictoryScreen", typeof(Canvas), typeof(CanvasScaler));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var background = new GameObject("Background", typeof(Image));
        background.transform.SetParent(root.transform, false);
        background.GetComponent<Image>().color = new Color(0.04f, 0.04f, 0.07f, 0.94f);
        Stretch(background.GetComponent<RectTransform>(), 0f, 1f);

        AddText(root.transform, "Le Refuge est sauvé", 96f, 0.55f, 0.85f);
        AddText(root.transform, "Les quatre donjons sont terminés.\nMerci d'avoir joué !", 44f, 0.3f, 0.55f);
        AddText(root.transform, "Entrée / A : continuer à explorer     Échap / B : quitter le jeu", 30f, 0.08f, 0.2f);
        return root;
    }

    private static void AddText(Transform parent, string text, float size, float bottom, float top)
    {
        var label = new GameObject("Text", typeof(TextMeshProUGUI));
        label.transform.SetParent(parent, false);
        var tmp = label.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        Stretch(tmp.rectTransform, bottom, top);
    }

    private static void Stretch(RectTransform rect, float bottom, float top)
    {
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(1f, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
