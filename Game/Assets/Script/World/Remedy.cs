using System;
using UnityEngine;

/// <summary>Une plante à cueillir, propre à chaque terre. Elle repousse à la sortie suivante.</summary>
public class Remedy : MonoBehaviour
{
    private const float Reach = 2.6f;

    // Dans l'ordre Eau, Feu, Forêts, Air : la fleur, le tirage de son modèle et sa taille.
    private static readonly (string name, float look, float size, string effect)[] Kinds =
    {
        ("un nénuphar de larmes", 0.3f, 2.6f, "Ça soulage. Un tiers de ta santé revient"),
        ("une fleur de braise", 0f, 2.2f, "Ta colère te porte : +25 % de dégâts pendant 30 s"),
        ("un champignon rieur", 0.1f, 2.6f, "Plus rien ne te fatigue pendant 15 s"),
        ("des éclats de vent", 0.6f, 2f, "Tu te sens léger : +20 % de vitesse pendant 25 s")
    };

    private int land;
    private Action picked;
    private PlayerController hero;
    private Prompt prompt;

    public static void Grow(Transform parent, Vector3 ground, int land, Color color, Action picked)
    {
        var plant = new GameObject("Plante à cueillir").AddComponent<Remedy>();
        plant.transform.SetParent(parent, false);
        plant.transform.position = ground;
        plant.land = land;
        plant.picked = picked;

        var look = new GameObject("Fleur", typeof(MeshFilter), typeof(MeshRenderer));
        look.transform.SetParent(plant.transform, false);
        look.transform.localScale = Vector3.one * Kinds[land].size;
        look.GetComponent<MeshFilter>().sharedMesh = WorldFlora.Pick(land, 5f, Kinds[land].look);
        look.GetComponent<MeshRenderer>().sharedMaterial = WorldFlora.Material;
        MeshRenderer glow = DangerZone.Disc(plant.transform, 0.9f, Color.Lerp(color, Color.white, 0.3f), 0.45f);
        glow.transform.localPosition = Vector3.up * 0.12f;
    }

    private void Update()
    {
        if (hero == null)
            hero = FindAnyObjectByType<PlayerController>();
        if (hero == null)
            return;
        bool near = hero.enabled && !hero.inDialogueMode && (hero.transform.position - transform.position).sqrMagnitude < Reach * Reach;
        prompt.Show(near, $"cueillir {Kinds[land].name}", transform.position + Vector3.up * 1.2f);
        if (near && GameInput.InteractPressed && Time.timeScale > 0f)
            Pick();
    }

    public void Pick()
    {
        PlayerStats stats = hero.playerStats;
        switch (land)
        {
            case 0: stats.Heal(stats.baseStats.maxHealth / 3); break;
            case 1: stats.Embolden(30f); break;
            case 2: stats.Refresh(15f); break;
            default: stats.Lighten(25f); break;
        }
        hero.animator.SetTrigger("PickUp");
        Effects.Burst(transform.position + Vector3.up * 0.5f, Effects.Gold, 1f, 25);
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayItemPickup();
        Intruder.Say(Kinds[land].effect);
        picked?.Invoke();
        GameProgress.Data.plantsPicked++;
        Favors.Refresh();
        Destroy(gameObject);
    }

    private void OnDisable() => prompt.Show(false, null, default);
}

/// <summary>Invite d'action d'un seul objet : il ne cache que la sienne, jamais celle d'un voisin.</summary>
public struct Prompt
{
    private static object current;
    private object self;

    public void Show(bool visible, string action, Vector3 place)
    {
        self ??= new object();
        InteractionManager ui = InteractionManager.Instance;
        if (ui == null)
            return;
        if (visible && current != self)
        {
            current = self;
            ui.ShowInteraction($"Appuyer sur {GameInput.InteractLabel} pour {action}");
            ui.PositionInteractionUI(place);
        }
        else if (!visible && current == self)
        {
            current = null;
            ui.HideInteraction();
        }
    }
}
