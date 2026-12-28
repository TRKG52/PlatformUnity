using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class TopDownPlayerController : MonoBehaviour
{
    [Header("이동 설정")]
    [Tooltip("플레이어 이동 속도")]
    public float moveSpeed = 6f;

    [Header("좌우 반전 (선택)")]
    [Tooltip("체크하면 A/D 이동 방향에 따라 캐릭터 스프라이트가 좌우 반전됩니다.")]
    public bool flipSpriteByDirection = true;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private Vector2 moveInput;
    private InputAction moveAction;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        // 탑뷰 게임용 물리 설정 강제 적용 (중력 0, 회전 고정)
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        // 별도 Input Action 에셋 없이 바로 동작하도록 내장 WASD + 화살표 바인딩 구성
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");
    }

    void OnEnable()
    {
        moveAction?.Enable();
    }

    void OnDisable()
    {
        moveAction?.Disable();
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();

        // 대각선 이동 시 속도가 빨라지지 않도록 정규화
        if (moveInput.sqrMagnitude > 1f)
        {
            moveInput.Normalize();
        }

        if (flipSpriteByDirection && spriteRenderer != null && Mathf.Abs(moveInput.x) > 0.01f)
        {
            spriteRenderer.flipX = moveInput.x < 0f;
        }
    }

    void FixedUpdate()
    {
        rb.linearVelocity = moveInput * moveSpeed;
    }
}
