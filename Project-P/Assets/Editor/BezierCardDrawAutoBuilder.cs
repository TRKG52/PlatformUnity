using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class BezierCardDrawAutoBuilder
{
    private const string ScriptFolder = "Assets/Scripts/CardDraw";
    private const string PrefabFolder = "Assets/Prefabs/CardDraw";
    private const string PendingSetupKey = "BezierCardDraw_PendingSetup";

    [MenuItem("Tools/Card Game/Build Bezier Card Draw Scene")]
    public static void BuildAll()
    {
        EnsureFolders();
        GenerateRuntimeScripts();

        EditorPrefs.SetBool(PendingSetupKey, true);
        AssetDatabase.Refresh();

        if (!EditorApplication.isCompiling)
        {
            CompleteSceneSetup();
        }
    }

    [DidReloadScripts]
    private static void OnScriptsReloaded()
    {
        if (EditorPrefs.GetBool(PendingSetupKey, false))
        {
            CompleteSceneSetup();
        }
    }

    private static void EnsureFolders()
    {
        if (!Directory.Exists(ScriptFolder)) Directory.CreateDirectory(ScriptFolder);
        if (!Directory.Exists(PrefabFolder)) Directory.CreateDirectory(PrefabFolder);
    }

    private static void GenerateRuntimeScripts()
    {
        string cardScript = @"using System.Collections;
using UnityEngine;

public class CardDrawBezier : MonoBehaviour
{
    [Header(""애니메이션 설정"")]
    [SerializeField] private float drawDuration = 0.5f;
    [SerializeField] private float arcHeight = 260f;
    [SerializeField] private AnimationCurve speedCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    public void DrawTo(Vector3 startPos, Vector3 targetPos, Quaternion targetRot, bool isNewDraw)
    {
        StopAllCoroutines();
        StartCoroutine(DrawRoutine(startPos, targetPos, targetRot, isNewDraw));
    }

    private IEnumerator DrawRoutine(Vector3 p0, Vector3 p2, Quaternion targetRot, bool isNewDraw)
    {
        Vector3 midPoint = (p0 + p2) * 0.5f;
        float height = isNewDraw ? arcHeight : arcHeight * 0.15f;
        Vector3 p1 = midPoint + Vector3.up * height;

        Quaternion startRot = transform.rotation;
        Vector3 startScale = isNewDraw ? Vector3.one * 0.35f : transform.localScale;
        Vector3 targetScale = Vector3.one;

        float elapsed = 0f;
        float duration = isNewDraw ? drawDuration : drawDuration * 0.6f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float t = speedCurve.Evaluate(rawT);

            transform.position = CalculateQuadraticBezier(t, p0, p1, p2);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            transform.localScale = Vector3.Lerp(startScale, targetScale, t);

            yield return null;
        }

        transform.position = p2;
        transform.rotation = targetRot;
        transform.localScale = targetScale;
    }

    private Vector3 CalculateQuadraticBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1f - t;
        return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
    }
}";

        string deckScript = @"using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DeckManager : MonoBehaviour
{
    [Header(""참조 오브젝트"")]
    public CardDrawBezier cardPrefab;
    public Transform deckTransform;
    public Transform handAreaTransform;

    [Header(""손패 배치 설정"")]
    [SerializeField] private int maxHandSize = 8;
    [SerializeField] private float cardSpacing = 130f;
    [SerializeField] private float fanAngle = 4f;
    [SerializeField] private float fanVerticalOffset = 8f;

    private readonly List<CardDrawBezier> handCards = new List<CardDrawBezier>();
    private int cardCounter = 1;

    private void Update()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            pressed = true;
#else
        if (Input.GetKeyDown(KeyCode.Space))
            pressed = true;
#endif
        if (pressed)
        {
            DrawCard();
        }
    }

    public void DrawCard()
    {
        if (cardPrefab == null || deckTransform == null || handAreaTransform == null) return;
        if (handCards.Count >= maxHandSize)
        {
            Debug.Log(""손패가 가득 찼습니다!"");
            return;
        }

        CardDrawBezier newCard = Instantiate(cardPrefab, handAreaTransform);
        newCard.name = $""Card_{cardCounter}"";
        newCard.transform.position = deckTransform.position;

        Text label = newCard.GetComponentInChildren<Text>();
        if (label != null) label.text = $""CARD\n#{cardCounter}"";

        cardCounter++;
        handCards.Add(newCard);
        RearrangeHand(newCard);
    }

    public void ClearHand()
    {
        foreach (var card in handCards)
        {
            if (card != null) Destroy(card.gameObject);
        }
        handCards.Clear();
        cardCounter = 1;
    }

    private void RearrangeHand(CardDrawBezier drawnCard)
    {
        int count = handCards.Count;
        float startX = -(count - 1) * cardSpacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            float normalizedIndex = i - (count - 1) * 0.5f;
            float offsetX = startX + i * cardSpacing;
            float offsetY = -Mathf.Abs(normalizedIndex) * fanVerticalOffset;
            float angleZ = -normalizedIndex * fanAngle;

            Vector3 targetPos = handAreaTransform.position + new Vector3(offsetX, offsetY, 0f);
            Quaternion targetRot = Quaternion.Euler(0f, 0f, angleZ);

            bool isNew = (handCards[i] == drawnCard);
            Vector3 startPos = isNew ? deckTransform.position : handCards[i].transform.position;
            handCards[i].DrawTo(startPos, targetPos, targetRot, isNew);
        }
    }
}";

        File.WriteAllText(Path.Combine(ScriptFolder, "CardDrawBezier.cs"), cardScript);
        File.WriteAllText(Path.Combine(ScriptFolder, "DeckManager.cs"), deckScript);
    }

    private static void CompleteSceneSetup()
    {
        EditorPrefs.DeleteKey(PendingSetupKey);

        System.Type cardType = System.Type.GetType("CardDrawBezier, Assembly-CSharp");
        System.Type deckType = System.Type.GetType("DeckManager, Assembly-CSharp");

        if (cardType == null || deckType == null)
        {
            Debug.LogWarning("컴파일된 런타임 스크립트를 찾는 중입니다. 잠시 후 다시 시도해 주세요.");
            return;
        }

        GameObject cardPrefab = CreateCardPrefab(cardType);

        GameObject oldRoot = GameObject.Find("CardDrawCanvas");
        if (oldRoot != null) Object.DestroyImmediate(oldRoot);

        GameObject canvasObj = new GameObject("CardDrawCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        GameObject handArea = new GameObject("HandArea");
        handArea.transform.SetParent(canvasObj.transform, false);
        RectTransform handRect = handArea.AddComponent<RectTransform>();
        handRect.anchorMin = new Vector2(0.5f, 0f);
        handRect.anchorMax = new Vector2(0.5f, 0f);
        handRect.pivot = new Vector2(0.5f, 0.5f);
        handRect.anchoredPosition = new Vector2(0f, 180f);
        handRect.sizeDelta = new Vector2(1200f, 300f);

        GameObject deckObj = CreateUIBox(canvasObj.transform, "DeckPosition", new Vector2(160f, 230f), new Color(0.18f, 0.24f, 0.35f));
        RectTransform deckRect = deckObj.GetComponent<RectTransform>();
        deckRect.anchorMin = new Vector2(1f, 0f);
        deckRect.anchorMax = new Vector2(1f, 0f);
        deckRect.pivot = new Vector2(0.5f, 0.5f);
        deckRect.anchoredPosition = new Vector2(-180f, 180f);
        AddLabel(deckObj.transform, "DECK", 28, Color.white);

        GameObject managerObj = new GameObject("DeckManager");
        managerObj.transform.SetParent(canvasObj.transform, false);
        Component managerComp = managerObj.AddComponent(deckType);

        SerializedObject so = new SerializedObject(managerComp);
        so.FindProperty("cardPrefab").objectReferenceValue = cardPrefab.GetComponent(cardType);
        so.FindProperty("deckTransform").objectReferenceValue = deckObj.transform;
        so.FindProperty("handAreaTransform").objectReferenceValue = handArea.transform;
        so.ApplyModifiedProperties();

        Button drawBtn = CreateButton(canvasObj.transform, "DrawButton", "Draw Card (Space)", new Vector2(180f, 220f), new Color(0.2f, 0.6f, 0.35f));
        UnityAction drawAction = System.Delegate.CreateDelegate(typeof(UnityAction), managerComp, "DrawCard") as UnityAction;
        UnityEventTools.AddPersistentListener(drawBtn.onClick, drawAction);

        Button clearBtn = CreateButton(canvasObj.transform, "ClearButton", "Clear Hand", new Vector2(180f, 140f), new Color(0.65f, 0.25f, 0.25f));
        UnityAction clearAction = System.Delegate.CreateDelegate(typeof(UnityAction), managerComp, "ClearHand") as UnityAction;
        UnityEventTools.AddPersistentListener(clearBtn.onClick, clearAction);

        Selection.activeGameObject = managerObj;
        Debug.Log("[BezierCardDrawAutoBuilder] 카드 드로우 씬과 프리팹 생성이 완료되었습니다!");
    }

    private static GameObject CreateCardPrefab(System.Type cardType)
    {
        GameObject root = new GameObject("BezierCard");
        RectTransform rt = root.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(160f, 230f);

        Image bg = root.AddComponent<Image>();
        bg.color = new Color(0.95f, 0.93f, 0.86f);

        GameObject inner = CreateUIBox(root.transform, "InnerFrame", new Vector2(140f, 210f), new Color(0.22f, 0.32f, 0.48f));
        AddLabel(inner.transform, "CARD\n#1", 26, Color.white);

        root.AddComponent(cardType);

        string prefabPath = Path.Combine(PrefabFolder, "BezierCard.prefab");
        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);

        return savedPrefab;
    }

    private static GameObject CreateUIBox(Transform parent, string name, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        return obj;
    }

    private static Button CreateButton(Transform parent, string name, string text, Vector2 anchoredPos, Color bgColor)
    {
        GameObject btnObj = CreateUIBox(parent, name, new Vector2(220f, 55f), bgColor);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;

        Button btn = btnObj.AddComponent<Button>();
        AddLabel(btnObj.transform, text, 20, Color.white);
        return btn;
    }

    private static void AddLabel(Transform parent, string text, int fontSize, Color color)
    {
        GameObject txtObj = new GameObject("Label");
        txtObj.transform.SetParent(parent, false);
        RectTransform rt = txtObj.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Text txt = txtObj.AddComponent<Text>();
        txt.text = text;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
    }
}
