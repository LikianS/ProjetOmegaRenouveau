using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    /// <summary>Vraiment null quand il n'existe pas ou plus : « ?. » suffit alors à s'en passer.</summary>
    public static SoundManager Instance { get => instance != null ? instance : null; private set => instance = value; }
    private static SoundManager instance;

    // Créées ici, une par canal : une source empruntée à un objet de la scène disparaîtrait avec elle.
    public AudioSource ambientSource { get; private set; }
    public AudioSource musicSource { get; private set; }
    public AudioSource effectsSource { get; private set; }
    public AudioSource voiceSource { get; private set; }

    [Header("Player Sounds")]
    public AudioClip playerWalk;
    public AudioClip playerRun;
    public AudioClip playerAttack;
    public AudioClip playerParry;
    public AudioClip playerDash;
    public AudioClip playerHurt;
    public AudioClip playerDeath;
    public AudioClip playerDialogueLetter;

    [Header("Enemy Sounds")]
    public AudioClip enemyWalk;
    public AudioClip enemyRun;
    public AudioClip enemyAttackMelee;
    public AudioClip enemyAttackRanged;
    public AudioClip enemyHurt;
    public AudioClip enemyDeath;

    [Header("Ambiance")]
    public AudioClip villageAmbience;
    public AudioClip worldAmbience;
    public AudioClip dungeonAmbience;

    [Header("UI/Menu Sounds")]
    public AudioClip uiMove;
    public AudioClip uiClick;
    public AudioClip uiOpen;
    public AudioClip uiClose;

    [Header("Shop Sounds")]
    public AudioClip shopBuy;
    public AudioClip shopRefuse;

    [Header("Item Sounds")]
    public AudioClip itemPickup;

    public AudioClip dialogueSound;
    public AudioClip phoneRing;

    private const string MusicVolumeKey = "volume.music";
    private const string EffectsVolumeKey = "volume.effects";
    private const string VoiceVolumeKey = "volume.voice";

    public float MusicVolume { get; private set; } = 1f;
    public float EffectsVolume { get; private set; } = 1f;
    public float VoiceVolume { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            transform.SetParent(null); // DontDestroyOnLoad n'agit que sur un objet racine
            DontDestroyOnLoad(gameObject);

            ambientSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            effectsSource = gameObject.AddComponent<AudioSource>();
            voiceSource = gameObject.AddComponent<AudioSource>();

            SetMusicVolume(PlayerPrefs.GetFloat(MusicVolumeKey, 1f));
            SetEffectsVolume(PlayerPrefs.GetFloat(EffectsVolumeKey, 1f));
            SetVoiceVolume(PlayerPrefs.GetFloat(VoiceVolumeKey, 1f));
        }
        else
        {
            Destroy(gameObject);
        }
    }

    // --- Player ---
    public void PlayPlayerWalk() => PlayEffect(playerWalk);
    public void PlayPlayerRun() => PlayEffect(playerRun);
    public void PlayPlayerAttack() => PlayEffect(playerAttack);
    public void PlayPlayerParry() => PlayEffect(playerParry);
    public void PlayPlayerDash() => PlayEffect(playerDash);
    public void PlayPlayerHurt() => PlayEffect(playerHurt);
    public void PlayPlayerDeath() => PlayEffect(playerDeath);
    public void PlayPlayerDialogueLetter() => PlayEffect(playerDialogueLetter);

    // --- Enemy ---
    public void PlayEnemyWalk(Vector3 position) => PlayEffectAt(enemyWalk, position);
    public void PlayEnemyRun(Vector3 position) => PlayEffectAt(enemyRun, position);
    public void PlayEnemyAttackMelee(Vector3 position) => PlayEffectAt(enemyAttackMelee, position);
    public void PlayEnemyAttackRanged(Vector3 position) => PlayEffectAt(enemyAttackRanged, position);
    public void PlayEnemyHurt(Vector3 position) => PlayEffectAt(enemyHurt, position);
    public void PlayEnemyDeath(Vector3 position) => PlayEffectAt(enemyDeath, position);

    // --- Ambiance ---
    public void PlayVillageAmbience() => PlayAmbient(villageAmbience);
    public void PlayWorldAmbience() => PlayAmbient(worldAmbience);
    public void PlayDungeonAmbience() => PlayAmbient(dungeonAmbience);

    // --- UI/Menu ---
    public void PlayUIMove() => PlayEffect(uiMove);
    public void PlayUIClick() => PlayEffect(uiClick);
    public void PlayUIOpen() => PlayEffect(uiOpen);
    public void PlayUIClose() => PlayEffect(uiClose);

    // --- Shop ---
    public void PlayShopBuy() => PlayEffect(shopBuy);
    public void PlayShopRefuse() => PlayEffect(shopRefuse);

    // --- Item ---
    public void PlayItemPickup() => PlayEffect(itemPickup);

    // --- Effet générique ---
    public void PlayEffect(AudioClip clip)
    {
        if (clip != null && effectsSource != null)
            effectsSource.PlayOneShot(clip);
    }

    /// <summary>Effet d'autant plus faible qu'il est loin de la caméra, muet au-delà de 25 m.</summary>
    public void PlayEffectAt(AudioClip clip, Vector3 position)
    {
        Camera ears = Camera.main;
        float volume = ears == null ? 1f : 1f - Vector3.Distance(ears.transform.position, position) / 25f;
        if (clip != null && effectsSource != null && volume > 0f)
            effectsSource.PlayOneShot(clip, volume);
    }

    // --- Ambiance générique ---
    public void PlayAmbient(AudioClip clip)
    {
        if (ambientSource == null || clip == null)
            return;

        if (ambientSource.isPlaying && ambientSource.clip == clip)
            return;

        ambientSource.Stop();
        ambientSource.clip = clip;
        ambientSource.loop = true;
        ambientSource.Play();
    }
    public void StopAmbient()
    {
        if (ambientSource != null)
            ambientSource.Stop();
    }

    // --- Musique ---
    public void PlayMusic(AudioClip clip)
    {
        if (clip != null && musicSource != null)
        {
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    // --- Voix ---
    public void PlayVoice(AudioClip clip)
    {
        if (clip != null && voiceSource != null)
            voiceSource.PlayOneShot(clip);
    }

    // --- Réglages volumes (liés aux sliders) ---
    public void SetMusicVolume(float value)
    {
        MusicVolume = value;
        if (musicSource != null) musicSource.volume = value;
        if (ambientSource != null) ambientSource.volume = value;
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
    }
    public void SetEffectsVolume(float value)
    {
        EffectsVolume = value;
        if (effectsSource != null) effectsSource.volume = value;
        PlayerPrefs.SetFloat(EffectsVolumeKey, value);
    }
    public void SetVoiceVolume(float value)
    {
        VoiceVolume = value;
        if (voiceSource != null) voiceSource.volume = value;
        PlayerPrefs.SetFloat(VoiceVolumeKey, value);
    }
    public void PlayDialogueSound()
    {
        PlayEffect(dialogueSound);
    }
}
