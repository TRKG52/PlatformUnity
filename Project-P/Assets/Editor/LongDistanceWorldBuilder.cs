using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class LongDistanceWorldBuilder : EditorWindow
{
    [MenuItem("Tools/2D Airplane/4,000m 장거리 3단계 구역 맵 확장 적용")]
    public static void BuildLongDistanceWorld()
    {
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            EditorUtility.DisplayDialog("알림", "먼저 '전체 완성 게임 자동 생성'을 실행하여 기본 프리팹과 GameManager를 생성해 주세요.", "확인");
            return;
        }

        // 기존 WorldProps 정리 후 4,000m 규모로 재구성
        GameObject oldProps = GameObject.Find("WorldProps");
        if (oldProps != null) DestroyImmediate(oldProps);

        GameObject propsRoot = new GameObject("WorldProps");

        // 기존 생성된 프리팹 로드
        GameObject bgCloud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/Prop_BgCloud.prefab");
        GameObject coin = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/Prop_StarCoin.prefab");
        GameObject storm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/Prop_StormCloud.prefab");
        GameObject blimp = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Props/Prop_HazardBlimp.prefab");
        Sprite sq = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Shape_Square.png");
        Sprite cir = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Shape_Circle.png");

        // 1. SkyZoneManager 세팅
        SkyZoneManager zoneMgr = gm.gameObject.GetComponent<SkyZoneManager>() ?? gm.gameObject.AddComponent<SkyZoneManager>();
        zoneMgr.targetCamera = Camera.main;
        zoneMgr.stormZoneStartX = 1200f;
        zoneMgr.stratosphereStartX = 2600f;

        // 2. GameManager 목표 거리 4,000m / 목표 점수 3,000점 상향
        gm.goalDistanceX = 4000f;
        gm.targetScore = 3000;

        // 3. 구간별(0 ~ 4,000m) 오브젝트 자동 배치
        // [1구역: 0 ~ 1,200m 평원 상공]
        if (cir != null)
        {
            CreateDecor(propsRoot.transform, "Zone1_Sun", cir, new Color(1f, 0.92f, 0.4f), new Vector3(45f, 15f, 10f), new Vector3(6f, 6f, 1f), -10);
        }

        for (float x = 80f; x < 3950f; x += 38f)
        {
            // 배경 구름 (1~2구역 주로 배치)
            if (bgCloud != null && x < 2700f)
            {
                GameObject c = (GameObject)PrefabUtility.InstantiatePrefab(bgCloud, propsRoot.transform);
                c.transform.position = new Vector3(x, Random.Range(6f, 22f), 5f);
            }

            // 코인 배치 (구역이 올라갈수록 고도가 높아짐)
            if (coin != null)
            {
                float baseAlt = (x < 1200f) ? 6f : (x < 2600f ? 12f : 20f);
                float waveY = baseAlt + Mathf.Sin(x * 0.03f) * 5f;
                GameObject cObj = (GameObject)PrefabUtility.InstantiatePrefab(coin, propsRoot.transform);
                cObj.transform.position = new Vector3(x + 10f, waveY, 0f);
            }
        }

        // [2구역: 1,200 ~ 2,600m 폭풍 구역 - 먹구름 & 비행선 집중]
        for (float x = 1220f; x < 2580f; x += 95f)
        {
            if (storm != null)
            {
                GameObject s = (GameObject)PrefabUtility.InstantiatePrefab(storm, propsRoot.transform);
                s.transform.position = new Vector3(x, Random.Range(5f, 18f), 0f);
            }
            if (blimp != null && ((int)x % 2 == 0))
            {
                GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(blimp, propsRoot.transform);
                b.transform.position = new Vector3(x + 45f, Random.Range(7f, 20f), 0f);
            }
        }

        // [3구역: 2,600 ~ 4,000m 성층권 - 별(원형 장식) + 고고도 고속 비행선]
        for (float x = 2620f; x < 3960f; x += 65f)
        {
            if (cir != null)
            {
                CreateDecor(propsRoot.transform, "Star", cir, new Color(1f, 1f, 0.85f, 0.8f), new Vector3(x, Random.Range(12f, 34f), 8f), new Vector3(0.35f, 0.35f, 1f), -8);
            }
            if (blimp != null && ((int)x % 130 == 0))
            {
                GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(blimp, propsRoot.transform);
                b.transform.position = new Vector3(x, Random.Range(15f, 28f), 0f);
                SkyProp sp = b.GetComponent<SkyProp>();
                if (sp != null) sp.moveSpeed = 4.5f; // 성층권에서는 더 빠른 적 비행선
            }
        }

        // 4. 구역 경계선 및 4,000m 최종 결승선 표시
        if (sq != null)
        {
            CreateDecor(propsRoot.transform, "Zone2_BorderLine", sq, new Color(1f, 0.6f, 0.1f, 0.3f), new Vector3(1200f, 15f, 1f), new Vector3(0.5f, 50f, 1f), -2);
            CreateDecor(propsRoot.transform, "Zone3_BorderLine", sq, new Color(0.5f, 0.3f, 1f, 0.3f), new Vector3(2600f, 15f, 1f), new Vector3(0.5f, 50f, 1f), -2);
            CreateDecor(propsRoot.transform, "FinalGoalLine_4000m", sq, new Color(0.1f, 1f, 0.3f, 0.6f), new Vector3(4000f, 18f, 1f), new Vector3(1.2f, 60f, 1f), -2);
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[4,000m 장거리 3단계 구역 맵 확장 완료] 1구역(평원) -> 2구역(폭풍) -> 3구역(성층권) 및 4,000m 결승선 배치가 완료되었습니다!");
    }

    private static void CreateDecor(Transform parent, string name, Sprite sprite, Color color, Vector3 pos, Vector3 scale, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
        obj.transform.localScale = scale;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
    }
}
