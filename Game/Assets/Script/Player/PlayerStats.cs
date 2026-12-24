using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;

[Serializable]
public class StatsData
{
    public int maxHealth = 100;
    public float maxStamina = 100f;
    public float movementSpeed = 5f;
    public int achievement = 0;
    public int gold = 0;
}

[System.Serializable]
public class QuestData
{
    public string questName;
    public bool isCompleted;
}
[Serializable]
public class WeaponStats
{
    public string weaponName;
    public int damage;
    public float staminaCostReduction;
    public float attackSpeed;
    public float criticalHitRate;
    public float range;
    public int maxDamage;
    public float maxStaminaCostReduction;
    public float maxAttackSpeed;
    public float maxCriticalHitRate;

    public WeaponStats(string name, int dmg, float staminaReduction, float atkSpeed, float critRate, float rng, int maxDmg, float maxStaminaReduction, float maxAtkSpeed, float maxCritRate)
    {
        weaponName = name;
        damage = dmg;
        staminaCostReduction = staminaReduction;
        attackSpeed = atkSpeed;
        criticalHitRate = critRate;
        range = rng;
        maxDamage = maxDmg;
        maxStaminaCostReduction = maxStaminaReduction;
        maxAttackSpeed = maxAtkSpeed;
        maxCriticalHitRate = maxCritRate;
    }
    /// <summary>Les armes à longue portée tirent des flèches au lieu de frapper.</summary>
    public bool IsRanged => range > 5f;

    public WeaponSaveData SaveWeaponStats()
    {
        return new WeaponSaveData
        {
            weaponName = this.weaponName,
            damage = this.damage,
            staminaCostReduction = this.staminaCostReduction,
            attackSpeed = this.attackSpeed,
            criticalHitRate = this.criticalHitRate,
            range = this.range,
            maxDamage = this.maxDamage,
            maxStaminaCostReduction = this.maxStaminaCostReduction,
            maxAttackSpeed = this.maxAttackSpeed,
            maxCriticalHitRate = this.maxCriticalHitRate
        };
    }

    public void LoadWeaponStats(WeaponSaveData saveData)
    {
        weaponName = saveData.weaponName;
        damage = saveData.damage;
        staminaCostReduction = saveData.staminaCostReduction;
        attackSpeed = saveData.attackSpeed;
        criticalHitRate = saveData.criticalHitRate;
        range = saveData.range;
        maxDamage = saveData.maxDamage;
        maxStaminaCostReduction = saveData.maxStaminaCostReduction;
        maxAttackSpeed = saveData.maxAttackSpeed;
        maxCriticalHitRate = saveData.maxCriticalHitRate;

    }

    /// <summary>Valeur de la statistique, ou celle qu'elle aurait après un gain (plafond compris).</summary>
    public float GetStat(string statName, float gain = 0f)
    {
        switch (statName.ToLower())
        {
            case "damage": return Mathf.Min(maxDamage, damage + Mathf.RoundToInt(gain));
            case "attackspeed": return Mathf.Min(maxAttackSpeed, attackSpeed + gain);
            case "criticalhitrate": return Mathf.Min(maxCriticalHitRate, criticalHitRate + gain);
            case "staminacostreduction": return Mathf.Min(maxStaminaCostReduction, staminaCostReduction + gain);
            default: return 0f;
        }
    }

    public void IncreaseStat(string statName, float gain)
    {
        float value = GetStat(statName, gain);
        switch (statName.ToLower())
        {
            case "damage": damage = Mathf.RoundToInt(value); break;
            case "attackspeed": attackSpeed = value; break;
            case "criticalhitrate": criticalHitRate = value; break;
            case "staminacostreduction": staminaCostReduction = value; break;
        }
    }
}

public class PlayerStats : MonoBehaviour
{
    private const int MaxHealthLimit = 300;
    private const float MaxStaminaLimit = 200f;
    private const float MaxMovementSpeed = 10f;

    [Header("Base Stats")]
    public StatsData baseStats = new StatsData();

    [Header("Available Weapons")]
    public List<WeaponStats> availableWeapons = new List<WeaponStats>();
    public WeaponStats equippedWeapon;

    [Tooltip("Armes achetées, en plus de celles du départ")]
    public List<string> ownedWeapons = new List<string>();

    [Header("Stamina Settings")]
    public float staminaRegenRate = 10f;
    public float staminaRegenDelay = 1f;
    public float runningStaminaCost = 10f;
    public float dashStaminaCost = 20f;
    public float attackStaminaCost = 15f;

    public float currentHealth;
    public float currentStamina;
    private float lastStaminaUseTime;

    [Header("Health Regeneration")]
    public float healthRegenRate = 5f;
    public float healthRegenDelay = 5f;

    private float lastDamageTime;

    /// <summary>Santé offerte par la vraie vie et par les habitants, déjà comptée dans le maximum.</summary>
    private int giftedHealth;

    /// <summary>Ajoute au maximum la santé offerte depuis la dernière fois.</summary>
    public void ReceiveGifts()
    {
        int owed = Boons.Health + Favors.Health;
        if (owed <= giftedHealth)
            return;
        int gain = owed - giftedHealth;
        giftedHealth = owed;
        IncreaseStat("health", gain);
        Heal(gain);
    }

    public HealthStaminaUI uiManager;

    /// <summary>Vrai une fois la sauvegarde (ou les valeurs de départ) appliquée.</summary>
    public bool IsLoaded { get; private set; }

    private string defaultStats;

    public event Action<int, int> OnHealthChanged;
    public event Action<float, float> OnStaminaChanged;
    public event Action OnWeaponChanged;


    public int CurrentHealth => Mathf.RoundToInt(currentHealth);
    public float CurrentStamina => currentStamina;

    public float AttackSpeedMultiplier => equippedWeapon != null ? equippedWeapon.attackSpeed : 1f;
    public float SpeedMultiplier => (1f + (baseStats.movementSpeed - 1f) * 0.05f) * Hero.Current.speed * Boons.Speed * (Time.time < lightUntil ? 1.2f : 1f);
    public float DamageMultiplier => equippedWeapon != null ? equippedWeapon.damage : 1f;
    public const int CriticalMultiplier = 2;

    /// <summary>Endurance dépensée par attaque avec l'arme équipée.</summary>
    public float AttackCost => attackStaminaCost * (1f - equippedWeapon.staminaCostReduction);

    /// <summary>Dégâts d'un coup, doublés en cas de critique.</summary>
    public int RollDamage()
    {
        bool critical = UnityEngine.Random.value < equippedWeapon.criticalHitRate + Favors.Critical;
        int damage = Mathf.RoundToInt(equippedWeapon.damage * (Story.HasGift(Emotion.Colere) ? 1.15f : 1f) * Favors.Damage * (Time.time < boldUntil ? 1.25f : 1f));
        return critical ? damage * CriticalMultiplier : damage;
    }

    private void Start()
    {
        if (uiManager == null)
        {
            uiManager = FindAnyObjectByType<HealthStaminaUI>();
            if (uiManager == null)
            {
                Debug.LogError("uiManager n'est pas assigné dans PlayerStats et aucun HealthStaminaUI trouvé dans la scène !");
            }
        }

        if (uiManager != null)
        {
            OnHealthChanged += uiManager.HandleHealthChanged;
            OnStaminaChanged += uiManager.HandleStaminaChanged;
        }

        if (GameManager.Instance != null)
            GameManager.Instance.LoadGame();
        else
            ResetToDefaults();
    }

    private void Awake()
    {
        defaultStats = JsonUtility.ToJson(baseStats);
        currentHealth = baseStats.maxHealth;
        currentStamina = baseStats.maxStamina;
        InitializeWeapons();
    }
    private void Update()
    {
        if (!IsDead)
        {
            RegenerateStamina();
            RegenerateHealth();
        }
    }

    public bool Owns(string weapon) => WeaponKind.Of(weapon).price == 0 || ownedWeapons.Contains(weapon);

    /// <summary>Armes que le héros actuel possède et sait manier.</summary>
    public List<string> UsableWeapons => Hero.Current.weapons.Where(Owns).ToList();

    public WeaponStats GetWeaponByName(string weaponName)
    {
        return availableWeapons.Find(w => w.weaponName == weaponName);
    }
    /// <summary>Remet le joueur dans l'état d'une nouvelle partie.</summary>
    public void ResetToDefaults()
    {
        JsonUtility.FromJsonOverwrite(defaultStats, baseStats);
        giftedHealth = 0;
        currentHealth = baseStats.maxHealth;
        currentStamina = baseStats.maxStamina;
        InitializeWeapons();
        IsLoaded = true;
        UpdatePlayerStatsUI();
    }

    private void InitializeWeapons()
    {
        availableWeapons.Clear();
        ownedWeapons.Clear();
        foreach (WeaponKind weapon in WeaponKind.All)
        {
            var stats = new WeaponStats(weapon.name, 0, 0f, 0f, 0f, 0f, 0, 0f, 0f, 0f);
            stats.LoadWeaponStats(weapon.stats.SaveWeaponStats());
            availableWeapons.Add(stats);
        }
        equippedWeapon = GetWeaponByName(Hero.Current.weapons[0]);
        OnWeaponChanged?.Invoke();
    }

    /// <summary>Valeur de la statistique, ou celle qu'elle aurait après un gain (plafond compris).</summary>
    public float GetStat(string statName, float gain = 0f)
    {
        switch (statName.ToLower())
        {
            case "health": return Mathf.Min(MaxHealthLimit, Mathf.RoundToInt(baseStats.maxHealth + gain));
            case "stamina": return Mathf.Min(MaxStaminaLimit, baseStats.maxStamina + gain);
            case "movementspeed": return Mathf.Min(MaxMovementSpeed, baseStats.movementSpeed + gain);
            case "achievement": return Mathf.RoundToInt(baseStats.achievement + gain);
            default: return 0f;
        }
    }

    public void IncreaseStat(string statName, float amount)
    {
        float value = GetStat(statName, amount);
        switch (statName.ToLower())
        {
            case "health": baseStats.maxHealth = Mathf.RoundToInt(value); break;
            case "stamina": baseStats.maxStamina = value; break;
            case "movementspeed": baseStats.movementSpeed = value; break;
            case "achievement": baseStats.achievement = Mathf.RoundToInt(value); break;
        }
        UpdatePlayerStatsUI();
    }

    private static float RestBonus => GameProgress.Data.rested ? 1.25f : 1f;

    private static float JoyBonus => Story.HasGift(Emotion.Joie) ? 1.25f : 1f;
    private static float TiredMalus => Mind.Tired ? 0.75f : 1f;
    private static float CalmBonus => Story.HasGift(Emotion.Tristesse) ? 2f : 1f;

    private void RegenerateStamina()
    {
        if (Time.time - lastStaminaUseTime >= staminaRegenDelay)
        {
            currentStamina = Mathf.Min(baseStats.maxStamina, currentStamina + staminaRegenRate * Hero.Current.staminaRegen * RestBonus * JoyBonus * TiredMalus * Time.deltaTime);
            OnStaminaChanged?.Invoke(currentStamina, baseStats.maxStamina);
        }
    }

    // Effets des plantes cueillies ; ils ne survivent pas au changement de scène.
    private float boldUntil = float.NegativeInfinity, freshUntil = float.NegativeInfinity, lightUntil = float.NegativeInfinity;

    /// <summary>Frappe plus fort pendant ce temps.</summary>
    public void Embolden(float seconds) => boldUntil = Time.time + seconds;

    /// <summary>Se déplace plus vite pendant ce temps.</summary>
    public void Lighten(float seconds) => lightUntil = Time.time + seconds;

    /// <summary>Ne dépense plus d'endurance pendant ce temps.</summary>
    public void Refresh(float seconds)
    {
        freshUntil = Time.time + seconds;
        RestoreStamina(baseStats.maxStamina);
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;
        currentHealth = Mathf.Min(baseStats.maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(Mathf.RoundToInt(currentHealth), baseStats.maxHealth);
    }

    public void UseStamina(float amount)
    {
        if (Time.time < freshUntil)
            return;
        currentStamina = Mathf.Max(0, currentStamina - amount);
        lastStaminaUseTime = Time.time;
        OnStaminaChanged?.Invoke(currentStamina, baseStats.maxStamina);
    }
    /// <summary>Rend de l'endurance sans attendre le repos.</summary>
    public void RestoreStamina(float amount)
    {
        if (amount <= 0f)
            return;
        currentStamina = Mathf.Min(baseStats.maxStamina, currentStamina + amount);
        OnStaminaChanged?.Invoke(currentStamina, baseStats.maxStamina);
    }

    private void RegenerateHealth()
    {
        if (Time.time - lastDamageTime >= healthRegenDelay * Boons.HealingDelay)
        {
            currentHealth = Mathf.Min(baseStats.maxHealth, currentHealth + healthRegenRate * CalmBonus * Time.deltaTime);
            OnHealthChanged?.Invoke(Mathf.RoundToInt(currentHealth), baseStats.maxHealth);
        }
    }

    public void TakeDamage(int damage)
    {
        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (currentHealth <= 0f && Favors.TakeSecondChance(transform.position))
            currentHealth = baseStats.maxHealth * Favors.SecondChanceHealth;
        lastDamageTime = Time.time;
        OnHealthChanged?.Invoke(Mathf.RoundToInt(currentHealth), baseStats.maxHealth);
    }

    public void EquipWeapon(WeaponStats weapon)
    {
        equippedWeapon = weapon;
        OnWeaponChanged?.Invoke();
        UpdatePlayerStatsUI();
    }

    /// <summary>Change de classe : les statistiques et les améliorations sont conservées.</summary>
    public void ChooseHero(string id)
    {
        GameProgress.Data.heroClass = id;
        EquipWeapon(Hero.Current.CanUse(equippedWeapon.weaponName)
            ? equippedWeapon
            : GetWeaponByName(Hero.Current.weapons[0]));
    }

    public void UpdatePlayerStatsUI()
    {
        if (uiManager == null)
            return;

        uiManager.SetMaxHealth(baseStats.maxHealth);
        uiManager.SetHealth(Mathf.RoundToInt(currentHealth));
        uiManager.SetMaxStamina(baseStats.maxStamina);
        uiManager.SetStamina(currentStamina);
    }

    public void SavePlayerStats(SaveData saveData)
    {
        saveData.playerStats.maxHealth = baseStats.maxHealth;
        saveData.playerStats.giftedHealth = giftedHealth;
        saveData.playerStats.currentHealth = Mathf.RoundToInt(currentHealth);
        saveData.playerStats.maxStamina = baseStats.maxStamina;
        saveData.playerStats.currentStamina = CurrentStamina;
        saveData.playerStats.movementSpeed = baseStats.movementSpeed;
        saveData.playerStats.gold = baseStats.gold;
        saveData.playerStats.achievement = baseStats.achievement;

        saveData.playerStats.staminaRegenRate = staminaRegenRate;
        saveData.playerStats.staminaRegenDelay = staminaRegenDelay;
        saveData.playerStats.runningStaminaCost = runningStaminaCost;
        saveData.playerStats.dashStaminaCost = dashStaminaCost;
        saveData.playerStats.attackStaminaCost = attackStaminaCost;

        saveData.weapons.Clear();
        foreach (var weapon in availableWeapons)
        {
            saveData.weapons.Add(weapon.SaveWeaponStats());
        }
        saveData.ownedWeapons = new List<string>(ownedWeapons);
        saveData.equippedWeaponName = equippedWeapon != null ? equippedWeapon.weaponName : null;
    }


    public void LoadPlayerStats(SaveData saveData)
    {
        baseStats.maxHealth = saveData.playerStats.maxHealth > 0 ? saveData.playerStats.maxHealth : baseStats.maxHealth;
        giftedHealth = saveData.playerStats.giftedHealth;
        currentHealth = saveData.playerStats.currentHealth > 0 ? saveData.playerStats.currentHealth : baseStats.maxHealth;
        baseStats.maxStamina = saveData.playerStats.maxStamina > 0 ? saveData.playerStats.maxStamina : baseStats.maxStamina;
        currentStamina = saveData.playerStats.currentStamina > 0 ? saveData.playerStats.currentStamina : baseStats.maxStamina;
        baseStats.movementSpeed = saveData.playerStats.movementSpeed > 0 ? saveData.playerStats.movementSpeed : baseStats.movementSpeed;
        baseStats.gold = saveData.playerStats.gold;
        baseStats.achievement = saveData.playerStats.achievement;

        staminaRegenRate = saveData.playerStats.staminaRegenRate > 0 ? saveData.playerStats.staminaRegenRate : staminaRegenRate;
        staminaRegenDelay = saveData.playerStats.staminaRegenDelay > 0 ? saveData.playerStats.staminaRegenDelay : staminaRegenDelay;
        runningStaminaCost = saveData.playerStats.runningStaminaCost > 0 ? saveData.playerStats.runningStaminaCost : runningStaminaCost;
        dashStaminaCost = saveData.playerStats.dashStaminaCost > 0 ? saveData.playerStats.dashStaminaCost : dashStaminaCost;
        attackStaminaCost = saveData.playerStats.attackStaminaCost > 0 ? saveData.playerStats.attackStaminaCost : attackStaminaCost;

        foreach (var weapon in saveData.weapons)
        {
            WeaponStats existingWeapon = availableWeapons.Find(w => w.weaponName == weapon.weaponName);

            if (existingWeapon != null)
            {
                existingWeapon.damage = weapon.damage;
                existingWeapon.staminaCostReduction = weapon.staminaCostReduction;
                existingWeapon.attackSpeed = weapon.attackSpeed;
                existingWeapon.criticalHitRate = weapon.criticalHitRate;
                existingWeapon.range = weapon.range;
                existingWeapon.maxDamage = weapon.maxDamage;
                existingWeapon.maxStaminaCostReduction = weapon.maxStaminaCostReduction;
                existingWeapon.maxAttackSpeed = weapon.maxAttackSpeed;
                existingWeapon.maxCriticalHitRate = weapon.maxCriticalHitRate;
            }
        }

        ownedWeapons = new List<string>(saveData.ownedWeapons ?? new List<string>());
        if (!string.IsNullOrEmpty(saveData.equippedWeaponName))
        {
            equippedWeapon = availableWeapons.Find(w => w.weaponName == saveData.equippedWeaponName) ?? equippedWeapon;
        }
        if (!Hero.Current.CanUse(equippedWeapon.weaponName) || !Owns(equippedWeapon.weaponName))
            equippedWeapon = GetWeaponByName(Hero.Current.weapons[0]);
        OnWeaponChanged?.Invoke();
        IsLoaded = true;
        ReceiveGifts();
        UpdatePlayerStatsUI();
    }
    public bool IsDead
    {
        get { return currentHealth <= 0; }
    }

    public void AddGold(int amount)
    {
        baseStats.gold += amount;
    }

    public void AddAchievement(int points)
    {
        baseStats.achievement += points;
    }

    private void OnDestroy()
    {
        if (uiManager != null)
        {
            OnHealthChanged -= uiManager.HandleHealthChanged;
            OnStaminaChanged -= uiManager.HandleStaminaChanged;
        }
    }

}
