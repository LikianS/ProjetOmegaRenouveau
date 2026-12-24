using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Objectif propre à une salle. La salle ne se termine pas tant qu'il en reste un à accomplir.</summary>
public abstract class RoomGoal : MonoBehaviour
{
    private static readonly List<RoomGoal> goals = new List<RoomGoal>();

    [Tooltip("Récompense révélée quand l'objectif est accompli")]
    public GameObject reward;

    public bool IsDone { get; private set; }

    /// <summary>Ce que le joueur doit faire maintenant.</summary>
    public abstract string Objective { get; }

    /// <summary>Premier objectif restant de la salle, ou null.</summary>
    public static RoomGoal Current => goals.FirstOrDefault(g => !g.IsDone);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetGoals() => goals.Clear();

    protected virtual void OnEnable() => goals.Add(this);
    protected virtual void OnDisable() => goals.Remove(this);

    protected void Complete()
    {
        if (IsDone)
            return;
        IsDone = true;
        if (reward == null)
            return;
        reward.SetActive(true);
        Effects.Burst(reward.transform.position + Vector3.up * 0.5f, Effects.Gold, 2f, 50);
        SoundManager.Instance?.PlayDialogueSound();
    }
}
