using UnityEngine;

public class Top : MonoBehaviour
{
    [Header("Top (Square) - 물고기 등지느러미처럼 출렁임")]
    public float bobAmplitude = 0.06f;
    public float tiltAngle = 10f;
    public float phaseOffset = 0.5f;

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
        float intensity = Mathf.Lerp(0.4f, 1.2f, input);

        // 지붕이 숨쉬듯 위아래로 들썩이며 앞뒤로 유연하게 꺾임
        float offsetY = Mathf.Sin(t - phaseOffset) * bobAmplitude * intensity;
        float angleZ = Mathf.Cos(t - phaseOffset) * tiltAngle * intensity;

        transform.localPosition = initialLocalPos + new Vector3(0f, offsetY, 0f);
        transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, angleZ);
    }
}
