using UnityEngine;

public class Teleporter : MonoBehaviour
{
    public string sceneName; // Nom de la scène cible à charger
    [Tooltip("Nom du lieu montré au joueur")]
    public string destination = "le Refuge";
}
