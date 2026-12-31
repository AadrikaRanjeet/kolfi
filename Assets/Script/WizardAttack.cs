using UnityEngine;

public class WizardAttack : MonoBehaviour
{
    private enum State { Ready, Ranged, Melee }

    [Header("Ranges")]
    [SerializeField] private float detectionRange = 10f;
    [SerializeField] private float rangedAttackRange = 9f;
    [SerializeField] private float meleeAttackRange = 2.5f;

    [Header("Ranged attack")]
    [SerializeField] private EnemyProjectile rangedPrefab;
    [SerializeField] private Transform rangedSpawnPoint;   // place it as if the wizard faces RIGHT
    [SerializeField] private int rangedDamage = 20;
    [SerializeField] private float rangedSpeed = 8f;
    [SerializeField] private float rangedCooldown = 2.5f;

    [Header("Melee attack")]
    [SerializeField] private EnemyProjectile meleePrefab;
    [SerializeField] private Transform meleeSpawnPoint;    // place it as if the wizard faces RIGHT
    [SerializeField] private int meleeDamage = 8;
    [SerializeField] private float meleeSpeed = 6f;
    [SerializeField] private float meleeCooldown = 1.5f;

    [Header("Clip lengths (seconds)")]
    [SerializeField] private float rangedDuration = 0.667f;
    [SerializeField] private float meleeDuration = 0.583f;

    private Animator anim;
    private SpriteRenderer sprite;
    private GameObject player;
    private State state = State.Ready;
    private float attackEndTime;
    private float nextRangedTime;
    private float nextMeleeTime;
    private bool hasFired;

    void Awake()
    {
        anim = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
    }

    void OnValidate()
    {
        rangedAttackRange = Mathf.Min(rangedAttackRange, detectionRange);
        meleeAttackRange = Mathf.Min(meleeAttackRange, rangedAttackRange - 0.5f);
        meleeDamage = Mathf.Min(meleeDamage, rangedDamage - 1);
    }

    void Start()
    {
        anim.Play("idle", 0, 0f);
    }

    void Update()
    {
        if (player == null || !player.activeInHierarchy)
            player = GameObject.FindWithTag("Player");

        float distance = player != null
            ? Vector2.Distance(transform.position, player.transform.position)
            : float.MaxValue;

        if (distance > detectionRange)
        {
            if (state != State.Ready) EndAttack();
            return;
        }

        if (state != State.Ready)
        {
            // Melee has priority: drop a ranged cast that has not fired yet
            bool switchToMelee = state == State.Ranged && !hasFired
                && distance <= meleeAttackRange && Time.time >= nextMeleeTime;

            if (!switchToMelee)
            {
                if (Time.time >= attackEndTime) EndAttack();
                return;
            }
        }

        sprite.flipX = player.transform.position.x < transform.position.x;   // art faces right

        if (distance <= meleeAttackRange)
        {
            if (Time.time >= nextMeleeTime)
            {
                nextMeleeTime = Time.time + meleeDuration + meleeCooldown;
                BeginAttack(State.Melee, "Meleeattack", meleeDuration);
            }
        }
        else if (distance <= rangedAttackRange && Time.time >= nextRangedTime)
        {
            nextRangedTime = Time.time + rangedDuration + rangedCooldown;
            BeginAttack(State.Ranged, "rangedattack", rangedDuration);
        }
    }

    // Animation Event on the release frame of rangedattack.anim
    public void FireRanged()
    {
        if (state != State.Ranged) return;
        Fire(rangedPrefab, rangedSpawnPoint, rangedSpeed, rangedDamage, 0f);
    }

    // Animation Event on the strike frame of Meleeattack.anim
    public void FireMelee()
    {
        if (state != State.Melee) return;
        // Short life so the melee burst stays close to the wizard
        Fire(meleePrefab, meleeSpawnPoint, meleeSpeed, meleeDamage, (meleeAttackRange + 0.5f) / meleeSpeed);
    }

    private void Fire(EnemyProjectile prefab, Transform point, float speed, int damage, float life)
    {
        if (hasFired || player == null || prefab == null) return;
        hasFired = true;

        Vector3 offset = point != null ? point.localPosition : Vector3.zero;
        offset.x = Mathf.Abs(offset.x) * (sprite.flipX ? -1f : 1f);
        Vector3 origin = transform.TransformPoint(offset);

        Collider2D body = player.GetComponent<Collider2D>();
        Vector3 target = body != null ? body.bounds.center : player.transform.position;

        EnemyProjectile shot = Instantiate(prefab, origin, Quaternion.identity);
        shot.Launch(target - origin, speed, damage, transform, life);
    }

    private void BeginAttack(State attack, string animation, float duration)
    {
        state = attack;
        hasFired = false;
        attackEndTime = Time.time + duration;
        anim.Play(animation, 0, 0f);
    }

    private void EndAttack()
    {
        state = State.Ready;
        anim.Play("idle", 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, rangedAttackRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, meleeAttackRange);
    }
}
