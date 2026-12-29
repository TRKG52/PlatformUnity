using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class PlayerSpriteController : MonoBehaviour
{
    [Header("New Input System Asset")]
    public InputActionAsset inputActions;

    [Header("Locomotion & Combat")]
    public float walkSpeed = 4.5f;
    public float runSpeed = 8.0f;
    public float jumpForce = 11.5f;
    public float blendDampTime = 0.1f;

    [Header("Stats")]
    public int maxHp = 100;
    public int currentHp = 100;
    public int attackDamage = 30;
    public float attackRange = 1.6f;

    [Header("References")]
    public Animator animator;
    public LayerMask groundLayer;
    public LayerMask enemyLayer;

    private Rigidbody2D rb;
    private InputAction moveAction;
    private InputAction runAction;
    private InputAction jumpAction;
    private InputAction attackAction;
    private InputAction restartAction;

    private float moveInput;
    private bool isRunning;
    private bool isGrounded;
    private bool isDead;
    private int facingDir = 1;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int AttackHash = Animator.StringToHash("Attack");
    private static readonly int HitHash = Animator.StringToHash("Hit");
    private static readonly int DeathHash = Animator.StringToHash("Death");

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        if (animator == null) animator = GetComponent<Animator>();

        SetupNewInputSystem();
    }

    private void SetupNewInputSystem()
    {
        if (inputActions != null)
        {
            var map = inputActions.FindActionMap("Gameplay", true);
            moveAction = map.FindAction("Move", true);
            runAction = map.FindAction("Run", true);
            jumpAction = map.FindAction("Jump", true);
            attackAction = map.FindAction("Attack", true);
            restartAction = map.FindAction("Restart", true);
        }
        else
        {
            moveAction = new InputAction("Move", InputActionType.Value);
            moveAction.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/a")
                .With("Positive", "<Keyboard>/d");
            runAction = new InputAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
            jumpAction = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            attackAction = new InputAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        }
    }

    private void OnEnable()
    {
        moveAction.Enable();
        runAction.Enable();
        jumpAction.Enable();
        attackAction.Enable();
        restartAction.Enable();

        jumpAction.performed += OnJumpPerformed;
        attackAction.performed += OnAttackPerformed;
        restartAction.performed += OnRestartPerformed;
    }

    private void OnDisable()
    {
        jumpAction.performed -= OnJumpPerformed;
        attackAction.performed -= OnAttackPerformed;
        restartAction.performed -= OnRestartPerformed;

        moveAction.Disable();
        runAction.Disable();
        jumpAction.Disable();
        attackAction.Disable();
        restartAction.Disable();
    }

    private void OnJumpPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead || !isGrounded) return;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead) return;
        animator.SetTrigger(AttackHash);
        PerformMeleeHit();
    }

    private void OnRestartPerformed(InputAction.CallbackContext ctx)
    {
        if (isDead)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void Update()
    {
        if (isDead) return;

        isGrounded = Physics2D.Raycast(transform.position, Vector2.down, 1.15f, groundLayer);
        moveInput = moveAction.ReadValue<float>();
        isRunning = runAction.IsPressed();

        if (Mathf.Abs(moveInput) > 0.05f)
        {
            facingDir = moveInput > 0f ? 1 : -1;
            transform.localScale = new Vector3(facingDir, 1f, 1f);
        }

        float targetBlendSpeed = 0f;
        if (Mathf.Abs(moveInput) > 0.05f)
        {
            targetBlendSpeed = isRunning ? 1.0f : 0.5f;
        }

        animator.SetFloat(SpeedHash, targetBlendSpeed, blendDampTime, Time.deltaTime);
    }

    private void FixedUpdate()
    {
        if (isDead)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            return;
        }

        float currentMoveSpeed = isRunning ? runSpeed : walkSpeed;
        rb.linearVelocity = new Vector2(moveInput * currentMoveSpeed, rb.linearVelocity.y);
    }

    private void PerformMeleeHit()
    {
        Vector2 origin = (Vector2)transform.position + new Vector2(facingDir * (attackRange * 0.6f), 0f);
        Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackRange * 0.65f, enemyLayer);
        foreach (var hit in hits)
        {
            var monster = hit.GetComponent<MonsterSpriteEnemy>();
            if (monster != null)
            {
                monster.TakeDamage(attackDamage, facingDir);
            }
        }
    }

    public void TakeDamage(int damage, int knockbackDir)
    {
        if (isDead) return;

        currentHp = Mathf.Max(0, currentHp - damage);
        rb.linearVelocity = new Vector2(knockbackDir * 4.5f, 3f);

        if (currentHp <= 0)
        {
            isDead = true;
            animator.SetTrigger(DeathHash);
        }
        else
        {
            animator.SetTrigger(HitHash);
        }
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(15, 15, 430, 105), "Unity 6 New Input System | 2D Sprite Locomotion + AvatarMask");
        GUI.Label(new Rect(25, 40, 410, 22), $"HP: {currentHp} / {maxHp}  |  UpperBody Attack Mask Active (Move while Attacking!)");
        GUI.Label(new Rect(25, 62, 410, 22), "Move: A/D or Arrows | Run: LeftShift | Jump: Space | Attack: LeftClick / J");
        if (isDead)
        {
            GUI.Label(new Rect(25, 84, 410, 22), "[DEFEATED] Press R (New Input System) to Restart");
        }
    }
}
