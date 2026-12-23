using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public class HerbivoreBiomeEcosystemEditor : EditorWindow
{
    private const string EntityFolder = "Assets/Prefabs/Entity";
    private BiomeType targetSceneBiome = BiomeType.초원;

    [MenuItem("Tools/Herbivore/Open Biome Ecosystem Setup")]
    public static void ShowWindow()
    {
        GetWindow<HerbivoreBiomeEcosystemEditor>("바이옴 생태계 설정");
    }

    private void OnGUI()
    {
        GUILayout.Label("1. 바이옴별 초식동물 프리팹 바리에이션 생성", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            $"'{EntityFolder}' 폴더의 원본 프리팹을 기반으로\n사막 / 늪지 / 초원 전용 프리팹 바리에이션을 생성합니다.",
            MessageType.Info
        );

        if (GUILayout.Button("바이옴별 프리팹 바리에이션 일괄 생성", GUILayout.Height(32)))
        {
            GenerateBiomePrefabVariants();
        }

        EditorGUILayout.Space(16);

        GUILayout.Label("2. 현재 씬(Scene)에 생태계 매니저 및 프리팹 집합체 자동 배치", EditorStyles.boldLabel);
        targetSceneBiome = (BiomeType)EditorGUILayout.EnumPopup("씬 적용 바이옴", targetSceneBiome);

        if (GUILayout.Button("현재 씬에 EcosystemManager 자동 구성", GUILayout.Height(32)))
        {
            SetupEcosystemManagerInScene(targetSceneBiome);
        }
    }

    public static void GenerateBiomePrefabVariants()
    {
        if (!AssetDatabase.IsValidFolder(EntityFolder))
        {
            EditorUtility.DisplayDialog(
                "폴더 없음",
                $"지정된 경로를 찾을 수 없습니다: {EntityFolder}",
                "확인"
            );
            return;
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { EntityFolder });
        if (prefabGuids.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "프리팹 없음",
                $"{EntityFolder} 폴더 안에 원본 프리팹이 없습니다.",
                "확인"
            );
            return;
        }

        int createdCount = 0;

        foreach (string guid in prefabGuids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            if (assetPath.Contains("_Variant_"))
                continue;

            EnsureBaseComponents(assetPath);
            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (basePrefab == null) continue;

            string baseName = Path.GetFileNameWithoutExtension(assetPath);

            // 1) 초원 바리에이션 (기본 무리형)
            if (CreateBiomeVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_Grassland.prefab",
                speciesName: $"{baseName} (초원 무리형)",
                biome: BiomeType.초원,
                maxHealth: 50f,
                moveSpeed: 4.8f,
                canAttack: false,
                attackDamage: 0f,
                canFly: false))
            {
                createdCount++;
            }

            // 2) 사막 바리에이션 (전투 돌격형)
            if (CreateBiomeVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_Desert.prefab",
                speciesName: $"{baseName} (사막 전투형)",
                biome: BiomeType.사막,
                maxHealth: 85f,
                moveSpeed: 5.2f,
                canAttack: true,
                attackDamage: 15f,
                canFly: false))
            {
                createdCount++;
            }

            // 3) 늪지 바리에이션 (비행 + 기습 공격형)
            if (CreateBiomeVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_Swamp.prefab",
                speciesName: $"{baseName} (늪지 비행형)",
                biome: BiomeType.늪지,
                maxHealth: 65f,
                moveSpeed: 5.0f,
                canAttack: true,
                attackDamage: 12f,
                canFly: true))
            {
                createdCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "생성 완료",
            $"{EntityFolder} 경로에 바이옴별 프리팹 바리에이션 {createdCount}개를 생성했습니다.",
            "확인"
        );
    }

    public static void SetupEcosystemManagerInScene(BiomeType selectedBiome)
    {
        BiomeEcosystemManager2D manager = Object.FindFirstObjectByType<BiomeEcosystemManager2D>();
        if (manager == null)
        {
            GameObject managerObj = new GameObject("BiomeEcosystemManager");
            manager = managerObj.AddComponent<BiomeEcosystemManager2D>();
        }

        List<GameObject> allEntityPrefabs = new List<GameObject>();
        if (AssetDatabase.IsValidFolder(EntityFolder))
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { EntityFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.GetComponent<HerbivoreAI2D>() != null)
                {
                    allEntityPrefabs.Add(prefab);
                }
            }
        }

        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("currentBiome").enumValueIndex = (int)selectedBiome;

        SerializedProperty listProp = so.FindProperty("herbivorePrefabs");
        listProp.ClearArray();
        for (int i = 0; i < allEntityPrefabs.Count; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = allEntityPrefabs[i];
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);

        Selection.activeGameObject = manager.gameObject;
        EditorUtility.DisplayDialog(
            "씬 구성 완료",
            $"현재 바이옴: [{selectedBiome}]\n등록된 초식동물 프리팹 집합체 수: {allEntityPrefabs.Count}개\n플레이 시 환경 오브젝트 생성 및 바이옴 전용 초식동물이 주기적으로 소환됩니다.",
            "확인"
        );
    }

    private static void EnsureBaseComponents(string prefabPath)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        bool modified = false;

        if (root.GetComponent<Rigidbody2D>() == null)
        {
            var rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            modified = true;
        }

        if (root.GetComponent<Collider2D>() == null)
        {
            root.AddComponent<CircleCollider2D>();
            modified = true;
        }

        if (root.GetComponent<HerbivoreAI2D>() == null)
        {
            root.AddComponent<HerbivoreAI2D>();
            modified = true;
        }

        if (modified)
        {
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }

        PrefabUtility.UnloadPrefabContents(root);
    }

    private static bool CreateBiomeVariant(
        GameObject basePrefab,
        string variantPath,
        string speciesName,
        BiomeType biome,
        float maxHealth,
        float moveSpeed,
        bool canAttack,
        float attackDamage,
        bool canFly)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        if (instance == null) return false;

        HerbivoreAI2D ai = instance.GetComponent<HerbivoreAI2D>();
        if (ai == null) ai = instance.AddComponent<HerbivoreAI2D>();

        SerializedObject so = new SerializedObject(ai);
        so.FindProperty("speciesName").stringValue = speciesName;
        so.FindProperty("spawnBiome").enumValueIndex = (int)biome;
        so.FindProperty("maxHealth").floatValue = maxHealth;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("canAttack").boolValue = canAttack;
        so.FindProperty("attackDamage").floatValue = attackDamage;
        so.FindProperty("canFly").boolValue = canFly;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
        Object.DestroyImmediate(instance);
        return true;
    }
}
