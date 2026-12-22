using System.Collections;
using UnityEngine;

/// <summary>Dalle gravée d'une rune, qui s'illumine.</summary>
public class RunePlate : MonoBehaviour
{
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    public RuneSequence puzzle;
    public Renderer surface;
    public Light glow;
    public Color color = Color.cyan;

    private Coroutine routine;

    private void Awake() => Paint(0.15f);

    public void Light(float duration)
    {
        if (routine != null)
            StopCoroutine(routine);
        routine = StartCoroutine(LightRoutine(duration));
    }

    private IEnumerator LightRoutine(float duration)
    {
        Paint(3f);
        yield return new WaitForSeconds(duration);
        Paint(0.15f);
        routine = null;
    }

    private void Paint(float strength)
    {
        var block = new MaterialPropertyBlock();
        block.SetColor(EmissionColor, color * strength);
        surface.SetPropertyBlock(block);
        glow.intensity = strength * 1.5f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
            puzzle.Step(this);
    }
}
