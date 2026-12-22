using UnityEngine;

/// <summary>Élément de la maison que l'on peut examiner, ou lit où se reposer.</summary>
public class HomeSpot : MonoBehaviour
{
    [Tooltip("Suite de l'invite : « Appuyer sur E pour ... »")]
    public string action;
    [TextArea] public string[] thoughts;
    public bool isBed;

    private int next;

    public void Use()
    {
        if (isBed)
        {
            HomeLife.Instance.Rest();
            return;
        }
        HomeLife.Instance.Think(thoughts[next]);
        next = (next + 1) % thoughts.Length;
    }
}
