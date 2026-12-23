using UnityEngine;

/// <summary>Objet de l'autre monde : le héros le remarque en s'en approchant. Une ombre, elle, se dissipe.</summary>
public class Intruder : MonoBehaviour
{
    [TextArea] public string thought;
    public float distance = 3f;
    [Tooltip("Disparaît quand on s'en approche, jusqu'à la prochaine fois")]
    public bool isShadow;

    private const float FadeTime = 1.2f;

    private Transform hero;
    private Renderer[] parts;
    private bool noticed;
    private float fade = 1f;

    public bool Noticed => noticed;

    private void Start()
    {
        hero = FindHero();
        parts = GetComponentsInChildren<Renderer>();
    }

    private static Transform FindHero()
    {
        var fighter = FindAnyObjectByType<PlayerController>();
        if (fighter != null)
            return fighter.transform;
        var walker = FindAnyObjectByType<DualAnimPlayerController>();
        return walker != null ? walker.transform : null;
    }

    private void Update()
    {
        if (hero == null)
            return;
        if (!noticed)
        {
            Vector3 way = transform.position - hero.position;
            way.y = 0f;
            if (way.magnitude > distance || FinalWave.Running != null)
                return;
            noticed = true;
            Say(thought);
        }
        if (!isShadow || fade <= 0f)
            return;

        fade -= Time.deltaTime / FadeTime;
        foreach (Renderer part in parts)
        {
            Color color = part.material.color;
            color.a = Mathf.Min(color.a, Mathf.Max(0f, fade));
            part.material.color = color;
            part.enabled = fade > 0f;
        }
    }

    /// <summary>Une pensée : dans la bulle de la maison, ou en annonce au Refuge.</summary>
    public static void Say(string text)
    {
        if (HomeLife.Instance != null)
            HomeLife.Instance.Think(text);
        else if (QuestManager.Instance != null)
            QuestManager.Instance.ShowQuestNotification(text);
    }
}
