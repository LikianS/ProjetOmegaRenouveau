using UnityEngine;

/// <summary>Cristal flottant, ramassé en passant dessus.</summary>
public class Crystal : MonoBehaviour
{
    public CrystalGate gate;
    public Color color = Color.cyan;

    private Vector3 home;
    private bool taken;

    private void Awake() => home = transform.position;

    private void Update()
    {
        transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2f) * 0.15f;
        transform.Rotate(0f, 60f * Time.deltaTime, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (taken || !other.CompareTag("Player"))
            return;
        taken = true;
        gate.Collect(this);
    }
}
