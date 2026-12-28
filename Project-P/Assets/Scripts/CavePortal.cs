using UnityEngine;

namespace CaveTileset
{
    [RequireComponent(typeof(Collider2D))]
    public class CavePortal : MonoBehaviour
    {
        [Tooltip("포탈에 닿을 때 감지할 플레이어 태그")]
        public string playerTag = "Player";

        [Tooltip("중복 트리거 방지용 쿨다운 (초)")]
        public float triggerCooldown = 1.0f;

        private CaveFloorManager floorManager;
        private float lastTriggerTime = -10f;

        void Awake()
        {
            // 포탈 콜라이더가 Trigger로 동작하도록 보장
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void Initialize(CaveFloorManager manager)
        {
            floorManager = manager;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.time - lastTriggerTime < triggerCooldown) return;
            if (!other.CompareTag(playerTag)) return;

            lastTriggerTime = Time.time;

            if (floorManager != null)
            {
                floorManager.AdvanceToNextFloor();
            }
            else
            {
                Debug.LogWarning("[CavePortal] CaveFloorManager가 연결되지 않았습니다.");
            }
        }
    }
}
