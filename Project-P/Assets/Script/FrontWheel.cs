using UnityEngine;

public class FrontWheel : MonoBehaviour
{
    [Header("FrontWheel (Circle) - 가슴지느러미처럼 균형을 잡으며 노를 저음")]
    public float finStrokeX = 0.1f;
    public float finStrokeY = 0.08f;
    public float finRotAngle = 25f;
    public float phaseDelay = 0.6f;

    private Car car;
    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    void Start()
    {
        car = GetComponentInParent<Car>();
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;
    }

    void Update()
    {
        float t = car != null ? car.swimTime : Time.time * 4f;
        float input = car != null ? Mathf.Abs(car.currentMoveInput) : 0f;
        float intensity = Mathf.Lerp(0.5f, 1.4f, input);

        // 바퀴 대신 가슴지느러미처럼 물을 뒤로 밀어내는 타원 궤적(노 젓기) 움직임
        float strokeX = Mathf.Cos(t - phaseDelay) * finStrokeX * intensity;
        float strokeY = Mathf.Sin(t - phaseDelay) * finStrokeY * intensity;
        float angleZ = Mathf.Sin(t - phaseDelay) * finRotAngle * intensity;

        transform.localPosition = initialLocalPos + new Vector3(strokeX, strokeY, 0f);
        transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, angleZ);
    }
}
