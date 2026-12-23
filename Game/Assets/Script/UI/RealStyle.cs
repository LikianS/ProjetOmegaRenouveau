using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// L'interface du monde réel : du papier clair, de l'encre et une police ordinaire.
/// Rien du bois, de l'or et des lettres médiévales du Refuge.
/// </summary>
public static class RealStyle
{
    public static readonly Color Paper = new Color(0.96f, 0.955f, 0.94f, 0.94f);
    public static readonly Color Ink = new Color(0.15f, 0.17f, 0.2f);
    public static readonly Color Pale = new Color(0.43f, 0.46f, 0.5f);
    public static readonly Color Blue = new Color(0.24f, 0.47f, 0.68f);
    public static readonly Color Track = new Color(0.15f, 0.17f, 0.2f, 0.15f);

    private static TMP_FontAsset font;

    /// <summary>Vrai quand le joueur est chez lui.</summary>
    public static bool Active => HomeLife.Instance != null;

    public static TMP_FontAsset Font => font != null ? font : font = Resources.Load<TMP_FontAsset>("MondeReel SDF");

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI label = UIKit.Text(parent, name, text, size, color, alignment);
        label.font = Font;
        return label;
    }

    /// <summary>Passe au style du monde réel des éléments construits pour le Refuge.</summary>
    public static void Apply(GameObject root)
    {
        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            label.font = Font;
            label.color = Ink;
        }
        foreach (Image image in root.GetComponentsInChildren<Image>(true))
        {
            if (image.GetComponentInParent<Slider>(true) != null)
            {
                image.color = image.name == "Background" ? Track : Blue;
            }
            else if (image.sprite == UITheme.Get.panel || image.sprite == UITheme.Get.plank)
            {
                image.sprite = UIKit.Round;
                image.type = Image.Type.Sliced;
                image.color = Paper;
            }
        }
    }

    /// <summary>Le bouton choisi est à l'encre pleine, les autres se fondent dans le papier.</summary>
    public static void Highlight(IList<Button> buttons, int selected)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            bool on = i == selected;
            buttons[i].image.color = on ? Ink : Color.clear;
            buttons[i].GetComponentInChildren<TMP_Text>().color = on ? Color.white : Ink;
        }
    }
}
