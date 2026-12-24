using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;

public class CompleteGameBuilder : EditorWindow
{
    [MenuItem("Tools/2D Airplane/전체 완성 게임 자동 생성 (비행기5 + 조종사3 + 하늘Props + 씬)")]
    public static void BuildCompleteGame()
    {
        EnsureFolder("Assets/Data");
        EnsureFolder("Assets/Data/Airplanes");
        EnsureFolder("Assets/Data/Pilots");
        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Prefabs/Airplanes");
        EnsureFolder("Assets/Prefabs/Pilots");
        EnsureFolder("Assets/Prefabs/Props");
        EnsureFolder("Assets/Art");

        // 기본 도형 텍스처 및 스프라이트 에셋 생성
        Sprite sq = SaveSpriteAsset(CreateSquareTexture(), "Assets/Art/Shape_Square.png", 32f);
        Sprite tri = SaveSpriteAsset(CreateTriangleTexture(), "Assets/Art/Shape_Triangle.png", 64f);
        Sprite cir = SaveSpriteAsset(CreateCircleTexture(), "Assets/Art/Shape_Circle.png", 64f);

        // 1. Original BaseAirplane Prefab (조종석 CockpitPoint 포함)
        GameObject basePlane = new GameObject("BaseAirplane");
        Rigidbody2D rb = basePlane.AddComponent<Rigidbody2D>();
        rb.gravityScale = 1.5f;
        rb.constraints = RigidbodyConstraints2D.None;
        BoxCollider2D col = basePlane.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.8f, 0.7f);

        GameObject cockpit = new GameObject("CockpitPoint");
        cockpit.transform.SetParent(basePlane.transform, false);
        cockpit.transform.localPosition = new Vector3(0.15f, 0.25f, 0f);

        AirplaneController baseCtrl = basePlane.AddComponent<AirplaneController>();
        baseCtrl.cockpitPoint = cockpit.transform;

        GameObject basePlanePrefab = PrefabUtility.SaveAsPrefabAsset(basePlane, "Assets/Prefabs/Airplanes/BaseAirplane.prefab");
        DestroyImmediate(basePlane);

        // 2. 5개 비행기 SO + Prefab Variant 생성
        var planeConfigs = new[]
        {
            new { id = "01_Trainer",    name = "훈련기 (Trainer)",     max = 22f, acc = 11f, dec = 4f, to = 8f,  lift = 18f, pitch = 95f,  grav = 1.2f, c1 = new Color(1f, 0.85f, 0.2f), c2 = Color.black, style = 0 },
            new { id = "02_LightPlane", name = "경비행기 (LightPlane)", max = 26f, acc = 13f, dec = 4f, to = 10f, lift = 21f, pitch = 120f, grav = 1.3f, c1 = new Color(0.3f, 0.8f, 1f), c2 = Color.white, style = 1 },
            new { id = "03_Airliner",   name = "여객기 (Airliner)",     max = 32f, acc = 9f,  dec = 3f, to = 15f, lift = 24f, pitch = 70f,  grav = 1.7f, c1 = Color.white,               c2 = new Color(0.1f, 0.3f, 0.8f), style = 2 },
            new { id = "04_FighterJet", name = "전투기 (FighterJet)",   max = 42f, acc = 19f, dec = 5f, to = 14f, lift = 26f, pitch = 135f, grav = 1.5f, c1 = new Color(0.45f, 0.5f, 0.55f), c2 = new Color(1f, 0.3f, 0.1f), style = 3 },
            new { id = "05_StuntPlane", name = "곡예기 (StuntPlane)",   max = 28f, acc = 15f, dec = 5f, to = 9f,  lift = 28f, pitch = 150f, grav = 1.2f, c1 = new Color(0.95f, 0.2f, 0.2f), c2 = Color.yellow, style = 4 }
        };

        GameObject[] planeVariants = new GameObject[planeConfigs.Length];
        for (int i = 0; i < planeConfigs.Length; i++)
        {
            var cfg = planeConfigs[i];
            AirplaneSpecData so = ScriptableObject.CreateInstance<AirplaneSpecData>();
            so.airplaneName = cfg.name;
            so.maxSpeed = cfg.max;
            so.acceleration = cfg.acc;
            so.deceleration = cfg.dec;
            so.takeoffSpeed = cfg.to;
            so.liftForce = cfg.lift;
            so.pitchSpeed = cfg.pitch;
            so.gravityScale = cfg.grav;
            AssetDatabase.CreateAsset(so, $"Assets/Data/Airplanes/Spec_{cfg.id}.asset");

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(basePlanePrefab);
            inst.name = $"Airplane_{cfg.id}";
            inst.GetComponent<AirplaneController>().specData = so;
            BuildAirplaneVisual(inst.transform, cfg.style, cfg.c1, cfg.c2, sq, tri, cir);

            planeVariants[i] = PrefabUtility.SaveAsPrefabAsset(inst, $"Assets/Prefabs/Airplanes/Airplane_{cfg.id}.prefab");
            DestroyImmediate(inst);
        }

        // 3. Original BasePilot Prefab 및 3개 조종사 SO + Prefab Variant 생성
        GameObject basePilot = new GameObject("BasePilot");
        basePilot.AddComponent<PilotController>();
        GameObject basePilotPrefab = PrefabUtility.SaveAsPrefabAsset(basePilot, "Assets/Prefabs/Pilots/BasePilot.prefab");
        DestroyImmediate(basePilot);

        var pilotConfigs = new[]
        {
            new { id = "01_Rookie",  name = "신입 조종사 (안정형)",   accM = 1.0f, pitchM = 1.0f, scoreM = 1.0f, hp = 3, helmet = new Color(0.2f, 0.7f, 0.3f), scarf = Color.white },
            new { id = "02_Ace",     name = "에이스 파일럿 (기동형)", accM = 1.25f, pitchM = 1.3f, scoreM = 1.1f, hp = 2, helmet = new Color(0.9f, 0.2f, 0.2f), scarf = Color.yellow },
            new { id = "03_Hunter",  name = "트레저 헌터 (점수형)", accM = 1.1f, pitchM = 1.15f, scoreM = 1.5f, hp = 2, helmet = new Color(0.2f, 0.4f, 0.9f), scarf = Color.cyan }
        };

        GameObject[] pilotVariants = new GameObject[pilotConfigs.Length];
        for (int i = 0; i < pilotConfigs.Length; i++)
        {
            var pCfg = pilotConfigs[i];
            PilotData pSo = ScriptableObject.CreateInstance<PilotData>();
            pSo.pilotName = pCfg.name;
            pSo.accelMultiplier = pCfg.accM;
            pSo.pitchMultiplier = pCfg.pitchM;
            pSo.scoreMultiplier = pCfg.scoreM;
            pSo.maxHealth = pCfg.hp;
            AssetDatabase.CreateAsset(pSo, $"Assets/Data/Pilots/Pilot_{pCfg.id}.asset");

            GameObject pInst = (GameObject)PrefabUtility.InstantiatePrefab(basePilotPrefab);
            pInst.name = $"Pilot_{pCfg.id}";
            pInst.GetComponent<PilotController>().pilotData = pSo;

            // 기본 도형 조종사 외형 (머리 원 + 고글 사각형 + 머플러 삼각형)
            AddPart(pInst.transform, "Head", cir, pCfg.helmet, Vector3.zero, new Vector3(0.32f, 0.32f, 1f), 0f, 5);
            AddPart(pInst.transform, "Goggles", sq, Color.black, new Vector3(0.08f, 0.04f, 0f), new Vector3(0.18f, 0.08f, 1f), 0f, 6);
            AddPart(pInst.transform, "Scarf", tri, pCfg.scarf, new Vector3(-0.22f, -0.05f, 0f), new Vector3(0.28f, 0.12f, 1f), 180f, 4);

            pilotVariants[i] = PrefabUtility.SaveAsPrefabAsset(pInst, $"Assets/Prefabs/Pilots/Pilot_{pCfg.id}.prefab");
            DestroyImmediate(pInst);
        }

        // 4. 하늘 배경 및 상호작용 Props 프리팹 4종 생성
        GameObject bgCloudPrefab = CreateBgCloudPrefab(cir);
        GameObject coinPrefab = CreateCoinPrefab(cir);
        GameObject stormPrefab = CreateStormCloudPrefab(cir);
        GameObject blimpPrefab = CreateBlimpPrefab(cir, tri, sq);

        // 5. 씬 구성 및 월드 Props 배치
        BuildWorldScene(planeVariants, pilotVariants, bgCloudPrefab, coinPrefab, stormPrefab, blimpPrefab, sq, cir, tri);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[전체 게임 생성 완료] 비행기 5종, 조종사 3종, 하늘 배경/코인/장애물 Props 프리팹 및 스테이지 배치가 완료되었습니다!");
    }

    private static GameObject CreateBgCloudPrefab(Sprite cir)
    {
        GameObject cloud = new GameObject("Prop_BgCloud");
        AddPart(cloud.transform, "C1", cir, new Color(1f, 1f, 1f, 0.85f), new Vector3(0f, 0f, 0f), new Vector3(2.2f, 1.2f, 1f), 0f, -5);
        AddPart(cloud.transform, "C2", cir, new Color(1f, 1f, 1f, 0.85f), new Vector3(-0.9f, -0.15f, 0f), new Vector3(1.5f, 0.9f, 1f), 0f, -5);
        AddPart(cloud.transform, "C3", cir, new Color(1f, 1f, 1f, 0.85f), new Vector3(0.95f, -0.1f, 0f), new Vector3(1.6f, 1.0f, 1f), 0f, -5);
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(cloud, "Assets/Prefabs/Props/Prop_BgCloud.prefab");
        DestroyImmediate(cloud);
        return prefab;
    }

    private static GameObject CreateCoinPrefab(Sprite cir)
    {
        GameObject coin = new GameObject("Prop_StarCoin");
        CircleCollider2D col = coin.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.45f;

        SkyProp prop = coin.AddComponent<SkyProp>();
        prop.propType = SkyProp.PropType.Coin;
        prop.value = 150;

        AddPart(coin.transform, "Outer", cir, new Color(1f, 0.85f, 0.1f), Vector3.zero, new Vector3(0.8f, 0.8f, 1f), 0f, 2);
        AddPart(coin.transform, "Inner", cir, new Color(1f, 0.98f, 0.6f), Vector3.zero, new Vector3(0.45f, 0.45f, 1f), 0f, 3);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(coin, "Assets/Prefabs/Props/Prop_StarCoin.prefab");
        DestroyImmediate(coin);
        return prefab;
    }

    private static GameObject CreateStormCloudPrefab(Sprite cir)
    {
        GameObject storm = new GameObject("Prop_StormCloud");
        CircleCollider2D col = storm.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 1.1f;

        SkyProp prop = storm.AddComponent<SkyProp>();
        prop.propType = SkyProp.PropType.StormCloud;

        Color dark = new Color(0.28f, 0.3f, 0.35f, 0.95f);
        AddPart(storm.transform, "S1", cir, dark, Vector3.zero, new Vector3(2.4f, 1.4f, 1f), 0f, 2);
        AddPart(storm.transform, "S2", cir, dark, new Vector3(-0.9f, -0.1f, 0f), new Vector3(1.6f, 1.1f, 1f), 0f, 2);
        AddPart(storm.transform, "S3", cir, dark, new Vector3(0.9f, -0.1f, 0f), new Vector3(1.6f, 1.1f, 1f), 0f, 2);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(storm, "Assets/Prefabs/Props/Prop_StormCloud.prefab");
        DestroyImmediate(storm);
        return prefab;
    }

    private static GameObject CreateBlimpPrefab(Sprite cir, Sprite tri, Sprite sq)
    {
        GameObject blimp = new GameObject("Prop_HazardBlimp");
        BoxCollider2D col = blimp.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(2.2f, 1.0f);

        SkyProp prop = blimp.AddComponent<SkyProp>();
        prop.propType = SkyProp.PropType.HazardBlimp;
        prop.moveSpeed = 2.5f; // 왼쪽으로 천천히 비행

        AddPart(blimp.transform, "Balloon", cir, new Color(0.85f, 0.2f, 0.2f), Vector3.zero, new Vector3(2.4f, 1.1f, 1f), 0f, 2);
        AddPart(blimp.transform, "TailFin", tri, Color.black, new Vector3(1.2f, 0f, 0f), new Vector3(0.6f, 0.8f, 1f), 180f, 1);
        AddPart(blimp.transform, "Gondola", sq, Color.gray, new Vector3(0f, -0.6f, 0f), new Vector3(0.8f, 0.25f, 1f), 0f, 1);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(blimp, "Assets/Prefabs/Props/Prop_HazardBlimp.prefab");
        DestroyImmediate(blimp);
        return prefab;
    }

    private static void BuildWorldScene(
        GameObject[] planeVariants, GameObject[] pilotVariants,
        GameObject bgCloud, GameObject coin, GameObject storm, GameObject blimp,
        Sprite sq, Sprite cir, Sprite tri)
    {
        // 기존 오브젝트 정리
        string[] cleanup = { "Airplane", "Runway", "SpawnPoint", "GameManager", "WorldProps" };
        foreach (string objName in cleanup)
        {
            GameObject found = GameObject.Find(objName);
            if (found != null) DestroyImmediate(found);
        }

        // 1. 활주로 (X: -10 ~ 130)
        GameObject runway = new GameObject("Runway");
        runway.transform.position = new Vector3(60f, -2f, 0f);
        runway.transform.localScale = new Vector3(140f, 1f, 1f);
        SpriteRenderer rSr = runway.AddComponent<SpriteRenderer>();
        rSr.sprite = sq;
        rSr.color = new Color(0.22f, 0.22f, 0.25f);
        runway.AddComponent<BoxCollider2D>();

        // 2. 스폰 포인트
        GameObject spawnPoint = new GameObject("SpawnPoint");
        spawnPoint.transform.position = new Vector3(-5f, -1f, 0f);

        // 3. 하늘 배경 및 게임 Props 배치 컨테이너
        GameObject propsRoot = new GameObject("WorldProps");

        // 태양 배경
        AddPart(propsRoot.transform, "Bg_Sun", cir, new Color(1f, 0.92f, 0.4f), new Vector3(35f, 14f, 10f), new Vector3(5f, 5f, 1f), 0f, -10);

        // 배경 구름 (X: 10 ~ 330 구간)
        for (int i = 0; i < 18; i++)
        {
            float x = 10f + i * 18f;
            float y = (i % 3 == 0) ? 7f : (i % 3 == 1 ? 11f : 15f);
            GameObject c = (GameObject)PrefabUtility.InstantiatePrefab(bgCloud, propsRoot.transform);
            c.transform.position = new Vector3(x, y, 5f);
        }

        // 코인 배치 (상승 궤적 및 고고도 보너스 라인)
        for (int i = 0; i < 16; i++)
        {
            float x = 55f + i * 16f;
            float y = 2f + Mathf.Sin(i * 0.6f) * 4f + (i * 0.45f);
            GameObject c = (GameObject)PrefabUtility.InstantiatePrefab(coin, propsRoot.transform);
            c.transform.position = new Vector3(x, y, 0f);
        }

        // 방해요인 1: 먹구름 배치
        Vector2[] stormPositions = {
            new Vector2(95f, 5f), new Vector2(145f, 9f), new Vector2(195f, 6f),
            new Vector2(245f, 11f), new Vector2(285f, 8f)
        };
        foreach (Vector2 pos in stormPositions)
        {
            GameObject s = (GameObject)PrefabUtility.InstantiatePrefab(storm, propsRoot.transform);
            s.transform.position = new Vector3(pos.x, pos.y, 0f);
        }

        // 방해요인 2: 이동형 비행선 배치
        Vector2[] blimpPositions = {
            new Vector2(130f, 4f), new Vector2(185f, 10f), new Vector2(240f, 6f), new Vector2(300f, 12f)
        };
        foreach (Vector2 pos in blimpPositions)
        {
            GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(blimp, propsRoot.transform);
            b.transform.position = new Vector3(pos.x, pos.y, 0f);
        }

        // 결승선 표시 (X = 320)
        AddPart(propsRoot.transform, "GoalLine", sq, new Color(0.2f, 1f, 0.3f, 0.4f), new Vector3(320f, 10f, 1f), new Vector3(0.5f, 30f, 1f), 0f, -2);

        // 4. 메인 카메라 설정
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
        }
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.backgroundColor = new Color(0.52f, 0.8f, 0.98f);
        cam.transform.position = new Vector3(-1f, 0.5f, -10f);
        CameraFollow2D follow = cam.GetComponent<CameraFollow2D>() ?? cam.gameObject.AddComponent<CameraFollow2D>();

        // 5. GameManager 배치 및 연결
        GameObject gmObj = new GameObject("GameManager");
        GameManager gm = gmObj.AddComponent<GameManager>();
        gm.airplaneVariants = planeVariants;
        gm.pilotVariants = pilotVariants;
        gm.spawnPoint = spawnPoint.transform;
        gm.cameraFollow = follow;
        gm.targetScore = 1000;
        gm.goalDistanceX = 320f;

        Selection.activeGameObject = gmObj;
    }

    private static void BuildAirplaneVisual(Transform parent, int style, Color c1, Color c2, Sprite sq, Sprite tri, Sprite cir)
    {
        switch (style)
        {
            case 0:
                AddPart(parent, "Body", sq, c1, Vector3.zero, new Vector3(1.4f, 0.45f, 1f), 0f, 1);
                AddPart(parent, "Nose", tri, c2, new Vector3(0.95f, 0f, 0f), new Vector3(0.5f, 0.45f, 1f), 0f, 1);
                AddPart(parent, "Tail", tri, c2, new Vector3(-0.6f, 0.35f, 0f), new Vector3(0.4f, 0.4f, 1f), 0f, 1);
                break;
            case 1:
                AddPart(parent, "Body", cir, c1, Vector3.zero, new Vector3(1.5f, 0.6f, 1f), 0f, 1);
                AddPart(parent, "Wing", sq, c2, new Vector3(0.1f, 0.15f, 0f), new Vector3(0.6f, 0.15f, 1f), 0f, 2);
                AddPart(parent, "Propeller", sq, Color.black, new Vector3(0.8f, 0f, 0f), new Vector3(0.1f, 0.7f, 1f), 0f, 2);
                break;
            case 2:
                AddPart(parent, "Body", sq, c1, Vector3.zero, new Vector3(2.4f, 0.55f, 1f), 0f, 1);
                AddPart(parent, "Nose", cir, c1, new Vector3(1.2f, -0.05f, 0f), new Vector3(0.5f, 0.45f, 1f), 0f, 1);
                AddPart(parent, "Tail", tri, c2, new Vector3(-1.0f, 0.45f, 0f), new Vector3(0.5f, 0.6f, 1f), 0f, 1);
                AddPart(parent, "Stripe", sq, c2, new Vector3(0f, 0.05f, 0f), new Vector3(2.2f, 0.1f, 1f), 0f, 2);
                break;
            case 3:
                AddPart(parent, "Fuselage", tri, c1, new Vector3(0.2f, 0f, 0f), new Vector3(2.2f, 0.5f, 1f), 0f, 1);
                AddPart(parent, "DeltaWing", tri, c1, new Vector3(-0.2f, 0.1f, 0f), new Vector3(1.0f, 0.7f, 1f), 0f, 2);
                AddPart(parent, "Thruster", cir, c2, new Vector3(-1.0f, 0f, 0f), new Vector3(0.35f, 0.25f, 1f), 0f, 1);
                break;
            case 4:
                AddPart(parent, "Body", sq, c1, Vector3.zero, new Vector3(1.3f, 0.4f, 1f), 0f, 1);
                AddPart(parent, "TopWing", sq, c2, new Vector3(0.1f, 0.35f, 0f), new Vector3(0.7f, 0.12f, 1f), 0f, 2);
                AddPart(parent, "BottomWing", sq, c2, new Vector3(0.1f, -0.25f, 0f), new Vector3(0.7f, 0.12f, 1f), 0f, 2);
                AddPart(parent, "Nose", tri, c1, new Vector3(0.85f, 0f, 0f), new Vector3(0.4f, 0.4f, 1f), 0f, 1);
                break;
        }
    }

    private static void AddPart(Transform parent, string name, Sprite sprite, Color color, Vector3 localPos, Vector3 localScale, float rotZ, int sortingOrder)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPos;
        part.transform.localScale = localScale;
        part.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

        SpriteRenderer sr = part.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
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
