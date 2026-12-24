using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class AirplaneController : MonoBehaviour
{
    [Header("데이터 연결 (SO)")]
    public AirplaneSpecData specData;
    public PilotData pilotData;

    [Header("조종석 위치")]
    public Transform cockpitPoint;

    [Header("연료 및 급강하 물리 설정")]
    public float baseMaxFuel = 100f;
    public float fuelBurnRate = 9.5f;         // 초당 연료 소모량 (Space 홀드 시)
    public float diveAccelBonus = 16f;        // 급강하(기수 하향) 시 중력 가속 보너스
    public float climbDragPenalty = 7f;       // 급상승(기수 상향) 시 속도 저항

    [Header("실시간 상태 (확인용)")]
    public AirplaneState state = new AirplaneState();

    private Rigidbody2D rb;
    private TrailRenderer wingTrail;
    private InputAction accelerateAction;
    private InputAction pitchAction;
    private float startY;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        if (specData == null)
        {
            specData = ScriptableObject.CreateInstance<AirplaneSpecData>();
        }

        rb.gravityScale = specData.gravityScale;
        startY = transform.position.y;

        int initialHealth = (pilotData != null) ? pilotData.maxHealth : 2;
        state.Reset(initialHealth, baseMaxFuel);

        SetupWingTrail();

        // New Input System 내장 InputAction 설정
        accelerateAction = new InputAction("Accelerate", binding: "<Keyboard>/space");
        accelerateAction.Enable();

        pitchAction = new InputAction("Pitch");
        pitchAction.AddCompositeBinding("1DAxis")
            .With("Positive", "<Keyboard>/upArrow")
            .With("Negative", "<Keyboard>/downArrow");
        pitchAction.Enable();
    }

    private void SetupWingTrail()
    {
        wingTrail = GetComponent<TrailRenderer>();
        if (wingTrail == null)
        {
            wingTrail = gameObject.AddComponent<TrailRenderer>();
        }
        wingTrail.time = 0.65f;
        wingTrail.startWidth = 0.22f;
        wingTrail.endWidth = 0.0f;
        wingTrail.material = new Material(Shader.Find("Sprites/Default"));
        wingTrail.startColor = new Color(1f, 1f, 1f, 0.75f);
        wingTrail.endColor = new Color(1f, 1f, 1f, 0f);
        wingTrail.sortingOrder = 0;
        wingTrail.emitting = false;
    }

    public void AttachPilot(GameObject pilotPrefab)
    {
        if (pilotPrefab == null) return;

        Transform parentTarget = cockpitPoint != null ? cockpitPoint : transform;
        GameObject pilotObj = Instantiate(pilotPrefab, parentTarget);
        pilotObj.transform.localPosition = Vector3.zero;
        pilotObj.transform.localRotation = Quaternion.identity;

        PilotController pCtrl = pilotObj.GetComponent<PilotController>();
        if (pCtrl != null && pCtrl.pilotData != null)
        {
            pilotData = pCtrl.pilotData;
            state.currentHealth = pilotData.maxHealth;
        }
    }

    public void TriggerNearMiss()
    {
        state.nearMissCombo++;
        state.boostTimer = 1.6f; // 1.6초 순간 부스터 발동
        state.currentFuel = Mathf.Min(state.maxFuel, state.currentFuel + 8f); // 연료 소량 보너스

        int bonusScore = 250 * state.nearMissCombo;
        GameManager.Instance?.NotifyNearMiss(bonusScore, state.nearMissCombo);

        CameraFollow2D camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : null;
        camFollow?.TriggerShake(0.15f, 0.18f);
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isGameEnded)
        {
            rb.linearVelocity = Vector2.zero;
            if (wingTrail != null) wingTrail.emitting = false;
            return;
        }

        bool wantsAccelerate = accelerateAction.IsPressed();
        float pitchInput = pitchAction.ReadValue<float>();

        float accelMult = (pilotData != null) ? pilotData.accelMultiplier : 1f;
        float pitchMult = (pilotData != null) ? pilotData.pitchMultiplier : 1f;

        // 1. 기수 각도 계산 (-50도 ~ +50도)
        float currentZ = transform.eulerAngles.z;
        if (currentZ > 180f) currentZ -= 360f;

        // 비행 중이거나 활공 중일 때 방향키로 기수 각도 제어 가능
        if (state.isFlying || state.currentAltitude > 0.3f)
        {
            float rotationAmount = pitchInput * (specData.pitchSpeed * pitchMult) * Time.deltaTime;
            currentZ = Mathf.Clamp(currentZ + rotationAmount, -50f, 50f);
            transform.rotation = Quaternion.Euler(0f, 0f, currentZ);
        }
        else
        {
            float smoothZ = Mathf.Lerp(currentZ, 0f, Time.deltaTime * 5f);
            transform.rotation = Quaternion.Euler(0f, 0f, smoothZ);
        }

        // 2. 연료 소모 및 엔진 추력 계산
        bool hasFuel = state.currentFuel > 0f;
        bool isThrusting = wantsAccelerate && hasFuel;

        if (isThrusting)
        {
            state.currentFuel = Mathf.Max(0f, state.currentFuel - fuelBurnRate * Time.deltaTime);
            state.currentSpeed += (specData.acceleration * accelMult) * Time.deltaTime;
        }
        else
        {
            // 엔진 미작동(활공 또는 연료 고갈) 시 자연 감속
            float drag = hasFuel ? specData.deceleration : specData.deceleration * 0.65f;
            state.currentSpeed -= drag * Time.deltaTime;
        }

        // 3. 위치 에너지 <-> 운동 에너지 (급강하 가속 & 급상승 저항)
        // sin(각도): 기수가 아래(-)면 가속, 위(+)면 감속
        float pitchRad = currentZ * Mathf.Deg2Rad;
        float sinPitch = Mathf.Sin(pitchRad);
        if (state.isFlying || state.currentAltitude > 0.3f)
        {
            if (sinPitch < 0f)
            {
                // 급강하 시 연료 소모 없이 가속!
                state.currentSpeed += (-sinPitch) * diveAccelBonus * Time.deltaTime;
            }
            else
            {
                // 급상승 시 속도 소모
                state.currentSpeed -= sinPitch * climbDragPenalty * Time.deltaTime;
            }
        }

        // 4. 부스터(Near Miss) 적용
        float effectiveMaxSpeed = specData.maxSpeed;
        if (state.boostTimer > 0f)
        {
            state.boostTimer -= Time.deltaTime;
            effectiveMaxSpeed = specData.maxSpeed * 1.35f;
            state.currentSpeed = Mathf.Lerp(state.currentSpeed, effectiveMaxSpeed, Time.deltaTime * 6f);
        }

        state.currentSpeed = Mathf.Clamp(state.currentSpeed, 0f, effectiveMaxSpeed);
        state.isFlying = state.currentSpeed >= (specData.takeoffSpeed * 0.85f);
        state.currentAltitude = Mathf.Max(0f, transform.position.y - startY);

        // 5. 비행운(Trail) 연출 업데이트
        if (wingTrail != null)
        {
            wingTrail.emitting = state.isFlying && state.currentSpeed >= specData.takeoffSpeed;
            wingTrail.startColor = (state.boostTimer > 0f)
                ? new Color(0.2f, 0.95f, 1f, 0.95f)
                : new Color(1f, 1f, 1f, 0.65f);
        }

        // 6. 물리 이동 및 양력/활공 처리
        Vector2 velocity = transform.right * state.currentSpeed;
        if (!state.isFlying && state.currentAltitude <= 0.1f)
        {
            // 활주로 주행 중
            velocity.y = rb.linearVelocity.y;
        }
        else if (state.isFlying)
        {
            // 충분한 속도 확보 시 양력이 중력을 상쇄
            float liftRatio = Mathf.Clamp01((state.currentSpeed - specData.takeoffSpeed * 0.85f) / (specData.maxSpeed - specData.takeoffSpeed * 0.85f));
            velocity.y += (specData.liftForce * liftRatio) * Time.deltaTime;
        }
        else
        {
            // 연료 고갈 등으로 속도가 떨어졌을 때의 활공 하강
            velocity.y -= (specData.gravityScale * 4.5f) * Time.deltaTime;
        }

        rb.linearVelocity = velocity;

        // 7. 추락 및 목표 거리 판정
        if (transform.position.y < -6f)
        {
            GameManager.Instance?.TriggerGameOver(state.currentFuel <= 0f
                ? "연료가 고갈되어 바다로 추락했습니다! 코인을 먹어 연료를 보충하세요."
                : "활주로 및 저고도를 이탈하여 추락했습니다!");
        }
        else if (transform.position.x > 135f && transform.position.y <= -1.35f)
        {
            // 활주로(X=130) 이후 구간에서 해수면(Y=-1.35)에 닿으면 추락
            GameManager.Instance?.TriggerGameOver("해수면에 추락했습니다! 하강 후 기수를 들어 올려 활공하세요.");
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.CheckProgress(transform.position.x);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (GameManager.Instance == null || GameManager.Instance.isGameEnded) return;

        SkyProp prop = other.GetComponent<SkyProp>();
        if (prop == null) return;

        CameraFollow2D camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : null;

        if (prop.propType == SkyProp.PropType.Coin)
        {
            float scoreMult = (pilotData != null) ? pilotData.scoreMultiplier : 1f;
            int earned = Mathf.RoundToInt(prop.value * scoreMult);
            state.currentFuel = Mathf.Min(state.maxFuel, state.currentFuel + prop.fuelRestoreAmount);
            GameManager.Instance.AddScore(earned);
            Destroy(other.gameObject);
        }
        else if (prop.propType == SkyProp.PropType.StormCloud)
        {
            state.currentSpeed *= 0.55f;
            state.nearMissCombo = 0;
            camFollow?.TriggerShake(0.35f, 0.35f);
            Destroy(other.gameObject);
        }
        else if (prop.propType == SkyProp.PropType.HazardBlimp)
        {
            state.currentHealth--;
            state.nearMissCombo = 0;
            camFollow?.TriggerShake(0.45f, 0.55f);
            Destroy(other.gameObject);

            if (state.currentHealth <= 0)
            {
                GameManager.Instance.TriggerGameOver("장애물과 충돌하여 기체가 파손되었습니다!");
            }
        }
    }

    private void OnDestroy()
    {
        accelerateAction?.Disable();
        pitchAction?.Disable();
    }
}
