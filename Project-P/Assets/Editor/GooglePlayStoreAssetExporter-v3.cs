using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GooglePlayStoreAssetExporter : EditorWindow
{
    private SceneAsset titleScene;
    private SceneAsset playScene;
    private SceneAsset shopScene;
    private SceneAsset endingScene;

    private string outputFolder = "images/google-play";
    private bool captureUI = true;
    private bool includeTablet = true;
    private bool includeIconAndFeature = true;
    private bool restoreOriginalScene = true;

    private Vector2 scrollPos;

    [MenuItem("Tools/Google Play/스토어 제출 이미지 추출기")]
    public static void ShowWindow()
    {
        GetWindow<GooglePlayStoreAssetExporter>("Google Play 이미지 추출기");
    }

    private void OnEnable()
    {
        AutoFindScenes();
    }

    private void AutoFindScenes()
    {
        string[] guids = AssetDatabase.FindAssets("t:Scene");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();

            if (titleScene == null && fileName.Contains("title"))
                titleScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            else if (playScene == null && (fileName.Contains("play") || fileName.Contains("game")) && !fileName.Contains("bootstrap"))
                playScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            else if (shopScene == null && fileName.Contains("shop"))
                shopScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            else if (endingScene == null && fileName.Contains("ending"))
                endingScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        GUILayout.Label("Google Play 제출용 리소스 원버튼 자동 추출기", EditorStyles.boldLabel);
        EditorGUILayout.Space(6);

        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("1. 자동 이동할 씬 연결", EditorStyles.boldLabel);
        titleScene = (SceneAsset)EditorGUILayout.ObjectField("Title 씬", titleScene, typeof(SceneAsset), false);
        playScene = (SceneAsset)EditorGUILayout.ObjectField("Play 씬", playScene, typeof(SceneAsset), false);
        shopScene = (SceneAsset)EditorGUILayout.ObjectField("Shop 씬", shopScene, typeof(SceneAsset), false);
        endingScene = (SceneAsset)EditorGUILayout.ObjectField("Ending 씬", endingScene, typeof(SceneAsset), false);

        if (GUILayout.Button("프로젝트에서 씬 자동 다시 찾기", GUILayout.Height(24)))
        {
            titleScene = null;
            playScene = null;
            shopScene = null;
            endingScene = null;
            AutoFindScenes();
        }
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("2. 추출 옵션", EditorStyles.boldLabel);
        outputFolder = EditorGUILayout.TextField("저장 경로 (프로젝트 루트 기준)", outputFolder);
        captureUI = EditorGUILayout.Toggle("Screen Space UI 포함 캡처", captureUI);
        includeTablet = EditorGUILayout.Toggle("태블릿 (1440x2560) 함께 추출", includeTablet);
        includeIconAndFeature = EditorGUILayout.Toggle("아이콘(512x512) & 그래픽(1024x500) 함께 추출", includeIconAndFeature);
        restoreOriginalScene = EditorGUILayout.Toggle("추출 완료 후 원래 씬으로 복귀", restoreOriginalScene);
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(10);

        GUI.backgroundColor = new Color(0.35f, 0.85f, 0.45f);
        if (GUILayout.Button("원버튼 일괄 추출 (Title / Play / Shop / Ending + 모든 규격)", GUILayout.Height(46)))
        {
            RunOneButtonBatchExport();
        }
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(10);

        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("3. 개별 씬 즉시 이동 및 캡처 (원버튼)", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Title 씬 이동 후 캡처", GUILayout.Height(32)))
            CaptureSingleSceneAllSizes(titleScene, "title");
        if (GUILayout.Button("Play 씬 이동 후 캡처", GUILayout.Height(32)))
            CaptureSingleSceneAllSizes(playScene, "play");
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Shop 씬 이동 후 캡처", GUILayout.Height(32)))
            CaptureSingleSceneAllSizes(shopScene, "shop");
        if (GUILayout.Button("Ending 씬 이동 후 캡처", GUILayout.Height(32)))
            CaptureSingleSceneAllSizes(endingScene, "ending");
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("4. 현재 열려있는 화면만 규격별 추출", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("아이콘\n(512x512)", GUILayout.Height(34)))
            CaptureCurrentCamera("icon.png", 512, 512, true);
        if (GUILayout.Button("그래픽 이미지\n(1024x500)", GUILayout.Height(34)))
            CaptureCurrentCamera("feature-graphic.png", 1024, 500, false);
        if (GUILayout.Button("현재 화면\n폰+태블릿", GUILayout.Height(34)))
        {
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            CaptureCurrentCamera($"phone-{stamp}.png", 1080, 1920, false);
            if (includeTablet)
                CaptureCurrentCamera($"tablet-{stamp}.png", 1440, 2560, false);
        }
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.EndVertical();

        EditorGUILayout.Space(8);
        if (GUILayout.Button("저장 폴더 열기", GUILayout.Height(28)))
        {
            string fullDir = GetFullOutputDirectory();
            Directory.CreateDirectory(fullDir);
            EditorUtility.RevealInFinder(fullDir);
        }

        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "안내:\n" +
            "- Play 모드에서는 씬 전환이 제한되므로 에디트 모드에서 버튼을 눌러주세요.\n" +
            "- 실행 전 현재 작업 중인 씬의 변경사항 저장 여부를 확인합니다.\n" +
            "- Play 씬은 제출 문서 규격에 맞춰 phone-play.png 와 phone-play-combo.png 가 함께 저장됩니다.",
            MessageType.Info);

        EditorGUILayout.EndScrollView();
    }

    private void RunOneButtonBatchExport()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("안내", "플레이 모드를 중지한 뒤 에디트 모드에서 원버튼 일괄 추출을 실행해주세요.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScenePath = SceneManager.GetActiveScene().path;
        List<string> savedLogs = new List<string>();

        try
        {
            if (playScene != null)
            {
                OpenSceneAsset(playScene);
                SaveSceneScreenshots("play", savedLogs);
                SaveSceneScreenshots("play-combo", savedLogs);

                if (includeIconAndFeature)
                {
                    if (CaptureCurrentCamera("icon.png", 512, 512, true, false))
                        savedLogs.Add("icon.png (512x512)");
                    if (CaptureCurrentCamera("feature-graphic.png", 1024, 500, false, false))
                        savedLogs.Add("feature-graphic.png (1024x500)");
                }
            }

            if (shopScene != null)
            {
                OpenSceneAsset(shopScene);
                SaveSceneScreenshots("shop", savedLogs);
            }

            if (titleScene != null)
            {
                OpenSceneAsset(titleScene);
                SaveSceneScreenshots("title", savedLogs);
            }

            if (endingScene != null)
            {
                OpenSceneAsset(endingScene);
                SaveSceneScreenshots("ending", savedLogs);
            }
        }
        finally
        {
            if (restoreOriginalScene && !string.IsNullOrEmpty(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }

        string fullDir = GetFullOutputDirectory();
        if (savedLogs.Count > 0)
        {
            string summary = string.Join("\n", savedLogs);
            Debug.Log($"[Google Play 일괄 추출 완료]\n경로: {fullDir}\n{summary}");
            EditorUtility.DisplayDialog("일괄 추출 완료", $"총 {savedLogs.Count}개의 파일이 추출되었습니다.\n\n저장 경로:\n{fullDir}\n\n[생성된 파일]\n{summary}", "확인");
        }
        else
        {
            EditorUtility.DisplayDialog("알림", "연결된 씬이 없어 이미지를 추출하지 못했습니다. 상단에서 Title/Play/Shop/Ending 씬을 지정해주세요.", "확인");
        }
    }

    private void CaptureSingleSceneAllSizes(SceneAsset sceneAsset, string sceneKey)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("안내", "플레이 모드를 중지한 뒤 실행해주세요.", "확인");
            return;
        }

        if (sceneAsset == null)
        {
            EditorUtility.DisplayDialog("오류", $"{sceneKey} 씬이 연결되어 있지 않습니다.", "확인");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        OpenSceneAsset(sceneAsset);
        List<string> savedLogs = new List<string>();
        SaveSceneScreenshots(sceneKey, savedLogs);

        if (savedLogs.Count > 0)
        {
            string fullDir = GetFullOutputDirectory();
            EditorUtility.DisplayDialog("캡처 완료", $"{sceneAsset.name} 씬 추출 완료:\n{string.Join("\n", savedLogs)}\n\n경로: {fullDir}", "확인");
        }
    }

    private void OpenSceneAsset(SceneAsset sceneAsset)
    {
        string path = AssetDatabase.GetAssetPath(sceneAsset);
        EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        Canvas.ForceUpdateCanvases();
    }

    private void SaveSceneScreenshots(string key, List<string> logs)
    {
        string phoneFile = $"phone-{key}.png";
        if (CaptureCurrentCamera(phoneFile, 1080, 1920, false, false))
            logs.Add($"{phoneFile} (1080x1920)");

        if (includeTablet)
        {
            string tabletFile = $"tablet-{key}.png";
            if (CaptureCurrentCamera(tabletFile, 1440, 2560, false, false))
                logs.Add($"{tabletFile} (1440x2560)");
        }
    }

    private string GetFullOutputDirectory()
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.Combine(projectRoot, outputFolder);
    }

    private bool CaptureCurrentCamera(string fileName, int width, int height, bool includeAlpha32Bit, bool showPopup = true)
    {
        Camera targetCamera = Camera.main;
        if (targetCamera == null)
            targetCamera = UnityEngine.Object.FindFirstObjectByType<Camera>();

        if (targetCamera == null)
        {
            Debug.LogWarning($"[Google Play 추출 건너뜀] '{SceneManager.GetActiveScene().name}' 씬에 카메라가 없어 {fileName} 캡처를 건너뜁니다.");
            return false;
        }

        Canvas[] canvases = null;
        RenderMode[] originalModes = null;
        Camera[] originalCameras = null;
        float[] originalPlaneDistances = null;

        if (captureUI)
        {
            canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            originalModes = new RenderMode[canvases.Length];
            originalCameras = new Camera[canvases.Length];
            originalPlaneDistances = new float[canvases.Length];

            for (int i = 0; i < canvases.Length; i++)
            {
                originalModes[i] = canvases[i].renderMode;
                originalCameras[i] = canvases[i].worldCamera;
                originalPlaneDistances[i] = canvases[i].planeDistance;

                if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = targetCamera;
                    canvases[i].planeDistance = Mathf.Max(targetCamera.nearClipPlane + 0.1f, 1f);
                }
            }
            Canvas.ForceUpdateCanvases();
        }

        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture prevTarget = targetCamera.targetTexture;
        RenderTexture prevActive = RenderTexture.active;

        try
        {
            targetCamera.targetTexture = rt;
            targetCamera.Render();

            RenderTexture.active = rt;
            TextureFormat texFormat = includeAlpha32Bit ? TextureFormat.RGBA32 : TextureFormat.RGB24;
            Texture2D screenShot = new Texture2D(width, height, texFormat, false);
            screenShot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            screenShot.Apply();

            byte[] bytes = screenShot.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(screenShot);

            string fullDir = GetFullOutputDirectory();
            Directory.CreateDirectory(fullDir);
            string fullPath = Path.Combine(fullDir, fileName);
            File.WriteAllBytes(fullPath, bytes);

            float sizeKB = bytes.Length / 1024f;
            float sizeMB = sizeKB / 1024f;

            string warning = "";
            if (includeAlpha32Bit && sizeMB > 1.0f)
                warning = " [주의: 1MB 초과]";
            else if (!includeAlpha32Bit && sizeMB > 8.0f)
                warning = " [주의: 8MB 초과]";

            Debug.Log($"[Google Play 이미지 추출] {fullPath} ({width}x{height}, {sizeKB:F1} KB){warning}");

            if (showPopup)
            {
                EditorUtility.DisplayDialog("추출 완료", $"저장 경로:\n{fullPath}\n규격: {width}x{height} ({sizeKB:F1} KB){warning}", "확인");
            }
            return true;
        }
        finally
        {
            targetCamera.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(rt);

            if (captureUI && canvases != null)
            {
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] != null)
                    {
                        canvases[i].renderMode = originalModes[i];
                        canvases[i].worldCamera = originalCameras[i];
                        canvases[i].planeDistance = originalPlaneDistances[i];
                    }
                }
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
