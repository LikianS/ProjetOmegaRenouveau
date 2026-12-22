using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ControlsPanelUI : MonoBehaviour
{
    public GameObject image1;
    public GameObject image2;
    [HideInInspector] public GameObject menuPanel;

    private int currentIndex = 0;

    private void OnEnable()
    {
        ShowImage(0);
        if (menuPanel != null)
            menuPanel.SetActive(false);
    }

    private void Update()
    {
        if (!gameObject.activeSelf) return;

        if (GameInput.PagePreviousPressed)
            ShowImage(0);
        if (GameInput.PageNextPressed)
            ShowImage(1);
    }

    private void ShowImage(int index)
    {
        currentIndex = index;
        if (image1 != null) image1.SetActive(index == 0);
        if (image2 != null) image2.SetActive(index == 1);
    }
}
