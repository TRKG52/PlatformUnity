using UnityEngine;

public class AirplaneSelector : MonoBehaviour
{
    [Header("5개 기종 Prefab Variant 목록")]
    public GameObject[] airplaneVariants;

    [Header("스폰 위치 및 카메라 연결")]
    public Transform spawnPoint;
    public CameraFollow2D cameraFollow;

    private GameObject currentAirplane;
    private int selectedIndex = 0;
    private bool isStarted = false;

    void Start()
    {
        if (spawnPoint == null)
        {
            GameObject sp = new GameObject("SpawnPoint");
            sp.transform.position = new Vector3(-5f, -1f, 0f);
            spawnPoint = sp.transform;
        }

        // 시작 시 첫 번째 기종 미리보기 스폰
        SpawnAirplane(0);
    }

    public void SpawnAirplane(int index)
    {
        if (airplaneVariants == null || airplaneVariants.Length == 0) return;

        selectedIndex = Mathf.Clamp(index, 0, airplaneVariants.Length - 1);

        if (currentAirplane != null)
        {
            Destroy(currentAirplane);
        }

        currentAirplane = Instantiate(airplaneVariants[selectedIndex], spawnPoint.position, Quaternion.identity);

        // 출발 전에는 물리 이동 대기
        AirplaneController controller = currentAirplane.GetComponent<AirplaneController>();
        if (controller != null)
        {
            controller.enabled = isStarted;
        }

        if (cameraFollow != null)
        {
            cameraFollow.target = currentAirplane.transform;
        }
    }

    // 출발 전 기종 선택 UI
    void OnGUI()
    {
        if (isStarted || airplaneVariants == null || airplaneVariants.Length == 0) return;

        GUILayout.BeginArea(new Rect(20, 20, 340, 360), "출발 전 비행기 기종 선택", GUI.skin.window);

        for (int i = 0; i < airplaneVariants.Length; i++)
        {
            if (airplaneVariants[i] == null) continue;

            AirplaneController ctrl = airplaneVariants[i].GetComponent<AirplaneController>();
            string label = (ctrl != null && ctrl.specData != null)
                ? $"{i + 1}. {ctrl.specData.airplaneName} (이륙속도: {ctrl.specData.takeoffSpeed})"
                : airplaneVariants[i].name;

            GUI.backgroundColor = (i == selectedIndex) ? Color.cyan : Color.white;
            if (GUILayout.Button(label, GUILayout.Height(38)))
            {
                SpawnAirplane(i);
            }
        }

        GUILayout.Space(15);
        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("이륙 준비 완료 (출발하기)", GUILayout.Height(45)))
        {
            isStarted = true;
            if (currentAirplane != null)
            {
                AirplaneController ctrl = currentAirplane.GetComponent<AirplaneController>();
                if (ctrl != null) ctrl.enabled = true;
            }
        }

        GUILayout.EndArea();
    }
}
