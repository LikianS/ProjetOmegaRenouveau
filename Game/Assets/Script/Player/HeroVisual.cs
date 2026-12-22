using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Affiche le modèle de la classe choisie (Resources/Heroes) avec l'arme équipée en main.</summary>
public class HeroVisual : MonoBehaviour
{
    [Tooltip("Hauteur des pieds par rapport au centre du joueur")]
    public float feetHeight = -1.06f;
    public float scale = 0.95f;

    [Tooltip("En dessous de cette distance, le chapeau ne cache plus la vue : seule son ombre reste")]
    public float hatHideDistance = 3.2f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private PlayerStats stats;
    private HeroRig rig;
    private GameObject model;
    private string shownHero;
    private string shownWeapon;
    private Coroutine flash;
    private Renderer hat;
    private Color tint = Color.white;

    private void OnEnable()
    {
        stats = GetComponent<PlayerStats>();
        stats.OnWeaponChanged += Refresh;
        Refresh();
    }

    private void OnDisable() => stats.OnWeaponChanged -= Refresh;

    private void Refresh()
    {
        Hero hero = Hero.Current;
        if (hero.id != shownHero)
        {
            if (rig != null)
                Destroy(rig.gameObject);
            rig = Instantiate(Resources.Load<HeroRig>("Heroes/" + hero.id), transform, false);
            rig.transform.localPosition = Vector3.up * feetHeight;
            rig.transform.localScale = Vector3.one * scale;
            GetComponent<PlayerController>().animator = rig.animator;
            hat = rig.GetComponentsInChildren<Renderer>().FirstOrDefault(r => r.name.EndsWith("_Hat"));
            shownHero = hero.id;
            shownWeapon = null;
        }

        string weapon = stats.equippedWeapon != null ? stats.equippedWeapon.weaponName : null;
        if (weapon == shownWeapon || string.IsNullOrEmpty(weapon))
            return;
        shownWeapon = weapon;
        model = rig.Hold(weapon, weapon == hero.weapons[0]);
    }

    private void LateUpdate()
    {
        Camera view = Camera.main;
        if (hat == null || view == null)
            return;

        bool near = (view.transform.position - hat.bounds.center).sqrMagnitude < hatHideDistance * hatHideDistance;
        hat.shadowCastingMode = near ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
    }

    /// <summary>Teinte brièvement le héros quand il est blessé.</summary>
    public void Flash(float duration)
    {
        if (flash != null)
            StopCoroutine(flash);
        flash = StartCoroutine(FlashRoutine(duration));
    }

    /// <summary>Teinte durable, blanche pour l'aspect normal.</summary>
    public void SetTint(Color color)
    {
        tint = color;
        Paint(color);
    }

    private IEnumerator FlashRoutine(float duration)
    {
        Paint(new Color(1f, 0.25f, 0.2f));
        yield return new WaitForSeconds(duration);
        Paint(tint);
        flash = null;
    }

    private void Paint(Color color)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(BaseColor, color);
        foreach (Renderer part in rig.GetComponentsInChildren<Renderer>())
            part.SetPropertyBlock(color == Color.white ? null : block);
    }
}
