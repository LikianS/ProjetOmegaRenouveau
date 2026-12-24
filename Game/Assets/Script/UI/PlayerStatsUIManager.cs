using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerStatsUIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject statsPanel;
    public TextMeshProUGUI playerStatsText;
    public TextMeshProUGUI weaponStatsText;

    private const float GiftsWidth = 640f;

    private PlayerStats playerStats;
    private Image giftsPanel;
    private TextMeshProUGUI giftsText;
    private static PlayerStatsUIManager instance;

    /// <summary>Fiche ouverte : tout le reste de l'interface se montre avec elle.</summary>
    public static bool IsOpen => instance != null && instance.statsPanel.activeSelf;

    private void Start()
    {
        instance = this;
        playerStats = FindAnyObjectByType<PlayerStats>();
        statsPanel.SetActive(false);
    }

    public void OnToggleStats(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            ToggleStatsPanel();
        }
    }

    private void ToggleStatsPanel()
    {
        // Chez lui, ni arme ni combat : seulement où il en est.
        if (RealStyle.Active)
        {
            HomeLife.Instance.ShowState();
            return;
        }
        if (statsPanel.activeSelf)
        {
            statsPanel.SetActive(false);
        }
        else
        {
            UpdateStatsUI();
            statsPanel.SetActive(true);
        }
    }

    private void Update()
    {
        if (statsPanel.activeSelf)
            UpdateStatsUI();
    }

    /// <summary>À côté de la fiche, tout ce que le héros a reçu : des Cœurs, de la vraie vie, des habitants.</summary>
    private void ShowGifts()
    {
        var groups = new (string title, IEnumerable<string> lines)[]
        {
            ("Des Cœurs", Story.Lands.Where(l => l.HeartAwake).Select(l => l.gift)),
            ("De la maison", Enumerable.Range(0, Boons.Count).Select(Boons.Gift).Where(g => g != null)),
            ("Du village", Favors.Gifts)
        };
        string all = string.Join("\n\n", groups.Where(g => g.lines.Any())
            .Select(g => $"<color=#8F330F><b>{g.title}</b></color>\n<size=80%>{string.Join("\n", g.lines)}</size>"));
        if (giftsPanel == null)
        {
            if (all.Length == 0)
                return;
            giftsPanel = UIKit.Image(statsPanel.transform, "Gifts", UITheme.Get.panel, Color.white);
            giftsText = UIKit.Text(giftsPanel.transform, "Text", "", 24f, UITheme.Ink, TextAlignmentOptions.TopLeft);
            giftsText.textWrappingMode = TextWrappingModes.Normal;
        }
        giftsPanel.gameObject.SetActive(all.Length > 0);
        if (giftsText.text == all)
            return;
        giftsText.text = all;
        var inner = new Vector2(GiftsWidth - 110f, giftsText.GetPreferredValues(all, GiftsWidth - 110f, 0f).y);
        // Posée contre le bord droit de la fiche, alignée sur son bas.
        UIKit.Place(giftsPanel, new Vector2(1f, 0f), new Vector2(GiftsWidth * 0.5f + 12f, inner.y * 0.5f + 55f), inner + Vector2.one * 110f);
        UIKit.Place(giftsText, Vector2.one * 0.5f, Vector2.zero, inner);
    }

    private void UpdateStatsUI()
    {
        if (playerStats == null)
            return;

        StatsData stats = playerStats.baseStats;
        playerStatsText.text = $"<color=#8F330F><b>{Hero.Current.id}</b></color>\n" +
                               $"Santé : {playerStats.CurrentHealth} / {stats.maxHealth}\n" +
                               $"Endurance : {Mathf.RoundToInt(playerStats.CurrentStamina)} / {stats.maxStamina}\n" +
                               $"Vitesse : {stats.movementSpeed:0.##}\n" +
                               $"Succès : {stats.achievement}\n" +
                               $"Or : {stats.gold}\n" +
                               $"Énergie mentale : {Mind.Energy}{(Mind.Tired ? " (fatigué)" : "")}\n" +
                               $"Souvenirs : {GameProgress.Data.souvenirs.Count} / {Souvenir.Count}";

        WeaponStats weapon = playerStats.equippedWeapon;
        weaponStatsText.text = weapon == null
            ? "<b>Arme</b>\nAucune arme équipée."
            : $"<color=#8F330F><b>{weapon.weaponName}</b></color>\n" +
              $"Dégâts : {weapon.damage}\n" +
              $"Réduction d'endurance : {weapon.staminaCostReduction * 100:0.#} %\n" +
              $"Vitesse d'attaque : {weapon.attackSpeed:0.##}\n" +
              $"Critique : {weapon.criticalHitRate * 100:0.#} %\n" +
              $"Portée : {weapon.range:0.##}";
        ShowGifts();
    }
}
