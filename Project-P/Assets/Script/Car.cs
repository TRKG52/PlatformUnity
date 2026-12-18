using UnityEngine;
using UnityEngine.InputSystem;

public class Car : MonoBehaviour
{
    [Header("Fish-Like Movement Settings")]
    [Tooltip("기본 헤엄 속도")]
    public float swimSpeed = 5f;

    [Tooltip("위아래로 출렁이는 웨이브 높이")]
    public float waveAmplitude = 0.35f;

    [Tooltip("위아래로 출렁이는 웨이브 속도")]
    public float waveFrequency = 4f;

    [Tooltip("진행 방향에 따른 몸체 기울기 각도")]
    public float pitchAngle = 15f;

    [Tooltip("좌우 방향 전환 시 회전 속도")]
    public float flipSpeed = 10f;

    [Tooltip("자동으로 X축 양의 방향으로 헤엄칠지 여부")]
    public bool autoSwimRight = false;

    [Header("Car Parts (자동 탐색 또는 직접 연결)")]
    public Top topPart;
    public Bottom bottomPart;
    public Window windowPart;
    public BackWheel backWheelPart;
    public FrontWheel frontWheelPart;

    [HideInInspector] public float currentMoveInput;
    [HideInInspector] public float swimTime;

    private InputActionAsset inputAsset;
    private InputAction moveAction;
    private Rigidbody2D rb;
    private float baseY;
    private float facingDirection = 1f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        baseY = transform.position.y;

        // 자식 오브젝트에서 각 부품 클래스 자동 탐색
        if (topPart == null) topPart = GetComponentInChildren<Top>();
        if (bottomPart == null) bottomPart = GetComponentInChildren<Bottom>();
        if (windowPart == null) windowPart = GetComponentInChildren<Window>();
        if (backWheelPart == null) backWheelPart = GetComponentInChildren<BackWheel>();
        if (frontWheelPart == null) frontWheelPart = GetComponentInChildren<FrontWheel>();

        // 뉴 인풋 시스템 자동 생성 및 바인딩
        inputAsset = ScriptableObject.CreateInstance<InputActionAsset>();
        var actionMap = inputAsset.AddActionMap("FishCarControls");

        moveAction = actionMap.AddAction("Move", InputActionType.Value);
        moveAction.expectedControlType = "Axis";

        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");

        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");

        moveAction.AddBinding("<Gamepad>/leftStick/x");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Gamepad>/dpad/left")
            .With("Positive", "<Gamepad>/dpad/right");
    }

    void OnEnable()
    {
        if (inputAsset != null) inputAsset.Enable();
    }

    void OnDisable()
    {
        if (inputAsset != null) inputAsset.Disable();
    }

    void OnDestroy()
    {
        if (inputAsset != null) Destroy(inputAsset);
    }

    void Update()
    {
        if (autoSwimRight)
        {
            currentMoveInput = 1f;
        }
        else if (moveAction != null)
        {
            currentMoveInput = moveAction.ReadValue<float>();
        }

        // 움직일 때는 빠르게 헤엄치고, 멈춰 있을 때는 물에 둥둥 떠 있는 리듬 유지
        float speedMultiplier = Mathf.Abs(currentMoveInput) > 0.01f ? 1.8f : 0.6f;
        swimTime += Time.deltaTime * waveFrequency * speedMultiplier;

        // 이동 방향에 맞춰 자동차(물고기) 좌우 반전 부드럽게 처리
        if (currentMoveInput > 0.05f) facingDirection = 1f;
        else if (currentMoveInput < -0.05f) facingDirection = -1f;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Lerp(scale.x, Mathf.Abs(scale.x) * facingDirection, Time.deltaTime * flipSpeed);
        transform.localScale = scale;

        // 헤엄치는 곡선에 맞춰 고개를 위아래로 까딱이는 피치 회전
        float waveDerivative = Mathf.Cos(swimTime);
        float targetAngle = waveDerivative * pitchAngle * (Mathf.Abs(currentMoveInput) > 0.01f ? 1f : 0.3f) * facingDirection;
        transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, targetAngle), Time.deltaTime * 8f);
    }

    void FixedUpdate()
    {
        float targetXSpeed = currentMoveInput * swimSpeed;
        float targetY = baseY + Mathf.Sin(swimTime) * waveAmplitude;

        if (rb != null)
        {
            // Rigidbody2D가 있을 경우 중력 영향을 끄고 물속처럼 유영
            rb.gravityScale = 0f;
            float yVelocity = (targetY - rb.position.y) / Time.fixedDeltaTime;
            rb.linearVelocity = new Vector2(targetXSpeed, yVelocity);
        }
        else
        {
            Vector3 pos = transform.position;
            pos.x += targetXSpeed * Time.fixedDeltaTime;
            pos.y = targetY;
            transform.position = pos;
        }
    }
}
