using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("프리팹 목록 (5개 비행기 / 3개 조종사)")]
    public GameObject[] airplaneVariants;
    public GameObject[] pilotVariants;

    [Header("씬 참조")]
    public Transform spawnPoint;
    public CameraFollow2D cameraFollow;

    [Header("장거리 게임 목표 설정")]
    public int targetScore = 4000;
    public float goalDistanceX = 4000f;

    [Header("런타임 진행 상태")]
    public int currentScore = 0;
    public bool isStarted = false;
    public bool isGameEnded = false;
    public bool isCleared = false;
    public string endReason = "";

    private GameObject currentAirplaneObj;
    private AirplaneController currentCtrl;
    private int selectedPlaneIdx = 0;
    private int selectedPilotIdx = 0;
    private InputAction restartAction;

    private string nearMissBanner = "";
    private float bannerTimer = 0f;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        restartAction = new InputAction("Restart", binding: "<Keyboard>/r");
        restartAction.Enable();

        if (spawnPoint == null)
        {
            GameObject sp = new GameObject("SpawnPoint");
            sp.transform.position = new Vector3(-5f, -1f, 0f);
            spawnPoint = sp.transform;
        }

        SpawnPreview();
    }

    void Update()
    {
        if (restartAction != null && restartAction.WasPressedThisFrame())
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        if (bannerTimer > 0f)
        {
            bannerTimer -= Time.deltaTime;
        }
    }

    public void SpawnPreview()
    {
        if (airplaneVariants == null || airplaneVariants.Length == 0) return;

        if (currentAirplaneObj != null) Destroy(currentAirplaneObj);

        currentAirplaneObj = Instantiate(airplaneVariants[selectedPlaneIdx], spawnPoint.position, Quaternion.identity);
        currentAirplaneObj.tag = "Player";
        currentCtrl = currentAirplaneObj.GetComponent<AirplaneController>();

        if (currentCtrl != null)
        {
            currentCtrl.enabled = false;
            if (pilotVariants != null && pilotVariants.Length > 0)
            {
                currentCtrl.AttachPilot(pilotVariants[selectedPilotIdx]);
            }
        }

        if (cameraFollow != null)
        {
            cameraFollow.target = currentAirplaneObj.transform;
        }

        if (SkyZoneManager.Instance != null)
        {
            SkyZoneManager.Instance.airplaneTransform = currentAirplaneObj.transform;
        }
    }

    public void AddScore(int amount)
    {
        currentScore += amount;
        if (currentScore >= targetScore)
        {
            TriggerClear($"목표 점수({targetScore}점)를 달성하여 비행 임무를 완수했습니다!");
        }
    }

    public void NotifyNearMiss(int bonusScore, int combo)
    {
        currentScore += bonusScore;
        nearMissBanner = $"NEAR MISS! {combo}연속 아슬아슬 회피 (+{bonusScore}점 & 부스터 발동!)";
        bannerTimer = 2.0f;
    }

    public void CheckProgress(float currentX)
    {
        if (currentX >= goalDistanceX)
        {
            TriggerClear($"목표 비행 거리({goalDistanceX:F0}m) 대장정을 무사히 완주했습니다!");
        }
    }

    public void TriggerClear(string reason)
    {
        if (isGameEnded) return;
        isGameEnded = true;
        isCleared = true;
        endReason = reason;
    }

    public void TriggerGameOver(string reason)
    {
        if (isGameEnded) return;
        isGameEnded = true;
        isCleared = false;
        endReason = reason;
    }

    void OnGUI()
    {
        // 1. 출발 전 기종 + 조종사 선택 창
        if (!isStarted)
        {
            GUILayout.BeginArea(new Rect(20, 20, 660, 440), "4,000m 서바이벌 비행 준비 (코인=연료회복 / 급강하=무연료 가속)", GUI.skin.window);
            GUILayout.BeginHorizontal();

            // 좌측: 비행기 5종
            GUILayout.BeginVertical(GUILayout.Width(310));
            GUILayout.Label("<b>[1] 비행기 기종 (5종)</b>");
            if (airplaneVariants != null)
            {
                for (int i = 0; i < airplaneVariants.Length; i++)
                {
                    if (airplaneVariants[i] == null) continue;
                    AirplaneController c = airplaneVariants[i].GetComponent<AirplaneController>();
                    string text = (c != null && c.specData != null)
                        ? $"{c.specData.airplaneName}\n최고속도:{c.specData.maxSpeed} | 이륙:{c.specData.takeoffSpeed} | 양력:{c.specData.liftForce}"
                        : airplaneVariants[i].name;

                    GUI.backgroundColor = (i == selectedPlaneIdx) ? Color.cyan : Color.white;
                    if (GUILayout.Button(text, GUILayout.Height(50)))
                    {
                        selectedPlaneIdx = i;
                        SpawnPreview();
                    }
                }
            }
            GUILayout.EndVertical();

            GUILayout.Space(15);

            // 우측: 조종사 3종
            GUILayout.BeginVertical(GUILayout.Width(310));
            GUILayout.Label("<b>[2] 조종사 선택 (3종)</b>");
            if (pilotVariants != null)
            {
                for (int i = 0; i < pilotVariants.Length; i++)
                {
                    if (pilotVariants[i] == null) continue;
                    PilotController p = pilotVariants[i].GetComponent<PilotController>();
                    string text = (p != null && p.pilotData != null)
                        ? $"{p.pilotData.pilotName} (내구도:{p.pilotData.maxHealth})\n가속x{p.pilotData.accelMultiplier} | 선회x{p.pilotData.pitchMultiplier} | 점수x{p.pilotData.scoreMultiplier}"
                        : pilotVariants[i].name;

                    GUI.backgroundColor = (i == selectedPilotIdx) ? Color.yellow : Color.white;
                    if (GUILayout.Button(text, GUILayout.Height(65)))
                    {
                        selectedPilotIdx = i;
                        SpawnPreview();
                    }
                }
            }

            GUILayout.Space(20);
            GUI.backgroundColor = Color.green;
            if (GUILayout.Button("비행 출발! (Space: 추력 / 위·아래: 급강하·상승)", GUILayout.Height(65)))
            {
                isStarted = true;
                if (currentCtrl != null) currentCtrl.enabled = true;
            }
            GUILayout.EndVertical();

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
            return;
        }

        // 2. 비행 중 실시간 계기판 (HUD) + 연료 게이지 바
        if (currentCtrl != null)
        {
            float dist = Mathf.Max(0f, currentAirplaneObj.transform.position.x);
            float progressPct = Mathf.Clamp01(dist / goalDistanceX) * 100f;
            float fuelRatio = Mathf.Clamp01(currentCtrl.state.currentFuel / currentCtrl.state.maxFuel);
            string zoneText = (SkyZoneManager.Instance != null) ? SkyZoneManager.Instance.CurrentZoneName : "1구역: 맑은 평원 상공";

            GUILayout.BeginArea(new Rect(20, 20, 380, 235), "장거리 서바이벌 계기판 (HUD)", GUI.skin.window);
            GUILayout.Label($"<b>구역: <color=cyan>{zoneText}</color></b>");
            GUILayout.Label($"속도: {currentCtrl.state.currentSpeed:F1} / {currentCtrl.specData.maxSpeed:F0}  |  고도: {currentCtrl.state.currentAltitude:F1}m");
            GUILayout.Label($"비행거리: {dist:F0} / {goalDistanceX:F0} m ({progressPct:F1}%)  |  점수: {currentScore} / {targetScore}");
            GUILayout.Label($"기체 내구도: {currentCtrl.state.currentHealth}  |  회피 콤보: {currentCtrl.state.nearMissCombo}연속");

            // 연료 게이지 바 시각화
            GUILayout.Space(4);
            string fuelWarning = fuelRatio < 0.25f ? " <color=red>[연료 부족! 코인을 먹거나 급강하 활공!]</color>" : "";
            GUILayout.Label($"연료 (FUEL): {currentCtrl.state.currentFuel:F0}%{fuelWarning}");
            Rect barBg = GUILayoutUtility.GetRect(340, 18);
            GUI.color = Color.black;
            GUI.DrawTexture(barBg, Texture2D.whiteTexture);
            GUI.color = fuelRatio > 0.3f ? Color.green : Color.red;
            GUI.DrawTexture(new Rect(barBg.x + 2, barBg.y + 2, (barBg.width - 4) * fuelRatio, barBg.height - 4), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUILayout.Space(4);
            if (currentCtrl.state.boostTimer > 0f)
                GUILayout.Label("<color=cyan><b>★ NEAR MISS 부스터 가동 중! ★</b></color>");
            else
                GUILayout.Label(currentCtrl.state.isFlying ? "<color=lime>비행 중 (하강 시 무연료 가속 / 상승 시 추력)</color>" : "<color=yellow>활주로 가속 중 (Space 홀드)</color>");

            GUILayout.EndArea();
        }

        // Near Miss 중앙 상단 팝업 알림
        if (bannerTimer > 0f)
        {
            GUIStyle bannerStyle = new GUIStyle(GUI.skin.box);
            bannerStyle.fontSize = 18;
            bannerStyle.fontStyle = FontStyle.Bold;
            bannerStyle.normal.textColor = Color.yellow;
            GUI.Box(new Rect((Screen.width - 520) / 2f, 25, 520, 42), nearMissBanner, bannerStyle);
        }

        // 3. 게임 클리어 / 오버 결과창
        if (isGameEnded)
        {
            float w = 460f, h = 220f;
            GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h), isCleared ? "MISSION CLEAR!" : "GAME OVER", GUI.skin.window);
            GUILayout.Space(15);
            GUILayout.Label(endReason);
            GUILayout.Label($"최종 비행거리: {Mathf.Max(0f, currentAirplaneObj.transform.position.x):F0} m  |  최종 점수: {currentScore} 점");
            GUILayout.Space(20);
            GUI.backgroundColor = Color.cyan;
            if (GUILayout.Button("다시 시작 및 기종 재선택 (단축키: R)", GUILayout.Height(45)))
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            GUILayout.EndArea();
        }
    }

    private void OnDestroy()
    {
        restartAction?.Disable();
    }
}
