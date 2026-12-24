using Cinemachine;
using UnityEngine;

/// <summary>Réglages de confort, propres à la machine et non à la partie.</summary>
public static class Comfort
{
    public const float MinLook = 0.4f, MaxLook = 2f, LookStep = 0.2f;

    /// <summary>Courage ajouté au Refuge pendant la vague finale, en difficulté « Histoire ».</summary>
    public const int StoryCourage = 60;

    private const string EasyKey = "Confort.Histoire", LookKey = "Confort.Camera", InvertKey = "Confort.CameraInverse", ShakeKey = "Confort.Tremblements";

    /// <summary>« Histoire » : les combats passent au second plan.</summary>
    public static bool Easy { get; private set; }

    /// <summary>Vitesse de la caméra, 1 par défaut.</summary>
    public static float Look { get; private set; } = 1f;
    public static bool Inverted { get; private set; }
    public static bool Shakes { get; private set; } = true;

    public static float Harm => Easy ? 0.5f : 1f;
    public static int Courage => Easy ? StoryCourage : 0;

    /// <summary>Préfixe des réglages enregistrés : les tests ont les leurs.</summary>
    public static string Profile = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Load()
    {
        Easy = PlayerPrefs.GetInt(Profile + EasyKey, 0) == 1;
        Look = Mathf.Clamp(PlayerPrefs.GetFloat(Profile + LookKey, 1f), MinLook, MaxLook);
        Inverted = PlayerPrefs.GetInt(Profile + InvertKey, 0) == 1;
        Shakes = PlayerPrefs.GetInt(Profile + ShakeKey, 1) == 1;
    }

    public static void Set(bool easy, float look, bool inverted, bool shakes)
    {
        Easy = easy;
        Look = Mathf.Clamp(Mathf.Round(look / LookStep) * LookStep, MinLook, MaxLook);
        Inverted = inverted;
        Shakes = shakes;
        PlayerPrefs.SetInt(Profile + EasyKey, easy ? 1 : 0);
        PlayerPrefs.SetFloat(Profile + LookKey, Look);
        PlayerPrefs.SetInt(Profile + InvertKey, inverted ? 1 : 0);
        PlayerPrefs.SetInt(Profile + ShakeKey, shakes ? 1 : 0);
        TuneCameras();
    }

    /// <summary>Applique les réglages à toutes les caméras présentes.</summary>
    public static void TuneCameras()
    {
        foreach (CinemachineFreeLook camera in Object.FindObjectsByType<CinemachineFreeLook>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!camera.TryGetComponent(out LookSpeed speed))
                speed = camera.gameObject.AddComponent<LookSpeed>();
            speed.Tune(camera);
        }
    }
}

/// <summary>Garde la vitesse d'origine d'une caméra, pour que les réglages ne s'ajoutent pas les uns aux autres.</summary>
public class LookSpeed : MonoBehaviour
{
    private float x, y;
    private bool inverted, known;

    public void Tune(CinemachineFreeLook camera)
    {
        if (!known)
        {
            x = camera.m_XAxis.m_MaxSpeed;
            y = camera.m_YAxis.m_MaxSpeed;
            inverted = camera.m_YAxis.m_InvertInput;
            known = true;
        }
        camera.m_XAxis.m_MaxSpeed = x * Comfort.Look;
        camera.m_YAxis.m_MaxSpeed = y * Comfort.Look;
        camera.m_YAxis.m_InvertInput = inverted != Comfort.Inverted;
    }
}
