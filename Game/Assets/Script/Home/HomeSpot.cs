using UnityEngine;

/// <summary>Élément de la maison que l'on peut examiner, ou lit où se reposer.</summary>
public class HomeSpot : MonoBehaviour
{
    [Tooltip("Suite de l'invite : « Appuyer sur E pour ... »")]
    public string action;
    [TextArea] public string[] thoughts;
    public bool isBed;
    [Tooltip("Porte d'entrée : elle ne s'ouvre qu'une fois la vague finale repoussée")]
    public bool isFrontDoor;
    public bool isPhone;

    [Tooltip("Pas à franchir dans la vraie vie pour que ces pensées changent, 0 si elles ne changent jamais")]
    public int changesAtStep;
    [TextArea] public string[] thoughtsAfter;

    private int next;

    /// <summary>Ce que l'invite propose en ce moment.</summary>
    public string Action => isPhone && FamilyCall.Ringing ? $"répondre à {FamilyCall.Caller}" : action;

    public void Use()
    {
        if (isPhone && FamilyCall.Ringing)
        {
            HomeLife.Instance.TakeCall();
            return;
        }
        if (isBed)
        {
            HomeLife.Instance.Rest();
            return;
        }
        if (isFrontDoor && GameProgress.Data.waveWon)
        {
            HomeLife.Instance.GoOutside();
            return;
        }
        string[] current = changesAtStep > 0 && GameProgress.Data.stepsTaken >= changesAtStep ? thoughtsAfter : thoughts;
        HomeLife.Instance.Think(current[next % current.Length]);
        next++;
    }
}
