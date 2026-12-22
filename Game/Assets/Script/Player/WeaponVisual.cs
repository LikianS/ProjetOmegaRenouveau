using UnityEngine;

/// <summary>Montre dans la main du joueur le modèle de l'arme équipée (Resources/Weapons, au nom de l'arme).</summary>
public class WeaponVisual : MonoBehaviour
{
    [Tooltip("Modèle de l'épée, affiché quand l'arme équipée n'a pas de modèle propre")]
    public Renderer swordRenderer;

    private PlayerStats stats;
    private GameObject model;
    private string shown;

    private void OnEnable()
    {
        stats = GetComponent<PlayerStats>();
        stats.OnWeaponChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => stats.OnWeaponChanged -= Refresh;

    private void Refresh()
    {
        string weapon = stats.equippedWeapon != null ? stats.equippedWeapon.weaponName : null;
        if (weapon == shown || string.IsNullOrEmpty(weapon))
            return;

        shown = weapon;
        if (model != null)
            Destroy(model);
        var prefab = Resources.Load<GameObject>("Weapons/" + weapon);
        model = prefab != null ? Instantiate(prefab, swordRenderer.transform.parent, false) : null;
        swordRenderer.enabled = model == null;
    }
}
