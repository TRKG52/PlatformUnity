using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CloudPostOffice.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CloudPostOffice.Title
{
    public class TitleManager : MonoBehaviour
    {
        public TextMeshProUGUI bestScoreText;
        public Button startButton;
        public Button shopButton;
        public Button settingsButton;
        public Button closeSettingsButton;
        public GameObject settingsPopup;

        private void Start()
        {
            if (bestScoreText != null)
                bestScoreText.text = string.Format("최고 기록  {0:N0}", GameDataManager.Instance.BestScore);

            if (startButton != null) startButton.onClick.AddListener(OnClickStartGame);
            if (shopButton != null) shopButton.onClick.AddListener(OnClickOpenShop);
            if (settingsButton != null) settingsButton.onClick.AddListener(() => ToggleSettings(true));
            if (closeSettingsButton != null) closeSettingsButton.onClick.AddListener(() => ToggleSettings(false));
            if (settingsPopup != null) settingsPopup.SetActive(false);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    if (settingsPopup != null && settingsPopup.activeSelf) ToggleSettings(false);
                    else OnClickStartGame();
                }
                else if (Keyboard.current.escapeKey.wasPressedThisFrame && settingsPopup != null && settingsPopup.activeSelf)
                {
                    ToggleSettings(false);
                }
            }
#endif
        }

        public void OnClickStartGame() => LoadSceneSafe("PlayScene");
        public void OnClickOpenShop() => LoadSceneSafe("ShopScene");
        public void ToggleSettings(bool isOpen) { if (settingsPopup != null) settingsPopup.SetActive(isOpen); }

        private void LoadSceneSafe(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else Debug.LogWarning("[TitleManager] '" + sceneName + "' 씬이 Build Settings에 등록되지 않았습니다.");
        }
    }
}
