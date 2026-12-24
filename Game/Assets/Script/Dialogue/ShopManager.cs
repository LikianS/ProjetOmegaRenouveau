using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System;
using UnityEngine.InputSystem;

[Serializable]
public class ShopItem
{
    public string itemName;
    public string description;
    public int price;
    public ItemType itemType;
    public int value;
    public Sprite icon;
    public string targetStatName;
    public float priceIncreaseFactor = 1.1f;
    public int statIncreaseValue = 1;
    public int purchaseLimit = 0; 
    public int currentPurchases = 0;

    public enum ItemType
    {
        BaseStatUpgrade,
        SpecificWeaponUpgrade
    }

    [NonSerialized] private int basePrice;
    [NonSerialized] private int baseValue;

    public void CaptureBaseValues()
    {
        basePrice = price;
        baseValue = value;
    }

    /// <summary>Gain réel : les vitesses sont exprimées en dixièmes et les taux en pourcents.</summary>
    public float Gain
    {
        get
        {
            switch (targetStatName.ToLower())
            {
                case "movementspeed":
                case "attackspeed":
                    return value / 10f;
                case "criticalhitrate":
                case "staminacostreduction":
                    return value / 100f;
                default:
                    return value;
            }
        }
    }

    /// <summary>Recalcule prix et gain à partir du nombre d'achats.</summary>
    public void SetPurchases(int count)
    {
        currentPurchases = count;
        price = basePrice;
        for (int i = 0; i < count; i++)
            price = Mathf.CeilToInt(price * priceIncreaseFactor);
        value = baseValue + count * statIncreaseValue;
    }

    public bool CanBePurchased()
    {
        return purchaseLimit == 0 || currentPurchases < purchaseLimit;
    }
}
public class ShopManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject shopPanel;
    public Transform itemsContainer;
    public GameObject shopItemPrefab;
    public TextMeshProUGUI shopTitleText;
    public TextMeshProUGUI playerMoneyText;
    public TextMeshProUGUI statsText;
    public TextMeshProUGUI previewText;
    public GameObject selectionArrow;
    public TextMeshProUGUI feedbackText;
    public GameObject statsPanel;

    [Header("Shops Configuration")]
    public List<ShopConfiguration> shopConfigurations = new List<ShopConfiguration>();

    [Header("Audio Settings")]
    public AudioClip errorSound;
    private AudioSource audioSource; 

    private const string EquipAction = "equip";

    private PlayerStats playerStats;
    private List<GameObject> shopItemObjects = new List<GameObject>();
    private Dictionary<GameObject, ShopItem> shopItemMapping = new Dictionary<GameObject, ShopItem>();
    private int currentItemIndex = 0;
    private float inputCooldown = 0.2f;
    private float lastInputTime = float.NegativeInfinity;

    private PlayerInput playerInput;

    private ShopConfiguration currentShop;
    private Coroutine feedbackRoutine;

    public static ShopManager Instance { get; private set; }

    public static bool IsOpen => Instance != null && Instance.shopPanel != null && Instance.shopPanel.activeSelf;

    [Serializable]
    public class ShopConfiguration
    {
        public string shopType;
        public string shopTitle;
        public TargetType targetType;
        public string targetWeaponName; 
        public List<ShopItem> items = new List<ShopItem>();

        public enum TargetType
        {
            PlayerStats,
            WeaponStats
        }
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        AddMissingWeapons();
        foreach (var shop in shopConfigurations)
            foreach (var item in shop.items)
                item.CaptureBaseValues();
    }

    /// <summary>Chaque marchand vend plusieurs armes : les suivantes reprennent les améliorations de la première.</summary>
    private void AddMissingWeapons()
    {
        foreach (WeaponKind weapon in WeaponKind.All)
        {
            if (shopConfigurations.Exists(s => s.targetWeaponName == weapon.name))
                continue;
            ShopConfiguration first = shopConfigurations.Find(s => s.shopType == weapon.shop);
            if (first == null)
                continue;
            ShopConfiguration copy = JsonUtility.FromJson<ShopConfiguration>(JsonUtility.ToJson(first));
            copy.shopType = weapon.name;
            copy.targetWeaponName = weapon.name;
            shopConfigurations.Add(copy);
        }
    }

    /// <summary>Rayons du marchand à qui appartient cette boutique.</summary>
    private List<ShopConfiguration> Shelves(ShopConfiguration shop)
    {
        if (shop.targetType != ShopConfiguration.TargetType.WeaponStats)
            return new List<ShopConfiguration> { shop };
        string keeper = WeaponKind.Of(shop.targetWeaponName).shop;
        return shopConfigurations.FindAll(s => s.targetType == ShopConfiguration.TargetType.WeaponStats
            && WeaponKind.Of(s.targetWeaponName).shop == keeper);
    }

    /// <summary>Passe à une autre arme du même marchand.</summary>
    private void TurnShelf(int step)
    {
        List<ShopConfiguration> shelves = Shelves(currentShop);
        if (shelves.Count < 2)
            return;
        currentShop = shelves[(shelves.IndexOf(currentShop) + step + shelves.Count) % shelves.Count];
        feedbackText.text = "";
        ShowShelf();
        SoundManager.Instance?.PlayUIMove();
    }

    private void ShowShelf()
    {
        shopTitleText.text = Shelves(currentShop).Count > 1 ? $"<  {currentShop.targetWeaponName}  >" : currentShop.shopTitle;
        DisplayShopItems(currentShop.items);
    }
    private void Start()
    {
        playerStats = FindAnyObjectByType<PlayerStats>();
        playerInput = GameInput.FindPlayerInput();
        shopPanel.SetActive(false);
        statsText.text = "";
        previewText.text = "";

        if (selectionArrow != null)
        {
            selectionArrow.SetActive(false);
        }

        audioSource = gameObject.AddComponent<AudioSource>();
    }

    public void OpenShop(string shopType)
    {
        ShopConfiguration shopConfig = shopConfigurations.Find(config => config.shopType == shopType);
        if (shopConfig == null)
        {
            Debug.LogError($"Shop de type '{shopType}' introuvable !");
            return;
        }

        currentShop = shopConfig;
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Shop");
        SetPlayerFrozen(true);

        feedbackText.text = "";
        shopPanel.SetActive(true);
        statsPanel.SetActive(true);
        ShowShelf();
        UpdateMoneyDisplay();

        SoundManager.Instance?.PlayUIOpen();
    }

    private static void SetPlayerFrozen(bool frozen)
    {
        var player = FindAnyObjectByType<PlayerController>();
        if (player != null)
            player.SetDialogueMode(frozen);
        var dualPlayer = FindAnyObjectByType<DualAnimPlayerController>();
        if (dualPlayer != null)
            dualPlayer.SetDialogueMode(frozen);
    }

    private void DisplayShopItems(List<ShopItem> items)
    {
        foreach (Transform child in itemsContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        shopItemObjects.Clear();
        shopItemMapping.Clear();

        foreach (var item in items)
        {
            GameObject itemObj = Instantiate(shopItemPrefab, itemsContainer);
            ConfigureShopItemUI(itemObj, item);
            shopItemObjects.Add(itemObj);
            shopItemMapping[itemObj] = item;
        }

        // Les boutiques d'armes permettent aussi de choisir l'arme qu'elles améliorent.
        if (currentShop.targetType == ShopConfiguration.TargetType.WeaponStats && FindTargetWeapon(currentShop) != null)
        {
            var equip = new ShopItem
            {
                itemName = $"{(Owned ? "Équiper" : "Acheter")} : {currentShop.targetWeaponName}",
                description = WeaponKind.Of(currentShop.targetWeaponName).note,
                targetStatName = EquipAction
            };
            GameObject equipObj = Instantiate(shopItemPrefab, itemsContainer);
            ConfigureShopItemUI(equipObj, equip);
            equipObj.transform.Find("BuyButton").GetComponentInChildren<TextMeshProUGUI>().text = Owned ? "Équiper" : "Acheter";
            shopItemObjects.Add(equipObj);
            shopItemMapping[equipObj] = equip;
        }

        // Les positions ne sont connues qu'une fois la mise en page recalculée.
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)itemsContainer);
        // Une arme qui n'est pas encore à toi : l'achat d'abord.
        currentItemIndex = currentShop.targetType == ShopConfiguration.TargetType.WeaponStats && !Owned ? shopItemObjects.Count - 1 : 0;
        HighlightShopItem(currentItemIndex);
    }

    private void ConfigureShopItemUI(GameObject itemObject, ShopItem item)
    {
        Image iconImage = itemObject.transform.Find("ItemIcon").GetComponent<Image>();
        TextMeshProUGUI nameText = itemObject.transform.Find("ItemName").GetComponent<TextMeshProUGUI>();
        Button buyButton = itemObject.transform.Find("BuyButton").GetComponent<Button>();

        iconImage.sprite = item.icon;
        iconImage.enabled = item.icon != null;
        nameText.text = item.itemName;
        RefreshShopItemUI(itemObject, item);

        buyButton.onClick.AddListener(() => BuyItem(item));

        EventTrigger trigger = itemObject.AddComponent<EventTrigger>();
        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = EventTriggerType.PointerEnter
        };
        entry.callback.AddListener((eventData) =>
        {
            currentItemIndex = shopItemObjects.IndexOf(itemObject);
            HighlightShopItem(currentItemIndex);
        });
        trigger.triggers.Add(entry);
    }

    private bool CanEquip => Hero.Current.CanUse(currentShop.targetWeaponName);

    private bool Owned => playerStats.Owns(currentShop.targetWeaponName);

    /// <summary>Vrai tant que l'arme de ce rayon n'est pas achetée : rien à améliorer.</summary>
    private bool Locked => currentShop.targetType == ShopConfiguration.TargetType.WeaponStats && !Owned;

    private bool IsEquipped => playerStats.equippedWeapon == FindTargetWeapon(currentShop);

    private void RefreshShopItemUI(GameObject itemObject, ShopItem item)
    {
        if (item.targetStatName == EquipAction)
        {
            itemObject.transform.Find("ItemDescription").GetComponent<TextMeshProUGUI>().text = item.description;
            itemObject.transform.Find("PriceText").GetComponent<TextMeshProUGUI>().text = IsEquipped ? "Équipée" : !CanEquip ? "Autre classe" : Owned ? "Gratuit" : $"{Boons.Price(WeaponKind.Of(currentShop.targetWeaponName).price)} or";
            itemObject.transform.Find("BuyButton").GetComponent<Button>().interactable = !IsEquipped && CanEquip;
            itemObject.transform.Find("Overlay").gameObject.SetActive(IsEquipped || !CanEquip);
            return;
        }

        bool maxed = !item.CanBePurchased() || IsMaxed(item);
        bool available = !maxed && !Locked;
        itemObject.transform.Find("ItemDescription").GetComponent<TextMeshProUGUI>().text = maxed ? "Déjà au maximum" : DescribeGain(item);
        itemObject.transform.Find("PriceText").GetComponent<TextMeshProUGUI>().text = Locked ? "À acheter" : maxed ? "Maximum" : $"{Cost(item)} or";
        itemObject.transform.Find("BuyButton").GetComponent<Button>().interactable = available;
        itemObject.transform.Find("Overlay").gameObject.SetActive(!available);
    }

    private WeaponStats FindTargetWeapon(ShopConfiguration shop)
    {
        return playerStats.availableWeapons.Find(w => w.weaponName == shop.targetWeaponName);
    }

    /// <summary>Ce que l'achat apporterait vraiment, plafond compris.</summary>
    private float ActualGain(ShopItem item)
    {
        if (currentShop.targetType == ShopConfiguration.TargetType.PlayerStats)
            return playerStats.GetStat(item.targetStatName, item.Gain) - playerStats.GetStat(item.targetStatName);

        WeaponStats weapon = FindTargetWeapon(currentShop);
        return weapon != null
            ? weapon.GetStat(item.targetStatName, item.Gain) - weapon.GetStat(item.targetStatName)
            : item.Gain;
    }

    /// <summary>Vrai si l'achat n'apporterait plus rien (plafond atteint).</summary>
    private bool IsMaxed(ShopItem item) => ActualGain(item) < 0.001f;

    /// <summary>Prix demandé : réduit d'autant si le plafond ampute le gain.</summary>
    public int Cost(ShopItem item)
    {
        float share = Mathf.Clamp01(ActualGain(item) / item.Gain);
        return Boons.Price(share > 0.999f ? item.price : Mathf.Max(1, Mathf.CeilToInt(item.price * share)));
    }

    private string DescribeGain(ShopItem item)
    {
        float gain = ActualGain(item);
        switch (item.targetStatName.ToLower())
        {
            case "health": return $"+{gain:0.##} points de santé";
            case "stamina": return $"+{gain:0.##} points d'endurance";
            case "movementspeed": return $"+{gain:0.##} en vitesse";
            case "damage": return $"+{gain:0.##} points de dégâts";
            case "attackspeed": return $"+{gain:0.##} en vitesse d'attaque";
            case "criticalhitrate": return $"+{gain * 100:0.#} % de chances de critique";
            case "staminacostreduction": return $"-{gain * 100:0.#} % d'endurance par attaque";
            default: return item.description;
        }
    }

    private void HighlightShopItem(int index)
    {
        if (selectionArrow != null && index >= 0 && index < shopItemObjects.Count)
        {
            selectionArrow.SetActive(true);
            RectTransform itemRect = shopItemObjects[index].GetComponent<RectTransform>();
            RectTransform arrowRect = selectionArrow.GetComponent<RectTransform>();

            float offset = InteractionManager.HalfSize(itemRect).x + InteractionManager.HalfSize(arrowRect).x;
            arrowRect.position = itemRect.position + Vector3.left * offset;

            if (shopItemMapping.TryGetValue(shopItemObjects[index], out ShopItem selectedItem))
            {
                UpdateStatsUI(selectedItem);
            }
        }
        else
        {
            selectionArrow.SetActive(false);
        }
    }


    public void OnInteract(InputAction.CallbackContext context)
    {
        if (!shopPanel.activeSelf || context.ReadValue<float>() <= 0)
            return;

        if (currentItemIndex >= 0 && currentItemIndex < shopItemObjects.Count)
        {
            GameObject selectedItemObject = shopItemObjects[currentItemIndex];
            if (shopItemMapping.TryGetValue(selectedItemObject, out ShopItem item))
            {
                BuyItem(item);
            }
            else
            {
                Debug.LogError("L'item sélectionné n'est pas associé à un ShopItem.");
            }
        }
    }

    public void CloseShop()
    {
        if (playerInput != null)
            playerInput.SwitchCurrentActionMap("Player");
        shopPanel.SetActive(false);
        selectionArrow.SetActive(false);
        statsPanel.SetActive(false);
        SetPlayerFrozen(false);
        SoundManager.Instance?.PlayUIClose();
    }

    public void BuyItem(ShopItem item)
    {
        if (currentShop == null)
            return;

        // Tout est vérifié avant de débiter l'or.
        WeaponStats targetWeapon = null;
        if (currentShop.targetType == ShopConfiguration.TargetType.WeaponStats)
        {
            targetWeapon = FindTargetWeapon(currentShop);
            if (targetWeapon == null)
            {
                Refuse($"L'arme '{currentShop.targetWeaponName}' n'a pas été trouvée.");
                return;
            }
        }

        if (item.targetStatName == EquipAction)
        {
            Equip(targetWeapon, item);
            return;
        }

        if (Locked)
        {
            Refuse("Achète d'abord cette arme !");
            return;
        }

        if (!item.CanBePurchased())
        {
            Refuse("Limite d'achat atteinte pour cet item !");
            return;
        }

        if (IsMaxed(item))
        {
            Refuse("Cette statistique est déjà au maximum !");
            return;
        }

        int cost = Cost(item);
        if (playerStats.baseStats.gold < cost)
        {
            Refuse("Pas assez d'or !");
            return;
        }

        playerStats.AddGold(-cost);
        if (targetWeapon != null)
            targetWeapon.IncreaseStat(item.targetStatName, item.Gain);
        else
            playerStats.IncreaseStat(item.targetStatName, item.Gain);
        item.SetPurchases(item.currentPurchases + 1);

        SoundManager.Instance?.PlayShopBuy();
        ShowFeedback($"Vous avez acheté {item.itemName} !");
        UpdateMoneyDisplay();
        foreach (var entry in shopItemMapping)
            RefreshShopItemUI(entry.Key, entry.Value);
        UpdateStatsUI(item);

        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    private void Equip(WeaponStats weapon, ShopItem item)
    {
        if (IsEquipped)
        {
            Refuse("Cette arme est déjà équipée !");
            return;
        }

        if (!Hero.Current.CanUse(weapon.weaponName))
        {
            Refuse($"Seul un {Hero.UsersOf(weapon.weaponName)} peut manier cette arme !");
            return;
        }

        if (!Owned)
        {
            int price = Boons.Price(WeaponKind.Of(weapon.weaponName).price);
            if (playerStats.baseStats.gold < price)
            {
                Refuse("Pas assez d'or !");
                return;
            }
            playerStats.AddGold(-price);
            playerStats.ownedWeapons.Add(weapon.weaponName);
            UpdateMoneyDisplay();
        }

        playerStats.EquipWeapon(weapon);
        SoundManager.Instance?.PlayShopBuy();
        ShowFeedback($"Arme équipée : {weapon.weaponName} !");
        int line = currentItemIndex;
        DisplayShopItems(currentShop.items);
        currentItemIndex = line;
        HighlightShopItem(line);

        if (GameManager.Instance != null)
            GameManager.Instance.SaveGame();
    }

    private void Refuse(string message)
    {
        SoundManager.Instance?.PlayShopRefuse();
        ShowFeedback(message);
    }

    private void ShowFeedback(string message)
    {
        feedbackText.text = message;
        if (feedbackRoutine != null)
            StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(HideFeedbackAfterDelay(2.0f));
    }

    private IEnumerator HideFeedbackAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        feedbackText.text = "";
    }

    private void UpdateMoneyDisplay()
    {
        playerMoneyText.text = $"Or : {playerStats.baseStats.gold}";
    }

    private void UpdateStatsUI(ShopItem item)
    {
        WriteStats(item);

        // L'aperçu se place sous les statistiques, quelle que soit leur longueur.
        const float left = 62f, top = 62f, gap = 25f;
        PlaceFromTop(statsText.rectTransform, left, top);
        PlaceFromTop(previewText.rectTransform, left, top + statsText.preferredHeight + gap);
    }

    private static void PlaceFromTop(RectTransform rect, float left, float top)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
    }

    private void WriteStats(ShopItem item)
    {
        if (item == null)
        {
            statsText.text = "Aucune statistique disponible.";
            previewText.text = "";
            return;
        }

        if (currentShop == null)
        {
            statsText.text = "Aucune configuration de shop trouvée.";
            previewText.text = "";
            return;
        }

        if (currentShop.targetType == ShopConfiguration.TargetType.WeaponStats)
        {
            WeaponStats weapon = FindTargetWeapon(currentShop);
            if (weapon == null)
            {
                statsText.text = "Aucune arme associée à ce shop.";
                previewText.text = "";
                return;
            }

            statsText.text = $"<b>{weapon.weaponName}</b>\n" +
                             $"<size=80%><i>{WeaponKind.Of(weapon.weaponName).note}</i></size>\n" +
                             $"Dégâts : {weapon.damage}\n" +
                             $"Réduction coût endurance : {weapon.staminaCostReduction * 100:0.#}%\n" +
                             $"Vitesse d'attaque : {weapon.attackSpeed:0.##}\n" +
                             $"Taux de critique : {weapon.criticalHitRate * 100:0.#}%";

            string statName = item.targetStatName.ToLower();
            float newValue = 0;

            switch (statName)
            {
                case "damage":
                    newValue = weapon.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nDégâts : {weapon.damage} → {newValue:0.##}";
                    break;
                case "staminacostreduction":
                    newValue = weapon.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nRéduction coût endurance : {weapon.staminaCostReduction * 100:0.#}% → {newValue * 100:0.#}%";
                    break;
                case "attackspeed":
                    newValue = weapon.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nVitesse d'attaque : {weapon.attackSpeed:0.##} → {newValue:0.##}";
                    break;
                case "criticalhitrate":
                    newValue = weapon.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nTaux de critique : {weapon.criticalHitRate * 100:0.#}% → {newValue * 100:0.#}%";
                    break;
                case EquipAction:
                    previewText.text = !CanEquip ? $"Réservée : {Hero.UsersOf(weapon.weaponName)}."
                        : IsEquipped ? "Cette arme est équipée." : $"Arme actuelle : {playerStats.equippedWeapon.weaponName}";
                    break;
                default:
                    previewText.text = "Aucun impact détecté.";
                    break;
            }
        }
        else if (currentShop.targetType == ShopConfiguration.TargetType.PlayerStats)
        {
            statsText.text = $"<b>Tes statistiques</b>\n" +
                             $"Santé : {playerStats.baseStats.maxHealth}\n" +
                             $"Endurance : {playerStats.baseStats.maxStamina}\n" +
                             $"Vitesse : {playerStats.baseStats.movementSpeed:0.##}";

            string statName = item.targetStatName.ToLower();
            float newValue = 0;

            switch (statName)
            {
                case "health":
                    newValue = playerStats.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nSanté : {playerStats.baseStats.maxHealth} → {newValue:0.##}";
                    break;
                case "stamina":
                    newValue = playerStats.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nEndurance : {playerStats.baseStats.maxStamina} → {newValue:0.##}";
                    break;
                case "movementspeed":
                    newValue = playerStats.GetStat(statName, item.Gain);
                    previewText.text = $"<b>Impact :</b>\nVitesse : {playerStats.baseStats.movementSpeed:0.##} → {newValue:0.##}";
                    break;
                default:
                    previewText.text = "Aucun impact détecté.";
                    break;
            }
        }
        else
        {
            statsText.text = "Aucune cible valide définie pour ce shop.";
            previewText.text = "";
        }
    }


    public void OnCancel(InputAction.CallbackContext context)
    {
        if (context.ReadValue<float>() > 0)
        {
            CloseShop();
        }
    }
    public void SaveShopData(SaveData saveData)
    {
        saveData.shopItems.Clear();
        foreach (var shopConfig in shopConfigurations)
        {
            foreach (var item in shopConfig.items)
            {
                saveData.shopItems.Add(new ShopItemSaveData
                {
                    shopType = shopConfig.shopType,
                    itemName = item.itemName,
                    currentPurchases = item.currentPurchases,
                    maxPurchases = item.purchaseLimit
                });
            }
        }
    }

    public void LoadShopData(SaveData saveData)
    {
        foreach (var shop in shopConfigurations)
        {
            foreach (var item in shop.items)
            {
                // Plusieurs boutiques vendent des articles du même nom. « dégats » : orthographe des anciennes sauvegardes.
                ShopItemSaveData saved = saveData.shopItems.Find(s => s.shopType == shop.shopType
                    && s.itemName.Replace("dégats", "dégâts") == item.itemName);
                item.SetPurchases(saved != null ? saved.currentPurchases : 0);
            }
        }
    }

    public void OnShopNavigate(InputAction.CallbackContext context)
    {
        if (!shopPanel.activeSelf)
            return;

        Vector2 input = context.ReadValue<Vector2>();
        // Touche relâchée : l'appui suivant compte tout de suite.
        if (Mathf.Abs(input.y) < 0.3f && Mathf.Abs(input.x) < 0.3f)
            lastInputTime = float.NegativeInfinity;
        if (Time.time - lastInputTime < inputCooldown)
            return;

        if (input.y > 0.7f)
        {
            currentItemIndex = (currentItemIndex - 1 + shopItemObjects.Count) % shopItemObjects.Count;
            HighlightShopItem(currentItemIndex);
            lastInputTime = Time.time;
            SoundManager.Instance?.PlayUIMove();
        }
        else if (input.y < -0.7f)
        {
            currentItemIndex = (currentItemIndex + 1) % shopItemObjects.Count;
            HighlightShopItem(currentItemIndex);
            lastInputTime = Time.time;
            SoundManager.Instance?.PlayUIMove();
        }
        else if (Mathf.Abs(input.x) > 0.7f)
        {
            lastInputTime = Time.time;
            TurnShelf(input.x > 0f ? 1 : -1);
        }
    }

    public void OnShopBuy(InputAction.CallbackContext context)
    {
        if (!shopPanel.activeSelf)
            return;

        if (context.performed && currentItemIndex >= 0 && currentItemIndex < shopItemObjects.Count)
        {
            GameObject selectedItemObject = shopItemObjects[currentItemIndex];
            if (shopItemMapping.TryGetValue(selectedItemObject, out ShopItem item))
            {
                BuyItem(item);
            }
        }
    }

    public void OnShopCancel(InputAction.CallbackContext context)
    {
        if (!shopPanel.activeSelf)
            return;

        if (context.performed)
        {
            CloseShop();
        }
    }

}
