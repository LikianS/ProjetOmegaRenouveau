using UnityEngine;

/// <summary>Repères d'un modèle de héros (Resources/Heroes) : mains et accessoires.</summary>
public class HeroRig : MonoBehaviour
{
    public Animator animator;
    public Transform rightHand;
    public Transform leftHand;

    [Tooltip("Objet de la main gauche (bouclier, grimoire), montré avec les armes à une main qui le demandent")]
    public GameObject offhand;

    private static readonly int Stance = Animator.StringToHash("Stance");

    // Instants du geste où la corde est tenue, en part de l'animation : la flèche part à la fin.
    private const float Nock = 0.1f, ShotRelease = 0.5f, VolleyRelease = 0.385f;

    private GameObject weaponModel;
    private GameObject secondModel;

    /// <summary>Vrai tant que la main droite tient la corde de l'arc.</summary>
    public bool IsDrawingBow => IsPlaying(1, "Tir", Nock, ShotRelease) || IsPlaying(0, "Skill", Nock, VolleyRelease);

    private bool IsPlaying(int layer, string state, float from, float to)
    {
        AnimatorStateInfo info = animator.IsInTransition(layer)
            ? animator.GetNextAnimatorStateInfo(layer)
            : animator.GetCurrentAnimatorStateInfo(layer);
        return info.IsName(state) && info.normalizedTime >= from && info.normalizedTime < to;
    }

    /// <summary>Place dans la bonne main le modèle de l'arme (Resources/Weapons, au nom de l'arme).</summary>
    public GameObject Hold(string name)
    {
        if (weaponModel != null)
            Destroy(weaponModel);
        if (secondModel != null)
            Destroy(secondModel);

        WeaponKind weapon = WeaponKind.Of(name);
        var prefab = Resources.Load<GameObject>("Weapons/" + name);
        weaponModel = prefab != null ? Instantiate(prefab, weapon.IsBow ? leftHand : rightHand, false) : null;
        secondModel = prefab != null && weapon.hits > 1 ? Instantiate(prefab, leftHand, false) : null;
        if (offhand != null)
            offhand.SetActive(weapon.withOffhand);
        animator.SetFloat(Stance, (float)weapon.guard);
        return weaponModel;
    }
}
