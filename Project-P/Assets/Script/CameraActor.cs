using UnityEngine;

public class CameraActor : MonoBehaviour
{
    [Header("추적 대상")]
    public Transform target;

    [Header("카메라 이동 설정")]
    public float smoothSpeed = 8f;
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}
