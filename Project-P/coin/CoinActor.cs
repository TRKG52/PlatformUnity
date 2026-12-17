using UnityEngine;

public class CoinActor : MonoBehaviour
{
    [Header("크기 애니메이션 (작아졌다 커졌다)")]
    public float pulseSpeed = 4f;
    public float pulseAmount = 0.2f;

    [Header("회전 애니메이션 (혼자서 회전)")]
    public float rotateSpeed = 120f;

    private Vector3 initialScale;

    void Start()
    {
        initialScale = transform.localScale;
    }

    void Update()
    {
        // 크기가 작아졌다 커졌다 반복
        float scaleFactor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        transform.localScale = initialScale * scaleFactor;

        // Z축 기준으로 회전 (3D처럼 Y축 회전 효과를 원하면 Vector3.up으로 변경 가능)
        transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
    }
}
