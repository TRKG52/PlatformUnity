using System.IO;
using UnityEditor;
using UnityEngine;

public class HerbivoreVariantGenerator : EditorWindow
{
    private const string EntityFolder = "Assets/prefabs/Entity";

    [MenuItem("Tools/Herbivore/Generate Entity Prefab Variants")]
    public static void GenerateVariantsFromEntityPrefabs()
    {
        if (!AssetDatabase.IsValidFolder(EntityFolder))
        {
            EditorUtility.DisplayDialog(
                "폴더 없음",
                $"지정된 경로를 찾을 수 없습니다: {EntityFolder}\n폴더 경로를 확인해 주세요.",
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

            // 이미 생성된 Variant 파일은 건너뜀
            if (assetPath.Contains("_Variant_"))
                continue;

            GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (basePrefab == null)
                continue;

            // 원본 프리팹에 필수 컴포넌트(Rigidbody2D, Collider2D, HerbivoreAI2D)가 없으면 자동 부착 후 저장
            EnsureBaseComponents(assetPath);
            basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

            string baseName = Path.GetFileNameWithoutExtension(assetPath);

            // 1. 공격형(돌진 반격) 바리에이션 생성
            if (CreateVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_Attacker.prefab",
                speciesName: $"{baseName} (전투형)",
                maxHealth: 90f,
                moveSpeed: 5.0f,
                detectRadius: 6.5f,
                safeRadius: 10f,
                scoreValue: 200,
                canAttack: true,
                attackRange: 1.6f,
                attackDamage: 15f,
                attackCooldown: 1.0f,
                canFly: false,
                flySpeedMultiplier: 1.0f))
            {
                createdCount++;
            }

            // 2. 비행형(고속 회피) 바리에이션 생성
            if (CreateVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_Flyer.prefab",
                speciesName: $"{baseName} (비행형)",
                maxHealth: 45f,
                moveSpeed: 5.5f,
                detectRadius: 7.0f,
                safeRadius: 12f,
                scoreValue: 250,
                canAttack: false,
                attackRange: 1.0f,
                attackDamage: 0f,
                attackCooldown: 1.5f,
                canFly: true,
                flySpeedMultiplier: 1.6f))
            {
                createdCount++;
            }

            // 3. 비행 + 공격형(맹금/돌격 초식동물) 바리에이션 생성
            if (CreateVariant(basePrefab, $"{EntityFolder}/{baseName}_Variant_SkyRaider.prefab",
                speciesName: $"{baseName} (비행돌격형)",
                maxHealth: 75f,
                moveSpeed: 5.2f,
                detectRadius: 8.0f,
                safeRadius: 13f,
                scoreValue: 350,
                canAttack: true,
                attackRange: 1.8f,
                attackDamage: 12f,
                attackCooldown: 1.1f,
                canFly: true,
                flySpeedMultiplier: 1.45f))
            {
                createdCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "바리에이션 생성 완료",
            $"{EntityFolder} 경로에 총 {createdCount}개의 프리팹 바리에이션이 생성되었습니다.",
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

    private static bool CreateVariant(
        GameObject basePrefab,
        string variantPath,
        string speciesName,
        float maxHealth,
        float moveSpeed,
        float detectRadius,
        float safeRadius,
        int scoreValue,
        bool canAttack,
        float attackRange,
        float attackDamage,
        float attackCooldown,
        bool canFly,
        float flySpeedMultiplier)
    {
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
        if (instance == null) return false;

        HerbivoreAI2D ai = instance.GetComponent<HerbivoreAI2D>();
        if (ai == null)
        {
            ai = instance.AddComponent<HerbivoreAI2D>();
        }

        SerializedObject so = new SerializedObject(ai);
        so.FindProperty("speciesName").stringValue = speciesName;
        so.FindProperty("maxHealth").floatValue = maxHealth;
        so.FindProperty("moveSpeed").floatValue = moveSpeed;
        so.FindProperty("detectRadius").floatValue = detectRadius;
        so.FindProperty("safeRadius").floatValue = safeRadius;
        so.FindProperty("scoreValue").intValue = scoreValue;

        so.FindProperty("canAttack").boolValue = canAttack;
        so.FindProperty("attackRange").floatValue = attackRange;
        so.FindProperty("attackDamage").floatValue = attackDamage;
        so.FindProperty("attackCooldown").floatValue = attackCooldown;

        so.FindProperty("canFly").boolValue = canFly;
        so.FindProperty("flySpeedMultiplier").floatValue = flySpeedMultiplier;
        so.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
        Object.DestroyImmediate(instance);
        return true;
    }
}
