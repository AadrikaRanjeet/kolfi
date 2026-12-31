using UnityEngine;

public class Bullattack : MonoBehaviour
{
    private enum State { Idle, Detecting, Chasing, Attacking }

    [Header("VFX")]
    [SerializeField] private GameObject attackVFX;
    [SerializeField] private Transform attackVFXPoint;   // place it as if the bull faces LEFT
    [SerializeField] private float attackCooldown = 1.5f;   // starts after the attack animation ends

    [Header("Bull")]
    public Animator anim;
    public Rigidbody2D rb;
    public SpriteRenderer sprite;
    public float walkSpeed;
    [SerializeField] private GameObject player;
    public float minimumDistance = 1.6f;   // attack range (horizontal)

    [Header("Detection")]
    [SerializeField] private float detectionRange = 7f;
    [SerializeField] private float loseRange = 8.5f;
    [SerializeField] private float heightTolerance = 2f;

    [Header("Clip lengths (seconds)")]
    [SerializeField] private float detectDuration = 0.72f;
    [SerializeField] private float attackDuration = 0.375f;

    private State state = State.Idle;
    private float stateEndTime;
    private float nextAttackTime;
    private bool impactDone;
    private GameObject activeVFX;
    private string currentAnim;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        PlayAnim("idle");
    }

    void Update()
    {
        if (player == null)
            player = GameObject.FindWithTag("Player");

        if (player == null)
        {
            if (state != State.Idle) EnterIdle();
            return;
        }

        Vector2 toPlayer = player.transform.position - transform.position;
        float distance = toPlayer.magnitude;

        if (state == State.Idle)
        {
            if (distance <= detectionRange)
            {
                Face(toPlayer.x);
                state = State.Detecting;
                stateEndTime = Time.time + detectDuration;
                PlayAnim("detect");
            }
            return;
        }

        if (distance > loseRange)
        {
            EnterIdle();
            return;
        }

        if ((state == State.Detecting || state == State.Attacking) && Time.time < stateEndTime)
            return;   // let the current animation finish

        Face(toPlayer.x);
        bool inReach = Mathf.Abs(toPlayer.x) <= minimumDistance;
        bool sameHeight = Mathf.Abs(toPlayer.y) <= heightTolerance;

        if (inReach && sameHeight && Time.time >= nextAttackTime)
        {
            state = State.Attacking;
            stateEndTime = Time.time + attackDuration;
            nextAttackTime = stateEndTime + attackCooldown;
            impactDone = false;
            PlayAnim("attack");
        }
        else
        {
            state = State.Chasing;
            PlayAnim(inReach ? "idle" : "walk");
        }
    }

    void FixedUpdate()
    {
        float x = 0f;
        if (state == State.Chasing && player != null)
        {
            float dx = player.transform.position.x - transform.position.x;
            if (Mathf.Abs(dx) > minimumDistance)
                x = Mathf.Sign(dx) * walkSpeed;
        }
        rb.velocity = new Vector2(x, rb.velocity.y);
    }

    // Called by the Animation Event on the impact frame of attack.anim
    public void OnAttackImpact()
    {
        if (state != State.Attacking || impactDone || attackVFX == null)
            return;

        impactDone = true;

        bool facingRight = sprite.flipX;
        Vector3 offset = attackVFXPoint != null ? attackVFXPoint.localPosition : Vector3.left * 0.5f;
        offset.x = Mathf.Abs(offset.x) * (facingRight ? 1f : -1f);

        if (activeVFX != null)
            Destroy(activeVFX);

        activeVFX = Instantiate(attackVFX, transform.TransformPoint(offset), Quaternion.identity);

        SpriteRenderer fire = activeVFX.GetComponent<SpriteRenderer>();
        if (fire != null)
            fire.flipX = facingRight;

        Animator fireAnim = activeVFX.GetComponent<Animator>();
        float life = fireAnim != null ? fireAnim.runtimeAnimatorController.animationClips[0].length : 2f;
        Destroy(activeVFX, life);
    }

    public void NotifyPlayerDetected(GameObject detectedPlayer)
    {
        player = detectedPlayer;
    }

    private void EnterIdle()
    {
        state = State.Idle;
        PlayAnim("idle");
    }

    private void Face(float dx)
    {
        if (Mathf.Abs(dx) > 0.05f)
            sprite.flipX = dx > 0f;   // the art faces left by default
    }

    private void PlayAnim(string stateName)
    {
        // Attacks always restart from frame 0; looping states are not restarted every frame
        if (stateName == currentAnim && stateName != "attack")
            return;

        currentAnim = stateName;
        anim.Play(stateName, 0, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position, new Vector3(minimumDistance * 2f, heightTolerance * 2f, 0f));
    }
}
