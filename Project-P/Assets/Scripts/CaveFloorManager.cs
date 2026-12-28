using UnityEngine;

namespace CaveTileset
{
    public class CaveFloorManager : MonoBehaviour
    {
        [Header("핵심 시스템 연결")]
        [Tooltip("동굴 맵을 생성하는 RuntimeCaveGenerator")]
        public RuntimeCaveGenerator caveGenerator;

        [Tooltip("몬스터와 보물상자를 배치하는 CaveObjectSpawner (선택)")]
        public CaveObjectSpawner objectSpawner;

        [Tooltip("플레이어를 따라다니는 CameraFollow2D (선택)")]
        public CameraFollow2D cameraFollow;

        [Header("다음 층 출구(포탈) 설정")]
        [Tooltip("출구로 사용할 포탈 프리팹 (CavePortal 컴포넌트 포함 권장)")]
        public GameObject portalPrefab;

        [Tooltip("플레이어 시작 위치로부터 포탈까지의 최소 거리")]
        [Min(1f)]
        public float minPortalDistanceFromPlayer = 12f;

        [Header("층(Floor) 진행 상태")]
        [SerializeField] private int currentFloor = 1;
        public int CurrentFloor => currentFloor;

        [Tooltip("체크하면 층이 올라갈 때마다 맵 크기나 몬스터 난이도를 조금씩 키울 수 있도록 이벤트를 발생시킵니다.")]
        public bool randomizeSeedEveryFloor = true;

        private GameObject activePortal;

        void Start()
        {
            // 시작 시 1층 포탈 배치 (RuntimeCaveGenerator의 Start 이후 실행)
            Invoke(nameof(SetupCurrentFloorEntities), 0.08f);
        }

        /// <summary>
        /// 플레이어가 포탈에 닿았을 때 호출되어 다음 층(새 시드 맵)으로 전환합니다.
        /// </summary>
        public void AdvanceToNextFloor()
        {
            currentFloor++;
            Debug.Log($"[CaveFloorManager] 지하 {currentFloor}층으로 이동합니다!");

            if (caveGenerator == null)
            {
                Debug.LogError("[CaveFloorManager] RuntimeCaveGenerator가 연결되지 않았습니다.");
                return;
            }

            if (randomizeSeedEveryFloor)
            {
                caveGenerator.settings.useRandomSeedOnStart = true;
            }

            // 1. 새 시드로 동굴 맵 재생성 및 플레이어 안전 위치 이동
            caveGenerator.GenerateAndPaint();

            // 2. 카메라가 멀리서 날아오지 않고 새 플레이어 위치로 즉시 스냅
            if (cameraFollow != null)
            {
                cameraFollow.SnapToTarget();
            }

            // 3. 새 층의 몬스터/상자 및 다음 층 출구(포탈) 배치
            SetupCurrentFloorEntities();
        }

        /// <summary>현재 층에 몬스터/보물상자와 출구 포탈을 배치합니다.</summary>
        public void SetupCurrentFloorEntities()
        {
            if (caveGenerator == null) return;

            // 기존 몬스터/상자 제거 후 새 맵에 맞게 재스폰
            if (objectSpawner != null)
            {
                objectSpawner.SpawnAll();
            }

            SpawnExitPortal();
        }

        void SpawnExitPortal()
        {
            if (activePortal != null)
            {
                Destroy(activePortal);
            }

            if (portalPrefab == null)
            {
                Debug.LogWarning("[CaveFloorManager] Portal Prefab이 연결되지 않아 출구가 생성되지 않았습니다.");
                return;
            }

            Vector3 playerPos = caveGenerator.playerTransform != null
                ? caveGenerator.playerTransform.position
                : caveGenerator.GetSafeSpawnPosition();

            Vector3 portalPos = FindFarFloorPosition(playerPos, minPortalDistanceFromPlayer);

            activePortal = Instantiate(portalPrefab, portalPos, Quaternion.identity, transform);

            // 프리팹에 CavePortal이 없으면 자동으로 붙여주고 초기화
            if (!activePortal.TryGetComponent(out CavePortal portal))
            {
                portal = activePortal.AddComponent<CavePortal>();
            }
            portal.Initialize(this);
        }

        Vector3 FindFarFloorPosition(Vector3 playerPos, float minDistance)
        {
            Vector3 bestPos = caveGenerator.GetRandomFloorPosition();
            float bestDist = Vector2.Distance(playerPos, bestPos);

            // 최소 거리 이상 떨어진 바닥 타일을 최대 60번 탐색
            for (int i = 0; i < 60; i++)
            {
                Vector3 candidate = caveGenerator.GetRandomFloorPosition();
                float dist = Vector2.Distance(playerPos, candidate);

                if (dist >= minDistance)
                {
                    return candidate;
                }

                if (dist > bestDist)
                {
                    bestDist = dist;
                    bestPos = candidate;
                }
            }

            // 맵이 작아 minDistance를 못 채웠다면 탐색된 위치 중 가장 먼 곳 반환
            return bestPos;
        }
    }
}
