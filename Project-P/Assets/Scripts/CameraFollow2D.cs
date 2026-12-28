using UnityEngine;

public class CameraFollow2D : MonoBehaviour
{
    [Header("추적 대상")]
    [Tooltip("카메라가 따라다닐 플레이어 Transform을 연결하세요.")]
    public Transform target;

    [Header("추적 설정")]
    [Tooltip("값이 작을수록 빠르게 따라오고, 클수록 부드럽게 지연되며 따라옵니다.")]
    [Range(0.01f, 1f)]
    public float smoothTime = 0.15f;

    [Tooltip("카메라 Z축 고정 위치 (2D 기본값: -10)")]
    public float cameraZ = -10f;

    private Vector3 currentVelocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        Vector3 targetPos = new Vector3(target.position.x, target.position.y, cameraZ);
        transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref currentVelocity, smoothTime);
    }

    /// <summary>맵 생성 직후 카메라가 멀리서 날아오지 않고 즉시 플레이어 위치로 스냅할 때 사용</summary>
    public void SnapToTarget()
    {
        if (target == null) return;
        transform.position = new Vector3(target.position.x, target.position.y, cameraZ);
        currentVelocity = Vector3.zero;
    }
}
