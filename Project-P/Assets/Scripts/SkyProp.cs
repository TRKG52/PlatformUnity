using UnityEngine;

public class SkyProp : MonoBehaviour
{
    public enum PropType
    {
        Coin,           // 목표 점수 + 연료 회복 코인
        StormCloud,     // 속도 저하 먹구름
        HazardBlimp     // 내구도 감소 장애물 비행선
    }

    public PropType propType = PropType.Coin;
    public int value = 150;
    public float fuelRestoreAmount = 12f;
    public float moveSpeed = 0f;

    [Header("아슬아슬 회피 (Near Miss) 설정")]
    public float nearMissRadius = 2.6f;
    private bool nearMissAwarded = false;
    private Transform playerTransform;

    void Update()
    {
        if (moveSpeed != 0f)
        {
            transform.Translate(Vector3.left * moveSpeed * Time.deltaTime);
        }

        // 장애물(먹구름, 비행선)일 경우 플레이어가 직격하지 않고 스쳐 지나갔는지 체크
        if (!nearMissAwarded && (propType == PropType.StormCloud || propType == PropType.HazardBlimp))
        {
            if (GameManager.Instance == null || !GameManager.Instance.isStarted || GameManager.Instance.isGameEnded)
                return;

            if (playerTransform == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTransform = p.transform;
                return;
            }

            float dist = Vector2.Distance(transform.position, playerTransform.position);
            // 장애물 중심을 지나친 직후(플레이어 X가 장애물 X보다 약간 앞설 때) 반경 내에 있었다면 Near Miss 판정
            if (dist <= nearMissRadius && playerTransform.position.x > transform.position.x + 0.3f)
            {
                nearMissAwarded = true;
                AirplaneController ctrl = playerTransform.GetComponent<AirplaneController>();
                if (ctrl != null)
                {
                    ctrl.TriggerNearMiss();
                }
            }
        }
    }
}
