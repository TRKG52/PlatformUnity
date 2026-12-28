using System;
using System.Collections.Generic;
using UnityEngine;

namespace CaveTileset
{
    [Serializable]
    public class SpawnEntry
    {
        [Tooltip("스폰할 대상 이름 (인스펙터 구분용)")]
        public string label = "Monster";

        [Tooltip("스폰할 몬스터 또는 보물상자 프리팹")]
        public GameObject prefab;

        [Tooltip("생성할 개수")]
        [Min(0)]
        public int count = 5;

        [Tooltip("플레이어 시작 위치로부터 최소 안전 거리 (유닛 단위)")]
        [Min(0f)]
        public float minDistanceFromPlayer = 4f;

        [Tooltip("다른 오브젝트들과 겹치지 않도록 유지할 최소 간격")]
        [Min(0f)]
        public float minSpacingBetweenObjects = 1.5f;
    }

    public class CaveObjectSpawner : MonoBehaviour
    {
        [Header("연결 설정")]
        [Tooltip("씬에 있는 RuntimeCaveGenerator를 연결하세요.")]
        public RuntimeCaveGenerator caveGenerator;

        [Tooltip("스폰된 오브젝트들을 정리해 둘 부모 Transform (비워두면 이 오브젝트 하위에 생성)")]
        public Transform spawnContainer;

        [Header("스폰 목록 (몬스터, 보물상자 등)")]
        public List<SpawnEntry> spawnEntries = new List<SpawnEntry>();

        [Header("실행 옵션")]
        [Tooltip("체크하면 게임 시작 시 자동으로 스폰합니다.")]
        public bool spawnOnStart = true;

        private readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private readonly List<Vector3> occupiedPositions = new List<Vector3>();

        void Start()
        {
            if (spawnOnStart)
            {
                // RuntimeCaveGenerator의 Start()가 먼저 실행된 뒤 스폰되도록 한 프레임 대기 후 실행
                Invoke(nameof(SpawnAll), 0.05f);
            }
        }

        /// <summary>
        /// 기존 스폰된 오브젝트를 모두 지우고 동굴 바닥 위에 무작위로 새로 배치합니다.
        /// </summary>
        public void SpawnAll()
        {
            if (caveGenerator == null)
            {
                Debug.LogError("[CaveObjectSpawner] RuntimeCaveGenerator가 연결되지 않았습니다.");
                return;
            }

            ClearSpawned();

            Transform parent = spawnContainer != null ? spawnContainer : transform;
            Vector3 playerPos = caveGenerator.playerTransform != null
                ? caveGenerator.playerTransform.position
                : caveGenerator.GetSafeSpawnPosition();

            occupiedPositions.Clear();
            occupiedPositions.Add(playerPos);

            foreach (SpawnEntry entry in spawnEntries)
            {
                if (entry.prefab == null || entry.count <= 0) continue;

                int spawnedCount = 0;
                int maxAttempts = entry.count * 40; // 무한 루프 방지용 시도 상한

                for (int attempt = 0; attempt < maxAttempts && spawnedCount < entry.count; attempt++)
                {
                    Vector3 candidate = caveGenerator.GetRandomFloorPosition();

                    if (!IsValidPosition(candidate, playerPos, entry.minDistanceFromPlayer, entry.minSpacingBetweenObjects))
                        continue;

                    GameObject obj = Instantiate(entry.prefab, candidate, Quaternion.identity, parent);
                    spawnedObjects.Add(obj);
                    occupiedPositions.Add(candidate);
                    spawnedCount++;
                }

                if (spawnedCount < entry.count)
                {
                    Debug.LogWarning($"[CaveObjectSpawner] '{entry.label}' 목표 {entry.count}개 중 공간 부족으로 {spawnedCount}개만 스폰되었습니다.");
                }
            }
        }

        /// <summary>이전에 스폰된 모든 몬스터와 상자를 제거합니다.</summary>
        public void ClearSpawned()
        {
            for (int i = spawnedObjects.Count - 1; i >= 0; i--)
            {
                if (spawnedObjects[i] != null)
                {
                    Destroy(spawnedObjects[i]);
                }
            }
            spawnedObjects.Clear();
        }

        bool IsValidPosition(Vector3 candidate, Vector3 playerPos, float minPlayerDist, float minSpacing)
        {
            if (Vector2.Distance(candidate, playerPos) < minPlayerDist)
                return false;

            for (int i = 0; i < occupiedPositions.Count; i++)
            {
                if (Vector2.Distance(candidate, occupiedPositions[i]) < minSpacing)
                    return false;
            }

            return true;
        }
    }
}
