using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// La famille du joueur, la vraie, appelle pendant qu'il est au Refuge. Il faut rentrer pour décrocher.
/// Un appel manqué ne se rejoue pas : il n'en reste qu'un message.
/// </summary>
[RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
public class FamilyCall : MonoBehaviour
{
    public class Call
    {
        /// <summary>« maman », pour écrire « répondre à maman ».</summary>
        public string who;
        public string[] words;
        public string voicemail;
    }

    public static readonly Call[] Calls =
    {
        new Call
        {
            who = "maman",
            words = new[] { "« Allô ? C'est maman. Je ne veux rien. Je voulais juste entendre ta voix. »", "« Ça va. Enfin... Un peu mieux, je crois. »", "« Alors ça me va aussi. »" },
            voicemail = "« C'est maman. Rien de grave. Je pensais à toi, c'est tout. »"
        },
        new Call
        {
            who = "ma sœur",
            words = new[] { "« Tu te souviens, quand on jouait aux chevaliers dans le salon ? Tu voulais toujours défendre le village. »", "« Tu voulais toujours être le dragon. »", "« J'étais un très bon dragon. »" },
            voicemail = "« C'est ta sœur. J'ai retrouvé un truc de quand on était petits. Je te raconterai. »"
        },
        new Call
        {
            who = "maman",
            words = new[] { "« J'ai fait de la soupe. Beaucoup trop, comme d'habitude. »", "« Tu m'en gardes ? »", "« Il y a toujours une assiette pour toi. »" },
            voicemail = "« C'est maman. J'avais fait de la soupe. J'en ai mis au congélateur. »"
        },
        new Call
        {
            who = "ma sœur",
            words = new[] { "« Je suis en bas de chez toi. Je ne monte pas, promis. Regarde par la fenêtre. »", "« ... C'est toi, le manteau rouge ? »", "« C'est moi. Coucou. »" },
            voicemail = "« J'étais en bas de chez toi. J'ai fait signe, au cas où. Une autre fois. »"
        },
        new Call
        {
            who = "maman",
            words = new[] { "« Dimanche, on déjeune tous ensemble. Tu n'es pas obligé de répondre maintenant. »", "« Je vais essayer. Pour de vrai. »", "« Ta chaise est là. Elle a toujours été là. »" },
            voicemail = "« C'est maman. On déjeune dimanche. Ta chaise est là, si jamais. »"
        }
    };

    /// <summary>Temps de jeu loin de la maison avant le premier appel, puis entre deux appels.</summary>
    public const float FirstDelay = 300f, Delay = 600f;

    /// <summary>Temps pour rentrer, et temps minimal laissé une fois à la maison.</summary>
    public const float RingTime = 75f, HomeTime = 30f;

    private const float OpeningTime = 9f;

    public static FamilyCall Instance { get; private set; }

    /// <summary>Secondes avant que le téléphone se taise, 0 s'il ne sonne pas.</summary>
    public float Left { get; private set; }

    /// <summary>Le tout premier appel, dans la chambre : il n'arrive pas encore à répondre.</summary>
    public bool IsOpening { get; private set; }

    public static bool Ringing => Instance != null && Instance.Left > 0f;

    /// <summary>Celui ou celle qui appelle, null si le téléphone se tait.</summary>
    public static string Caller => Ringing ? Instance.IsOpening ? "maman" : Calls[GameProgress.Data.callsReceived].who : null;

    private AudioSource source;
    private AudioLowPassFilter wall;
    private bool atHome;

    private void Awake()
    {
        Instance = this;
        source = GetComponent<AudioSource>();
        source.loop = true;
        source.playOnAwake = false;
        wall = GetComponent<AudioLowPassFilter>();
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single)
            return;
        atHome = scene.name == WayHome.Scene;
        if (atHome && Ringing)
            Left = Mathf.Max(Left, HomeTime);
    }

    private void Update()
    {
        UpdateSound();
        if (Time.timeScale == 0f || SceneManager.GetSceneByName("MenuScene").isLoaded)
            return;

        if (Ringing)
        {
            Left -= Time.deltaTime;
            if (Left <= 0f)
                Miss();
            return;
        }
        if (atHome || !CanCall)
            return;
        ProgressData data = GameProgress.Data;
        data.awaySinceCall += Time.deltaTime;
        if (data.awaySinceCall >= (data.callsReceived == 0 ? FirstDelay : Delay))
            Ring();
    }

    /// <summary>Personne n'appelle en pleine nuit, ni pendant la vague finale.</summary>
    private static bool CanCall => GameProgress.Data.callsReceived < Calls.Length && Story.Welcomed && FinalWave.Running == null
        && GameClock.Now.Hour >= 8 && GameClock.Now.Hour < 23;

    public void Ring()
    {
        IsOpening = false;
        GameProgress.Data.awaySinceCall = 0f;
        Left = RingTime;
    }

    public void RingForOpening()
    {
        IsOpening = true;
        Left = OpeningTime;
    }

    /// <summary>Décroche : renvoie ce qui se dit.</summary>
    public string[] Answer()
    {
        string[] words = Calls[GameProgress.Data.callsReceived].words;
        Left = 0f;
        GameProgress.Data.callsReceived++;
        GameProgress.Data.callsAnswered++;
        Mind.Change(Mind.Call);
        return words;
    }

    private void Miss()
    {
        Left = 0f;
        if (IsOpening)
        {
            IsOpening = false;
            return;
        }
        Call missed = Calls[GameProgress.Data.callsReceived++];
        GameProgress.Data.voicemail = $"Un message, de {missed.who} : {missed.voicemail}";
        if (HomeLife.Instance != null)
            HomeLife.Instance.HearVoicemail();
        else if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification("Le téléphone s'est tu");
    }

    /// <summary>Net à la maison ; au Refuge, étouffé, et plus faible à mesure que le joueur s'y perd.</summary>
    private void UpdateSound()
    {
        SoundManager sound = SoundManager.Instance;
        if (!Ringing || Time.timeScale == 0f || sound == null || sound.phoneRing == null)
        {
            if (source.isPlaying)
                source.Stop();
            return;
        }
        source.volume = sound.EffectsVolume * (atHome ? 0.5f : 0.4f - 0.08f * Mind.Blur);
        wall.cutoffFrequency = atHome ? 12000f : 1400f;
        if (!source.isPlaying)
        {
            source.clip = sound.phoneRing;
            source.Play();
        }
    }
}
