using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Vie dans le monde réel : ranger la maison la rend plus lumineuse, ouvre les portes et apaise le héros.</summary>
public class HomeLife : MonoBehaviour
{
    /// <summary>Or offert une seule fois quand tout est rangé.</summary>
    public const int TidyGold = 300;

    private const float DoorProgress = 0.5f;

    public static HomeLife Instance { get; private set; }

    public Light daylight;
    public Color gloomyLight = new Color(0.3f, 0.34f, 0.42f);
    public Color sunnyLight = new Color(1f, 0.9f, 0.72f);
    public Color gloomyAmbient = new Color(0.29f, 0.29f, 0.33f);
    public Color sunnyAmbient = new Color(0.55f, 0.5f, 0.44f);
    [Tooltip("Portes ouvertes quand la moitié de la chambre est rangée")]
    public GameObject[] doors;
    public RealLife realLife;
    public Blur blur;

    private static readonly string[] Milestones =
    {
        "Encore ce désordre... Je n'ai pas la force. Mais là-bas, dans l'autre monde, je suis quelqu'un.",
        "On revoit un peu le sol. Chaque victoire là-bas m'aide à avancer ici.",
        "La moitié ! J'ose enfin ouvrir la porte de ma chambre.",
        "Il fait plus clair, ou c'est moi ? J'ai presque envie d'inviter quelqu'un.",
        "C'est fini. Tout est rangé. Je me sens enfin chez moi."
    };

    private PlayerStats stats;
    private Canvas canvas;
    private readonly List<GameObject> counters = new List<GameObject>();
    private TextMeshProUGUI progressText, pointsText, thoughtText, mindText;
    private Image fill, mindFill;
    private CanvasGroup thought;
    private Coroutine thinking;
    private List<string> awaited = new List<string>();
    private int milestone;
    private int shownRemaining = -1;
    private float brightness;
    private bool resting;
    private readonly Dictionary<string, int> stepOfThought = new Dictionary<string, int>();

    private static float Progress => 1f - AchievementPickup.Remaining / (float)Mathf.Max(1, AchievementPickup.Total);
    private static int CurrentMilestone => AchievementPickup.Remaining == 0 ? 4 : Mathf.FloorToInt(Progress * 4f);

    /// <summary>Table de chevet où le téléphone est posé.</summary>
    public Collider Phone { get; private set; }

    private void Awake()
    {
        Instance = this;
        Phone = FindObjectsByType<HomeSpot>(FindObjectsSortMode.None).First(s => s.isPhone).GetComponent<Collider>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        stats = FindAnyObjectByType<PlayerStats>();
        GameProgress.Data.rested = false;
        BuildInterface();
        milestone = CurrentMilestone;
        brightness = Progress;
        OpenDoors(false);
        GameProgress.Data.homeTidied = milestone == 4;
        realLife.Show(GameProgress.Data.stepsTaken);
        if (GameFlow.Opening)
        {
            GameFlow.Opening = false;
            StartCoroutine(Open());
            return;
        }
        var thoughts = new List<string> { FirstThought() };
        AddNewSteps(thoughts);
        if (Mind.Blur == 2)
            thoughts.Add("De l'herbe, dans ma chambre ? Et cette musique... Elle vient de derrière le mur.");
        if (Mind.Tired)
            thoughts.Add("Mes yeux brûlent. Je devrais dormir un peu avant d'y retourner.");
        if (!string.IsNullOrEmpty(GameProgress.Data.voicemail))
            thoughts.Insert(1, TakeVoicemail());
        Think(thoughts, 7f);
        WayHome.ByChoice = false;
        GameFlow.Defeated = false;
    }

    /// <summary>Ce qui lui vient en rentrant, selon ce qui s'est passé là-bas.</summary>
    private string FirstThought()
    {
        if (GameFlow.Defeated)
            return GameFlow.LostWave
                ? "La vague a tout emporté. Et pourtant Kael a dit : « Demain est une autre chance. »"
                : "Je suis tombé. Ce n'est pas grave. On se relève, là-bas. Ici aussi.";
        if (FamilyCall.Ringing)
            return $"Le téléphone sonne encore. C'est {FamilyCall.Caller}.";
        if (Story.DoorReady)
            return "Le Refuge a tenu bon. Il n'y a plus de vague. Juste la porte d'entrée.";

        Story.Land heart = GameFlow.ReturningFrom != null ? Story.LandOf(GameFlow.ReturningFrom) : null;
        if (heart != null)
            return heart.heart == GameFlow.ReturningFrom ? heart.thought : "Un Sceau a cédé là-bas. Ici aussi, quelque chose se desserre.";
        if (WayHome.ByChoice)
            return "Je suis rentré. Rien ne m'y obligeait. C'est nouveau.";
        if (milestone == 4)
            return "Quel calme... Un dernier coup d'œil, et je retourne au Refuge.";
        return Milestones[milestone];
    }

    /// <summary>
    /// Le début de l'histoire, sans rien expliquer : une chambre fermée, un téléphone qui sonne puis se tait,
    /// et un écran où quelqu'un l'attend.
    /// </summary>
    private IEnumerator Open()
    {
        foreach (GameObject panel in counters)
            panel.SetActive(false);
        yield return new WaitForSeconds(1.5f);
        FamilyCall.Instance.RingForOpening();
        Think("...", 2f);
        yield return new WaitWhile(() => FamilyCall.Ringing);
        yield return new WaitForSeconds(1.5f);
        Think(new List<string> { "Demain. Je rappellerai demain.", "Au Refuge, ils doivent se demander où je suis." }, 5f);
    }

    /// <summary>Au téléphone : la touche d'interaction fait avancer la conversation, et rien d'autre.</summary>
    public bool Talking { get; private set; }
    private bool nextLine;

    public void NextLine() => nextLine = true;

    /// <summary>Décroche le téléphone.</summary>
    public void TakeCall()
    {
        if (FamilyCall.Instance.IsOpening)
        {
            Think("Je regarde l'écran jusqu'à ce qu'il s'éteigne.");
            return;
        }
        var thoughts = new List<string>(FamilyCall.Instance.Answer());
        SoundManager.Instance.PlayUIOpen();
        AddNewSteps(thoughts);
        Think(thoughts, 5f);
        Talking = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    /// <summary>Le téléphone s'est tu avant qu'il décroche, alors qu'il était là.</summary>
    public void HearVoicemail() => Think(TakeVoicemail(), 7f);

    private static string TakeVoicemail()
    {
        string message = GameProgress.Data.voicemail;
        GameProgress.Data.voicemail = null;
        return message;
    }

    /// <summary>La fin de l'histoire : ouvrir la porte et sortir.</summary>
    public void GoOutside()
    {
        Interlude.Open(Interlude.Epilogue, true, () =>
        {
            GameProgress.Data.wentOutside = true;
            if (GameManager.Instance != null)
                GameManager.Instance.SaveGame();
            Think("L'air frais m'a fait du bien. Je peux retourner au Refuge quand je veux. Par envie, plus par fuite.", 8f);
        });
    }

    private void BuildInterface()
    {
        RectTransform root = UIKit.Canvas("HomeCanvas", 5);
        SceneManager.MoveGameObjectToScene(root.gameObject, gameObject.scene);
        canvas = root.GetComponent<Canvas>();

        Image panel = UIKit.Image(root, "Progress", UITheme.Get.panel, Color.white);
        UIKit.Place(panel, new Vector2(0f, 1f), new Vector2(255f, -100f), new Vector2(460f, 160f));
        progressText = AddLabel(panel, "", 28f, UITheme.Gold, 42f);
        Image back = UIKit.Image(panel.transform, "Back", null, new Color(0f, 0f, 0f, 0.6f));
        UIKit.Place(back, Vector2.one * 0.5f, new Vector2(0f, 2f), new Vector2(390f, 24f));
        fill = UIKit.Image(back.transform, "Fill", null, new Color(0.95f, 0.7f, 0.3f));
        UIKit.Stretch(fill, 3f);
        pointsText = AddLabel(panel, "", 24f, UITheme.Cream, -40f);

        Image mind = UIKit.Image(root, "Mind", UITheme.Get.panel, Color.white);
        UIKit.Place(mind, new Vector2(0f, 1f), new Vector2(255f, -240f), new Vector2(460f, 110f));
        mindText = AddLabel(mind, "", 26f, UITheme.Gold, 20f);
        Image mindBack = UIKit.Image(mind.transform, "Back", null, new Color(0f, 0f, 0f, 0.6f));
        UIKit.Place(mindBack, Vector2.one * 0.5f, new Vector2(0f, -20f), new Vector2(390f, 24f));
        mindFill = UIKit.Image(mindBack.transform, "Fill", null, new Color(0.45f, 0.75f, 0.95f));
        UIKit.Stretch(mindFill, 3f);

        counters.Add(panel.gameObject);
        counters.Add(mind.gameObject);

        Image bubble = UIKit.Image(root, "Thought", UITheme.Get.panel, Color.white);
        UIKit.Place(bubble, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1150f, 130f));
        thought = bubble.gameObject.AddComponent<CanvasGroup>();
        thought.alpha = 0f;
        thoughtText = UIKit.Text(bubble.transform, "Text", "", 30f, UITheme.Cream);
        thoughtText.fontStyle = FontStyles.Italic;
        UIKit.Stretch(thoughtText, 25f);
    }

    private static TextMeshProUGUI AddLabel(Image parent, string text, float size, Color color, float y)
    {
        TextMeshProUGUI label = UIKit.Text(parent.transform, "Label", text, size, color);
        UIKit.Place(label, Vector2.one * 0.5f, new Vector2(0f, y), new Vector2(420f, 40f));
        return label;
    }

    private void Update()
    {
        canvas.enabled = !SceneManager.GetSceneByName("MenuScene").isLoaded && !GameFlow.VictoryOpen;

        // La lumière suit le rangement en douceur.
        brightness = Mathf.MoveTowards(brightness, Progress, Time.deltaTime * 0.1f);
        daylight.color = Color.Lerp(gloomyLight, sunnyLight, brightness);
        daylight.intensity = Mathf.Lerp(0.3f, 1f, brightness);
        RenderSettings.ambientLight = Color.Lerp(gloomyAmbient, sunnyAmbient, brightness);

        pointsText.SetText("Points de succès : {0}", stats.baseStats.achievement);
        mindText.SetText("Énergie mentale : {0} / {1}", Mind.Energy, Mind.Max);
        mindFill.rectTransform.anchorMax = new Vector2(Mind.Energy / (float)Mind.Max, 1f);
        if (shownRemaining == AchievementPickup.Remaining)
            return;
        shownRemaining = AchievementPickup.Remaining;
        progressText.SetText("Ranger la maison : {0} / {1}", AchievementPickup.Total - shownRemaining, AchievementPickup.Total);
        fill.rectTransform.anchorMax = new Vector2(Progress, 1f);
        fill.enabled = Progress > 0f;
    }

    /// <summary>À appeler après chaque objet rangé, avant la sauvegarde.</summary>
    public void OnTidied(Vector3 position)
    {
        Effects.Burst(position, Effects.Gold, 1f, 25);
        SoundManager.Instance.PlayItemPickup();
        if (CurrentMilestone <= milestone)
            return;

        milestone = CurrentMilestone;
        OpenDoors(true);
        string message = Milestones[milestone];
        if (milestone == 4)
        {
            GameProgress.Data.homeTidied = true;
            stats.AddGold(TidyGold);
            message += $" <color=#FFD166>(+{TidyGold} or)</color>";
        }
        Mind.Change(Mind.Tidying);
        var thoughts = new List<string> { message };
        AddNewSteps(thoughts);
        Think(thoughts, 7f);
    }

    /// <summary>Les nouveaux pas : chacun se verra dans la maison au moment où il y pense.</summary>
    private void AddNewSteps(List<string> thoughts)
    {
        int step = GameProgress.Data.stepsTaken;
        foreach (string text in Mind.TakeNewSteps())
        {
            stepOfThought[text] = step++;
            thoughts.Add(text);
        }
    }

    private void OpenDoors(bool withSound)
    {
        if (Progress < DoorProgress && !GameProgress.Data.waveWon)
            return;
        foreach (GameObject door in doors)
        {
            if (withSound && door.activeSelf)
                SoundManager.Instance.PlayUIOpen();
            door.SetActive(false);
        }
    }

    public void Think(string text, float duration = 5f) => Think(new List<string> { text }, duration);

    /// <summary>Plusieurs pensées, l'une après l'autre.</summary>
    private void Think(List<string> texts, float duration)
    {
        if (thinking != null)
        {
            StopCoroutine(thinking);
            // Pensées interrompues : ce qu'elles annonçaient est tout de même arrivé.
            foreach (string text in awaited)
                RevealStepOf(text);
        }
        awaited = texts.ToList();
        Talking = false;
        thinking = StartCoroutine(ThinkRoutine(texts, duration));
    }

    private IEnumerator ThinkRoutine(List<string> texts, float duration)
    {
        foreach (string text in texts)
        {
            thoughtText.text = text;
            RevealStepOf(text);
            for (; thought.alpha < 1f; thought.alpha += Time.deltaTime * 4f)
                yield return null;
            nextLine = false;
            for (float t = 0f; t < duration && !nextLine; t += Time.deltaTime)
                yield return null;
            for (; thought.alpha > 0f; thought.alpha -= Time.deltaTime * 2f)
                yield return null;
        }
        thinking = null;
        Talking = false;
    }

    private void RevealStepOf(string text)
    {
        if (stepOfThought.Remove(text, out int step))
            realLife.Reveal(step);
    }

    /// <summary>Dormir : la prochaine sortie se fait avec une endurance qui revient plus vite.</summary>
    public void Rest()
    {
        if (!resting)
            StartCoroutine(RestRoutine());
    }

    private IEnumerator RestRoutine()
    {
        resting = true;
        Image shade = UIKit.Image(canvas.transform, "Sleep", null, Color.clear);
        UIKit.Stretch(shade);
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            shade.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        GameProgress.Data.rested = true;
        Mind.Rest();
        blur.Refresh(true);
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
        yield return new WaitForSeconds(0.8f);
        for (float t = 1f; t > 0f; t -= Time.deltaTime)
        {
            shade.color = new Color(0f, 0f, 0f, t);
            yield return null;
        }
        Destroy(shade.gameObject);
        Think("Ça va mieux. Reposé, je récupérerai mon endurance plus vite lors de ma prochaine sortie.");
        resting = false;
    }
}
