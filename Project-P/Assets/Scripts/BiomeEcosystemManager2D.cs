using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class BiomeEcosystemManager2D : MonoBehaviour
{
    [Header("현재 맵 바이옴 설정")]
    [SerializeField] private BiomeType currentBiome = BiomeType.초원;

    [Header("초식동물 집합체 (Prefab Pool)")]
    [SerializeField] private List<GameObject> herbivorePrefabs = new List<GameObject>();

    [Header("주기적 소환(Spawner) 설정")]
    [SerializeField] private float spawnInterval = 3.0f;
    [SerializeField] private int maxAliveCount = 15;
    [SerializeField] private int spawnGroupMin = 2;
    [SerializeField] private int spawnGroupMax = 4;
    [SerializeField] private float herdScatterRadius = 2.0f;
    [SerializeField] private Vector2 mapHalfBounds = new Vector2(18f, 10f);

    [Header("시작 시 2D 기본 환경 오브젝트 배치")]
    [SerializeField] private bool spawnEnvironmentOnStart = true;
    [SerializeField] private int environmentObjectCount = 16;
    [SerializeField] private float playerSafeSpawnRadius = 3.5f;

    private readonly List<GameObject> activeHerbivores = new List<GameObject>();
    private float spawnTimer;
    private Transform envParent;
    private Transform herdParent;

    public BiomeType CurrentBiome => currentBiome;

    private void Start()
    {
        envParent = new GameObject($"Environment_{currentBiome}").transform;
        envParent.SetParent(transform);

        herdParent = new GameObject($"HerbivoreHerd_{currentBiome}").transform;
        herdParent.SetParent(transform);

        if (spawnEnvironmentOnStart)
        {
            SpawnDefault2DEnvironment();
        }

        SpawnHerbivoreHerd();
        spawnTimer = spawnInterval;
    }

    private void Update()
    {
        activeHerbivores.RemoveAll(item => item == null);

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            spawnTimer = spawnInterval;
            if (activeHerbivores.Count < maxAliveCount)
            {
                SpawnHerbivoreHerd();
            }
        }
    }

    /// <summary>
    /// 현재 바이옴에 서식 가능한 초식동물 프리팹만 필터링하여 무리(집합체) 단위로 소환합니다.
    /// </summary>
    public void SpawnHerbivoreHerd()
    {
        List<GameObject> validPrefabs = herbivorePrefabs
            .Where(prefab =>
            {
                if (prefab == null) return false;
                HerbivoreAI2D ai = prefab.GetComponent<HerbivoreAI2D>();
                return ai != null && ai.SpawnBiome == currentBiome;
            })
            .ToList();

        if (validPrefabs.Count == 0)
        {
            Debug.LogWarning($"[BiomeEcosystemManager2D] '{currentBiome}' 바이옴에 해당하는 초식동물 프리팹이 없습니다.");
            return;
        }

        Vector2 herdCenter = GetRandomPositionInMap();
        int spawnCount = Random.Range(spawnGroupMin, spawnGroupMax + 1);

        for (int i = 0; i < spawnCount; i++)
        {
            if (activeHerbivores.Count >= maxAliveCount) break;

            GameObject selectedPrefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
            Vector2 offset = Random.insideUnitCircle * herdScatterRadius;
            Vector2 spawnPos = ClampToMap(herdCenter + offset);

            GameObject instance = Instantiate(selectedPrefab, spawnPos, Quaternion.identity, herdParent);
            activeHerbivores.Add(instance);
        }
    }

    /// <summary>
    /// 유니티 기본 2D 도형 스프라이트(Square, Circle, Hexagon, Capsule)로 충돌 가능한 환경 오브젝트를 생성합니다.
    /// </summary>
    public void SpawnDefault2DEnvironment()
    {
        Sprite squareSprite = CreatePrimitive2DSprite(PrimitiveShape2D.Square);
        Sprite circleSprite = CreatePrimitive2DSprite(PrimitiveShape2D.Circle);
        Sprite hexagonSprite = CreatePrimitive2DSprite(PrimitiveShape2D.Hexagon);

        for (int i = 0; i < environmentObjectCount; i++)
        {
            Vector2 pos = GetRandomPositionInMap();
            if (pos.magnitude < playerSafeSpawnRadius) continue;

            GameObject envObj = new GameObject($"{currentBiome}_EnvObject_{i + 1}");
            envObj.transform.SetParent(envParent);
            envObj.transform.position = pos;

            SpriteRenderer sr = envObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = -1;

            switch (currentBiome)
            {
                case BiomeType.사막:
                    // 사막: 각진 사암 바위(Hexagon) & 선인장 기둥(Square)
                    if (i % 2 == 0)
                    {
                        sr.sprite = hexagonSprite;
                        sr.color = new Color(0.82f, 0.65f, 0.42f);
                        envObj.transform.localScale = Vector3.one * Random.Range(1.1f, 1.9f);
                        envObj.AddComponent<PolygonCollider2D>();
                    }
                    else
                    {
                        sr.sprite = squareSprite;
                        sr.color = new Color(0.28f, 0.58f, 0.26f);
                        envObj.transform.localScale = new Vector3(0.65f, Random.Range(1.2f, 2.0f), 1f);
                        envObj.AddComponent<BoxCollider2D>();
                    }
                    break;

                case BiomeType.늪지:
                    // 늪지: 진흙 웅덩이 바위(Circle) & 고목 통나무(Square)
                    if (i % 2 == 0)
                    {
                        sr.sprite = circleSprite;
                        sr.color = new Color(0.28f, 0.34f, 0.25f);
                        envObj.transform.localScale = Vector3.one * Random.Range(1.2f, 2.2f);
                        envObj.AddComponent<CircleCollider2D>();
                    }
                    else
                    {
                        sr.sprite = squareSprite;
                        sr.color = new Color(0.36f, 0.25f, 0.18f);
                        envObj.transform.localScale = new Vector3(Random.Range(1.5f, 2.6f), 0.55f, 1f);
                        envObj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                        envObj.AddComponent<BoxCollider2D>();
                    }
                    break;

                case BiomeType.초원:
                    // 초원: 둥근 수풀(Circle) & 이끼 바위(Hexagon)
                    if (i % 2 == 0)
                    {
                        sr.sprite = circleSprite;
                        sr.color = new Color(0.22f, 0.68f, 0.28f);
                        envObj.transform.localScale = Vector3.one * Random.Range(1.1f, 1.8f);
                        envObj.AddComponent<CircleCollider2D>();
                    }
                    else
                    {
                        sr.sprite = hexagonSprite;
                        sr.color = new Color(0.55f, 0.58f, 0.55f);
                        envObj.transform.localScale = Vector3.one * Random.Range(0.9f, 1.5f);
                        envObj.AddComponent<PolygonCollider2D>();
                    }
                    break;
            }
        }
    }

    private Vector2 GetRandomPositionInMap()
    {
        return new Vector2(
            Random.Range(-mapHalfBounds.x, mapHalfBounds.x),
            Random.Range(-mapHalfBounds.y, mapHalfBounds.y)
        );
    }

    private Vector2 ClampToMap(Vector2 pos)
    {
        return new Vector2(
            Mathf.Clamp(pos.x, -mapHalfBounds.x, mapHalfBounds.x),
            Mathf.Clamp(pos.y, -mapHalfBounds.y, mapHalfBounds.y)
        );
    }

    private enum PrimitiveShape2D
    {
        Square,
        Circle,
        Hexagon
    }

    private static Sprite CreatePrimitive2DSprite(PrimitiveShape2D shape)
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - center;
                bool inside = false;

                switch (shape)
                {
                    case PrimitiveShape2D.Square:
                        inside = Mathf.Abs(p.x) <= radius && Mathf.Abs(p.y) <= radius;
                        break;

                    case PrimitiveShape2D.Circle:
                        inside = p.magnitude <= radius;
                        break;

                    case PrimitiveShape2D.Hexagon:
                        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y));
                        inside = (q.x * 0.866025f + q.y * 0.5f <= radius) && (q.y <= radius * 0.866025f);
                        break;
                }

                tex.SetPixel(x, y, inside ? Color.white : Color.clear);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
