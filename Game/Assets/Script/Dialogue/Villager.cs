using UnityEngine;

/// <summary>Donne vie à un habitant : il se tourne vers le joueur et fait de temps en temps un geste bien à lui.</summary>
public class Villager : MonoBehaviour
{
    [Tooltip("Gestes propres à cet habitant, numérotés comme dans Villageois.controller")]
    public int[] gestures = { 1 };

    public Vector2 pause = new Vector2(5f, 12f);

    private const float NoticeDistance = 4.5f, TurnSpeed = 3f;
    private const int Greeting = 1;

    private static readonly int Gesture = Animator.StringToHash("Gesture"), Act = Animator.StringToHash("Act");

    private Animator animator;
    private Transform player;
    private Quaternion home;
    private float nextTime;
    private bool noticed;

    private void Start()
    {
        animator = GetComponent<Animator>();
        home = transform.rotation;
        nextTime = Time.time + Random.Range(1f, pause.y);
        var controller = FindAnyObjectByType<PlayerController>();
        if (controller != null)
            player = controller.transform;
    }

    private void Update()
    {
        Vector3 way = player != null ? player.position - transform.position : Vector3.zero;
        way.y = 0f;
        bool near = way != Vector3.zero && way.sqrMagnitude < NoticeDistance * NoticeDistance;
        transform.rotation = Quaternion.Slerp(transform.rotation, near ? Quaternion.LookRotation(way) : home, TurnSpeed * Time.deltaTime);

        if (near && !noticed)
            Play(Greeting);
        else if (Time.time >= nextTime)
            Play(near ? Greeting : gestures[Random.Range(0, gestures.Length)]);
        noticed = near;
    }

    private void Play(int gesture)
    {
        nextTime = Time.time + Random.Range(pause.x, pause.y);
        animator.SetInteger(Gesture, gesture);
        animator.SetTrigger(Act);
    }
}
