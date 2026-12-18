using UnityEngine;

public class Bottom : MonoBehaviour
{
    [Header("Bottom (Square) - 물고기 몸통처럼 찌그러지고 늘어남 (Squash & Stretch)")]
    public float stretchAmount = 0.08f;
    public float waveAngle = 6f;

    private Car car;
    private Vector3 initialLocalScale;
    private Quaternion initialLocalRot;

    void Start()
    {
        car = GetComponentInParent<Car>();
        initialLocalScale = transform.localScale;
        initialLocalRot = transform.localRotation;
    }

    void Update()
    {
        float t = car != null ? car.swimTime : Time.time * 4f;
        float input = car != null ? Mathf.Abs(car.currentMoveInput) : 0f;
        float intensity = Mathf.Lerp(0.3f, 1.3f, input);

        // 헤엄칠 때 몸통이 가로로 길어졌다 세로로 통통해지는 탄성 연출
        float stretch = Mathf.Sin(t * 2f) * stretchAmount * intensity;
        transform.localScale = new Vector3(
            initialLocalScale.x + stretch,
            initialLocalScale.y - stretch * 0.7f,
            initialLocalScale.z
        );

        float angleZ = Mathf.Sin(t) * waveAngle * intensity;
        transform.localRotation = initialLocalRot * Quaternion.Euler(0f, 0f, angleZ);
    }
}
