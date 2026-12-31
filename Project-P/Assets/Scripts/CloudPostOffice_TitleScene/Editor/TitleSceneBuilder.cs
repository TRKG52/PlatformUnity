using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using CloudPostOffice.Title;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace CloudPostOffice.EditorTools
{
    public class TitleSceneBuilder : EditorWindow
    {
        private static Sprite roundedRectSprite;
        private static Sprite circleSprite;
        private static Sprite triangleDownSprite;

        [MenuItem("Tools/구름 우체국/1. Title 씬 생성 및 열기")]
        public static void BuildTitleScene()
        {
            EnsureFolders();
            CreateProceduralSprites();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = HexColor("#24346D");
            cam.orthographic = true;
            camObj.tag = "MainCamera";

            GameObject eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            eventObj.AddComponent<InputSystemUIInputModule>();
#else
            eventObj.AddComponent<StandaloneInputModule>();
#endif

            GameObject canvasObj = new GameObject("TitleCanvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            TMP_FontAsset koreanFont = FindKoreanTMPFont();

            RectTransform bg = CreateUIElement("Background", canvasObj.transform);
            StretchFull(bg);
            bg.gameObject.AddComponent<Image>().color = HexColor("#24346D");

            CreateCloudDeco(bg, "Cloud_TopLeft", new Vector2(-340, 560), new Vector2(560, 150));
            CreateCloudDeco(bg, "Cloud_MidRight", new Vector2(380, 320), new Vector2(520, 180));
            CreateCloudDeco(bg, "Cloud_MidLeft", new Vector2(-360, -40), new Vector2(540, 130));
            CreateCloudDeco(bg, "Cloud_BottomRight", new Vector2(300, -420), new Vector2(620, 160));
            CreateCloudDeco(bg, "Cloud_BottomLeft", new Vector2(-220, -760), new Vector2(720, 120));

            RectTransform moon = CreateUIElement("Deco_Moon", bg);
            moon.anchorMin = new Vector2(1, 1);
            moon.anchorMax = new Vector2(1, 1);
            moon.pivot = new Vector2(0.5f, 0.5f);
            moon.anchoredPosition = new Vector2(-170, -350);
            moon.sizeDelta = new Vector2(150, 150);
            Image moonImg = moon.gameObject.AddComponent<Image>();
            moonImg.sprite = circleSprite;
            moonImg.color = HexColor("#FDE293");

            Button settingsBtn = CreateIconButton(bg, "Btn_Settings", new Vector2(1, 1), new Vector2(-120, -120), new Vector2(120, 120), HexColor("#4A80F0"));
            CreateSliderBarsIcon(settingsBtn.transform);

            CreateEnvelopeGraphic(bg, new Vector2(0, 400));

            TextMeshProUGUI titleTxt = CreateTMPText(bg, "Txt_Title", "구름 우체국", 104, FontStyles.Bold, Color.white, new Vector2(0, 125), new Vector2(920, 140), koreanFont);
            titleTxt.characterSpacing = 4f;

            CreateTMPText(bg, "Txt_Subtitle", "우표를 보고 알맞은 우체통에", 40, FontStyles.Normal, HexColor("#D8E0F5"), new Vector2(0, -5), new Vector2(850, 70), koreanFont);

            TextMeshProUGUI bestTxt = CreateTMPText(bg, "Txt_BestScore", "최고 기록  4,120", 42, FontStyles.Bold, HexColor("#FCD056"), new Vector2(0, -135), new Vector2(750, 70), koreanFont);

            Button startBtn = CreateRoundedButton(bg, "Btn_Start", "게임 시작", 56, HexColor("#FBC846"), HexColor("#1E2438"), new Vector2(0, -470), new Vector2(780, 160), koreanFont);
            Button shopBtn = CreateRoundedButton(bg, "Btn_Shop", "상점", 46, HexColor("#4A80F0"), Color.white, new Vector2(0, -670), new Vector2(780, 135), koreanFont);

            GameObject popupPanel = CreateSettingsPopup(bg, koreanFont, out Button closePopupBtn);

            GameObject managerObj = new GameObject("TitleManager");
            TitleManager manager = managerObj.AddComponent<TitleManager>();
            manager.bestScoreText = bestTxt;
            manager.startButton = startBtn;
            manager.shopButton = shopBtn;
            manager.settingsButton = settingsBtn;
            manager.closeSettingsButton = closePopupBtn;
            manager.settingsPopup = popupPanel;

            string scenePath = "Assets/Scenes/TitleScene.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            RegisterSceneInBuildSettings(scenePath, 0);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TitleSceneBuilder] TitleScene 생성 완료: " + scenePath);
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts")) AssetDatabase.CreateFolder("Assets", "Scripts");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Title")) AssetDatabase.CreateFolder("Assets/Scripts", "Title");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Shop")) AssetDatabase.CreateFolder("Assets/Scripts", "Shop");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Play")) AssetDatabase.CreateFolder("Assets/Scripts", "Play");
            if (!AssetDatabase.IsValidFolder("Assets/Scripts/Ending")) AssetDatabase.CreateFolder("Assets/Scripts", "Ending");
        }

        private static void CreateEnvelopeGraphic(Transform parent, Vector2 pos)
        {
            RectTransform envRoot = CreateUIElement("Envelope_Group", parent);
            envRoot.anchoredPosition = pos;
            envRoot.sizeDelta = new Vector2(460, 310);

            Image body = envRoot.gameObject.AddComponent<Image>();
            body.sprite = roundedRectSprite;
            body.type = Image.Type.Sliced;
            body.color = HexColor("#FAF3E6");

            RectTransform flap = CreateUIElement("Envelope_Flap", envRoot);
            flap.anchorMin = new Vector2(0.5f, 1f);
            flap.anchorMax = new Vector2(0.5f, 1f);
            flap.pivot = new Vector2(0.5f, 1f);
            flap.anchoredPosition = new Vector2(0, -6);
            flap.sizeDelta = new Vector2(430, 175);
            Image flapImg = flap.gameObject.AddComponent<Image>();
            flapImg.sprite = triangleDownSprite;
            flapImg.color = HexColor("#EFE4D0");

            RectTransform seal = CreateUIElement("Envelope_Seal", envRoot);
            seal.anchorMin = new Vector2(1f, 1f);
            seal.anchorMax = new Vector2(1f, 1f);
            seal.pivot = new Vector2(0.5f, 0.5f);
            seal.anchoredPosition = new Vector2(-80, -80);
            seal.sizeDelta = new Vector2(76, 76);
            Image sealImg = seal.gameObject.AddComponent<Image>();
            sealImg.sprite = circleSprite;
            sealImg.color = HexColor("#F2796B");
        }

        private static void CreateSliderBarsIcon(Transform parent)
        {
            float[] yOffsets = { 22f, 0f, -22f };
            float[] knobX = { -16f, 18f, -10f };

            for (int i = 0; i < 3; i++)
            {
                RectTransform line = CreateUIElement("Bar_" + i, parent);
                line.anchoredPosition = new Vector2(0, yOffsets[i]);
                line.sizeDelta = new Vector2(64, 8);
                line.gameObject.AddComponent<Image>().color = Color.white;

                RectTransform knob = CreateUIElement("Knob_" + i, parent);
                knob.anchoredPosition = new Vector2(knobX[i], yOffsets[i]);
                knob.sizeDelta = new Vector2(18, 18);
                Image kImg = knob.gameObject.AddComponent<Image>();
                kImg.sprite = circleSprite;
                kImg.color = Color.white;
            }
        }

        private static GameObject CreateSettingsPopup(Transform parent, TMP_FontAsset font, out Button closeBtn)
        {
            RectTransform overlay = CreateUIElement("SettingsPopup_Overlay", parent);
            StretchFull(overlay);
            overlay.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.08f, 0.18f, 0.78f);

            RectTransform box = CreateUIElement("PopupBox", overlay);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(780, 620);
            Image boxImg = box.gameObject.AddComponent<Image>();
            boxImg.sprite = roundedRectSprite;
            boxImg.type = Image.Type.Sliced;
            boxImg.color = HexColor("#FAF3E6");

            CreateTMPText(box, "PopupTitle", "환경 설정", 54, FontStyles.Bold, HexColor("#1E2438"), new Vector2(0, 210), new Vector2(600, 80), font);
            CreateTMPText(box, "PopupInfo", "효과음 및 배경음 설정이 적용됩니다.\n(ESC 또는 닫기 버튼으로 복귀)", 34, FontStyles.Normal, HexColor("#4A5578"), new Vector2(0, 30), new Vector2(660, 140), font);
            closeBtn = CreateRoundedButton(box, "Btn_CloseSettings", "닫기", 44, HexColor("#4A80F0"), Color.white, new Vector2(0, -180), new Vector2(460, 120), font);

            return overlay.gameObject;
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

        private static Button CreateIconButton(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color bgColor)
        {
            RectTransform rt = CreateUIElement(name, parent);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = roundedRectSprite;
            img.type = Image.Type.Sliced;
            img.color = bgColor;

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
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
                if (asset != null && asset.HasCharacter('구') && asset.HasCharacter('우'))
                {
                    return asset;
                }
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static void CreateProceduralSprites()
        {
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
