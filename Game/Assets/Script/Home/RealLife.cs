using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Ce que chaque pas change vraiment dans la maison : les volets s'ouvrent, le téléphone se rallume,
/// un repas fume, une photo revient au mur, le pain est sur la table.
/// </summary>
public class RealLife : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        [Tooltip("Là où le changement se remarque")]
        public Transform place;
        [Tooltip("Visible tant que le pas n'est pas franchi")]
        public GameObject[] before;
        [Tooltip("Visible une fois le pas franchi")]
        public GameObject[] after;
    }

    [Tooltip("Dans l'ordre des pas de Mind")]
    public Step[] steps;

    [Header("Fenêtre")]
    public Transform leftShutter;
    public Transform rightShutter;
    public float openAngle = 165f;
    public Renderer sky;
    public Light sunbeam;
    public float dayIntensity = 60f;
    public float nightIntensity = 12f;

    [Header("Téléphone")]
    public GameObject unread;

    private static readonly Color Night = new Color(0.07f, 0.1f, 0.22f), Dawn = new Color(1f, 0.6f, 0.35f), Noon = new Color(0.55f, 0.8f, 1f);
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public int Shown { get; private set; }

    /// <summary>0 : volets fermés, 1 : grands ouverts.</summary>
    public float Opening { get; private set; }

    private MaterialPropertyBlock skyColor;

    /// <summary>Met la maison dans l'état des pas déjà franchis, sans animation.</summary>
    public void Show(int count)
    {
        StopAllCoroutines();
        Apply(count);
        SetOpening(count > 0 ? 1f : 0f);
    }

    /// <summary>Un pas de plus, sous les yeux du joueur.</summary>
    public void Reveal(int step)
    {
        if (step < Shown || step >= steps.Length)
            return;
        Apply(step + 1);
        Effects.Burst(steps[step].place.position, Effects.Gold, 0.6f, 20);
        SoundManager.Instance?.PlayUIOpen();
        if (step == 0)
            StartCoroutine(OpenShutters());
    }

    private void Apply(int count)
    {
        Shown = count;
        for (int i = 0; i < steps.Length; i++)
        {
            foreach (GameObject item in steps[i].before)
                item.SetActive(i >= count);
            foreach (GameObject item in steps[i].after)
                item.SetActive(i < count);
        }
    }

    private IEnumerator OpenShutters()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.5f)
        {
            SetOpening(Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        SetOpening(1f);
    }

    private void SetOpening(float opening)
    {
        Opening = opening;
        leftShutter.localRotation = Quaternion.Euler(0f, openAngle * opening, 0f);
        rightShutter.localRotation = Quaternion.Euler(0f, -openAngle * opening, 0f);
    }

    private void Update()
    {
        // Dehors, il est la même heure que chez le joueur.
        float day = Mathf.Clamp01(Mathf.Sin((GameClock.TimeOfDay - 0.25f) * 2f * Mathf.PI) * 2f);
        bool sunUp = GameClock.TimeOfDay > 0.25f && GameClock.TimeOfDay < 0.75f;
        Color color = sunUp ? Color.Lerp(Dawn, Noon, day) : Night;
        skyColor ??= new MaterialPropertyBlock();
        skyColor.SetColor(BaseColor, color);
        sky.SetPropertyBlock(skyColor);
        sunbeam.color = sunUp ? Color.Lerp(Dawn, new Color(1f, 0.93f, 0.78f), day) : new Color(0.5f, 0.62f, 1f);
        sunbeam.intensity = Opening * (sunUp ? dayIntensity : nightIntensity);
        unread.SetActive(FamilyCall.Ringing ? Time.time % 0.3f < 0.15f : Shown < 2 && Time.time % 2f < 0.5f);
    }
}
