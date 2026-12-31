using UnityEngine;

public class SnailRangedAttack : MonoBehaviour
{
    private enum State { Idle, Attacking, Cooldown }

    [Header("Detection")]
    [SerializeField] private float detectionRange = 8f;
    [SerializeField] private float loseRange = 9f;

    [Header("Attack")]
    [SerializeField] private EnemyProjectile acidPrefab;
    [SerializeField] private Transform spawnPoint;          // place it as if the snail faces LEFT
    [SerializeField] private float projectileSpeed = 7f;
    [SerializeField] private int acidDamage = 10;
    [SerializeField] private float attackCooldown = 2f;     // starts after the attack animation ends
    [SerializeField] private float attackDuration = 0.667f; // length of attack.anim

    private Animator anim;
    private SpriteRenderer sprite;
    private GameObject player;
    private State state;
    private float stateEndTime;
    private bool hasThrown;

    void Awake()
    {
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        EnterIdle();
    }

    void Update()
    {
        if (player == null || !player.activeInHierarchy)
            player = GameObject.FindWithTag("Player");

        if (player == null)
        {
            if (state != State.Idle) EnterIdle();
            return;
        }

        float distance = Vector2.Distance(transform.position, player.transform.position);
        float range = state == State.Idle ? detectionRange : loseRange;

        if (distance > range)
        {
            if (state != State.Idle) EnterIdle();
            return;
        }

        if (state == State.Attacking)
        {
            if (Time.time >= stateEndTime)
            {
                state = State.Cooldown;
                stateEndTime = Time.time + attackCooldown;
                anim.Play("idle", 0, 0f);
            }
            return;
        }

        Face();

        if (state == State.Idle || Time.time >= stateEndTime)
        {
            state = State.Attacking;
            stateEndTime = Time.time + attackDuration;
            hasThrown = false;
            anim.Play("attack", 0, 0f);
        }
    }

    // Called by the Animation Event on the release frame of attack.anim
    public void ThrowAcid()
    {
        if (state != State.Attacking || hasThrown || player == null || acidPrefab == null)
            return;

        hasThrown = true;

        Vector3 offset = spawnPoint != null ? spawnPoint.localPosition : Vector3.zero;
        offset.x = Mathf.Abs(offset.x) * (sprite.flipX ? 1f : -1f);
        Vector3 origin = transform.TransformPoint(offset);

        Collider2D body = player.GetComponent<Collider2D>();
        Vector3 target = body != null ? body.bounds.center : player.transform.position;

        EnemyProjectile acid = Instantiate(acidPrefab, origin, Quaternion.identity);
        acid.Launch(target - origin, projectileSpeed, acidDamage, transform);
    }

    private void EnterIdle()
    {
        state = State.Idle;
        anim.Play("idle", 0, 0f);
    }

    private void Face()
    {
        sprite.flipX = player.transform.position.x > transform.position.x;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}
