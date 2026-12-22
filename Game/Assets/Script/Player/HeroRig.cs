using UnityEngine;

/// <summary>Repères d'un modèle de héros (Resources/Heroes) : mains et accessoires.</summary>
public class HeroRig : MonoBehaviour
{
    public Animator animator;
    public Transform rightHand;
    public Transform leftHand;

    [Tooltip("Objet de la main gauche (bouclier, grimoire), montré seulement avec l'arme principale")]
    public GameObject offhand;

    private GameObject weaponModel;

    /// <summary>Place dans la bonne main le modèle de l'arme (Resources/Weapons, au nom de l'arme).</summary>
    public GameObject Hold(string weapon, bool isMainWeapon)
    {
        if (weaponModel != null)
            Destroy(weaponModel);

        var prefab = Resources.Load<GameObject>("Weapons/" + weapon);
        weaponModel = prefab != null ? Instantiate(prefab, weapon == "Arc" ? leftHand : rightHand, false) : null;
        if (offhand != null)
            offhand.SetActive(isMainWeapon);
        return weaponModel;
    }
}
