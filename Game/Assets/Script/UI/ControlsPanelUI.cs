using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Deux pages : clavier/souris et manette. Les anciens schémas (image1, image2) ne correspondaient
/// pas aux liaisons réelles ; ils ne servent plus que de repère pour la mise en page.
/// </summary>
public class ControlsPanelUI : MonoBehaviour
{
    public GameObject image1;
    public GameObject image2;
    [HideInInspector] public GameObject menuPanel;

    private const string KeyboardHelp =
        "Se déplacer<pos=55%>Z Q S D\n" +
        "Caméra<pos=55%>Souris\n" +
        "Courir<pos=55%>Maj gauche\n" +
        "Esquiver<pos=55%>Espace\n" +
        "Attaquer / Parer<pos=55%>Clic gauche / droit\n" +
        "Compétence<pos=55%>C\n" +
        "Verrouiller une cible<pos=55%>F\n" +
        "Interagir, parler<pos=55%>E\n" +
        "Énigmes<pos=55%>A et R\n" +
        "Statistiques<pos=55%>Tab\n" +
        "Rentrer chez soi<pos=55%>H (maintenir)\n" +
        "Pause, retour<pos=55%>Échap\n" +
        "<align=center><size=75%>Flèche droite : commandes à la manette</size></align>";

    private const string GamepadHelp =
        "Se déplacer<pos=55%>Stick gauche\n" +
        "Caméra<pos=55%>Stick droit\n" +
        "Courir<pos=55%>Clic stick gauche\n" +
        "Esquiver<pos=55%>X\n" +
        "Attaquer / Parer<pos=55%>A / B\n" +
        "Compétence<pos=55%>LB\n" +
        "Verrouiller une cible<pos=55%>RT\n" +
        "Interagir, parler<pos=55%>A\n" +
        "Énigmes<pos=55%>LT et RT\n" +
        "Statistiques<pos=55%>Y\n" +
        "Rentrer chez soi<pos=55%>Select (maintenir)\n" +
        "Pause / Retour<pos=55%>Start / B\n" +
        "<align=center><size=75%>LT ou flèche gauche : commandes au clavier</size></align>";

    // Chez lui, on ne se bat pas : seulement les touches qui servent.
    private const string HomeKeyboardHelp =
        "Se déplacer<pos=55%>Z Q S D\n" +
        "Interagir<pos=55%>E\n" +
        "Où j'en suis<pos=55%>Tab\n" +
        "Pause, retour<pos=55%>Échap\n" +
        "<align=center><size=75%>Flèche droite : commandes à la manette</size></align>";

    private const string HomeGamepadHelp =
        "Se déplacer<pos=55%>Stick gauche\n" +
        "Interagir<pos=55%>A\n" +
        "Où j'en suis<pos=55%>Y\n" +
        "Pause / Retour<pos=55%>Start / B\n" +
        "<align=center><size=75%>LT ou flèche gauche : commandes au clavier</size></align>";

    private GameObject keyboardPage;
    private GameObject gamepadPage;
    private int currentIndex = 0;

    private void OnEnable()
    {
        if (keyboardPage == null)
        {
            if (RealStyle.Active)
            {
                ((RectTransform)transform).sizeDelta = new Vector2(860f, 520f);
                ((RectTransform)image1.transform).sizeDelta = new Vector2(760f, 340f);
            }
            keyboardPage = BuildPage("KeyboardPage", RealStyle.Active ? HomeKeyboardHelp : KeyboardHelp);
            gamepadPage = BuildPage("GamepadPage", RealStyle.Active ? HomeGamepadHelp : GamepadHelp);
            image1.SetActive(false);
            if (image2 != null)
                image2.SetActive(false);
        }
        ShowPage(Gamepad.current != null ? 1 : 0);
        if (menuPanel != null)
            menuPanel.SetActive(false);
    }

    private void Update()
    {
        if (GameInput.PagePreviousPressed)
            ShowPage(currentIndex - 1);
        if (GameInput.PageNextPressed)
            ShowPage(currentIndex + 1);
    }

    private void ShowPage(int index)
    {
        currentIndex = Mathf.Clamp(index, 0, 1);
        keyboardPage.SetActive(currentIndex == 0);
        gamepadPage.SetActive(currentIndex == 1);
    }

    private GameObject BuildPage(string pageName, string help)
    {
        var page = new GameObject(pageName, typeof(RectTransform), typeof(Image));
        page.layer = gameObject.layer;
        var rect = (RectTransform)page.transform;
        var model = (RectTransform)image1.transform;
        rect.SetParent(model.parent, false);
        rect.anchorMin = model.anchorMin;
        rect.anchorMax = model.anchorMax;
        rect.anchoredPosition = model.anchoredPosition;
        rect.sizeDelta = model.sizeDelta;
        page.GetComponent<Image>().color = RealStyle.Active ? Color.clear : new Color(0f, 0f, 0f, 0.25f);

        var label = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        label.gameObject.layer = gameObject.layer;
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(60f, 20f);
        label.rectTransform.offsetMax = new Vector2(-40f, -20f);
        label.font = RealStyle.Active ? RealStyle.Font : UITheme.Get.font;
        label.color = RealStyle.Active ? RealStyle.Ink : UITheme.Cream;
        label.lineSpacing = RealStyle.Active ? 30f : 0f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 14f;
        label.fontSizeMax = 32f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.text = help;
        return page;
    }
}
