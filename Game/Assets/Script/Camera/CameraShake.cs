using UnityEngine;
using Cinemachine;

public class CameraShake : MonoBehaviour
{
    public CinemachineFreeLook freeLookCamera;

    private float shakeTimer;
    private float shakeIntensity;
    private float shakeDuration = 1f;
    private CinemachineBasicMultiChannelPerlin[] noiseComponents = new CinemachineBasicMultiChannelPerlin[3];

    private void Awake()
    {
        if (freeLookCamera == null)
            freeLookCamera = FindFirstObjectByType<CinemachineFreeLook>();

        if (freeLookCamera != null)
        {
            for (int i = 0; i < 3; i++) 
            {
                noiseComponents[i] = freeLookCamera.GetRig(i).GetCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
            }
        }
    }

    private void Update()
    {
        if (shakeTimer > 0)
        {
            shakeTimer -= Time.deltaTime;
            SetAmplitude(shakeIntensity * Mathf.Clamp01(shakeTimer / shakeDuration)); // s'éteint en douceur
        }
    }

    public void ShakeCamera(float intensity, float duration)
    {
        if (!Comfort.Shakes)
            return;
        // Un petit coup n'interrompt pas une grosse secousse.
        if (shakeTimer > 0f && shakeIntensity * shakeTimer / shakeDuration > intensity)
            return;
        shakeTimer = shakeDuration = duration;
        shakeIntensity = intensity;
        SetAmplitude(intensity);
    }

    /// <summary>Secoue la caméra du jeu, s'il y en a une.</summary>
    public static void Kick(float intensity, float duration)
    {
        if (Camera.main != null && Camera.main.TryGetComponent(out CameraShake shake))
            shake.ShakeCamera(intensity, duration);
    }

    private void SetAmplitude(float amplitude)
    {
        foreach (CinemachineBasicMultiChannelPerlin noise in noiseComponents)
        {
            if (noise != null)
                noise.m_AmplitudeGain = amplitude;
        }
    }
}