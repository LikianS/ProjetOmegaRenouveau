using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// La frontière entre la chambre et le Refuge. Plus le joueur fuit sans dormir, plus des choses d'un monde
/// apparaissent dans l'autre. Rien ne surgit à l'écran : cela arrive pendant qu'on regarde ailleurs.
/// </summary>
public class Blur : MonoBehaviour
{
    public const int Levels = 3;

    [Serializable]
    public class Level
    {
        public GameObject[] intruders;
    }

    [Tooltip("Ce qui s'ajoute à chaque degré, du plus discret au plus franc")]
    public Level[] levels = new Level[Levels];
    public Volume haze;

    [Header("Dans la chambre")]
    [Tooltip("Musique du Refuge, entendue à travers le mur")]
    public AudioSource otherWorld;
    public float otherWorldVolume = 0.5f;

    private Camera eye;
    private float nextCheck;

    private void Start() => Refresh(true);

    private void OnDestroy()
    {
        if (otherWorld != null && SoundManager.Instance != null && SoundManager.Instance.ambientSource != null)
            SoundManager.Instance.ambientSource.volume = SoundManager.Instance.MusicVolume;
    }

    private void Update()
    {
        float strength = Mind.Blur / (float)Levels;
        haze.weight = Mathf.MoveTowards(haze.weight, strength, Time.deltaTime * 0.1f);
        if (otherWorld != null && SoundManager.Instance != null)
        {
            // L'air triste de la chambre s'efface à mesure que l'autre monde appelle.
            otherWorld.volume = SoundManager.Instance.MusicVolume * otherWorldVolume * strength;
            SoundManager.Instance.ambientSource.volume = SoundManager.Instance.MusicVolume * (1f - 0.6f * strength);
        }
        if (Time.time < nextCheck)
            return;
        nextCheck = Time.time + 0.5f;
        Refresh(false);
    }

    /// <summary>Accorde le décor au degré actuel ; « atOnce » même pour ce qui est à l'écran.</summary>
    public void Refresh(bool atOnce)
    {
        if (atOnce)
            haze.weight = Mind.Blur / (float)Levels;
        for (int i = 0; i < levels.Length; i++)
        {
            foreach (GameObject intruder in levels[i].intruders)
            {
                bool present = i < Mind.Blur;
                if (intruder.activeSelf != present && (atOnce || !OnScreen(intruder.transform.position)))
                    intruder.SetActive(present);
            }
        }
    }

    private bool OnScreen(Vector3 place)
    {
        if (eye == null)
            eye = Camera.main;
        if (eye == null)
            return false;
        Vector3 view = eye.WorldToViewportPoint(place + Vector3.up * 0.5f);
        return view.z > 0f && view.x > -0.1f && view.x < 1.1f && view.y > -0.1f && view.y < 1.1f;
    }
}
