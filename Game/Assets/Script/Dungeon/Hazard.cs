using UnityEngine;

/// <summary>Piège mobile : pics qui sortent du sol ou lame qui va et vient. Blesse au contact.</summary>
[RequireComponent(typeof(Collider))]
public class Hazard : MonoBehaviour
{
    private const float HitDelay = 1f;

    [Tooltip("Déplacement entre la position de repos et la position dangereuse")]
    public Vector3 travel = Vector3.up;
    public float period = 3f;
    [Range(0f, 1f)] public float phase;
    [Tooltip("Pics : attend au repos, prévient, puis sort d'un coup. Sinon, va-et-vient continu.")]
    public bool snaps;
    public float spin;
    public int damage = 12;

    private Vector3 rest;
    private float readyTime;
    private bool dangerous;

    private void Awake() => rest = transform.localPosition;

    private void Update()
    {
        float t = Mathf.Repeat(Time.time / period + phase, 1f);
        float reach = snaps ? SnapReach(t) : 0.5f - 0.5f * Mathf.Cos(t * 2f * Mathf.PI);
        dangerous = !snaps || reach > 0.5f;
        transform.localPosition = rest + travel * reach;
        if (spin != 0f)
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
    }

    /// <summary>Moitié du temps au repos, un frémissement d'avertissement, puis les pics sortis.</summary>
    private static float SnapReach(float t)
    {
        if (t < 0.45f)
            return 0f;
        if (t < 0.6f)
            return 0.15f;
        if (t < 0.63f)
            return Mathf.Lerp(0.15f, 1f, (t - 0.6f) / 0.03f);
        return t < 0.92f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.92f) / 0.08f);
    }

    private void OnTriggerStay(Collider other)
    {
        if (!dangerous || Time.time < readyTime || !other.CompareTag("Player"))
            return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.IsDashing)
            return;
        readyTime = Time.time + HitDelay;
        player.TakeDamage(damage);
    }
}
