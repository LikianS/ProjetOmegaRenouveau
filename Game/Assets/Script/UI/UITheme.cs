using TMPro;
using UnityEngine;

/// <summary>Police, cadres et icônes communs à toutes les interfaces construites par le code (Resources/UITheme).</summary>
public class UITheme : ScriptableObject
{
    public TMP_FontAsset font;

    [Header("Cadres")]
    public Sprite panel;
    public Sprite plank;

    [Header("Icônes")]
    public Sprite sword;
    public Sprite gate;
    public Sprite chest;
    public Sprite scales;
    public Sprite arrow;
    public Sprite disc;

    public static readonly Color Gold = new Color(1f, 0.82f, 0.4f);
    public static readonly Color Cream = new Color(0.96f, 0.91f, 0.8f);
    public static readonly Color Muted = new Color(0.72f, 0.68f, 0.6f);

    private static UITheme instance;
    public static UITheme Get => instance != null ? instance : instance = Resources.Load<UITheme>("UITheme");
}
