using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Annonce du Refuge : une enseigne descend au bout de ses cordes, se balance, puis remonte.
/// Les phrases plus longues s'écrivent sur un parchemin cloué.
/// </summary>
public class HangingSign : MonoBehaviour
{
    private const int SignLetters = 52;
    private const float ParchmentWidth = 820f, DropTime = 0.45f, SwingTime = 1.6f;

    private static readonly Vector2 SignSize = new Vector2(370f, 443f);

    private RectTransform rect;
    private Image board;
    private TextMeshProUGUI label;
    private Reveal reveal;
    private float drop, shownAt;
    private bool hung;

    /// <summary>Habille le panneau d'annonce ; il peut être encore caché, donc sans <c>Awake</c>.</summary>
    public static void On(GameObject panel)
    {
        var sign = panel.AddComponent<HangingSign>();
        sign.rect = (RectTransform)panel.transform;
        sign.board = panel.GetComponent<Image>();
        sign.label = panel.GetComponentInChildren<TextMeshProUGUI>(true);
        sign.reveal = panel.GetComponent<Reveal>();
        sign.Dress();
    }

    private void Dress()
    {
        rect.localScale = Vector3.one;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        board.color = Color.white;
        label.color = UITheme.Ink;
        label.alignment = TextAlignmentOptions.Center;
    }

    public void Write(string message)
    {
        // La première ligne nomme, la suite précise.
        int cut = message.IndexOf('\n');
        label.text = message;
        label.ForceMeshUpdate(true);
        hung = label.GetParsedText().Length <= SignLetters;
        if (hung && cut > 0)
            label.text = $"{message.Substring(0, cut)}\n<size=74%><line-height=115%><color=#8F330F>{message.Substring(cut + 1)}</color></size>";

        board.sprite = hung ? UITheme.Get.sign : UITheme.Get.panel;
        board.type = hung ? Image.Type.Simple : Image.Type.Sliced;
        label.enableAutoSizing = hung;
        label.fontSizeMin = 18f;
        label.fontSizeMax = 37f;
        label.fontSize = 29f;
        if (hung)
        {
            rect.sizeDelta = SignSize;
            Inset(new Vector2(0.12f, 0.19f), new Vector2(0.88f, 0.6f), 0f);
        }
        else
        {
            float height = label.GetPreferredValues(label.text, ParchmentWidth - 150f, 0f).y;
            rect.sizeDelta = new Vector2(ParchmentWidth, height + 130f);
            Inset(Vector2.zero, Vector2.one, 60f);
        }
        if (!reveal.Shown)
        {
            drop = 0f;
            shownAt = Time.unscaledTime;
        }
        Hang();
    }

    private void Inset(Vector2 min, Vector2 max, float margin)
    {
        RectTransform text = UIKit.Stretch(label, margin);
        text.anchorMin = min;
        text.anchorMax = max;
    }

    private void Update()
    {
        drop = Mathf.MoveTowards(drop, reveal.Shown ? 1f : 0f, Time.unscaledDeltaTime / DropTime);
        Hang();
    }

    private void Hang()
    {
        float up = 1f - Mathf.SmoothStep(0f, 1f, drop);
        // Les cordes sortent du haut de l'écran.
        rect.anchoredPosition = Vector2.up * ((hung ? 20f : -24f) + up * rect.sizeDelta.y);
        float age = Time.unscaledTime - shownAt;
        float swing = hung ? Mathf.Clamp01(1f - age / SwingTime) : 0f;
        rect.localRotation = Quaternion.Euler(0f, 0f, 3.5f * swing * Mathf.Sin(age * 6f));
    }
}
