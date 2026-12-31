using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CloudPostOffice.Shop;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CloudPostOffice.EditorTools
{
    public class ShopSceneBuilder : EditorWindow
    {
        private static Sprite roundedRectSprite;
        private static Sprite circleSprite;
        private static Sprite triangleUpSprite;
        private static Sprite hexagonSprite;

        private struct ItemPreset
        {
            public string id;
            public string name;
            public string desc;
            public int price;
            public string shapeType;
            public string shapeHex;

            public ItemPreset(string id, string name, string desc, int price, string shapeType, string shapeHex)
            {
                this.id = id;
                this.name = name;
                this.desc = desc;
                this.price = price;
                this.shapeType = shapeType;
                this.shapeHex = shapeHex;
            }
        }

        [MenuItem("Tools/구름 우체국/2. Shop 씬 생성 및 열기")]
        public static void BuildShopScene()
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
            GameObject canvasObj = new GameObject("ShopCanvas");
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
            CreateCloudDeco(bg, "Cloud_BottomLeft", new Vector2(-260, -680), new Vector2(680, 140));

            RectTransform moon = CreateUIElement("Deco_Moon", bg);
            moon.anchorMin = new Vector2(1, 1);
            moon.anchorMax = new Vector2(1, 1);
            moon.pivot = new Vector2(0.5f, 0.5f);
            moon.anchoredPosition = new Vector2(-170, -340);
            moon.sizeDelta = new Vector2(145, 145);
            Image moonImg = moon.gameObject.AddComponent<Image>();
            moonImg.sprite = circleSprite;
            moonImg.color = HexColor("#FDE293");

            // 5. 상단 바 (뒤로가기 버튼 / 상점 타이틀 / 코인 캡슐)
            Button backBtn = CreateRoundedButton(bg, "Btn_Back", "<", 56, HexColor("#4A80F0"), Color.white, new Vector2(-430, 845), new Vector2(115, 115), koreanFont);

            CreateTMPText(bg, "Txt_ShopTitle", "상점", 64, FontStyles.Bold, Color.white, new Vector2(0, 845), new Vector2(400, 100), koreanFont);

            // 우측 상단 코인 캡슐
            RectTransform coinCapsule = CreateUIElement("CoinCapsule", bg);
            coinCapsule.anchoredPosition = new Vector2(345, 845);
            coinCapsule.sizeDelta = new Vector2(270, 96);
            Image capImg = coinCapsule.gameObject.AddComponent<Image>();
            capImg.sprite = roundedRectSprite;
            capImg.type = Image.Type.Sliced;
            capImg.color = HexColor("#18224A");

            RectTransform coinIcon = CreateUIElement("CoinIcon", coinCapsule);
            coinIcon.anchoredPosition = new Vector2(-75, 0);
            coinIcon.sizeDelta = new Vector2(54, 54);
            Image coinIconImg = coinIcon.gameObject.AddComponent<Image>();
            coinIconImg.sprite = circleSprite;
            coinIconImg.color = HexColor("#FBC846");

            TextMeshProUGUI coinTxt = CreateTMPText(coinCapsule, "Txt_Coins", "260", 44, FontStyles.Bold, HexColor("#FCD056"), new Vector2(35, 0), new Vector2(160, 80), koreanFont);

            // 6. 중앙 상품 카드 리스트 (세 번째 목업 기준 4종)
            RectTransform listRoot = CreateUIElement("ItemListContainer", bg);
            listRoot.anchoredPosition = new Vector2(0, 45);
            listRoot.sizeDelta = new Vector2(960, 1060);

            VerticalLayoutGroup vlg = listRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 30f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            ItemPreset[] presets = new ItemPreset[]
            {
                new ItemPreset("hourglass", "모래시계", "시간 5초 늘리기", 120, "circle", "#F2796B"),
                new ItemPreset("magnifier", "돋보기", "우표 크게 보기", 200, "rect", "#53B88B"),
                new ItemPreset("stamp", "도장", "한 번에 두 통", 350, "triangle", "#F5A623"),
                new ItemPreset("wings", "날개", "한 번 봐주기", 500, "hexagon", "#8C6FF7")
            };

            List<ShopItemUI> createdItems = new List<ShopItemUI>();

            for (int i = 0; i < presets.Length; i++)
            {
                ShopItemUI uiRef = CreateItemCard(listRoot, presets[i], koreanFont);
                createdItems.Add(uiRef);
            }

            // 7. 하단 고정 게임 시작 버튼
            Button startBtn = CreateRoundedButton(bg, "Btn_StartGame", "게임 시작", 54, HexColor("#FBC846"), HexColor("#1E2438"), new Vector2(0, -760), new Vector2(960, 150), koreanFont);

            // 8. ShopManager 연결
            GameObject managerObj = new GameObject("ShopManager");
            ShopManager manager = managerObj.AddComponent<ShopManager>();
            manager.backButton = backBtn;
            manager.coinText = coinTxt;
            manager.shopItems = createdItems;
            manager.startGameButton = startBtn;

            // 9. 씬 저장 및 Build Settings 등록
            string scenePath = "Assets/Scenes/ShopScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            RegisterSceneInBuildSettings(scenePath, 1);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ShopSceneBuilder] ShopScene 생성 완료: " + scenePath);
        }

        private static ShopItemUI CreateItemCard(Transform parent, ItemPreset preset, TMP_FontAsset font)
        {
            RectTransform card = CreateUIElement("Card_" + preset.id, parent);
            card.sizeDelta = new Vector2(960, 235);
            Image cardBg = card.gameObject.AddComponent<Image>();
            cardBg.sprite = roundedRectSprite;
            cardBg.type = Image.Type.Sliced;
            cardBg.color = HexColor("#FAF3E6");

            // 좌측 아이콘 배경 박스
            RectTransform iconBox = CreateUIElement("IconBox", card);
            iconBox.anchoredPosition = new Vector2(-365, 0);
            iconBox.sizeDelta = new Vector2(156, 156);
            Image iconBoxImg = iconBox.gameObject.AddComponent<Image>();
            iconBoxImg.sprite = roundedRectSprite;
            iconBoxImg.type = Image.Type.Sliced;
            iconBoxImg.color = HexColor("#E8DEC8");

            // 도형 아이콘
            RectTransform shapeRt = CreateUIElement("ShapeIcon", iconBox);
            shapeRt.anchoredPosition = Vector2.zero;
            shapeRt.sizeDelta = new Vector2(96, 96);
            Image shapeImg = shapeRt.gameObject.AddComponent<Image>();
            shapeImg.color = HexColor(preset.shapeHex);

            if (preset.shapeType == "circle") shapeImg.sprite = circleSprite;
            else if (preset.shapeType == "rect") shapeImg.sprite = roundedRectSprite;
            else if (preset.shapeType == "triangle") shapeImg.sprite = triangleUpSprite;
            else shapeImg.sprite = hexagonSprite;

            // 중앙 텍스트 (아이템명 + 설명)
            TextMeshProUGUI nameTxt = CreateTMPText(card, "Txt_Name", preset.name, 46, FontStyles.Bold, HexColor("#1E2438"), new Vector2(-40, 32), new Vector2(420, 65), font);
            nameTxt.alignment = TextAlignmentOptions.Left;

            TextMeshProUGUI descTxt = CreateTMPText(card, "Txt_Desc", preset.desc, 32, FontStyles.Normal, HexColor("#5C6684"), new Vector2(-40, -32), new Vector2(420, 55), font);
            descTxt.alignment = TextAlignmentOptions.Left;

            // 우측 구매 버튼
            bool initialAffordable = 260 >= preset.price;
            Color btnColor = initialAffordable ? HexColor("#FBC846") : HexColor("#8E97B0");
            Color txtColor = initialAffordable ? HexColor("#1E2438") : Color.white;
            string btnLabel = initialAffordable ? preset.price.ToString() : ("동전 부족\n" + preset.price);
            int labelSize = initialAffordable ? 42 : 28;

            Button buyBtn = CreateRoundedButton(card, "Btn_Buy", btnLabel, labelSize, btnColor, txtColor, new Vector2(325, 0), new Vector2(235, 115), font);

            ShopItemUI itemUI = new ShopItemUI();
            itemUI.itemId = preset.id;
            itemUI.itemName = preset.name;
            itemUI.price = preset.price;
            itemUI.buyButton = buyBtn;
            itemUI.buttonBackground = buyBtn.GetComponent<Image>();
            itemUI.buttonText = buyBtn.GetComponentInChildren<TextMeshProUGUI>();
            return itemUI;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts")) AssetDatabase.CreateFolder("Assets", "Scripts");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Shop")) AssetDatabase.CreateFolder("Assets/Scripts", "Shop");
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
                if (asset != null && asset.HasCharacter('상') && asset.HasCharacter('점'))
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

            // 3. 정삼각형 (위쪽 꼭짓점)
            int tSize = 128;
            Texture2D triTex = new Texture2D(tSize, tSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < tSize; y++)
            {
                float ratio = (float)y / (tSize - 1);
                float halfW = (tSize * 0.45f) * (1f - ratio);
                for (int x = 0; x < tSize; x++)
                {
                    bool inside = y >= 10 && y <= tSize - 10 && Mathf.Abs(x - tSize * 0.5f) <= halfW;
                    triTex.SetPixel(x, y, new Color(1, 1, 1, inside ? 1f : 0f));
                }
            }
            triTex.Apply();
            triangleUpSprite = Sprite.Create(triTex, new Rect(0, 0, tSize, tSize), new Vector2(0.5f, 0.5f));

            // 4. 육각형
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
