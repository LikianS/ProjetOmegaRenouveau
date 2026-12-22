using UnityEngine;

/// <summary>Suit le personnage d'une pièce à l'autre en gardant la vue de dessus.</summary>
public class HomeCamera : MonoBehaviour
{
    public Transform target;
    [Tooltip("Point de la maison visé par la caméra telle qu'elle est placée dans la scène")]
    public Vector3 focus = new Vector3(-3.76f, 0f, -3.4f);
    public Vector2 minimum = new Vector2(-3.76f, -3.4f);
    public Vector2 maximum = new Vector2(3.6f, 3f);

    private Vector3 offset;
    private Vector3 velocity;

    private void Start()
    {
        offset = transform.position - focus;
        transform.position = Goal();
    }

    private void LateUpdate() =>
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, 0.35f);

    private Vector3 Goal() => offset + new Vector3(
        Mathf.Clamp(target.position.x, minimum.x, maximum.x), focus.y,
        Mathf.Clamp(target.position.z, minimum.y, maximum.y));
}
