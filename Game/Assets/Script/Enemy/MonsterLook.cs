using UnityEngine;

/// <summary>
/// L'apparence d'un monstre : chaque terre a la sienne, à l'image de son émotion.
/// Les modèles partagent le même squelette d'animation, on ne change donc que le maillage.
/// </summary>
public class MonsterLook : MonoBehaviour
{
    public SkinnedMeshRenderer body;

    [Header("Un modèle par émotion")]
    public Mesh lost;
    public Mesh anger, sadness, joy, stress;

    [Header("Un gardien par émotion")]
    [Tooltip("Laisser vide pour garder l'apparence de la terre.")]
    public Mesh guardian;
    public Mesh guardianSadness, guardianJoy, guardianStress;

    private bool crowned;

    private void Awake()
    {
        // Dans un donjon, l'émotion de la salle ; ailleurs, celui qui fait apparaître le monstre la donne.
        Story.Land land = Story.LandOfRoom(gameObject.scene.name);
        if (land != null)
            Wear(land.emotion);
    }

    /// <summary>Donne à un ennemi l'apparence d'une émotion, s'il en a une.</summary>
    public static void Dress(GameObject enemy, Emotion emotion)
    {
        if (enemy.TryGetComponent(out MonsterLook look))
            look.Wear(emotion);
    }

    /// <summary>Donne à un ennemi l'apparence du gardien d'une émotion.</summary>
    public static void Crown(GameObject enemy, Emotion emotion)
    {
        if (!enemy.TryGetComponent(out MonsterLook look) || look.GuardianOf(emotion) == null)
            return;
        look.body.sharedMesh = look.GuardianOf(emotion);
        look.body.updateWhenOffscreen = true; // sa coiffe dépasse les limites du monstre ordinaire
        look.crowned = true;
    }

    /// <summary>Donne à cet ennemi le corps d'une espèce, qu'il garde partout.</summary>
    public void Become(Mesh model)
    {
        body.sharedMesh = model;
        body.updateWhenOffscreen = true;
        crowned = true;
    }

    public Mesh GuardianOf(Emotion emotion) => emotion switch
    {
        Emotion.Tristesse => guardianSadness,
        Emotion.Joie => guardianJoy,
        Emotion.Stress => guardianStress,
        _ => guardian
    };

    public Mesh Of(Emotion emotion) => emotion switch
    {
        Emotion.Colere => anger,
        Emotion.Tristesse => sadness,
        Emotion.Joie => joy,
        Emotion.Stress => stress,
        _ => lost
    };

    private void Wear(Emotion emotion)
    {
        if (!crowned)
            body.sharedMesh = Of(emotion);
    }
}
