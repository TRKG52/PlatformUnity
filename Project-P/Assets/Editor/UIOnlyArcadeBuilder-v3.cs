using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;
using TMPro;

public static class UIOnlyArcadeBuilder
{
    private const string PrefKeyPendingBuild = "UIOnlyArcade_PendingBuild_v3";
    private const string ScriptFolder = "Assets/Scripts/UIOnlyArcade";
    private const string FontFolder = "Assets/Fonts/UIOnlyArcade";
    private const string SceneFolder = "Assets/Scenes";
    private const string ScenePath = "Assets/Scenes/UIOnlyArcadeScene.unity";

    [MenuItem("Tools/UI Only Game/1. Build & Play (즉시 실행)")]
    public static void StartBuildProcess()
    {
        EnsureDirectories();
        GenerateRuntimeScripts();

        if (FindRuntimeType("UIArcadeGameManager") != null)
        {
            EditorPrefs.DeleteKey(PrefKeyPendingBuild);
            BuildSceneAndPlay();
        }
        else
        {
            EditorPrefs.SetInt(PrefKeyPendingBuild, 1);
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log("[UIOnlyArcade] 스크립트를 생성했습니다. 컴파일 완료 후 자동으로 씬을 생성하고 실행합니다...");
        }
    }

    [MenuItem("Tools/UI Only Game/2. Build Scene Only (수동 씬 조립)")]
    public static void ManualBuildScene()
    {
        if (FindRuntimeType("UIArcadeGameManager") == null)
        {
            EditorUtility.DisplayDialog(
                "컴파일 필요",
                "아직 런타임 스크립트(UIArcadeGameManager)가 컴파일되지 않았습니다.\n먼저 '1. Build & Play (즉시 실행)'을 누르고 콘솔의 컴파일이 끝난 뒤 다시 시도해 주세요.",
                "확인");
            return;
        }
        BuildSceneAndPlay();
    }

    [DidReloadScripts]
    private static void OnScriptsReloaded()
    {
        if (EditorPrefs.GetInt(PrefKeyPendingBuild, 0) != 1)
            return;

        EditorPrefs.DeleteKey(PrefKeyPendingBuild);
        EditorApplication.delayCall += () =>
        {
            BuildSceneAndPlay();
        };
    }

    private static Type FindRuntimeType(string typeName)
    {
        Type t = Type.GetType(typeName + ", Assembly-CSharp");
        if (t != null) return t;

        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            t = assemblies[i].GetType(typeName);
            if (t != null) return t;
        }
        return null;
    }

    private static void EnsureDirectories()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Scripts"))
            AssetDatabase.CreateFolder("Assets", "Scripts");
        if (!AssetDatabase.IsValidFolder(ScriptFolder))
            AssetDatabase.CreateFolder("Assets/Scripts", "UIOnlyArcade");
        if (!AssetDatabase.IsValidFolder("Assets/Fonts"))
            AssetDatabase.CreateFolder("Assets", "Fonts");
        if (!AssetDatabase.IsValidFolder(FontFolder))
            AssetDatabase.CreateFolder("Assets/Fonts", "UIOnlyArcade");
        if (!AssetDatabase.IsValidFolder(SceneFolder))
            AssetDatabase.CreateFolder("Assets", "Scenes");
    }

    private static void GenerateRuntimeScripts()
    {
        // 1. UIArcadeBullet.cs
        StringBuilder sbBullet = new StringBuilder();
        sbBullet.AppendLine("using UnityEngine;");
        sbBullet.AppendLine("using UnityEngine.UI;");
        sbBullet.AppendLine("");
        sbBullet.AppendLine("public class UIArcadeBullet : MonoBehaviour");
        sbBullet.AppendLine("{");
        sbBullet.AppendLine("    public RectTransform rectTransform;");
        sbBullet.AppendLine("    public float speed = 950f;");
        sbBullet.AppendLine("    public float maxY = 580f;");
        sbBullet.AppendLine("");
        sbBullet.AppendLine("    private void Awake()");
        sbBullet.AppendLine("    {");
        sbBullet.AppendLine("        if (rectTransform == null)");
        sbBullet.AppendLine("            rectTransform = GetComponent<RectTransform>();");
        sbBullet.AppendLine("    }");
        sbBullet.AppendLine("");
        sbBullet.AppendLine("    private void Update()");
        sbBullet.AppendLine("    {");
        sbBullet.AppendLine("        Vector2 pos = rectTransform.anchoredPosition;");
        sbBullet.AppendLine("        pos.y += speed * Time.deltaTime;");
        sbBullet.AppendLine("        rectTransform.anchoredPosition = pos;");
        sbBullet.AppendLine("        if (pos.y > maxY)");
        sbBullet.AppendLine("            Destroy(gameObject);");
        sbBullet.AppendLine("    }");
        sbBullet.AppendLine("}");
        File.WriteAllText(Path.Combine(ScriptFolder, "UIArcadeBullet.cs"), sbBullet.ToString(), Encoding.UTF8);

        // 2. UIArcadeEnemy.cs
        StringBuilder sbEnemy = new StringBuilder();
        sbEnemy.AppendLine("using UnityEngine;");
        sbEnemy.AppendLine("using TMPro;");
        sbEnemy.AppendLine("");
        sbEnemy.AppendLine("public class UIArcadeEnemy : MonoBehaviour");
        sbEnemy.AppendLine("{");
        sbEnemy.AppendLine("    public RectTransform rectTransform;");
        sbEnemy.AppendLine("    public TextMeshProUGUI labelText;");
        sbEnemy.AppendLine("    public float fallSpeed = 240f;");
        sbEnemy.AppendLine("    public int hp = 1;");
        sbEnemy.AppendLine("");
        sbEnemy.AppendLine("    private void Awake()");
        sbEnemy.AppendLine("    {");
        sbEnemy.AppendLine("        if (rectTransform == null)");
        sbEnemy.AppendLine("            rectTransform = GetComponent<RectTransform>();");
        sbEnemy.AppendLine("    }");
        sbEnemy.AppendLine("");
        sbEnemy.AppendLine("    public void Setup(float speed, int health, string symbol)");
        sbEnemy.AppendLine("    {");
        sbEnemy.AppendLine("        fallSpeed = speed;");
        sbEnemy.AppendLine("        hp = health;");
        sbEnemy.AppendLine("        if (labelText != null)");
        sbEnemy.AppendLine("            labelText.text = symbol;");
        sbEnemy.AppendLine("    }");
        sbEnemy.AppendLine("");
        sbEnemy.AppendLine("    private void Update()");
        sbEnemy.AppendLine("    {");
        sbEnemy.AppendLine("        Vector2 pos = rectTransform.anchoredPosition;");
        sbEnemy.AppendLine("        pos.y -= fallSpeed * Time.deltaTime;");
        sbEnemy.AppendLine("        rectTransform.anchoredPosition = pos;");
        sbEnemy.AppendLine("    }");
        sbEnemy.AppendLine("}");
        File.WriteAllText(Path.Combine(ScriptFolder, "UIArcadeEnemy.cs"), sbEnemy.ToString(), Encoding.UTF8);

        // 3. UIArcadeGameManager.cs
        StringBuilder sbManager = new StringBuilder();
        sbManager.AppendLine("using System.Collections.Generic;");
        sbManager.AppendLine("using UnityEngine;");
        sbManager.AppendLine("using UnityEngine.UI;");
        sbManager.AppendLine("using UnityEngine.InputSystem;");
        sbManager.AppendLine("using TMPro;");
        sbManager.AppendLine("");
        sbManager.AppendLine("public class UIArcadeGameManager : MonoBehaviour");
        sbManager.AppendLine("{");
        sbManager.AppendLine("    [Header(\"UI References\")]");
        sbManager.AppendLine("    public RectTransform playArea;");
        sbManager.AppendLine("    public RectTransform playerRect;");
        sbManager.AppendLine("    public TextMeshProUGUI scoreText;");
        sbManager.AppendLine("    public TextMeshProUGUI hpText;");
        sbManager.AppendLine("    public TextMeshProUGUI guideText;");
        sbManager.AppendLine("    public GameObject gameOverPanel;");
        sbManager.AppendLine("    public TextMeshProUGUI finalScoreText;");
        sbManager.AppendLine("    public Button restartButton;");
        sbManager.AppendLine("    public TMP_FontAsset uiFont;");
        sbManager.AppendLine("");
        sbManager.AppendLine("    [Header(\"Gameplay Settings\")]");
        sbManager.AppendLine("    public float playerSpeed = 620f;");
        sbManager.AppendLine("    public float fireCooldown = 0.16f;");
        sbManager.AppendLine("    public float spawnInterval = 0.85f;");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private InputAction moveAction;");
        sbManager.AppendLine("    private InputAction fireAction;");
        sbManager.AppendLine("    private InputAction restartAction;");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private readonly List<UIArcadeBullet> bullets = new List<UIArcadeBullet>();");
        sbManager.AppendLine("    private readonly List<UIArcadeEnemy> enemies = new List<UIArcadeEnemy>();");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private float fireTimer;");
        sbManager.AppendLine("    private float spawnTimer;");
        sbManager.AppendLine("    private int score;");
        sbManager.AppendLine("    private int hp;");
        sbManager.AppendLine("    private bool isGameOver;");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void Awake()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        SetupInputActions();");
        sbManager.AppendLine("        if (restartButton != null)");
        sbManager.AppendLine("            restartButton.onClick.AddListener(RestartGame);");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void SetupInputActions()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        moveAction = new InputAction(\"Move\", InputActionType.Value);");
        sbManager.AppendLine("        moveAction.AddCompositeBinding(\"2DVector\")");
        sbManager.AppendLine("            .With(\"Up\", \"<Keyboard>/w\")");
        sbManager.AppendLine("            .With(\"Down\", \"<Keyboard>/s\")");
        sbManager.AppendLine("            .With(\"Left\", \"<Keyboard>/a\")");
        sbManager.AppendLine("            .With(\"Right\", \"<Keyboard>/d\")");
        sbManager.AppendLine("            .With(\"Up\", \"<Keyboard>/upArrow\")");
        sbManager.AppendLine("            .With(\"Down\", \"<Keyboard>/downArrow\")");
        sbManager.AppendLine("            .With(\"Left\", \"<Keyboard>/leftArrow\")");
        sbManager.AppendLine("            .With(\"Right\", \"<Keyboard>/rightArrow\");");
        sbManager.AppendLine("");
        sbManager.AppendLine("        fireAction = new InputAction(\"Fire\", InputActionType.Button);");
        sbManager.AppendLine("        fireAction.AddBinding(\"<Keyboard>/space\");");
        sbManager.AppendLine("        fireAction.AddBinding(\"<Mouse>/leftButton\");");
        sbManager.AppendLine("");
        sbManager.AppendLine("        restartAction = new InputAction(\"Restart\", InputActionType.Button);");
        sbManager.AppendLine("        restartAction.AddBinding(\"<Keyboard>/r\");");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void OnEnable()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        moveAction?.Enable();");
        sbManager.AppendLine("        fireAction?.Enable();");
        sbManager.AppendLine("        restartAction?.Enable();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void OnDisable()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        moveAction?.Disable();");
        sbManager.AppendLine("        fireAction?.Disable();");
        sbManager.AppendLine("        restartAction?.Disable();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void Start()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        RestartGame();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    public void RestartGame()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        for (int i = bullets.Count - 1; i >= 0; i--)");
        sbManager.AppendLine("            if (bullets[i] != null) Destroy(bullets[i].gameObject);");
        sbManager.AppendLine("        bullets.Clear();");
        sbManager.AppendLine("");
        sbManager.AppendLine("        for (int i = enemies.Count - 1; i >= 0; i--)");
        sbManager.AppendLine("            if (enemies[i] != null) Destroy(enemies[i].gameObject);");
        sbManager.AppendLine("        enemies.Clear();");
        sbManager.AppendLine("");
        sbManager.AppendLine("        score = 0;");
        sbManager.AppendLine("        hp = 5;");
        sbManager.AppendLine("        isGameOver = false;");
        sbManager.AppendLine("        fireTimer = 0f;");
        sbManager.AppendLine("        spawnTimer = 0.2f;");
        sbManager.AppendLine("");
        sbManager.AppendLine("        if (playerRect != null)");
        sbManager.AppendLine("            playerRect.anchoredPosition = new Vector2(0f, -360f);");
        sbManager.AppendLine("        if (gameOverPanel != null)");
        sbManager.AppendLine("            gameOverPanel.SetActive(false);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        RefreshHUD();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void Update()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        if (isGameOver)");
        sbManager.AppendLine("        {");
        sbManager.AppendLine("            if (restartAction != null && restartAction.WasPressedThisFrame())");
        sbManager.AppendLine("                RestartGame();");
        sbManager.AppendLine("            return;");
        sbManager.AppendLine("        }");
        sbManager.AppendLine("");
        sbManager.AppendLine("        HandlePlayerMovement();");
        sbManager.AppendLine("        HandleFiring();");
        sbManager.AppendLine("        HandleSpawning();");
        sbManager.AppendLine("        CheckCollisions();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void HandlePlayerMovement()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        if (playerRect == null || playArea == null) return;");
        sbManager.AppendLine("        Vector2 input = moveAction.ReadValue<Vector2>();");
        sbManager.AppendLine("        Vector2 pos = playerRect.anchoredPosition + input * (playerSpeed * Time.deltaTime);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        float halfW = (playArea.rect.width * 0.5f) - (playerRect.rect.width * 0.5f) - 16f;");
        sbManager.AppendLine("        float halfH = (playArea.rect.height * 0.5f) - (playerRect.rect.height * 0.5f) - 16f;");
        sbManager.AppendLine("        pos.x = Mathf.Clamp(pos.x, -halfW, halfW);");
        sbManager.AppendLine("        pos.y = Mathf.Clamp(pos.y, -halfH, halfH);");
        sbManager.AppendLine("        playerRect.anchoredPosition = pos;");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void HandleFiring()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        fireTimer -= Time.deltaTime;");
        sbManager.AppendLine("        if (fireAction.IsPressed() && fireTimer <= 0f)");
        sbManager.AppendLine("        {");
        sbManager.AppendLine("            fireTimer = fireCooldown;");
        sbManager.AppendLine("            SpawnBullet();");
        sbManager.AppendLine("        }");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void SpawnBullet()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        GameObject go = new GameObject(\"UI_Bullet\", typeof(RectTransform), typeof(Image), typeof(UIArcadeBullet));");
        sbManager.AppendLine("        go.transform.SetParent(playArea, false);");
        sbManager.AppendLine("        RectTransform rt = go.GetComponent<RectTransform>();");
        sbManager.AppendLine("        rt.sizeDelta = new Vector2(14f, 34f);");
        sbManager.AppendLine("        rt.anchoredPosition = playerRect.anchoredPosition + new Vector2(0f, 38f);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        Image img = go.GetComponent<Image>();");
        sbManager.AppendLine("        img.color = new Color(0.25f, 0.95f, 1f, 1f);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        UIArcadeBullet bullet = go.GetComponent<UIArcadeBullet>();");
        sbManager.AppendLine("        bullet.maxY = (playArea.rect.height * 0.5f) + 60f;");
        sbManager.AppendLine("        bullets.Add(bullet);");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void HandleSpawning()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        spawnTimer -= Time.deltaTime;");
        sbManager.AppendLine("        if (spawnTimer <= 0f)");
        sbManager.AppendLine("        {");
        sbManager.AppendLine("            float difficulty = Mathf.Clamp(1f - (score * 0.0005f), 0.32f, 1f);");
        sbManager.AppendLine("            spawnTimer = spawnInterval * difficulty;");
        sbManager.AppendLine("            SpawnEnemy();");
        sbManager.AppendLine("        }");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void SpawnEnemy()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        GameObject go = new GameObject(\"UI_Enemy\", typeof(RectTransform), typeof(Image), typeof(UIArcadeEnemy));");
        sbManager.AppendLine("        go.transform.SetParent(playArea, false);");
        sbManager.AppendLine("        RectTransform rt = go.GetComponent<RectTransform>();");
        sbManager.AppendLine("        rt.sizeDelta = new Vector2(68f, 68f);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        float halfW = (playArea.rect.width * 0.5f) - 50f;");
        sbManager.AppendLine("        float topY = (playArea.rect.height * 0.5f) + 40f;");
        sbManager.AppendLine("        rt.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), topY);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        Image img = go.GetComponent<Image>();");
        sbManager.AppendLine("        bool isElite = Random.value < 0.25f;");
        sbManager.AppendLine("        img.color = isElite ? new Color(1f, 0.35f, 0.25f, 1f) : new Color(0.95f, 0.65f, 0.15f, 1f);");
        sbManager.AppendLine("");
        sbManager.AppendLine("        GameObject textGo = new GameObject(\"Label\", typeof(RectTransform), typeof(TextMeshProUGUI));");
        sbManager.AppendLine("        textGo.transform.SetParent(go.transform, false);");
        sbManager.AppendLine("        RectTransform textRt = textGo.GetComponent<RectTransform>();");
        sbManager.AppendLine("        textRt.anchorMin = Vector2.zero;");
        sbManager.AppendLine("        textRt.anchorMax = Vector2.one;");
        sbManager.AppendLine("        textRt.offsetMin = Vector2.zero;");
        sbManager.AppendLine("        textRt.offsetMax = Vector2.zero;");
        sbManager.AppendLine("");
        sbManager.AppendLine("        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();");
        sbManager.AppendLine("        if (uiFont != null) tmp.font = uiFont;");
        sbManager.AppendLine("        tmp.fontSize = 26f;");
        sbManager.AppendLine("        tmp.alignment = TextAlignmentOptions.Center;");
        sbManager.AppendLine("        tmp.color = Color.white;");
        sbManager.AppendLine("");
        sbManager.AppendLine("        UIArcadeEnemy enemy = go.GetComponent<UIArcadeEnemy>();");
        sbManager.AppendLine("        enemy.labelText = tmp;");
        sbManager.AppendLine("        float speed = Random.Range(220f, 360f) + (score * 0.08f);");
        sbManager.AppendLine("        enemy.Setup(speed, isElite ? 2 : 1, isElite ? \"\\uAC15\\uC801\" : \"\\uC801\");");
        sbManager.AppendLine("        enemies.Add(enemy);");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void CheckCollisions()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        float bottomLimit = -(playArea.rect.height * 0.5f) - 40f;");
        sbManager.AppendLine("");
        sbManager.AppendLine("        for (int i = bullets.Count - 1; i >= 0; i--)");
        sbManager.AppendLine("        {");
        sbManager.AppendLine("            if (bullets[i] == null)");
        sbManager.AppendLine("                bullets.RemoveAt(i);");
        sbManager.AppendLine("        }");
        sbManager.AppendLine("");
        sbManager.AppendLine("        for (int i = enemies.Count - 1; i >= 0; i--)");
        sbManager.AppendLine("        {");
        sbManager.AppendLine("            UIArcadeEnemy enemy = enemies[i];");
        sbManager.AppendLine("            if (enemy == null)");
        sbManager.AppendLine("            {");
        sbManager.AppendLine("                enemies.RemoveAt(i);");
        sbManager.AppendLine("                continue;");
        sbManager.AppendLine("            }");
        sbManager.AppendLine("");
        sbManager.AppendLine("            bool enemyDestroyed = false;");
        sbManager.AppendLine("");
        sbManager.AppendLine("            for (int b = bullets.Count - 1; b >= 0; b--)");
        sbManager.AppendLine("            {");
        sbManager.AppendLine("                UIArcadeBullet bullet = bullets[b];");
        sbManager.AppendLine("                if (bullet == null) continue;");
        sbManager.AppendLine("");
        sbManager.AppendLine("                if (IsRectOverlapping(enemy.rectTransform, bullet.rectTransform))");
        sbManager.AppendLine("                {");
        sbManager.AppendLine("                    Destroy(bullet.gameObject);");
        sbManager.AppendLine("                    bullets.RemoveAt(b);");
        sbManager.AppendLine("");
        sbManager.AppendLine("                    enemy.hp -= 1;");
        sbManager.AppendLine("                    if (enemy.hp <= 0)");
        sbManager.AppendLine("                    {");
        sbManager.AppendLine("                        score += 100;");
        sbManager.AppendLine("                        RefreshHUD();");
        sbManager.AppendLine("                        Destroy(enemy.gameObject);");
        sbManager.AppendLine("                        enemies.RemoveAt(i);");
        sbManager.AppendLine("                        enemyDestroyed = true;");
        sbManager.AppendLine("                    }");
        sbManager.AppendLine("                    else if (enemy.labelText != null)");
        sbManager.AppendLine("                    {");
        sbManager.AppendLine("                        enemy.labelText.text = \"1\";");
        sbManager.AppendLine("                    }");
        sbManager.AppendLine("                    break;");
        sbManager.AppendLine("                }");
        sbManager.AppendLine("            }");
        sbManager.AppendLine("");
        sbManager.AppendLine("            if (enemyDestroyed) continue;");
        sbManager.AppendLine("");
        sbManager.AppendLine("            if (playerRect != null && IsRectOverlapping(enemy.rectTransform, playerRect))");
        sbManager.AppendLine("            {");
        sbManager.AppendLine("                Destroy(enemy.gameObject);");
        sbManager.AppendLine("                enemies.RemoveAt(i);");
        sbManager.AppendLine("                TakeDamage(1);");
        sbManager.AppendLine("                continue;");
        sbManager.AppendLine("            }");
        sbManager.AppendLine("");
        sbManager.AppendLine("            if (enemy.rectTransform.anchoredPosition.y < bottomLimit)");
        sbManager.AppendLine("            {");
        sbManager.AppendLine("                Destroy(enemy.gameObject);");
        sbManager.AppendLine("                enemies.RemoveAt(i);");
        sbManager.AppendLine("                TakeDamage(1);");
        sbManager.AppendLine("            }");
        sbManager.AppendLine("        }");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private bool IsRectOverlapping(RectTransform a, RectTransform b)");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        Vector2 posA = a.anchoredPosition;");
        sbManager.AppendLine("        Vector2 posB = b.anchoredPosition;");
        sbManager.AppendLine("        Vector2 halfA = a.rect.size * 0.5f;");
        sbManager.AppendLine("        Vector2 halfB = b.rect.size * 0.5f;");
        sbManager.AppendLine("        return Mathf.Abs(posA.x - posB.x) < (halfA.x + halfB.x) &&");
        sbManager.AppendLine("               Mathf.Abs(posA.y - posB.y) < (halfA.y + halfB.y);");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void TakeDamage(int amount)");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        hp = Mathf.Max(0, hp - amount);");
        sbManager.AppendLine("        RefreshHUD();");
        sbManager.AppendLine("        if (hp <= 0)");
        sbManager.AppendLine("            TriggerGameOver();");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void RefreshHUD()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        if (scoreText != null)");
        sbManager.AppendLine("            scoreText.text = \"\\uC810\\uC218: \" + score;");
        sbManager.AppendLine("        if (hpText != null)");
        sbManager.AppendLine("            hpText.text = \"\\uCCB4\\uB825: \" + hp;");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("");
        sbManager.AppendLine("    private void TriggerGameOver()");
        sbManager.AppendLine("    {");
        sbManager.AppendLine("        isGameOver = true;");
        sbManager.AppendLine("        if (gameOverPanel != null)");
        sbManager.AppendLine("            gameOverPanel.SetActive(true);");
        sbManager.AppendLine("        if (finalScoreText != null)");
        sbManager.AppendLine("            finalScoreText.text = \"\\uAC8C\\uC784 \\uC624\\uBC84! \\uCD5C\\uC885 \\uC810\\uC218: \" + score;");
        sbManager.AppendLine("    }");
        sbManager.AppendLine("}");
        File.WriteAllText(Path.Combine(ScriptFolder, "UIArcadeGameManager.cs"), sbManager.ToString(), Encoding.UTF8);
    }

    private static bool SupportsKoreanSample(TMP_FontAsset font)
    {
        if (font == null) return false;
        return font.HasCharacters("\uAC00\uC810\uC218\uCCB4\uB825\uAE30\uCCB4\uC801", out _, true);
    }

    private static TMP_FontAsset ResolveKoreanTMPFont()
    {
        // 1순위: 프로젝트 내 기존 TMP_FontAsset 중 실제 한글 글리프('가점수체력기체적')를 보유한 에셋 탐색
        string[] tmpGuids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        TMP_FontAsset bestExisting = null;
        int bestScore = -1;

        for (int i = 0; i < tmpGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(tmpGuids[i]);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null) continue;
            if (font.name.Contains("LiberationSans")) continue;

            if (SupportsKoreanSample(font))
            {
                int score = 10;
                string lower = (font.name + " " + path).ToLowerInvariant();
                if (lower.Contains("kr") || lower.Contains("kor") || lower.Contains("korean") ||
                    lower.Contains("noto") || lower.Contains("nanum") || lower.Contains("malgun") ||
                    lower.Contains("pretendard") || lower.Contains("spoqa") || lower.Contains("gothic") ||
                    lower.Contains("batang") || lower.Contains("gulim") || lower.Contains("dotum") ||
                    lower.Contains("bm") || lower.Contains("cookie") || lower.Contains("maplestory"))
                {
                    score += 50;
                }
                if (font.atlasPopulationMode == AtlasPopulationMode.Dynamic)
                    score += 20;

                if (score > bestScore)
                {
                    bestScore = score;
                    bestExisting = font;
                }
            }
        }

        if (bestExisting != null)
        {
            Debug.Log("[UIOnlyArcade] 기존 한글 TMP 폰트 에셋 연결: " + AssetDatabase.GetAssetPath(bestExisting));
            return bestExisting;
        }

        // 2순위: 프로젝트 내 .ttf / .otf 폰트 파일을 찾아 Dynamic TMP_FontAsset 자동 생성
        EnsureDirectories();
        string generatedAssetPath = FontFolder + "/AutoKoreanTMPFont.asset";
        TMP_FontAsset alreadyGenerated = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(generatedAssetPath);
        if (alreadyGenerated != null && SupportsKoreanSample(alreadyGenerated))
        {
            Debug.Log("[UIOnlyArcade] 생성된 한글 TMP 폰트 에셋 재사용: " + generatedAssetPath);
            return alreadyGenerated;
        }

        string[] fontGuids = AssetDatabase.FindAssets("t:Font");
        Font chosenSourceFont = null;
        string chosenSourcePath = null;
        int bestFontScore = -1;

        for (int i = 0; i < fontGuids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(fontGuids[i]);
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;

            Font f = AssetDatabase.LoadAssetAtPath<Font>(path);
            if (f == null) continue;

            int score = 1;
            string lower = (f.name + " " + path).ToLowerInvariant();
            if (lower.Contains("kr") || lower.Contains("kor") || lower.Contains("korean") ||
                lower.Contains("noto") || lower.Contains("nanum") || lower.Contains("malgun") ||
                lower.Contains("pretendard") || lower.Contains("spoqa") || lower.Contains("gothic") ||
                lower.Contains("batang") || lower.Contains("gulim") || lower.Contains("dotum") ||
                lower.Contains("bm") || lower.Contains("cookie") || lower.Contains("maplestory") ||
                lower.Contains("hangul") || lower.Contains("han"))
            {
                score += 100;
            }

            if (score > bestFontScore)
            {
                bestFontScore = score;
                chosenSourceFont = f;
                chosenSourcePath = path;
            }
        }

        if (chosenSourceFont != null)
        {
            TMP_FontAsset dynamicTmp = TMP_FontAsset.CreateFontAsset(
                chosenSourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            if (dynamicTmp != null)
            {
                dynamicTmp.name = chosenSourceFont.name + " SDF";
                AssetDatabase.CreateAsset(dynamicTmp, generatedAssetPath);

                if (dynamicTmp.material != null)
                {
                    dynamicTmp.material.name = dynamicTmp.name + " Material";
                    AssetDatabase.AddObjectToAsset(dynamicTmp.material, dynamicTmp);
                }
                if (dynamicTmp.atlasTextures != null)
                {
                    for (int t = 0; t < dynamicTmp.atlasTextures.Length; t++)
                    {
                        if (dynamicTmp.atlasTextures[t] != null)
                        {
                            dynamicTmp.atlasTextures[t].name = dynamicTmp.name + " Atlas " + t;
                            AssetDatabase.AddObjectToAsset(dynamicTmp.atlasTextures[t], dynamicTmp);
                        }
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.ImportAsset(generatedAssetPath);
                Debug.Log("[UIOnlyArcade] 원본 폰트(" + chosenSourcePath + ")로부터 Dynamic 한글 TMP 폰트 생성 완료: " + generatedAssetPath);
                return dynamicTmp;
            }
        }

        Debug.LogWarning("[UIOnlyArcade] 한글을 지원하는 TMP_FontAsset 또는 .ttf/.otf 폰트를 찾지 못했습니다. 기본 TMP 폰트를 사용합니다.");
        return TMP_Settings.defaultFontAsset;
    }

    private static void BuildSceneAndPlay()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        TMP_FontAsset uiFont = ResolveKoreanTMPFont();

        // Main Camera (UI 전용 배경)
        GameObject camGo = new GameObject("Main Camera", typeof(Camera));
        camGo.tag = "MainCamera";
        Camera cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.13f, 1f);
        cam.orthographic = true;

        // EventSystem (New Input System 모듈 연결)
        GameObject esGo = new GameObject("EventSystem", typeof(EventSystem));
        Type inputModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (inputModuleType != null)
            esGo.AddComponent(inputModuleType);
        else
            esGo.AddComponent<StandaloneInputModule>();

        // Canvas
        GameObject canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 960f);
        scaler.matchWidthOrHeight = 0.5f;

        // Background Panel
        RectTransform bgRect = CreateUIElement("Background", canvasGo.transform);
        StretchFull(bgRect);
        bgRect.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.08f, 0.12f, 1f);

        // Play Area
        RectTransform playArea = CreateUIElement("PlayArea", canvasGo.transform);
        playArea.sizeDelta = new Vector2(760f, 880f);
        playArea.anchoredPosition = Vector2.zero;
        Image playAreaImg = playArea.gameObject.AddComponent<Image>();
        playAreaImg.color = new Color(0.11f, 0.13f, 0.19f, 1f);
        playArea.gameObject.AddComponent<RectMask2D>();

        // Player UI
        RectTransform playerRect = CreateUIElement("UI_Player", playArea);
        playerRect.sizeDelta = new Vector2(64f, 64f);
        playerRect.anchoredPosition = new Vector2(0f, -360f);
        Image playerImg = playerRect.gameObject.AddComponent<Image>();
        playerImg.color = new Color(0.2f, 0.85f, 0.55f, 1f);

        TextMeshProUGUI playerLabel = CreateTMP("PlayerText", playerRect, uiFont, "\uAE30\uCCB4", 22f, TextAlignmentOptions.Center);
        StretchFull(playerLabel.rectTransform);

        // Top HUD Bar
        RectTransform hudBar = CreateUIElement("TopHUD", playArea);
        hudBar.anchorMin = new Vector2(0f, 1f);
        hudBar.anchorMax = new Vector2(1f, 1f);
        hudBar.pivot = new Vector2(0.5f, 1f);
        hudBar.sizeDelta = new Vector2(0f, 60f);
        hudBar.anchoredPosition = Vector2.zero;
        hudBar.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.06f, 0.09f, 0.85f);

        TextMeshProUGUI scoreText = CreateTMP("ScoreText", hudBar, uiFont, "\uC810\uC218: 0", 28f, TextAlignmentOptions.MidlineLeft);
        scoreText.rectTransform.anchorMin = new Vector2(0f, 0f);
        scoreText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        scoreText.rectTransform.offsetMin = new Vector2(24f, 0f);
        scoreText.rectTransform.offsetMax = Vector2.zero;

        TextMeshProUGUI hpText = CreateTMP("HPText", hudBar, uiFont, "\uCCB4\uB825: 5", 28f, TextAlignmentOptions.MidlineRight);
        hpText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
        hpText.rectTransform.anchorMax = new Vector2(1f, 1f);
        hpText.rectTransform.offsetMin = Vector2.zero;
        hpText.rectTransform.offsetMax = new Vector2(-24f, 0f);

        // Bottom Guide Text
        TextMeshProUGUI guideText = CreateTMP("GuideText", playArea, uiFont, "\uC774\uB3D9: WASD / \uBC29\uD5A5\uD0A4  |  \uBC1C\uC0AC: Space / \uB9C8\uC6B0\uC2A4 \uD074\uB9AD", 20f, TextAlignmentOptions.Center);
        guideText.rectTransform.anchorMin = new Vector2(0f, 0f);
        guideText.rectTransform.anchorMax = new Vector2(1f, 0f);
        guideText.rectTransform.pivot = new Vector2(0.5f, 0f);
        guideText.rectTransform.sizeDelta = new Vector2(0f, 36f);
        guideText.rectTransform.anchoredPosition = new Vector2(0f, 8f);
        guideText.color = new Color(0.75f, 0.8f, 0.9f, 0.9f);

        // Game Over Panel
        RectTransform gameOverPanel = CreateUIElement("GameOverPanel", playArea);
        StretchFull(gameOverPanel);
        gameOverPanel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.78f);

        TextMeshProUGUI finalScoreText = CreateTMP("FinalScoreText", gameOverPanel, uiFont, "\uAC8C\uC784 \uC624\uBC84!", 38f, TextAlignmentOptions.Center);
        finalScoreText.rectTransform.sizeDelta = new Vector2(640f, 80f);
        finalScoreText.rectTransform.anchoredPosition = new Vector2(0f, 50f);

        RectTransform btnRect = CreateUIElement("RestartButton", gameOverPanel);
        btnRect.sizeDelta = new Vector2(260f, 64f);
        btnRect.anchoredPosition = new Vector2(0f, -45f);
        Image btnImg = btnRect.gameObject.AddComponent<Image>();
        btnImg.color = new Color(0.2f, 0.65f, 0.95f, 1f);
        Button restartBtn = btnRect.gameObject.AddComponent<Button>();
        restartBtn.targetGraphic = btnImg;

        TextMeshProUGUI btnText = CreateTMP("RestartText", btnRect, uiFont, "\uB2E4\uC2DC \uC2DC\uC791 (R)", 26f, TextAlignmentOptions.Center);
        StretchFull(btnText.rectTransform);

        gameOverPanel.gameObject.SetActive(false);

        // Attach Runtime GameManager
        Type managerType = FindRuntimeType("UIArcadeGameManager");
        if (managerType != null)
        {
            Component mgr = canvasGo.AddComponent(managerType);
            SerializedObject so = new SerializedObject(mgr);
            so.FindProperty("playArea").objectReferenceValue = playArea;
            so.FindProperty("playerRect").objectReferenceValue = playerRect;
            so.FindProperty("scoreText").objectReferenceValue = scoreText;
            so.FindProperty("hpText").objectReferenceValue = hpText;
            so.FindProperty("guideText").objectReferenceValue = guideText;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel.gameObject;
            so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
            so.FindProperty("restartButton").objectReferenceValue = restartBtn;
            so.FindProperty("uiFont").objectReferenceValue = uiFont;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogError("[UIOnlyArcade] UIArcadeGameManager 타입을 찾을 수 없습니다.");
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[UIOnlyArcade] 씬 생성 완료! 플레이 모드를 시작합니다.");
        EditorApplication.isPlaying = true;
    }

    private static RectTransform CreateUIElement(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string content, float size, TextAlignmentOptions align)
    {
        RectTransform rt = CreateUIElement(name, parent);
        TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = content;
        tmp.fontSize = size;
        tmp.alignment = align;
        tmp.color = Color.white;
        return tmp;
    }
}
