using UnityEngine;

/// <summary>Repère rouge affiché au-dessus de l'ennemi verrouillé.</summary>
public class LockMarker : MonoBehaviour
{
    private Transform target;

    public static LockMarker Create() => Instantiate(Resources.Load<LockMarker>("LockMarker"));

    public void Follow(Transform newTarget)
    {
        target = newTarget;
        gameObject.SetActive(target != null);
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (target == null)
            return;
        transform.position = target.position + Vector3.up * (2.4f + 0.1f * Mathf.Sin(Time.time * 4f));
        transform.rotation = Quaternion.Euler(0f, Time.time * 120f, 0f);
    }
}
