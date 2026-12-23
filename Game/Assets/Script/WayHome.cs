using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Rentrer chez soi à tout moment, en maintenant une touche : même en plein donjon, qui sera à refaire.
/// Affiche aussi l'appel en cours, et le temps qu'il reste pour y répondre.
/// </summary>
public class WayHome : MonoBehaviour
{
    public const string Scene = "House Interior";
    private const float HoldTime = 1.2f;

    /// <summary>Vrai jusqu'à l'arrivée à la maison si le joueur a choisi de rentrer.</summary>
    public static bool ByChoice { get; set; }

    private Canvas canvas;
    private TextMeshProUGUI label;
    private Image fill;
    private PlayerController hero;
    private PlayerInput input;
    private float held;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState() => ByChoice = false;

    /// <summary>Partout, sauf pendant la vague finale : le Refuge a besoin de lui.</summary>
    public static bool Allowed => !ScreenFader.IsFading && !GameFlow.VictoryOpen && !GameFlow.Defeated && FinalWave.Running == null
        && FindAnyObjectByType<PlayerController>() != null;

    public static void Go()
    {
        if (!Allowed)
            return;
        ByChoice = true;
        GameProgress.CurrentDungeon = null; // donjon abandonné : il n'est pas validé
        ScreenFader.FadeAndLoadScene(Scene, 0.6f);
    }

    private void Start()
    {
        RectTransform root = UIKit.Canvas("WayHome", 20);
        root.SetParent(transform, false);
        canvas = root.GetComponent<Canvas>();
        Image panel = UIKit.Image(root, "Panel", UITheme.Get.plank, Color.white);
        UIKit.Place(panel, new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(480f, 84f));
        label = UIKit.Text(panel.transform, "Text", "", 20f, UITheme.Cream);
        UIKit.Place(label, Vector2.one * 0.5f, new Vector2(0f, 7f), new Vector2(450f, 60f));
        Image back = UIKit.Image(panel.transform, "Back", null, new Color(0f, 0f, 0f, 0.6f));
        UIKit.Place(back, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(420f, 5f));
        fill = UIKit.Image(back.transform, "Fill", null, UITheme.Gold);
        UIKit.Stretch(fill);
        canvas.enabled = false;
    }

    private void Update()
    {
        if (hero == null)
        {
            hero = FindAnyObjectByType<PlayerController>();
            input = hero != null ? hero.GetComponent<PlayerInput>() : null;
        }
        bool playing = hero != null && hero.enabled && Time.timeScale > 0f && FinalWave.Running == null && !ScreenFader.IsFading
            && input != null && input.currentActionMap != null && input.currentActionMap.name == "Player";
        held = playing && GameInput.HomeHeld ? held + Time.deltaTime : 0f;
        canvas.enabled = playing && (held > 0f || FamilyCall.Ringing);
        if (!canvas.enabled)
            return;

        // Perdu au Refuge, il entend encore sonner, mais ne sait plus qui l'appelle.
        string hold = $"Maintenir <color=#FFD166><b>{GameInput.HomeLabel}</b></color> pour rentrer";
        if (FamilyCall.Ringing)
        {
            string who = Mind.Blur == Blur.Levels ? "Un téléphone sonne, très loin" : $"Le téléphone sonne : c'est {FamilyCall.Caller}";
            label.text = $"{who}\n{hold} ({Mathf.CeilToInt(FamilyCall.Instance.Left)} s)";
        }
        else
        {
            label.text = GameProgress.CurrentDungeon == null ? "Rentrer chez moi..." : Story.LandOf(GameProgress.CurrentDungeon)?.GuardianWaits == true
                ? "Rentrer chez moi...\nLe gardien t'attendra" : "Rentrer chez moi...\nCe donjon sera à refaire";
        }
        fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(held / HoldTime), 1f);
        fill.enabled = held > 0f;
        if (held >= HoldTime)
        {
            held = 0f;
            Go();
        }
    }
}
