using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    [SerializeField] private LayerMask terrainLayers;
    [SerializeField] private float lifetime = 5f;

    private Rigidbody2D rb;
    private Vector2 previousPosition;
    private int damage;
    private bool hasHit;

    public void Launch(Vector2 direction, float speed, int hitDamage, Transform owner, float maxLife = 0f)
    {
        rb = GetComponent<Rigidbody2D>();
        damage = hitDamage;
        direction.Normalize();
        rb.velocity = direction * speed;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        GetComponent<SpriteRenderer>().flipY = direction.x < 0f;

        previousPosition = transform.position;
        Destroy(gameObject, maxLife > 0f ? maxLife : lifetime);

        // Don't let a shot start on the far side of a wall
        if (owner != null && Physics2D.Linecast(owner.position, transform.position, terrainLayers))
            Impact();
    }

    void FixedUpdate()
    {
        if (hasHit || rb == null)
            return;

        // Catches thin walls that a fast shot could skip over
        if (Physics2D.Linecast(previousPosition, rb.position, terrainLayers))
            Impact();

        previousPosition = rb.position;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Sensor triggers (detection zones, player sub-zones) are not hits
        if (hasHit || other.isTrigger)
            return;

        // Enemies, including the one that fired it, are never damaged
        if (other.GetComponentInParent<EnemyHealth>() != null)
            return;

        if (other.CompareTag("Player"))
        {
            PlayerHealth health = other.GetComponent<PlayerHealth>();
            if (health != null)
            {
                Animator playerAnim = other.GetComponent<Animator>();
                if (playerAnim != null)
                    playerAnim.SetTrigger("damage");
                health.TakeDamage(damage);
            }
        }

        Impact();
    }

    private void Impact()
    {
        hasHit = true;
        Destroy(gameObject);
    }
}
