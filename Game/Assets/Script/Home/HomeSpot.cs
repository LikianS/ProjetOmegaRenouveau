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

    [Tooltip("Pas à franchir dans la vraie vie pour que ces pensées changent, 0 si elles ne changent jamais")]
    public int changesAtStep;
    [TextArea] public string[] thoughtsAfter;

    private int next;

    public void Use()
    {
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
