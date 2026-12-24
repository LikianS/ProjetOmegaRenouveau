using System.Globalization;
using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("Type de Collectible")]
    [Tooltip("Définissez le type de collectible : Item, Weapon ou StatBoost.")]
    public CollectibleType collectibleType;

    [Header("Paramètres pour les Items")]
    [Tooltip("Quantité d'or à ajouter au joueur (si applicable).")]
    public int goldAmount = 0;

    [Tooltip("Points d'achievement à ajouter au joueur (si applicable).")]
    public int achievementPoints = 0;

    [Header("Paramètres pour les Armes")]
    [Tooltip("Nom de l'arme existante à équiper.")]
    public string weaponNameToEquip;

    [Header("Paramètres pour les Boosts de Statistiques")]
    [Tooltip("Nom de la statistique à booster (par exemple : 'damage', 'speed').")]
    public string targetStatName;

    [Tooltip("Valeur du boost à appliquer.")]
    public float statBoostValue = 0;

    [Tooltip("Cochez cette case pour appliquer le boost au joueur. Sinon, il sera appliqué à une arme.")]
    public bool applyToPlayer = true;

    [Tooltip("Arme spécifique à booster (laisser vide pour booster l'arme équipée).")]
    public WeaponStats targetWeapon;

    [Header("Effets Visuels et Sonores")]
    public ParticleSystem collectEffect;
    public AudioClip collectSound;
    private AudioSource audioSource;
    public string itemName;

    private string id;

    /// <summary>Déjà vidé dans cette partie : il reste là, car la salle attend qu'on le ramasse pour se terminer.</summary>
    public bool IsEmpty => GameProgress.Data.collectedPickups.Contains(id);

    /// <summary>Nom affiché dans l'invite.</summary>
    public string Label => IsEmpty ? $"{itemName} (déjà vidé)" : itemName;

    private void Awake()
    {
        Vector3 p = transform.position;
        id = string.Format(CultureInfo.InvariantCulture, "{0}/{1}/{2:F1},{3:F1},{4:F1}",
            gameObject.scene.name, name, p.x, p.y, p.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (InteractionManager.Instance != null)
            {
                InteractionManager.Instance.ShowInteraction($"Appuyer sur {GameInput.InteractLabel} pour ramasser {Label}");
                InteractionManager.Instance.PositionInteractionUI(transform.position + Vector3.up * 1.5f);
            }

            PlayerController playerController = other.GetComponent<PlayerController>();
            if (playerController == null)
            {
                playerController = other.GetComponentInParent<PlayerController>();
            }

            if (playerController != null)
            {
                playerController.SetInteractableItem(this);
            }

        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController playerController = other.GetComponent<PlayerController>();
            if (playerController == null)
            {
                playerController = other.GetComponentInParent<PlayerController>();
            }

            if (playerController != null)
            {
                playerController.ClearInteractableItem(this);
            }

            if (InteractionManager.Instance != null)
            {
                InteractionManager.Instance.HideInteraction();
            }
        }
    }
    public void Collect(PlayerStats playerStats)
    {
        PlayCollectEffects();
        switch (collectibleType)
        {
            case CollectibleType.Item:
                CollectItem(playerStats);
                break;

            case CollectibleType.Weapon:
                CollectWeapon(playerStats);
                break;

            case CollectibleType.StatBoost:
                ApplyStatBoost(playerStats);
                break;
        }
        InteractionManager.Instance?.HideInteraction();
        Destroy(gameObject);
    }

    private void CollectItem(PlayerStats playerStats)
    {
        if (IsEmpty)
            return;

        GameProgress.Data.collectedPickups.Add(id);
        Favors.Refresh();
        playerStats.AddGold(goldAmount);
        playerStats.AddAchievement(achievementPoints);
    }

    private void CollectWeapon(PlayerStats playerStats)
    {
        if (!string.IsNullOrEmpty(weaponNameToEquip))
        {
            WeaponStats weaponToEquip = playerStats.GetWeaponByName(weaponNameToEquip);
            if (weaponToEquip != null)
            {
                playerStats.EquipWeapon(weaponToEquip);
            }
            else
            {
                Debug.LogWarning($"Aucune arme existante nommée {weaponNameToEquip} trouvée.");
            }
        }
        else
        {
            Debug.LogWarning("Aucun nom d'arme spécifié pour le collectible.");
        }
    }


    private void ApplyStatBoost(PlayerStats playerStats)
    {
        if (applyToPlayer)
        {
            playerStats.IncreaseStat(targetStatName, statBoostValue);
        }
        else
        {
            // targetWeapon est sérialisé, donc jamais null : on retrouve l'arme réelle du joueur par son nom.
            WeaponStats weapon = targetWeapon != null ? playerStats.GetWeaponByName(targetWeapon.weaponName) : null;
            weapon = weapon ?? playerStats.equippedWeapon;
            if (weapon != null)
                weapon.IncreaseStat(targetStatName, statBoostValue);
        }
    }
    private void PlayCollectEffects()
    {
        if (collectEffect != null)
            Instantiate(collectEffect, transform.position, Quaternion.identity);
        SoundManager.Instance?.PlayItemPickup();
    }

}
