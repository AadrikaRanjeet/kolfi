
using UnityEngine;

public class arrow : MonoBehaviour
{
    public float speed = 10f;
    public Rigidbody2D rb;
    public int damage;
    private bool hasHit;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    public void SetDirection(Vector2 direction)
    {
        rb.velocity = direction.normalized * speed;

        // Rotate projectile towards shooting direction
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!hasHit && other.CompareTag("enemy"))
        {
            EnemyHealth health = other.GetComponentInParent<EnemyHealth>();

            if (health != null)
                health.TakeDamage(damage);

            hasHit = true;
            Destroy(gameObject);
        }
    }
}
