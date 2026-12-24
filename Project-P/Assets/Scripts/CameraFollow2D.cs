using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(4.5f, 1.5f, -10f);
    public float smoothSpeed = 8f;

    [Header("속도 비례 줌아웃 (Speed Juice)")]
    public float minOrthoSize = 6.5f;
    public float maxOrthoSize = 11.5f;
    public float zoomLerpSpeed = 3f;

    private Camera cam;
    private AirplaneController targetCtrl;
    private float shakeTimer = 0f;
    private float shakeIntensity = 0f;

    void Start()
    {
        cam = GetComponent<Camera>();
        // 인스펙터 직렬화로 (0,0,0)이 되어있을 경우 기본값 보정
        if (offset.z == 0f) offset = new Vector3(4.5f, 1.5f, -10f);
        if (smoothSpeed <= 0f) smoothSpeed = 8f;
        if (minOrthoSize <= 0f) minOrthoSize = 6.5f;
        if (maxOrthoSize <= 0f) maxOrthoSize = 11.5f;
        if (zoomLerpSpeed <= 0f) zoomLerpSpeed = 3f;
    }

    public void TriggerShake(float duration, float intensity)
    {
        shakeTimer = Mathf.Max(shakeTimer, duration);
        shakeIntensity = Mathf.Max(shakeIntensity, intensity);
    }

    void LateUpdate()
    {
        // target이 비어있으면 Player 태그로 자동 복구
        if (target == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) target = player.transform;
            else return;
        }

        if (targetCtrl == null || targetCtrl.transform != target)
        {
            targetCtrl = target.GetComponent<AirplaneController>();
        }

        // 1. 속도 비례 카메라 줌아웃 및 전방 시야 확장
        float speedRatio = 0f;
        if (targetCtrl != null && targetCtrl.specData != null && targetCtrl.specData.maxSpeed > 0f)
        {
            speedRatio = Mathf.Clamp01(targetCtrl.state.currentSpeed / targetCtrl.specData.maxSpeed);
        }

        if (cam != null && cam.orthographic)
        {
            float targetSize = Mathf.Lerp(minOrthoSize, maxOrthoSize, speedRatio);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, targetSize, Time.deltaTime * zoomLerpSpeed);
        }

        Vector3 dynamicOffset = offset + new Vector3(speedRatio * 3.5f, 0f, 0f);
        dynamicOffset.z = -10f; // 2D 카메라 Z축 고정

        Vector3 desiredPosition = target.position + dynamicOffset;
        desiredPosition.y = Mathf.Max(desiredPosition.y, 0.5f);

        Vector3 smoothedPos = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        // 2. 화면 흔들림(Camera Shake) 적용
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            Vector2 shakeOffset = Random.insideUnitCircle * shakeIntensity;
            smoothedPos += new Vector3(shakeOffset.x, shakeOffset.y, 0f);
        }

        transform.position = smoothedPos;
    }
}
