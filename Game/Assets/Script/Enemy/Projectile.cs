using UnityEngine;

/// <summary>Tir en cloche. Il s'écrase contre le décor et ne blesse le héros qu'une fois.</summary>
public class Projectile : MonoBehaviour
{
    private const float Life = 6f;

    public float speed = 10f;
    public int damage = 10;
    public float gravity = -9.8f;

    private Vector3 velocity;
    private bool isInitialized;
    private bool hasHit;

    private void Start() => Destroy(gameObject, Life);

    public void Initialize(Vector3 target, float launchSpeed)
    {
        Vector3 way = target - transform.position, flat = new Vector3(way.x, 0f, way.z);
        // Tout contre le héros, le temps de vol serait nul.
        float time = Mathf.Max(0.1f, flat.magnitude / launchSpeed);
        velocity = flat / time + Vector3.up * ((way.y - 0.5f * gravity * time * time) / time);
        isInitialized = true;
    }

    private void Update()
    {
        if (!isInitialized)
            return;
        velocity += Vector3.up * gravity * Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (velocity.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(velocity);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit)
            return;
        var player = other.CompareTag("Player") ? other.GetComponentInParent<PlayerController>() : null;
        if (player == null)
        {
            // Les zones invisibles et les autres ennemis ne l'arrêtent pas.
            if (!isInitialized || other.isTrigger || other.CompareTag("Player") || other.GetComponentInParent<EnemyBody>() != null)
                return;
            Effects.Burst(transform.position, Effects.Steel, 0.5f, 8);
        }
        hasHit = true;
        if (player != null)
            player.TakeDamage(damage);
        Destroy(gameObject);
    }
}
