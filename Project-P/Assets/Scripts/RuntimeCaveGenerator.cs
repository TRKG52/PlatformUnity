using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CaveTileset
{
    public enum RuntimeCaveMethod
    {
        CellularAutomata, // 셀룰러 오토마타 (넓은 동굴)
        RandomWalk        // 랜덤 워크 (한 덩어리로 파낸 굴)
    }

    [Serializable]
    public class RuntimeCaveSettings
    {
        public RuntimeCaveMethod method = RuntimeCaveMethod.CellularAutomata;
        [Range(12, 200)] public int width = 48;
        [Range(12, 200)] public int height = 32;

        [Header("Seed 설정")]
        [Tooltip("체크하면 게임 시작 시마다 무작위 시드로 맵을 생성합니다.")]
        public bool useRandomSeedOnStart = true;
        public int seed = 1;

        [Header("생성 규칙")]
        [Range(30, 60)] public int wallPercent = 45;   // 셀룰러: 초기 벽 비율
        [Range(10, 70)] public int floorPercent = 40;  // 랜덤 워크: 목표 바닥 비율
        [Range(0, 10)]  public int smoothSteps = 5;    // 다듬기 횟수
        [Range(0, 100)] public int minRoom = 12;       // 제거할 최소 방 크기
        [Range(0, 30)]  public int minPillar = 3;      // 제거할 최소 기둥 크기
        [Range(1, 5)]   public int corridorWidth = 2;  // 방 연결 통로 너비
    }

    public class RuntimeCaveGenerator : MonoBehaviour
    {
        [Header("타일맵 연결")]
        public Tilemap floorTilemap;
        public Tilemap wallTilemap;

        [Header("타일 에셋 연결 (Assets/CaveTileset)")]
        public TileBase floorTile;
        public TileBase wallTile;

        [Header("플레이어 자동 배치 (선택)")]
        [Tooltip("연결하면 맵 생성 직후 벽이 아닌 안전한 바닥 위로 플레이어를 자동 이동시킵니다.")]
        public Transform playerTransform;

        [Header("맵 옵션")]
        public RuntimeCaveSettings settings = new RuntimeCaveSettings();
        [Range(0, 20)] public int margin = 4;
        public bool generateOnStart = true;

        private readonly List<Vector3> validFloorWorldPositions = new List<Vector3>();

        static readonly Vector2Int[] Four =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1)
        };

        void Start()
        {
            if (generateOnStart)
            {
                GenerateAndPaint();
            }
        }

        /// <summary>
        /// 설정된 규칙에 따라 새로운 시드(또는 지정된 시드)로 동굴 맵을 생성하고 타일맵에 그립니다.
        /// </summary>
        public void GenerateAndPaint()
        {
            if (floorTilemap == null || wallTilemap == null || floorTile == null || wallTile == null)
            {
                Debug.LogError("[RuntimeCaveGenerator] Tilemap 또는 TileBase가 인스펙터에 연결되지 않았습니다.");
                return;
            }

            if (settings.useRandomSeedOnStart)
            {
                settings.seed = UnityEngine.Random.Range(1, 1000000);
            }

            bool[,] wallMap = GenerateMapData(settings);
            PaintTilemap(wallMap);

            if (playerTransform != null)
            {
                playerTransform.position = GetSafeSpawnPosition();
            }

            Debug.Log($"[RuntimeCaveGenerator] 동굴 맵 생성 완료 (사용된 Seed: {settings.seed})");
        }

        /// <summary>특정 시드를 직접 지정하여 맵을 다시 생성할 때 호출합니다.</summary>
        public void GenerateWithSeed(int customSeed)
        {
            settings.useRandomSeedOnStart = false;
            settings.seed = customSeed;
            GenerateAndPaint();
        }

        /// <summary>벽이 아닌 안전한 바닥 타일 중앙의 월드 좌표를 반환합니다.</summary>
        public Vector3 GetSafeSpawnPosition()
        {
            if (validFloorWorldPositions.Count == 0)
                return Vector3.zero;

            // 맵 중앙(0, 0)에서 가장 가까운 빈 바닥 타일 찾기
            Vector3 bestPos = validFloorWorldPositions[0];
            float bestDist = bestPos.sqrMagnitude;

            for (int i = 1; i < validFloorWorldPositions.Count; i++)
            {
                float d = validFloorWorldPositions[i].sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    bestPos = validFloorWorldPositions[i];
                }
            }
            return bestPos;
        }

        /// <summary>무작위 바닥 타일 중앙의 월드 좌표를 반환합니다. (몬스터/아이템 스폰용)</summary>
        public Vector3 GetRandomFloorPosition()
        {
            if (validFloorWorldPositions.Count == 0)
                return Vector3.zero;

            int idx = UnityEngine.Random.Range(0, validFloorWorldPositions.Count);
            return validFloorWorldPositions[idx];
        }

        void PaintTilemap(bool[,] wallMap)
        {
            int mapW = wallMap.GetLength(0);
            int mapH = wallMap.GetLength(1);
            int totalW = mapW + margin * 2;
            int totalH = mapH + margin * 2;

            var floors = new TileBase[totalW * totalH];
            var walls = new TileBase[totalW * totalH];
            validFloorWorldPositions.Clear();

            int offsetX = -totalW / 2;
            int offsetY = -totalH / 2;

            for (int y = 0; y < totalH; y++)
            {
                for (int x = 0; x < totalW; x++)
                {
                    int mx = x - margin;
                    int my = y - margin;
                    bool outside = mx < 0 || my < 0 || mx >= mapW || my >= mapH;
                    bool isWall = outside || wallMap[mx, my];

                    floors[y * totalW + x] = outside ? null : floorTile;
                    walls[y * totalW + x] = isWall ? wallTile : null;

                    if (!isWall)
                    {
                        Vector3Int cellPos = new Vector3Int(offsetX + x, offsetY + y, 0);
                        validFloorWorldPositions.Add(floorTilemap.GetCellCenterWorld(cellPos));
                    }
                }
            }

            var area = new BoundsInt(offsetX, offsetY, 0, totalW, totalH, 1);

            floorTilemap.ClearAllTiles();
            wallTilemap.ClearAllTiles();

            floorTilemap.SetTilesBlock(area, floors);
            wallTilemap.SetTilesBlock(area, walls);

            if (wallTilemap.TryGetComponent(out TilemapCollider2D col))
            {
                col.ProcessTilemapChanges();
            }
        }

        // ───────────────────────── 맵 생성 알고리즘 ─────────────────────────

        bool[,] GenerateMapData(RuntimeCaveSettings s)
        {
            int w = Mathf.Clamp(s.width, 12, 200);
            int h = Mathf.Clamp(s.height, 12, 200);
            var random = new System.Random(s.seed);

            bool[,] wall = s.method == RuntimeCaveMethod.RandomWalk
                ? Walk(w, h, s.floorPercent, random)
                : Fill(w, h, s.wallPercent, random);

            for (int i = 0; i < s.smoothSteps; i++)
                wall = Smooth(wall);

            foreach (List<Vector2Int> pillar in Regions(wall, true))
                if (pillar.Count < s.minPillar && !TouchesBorder(pillar, w, h))
                    SetAll(wall, pillar, false);

            List<List<Vector2Int>> rooms = Regions(wall, false);
            List<Vector2Int> largest = Largest(rooms);

            foreach (List<Vector2Int> room in rooms)
                if (room.Count < s.minRoom && room != largest)
                    SetAll(wall, room, true);

            if (largest == null)
                Dig(wall, new Vector2Int(w / 2, h / 2), 4);

            Connect(wall, Mathf.Max(1, s.corridorWidth));
            return wall;
        }

        static bool[,] Fill(int w, int h, int wallPercent, System.Random random)
        {
            var wall = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    wall[x, y] = random.Next(100) < wallPercent || IsBorder(x, y, w, h);
            return wall;
        }

        static bool[,] Walk(int w, int h, int floorPercent, System.Random random)
        {
            var wall = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                    wall[x, y] = true;

            int goal = (w - 2) * (h - 2) * Mathf.Clamp(floorPercent, 5, 80) / 100;
            int limit = w * h * 200;
            var p = new Vector2Int(w / 2, h / 2);

            for (int step = 0, dug = 0; step < limit && dug < goal; step++)
            {
                if (wall[p.x, p.y]) { wall[p.x, p.y] = false; dug++; }
                Vector2Int next = p + Four[random.Next(4)];
                if (!IsBorder(next.x, next.y, w, h)) p = next;
            }
            return wall;
        }

        static bool[,] Smooth(bool[,] wall)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1);
            var next = new bool[w, h];
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (IsBorder(x, y, w, h)) { next[x, y] = true; continue; }
                    int count = 0;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            if ((dx != 0 || dy != 0) && wall[x + dx, y + dy]) count++;
                    next[x, y] = count > 4 || (count == 4 && wall[x, y]);
                }
            return next;
        }

        static List<List<Vector2Int>> Regions(bool[,] wall, bool ofWall)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1);
            var seen = new bool[w, h];
            var result = new List<List<Vector2Int>>();
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (seen[x, y] || wall[x, y] != ofWall) continue;
                    var region = new List<Vector2Int> { new Vector2Int(x, y) };
                    seen[x, y] = true;
                    for (int i = 0; i < region.Count; i++)
                        foreach (Vector2Int d in Four)
                        {
                            Vector2Int n = region[i] + d;
                            if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h || seen[n.x, n.y] || wall[n.x, n.y] != ofWall) continue;
                            seen[n.x, n.y] = true;
                            region.Add(n);
                        }
                    result.Add(region);
                }
            return result;
        }

        static int Connect(bool[,] wall, int corridorWidth)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1), count = 0;
            List<List<Vector2Int>> rooms = Regions(wall, false);
            if (rooms.Count <= 1) return 0;

            var roomAt = new List<Vector2Int>[w, h];
            foreach (List<Vector2Int> room in rooms)
                foreach (Vector2Int c in room) roomAt[c.x, c.y] = room;

            var visited = new bool[w, h];
            var from = new Vector2Int[w, h];
            var queue = new Queue<Vector2Int>();

            void Join(List<Vector2Int> room)
            {
                foreach (Vector2Int c in room)
                {
                    visited[c.x, c.y] = true;
                    from[c.x, c.y] = c;
                    queue.Enqueue(c);
                }
            }

            Join(Largest(rooms));
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                foreach (Vector2Int d in Four)
                {
                    Vector2Int n = p + d;
                    if (IsBorder(n.x, n.y, w, h) || visited[n.x, n.y]) continue;
                    if (roomAt[n.x, n.y] == null)
                    {
                        visited[n.x, n.y] = true;
                        from[n.x, n.y] = p;
                        queue.Enqueue(n);
                        continue;
                    }
                    for (Vector2Int back = p; from[back.x, back.y] != back; back = from[back.x, back.y])
                        Dig(wall, back, corridorWidth);

                    Join(roomAt[n.x, n.y]);
                    count++;
                }
            }
            return count;
        }

        static void Dig(bool[,] wall, Vector2Int at, int size)
        {
            int w = wall.GetLength(0), h = wall.GetLength(1), start = -(size - 1) / 2;
            for (int dx = start; dx < start + size; dx++)
                for (int dy = start; dy < start + size; dy++)
                    if (!IsBorder(at.x + dx, at.y + dy, w, h)) wall[at.x + dx, at.y + dy] = false;
        }

        static bool IsBorder(int x, int y, int w, int h) => x <= 0 || y <= 0 || x >= w - 1 || y >= h - 1;

        static bool TouchesBorder(List<Vector2Int> cells, int w, int h)
        {
            foreach (Vector2Int c in cells) if (IsBorder(c.x, c.y, w, h)) return true;
            return false;
        }

        static void SetAll(bool[,] wall, List<Vector2Int> cells, bool value)
        {
            foreach (Vector2Int c in cells) wall[c.x, c.y] = value;
        }

        static List<Vector2Int> Largest(List<List<Vector2Int>> regions)
        {
            List<Vector2Int> best = null;
            foreach (List<Vector2Int> r in regions) if (best == null || r.Count > best.Count) best = r;
            return best;
        }
    }
}
