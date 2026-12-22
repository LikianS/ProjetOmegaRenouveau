using UnityEngine;

public class HitFeedback : MonoBehaviour
{
    [Header("Visual Feedback")]
    public float hitFlashDuration = 0.15f;

    [Header("Camera Shake")]
    public float shakeIntensity = 0.2f;
    public float shakeDuration = 0.2f;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip hitSound;

    public void PlayHitFeedback()
    {
        if (TryGetComponent(out HeroVisual hero))
            hero.Flash(hitFlashDuration);

        CameraShake cameraShake = Camera.main.GetComponent<CameraShake>();
        if (cameraShake != null)
            cameraShake.ShakeCamera(shakeIntensity, shakeDuration);

        if (audioSource != null && hitSound != null)
            audioSource.PlayOneShot(hitSound);
    }
}
