using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Briques d'interface partagées, dans le style du jeu.</summary>
public static class UIKit
{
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
        if (sprite == UITheme.Get.panel || sprite == UITheme.Get.plank)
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

    public static Button Clickable(Image image, UnityAction action)
    {
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        return button;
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
