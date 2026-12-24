using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InteractionManager : MonoBehaviour
{
    /// <summary>Vraiment null quand il n'existe pas ou plus : « ?. » suffit alors à s'en passer.</summary>
    public static InteractionManager Instance { get => instance != null ? instance : null; private set => instance = value; }
    private static InteractionManager instance;

    [Header("Interaction Prompt UI")]
    public GameObject interactionPrompt;
    public TextMeshProUGUI interactionText;

    private RectTransform promptRect;
    private Vector3 promptTarget;
    private bool hasTarget;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    private void Start()
    {
        if (interactionPrompt == null || !interactionPrompt.TryGetComponent(out Image plate))
            return;
        if (RealStyle.Active)
        {
            RealStyle.Apply(interactionPrompt);
        }
        else
        {
            plate.sprite = UITheme.Get.plank;
            plate.color = Color.white;
            interactionText.color = UITheme.Cream;
        }
        interactionText.fontSize = 23f;
        UIKit.Fit(plate, 26, 12);
    }

    public void ShowInteraction(string prompt)
    {
        if (interactionPrompt != null && interactionText != null)
        {
            string key = GameInput.InteractLabel;
            string tint = RealStyle.Active ? "#3D78AD" : "#FFD166";
            string start = $"Appuyer sur {key} pour ";
            interactionText.text = prompt.StartsWith(start)
                ? $"<color={tint}><b>{key}</b></color>  {char.ToUpper(prompt[start.Length])}{prompt.Substring(start.Length + 1)}"
                : prompt;
            interactionPrompt.SetActive(true);
            // Le cadre épouse le texte ; sa taille doit être connue avant de le placer.
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)interactionPrompt.transform);
        }
    }

    public void HideInteraction()
    {
        if (interactionPrompt != null)
        {
            interactionPrompt.SetActive(false);
        }
    }

    public bool IsInteractionPromptActive()
    {
        return interactionPrompt != null && interactionPrompt.activeSelf;
    }

    public void PositionInteractionUI(Vector3 worldPosition)
    {
        promptTarget = worldPosition;
        hasTarget = true;
        FollowTarget();
    }

    // La caméra continue de bouger après l'affichage de l'invite.
    private void LateUpdate()
    {
        if (hasTarget && IsInteractionPromptActive())
            FollowTarget();
    }

    private void FollowTarget()
    {
        if (interactionPrompt == null || Camera.main == null)
            return;
        if (promptRect == null)
            promptRect = interactionPrompt.GetComponent<RectTransform>();

        Vector2 half = HalfSize(promptRect);
        promptRect.position = ClampToScreen(ScreenPoint(Camera.main, promptTarget), half, half);
    }

    /// <summary>Position à l'écran d'un point du monde ; en bas au centre s'il est derrière la caméra.</summary>
    public static Vector2 ScreenPoint(Camera camera, Vector3 worldPosition)
    {
        Vector3 point = camera.WorldToScreenPoint(worldPosition);
        return point.z > 0f ? (Vector2)point : new Vector2(Screen.width * 0.5f, 0f);
    }

    /// <summary>Demi-taille d'un panneau, en pixels de l'écran.</summary>
    public static Vector2 HalfSize(RectTransform rect)
    {
        return Vector2.Scale(rect.rect.size, rect.lossyScale) * 0.5f;
    }

    /// <summary>Ramène un centre dans l'écran, en gardant la place demandée de chaque côté.</summary>
    public static Vector2 ClampToScreen(Vector2 center, Vector2 marginMin, Vector2 marginMax)
    {
        const float border = 10f;
        center.x = Mathf.Clamp(center.x, marginMin.x + border, Mathf.Max(marginMin.x + border, Screen.width - marginMax.x - border));
        center.y = Mathf.Clamp(center.y, marginMin.y + border, Mathf.Max(marginMin.y + border, Screen.height - marginMax.y - border));
        return center;
    }
}
