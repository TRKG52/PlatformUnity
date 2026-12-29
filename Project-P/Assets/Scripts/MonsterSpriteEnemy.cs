using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class MonsterSpriteEnemy : MonoBehaviour
{
    public int maxHp = 60;
    public int currentHp = 60;
    public float moveSpeed = 2.8f;
    public float detectRange = 8f;
    public float attackRange = 1.3f;
    public int attackDamage = 15;
    public float attackCooldown = 1.4f;

    private Rigidbody2D rb;
    private Transform playerTarget;
    private SpriteRenderer spriteRenderer;
    private float cooldownTimer;
    private bool isDead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        var player = FindFirstObjectByType<PlayerSpriteController>();
        if (player != null) playerTarget = player.transform;
    }

    private void Update()
    {
        if (isDead || playerTarget == null) return;
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        float dx = playerTarget.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        int dir = dx >= 0f ? 1 : -1;

        transform.localScale = new Vector3(dir, 1f, 1f);

        if (dist <= attackRange)
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
            if (cooldownTimer <= 0f)
            {
                cooldownTimer = attackCooldown;
                var player = playerTarget.GetComponent<PlayerSpriteController>();
                if (player != null) player.TakeDamage(attackDamage, dir);
            }
        }
        else if (dist <= detectRange)
        {
            rb.linearVelocity = new Vector2(dir * moveSpeed, rb.linearVelocity.y);
        }
        else
        {
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }

    public void TakeDamage(int damage, int knockbackDir)
    {
        if (isDead) return;
        currentHp = Mathf.Max(0, currentHp - damage);
        rb.linearVelocity = new Vector2(knockbackDir * 4.5f, 3.5f);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = Color.white;
            Invoke(nameof(ResetColor), 0.12f);
        }

        if (currentHp <= 0)
        {
            isDead = true;
            GetComponent<Collider2D>().enabled = false;
            rb.simulated = false;
            transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            Destroy(gameObject, 1.5f);
        }
    }

    private void ResetColor()
    {
        if (spriteRenderer != null && !isDead)
            spriteRenderer.color = new Color(0.92f, 0.25f, 0.3f, 1f);
    }
}
