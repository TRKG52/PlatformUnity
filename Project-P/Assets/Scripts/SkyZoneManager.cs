using UnityEngine;

public class SkyZoneManager : MonoBehaviour
{
    public static SkyZoneManager Instance { get; private set; }

    [Header("카메라 및 추적 대상")]
    public Camera targetCamera;
    public Transform airplaneTransform;

    [Header("구역 경계 거리 (X좌표 기준)")]
    public float stormZoneStartX = 1200f;
    public float stratosphereStartX = 2600f;

    [Header("구역별 하늘 배경색")]
    public Color plainSkyColor = new Color(0.52f, 0.80f, 0.98f);       // 1구역: 맑은 평원 하늘
    public Color stormSkyColor = new Color(0.22f, 0.26f, 0.33f);       // 2구역: 어두운 폭풍 구름 하늘
    public Color stratosphereColor = new Color(0.05f, 0.08f, 0.18f);   // 3구역: 성층권/우주 경계

    [Header("색상 전환 속도")]
    public float colorLerpSpeed = 1.5f;

    public int CurrentZoneIndex { get; private set; } = 1;
    public string CurrentZoneName { get; private set; } = "1구역: 맑은 평원 상공";

    private Color targetColor;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (targetCamera == null) targetCamera = Camera.main;
        targetColor = plainSkyColor;
        if (targetCamera != null) targetCamera.backgroundColor = plainSkyColor;
    }

    void Update()
    {
        if (targetCamera == null) return;

        // GameManager에서 현재 활성화된 비행기 자동 추적
        if (airplaneTransform == null && GameManager.Instance != null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) airplaneTransform = player.transform;
        }

        if (airplaneTransform != null)
        {
            float distX = airplaneTransform.position.x;
            float altY = airplaneTransform.position.y;

            // 거리 또는 초고도(Y >= 35) 진입 시 구역 판별
            if (distX >= stratosphereStartX || altY >= 35f)
            {
                CurrentZoneIndex = 3;
                CurrentZoneName = "3구역: 성층권 (저중력 고고도)";
                targetColor = stratosphereColor;
            }
            else if (distX >= stormZoneStartX)
            {
                CurrentZoneIndex = 2;
                CurrentZoneName = "2구역: 적란운 폭풍 지대";
                targetColor = stormSkyColor;
            }
            else
            {
                CurrentZoneIndex = 1;
                CurrentZoneName = "1구역: 맑은 평원 상공";
                targetColor = plainSkyColor;
            }
        }

        targetCamera.backgroundColor = Color.Lerp(
            targetCamera.backgroundColor,
            targetColor,
            Time.deltaTime * colorLerpSpeed
        );
    }
}
