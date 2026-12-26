using UnityEngine;

/// <summary>Le ciel et la lumière du Refuge au fil de l'heure : le soleil le jour, la lune la nuit.</summary>
public class DayNightCycle : MonoBehaviour
{
    private static readonly int Zenith = Shader.PropertyToID("_SkyZenith"), Horizon = Shader.PropertyToID("_SkyHorizon"),
        Sun = Shader.PropertyToID("_SkySun"), SunTint = Shader.PropertyToID("_SkySunColor"), Cloud = Shader.PropertyToID("_SkyCloud");

    [Header("Temps")]
    [Tooltip("Le soleil suit l'heure réelle de l'ordinateur")]
    public bool useRealTime = true;
    [Tooltip("Sinon, durée d'une journée complète en secondes")]
    public float dayDuration = 120f;

    [Range(0, 1)]
    public float timeOfDay = 0.25f;

    [Header("Lumière & Ambiance")]
    public Light sunLight;
    [Tooltip("Lumière d'appoint qui adoucit les ombres : elle suit le jour et s'efface la nuit")]
    public Light fillLight;
    [Tooltip("Couleur de l'astre visible : le soleil entre 0,25 et 0,75, la lune sinon")]
    public Gradient sunColor;
    public Gradient skyColor;
    public Gradient equatorColor;
    [Tooltip("Couleur du lointain et du bas du ciel")]
    public Gradient fogColor;
    [Tooltip("Couleur du haut du ciel")]
    public Gradient zenithColor;

    [Header("Réglages des astres")]
    public float maxIntensity = 1.7f;
    public float moonIntensity = 0.9f;
    public float fillIntensity = 0.75f;

    /// <summary>Clarté du moment, de 0 en pleine nuit à 1 en plein jour.</summary>
    public static float Daylight { get; private set; } = 1f;

    private void Start()
    {
        RenderSettings.skybox = Resources.Load<Material>("Ciel");
        Update();
    }

    private void Update()
    {
        timeOfDay = useRealTime ? GameClock.TimeOfDay : timeOfDay + Time.deltaTime / dayDuration;
        if (timeOfDay >= 1) timeOfDay -= 1;

        float angle = timeOfDay * 360f - 90f, height = Mathf.Sin(angle * Mathf.Deg2Rad);
        Vector3 toSun = Quaternion.Euler(angle, 170f, 0f) * Vector3.back;
        Daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.15f, 0.2f, height));

        // Une seule lumière pour les deux astres : elle s'éteint à l'horizon, le temps de changer de côté.
        bool day = height >= 0f;
        sunLight.transform.localRotation = Quaternion.Euler(day ? angle : angle - 180f, 170f, 0f);
        sunLight.color = sunColor.Evaluate(timeOfDay);
        sunLight.intensity = (day ? maxIntensity : moonIntensity) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(height) / 0.22f);

        if (fillLight != null)
        {
            fillLight.color = Color.Lerp(skyColor.Evaluate(timeOfDay), Color.white, 0.5f);
            fillLight.intensity = fillIntensity * Mathf.Lerp(0.12f, 1f, Daylight);
        }

        Color horizon = fogColor.Evaluate(timeOfDay);
        RenderSettings.fogColor = horizon;
        // Une fenêtre ouverte, chez lui : ici, la nuit n'est plus tout à fait noire.
        float moon = Boons.ClearNights ? 1f + 0.7f * (1f - Daylight) : 1f;
        RenderSettings.ambientSkyColor = skyColor.Evaluate(timeOfDay) * moon;
        RenderSettings.ambientEquatorColor = equatorColor.Evaluate(timeOfDay) * moon;

        Shader.SetGlobalColor(Zenith, zenithColor.Evaluate(timeOfDay).linear);
        Shader.SetGlobalColor(Horizon, horizon.linear);
        Shader.SetGlobalColor(SunTint, day ? sunLight.color.linear : Color.black);
        Shader.SetGlobalVector(Sun, new Vector4(toSun.x, toSun.y, toSun.z, Daylight));
        Shader.SetGlobalColor(Cloud, Color.Lerp(horizon, Color.white, Daylight * 0.75f).linear * Mathf.Lerp(0.55f, 1f, Daylight));
    }
}
