using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CloudPostOffice.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CloudPostOffice.Play
{
    public enum StampShape { Circle = 0, Square = 1, Triangle = 2, Hexagon = 3 }

    public class PlayManager : MonoBehaviour
    {
        public TextMeshProUGUI scoreText;
        public Button pauseButton;
        public Image timerFillImage;
        public TextMeshProUGUI comboText;
        public RectTransform cardTransform;
        public RectTransform stampShapeRect;
        public Image stampShapeImage;
        public TextMeshProUGUI stampLabelText;
        public Button[] choiceButtons = new Button[4];
        public Sprite[] shapeSprites = new Sprite[4];
        public GameObject pausePopup;
        public Button resumeButton;
        public Button quitToTitleButton;
        public float baseTimeLimit = 30f;
        public int baseScorePerStamp = 100;

        private int currentScore;
        private int currentCombo;
        private int maxCombo;
        private float maxTime;
        private float remainingTime;
        private StampShape currentStamp;
        private bool isPaused;
        private bool isGameOver;
        private int scoreMultiplier = 1;
        private int shieldCount = 0;

        private readonly Color[] stampColors = new Color[]
        {
            new Color(0.949f, 0.475f, 0.420f, 1f),
            new Color(0.325f, 0.722f, 0.545f, 1f),
            new Color(0.961f, 0.651f, 0.137f, 1f),
            new Color(0.549f, 0.435f, 0.969f, 1f)
        };
        private readonly string[] shapeNames = { "동그라미", "네모", "세모", "육각형" };

        private void Start()
        {
            ApplyShopItems();
            currentScore = 0; currentCombo = 0; maxCombo = 0;
            remainingTime = maxTime; isPaused = false; isGameOver = false;

            if (pauseButton != null) pauseButton.onClick.AddListener(() => TogglePause(true));
            if (resumeButton != null) resumeButton.onClick.AddListener(() => TogglePause(false));
            if (quitToTitleButton != null) quitToTitleButton.onClick.AddListener(OnClickQuitToTitle);

            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int index = i;
                if (choiceButtons[index] != null)
                    choiceButtons[index].onClick.AddListener(() => OnSelectMailbox((StampShape)index));
            }
            if (pausePopup != null) pausePopup.SetActive(false);
            UpdateHUD();
            SpawnNextStamp();
        }

        private void ApplyShopItems()
        {
            maxTime = baseTimeLimit;
            var data = GameDataManager.Instance;
            int hourglass = data.ConsumeAllItems("hourglass");
            if (hourglass > 0) maxTime += hourglass * 5f;

            int magnifier = data.ConsumeAllItems("magnifier");
            if (magnifier > 0 && stampShapeRect != null) stampShapeRect.localScale = Vector3.one * 1.3f;

            int stamp = data.ConsumeAllItems("stamp");
            if (stamp > 0) scoreMultiplier = 2;

            int wings = data.ConsumeAllItems("wings");
            if (wings > 0) shieldCount = wings;
        }

        private void Update()
        {
            if (isGameOver) return;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) { TogglePause(!isPaused); return; }
                if (!isPaused)
                {
                    if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame) OnSelectMailbox(StampShape.Circle);
                    else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame) OnSelectMailbox(StampShape.Square);
                    else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame) OnSelectMailbox(StampShape.Triangle);
                    else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.sKey.wasPressedThisFrame) OnSelectMailbox(StampShape.Hexagon);
                }
            }
#endif
            if (isPaused) return;
            remainingTime -= Time.deltaTime;
            if (remainingTime <= 0f) { remainingTime = 0f; UpdateHUD(); FinishGame(); return; }
            UpdateHUD();
        }

        public void OnSelectMailbox(StampShape selected)
        {
            if (isPaused || isGameOver) return;
            if (selected == currentStamp)
            {
                currentCombo++;
                if (currentCombo > maxCombo) maxCombo = currentCombo;
                int bonus = Mathf.Min(currentCombo * 15, 300);
                currentScore += (baseScorePerStamp + bonus) * scoreMultiplier;
                remainingTime = Mathf.Min(maxTime, remainingTime + 0.4f);
                StopAllCoroutines(); StartCoroutine(AnimateCardFeedback(true));
                UpdateHUD(); SpawnNextStamp();
            }
            else
            {
                if (shieldCount > 0)
                {
                    shieldCount--;
                    StopAllCoroutines(); StartCoroutine(AnimateCardFeedback(false));
                    SpawnNextStamp();
                }
                else
                {
                    currentCombo = 0;
                    remainingTime = Mathf.Max(0f, remainingTime - 2.0f);
                    StopAllCoroutines(); StartCoroutine(AnimateCardFeedback(false));
                    UpdateHUD();
                    if (remainingTime <= 0f) FinishGame();
                }
            }
        }

        private void SpawnNextStamp()
        {
            int nextIndex = Random.Range(0, 4);
            currentStamp = (StampShape)nextIndex;
            if (stampShapeImage != null)
            {
                if (shapeSprites != null && nextIndex < shapeSprites.Length && shapeSprites[nextIndex] != null)
                    stampShapeImage.sprite = shapeSprites[nextIndex];
                stampShapeImage.color = stampColors[nextIndex];
            }
            if (stampLabelText != null) stampLabelText.text = shapeNames[nextIndex];
        }

        private void UpdateHUD()
        {
            if (scoreText != null) scoreText.text = string.Format("{0:N0}", currentScore);
            if (comboText != null)
            {
                comboText.gameObject.SetActive(currentCombo > 0);
                if (currentCombo > 0) comboText.text = string.Format("연속 {0}통", currentCombo);
            }
            if (timerFillImage != null && maxTime > 0f) timerFillImage.fillAmount = Mathf.Clamp01(remainingTime / maxTime);
        }

        private IEnumerator AnimateCardFeedback(bool isCorrect)
        {
            if (cardTransform == null) yield break;
            if (isCorrect)
            {
                cardTransform.localScale = Vector3.one * 1.05f;
                yield return new WaitForSeconds(0.08f);
                cardTransform.localScale = Vector3.one;
            }
            else
            {
                Vector2 origin = new Vector2(0f, 110f);
                float elapsed = 0f;
                while (elapsed < 0.18f)
                {
                    elapsed += Time.deltaTime;
                    cardTransform.anchoredPosition = origin + new Vector2(Mathf.Sin(elapsed * 70f) * 22f, 0f);
                    yield return null;
                }
                cardTransform.anchoredPosition = origin;
            }
        }

        public void TogglePause(bool pause) { if (!isGameOver) { isPaused = pause; if (pausePopup != null) pausePopup.SetActive(isPaused); } }
        public void OnClickQuitToTitle() => LoadSceneSafe("TitleScene");

        private void FinishGame()
        {
            if (isGameOver) return;
            isGameOver = true;
            GameDataManager.Instance.RecordGameResult(currentScore, maxCombo);
            LoadSceneSafe("EndingScene");
        }

        private void LoadSceneSafe(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else Debug.LogWarning("[PlayManager] '" + sceneName + "' 씬이 Build Settings에 등록되지 않았습니다.");
        }
    }
}
