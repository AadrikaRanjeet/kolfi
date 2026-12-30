using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullattack : MonoBehaviour
{
    [Header("VFX")]
    [SerializeField] private GameObject attackVFX;
    [SerializeField] private Transform attackVFXPoint;
    [SerializeField] private float attackCooldown = 1.5f;
    [SerializeField] private float attackDelay = 0.3f;

    [Header("Bull")]
    public Animator anim;
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public float walkSpeed;
    [SerializeField] private GameObject player;
    public float minimumDistance;

    private bool playerDetected;
    private bool isAttacking;
    private float attackReadyTime;
    private float distance;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        if (player == null)
        {
            player = GameObject.FindWithTag("Player");
        }
    }

    void Update()
    {
        if (!playerDetected)
            return;

        if (player == null)
            player = GameObject.FindWithTag("Player");

        if (player == null)
            return;

        distance = Vector2.Distance(
            transform.position,
            player.transform.position
        );

        if (distance > minimumDistance)
        {
            // Move towards player
            if (player.transform.position.x < transform.position.x)
            {
                sprite.flipX = false;
            }
            else
            {
                sprite.flipX = true;
            }

            transform.position = Vector2.MoveTowards(
                transform.position,
                player.transform.position,
                walkSpeed * Time.deltaTime
            );
        }

        if (!isAttacking && Time.time >= attackReadyTime)
        {
            StartCoroutine(PerformAttack());
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            NotifyPlayerDetected(other.gameObject);
        }
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerDetected = false;
        }
    }

    public void NotifyPlayerDetected(GameObject detectedPlayer)
    {
        playerDetected = true;
        if (player == null)
        {
            player = detectedPlayer;
        }

        attackReadyTime = Time.time + attackDelay;

        if (anim != null)
        {
            anim.SetTrigger("detect");
        }
    }

    IEnumerator PerformAttack()
    {
        isAttacking = true;

        // Play attack animation
        if (anim != null)
        {
            anim.SetTrigger("attack");
        }

        // Spawn attack VFX
        SpawnAttackVFX();

        yield return new WaitForSeconds(attackCooldown);

        isAttacking = false;
    }

    void SpawnAttackVFX()
    {
        if (attackVFX == null)
            return;

        Transform vfxPoint = attackVFXPoint != null
            ? attackVFXPoint
            : transform;

        GameObject effect = Instantiate(
            attackVFX,
            vfxPoint.position,
            vfxPoint.rotation
        );

        Destroy(effect, 2f);
    }
}
