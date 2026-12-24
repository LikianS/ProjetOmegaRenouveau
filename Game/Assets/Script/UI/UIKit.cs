using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Briques d'interface partagées, dans le style du jeu.</summary>
public static class UIKit
{
    private const int RoundSize = 48, RoundRadius = 16;
    private static Sprite round;

    /// <summary>Rectangle blanc aux coins arrondis, qui s'étire.</summary>
    public static Sprite Round
    {
        get
        {
            if (round != null)
                return round;
            var texture = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < RoundSize; y++)
            {
                for (int x = 0; x < RoundSize; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - RoundSize * 0.5f) - (RoundSize * 0.5f - RoundRadius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - RoundSize * 0.5f) - (RoundSize * 0.5f - RoundRadius));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(RoundRadius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f)));
                }
            }
            texture.Apply();
            round = Sprite.Create(texture, new Rect(0f, 0f, RoundSize, RoundSize), Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, Vector4.one * RoundRadius);
            round.hideFlags = HideFlags.HideAndDontSave;
            return round;
        }
    }

    /// <summary>Fait épouser au fond la taille de son texte.</summary>
    public static void Fit(Image plate, int marginX, int marginY)
    {
        if (!plate.TryGetComponent(out HorizontalLayoutGroup layout))
            layout = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(marginX, marginX, marginY, marginY);
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childAlignment = TextAnchor.MiddleCenter;
        if (!plate.TryGetComponent(out ContentSizeFitter fitter))
            fitter = plate.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    public static RectTransform Canvas(string name, int order)
    {
        var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return (RectTransform)root.transform;
    }

    /// <summary>Place un élément par rapport à un point d'ancrage de son parent (0-1), en unités 1920 × 1080.</summary>
    public static RectTransform Place(Component element, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)element.transform;
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Stretch(Component element, float margin = 0f)
    {
        var rect = (RectTransform)element.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = Vector2.one * -margin;
        return rect;
    }

    public static Image Image(Transform parent, string name, Sprite sprite, Color color)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        // Les icônes rondes ont aussi une bordure définie : seuls les cadres s'étirent.
        if (sprite != null && (sprite == UITheme.Get.panel || sprite == UITheme.Get.plank || sprite == UITheme.Get.gemBar || sprite == round))
            image.type = UnityEngine.UI.Image.Type.Sliced;
        return image;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var label = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.font = UITheme.Get.font;
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    /// <summary>Texte posé sur le décor, à contour brun comme le titre du jeu.</summary>
    public static TextMeshProUGUI Outlined(Transform parent, string name, string text, float size, Color color,
        TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        TextMeshProUGUI label = Text(parent, name, text, size, color, alignment);
        label.fontSharedMaterial = UITheme.Get.outlined;
        return label;
    }

    /// <summary>Barre de bois et sa jauge ; la valeur se règle par <c>fillAmount</c>.</summary>
    public static Image Gauge(Transform parent, Sprite icon, Sprite fill, float width)
    {
        UITheme theme = UITheme.Get;
        float height = width * theme.barFrame.rect.height / theme.barFrame.rect.width;
        Image frame = Image(parent, "Frame", theme.barFrame, Color.white);
        Place(frame, new Vector2(0f, 0.5f), new Vector2(height * 0.8f + width * 0.5f, 0f), new Vector2(width, height));
        Image gauge = Image(frame.transform, "Gauge", fill, Color.white);
        RectTransform inside = Stretch(gauge);
        inside.anchorMin = new Vector2(0.066f, 0.21f);
        inside.anchorMax = new Vector2(0.936f, 0.72f);
        gauge.type = UnityEngine.UI.Image.Type.Filled;
        gauge.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        Place(Image(parent, "Icon", icon, Color.white), new Vector2(0f, 0.5f), new Vector2(height * 0.5f, 0f), Vector2.one * height * 1.05f);
        return gauge;
    }

    public static Button Clickable(Image image, UnityAction action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        return button;
    }

    /// <summary>Ajoute un bouton à un menu : les suivants descendent, et le cadre grandit d'une ligne.</summary>
    public static Button InsertButton(List<Button> buttons, int index, string text, UnityAction action, RectTransform panel)
    {
        float step = ((RectTransform)buttons[index - 1].transform).anchoredPosition.y - ((RectTransform)buttons[index].transform).anchoredPosition.y;
        Button added = Object.Instantiate(buttons[index], buttons[index].transform.parent);
        added.name = text;
        added.onClick = new Button.ButtonClickedEvent();
        if (action != null)
            added.onClick.AddListener(action);
        added.GetComponentInChildren<TMP_Text>().text = text;
        for (int i = index; i < buttons.Count; i++)
            ((RectTransform)buttons[i].transform).anchoredPosition += Vector2.down * step;
        buttons.Insert(index, added);
        if (panel != null)
            panel.sizeDelta += Vector2.up * step;
        foreach (Button button in buttons)
            ((RectTransform)button.transform).anchoredPosition += Vector2.up * step * 0.5f;
        return added;
    }

    /// <summary>Met en valeur le bouton choisi et place la flèche à sa gauche.</summary>
    public static void Highlight(IList<Button> buttons, int selected, RectTransform arrow)
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            bool on = i == selected;
            buttons[i].transform.localScale = Vector3.one * (on ? 1.08f : 1f);
            buttons[i].image.color = on ? Color.white : new Color(0.72f, 0.72f, 0.72f);
            var label = buttons[i].GetComponentInChildren<TMP_Text>();
            if (label != null)
                label.color = on ? UITheme.Gold : UITheme.Cream;
        }

        if (arrow == null || selected < 0 || selected >= buttons.Count)
            return;
        arrow.gameObject.SetActive(true);
        var target = (RectTransform)buttons[selected].transform;
        arrow.position = target.position
            + Vector3.left * (InteractionManager.HalfSize(target).x + InteractionManager.HalfSize(arrow).x);
    }
}
