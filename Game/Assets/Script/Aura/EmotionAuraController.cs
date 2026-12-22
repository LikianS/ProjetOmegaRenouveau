using UnityEngine;

public class EmotionAuraController : MonoBehaviour
{
    public ParticleSystem fireParticles;
    public ParticleSystem waterParticles;
    public ParticleSystem lightParticles;
    public ParticleSystem glitchParticles;

    public Emotion currentEmotion;


    [Header("Player Renderer")]
    public Renderer playerRenderer;

    public Material normalMaterial;
    public Material glowMaterial;


    [Header("Glow Settings")]
    public Color glowColor = Color.yellow; 


    private bool isJoyGlowActive = false;

    void Start()
    {
        StopAllParticles();
        SetEmotion(currentEmotion);
    }

    void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (GameInput.AngerPressed)
            SetEmotion(Emotion.Colere);

        if (GameInput.SadnessPressed)
            SetEmotion(Emotion.Tristesse);

        if (GameInput.JoyPressed)
            SetEmotion(Emotion.Joie);

        if (GameInput.StressPressed)
            SetEmotion(Emotion.Stress);
        if (isJoyGlowActive)
        {
            glowMaterial.SetColor("_EmissionColor", glowColor);
        }
    }


   

    void SetEmotion(Emotion emotion)
    {
        currentEmotion = emotion;

        StopAllParticles();
        SetPlayerNormal(); 

        switch (emotion)
        {
            case Emotion.Colere:
                fireParticles.Play();
                break;

            case Emotion.Tristesse:
                waterParticles.Play();
                break;

            case Emotion.Joie:
                lightParticles.Play();
                SetPlayerJoyGlow();

                break;

            case Emotion.Stress:
                glitchParticles.Play();
                break;

            case Emotion.None:
                // rien
                break;
        }

    }


    void StopAllParticles()
    {
        fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        waterParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        lightParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        glitchParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    void SetPlayerNormal()
    {
        playerRenderer.materials = new Material[]
        {
        normalMaterial
        };

        isJoyGlowActive = false;
    }

    void SetPlayerJoyGlow()
    {
      
        playerRenderer.materials = new Material[]
        {
        normalMaterial,
        glowMaterial
        };

        
        glowMaterial.SetColor("_EmissionColor", glowColor );

        
        isJoyGlowActive = true;
    }

}
