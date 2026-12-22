using UnityEngine;

/// <summary>Repères d'un modèle de héros (Resources/Heroes) : mains et accessoires.</summary>
public class HeroRig : MonoBehaviour
{
    public Animator animator;
    public Transform rightHand;
    public Transform leftHand;

    [Tooltip("Objet de la main gauche (bouclier, grimoire), montré seulement avec l'arme principale")]
    public GameObject offhand;

    private static readonly int Stance = Animator.StringToHash("Stance");

    // Instants du geste où la corde est tenue, en part de l'animation : la flèche part à la fin.
    private const float Nock = 0.1f, ShotRelease = 0.5f, VolleyRelease = 0.385f;

    private GameObject weaponModel;

    /// <summary>Vrai tant que la main droite tient la corde de l'arc.</summary>
    public bool IsDrawingBow => IsPlaying(1, "Tir", Nock, ShotRelease) || IsPlaying(0, "Skill", Nock, VolleyRelease);

    private bool IsPlaying(int layer, string state, float from, float to)
    {
        AnimatorStateInfo info = animator.IsInTransition(layer)
            ? animator.GetNextAnimatorStateInfo(layer)
            : animator.GetCurrentAnimatorStateInfo(layer);
        return info.IsName(state) && info.normalizedTime >= from && info.normalizedTime < to;
    }

    /// <summary>Garde propre à chaque arme, dans l'ordre des poses du contrôleur d'animation.</summary>
    private static float GuardOf(string weapon)
    {
        switch (weapon)
        {
            case "Bâton": return 1f;
            case "Grande Hache": return 2f;
            case "Dague": return 3f;
            case "Arc": return 4f;
            default: return 0f; // bouclier
        }
    }

    /// <summary>Place dans la bonne main le modèle de l'arme (Resources/Weapons, au nom de l'arme).</summary>
    public GameObject Hold(string weapon, bool isMainWeapon)
    {
        if (weaponModel != null)
            Destroy(weaponModel);

        var prefab = Resources.Load<GameObject>("Weapons/" + weapon);
        weaponModel = prefab != null ? Instantiate(prefab, weapon == "Arc" ? leftHand : rightHand, false) : null;
        if (offhand != null)
            offhand.SetActive(isMainWeapon);
        animator.SetFloat(Stance, GuardOf(weapon));
        return weaponModel;
    }
}
