using TMPro;
using UnityEngine;

/// <summary>Police, cadres et icônes communs à toutes les interfaces construites par le code (Resources/UITheme).</summary>
public class UITheme : ScriptableObject
{
    public TMP_FontAsset font;

    [Header("Cadres")]
    [Tooltip("Parchemin cloué")] public Sprite panel;
    [Tooltip("Planche de bois")] public Sprite plank;
    [Tooltip("Enseigne suspendue à ses cordes")] public Sprite sign;
    [Tooltip("Barre d'objectif, sans sa gemme")] public Sprite gemBar;
    [Tooltip("Gemme grise, à teinter")] public Sprite gem;
    [Tooltip("Barre de vie vide")] public Sprite barFrame;
    public Sprite healthFill, staminaFill;
    [Tooltip("Anneau de bois, à placer par-dessus la minicarte")] public Sprite ring;
    public Sprite round;

    [Header("Icônes")]
    public Sprite sword;
    public Sprite gate;
    public Sprite chest;
    public Sprite scales;
    public Sprite arrow;
    public Sprite disc;
    public Sprite heart, bolt, coin;

    [Tooltip("Lettres crème à contour brun, comme le titre du jeu : lisibles sur le décor")]
    public Material outlined;

    public static readonly Color Gold = new Color(1f, 0.82f, 0.4f);
    public static readonly Color Cream = new Color(0.96f, 0.91f, 0.8f);
    public static readonly Color Muted = new Color(0.72f, 0.68f, 0.6f);

    /// <summary>Encres du parchemin : texte, mots importants, détails.</summary>
    public static readonly Color Ink = new Color(0.23f, 0.125f, 0.055f);
    public static readonly Color RedInk = new Color(0.56f, 0.2f, 0.06f);
    public static readonly Color PaleInk = new Color(0.42f, 0.27f, 0.14f);

    private static UITheme instance;
    public static UITheme Get => instance != null ? instance : instance = Resources.Load<UITheme>("UITheme");
}
