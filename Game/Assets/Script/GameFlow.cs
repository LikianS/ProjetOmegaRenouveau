using System.Collections;
using System.Linq;
using Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Users;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Présent pendant toute la partie : gère le curseur, annonce les donjons terminés
/// et fête la vague finale repoussée.
/// </summary>
public class GameFlow : MonoBehaviour
{
    /// <summary>Vrai si le retour dans la prochaine scène doit annoncer un donjon terminé.</summary>
    public static bool AnnounceDungeon { get; set; }

    /// <summary>Donjon que le héros vient de terminer, le temps de la scène où il rentre. Null sinon.</summary>
    public static string ReturningFrom { get; private set; }

    /// <summary>Le héros rentre après une défaite, éventuellement celle de la vague finale.</summary>
    public static bool Defeated { get; set; }
    public static bool LostWave { get; private set; }

    public static bool VictoryOpen { get; private set; }

    /// <summary>Nouvelle partie : l'histoire commence dans la chambre.</summary>
    public static bool Opening { get; set; }

    private static GameFlow instance;
    private int daysAway;
    private PlayerInput playerInput;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        AnnounceDungeon = false;
        VictoryOpen = false;
        Defeated = false;
        Opening = false;
        GameProgress.Reload();
        var host = new GameObject(nameof(GameFlow));
        DontDestroyOnLoad(host);
        instance = host.AddComponent<GameFlow>();
        instance.daysAway = Mind.WelcomeBack();
        new GameObject(nameof(FamilyCall), typeof(FamilyCall)).transform.SetParent(host.transform);
        host.AddComponent<WayHome>();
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
        Comfort.TuneCameras();
        if (mode == LoadSceneMode.Single)
            RoomMood.Settle(scene, Story.LandOfRoom(scene.name));
        if (scene.name != "Design world")
        {
            KeepCameraInsideRoom(scene);
            StartCoroutine(LookAhead());
        }

        // Les salles des miroirs n'ont pas d'EventSystem : la souris et les réglages du son y seraient inertes.
        if (mode == LoadSceneMode.Single && FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        if (mode != LoadSceneMode.Single)
            return;
        if (string.IsNullOrEmpty(GameProgress.CurrentDungeon))
            Favors.RestoreSecondChance();
        Story.Land roomLand = Story.LandOfRoom(scene.name);
        if (roomLand != null)
            Species.SettleRoom(roomLand);
        ReturningFrom = AnnounceDungeon ? GameProgress.Data.completedDungeons.Last() : null;
        if (scene.name == "Design world" && daysAway > 0)
        {
            StartCoroutine(AnnounceAbsence(daysAway));
            daysAway = 0;
        }
        if (AnnounceDungeon)
        {
            AnnounceDungeon = false;
            StartCoroutine(AnnounceProgress());
        }
        else if (Story.LandOf(GameProgress.CurrentDungeon) != null)
        {
            StartCoroutine(SetMood(Story.LandOf(GameProgress.CurrentDungeon).emotion));
        }
    }

    /// <summary>À l'entrée d'une salle, place la caméra derrière le joueur plutôt que face à lui.</summary>
    private static IEnumerator LookAhead()
    {
        yield return null;
        var player = FindAnyObjectByType<PlayerController>();
        if (player == null)
            yield break;

        Vector3 target = player.transform.position + Vector3.up;
        Vector3 eye = target - ClearestView(target, player.transform.forward) * 4f + Vector3.up;
        foreach (CinemachineFreeLook camera in FindObjectsByType<CinemachineFreeLook>(FindObjectsSortMode.None))
            camera.ForceCameraPosition(eye, Quaternion.LookRotation(target - eye));
    }

    /// <summary>Droit devant si la caméra a du recul derrière le héros, sinon le côté le plus dégagé.</summary>
    private static Vector3 ClearestView(Vector3 target, Vector3 forward)
    {
        Vector3 best = forward;
        float most = 0f;
        foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
        {
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * forward;
            float room = 4f;
            foreach (RaycastHit hit in Physics.SphereCastAll(target, 0.3f, Vector3.up - way * 4f, 4f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.CompareTag("Player") && hit.collider.GetComponentInParent<PlayerController>() == null)
                    room = Mathf.Min(room, hit.distance);
            }
            // Un angle plus grand doit valoir nettement mieux.
            if (room > most + 0.5f)
            {
                most = room;
                best = way;
            }
        }
        return best;
    }

    /// <summary>Dans les donjons, garde le héros visible malgré les murs.</summary>
    private static void KeepCameraInsideRoom(Scene scene)
    {
        foreach (CinemachineFreeLook camera in FindObjectsByType<CinemachineFreeLook>(FindObjectsSortMode.None))
        {
            if (camera.GetComponent<RoomCamera>() == null)
                camera.gameObject.AddComponent<RoomCamera>();

            // Derrière les murs d'un donjon, l'ombre plutôt que le ciel du monde.
            if (scene.name == "MenuScene" || camera.gameObject.scene != scene)
                continue;
            Camera lens = camera.transform.root.GetComponentInChildren<Camera>();
            if (lens == null)
                continue;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = RenderSettings.fogColor * 0.12f;
        }
    }

    private void Update()
    {
        if (playerInput == null || playerInput.currentActionMap == null)
            return;
        if (Time.timeScale > 0f && playerInput.currentActionMap.name == "Player")
            GameProgress.Data.playedSinceRest += Time.unscaledDeltaTime;

        bool playing = !VictoryOpen && Time.timeScale > 0f && playerInput.currentActionMap.name == "Player";
        CursorLockMode mode = playing ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != mode)
            Cursor.lockState = mode;
        if (Cursor.visible == playing)
            Cursor.visible = !playing;
    }

    /// <summary>La vie a continué au Refuge, sans reproche.</summary>
    private static IEnumerator AnnounceAbsence(int days)
    {
        yield return new WaitUntil(() => !SceneManager.GetSceneByName("MenuScene").isLoaded && Time.timeSinceLevelLoad > 2f);
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification((days == 1 ? "Un jour a passé" : $"{days} jours ont passé") + " au Refuge\nTa mère a gardé la lampe allumée");
    }

    private IEnumerator AnnounceProgress()
    {
        yield return new WaitForSecondsRealtime(1f);
        if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification(Story.Announce(GameProgress.Data.completedDungeons.Last()) + $"\n+{GameProgress.DungeonGold} or");
    }

    /// <summary>La salle prend l'émotion de sa terre : lumière et ennemis s'y accordent.</summary>
    private static IEnumerator SetMood(Emotion emotion)
    {
        yield return null;
        if (GlobalEmotionManager.Instance != null)
            GlobalEmotionManager.Instance.SetDungeonEmotion(emotion);
    }

    /// <summary>Le héros est tombé, ou le Refuge avec lui : il rentre chez lui, et pourra réessayer.</summary>
    public static void FallBack()
    {
        if (Defeated)
            return;
        LostWave = FinalWave.Running != null;
        Defeated = true;
        if (LostWave)
            GameProgress.Data.wavesLost++;
        Mind.Change(Mind.Defeat);
    }

    /// <summary>La vague finale est repoussée.</summary>
    public static void CelebrateRefuge() => instance.StartCoroutine(instance.ShowVictory());

    private IEnumerator ShowVictory()
    {
        yield return new WaitForSecondsRealtime(1f);
        VictoryOpen = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();

        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("UI");
        Time.timeScale = 0f;
        GameObject screen = BuildVictoryScreen();
        var hero = FindAnyObjectByType<PlayerController>();
        if (hero != null)
            hero.Celebrate(true);

        // Évite qu'un appui en cours ne ferme l'écran avant qu'il ait été vu.
        yield return new WaitForSecondsRealtime(1f);
        while (!GameInput.SubmitPressed)
            yield return null;

        Destroy(screen);
        if (hero != null)
            hero.Celebrate(false);
        Time.timeScale = 1f;
        VictoryOpen = false;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
        ScreenFader.FadeAndLoadScene("House Interior", 1f);
    }

    private static GameObject BuildVictoryScreen()
    {
        RectTransform root = UIKit.Canvas("VictoryScreen", 1000);
        UIKit.Stretch(UIKit.Image(root, "Background", null, new Color(0.04f, 0.04f, 0.07f, 0.35f)));
        Image panel = UIKit.Image(root, "Panel", UITheme.Get.panel, Color.white);
        // À droite, pour laisser voir le héros qui fête sa victoire au centre.
        UIKit.Place(panel, new Vector2(1f, 0.5f), new Vector2(-430f, 0f), new Vector2(800f, 720f));
        UIKit.Place(UIKit.Image(panel.transform, "Icon", UITheme.Get.gate, Color.white),
            new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(150f, 150f));

        AddText(panel, "Le Refuge a tenu bon", 66f, UITheme.RedInk, 80f);
        AddText(panel, (Story.Allies > 0
            ? "Les habitants sont restés à tes côtés."
            : "Un volet s'ouvre. Puis un autre.") + "\nIl est temps de rentrer.", 34f, UITheme.Ink, -80f);
        AddText(panel, "Entrée / A : rentrer à la maison", 26f, UITheme.PaleInk, -270f);
        return root.gameObject;
    }

    private static void AddText(Image panel, string text, float size, Color color, float y)
    {
        UIKit.Place(UIKit.Text(panel.transform, "Text", text, size, color),
            Vector2.one * 0.5f, new Vector2(0f, y), new Vector2(680f, 170f));
    }


}
