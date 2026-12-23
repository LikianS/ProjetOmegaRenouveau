using UnityEngine;

/// <summary>Élément d'interface qui n'apparaît que le temps d'être utile, puis s'efface.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class Reveal : MonoBehaviour
{
    private CanvasGroup group;
    private float until;

    public bool Shown => Time.unscaledTime < until;

    public static Reveal On(GameObject target)
    {
        var reveal = target.AddComponent<Reveal>();
        reveal.group = target.GetComponent<CanvasGroup>();
        reveal.group.alpha = 0f;
        reveal.group.blocksRaycasts = false;
        return reveal;
    }

    public void Show(float seconds) => until = Mathf.Max(until, Time.unscaledTime + seconds);

    private void Update() => group.alpha = Mathf.MoveTowards(group.alpha, Shown ? 1f : 0f, Time.unscaledDeltaTime * (Shown ? 6f : 1.5f));
}
