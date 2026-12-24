using System.Collections;
using UnityEngine;

/// <summary>Grille qui s'ouvre quand tous les cristaux de la salle ont été trouvés.</summary>
public class CrystalGate : RoomGoal
{
    public Transform gate;
    public Crystal[] crystals;

    private int found;

    public override string Objective => $"Trouve les cristaux : {found} sur {crystals.Length}";

    public void Collect(Crystal crystal)
    {
        found++;
        SoundManager.Instance?.PlayItemPickup();
        Effects.Burst(crystal.transform.position, crystal.color, 2f);
        Destroy(crystal.gameObject);
        if (found < crystals.Length)
            return;
        Complete();
        StartCoroutine(Open());
    }

    private IEnumerator Open()
    {
        const float duration = 2f, height = 3.3f;
        Vector3 closed = gate.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            gate.position = closed + Vector3.down * height * Mathf.SmoothStep(0f, 1f, t);
            yield return null;
        }
        gate.gameObject.SetActive(false);
    }
}
