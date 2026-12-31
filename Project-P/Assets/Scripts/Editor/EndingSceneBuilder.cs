using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CloudPostOffice.Ending;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CloudPostOffice.EditorTools
{
    public class EndingSceneBuilder : EditorWindow
    {
        private static Sprite roundedRectSprite;
        private static Sprite circleSprite;
        private static Sprite triangleDownSprite;

        [MenuItem("Tools/구름 우체국/4. Ending 씬 생성 및 열기")]
        public static void BuildEndingScene()
        {
            EnsureFolders();
            CreateProceduralSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. 메인 카메라
            GameObject camObj = new GameObject("Main Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = HexColor("#24346D");
            cam.orthographic = true;
            camObj.tag = "MainCamera";

            // 2. EventSystem (New Input System 대응)
            GameObject eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<StandaloneInputModule>();
#endif

            // 3. Canvas (1080 x 1920 세로형 고정 비율 스케일러)
            GameObject canvasObj = new GameObject("EndingCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            TMP_FontAsset koreanFont = FindKoreanTMPFont();

            // 4. 배경 및 구름/달 데코레이션
            RectTransform bg = CreateUIElement("Background", canvasObj.transform);
            StretchFull(bg);
            bg.gameObject.AddComponent<Image>().color = HexColor("#24346D");

            CreateCloudDeco(bg, "Cloud_TopLeft", new Vector2(-340, 560), new Vector2(560, 150));
            CreateCloudDeco(bg, "Cloud_MidRight", new Vector2(380, 320), new Vector2(520, 180));
            CreateCloudDeco(bg, "Cloud_MidLeft", new Vector2(-360, -40), new Vector2(540, 130));
            CreateCloudDeco(bg, "Cloud_BottomRight", new Vector2(300, -420), new Vector2(620, 160));

            RectTransform moon = CreateUIElement("Deco_Moon", bg);
            moon.anchorMin = new Vector2(1, 1);
            moon.anchorMax = new Vector2(1, 1);
            moon.pivot = new Vector2(0.5f, 0.5f);
            moon.anchoredPosition = new Vector2(-170, -340);
            moon.sizeDelta = new Vector2(145, 145);
            Image moonImg = moon.gameObject.AddComponent<Image>();
            moonImg.sprite = circleSprite;
            moonImg.color = HexColor("#FDE293");

            // 5. 상단 타이틀 및 편지 봉투 심볼
            CreateSmallEnvelopeGraphic(bg, new Vector2(0, 770));
            CreateTMPText(bg, "Txt_EndingTitle", "업무 종료", 78, FontStyles.Bold, Color.white, new Vector2(0, 610), new Vector2(700, 100), koreanFont);

            // 6. 중앙 결과 보드 카드
            RectTransform board = CreateUIElement("ResultBoard", bg);
            board.anchoredPosition = new Vector2(0, 120);
            board.sizeDelta = new Vector2(880, 740);
            Image boardImg = board.gameObject.AddComponent<Image>();
            boardImg.sprite = roundedRectSprite;
            boardImg.type = Image.Type.Sliced;
            boardImg.color = HexColor("#FAF3E6");

            // NEW 최고 기록 배지
            RectTransform badge = CreateUIElement("Badge_NewBest", board);
            badge.anchoredPosition = new Vector2(0, 295);
            badge.sizeDelta = new Vector2(320, 64);
            Image badgeImg = badge.gameObject.AddComponent<Image>();
            badgeImg.sprite = roundedRectSprite;
            badgeImg.type = Image.Type.Sliced;
            badgeImg.color = HexColor("#F2796B");
            CreateTMPText(badge, "Txt_NewBadge", "NEW! 최고 기록", 32, FontStyles.Bold, Color.white, Vector2.zero, new Vector2(300, 56), koreanFont);

            // 최종 점수 라벨 및 수치
            CreateTMPText(board, "Txt_FinalScoreLabel", "최종 점수", 36, FontStyles.Bold, HexColor("#5C6684"), new Vector2(0, 200), new Vector2(500, 60), koreanFont);
            TextMeshProUGUI finalScoreTxt = CreateTMPText(board, "Txt_FinalScore", "1,240", 112, FontStyles.Bold, HexColor("#1E2438"), new Vector2(0, 95), new Vector2(760, 130), koreanFont);

            // 구분선
            RectTransform divider = CreateUIElement("Divider", board);
            divider.anchoredPosition = new Vector2(0, -10);
            divider.sizeDelta = new Vector2(740, 4);
            divider.gameObject.AddComponent<Image>().color = HexColor("#E5DAC3");

            // 최고 기록 & 최대 연속 콤보 행
            TextMeshProUGUI bestScoreTxt = CreateTMPText(board, "Txt_BestScore", "최고 기록  4,120", 38, FontStyles.Bold, HexColor("#4A5578"), new Vector2(-180, -85), new Vector2(380, 60), koreanFont);
            TextMeshProUGUI maxComboTxt = CreateTMPText(board, "Txt_MaxCombo", "최대 연속  3통", 38, FontStyles.Bold, HexColor("#4A5578"), new Vector2(180, -85), new Vector2(380, 60), koreanFont);

            // 획득 동전 캡슐 박스
            RectTransform rewardBox = CreateUIElement("RewardCoinBox", board);
            rewardBox.anchoredPosition = new Vector2(0, -225);
            rewardBox.sizeDelta = new Vector2(740, 145);
            Image rewardBoxImg = rewardBox.gameObject.AddComponent<Image>();
            rewardBoxImg.sprite = roundedRectSprite;
            rewardBoxImg.type = Image.Type.Sliced;
            rewardBoxImg.color = HexColor("#EFE4D0");

            CreateTMPText(rewardBox, "Txt_RewardLabel", "획득 동전", 36, FontStyles.Bold, HexColor("#5C6684"), new Vector2(-210, 0), new Vector2(240, 60), koreanFont);

            RectTransform coinIcon = CreateUIElement("RewardCoinIcon", rewardBox);
            coinIcon.anchoredPosition = new Vector2(30, 0);
            coinIcon.sizeDelta = new Vector2(62, 62);
            Image coinIconImg = coinIcon.gameObject.AddComponent<Image>();
            coinIconImg.sprite = circleSprite;
            coinIconImg.color = HexColor("#FBC846");

            TextMeshProUGUI earnedCoinsTxt = CreateTMPText(rewardBox, "Txt_EarnedCoins", "+82", 52, FontStyles.Bold, HexColor("#1E2438"), new Vector2(165, 0), new Vector2(200, 70), koreanFont);
            earnedCoinsTxt.alignment = TextAlignmentOptions.Left;

            // 7. 하단 보유 동전 및 3개 액션 버튼 (다시 하기 / 상점 / 타이틀로)
            TextMeshProUGUI totalCoinsTxt = CreateTMPText(bg, "Txt_TotalCoins", "보유 동전  342", 38, FontStyles.Bold, HexColor("#FCD056"), new Vector2(0, -325), new Vector2(600, 60), koreanFont);

            Button retryBtn = CreateRoundedButton(bg, "Btn_Retry", "다시 하기", 52, HexColor("#FBC846"), HexColor("#1E2438"), new Vector2(0, -455), new Vector2(880, 150), koreanFont);

            Button shopBtn = CreateRoundedButton(bg, "Btn_Shop", "상점", 44, HexColor("#4A80F0"), Color.white, new Vector2(-225, -635), new Vector2(422, 135), koreanFont);
            Button titleBtn = CreateRoundedButton(bg, "Btn_Title", "타이틀로", 44, HexColor("#53B88B"), Color.white, new Vector2(225, -635), new Vector2(422, 135), koreanFont);

            // 8. EndingManager 연결
            GameObject managerObj = new GameObject("EndingManager");
            EndingManager manager = managerObj.AddComponent<EndingManager>();
            manager.finalScoreText = finalScoreTxt;
            manager.newBestBadge = badge.gameObject;
            manager.bestScoreText = bestScoreTxt;
            manager.maxComboText = maxComboTxt;
            manager.earnedCoinsText = earnedCoinsTxt;
            manager.totalCoinsText = totalCoinsTxt;
            manager.retryButton = retryBtn;
            manager.shopButton = shopBtn;
            manager.titleButton = titleBtn;

            // 9. 씬 저장 및 Build Settings 등록 (인덱스 3)
            string scenePath = "Assets/Scenes/EndingScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            RegisterSceneInBuildSettings(scenePath, 3);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EndingSceneBuilder] EndingScene 생성 완료: " + scenePath);
        }

        private static void CreateSmallEnvelopeGraphic(Transform parent, Vector2 pos)
        {
            RectTransform envRoot = CreateUIElement("Envelope_Mini", parent);
            envRoot.anchoredPosition = pos;
            envRoot.sizeDelta = new Vector2(220, 148);

            Image body = envRoot.gameObject.AddComponent<Image>();
            body.sprite = roundedRectSprite;
            body.type = Image.Type.Sliced;
            body.color = HexColor("#FAF3E6");

            RectTransform flap = CreateUIElement("Envelope_Flap", envRoot);
            flap.anchorMin = new Vector2(0.5f, 1f);
            flap.anchorMax = new Vector2(0.5f, 1f);
            flap.pivot = new Vector2(0.5f, 1f);
            flap.anchoredPosition = new Vector2(0, -4);
            flap.sizeDelta = new Vector2(204, 84);
            Image flapImg = flap.gameObject.AddComponent<Image>();
            flapImg.sprite = triangleDownSprite;
            flapImg.color = HexColor("#EFE4D0");

            RectTransform seal = CreateUIElement("Envelope_Seal", envRoot);
            seal.anchorMin = new Vector2(1f, 1f);
            seal.anchorMax = new Vector2(1f, 1f);
            seal.pivot = new Vector2(0.5f, 0.5f);
            seal.anchoredPosition = new Vector2(-40, -40);
            seal.sizeDelta = new Vector2(38, 38);
            Image sealImg = seal.gameObject.AddComponent<Image>();
            sealImg.sprite = circleSprite;
            sealImg.color = HexColor("#F2796B");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts")) AssetDatabase.CreateFolder("Assets", "Scripts");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Ending")) AssetDatabase.CreateFolder("Assets/Scripts", "Ending");
        }

        private static void CreateCloudDeco(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            RectTransform rt = CreateUIElement(name, parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = roundedRectSprite;
            img.type = Image.Type.Sliced;
            img.color = HexColor("#2E4182");
        }

        private static Button CreateRoundedButton(Transform parent, string name, string label, int fontSize, Color bgColor, Color textColor, Vector2 pos, Vector2 size, TMP_FontAsset font)
        {
            RectTransform rt = CreateUIElement(name, parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = roundedRectSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            CreateTMPText(rt, "Text", label, fontSize, FontStyles.Bold, textColor, Vector2.zero, size, font);
            return btn;
        }

        private static TextMeshProUGUI CreateTMPText(Transform parent, string name, string content, int fontSize, FontStyles style, Color color, Vector2 pos, Vector2 size, TMP_FontAsset font)
        {
            RectTransform rt = CreateUIElement(name, parent);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            if (font != null) tmp.font = font;
            return tmp;
        }

        private static RectTransform CreateUIElement(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            return rt;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_FontAsset FindKoreanTMPFont()
        {
            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (asset != null && asset.HasCharacter('업') && asset.HasCharacter('종'))
                {
                    return asset;
                }
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static void CreateProceduralSprites()
        {
            // 1. 둥근 사각형
            int size = 64;
            int radius = 18;
            Texture2D rectTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    rectTex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            rectTex.Apply();
            roundedRectSprite = Sprite.Create(rectTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));

            // 2. 원형
            int cSize = 128;
            Texture2D circleTex = new Texture2D(cSize, cSize, TextureFormat.RGBA32, false);
            float center = (cSize - 1) * 0.5f;
            float maxR = cSize * 0.5f - 1f;
            for (int y = 0; y < cSize; y++)
            {
                for (int x = 0; x < cSize; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(maxR - dist + 0.5f);
                    circleTex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            circleTex.Apply();
            circleSprite = Sprite.Create(circleTex, new Rect(0, 0, cSize, cSize), new Vector2(0.5f, 0.5f));

            // 3. 역삼각형 (봉투 덮개)
            int tW = 128, tH = 64;
            Texture2D triTex = new Texture2D(tW, tH, TextureFormat.RGBA32, false);
            for (int y = 0; y < tH; y++)
            {
                float ratio = 1f - ((float)y / (tH - 1));
                float halfWidth = (tW * 0.5f) * (1f - ratio);
                for (int x = 0; x < tW; x++)
                {
                    float distFromCenter = Mathf.Abs(x - tW * 0.5f);
                    float alpha = distFromCenter <= halfWidth ? 1f : 0f;
                    triTex.SetPixel(x, y, new Color(1, 1, 1, alpha));
                }
            }
            triTex.Apply();
            triangleDownSprite = Sprite.Create(triTex, new Rect(0, 0, tW, tH), new Vector2(0.5f, 0.5f));
        }

        private static void RegisterSceneInBuildSettings(string scenePath, int targetIndex)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            if (targetIndex >= 0 && targetIndex <= scenes.Count)
                scenes.Insert(targetIndex, new EditorBuildSettingsScene(scenePath, true));
            else
                scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static Color HexColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
