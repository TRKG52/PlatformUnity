using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CloudPostOffice.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CloudPostOffice.Ending
{
    public class EndingManager : MonoBehaviour
    {
        public TextMeshProUGUI finalScoreText;
        public GameObject newBestBadge;
        public TextMeshProUGUI bestScoreText;
        public TextMeshProUGUI maxComboText;
        public TextMeshProUGUI earnedCoinsText;
        public TextMeshProUGUI totalCoinsText;
        public Button retryButton;
        public Button shopButton;
        public Button titleButton;

        private void Start()
        {
            var data = GameDataManager.Instance;
            if (finalScoreText != null) finalScoreText.text = string.Format("{0:N0}", data.LastScore);
            if (newBestBadge != null) newBestBadge.SetActive(data.LastIsNewBest);
            if (bestScoreText != null) bestScoreText.text = string.Format("최고 기록  {0:N0}", data.BestScore);
            if (maxComboText != null) maxComboText.text = string.Format("최대 연속  {0}통", data.LastMaxCombo);
            if (earnedCoinsText != null) earnedCoinsText.text = string.Format("+{0:N0}", data.LastEarnedCoins);
            if (totalCoinsText != null) totalCoinsText.text = string.Format("보유 동전  {0:N0}", data.Coins);

            if (retryButton != null) retryButton.onClick.AddListener(OnClickRetry);
            if (shopButton != null) shopButton.onClick.AddListener(OnClickShop);
            if (titleButton != null) titleButton.onClick.AddListener(OnClickTitle);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame) OnClickRetry();
                else if (Keyboard.current.escapeKey.wasPressedThisFrame) OnClickTitle();
            }
#endif
        }

        public void OnClickRetry() => LoadSceneSafe("PlayScene");
        public void OnClickShop() => LoadSceneSafe("ShopScene");
        public void OnClickTitle() => LoadSceneSafe("TitleScene");

        private void LoadSceneSafe(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else Debug.LogWarning("[EndingManager] '" + sceneName + "' 씬이 Build Settings에 등록되지 않았습니다.");
        }
    }
}
