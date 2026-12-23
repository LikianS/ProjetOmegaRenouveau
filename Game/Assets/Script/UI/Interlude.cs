using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Quelques phrases plein écran, au début et à la fin : la voix de celui qui joue au Refuge.</summary>
public class Interlude : MonoBehaviour
{
    public static readonly string[] Prologue =
    {
        "Ça fait des semaines que je ne suis pas sorti.\nLes volets sont fermés.\nLe téléphone sonne, puis ne sonne plus.",
        "Alors je retourne au Refuge.\nLà-bas, j'ai une mère, une sœur, un village entier.\nLà-bas, quelqu'un compte sur moi.",
        "Une vague de monstres s'y prépare, et je n'ai rien d'un guerrier.\nMais ici non plus,\nje ne pourrai pas me cacher toujours."
    };

    /// <summary>La porte d'entrée s'ouvre enfin. La dernière phrase dépend du chemin parcouru.</summary>
    public static string[] Epilogue => new[]
    {
        "La poignée est froide.\nMa main tremble un peu.",
        "Dehors il y a du vent, du bruit, des gens.\nPersonne ne me regarde de travers.",
        Mind.Energy >= 75
            ? "J'ai marché jusqu'au parc.\nDimanche, je déjeune chez maman."
            : "J'ai marché jusqu'au coin de la rue.\nC'est peu. Demain, j'irai un peu plus loin.",
        "Le Refuge sera toujours là.\nMoi aussi.\n\nMerci d'avoir joué."
    };

    private static Interlude instance;
    private static int closedFrame = -1;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui valide ne doit pas agir sur le menu.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

    private string[] pages;
    private PlayerInput paused;
    private Action onRead;
    private TextMeshProUGUI text;
    private int page;
    private int openedFrame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetState()
    {
        instance = null;
        closedFrame = -1;
    }

    public static void Open(string[] pages, bool bright, Action onRead)
    {
        if (instance != null)
            return;
        RectTransform root = UIKit.Canvas("Interlude", 510);
        instance = root.gameObject.AddComponent<Interlude>();
        instance.pages = pages;
        instance.onRead = onRead;
        // En pleine partie, le héros ne doit pas bouger derrière le texte.
        PlayerInput input = GameInput.FindPlayerInput();
        if (input != null && input.currentActionMap != null && input.currentActionMap.name == "Player")
        {
            instance.paused = input;
            input.SwitchCurrentActionMap("UI");
        }
        instance.openedFrame = Time.frameCount;
        UIKit.Stretch(UIKit.Image(root, "Background", null, bright ? new Color(0.97f, 0.94f, 0.86f) : new Color(0.03f, 0.03f, 0.05f)));
        instance.text = UIKit.Text(root, "Text", pages[0], 48f, bright ? new Color(0.2f, 0.17f, 0.14f) : UITheme.Cream);
        instance.text.lineSpacing = 25f;
        UIKit.Place(instance.text, Vector2.one * 0.5f, new Vector2(0f, 40f), new Vector2(1500f, 500f));
        UIKit.Place(UIKit.Text(root, "Help", "Entrée / A : continuer     Échap / B : passer", 28f, UITheme.Muted),
            new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1400f, 50f));
    }

    private void Update()
    {
        text.alpha = Mathf.MoveTowards(text.alpha, 1f, Time.unscaledDeltaTime * 1.5f);
        if (Time.frameCount == openedFrame)
            return;
        if (GameInput.CancelPressed || GameInput.SubmitPressed && page == pages.Length - 1)
        {
            Close();
        }
        else if (GameInput.SubmitPressed)
        {
            text.text = pages[++page];
            text.alpha = 0f;
        }
    }

    private void Close()
    {
        if (paused != null)
            paused.SwitchCurrentActionMap("Player");
        closedFrame = Time.frameCount;
        instance = null;
        Destroy(gameObject);
        onRead?.Invoke();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
