#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CaveTileset
{
    public class CaveSceneAutoLinkerWindow : EditorWindow
    {
        private bool createMissingPrefabs = true;
        private int defaultMonsterCount = 5;
        private int defaultChestCount = 3;

        [MenuItem("Tools/동굴 타일/출구 & 스포너 자동 연결 창", priority = 2)]
        public static void Open()
        {
            var window = GetWindow<CaveSceneAutoLinkerWindow>("출구 & 스포너 자동 연결");
            window.minSize = new Vector2(360, 260);
        }

        void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("동굴 런타임 시스템 원클릭 자동 구성", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "씬에 CaveMap(Grid, Floor, Wall), Player, Main Camera를 찾거나 생성하고\n" +
                "실제 PNG 스프라이트 에셋이 포함된 프리팹을 만들어 화면에 정상 표시되도록 자동 연결합니다.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            createMissingPrefabs = EditorGUILayout.Toggle("기본 프리팹 & 이미지 자동 생성", createMissingPrefabs);
            using (new EditorGUI.DisabledScope(!createMissingPrefabs))
            {
                defaultMonsterCount = EditorGUILayout.IntSlider("기본 몬스터 스폰 수", defaultMonsterCount, 0, 30);
                defaultChestCount = EditorGUILayout.IntSlider("기본 보물상자 스폰 수", defaultChestCount, 0, 20);
            }

            EditorGUILayout.Space(12);
            if (GUILayout.Button("원클릭으로 씬 구성 및 스프라이트 복구/연결", GUILayout.Height(38)))
            {
                SetupAndLinkAll();
            }
        }

        void SetupAndLinkAll()
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("동굴 출구 및 스포너 자동 연결");

            string prefabFolder = "Assets/Prefabs/Cave";
            string spriteFolder = prefabFolder + "/Sprites";
            EnsureFolder("Assets/Prefabs");
            EnsureFolder(prefabFolder);
            EnsureFolder(spriteFolder);

            // 실제 PNG 파일로 저장된 영구 스프라이트 에셋 생성
            Sprite playerSprite = GetOrCreateSavedSprite(spriteFolder + "/PlayerSprite.png", new Color(0.25f, 0.75f, 1f, 1f), ShapeType.Circle);
            Sprite portalSprite = GetOrCreateSavedSprite(spriteFolder + "/PortalSprite.png", new Color(0.65f, 0.25f, 1f, 1f), ShapeType.PortalRing);
            Sprite monsterSprite = GetOrCreateSavedSprite(spriteFolder + "/MonsterSprite.png", new Color(0.95f, 0.25f, 0.25f, 1f), ShapeType.Circle);
            Sprite chestSprite = GetOrCreateSavedSprite(spriteFolder + "/ChestSprite.png", new Color(1f, 0.82f, 0.15f, 1f), ShapeType.Square);

            // 1. CaveMap 및 Floor/Wall 타일맵 확보
            GameObject caveMapObj = GameObject.Find("CaveMap");
            if (caveMapObj == null)
            {
                caveMapObj = new GameObject("CaveMap");
                caveMapObj.AddComponent<Grid>();
                Undo.RegisterCreatedObjectUndo(caveMapObj, "CaveMap 생성");
            }
            else if (caveMapObj.GetComponent<Grid>() == null)
            {
                Undo.AddComponent<Grid>(caveMapObj);
            }

            Tilemap floorTilemap = GetOrCreateTilemapLayer(caveMapObj.transform, "Floor", 0, false);
            Tilemap wallTilemap = GetOrCreateTilemapLayer(caveMapObj.transform, "Wall", 1, true);

            // 2. 타일 에셋 로드
            TileBase floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/CaveTileset/CaveFloor.asset");
            TileBase wallTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/CaveTileset/CaveWall.asset");

            if (floorTile == null || wallTile == null)
            {
                Debug.LogWarning("[CaveAutoLinker] Assets/CaveTileset/CaveFloor.asset 또는 CaveWall.asset을 찾지 못했습니다. 먼저 'Tools > 동굴 타일 > 타일 다시 만들기'를 실행하세요.");
            }

            // 3. Player 확보 및 컴포넌트 연결
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj == null)
            {
                playerObj = new GameObject("Player");
                Undo.RegisterCreatedObjectUndo(playerObj, "Player 생성");
            }

            playerObj.tag = "Player";

            SpriteRenderer playerSr = GetOrAddComponent<SpriteRenderer>(playerObj);
            if (playerSr.sprite == null)
            {
                playerSr.sprite = playerSprite;
            }
            playerSr.sortingOrder = 5;

            Rigidbody2D playerRb = GetOrAddComponent<Rigidbody2D>(playerObj);
            playerRb.gravityScale = 0f;
            playerRb.freezeRotation = true;

            CircleCollider2D playerCol = GetOrAddComponent<CircleCollider2D>(playerObj);
            playerCol.radius = 0.35f;

            GetOrAddComponent<TopDownPlayerController>(playerObj);

            // 4. Main Camera 확보 및 CameraFollow2D 연결
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                mainCam.orthographic = true;
                mainCam.orthographicSize = 8f;
                camObj.transform.position = new Vector3(0f, 0f, -10f);
                Undo.RegisterCreatedObjectUndo(camObj, "Main Camera 생성");
            }

            CameraFollow2D camFollow = GetOrAddComponent<CameraFollow2D>(mainCam.gameObject);
            Undo.RecordObject(camFollow, "CameraFollow 연결");
            camFollow.target = playerObj.transform;
            EditorUtility.SetDirty(camFollow);

            // 5. RuntimeCaveGenerator 부착 및 연결
            RuntimeCaveGenerator caveGen = GetOrAddComponent<RuntimeCaveGenerator>(caveMapObj);
            Undo.RecordObject(caveGen, "RuntimeCaveGenerator 연결");
            caveGen.floorTilemap = floorTilemap;
            caveGen.wallTilemap = wallTilemap;
            caveGen.floorTile = floorTile;
            caveGen.wallTile = wallTile;
            caveGen.playerTransform = playerObj.transform;
            caveGen.generateOnStart = true;
            EditorUtility.SetDirty(caveGen);

            // 6. 프리팹 생성 또는 빈 스프라이트 자동 복구
            GameObject portalPrefab = LoadOrFixPortalPrefab(prefabFolder + "/ExitPortal.prefab", portalSprite, createMissingPrefabs);
            GameObject monsterPrefab = LoadOrFixEntityPrefab(prefabFolder + "/CaveMonster.prefab", "CaveMonster", monsterSprite, 3, createMissingPrefabs);
            GameObject chestPrefab = LoadOrFixEntityPrefab(prefabFolder + "/TreasureChest.prefab", "TreasureChest", chestSprite, 2, createMissingPrefabs);

            // 7. CaveObjectSpawner 부착 및 연결
            CaveObjectSpawner spawner = GetOrAddComponent<CaveObjectSpawner>(caveMapObj);
            Undo.RecordObject(spawner, "CaveObjectSpawner 연결");
            spawner.caveGenerator = caveGen;
            spawner.spawnOnStart = false;

            if (createMissingPrefabs && spawner.spawnEntries.Count == 0)
            {
                spawner.spawnEntries = new List<SpawnEntry>();

                if (monsterPrefab != null && defaultMonsterCount > 0)
                {
                    spawner.spawnEntries.Add(new SpawnEntry
                    {
                        label = "동굴 몬스터",
                        prefab = monsterPrefab,
                        count = defaultMonsterCount,
                        minDistanceFromPlayer = 5f,
                        minSpacingBetweenObjects = 1.5f
                    });
                }

                if (chestPrefab != null && defaultChestCount > 0)
                {
                    spawner.spawnEntries.Add(new SpawnEntry
                    {
                        label = "보물상자",
                        prefab = chestPrefab,
                        count = defaultChestCount,
                        minDistanceFromPlayer = 4f,
                        minSpacingBetweenObjects = 2.0f
                    });
                }
            }
            EditorUtility.SetDirty(spawner);

            // 8. CaveFloorManager 부착 및 모든 참조 연결
            CaveFloorManager floorManager = GetOrAddComponent<CaveFloorManager>(caveMapObj);
            Undo.RecordObject(floorManager, "CaveFloorManager 연결");
            floorManager.caveGenerator = caveGen;
            floorManager.objectSpawner = spawner;
            floorManager.cameraFollow = camFollow;
            if (portalPrefab != null)
            {
                floorManager.portalPrefab = portalPrefab;
            }
            EditorUtility.SetDirty(floorManager);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(caveMapObj.scene);
            Selection.activeGameObject = caveMapObj;

            Debug.Log("[CaveAutoLinker] 영구 PNG 스프라이트 에셋 생성 및 모든 프리팹/씬 연결이 완료되었습니다!");
            EditorUtility.DisplayDialog(
                "스프라이트 복구 및 연결 완료",
                "Assets/Prefabs/Cave/Sprites 폴더에 실제 PNG 이미지를 생성하고 프리팹에 연결했습니다.\n이제 Play(▶) 버튼을 누르면 출구, 몬스터, 보물상자가 화면에 정상적으로 표시됩니다.",
                "확인");
        }

        enum ShapeType { Circle, Square, PortalRing }

        static Sprite GetOrCreateSavedSprite(string assetPath, Color color, ShapeType shape)
        {
            if (!File.Exists(assetPath))
            {
                int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                float radius = size * 0.44f;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Color pixel = Color.clear;
                        if (shape == ShapeType.Circle)
                        {
                            float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                            if (dist <= radius)
                            {
                                // 테두리를 살짝 어둡게 처리해 시인성 확보
                                pixel = dist > radius - 3f ? color * 0.7f : color;
                                pixel.a = 1f;
                            }
                        }
                        else if (shape == ShapeType.PortalRing)
                        {
                            float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                            if (dist <= radius)
                            {
                                float t = dist / radius;
                                pixel = Color.Lerp(Color.white, color, t);
                                pixel.a = 1f;
                            }
                        }
                        else if (shape == ShapeType.Square)
                        {
                            bool inside = x >= 8 && x < size - 8 && y >= 12 && y < size - 12;
                            bool border = x == 8 || x == size - 9 || y == 12 || y == size - 13 || (y >= 30 && y <= 33);
                            if (inside)
                            {
                                pixel = border ? color * 0.65f : color;
                                pixel.a = 1f;
                            }
                        }
                        tex.SetPixel(x, y, pixel);
                    }
                }
                tex.Apply();
                File.WriteAllBytes(assetPath, tex.EncodeToPNG());
                DestroyImmediate(tex);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        static GameObject LoadOrFixPortalPrefab(string assetPath, Sprite fallbackSprite, bool allowCreate)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (existing != null)
            {
                using (var scope = new PrefabUtility.EditPrefabContentsScope(assetPath))
                {
                    GameObject root = scope.prefabContentsRoot;
                    SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                    if (sr == null) sr = root.AddComponent<SpriteRenderer>();
                    if (sr.sprite == null) sr.sprite = fallbackSprite;
                    if (sr.sortingOrder < 2) sr.sortingOrder = 2;
                }
                return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            }

            if (!allowCreate) return null;

            GameObject temp = new GameObject("ExitPortal");
            SpriteRenderer newSr = temp.AddComponent<SpriteRenderer>();
            newSr.sprite = fallbackSprite;
            newSr.sortingOrder = 2;

            CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            temp.AddComponent<CavePortal>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, assetPath);
            DestroyImmediate(temp);
            return prefab;
        }

        static GameObject LoadOrFixEntityPrefab(string assetPath, string objName, Sprite fallbackSprite, int sortingOrder, bool allowCreate)
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (existing != null)
            {
                using (var scope = new PrefabUtility.EditPrefabContentsScope(assetPath))
                {
                    GameObject root = scope.prefabContentsRoot;
                    SpriteRenderer sr = root.GetComponent<SpriteRenderer>();
                    if (sr == null) sr = root.AddComponent<SpriteRenderer>();
                    if (sr.sprite == null) sr.sprite = fallbackSprite;
                    if (sr.sortingOrder < sortingOrder) sr.sortingOrder = sortingOrder;
                }
                return AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            }

            if (!allowCreate) return null;

            GameObject temp = new GameObject(objName);
            SpriteRenderer newSr = temp.AddComponent<SpriteRenderer>();
            newSr.sprite = fallbackSprite;
            newSr.sortingOrder = sortingOrder;

            CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
            col.radius = 0.35f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, assetPath);
            DestroyImmediate(temp);
            return prefab;
        }

        static Tilemap GetOrCreateTilemapLayer(Transform parent, string name, int sortingOrder, bool addCollider)
        {
            Transform child = parent.Find(name);
            GameObject go;
            if (child == null)
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
                Undo.RegisterCreatedObjectUndo(go, name + " 타일맵 생성");
            }
            else
            {
                go = child.gameObject;
            }

            Tilemap tm = GetOrAddComponent<Tilemap>(go);
            TilemapRenderer tr = GetOrAddComponent<TilemapRenderer>(go);
            tr.sortingOrder = sortingOrder;

            if (addCollider)
            {
                GetOrAddComponent<TilemapCollider2D>(go);
            }

            return tm;
        }

        static T GetOrAddComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null)
            {
                comp = Undo.AddComponent<T>(go);
            }
            return comp;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int idx = path.LastIndexOf('/');
            string parent = path.Substring(0, idx);
            string folderName = path.Substring(idx + 1);
            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
#endif
