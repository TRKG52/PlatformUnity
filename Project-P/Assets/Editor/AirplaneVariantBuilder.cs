using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class AirplaneVariantBuilder : EditorWindow
{
    [MenuItem("Tools/2D Airplane/5개 기종 SO 및 Prefab Variant + 씬 자동 구성")]
    public static void BuildAllVariants()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Variants");
        EnsureFolder("Assets/Art");

        // 스프라이트를 에셋 파일로 저장해 프리팹 참조가 유지되도록 처리
        Sprite sq = SaveSpriteAsset(CreateSquareTexture(), "Assets/Art/Shape_Square.png", 32f);
        Sprite tri = SaveSpriteAsset(CreateTriangleTexture(), "Assets/Art/Shape_Triangle.png", 64f);
        Sprite cir = SaveSpriteAsset(CreateCircleTexture(), "Assets/Art/Shape_Circle.png", 64f);

        // 1. Original Base Prefab 생성
        GameObject baseObj = new GameObject("BaseAirplane");
        Rigidbody2D rb = baseObj.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.5f;
        rb.constraints = RigidbodyConstraints2D.None;

        BoxCollider2D col = baseObj.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.8f, 0.7f);
        baseObj.AddComponent<AirplaneController>();

        string basePrefabPath = "Assets/Prefabs/BaseAirplane.prefab";
        GameObject basePrefab = PrefabUtility.SaveAsPrefabAsset(baseObj, basePrefabPath);
        DestroyImmediate(baseObj);

        // 2. 5가지 기종 정의
        var configs = new[]
        {
            new { id = "01_Trainer",    name = "훈련기 (Trainer)",     max = 20f, acc = 11f, dec = 4f, to = 8f,  lift = 16f, pitch = 95f,  grav = 1.2f, c1 = new Color(1f, 0.85f, 0.2f), c2 = Color.black, style = 0 },
            new { id = "02_LightPlane", name = "경비행기 (LightPlane)", max = 24f, acc = 12f, dec = 4f, to = 10f, lift = 20f, pitch = 120f, grav = 1.3f, c1 = new Color(0.3f, 0.8f, 1f), c2 = Color.white, style = 1 },
            new { id = "03_Airliner",   name = "여객기 (Airliner)",     max = 30f, acc = 8f,  dec = 3f, to = 16f, lift = 22f, pitch = 65f,  grav = 1.8f, c1 = Color.white,               c2 = new Color(0.1f, 0.3f, 0.8f), style = 2 },
            new { id = "04_FighterJet", name = "전투기 (FighterJet)",   max = 40f, acc = 18f, dec = 5f, to = 15f, lift = 24f, pitch = 135f, grav = 1.5f, c1 = new Color(0.45f, 0.5f, 0.55f), c2 = new Color(1f, 0.3f, 0.1f), style = 3 },
            new { id = "05_StuntPlane", name = "곡예기 (StuntPlane)",   max = 26f, acc = 14f, dec = 5f, to = 9f,  lift = 26f, pitch = 150f, grav = 1.2f, c1 = new Color(0.95f, 0.2f, 0.2f), c2 = Color.yellow, style = 4 }
        };

        GameObject[] variantPrefabs = new GameObject[configs.Length];

        for (int i = 0; i < configs.Length; i++)
        {
            var cfg = configs[i];

            // SO 에셋 생성
            AirplaneSpecData so = ScriptableObject.CreateInstance<AirplaneSpecData>();
            so.airplaneName = cfg.name;
            so.maxSpeed = cfg.max;
            so.acceleration = cfg.acc;
            so.deceleration = cfg.dec;
            so.takeoffSpeed = cfg.to;
            so.liftForce = cfg.lift;
            so.pitchSpeed = cfg.pitch;
            so.gravityScale = cfg.grav;

            string soPath = $"Assets/Data/Spec_{cfg.id}.asset";
            AssetDatabase.CreateAsset(so, soPath);

            // BaseAirplane 기반 Prefab Variant 생성
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.name = $"Airplane_{cfg.id}";
            instance.GetComponent<AirplaneController>().specData = so;

            BuildVisualParts(instance.transform, cfg.style, cfg.c1, cfg.c2, sq, tri, cir);

            string variantPath = $"Assets/Prefabs/Variants/Airplane_{cfg.id}.prefab";
            variantPrefabs[i] = PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
            DestroyImmediate(instance);
        }

        // 3. 씬 전체 구성 (기존 단일 비행기 제거, 활주로, 카메라, 선택 매니저 배치)
        SetupSceneWithSelector(variantPrefabs, sq);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

        Debug.Log("[씬 및 프리팹 구성 완료] 5개 기종 SO, Prefab Variant, 활주로, 스폰포인트, 선택 매니저 구성이 완료되었습니다!");
    }

    private static void BuildVisualParts(Transform parent, int style, Color c1, Color c2, Sprite sq, Sprite tri, Sprite cir)
    {
        switch (style)
        {
            case 0: // 훈련기
                AddPart(parent, "Body", sq, c1, new Vector3(0f, 0f, 0f), new Vector3(1.4f, 0.45f, 1f), 0f);
                AddPart(parent, "Nose", tri, c2, new Vector3(0.95f, 0f, 0f), new Vector3(0.5f, 0.45f, 1f), 0f);
                AddPart(parent, "Tail", tri, c2, new Vector3(-0.6f, 0.35f, 0f), new Vector3(0.4f, 0.4f, 1f), 0f);
                break;
            case 1: // 경비행기
                AddPart(parent, "Body", cir, c1, new Vector3(0f, 0f, 0f), new Vector3(1.5f, 0.6f, 1f), 0f);
                AddPart(parent, "Wing", sq, c2, new Vector3(0.1f, 0.15f, 0f), new Vector3(0.6f, 0.15f, 1f), 0f);
                AddPart(parent, "Propeller", sq, Color.black, new Vector3(0.8f, 0f, 0f), new Vector3(0.1f, 0.7f, 1f), 0f);
                break;
            case 2: // 여객기
                AddPart(parent, "Body", sq, c1, new Vector3(0f, 0f, 0f), new Vector3(2.4f, 0.55f, 1f), 0f);
                AddPart(parent, "Nose", cir, c1, new Vector3(1.2f, -0.05f, 0f), new Vector3(0.5f, 0.45f, 1f), 0f);
                AddPart(parent, "Tail", tri, c2, new Vector3(-1.0f, 0.45f, 0f), new Vector3(0.5f, 0.6f, 1f), 0f);
                AddPart(parent, "Stripe", sq, c2, new Vector3(0f, 0.05f, 0f), new Vector3(2.2f, 0.1f, 1f), 0f);
                break;
            case 3: // 전투기
                AddPart(parent, "Fuselage", tri, c1, new Vector3(0.2f, 0f, 0f), new Vector3(2.2f, 0.5f, 1f), 0f);
                AddPart(parent, "DeltaWing", tri, c1, new Vector3(-0.2f, 0.1f, 0f), new Vector3(1.0f, 0.7f, 1f), 0f);
                AddPart(parent, "Thruster", cir, c2, new Vector3(-1.0f, 0f, 0f), new Vector3(0.35f, 0.25f, 1f), 0f);
                break;
            case 4: // 곡예기
                AddPart(parent, "Body", sq, c1, new Vector3(0f, 0f, 0f), new Vector3(1.3f, 0.4f, 1f), 0f);
                AddPart(parent, "TopWing", sq, c2, new Vector3(0.1f, 0.35f, 0f), new Vector3(0.7f, 0.12f, 1f), 0f);
                AddPart(parent, "BottomWing", sq, c2, new Vector3(0.1f, -0.25f, 0f), new Vector3(0.7f, 0.12f, 1f), 0f);
                AddPart(parent, "Nose", tri, c1, new Vector3(0.85f, 0f, 0f), new Vector3(0.4f, 0.4f, 1f), 0f);
                break;
        }
    }

    private static void AddPart(Transform parent, string name, Sprite sprite, Color color, Vector3 localPos, Vector3 localScale, float rotZ)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
    }

    private static void SetupSceneWithSelector(GameObject[] variants, Sprite sq)
    {
        GameObject oldAirplane = GameObject.Find("Airplane");
        if (oldAirplane != null) DestroyImmediate(oldAirplane);

        GameObject runway = GameObject.Find("Runway") ?? new GameObject("Runway");
        runway.transform.position = new Vector3(120f, -2f, 0f);
        runway.transform.localScale = new Vector3(260f, 1f, 1f);
        SpriteRenderer rSr = runway.GetComponent<SpriteRenderer>() ?? runway.AddComponent<SpriteRenderer>();
        rSr.sprite = sq;
        rSr.color = new Color(0.25f, 0.25f, 0.28f);
        if (runway.GetComponent<BoxCollider2D>() == null) runway.AddComponent<BoxCollider2D>();

        GameObject spawnPoint = GameObject.Find("SpawnPoint") ?? new GameObject("SpawnPoint");
        spawnPoint.transform.position = new Vector3(-5f, -1f, 0f);

        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.55f, 0.8f, 0.98f);
        cam.transform.position = new Vector3(-1f, 0.5f, -10f);
        CameraFollow2D follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();

        GameObject manager = GameObject.Find("GameManager") ?? new GameObject("GameManager");
        AirplaneSelector selector = manager.GetComponent<AirplaneSelector>() ?? manager.AddComponent<AirplaneSelector>();
        selector.airplaneVariants = variants;
        selector.spawnPoint = spawnPoint.transform;
        selector.cameraFollow = follow;

        Selection.activeGameObject = manager;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int lastSlash = path.LastIndexOf('/');
        if (lastSlash > 0)
        {
            string parent = path.Substring(0, lastSlash);
            string folder = path.Substring(lastSlash + 1);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }

    private static Sprite SaveSpriteAsset(Texture2D tex, string assetPath, float pixelsPerUnit)
    {
        byte[] bytes = tex.EncodeToPNG();
        File.WriteAllBytes(assetPath, bytes);
        AssetDatabase.ImportAsset(assetPath);

        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
    }

    private static Texture2D CreateSquareTexture()
    {
        Texture2D tex = new Texture2D(32, 32);
        Color[] cols = new Color[32 * 32];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateTriangleTexture()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Mathf.Abs(y - size / 2f) <= (size / 2f) * (1f - (float)x / size) ? Color.white : Color.clear);
        tex.Apply();
        return tex;
    }

    private static Texture2D CreateCircleTexture()
    {
        int size = 64;
        Texture2D tex = new Texture2D(size, size);
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), new Vector2(r, r)) <= r ? Color.white : Color.clear);
        tex.Apply();
        return tex;
    }
}
