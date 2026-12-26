using UnityEngine;
using TMPro;

/// <summary>Un chiffre bondit de l'ennemi touché, retombe un peu et s'efface, sans jamais percer le plafond des salles.</summary>
public class DamageText : MonoBehaviour
{
    private const float Life = 0.75f, Rise = 0.55f, Size = 0.5f, Pop = 0.12f;

    // Au-delà de cette distance, le chiffre grandit pour rester lisible.
    private const float ReadingDistance = 7f;

    private TextMeshPro textMesh;
    private Camera view;
    private Vector3 start;
    private float side, timer;

    private void Awake()
    {
        textMesh = GetComponent<TextMeshPro>();
        view = Camera.main;
        start = transform.position;
        side = Random.Range(0.25f, 0.7f) * (Random.value < 0.5f ? -1f : 1f);
        LateUpdate();
    }

    private void LateUpdate()
    {
        timer += Time.deltaTime;
        float t = timer / Life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        float far = 1f;
        Vector3 right = Vector3.right;
        if (view != null)
        {
            transform.rotation = view.transform.rotation;
            right = view.transform.right;
            far = Mathf.Max(1f, Vector3.Distance(view.transform.position, start) / ReadingDistance);
        }
        // Un peu en avant de l'ennemi, pour que ni son corps ni un mur ne le coupe.
        Vector3 front = view != null ? (view.transform.position - start).normalized * 0.8f : Vector3.zero;
        transform.position = start + front + right * (side * t) + Vector3.up * (Rise * (1f - (1f - t * 1.4f) * (1f - t * 1.4f)));
        transform.localScale = Vector3.one * (Size * far * Mathf.Lerp(1.7f, 1f, timer / Pop));
        textMesh.alpha = Mathf.InverseLerp(1f, 0.65f, t);
    }

    public void SetDamageText(string damage) => textMesh.text = damage;
}
