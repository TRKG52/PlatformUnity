using UnityEngine;
using UnityEditor;
using System.IO;

public class AirplaneSimulationBuilder : EditorWindow
{
    [MenuItem("Tools/2D Airplane/비행기 활주로 씬 및 프리팹 자동 생성")]
    public static void BuildAirplaneScene()
    {
        // 1. 활주로 (Runway) 생성 및 세팅
        GameObject runway = GameObject.Find("Runway");
        if (runway == null)
        {
            runway = new GameObject("Runway");
        }
        runway.transform.position = new Vector3(90f, -2f, 0f);
        runway.transform.localScale = new Vector3(200f, 1f, 1f);

        SpriteRenderer runwayRenderer = GetOrAddComponent<SpriteRenderer>(runway);
        runwayRenderer.sprite = CreateDefaultSquareSprite();
        runwayRenderer.color = new Color(0.25f, 0.25f, 0.28f, 1f); // 아스팔트 색상

        BoxCollider2D runwayCollider = GetOrAddComponent<BoxCollider2D>(runway);
        runwayCollider.isTrigger = false;

        // 2. 비행기 (Airplane) 생성 및 세팅
        GameObject airplane = GameObject.Find("Airplane");
        if (airplane == null)
        {
            airplane = new GameObject("Airplane");
        }
        airplane.transform.position = new Vector3(-5f, -1f, 0f);
        airplane.transform.rotation = Quaternion.identity;
        airplane.transform.localScale = new Vector3(1.5f, 1f, 1f);

        SpriteRenderer airplaneRenderer = GetOrAddComponent<SpriteRenderer>(airplane);
        airplaneRenderer.sprite = CreateDefaultTriangleSprite();
        airplaneRenderer.color = new Color(0.2f, 0.6f, 1f, 1f); // 파란색 기체

        Rigidbody2D rb = GetOrAddComponent<Rigidbody2D>(airplane);
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 1.5f;
        rb.constraints = RigidbodyConstraints2D.None; // 공중 회전을 위해 Z축 고정 해제

        BoxCollider2D airplaneCollider = GetOrAddComponent<BoxCollider2D>(airplane);
        airplaneCollider.isTrigger = false;

        // 런타임 컨트롤러 부착 (프로젝트 내에 AirplaneController.cs가 존재해야 함)
        AirplaneController controller = GetOrAddComponent<AirplaneController>(airplane);

        // 3. 비행기 프리팹 (Prefab) 자동 저장
        string prefabFolder = "Assets/Prefabs";
        if (!AssetDatabase.IsValidFolder(prefabFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Prefabs");
        }
        string prefabPath = prefabFolder + "/Airplane.prefab";
        
        // 기존 오브젝트를 프리팹으로 저장하고 씬의 오브젝트와 연결
        GameObject prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(airplane, prefabPath, InteractionMode.UserAction);

        // 4. 메인 카메라 (Main Camera) 세팅 및 타겟 연결
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            mainCam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        mainCam.orthographic = true;
        mainCam.orthographicSize = 6f;
        mainCam.transform.position = new Vector3(-1f, 0.5f, -10f);

        CameraFollow2D camFollow = GetOrAddComponent<CameraFollow2D>(mainCam.gameObject);
        camFollow.target = airplane.transform;

        // 씬 변경사항 저장 표시 및 하이라이트
        Selection.activeGameObject = airplane;
        EditorGUIUtility.PingObject(prefabAsset);

        Debug.Log("[자동 생성 완료] 활주로(Runway), 비행기(Airplane), 메인 카메라 세팅 및 'Assets/Prefabs/Airplane.prefab' 저장이 완료되었습니다!");
    }

    private static T GetOrAddComponent<T>(GameObject obj) where T : Component
    {
        T comp = obj.GetComponent<T>();
        if (comp == null)
        {
            comp = obj.AddComponent<T>();
        }
        return comp;
    }

    // 내장 스프라이트가 없을 경우를 대비한 흰색 사각형 스프라이트 생성
    private static Sprite CreateDefaultSquareSprite()
    {
        Texture2D tex = new Texture2D(32, 32);
        Color[] colors = new Color[32 * 32];
        for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
        tex.SetPixels(colors);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f);
    }

    // 오른쪽을 향하는 비행기 모양의 삼각형 스프라이트 생성
    private static Sprite CreateDefaultTriangleSprite()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        tex.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 오른쪽 꼭짓점 (size, size/2)를 향하는 이등변 삼각형 판별
                float halfHeight = (size / 2f) * (1f - (float)x / size);
                if (Mathf.Abs(y - size / 2f) <= halfHeight)
                {
                    tex.SetPixel(x, y, Color.white);
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
    }
}
