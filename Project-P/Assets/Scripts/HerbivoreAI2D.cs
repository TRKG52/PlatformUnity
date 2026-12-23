using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
public class HerbivoreAI2D : MonoBehaviour
{
    public enum AIState
    {
        Wander,
        Flee,
        ChaseAndAttack,
        Fly
    }

    [Header("Species Profile (Override in Prefab Variants)")]
    [SerializeField] private string speciesName = "초식동물(원본)";
    [SerializeField] private BiomeType spawnBiome = BiomeType.초원;
    [SerializeField] private float maxHealth = 50f;
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float detectRadius = 5f;
    [SerializeField] private float safeRadius = 8f;
    [SerializeField] private int scoreValue = 100;

    [Header("Wander Settings")]
    [SerializeField] private float wanderSpeedRatio = 0.35f;
    [SerializeField] private float wanderChangeInterval = 2f;

    [Header("Combat Settings (Optional)")]
    [SerializeField] private bool canAttack = false;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackDamage = 10f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float chaseSpeedMultiplier = 1.15f;

    [Header("Flight Settings (Optional)")]
    [SerializeField] private bool canFly = false;
    [SerializeField] private float flySpeedMultiplier = 1.4f;
    [SerializeField] private float flyDuration = 3.5f;
    [SerializeField] private float flyCooldown = 5f;
    [SerializeField] private float flyHoverAmplitude = 0.4f;
    [SerializeField] private float flyHoverFrequency = 6f;

    public BiomeType SpawnBiome => spawnBiome;
    public string SpeciesName => speciesName;

    private Rigidbody2D rb;
    private Collider2D col;
    private Transform playerTransform;
    private float currentHealth;
    private AIState currentState = AIState.Wander;

    private Vector2 wanderDirection;
    private float wanderTimer;

    private float nextAttackTime;
    private bool isFlying;
    private float flyTimer;
    private float nextFlyAvailableTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        currentHealth = maxHealth;
    }

    private void Start()
    {
        FindPlayer();
        PickNewWanderDirection();
    }

    private void FindPlayer()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerTransform = playerObj.transform;
        }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            FindPlayer();
        }

        UpdateFlightState();
        UpdateAIState();

        if (currentState == AIState.Wander)
        {
            wanderTimer -= Time.deltaTime;
            if (wanderTimer <= 0f)
            {
                PickNewWanderDirection();
            }
        }
    }

    private void UpdateFlightState()
    {
        if (!canFly) return;

        if (isFlying)
        {
            flyTimer -= Time.deltaTime;
            if (flyTimer <= 0f)
            {
                StopFlying();
            }
        }
    }

    private void StartFlying()
    {
        if (!canFly || isFlying || Time.time < nextFlyAvailableTime) return;

        isFlying = true;
        flyTimer = flyDuration;
        if (col != null) col.isTrigger = true;
        transform.localScale *= 1.15f;
    }

    private void StopFlying()
    {
        if (!isFlying) return;

        isFlying = false;
        nextFlyAvailableTime = Time.time + flyCooldown;
        if (col != null) col.isTrigger = false;
        transform.localScale /= 1.15f;
    }

    private void UpdateAIState()
    {
        if (playerTransform == null)
        {
            currentState = AIState.Wander;
            return;
        }

        float distance = Vector2.Distance(rb.position, playerTransform.position);

        if (distance <= detectRadius)
        {
            if (canFly && !isFlying && Time.time >= nextFlyAvailableTime)
            {
                StartFlying();
            }

            if (canAttack)
            {
                currentState = AIState.ChaseAndAttack;
            }
            else
            {
                currentState = isFlying ? AIState.Fly : AIState.Flee;
            }
        }
        else if (distance >= safeRadius)
        {
            currentState = AIState.Wander;
            if (wanderTimer <= 0f)
            {
                PickNewWanderDirection();
            }
        }
    }

    private void FixedUpdate()
    {
        Vector2 velocity = Vector2.zero;
        float speedMult = isFlying ? flySpeedMultiplier : 1f;

        switch (currentState)
        {
            case AIState.Wander:
                velocity = wanderDirection * (moveSpeed * wanderSpeedRatio);
                break;

            case AIState.Flee:
            case AIState.Fly:
                if (playerTransform != null)
                {
                    Vector2 fleeDir = (rb.position - (Vector2)playerTransform.position).normalized;
                    velocity = fleeDir * (moveSpeed * speedMult);

                    if (isFlying)
                    {
                        Vector2 perp = new Vector2(-fleeDir.y, fleeDir.x);
                        velocity += perp * Mathf.Sin(Time.time * flyHoverFrequency) * flyHoverAmplitude * moveSpeed;
                    }
                }
                break;

            case AIState.ChaseAndAttack:
                if (playerTransform != null)
                {
                    float distance = Vector2.Distance(rb.position, playerTransform.position);
                    Vector2 toPlayer = ((Vector2)playerTransform.position - rb.position).normalized;

                    if (distance > attackRange)
                    {
                        velocity = toPlayer * (moveSpeed * chaseSpeedMultiplier * speedMult);
                    }
                    else
                    {
                        velocity = Vector2.zero;
                        TryAttackPlayer();
                    }
                }
                break;
        }

        rb.linearVelocity = velocity;

        if (velocity.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void TryAttackPlayer()
    {
        if (Time.time < nextAttackTime || playerTransform == null) return;

        nextAttackTime = Time.time + attackCooldown;
        playerTransform.SendMessage("TakeDamage", attackDamage, SendMessageOptions.DontRequireReceiver);
        Debug.Log($"[공격] {speciesName}이(가) 플레이어에게 {attackDamage} 피해를 입혔습니다!");
    }

    private void PickNewWanderDirection()
    {
        wanderTimer = wanderChangeInterval;
        wanderDirection = Random.value > 0.3f ? Random.insideUnitCircle.normalized : Vector2.zero;
    }

    public void TakeDamage(float amount)
    {
        currentHealth -= amount;

        if (canFly && !isFlying && Time.time >= nextFlyAvailableTime)
        {
            StartFlying();
        }

        currentState = canAttack ? AIState.ChaseAndAttack : (isFlying ? AIState.Fly : AIState.Flee);

        if (currentHealth <= 0f)
        {
            Debug.Log($"[사냥 성공] {speciesName} 처치! (+{scoreValue}점)");
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectRadius);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, safeRadius);

        if (canAttack)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
