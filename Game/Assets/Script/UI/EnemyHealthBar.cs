using UnityEngine;
using UnityEngine.UI;

/// <summary>Barre de vie au-dessus d'un ennemi, visible quelques secondes après chaque blessure.</summary>
public class EnemyHealthBar : MonoBehaviour
{
    private const float VisibleTime = 4f;

    private Transform enemy;
    private Image fill;
    private float hideTime;
    private float height;
    private Canvas canvas;

    /// <summary>Met à jour la barre de l'ennemi, en la créant à la première blessure.</summary>
    public static void Show(Component enemy, int health, int maxHealth)
    {
        EnemyHealthBar bar = enemy.GetComponentInChildren<EnemyHealthBar>(true);
        if (bar == null)
            bar = Create(enemy.transform);
        bar.fill.fillAmount = Mathf.Clamp01((float)health / maxHealth);
        bar.hideTime = Time.time + VisibleTime;
        bar.canvas.enabled = health > 0;
    }

    private static EnemyHealthBar Create(Transform enemy)
    {
        var host = new GameObject("HealthBar", typeof(Canvas));
        host.transform.SetParent(enemy, false);
        var bar = host.AddComponent<EnemyHealthBar>();
        bar.enemy = enemy;
        bar.canvas = host.GetComponent<Canvas>();
        bar.canvas.renderMode = RenderMode.WorldSpace;
        ((RectTransform)host.transform).sizeDelta = new Vector2(120f, 14f);
        host.transform.localScale = Vector3.one * 0.01f;

        // Le collider donne la hauteur réelle, quelle que soit la taille de l'ennemi.
        var body = enemy.GetComponent<Collider>();
        bar.height = body != null ? body.bounds.max.y - enemy.position.y + 0.35f : 2f;

        UIKit.Stretch(UIKit.Image(host.transform, "Back", null, new Color(0.24f, 0.13f, 0.06f, 0.95f)));
        bar.fill = UIKit.Image(host.transform, "Fill", UITheme.Get.disc, new Color(0.85f, 0.2f, 0.16f));
        bar.fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), Vector2.one * 0.5f);
        UIKit.Stretch(bar.fill, 2f);
        bar.fill.type = Image.Type.Filled;
        bar.fill.fillMethod = Image.FillMethod.Horizontal;
        if (enemy.TryGetComponent(out EnemyBody owner) && !string.IsNullOrEmpty(owner.Title))
            UIKit.Place(UIKit.Outlined(host.transform, "Name", owner.Title, 20f, UITheme.Cream), new Vector2(0.5f, 1f), new Vector2(0f, 15f), new Vector2(240f, 28f));
        return bar;
    }

    private void LateUpdate()
    {
        if (Time.time > hideTime)
            canvas.enabled = false;
        if (!canvas.enabled || Camera.main == null)
            return;
        transform.SetPositionAndRotation(enemy.position + Vector3.up * height, Camera.main.transform.rotation);
    }
}
