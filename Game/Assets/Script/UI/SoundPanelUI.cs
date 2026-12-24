using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class SoundPanelUI : MonoBehaviour
{
    public Slider musicSlider;
    public Slider effectsSlider;
    public Slider voiceSlider;
    [HideInInspector] public GameObject menuPanel;

    private void OnEnable()
    {
        if (musicSlider != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(musicSlider.gameObject);
        if (menuPanel != null)
            menuPanel.SetActive(false);
    }

    private void Start()
    {
        if (SoundManager.Instance == null)
            return;
        musicSlider.value = SoundManager.Instance.MusicVolume;
        effectsSlider.value = SoundManager.Instance.EffectsVolume;
        voiceSlider.value = SoundManager.Instance.VoiceVolume;

        musicSlider.onValueChanged.AddListener(SoundManager.Instance.SetMusicVolume);
        effectsSlider.onValueChanged.AddListener(SoundManager.Instance.SetEffectsVolume);
        voiceSlider.onValueChanged.AddListener(SoundManager.Instance.SetVoiceVolume);

        foreach (Slider slider in new[] { musicSlider, effectsSlider, voiceSlider })
            ShowPercentage(slider);
    }

    private static void ShowPercentage(Slider slider)
    {
        TextMeshProUGUI label = UIKit.Text(slider.transform, "Percentage", "", 14f, UITheme.RedInk, TextAlignmentOptions.Left);
        UIKit.Place(label, new Vector2(1f, 0.5f), new Vector2(45f, 0f), new Vector2(70f, 24f));
        if (RealStyle.Active)
        {
            label.font = RealStyle.Font;
            label.color = RealStyle.Ink;
        }
        void Write(float value) => label.text = $"{Mathf.RoundToInt(slider.normalizedValue * 100f)} %";
        Write(0f);
        slider.onValueChanged.AddListener(Write);
    }
}
