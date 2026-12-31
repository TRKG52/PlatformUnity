using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CloudPostOffice.Play;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CloudPostOffice.EditorTools
{
    public class PlaySceneBuilder : EditorWindow
    {
        private static Sprite roundedRectSprite;
        private static Sprite circleSprite;
        private static Sprite squareSprite;
        private static Sprite triangleUpSprite;
        private static Sprite hexagonSprite;

        [MenuItem("Tools/구름 우체국/3. Play 씬 생성 및 열기")]
        public static void BuildPlayScene()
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
            GameObject canvasObj = new GameObject("PlayCanvas");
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

            // 5. 상단 HUD (점수 + 일시정지 버튼 + 타이머 바)
            TextMeshProUGUI scoreTxt = CreateTMPText(bg, "Txt_Score", "1,240", 72, FontStyles.Bold, Color.white, new Vector2(-280, 845), new Vector2(400, 100), koreanFont);
            scoreTxt.alignment = TextAlignmentOptions.Left;

            Button pauseBtn = CreateRoundedButton(bg, "Btn_Pause", "", 40, HexColor("#4A80F0"), Color.white, new Vector2(420, 845), new Vector2(120, 120), koreanFont);
            CreatePauseBarsIcon(pauseBtn.transform);

            // 타이머 게이지 배경 및 채우기
            RectTransform timerBg = CreateUIElement("TimerBar_Bg", bg);
            timerBg.anchoredPosition = new Vector2(0, 740);
            timerBg.sizeDelta = new Vector2(960, 28);
            Image timerBgImg = timerBg.gameObject.AddComponent<Image>();
            timerBgImg.sprite = roundedRectSprite;
            timerBgImg.type = Image.Type.Sliced;
            timerBgImg.color = HexColor("#18224A");

            RectTransform timerFill = CreateUIElement("TimerBar_Fill", timerBg);
            StretchFull(timerFill);
            Image timerFillImg = timerFill.gameObject.AddComponent<Image>();
            timerFillImg.sprite = roundedRectSprite;
            timerFillImg.type = Image.Type.Filled;
            timerFillImg.fillMethod = Image.FillMethod.Horizontal;
            timerFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            timerFillImg.fillAmount = 0.72f;
            timerFillImg.color = HexColor("#FBC846");

            // 6. 연속 콤보 텍스트
            TextMeshProUGUI comboTxt = CreateTMPText(bg, "Txt_Combo", "연속 3통", 46, FontStyles.Bold, HexColor("#FBC846"), new Vector2(0, 535), new Vector2(600, 70), koreanFont);

            // 7. 중앙 우표 카드 (두 번째 목업 기준)
            RectTransform card = CreateUIElement("StampCard", bg);
            card.anchoredPosition = new Vector2(0, 110);
            card.sizeDelta = new Vector2(680, 680);
            Image cardImg = card.gameObject.AddComponent<Image>();
            cardImg.sprite = roundedRectSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = HexColor("#FAF3E6");

            CreateTMPText(card, "Txt_Prompt", "이 우표는 어느 우체통?", 36, FontStyles.Bold, HexColor("#5C6684"), new Vector2(0, 265), new Vector2(580, 60), koreanFont);

            // 우표 테두리 프레임
            RectTransform stampOuter = CreateUIElement("StampOuterFrame", card);
            stampOuter.anchoredPosition = new Vector2(0, 25);
            stampOuter.sizeDelta = new Vector2(390, 390);
            Image outerImg = stampOuter.gameObject.AddComponent<Image>();
            outerImg.sprite = roundedRectSprite;
            outerImg.type = Image.Type.Sliced;
            outerImg.color = HexColor("#E5DAC3");

            // 우표 흰색 배경
            RectTransform stampInner = CreateUIElement("StampInnerBg", stampOuter);
            stampInner.anchoredPosition = Vector2.zero;
            stampInner.sizeDelta = new Vector2(354, 354);
            Image innerImg = stampInner.gameObject.AddComponent<Image>();
            innerImg.sprite = roundedRectSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = Color.white;

            // 우표 중앙 도형 이미지
            RectTransform shapeRect = CreateUIElement("StampShapeIcon", stampInner);
            shapeRect.anchoredPosition = Vector2.zero;
            shapeRect.sizeDelta = new Vector2(240, 240);
            Image shapeImg = shapeRect.gameObject.AddComponent<Image>();
            shapeImg.sprite = circleSprite;
            shapeImg.color = HexColor("#F2796B");

            // 카드 하단 도형 이름 라벨
            TextMeshProUGUI stampLabelTxt = CreateTMPText(card, "Txt_StampLabel", "동그라미", 58, FontStyles.Bold, HexColor("#1E2438"), new Vector2(0, -245), new Vector2(580, 80), koreanFont);

            // 8. 하단 4지선다 버튼 그리드 (2x2)
            RectTransform gridRoot = CreateUIElement("ChoiceGrid", bg);
            gridRoot.anchoredPosition = new Vector2(0, -560);
            gridRoot.sizeDelta = new Vector2(960, 460);

            GridLayoutGroup grid = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(462, 212);
            grid.spacing = new Vector2(36, 36);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;

            string[] btnLabels = { "동그라미", "네모", "세모", "육각형" };
            string[] btnBgHex = { "#F2796B", "#53B88B", "#F5A623", "#8C6FF7" };
            string[] btnSlotHex = { "#B5483C", "#2E7D5B", "#B37409", "#593EC4" };
            Color[] btnTextColors = { HexColor("#1E2438"), HexColor("#1E2438"), HexColor("#1E2438"), HexColor("#1E2438") };
            Sprite[] sprites = { circleSprite, squareSprite, triangleUpSprite, hexagonSprite };

            Button[] choiceBtns = new Button[4];

            for (int i = 0; i < 4; i++)
            {
                choiceBtns[i] = CreateMailboxButton(
                    gridRoot,
                    "Btn_Choice_" + i,
                    btnLabels[i],
                    HexColor(btnBgHex[i]),
                    HexColor(btnSlotHex[i]),
                    btnTextColors[i],
                    sprites[i],
                    koreanFont
                );
            }

            // 9. 일시정지 팝업
            GameObject pausePopup = CreatePausePopup(bg, koreanFont, out Button resumeBtn, out Button quitBtn);

            // 10. PlayManager 연결
            GameObject managerObj = new GameObject("PlayManager");
            PlayManager manager = managerObj.AddComponent<PlayManager>();
            manager.scoreText = scoreTxt;
            manager.pauseButton = pauseBtn;
            manager.timerFillImage = timerFillImg;
            manager.comboText = comboTxt;
            manager.cardTransform = card;
            manager.stampShapeRect = shapeRect;
            manager.stampShapeImage = shapeImg;
            manager.stampLabelText = stampLabelTxt;
            manager.choiceButtons = choiceBtns;
            manager.shapeSprites = sprites;
            manager.pausePopup = pausePopup;
            manager.resumeButton = resumeBtn;
            manager.quitToTitleButton = quitBtn;

            // 11. 씬 저장 및 Build Settings 등록
            string scenePath = "Assets/Scenes/PlayScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            RegisterSceneInBuildSettings(scenePath, 2);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PlaySceneBuilder] PlayScene 생성 완료: " + scenePath);
        }

        private static Button CreateMailboxButton(Transform parent, string name, string label, Color bgColor, Color slotColor, Color textColor, Sprite iconSprite, TMP_FontAsset font)
        {
            RectTransform rt = CreateUIElement(name, parent);
            rt.sizeDelta = new Vector2(462, 212);

            Image bgImg = rt.gameObject.AddComponent<Image>();
            bgImg.sprite = roundedRectSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = bgColor;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;

            // 우체통 상단 투입구 슬롯 디테일
            RectTransform slot = CreateUIElement("MailSlot", rt);
            slot.anchoredPosition = new Vector2(0, 68);
            slot.sizeDelta = new Vector2(390, 14);
            Image slotImg = slot.gameObject.AddComponent<Image>();
            slotImg.sprite = roundedRectSprite;
            slotImg.type = Image.Type.Sliced;
            slotImg.color = slotColor;

            // 좌측 흰색 도형 아이콘
            RectTransform iconRt = CreateUIElement("ShapeIcon", rt);
            iconRt.anchoredPosition = new Vector2(-125, -15);
            iconRt.sizeDelta = new Vector2(92, 92);
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;

            // 우측 텍스트 라벨
            TextMeshProUGUI txt = CreateTMPText(rt, "Label", label, 46, FontStyles.Bold, textColor, new Vector2(55, -15), new Vector2(240, 80), font);
            txt.alignment = TextAlignmentOptions.Left;

            return btn;
        }

        private static void CreatePauseBarsIcon(Transform parent)
        {
            float[] xOffsets = { -16f, 16f };
            for (int i = 0; i < 2; i++)
            {
                RectTransform bar = CreateUIElement("PauseBar_" + i, parent);
                bar.anchoredPosition = new Vector2(xOffsets[i], 0);
                bar.sizeDelta = new Vector2(14, 48);
                Image img = bar.gameObject.AddComponent<Image>();
                img.sprite = roundedRectSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
        }

        private static GameObject CreatePausePopup(Transform parent, TMP_FontAsset font, out Button resumeBtn, out Button quitBtn)
        {
            RectTransform overlay = CreateUIElement("PausePopup_Overlay", parent);
            StretchFull(overlay);
            overlay.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.18f, 0.80f);

            RectTransform box = CreateUIElement("PauseBox", overlay);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(760, 640);
            Image boxImg = box.gameObject.AddComponent<Image>();
            boxImg.sprite = roundedRectSprite;
            boxImg.type = Image.Type.Sliced;
            boxImg.color = HexColor("#FAF3E6");

            CreateTMPText(box, "PauseTitle", "일시 정지", 56, FontStyles.Bold, HexColor("#1E2438"), new Vector2(0, 200), new Vector2(600, 80), font);

            resumeBtn = CreateRoundedButton(box, "Btn_Resume", "계속하기", 46, HexColor("#FBC846"), HexColor("#1E2438"), new Vector2(0, 15), new Vector2(540, 130), font);
            quitBtn = CreateRoundedButton(box, "Btn_QuitToTitle", "타이틀로 나가기", 42, HexColor("#4A80F0"), Color.white, new Vector2(0, -155), new Vector2(540, 120), font);

            return overlay.gameObject;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts")) AssetDatabase.CreateFolder("Assets", "Scripts");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Play")) AssetDatabase.CreateFolder("Assets/Scripts", "Play");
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

            if (!string.IsNullOrEmpty(label))
            {
                CreateTMPText(rt, "Text", label, fontSize, FontStyles.Bold, textColor, Vector2.zero, size, font);
            }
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
                if (asset != null && asset.HasCharacter('동') && asset.HasCharacter('우'))
                {
                    return asset;
                }
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static void CreateProceduralSprites()
        {
            // 1. 둥근 사각형 (9-Slice)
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

            // 3. 정사각형 (네모 우표/아이콘용)
            int sSize = 128;
            Texture2D sqTex = new Texture2D(sSize, sSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < sSize; y++)
            {
                for (int x = 0; x < sSize; x++)
                {
                    bool inside = x >= 14 && x <= sSize - 15 && y >= 14 && y <= sSize - 15;
                    sqTex.SetPixel(x, y, new Color(1, 1, 1, inside ? 1f : 0f));
                }
            }
            sqTex.Apply();
            squareSprite = Sprite.Create(sqTex, new Rect(0, 0, sSize, sSize), new Vector2(0.5f, 0.5f));

            // 4. 정삼각형 (위쪽 꼭짓점)
            int tSize = 128;
            Texture2D triTex = new Texture2D(tSize, tSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < tSize; y++)
            {
                float ratio = (float)y / (tSize - 1);
                float halfW = (tSize * 0.45f) * (1f - ratio);
                for (int x = 0; x < tSize; x++)
                {
                    bool inside = y >= 12 && y <= tSize - 12 && Mathf.Abs(x - tSize * 0.5f) <= halfW;
                    triTex.SetPixel(x, y, new Color(1, 1, 1, inside ? 1f : 0f));
                }
            }
            triTex.Apply();
            triangleUpSprite = Sprite.Create(triTex, new Rect(0, 0, tSize, tSize), new Vector2(0.5f, 0.5f));

            // 5. 육각형
            int hSize = 128;
            Texture2D hexTex = new Texture2D(hSize, hSize, TextureFormat.RGBA32, false);
            Vector2 hCenter = new Vector2(hSize * 0.5f, hSize * 0.5f);
            float r = hSize * 0.44f;
            for (int y = 0; y < hSize; y++)
            {
                for (int x = 0; x < hSize; x++)
                {
                    float px = Mathf.Abs(x - hCenter.x);
                    float py = Mathf.Abs(y - hCenter.y);
                    bool inside = (py <= r * 0.866f) && (px * 0.866f + py * 0.5f <= r * 0.866f);
                    hexTex.SetPixel(x, y, new Color(1, 1, 1, inside ? 1f : 0f));
                }
            }
            hexTex.Apply();
            hexagonSprite = Sprite.Create(hexTex, new Rect(0, 0, hSize, hSize), new Vector2(0.5f, 0.5f));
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
