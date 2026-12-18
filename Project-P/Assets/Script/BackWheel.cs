using UnityEngine;

public class BackWheel : MonoBehaviour
{
    [Header("BackWheel (Circle) - 꼬리지느러미처럼 힘차게 파닥거림")]
    public float tailSwingX = 0.14f;
    public float tailSwingY = 0.12f;
    public float tailRotAngle = 35f;
    public float phaseDelay = 1.2f;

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
        float intensity = Mathf.Lerp(0.4f, 1.6f, input);

        // 바퀴처럼 구르지 않고 꼬리지느러미처럼 몸통 박자에 한 박자 늦게 위아래/앞뒤로 파닥임
        float wave = Mathf.Sin(t - phaseDelay);
        float cosWave = Mathf.Cos(t - phaseDelay);

        float offsetX = -Mathf.Abs(wave) * tailSwingX * intensity;
        float offsetY = wave * tailSwingY * intensity;
        float angleZ = cosWave * tailRotAngle * intensity;

        transform.localPosition = initialLocalPos + new Vector3(offsetX, offsetY, 0f);
        transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, angleZ);
    }
}
