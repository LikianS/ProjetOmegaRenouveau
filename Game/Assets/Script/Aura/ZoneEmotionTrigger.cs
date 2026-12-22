using UnityEngine;

// Attach this to a GameObject with a BoxCollider set to IsTrigger
// When the Player enters, it switches particles + player shader for the specified emotion
// It also stops previous particles and resets shader/materials before applying the new ones
public class ZoneEmotionTrigger : MonoBehaviour
{
    [Header("Zone Emotion")]
    public Emotion emotionToApply = Emotion.None;
    public bool clearOnExit = true; // Optional: restore to None on exit

    [Header("Zone Particles (optional)")]
    public ParticleSystem fireParticles;
    public ParticleSystem waterParticles;
    public ParticleSystem lightParticles;
    public ParticleSystem glitchParticles;

    [Tooltip("Teinte du héros dans une zone de joie")]
    public Color glowColor = Color.yellow;

    private Emotion _currentApplied = Emotion.None;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        ApplyEmotion(emotionToApply);
    }

    private void ApplyEmotion(Emotion emotion)
    {
        // Stop previous zone particles
        StopAllZoneParticles();
        TintPlayer(Color.white);

        switch (emotion)
        {
            case Emotion.Colere:
                if (fireParticles) fireParticles.Play();
                break;
            case Emotion.Tristesse:
                if (waterParticles) waterParticles.Play();
                break;
            case Emotion.Joie:
                if (lightParticles) lightParticles.Play();
                TintPlayer(glowColor);
                break;
            case Emotion.Stress:
                if (glitchParticles) glitchParticles.Play();
                break;
            case Emotion.None:
                // keep normal
                break;
        }

        _currentApplied = emotion;

        // Broadcast to global systems if present (post-processing, enemies, etc.)
        if (GlobalEmotionManager.Instance != null)
        {
            GlobalEmotionManager.Instance.SetDungeonEmotion(emotion);
        }
    }

    private void StopAllZoneParticles()
    {
        if (fireParticles) fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (waterParticles) waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (lightParticles) lightParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (glitchParticles) glitchParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private static void TintPlayer(Color color)
    {
        var hero = FindAnyObjectByType<HeroVisual>();
        if (hero != null)
            hero.SetTint(color);
    }
}

