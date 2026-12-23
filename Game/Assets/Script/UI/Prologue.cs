using System;
using TMPro;
using UnityEngine;

/// <summary>Trois phrases au début de la partie : pourquoi le Refuge compte pour celui qui l'a inventé.</summary>
public class Prologue : MonoBehaviour
{
    private static readonly string[] Pages =
    {
        "Depuis des semaines, je ne range plus rien.\nNi ma chambre, ni ce que je ressens.",
        "Alors je ferme les yeux, et je retourne au Refuge.\nQuatre terres l'entourent : la Colère, la Tristesse, la Joie, le Stress.\nCe sont les miennes.",
        "Leurs Cœurs se sont éteints.\nSi j'arrive à les ranimer là-bas...\npeut-être que j'y verrai plus clair ici."
    };

    private static Prologue instance;
    private static int closedFrame = -1;

    /// <summary>Vrai aussi pendant l'image de fermeture : la touche qui valide ne doit pas agir sur le menu.</summary>
    public static bool IsOpen => instance != null || closedFrame == Time.frameCount;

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

    public static void Open(Action onRead)
    {
        if (instance != null)
            return;
        RectTransform root = UIKit.Canvas("Prologue", 510);
        instance = root.gameObject.AddComponent<Prologue>();
        instance.onRead = onRead;
        instance.openedFrame = Time.frameCount;
        UIKit.Stretch(UIKit.Image(root, "Night", null, new Color(0.03f, 0.03f, 0.05f, 1f)));
        instance.text = UIKit.Text(root, "Text", Pages[0], 48f, UITheme.Cream);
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
        if (GameInput.CancelPressed || GameInput.SubmitPressed && page == Pages.Length - 1)
        {
            Close();
        }
        else if (GameInput.SubmitPressed)
        {
            text.text = Pages[++page];
            text.alpha = 0f;
        }
    }

    private void Close()
    {
        GameProgress.Data.prologueRead = true;
        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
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
