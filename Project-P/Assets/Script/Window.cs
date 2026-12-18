using UnityEngine;

public class Window : MonoBehaviour
{
    [Header("Window (Triangle) - 물고기 눈/아가미처럼 앞뒤로 쫑긋거림")]
    public float lookForwardOffset = 0.08f;
    public float wiggleAngle = 12f;
    public float pulseScale = 0.06f;

    private Car car;
    private Vector3 initialLocalPos;
    private Vector3 initialLocalScale;
    private Quaternion initialLocalRot;

    void Start()
    {
        car = GetComponentInParent<Car>();
        initialLocalPos = transform.localPosition;
        initialLocalScale = transform.localScale;
        initialLocalRot = transform.localRotation;
    }

    void Update()
    {
        float t = car != null ? car.swimTime : Time.time * 4f;
        float input = car != null ? Mathf.Abs(car.currentMoveInput) : 0f;

        // 이동할 때 창문(물고기 머리/눈 역할)이 앞으로 살짝 쏠리며 생동감 부여
        float forwardShift = Mathf.Lerp(0f, lookForwardOffset, input);
        float bobY = Mathf.Cos(t - 0.3f) * 0.03f;
        transform.localPosition = Vector3.Lerp(
            transform.localPosition,
            initialLocalPos + new Vector3(forwardShift, bobY, 0f),
            Time.deltaTime * 8f
        );

        // 아가미가 뻐끔거리듯 살짝씩 크기 변화 및 회전
        float pulse = 1f + Mathf.Sin(t * 1.5f) * pulseScale;
        transform.localScale = initialLocalScale * pulse;

        float angleZ = Mathf.Sin(t - 0.3f) * wiggleAngle * Mathf.Lerp(0.4f, 1.2f, input);
        transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, angleZ);
    }
}
