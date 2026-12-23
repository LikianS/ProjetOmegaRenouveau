using System.Linq;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;

public class PlayerStatsUIManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject statsPanel;
    public TextMeshProUGUI playerStatsText;
    public TextMeshProUGUI weaponStatsText;

    private PlayerStats playerStats;

    private void Start()
    {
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

    private void UpdateStatsUI()
    {
        if (playerStats == null)
            return;

        StatsData stats = playerStats.baseStats;
        playerStatsText.text = $"<color=#FFD166><b>{Hero.Current.id}</b></color>\n" +
                               $"Santé : {stats.maxHealth}\n" +
                               $"Endurance : {stats.maxStamina}\n" +
                               $"Vitesse : {stats.movementSpeed:0.##}\n" +
                               $"Succès : {stats.achievement}\n" +
                               $"Or : {stats.gold}\n" +
                               $"Énergie mentale : {Mind.Energy}{(Mind.Tired ? " (fatigué)" : "")}" +
                               string.Concat(Story.Lands.Where(l => l.HeartAwake).Select(l => $"\n<size=75%><color=#FFD166>{l.gift}</color></size>"));

        WeaponStats weapon = playerStats.equippedWeapon;
        weaponStatsText.text = weapon == null
            ? "<b>Arme</b>\nAucune arme équipée."
            : $"<color=#FFD166><b>{weapon.weaponName}</b></color>\n" +
              $"Dégâts : {weapon.damage}\n" +
              $"Réduction d'endurance : {weapon.staminaCostReduction * 100:0.#} %\n" +
              $"Vitesse d'attaque : {weapon.attackSpeed:0.##}\n" +
              $"Critique : {weapon.criticalHitRate * 100:0.#} %\n" +
              $"Portée : {weapon.range:0.##}";
    }
}
