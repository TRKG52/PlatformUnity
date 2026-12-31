using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using CloudPostOffice.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CloudPostOffice.Shop
{
    [System.Serializable]
    public class ShopItemUI
    {
        public string itemId;
        public string itemName;
        public int price;
        public Button buyButton;
        public Image buttonBackground;
        public TextMeshProUGUI buttonText;
    }

    public class ShopManager : MonoBehaviour
    {
        public Button backButton;
        public TextMeshProUGUI coinText;
        public List<ShopItemUI> shopItems = new List<ShopItemUI>();
        public Button startGameButton;

        private readonly Color affordableBtnColor = new Color(0.984f, 0.784f, 0.275f, 1f);
        private readonly Color affordableTxtColor = new Color(0.118f, 0.141f, 0.220f, 1f);
        private readonly Color disabledBtnColor = new Color(0.557f, 0.592f, 0.690f, 1f);
        private readonly Color disabledTxtColor = Color.white;

        private void Start()
        {
            if (backButton != null) backButton.onClick.AddListener(OnClickBack);
            if (startGameButton != null) startGameButton.onClick.AddListener(OnClickStartGame);

            for (int i = 0; i < shopItems.Count; i++)
            {
                int index = i;
                if (shopItems[index].buyButton != null)
                    shopItems[index].buyButton.onClick.AddListener(() => OnClickBuyItem(index));
            }
            RefreshUI();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) OnClickBack();
#endif
        }

        public void OnClickBuyItem(int index)
        {
            if (index < 0 || index >= shopItems.Count) return;
            ShopItemUI item = shopItems[index];
            if (!GameDataManager.Instance.TrySpendCoins(item.price)) return;

            GameDataManager.Instance.AddItem(item.itemId, 1);
            RefreshUI();
        }

        public void RefreshUI()
        {
            int currentCoins = GameDataManager.Instance.Coins;
            if (coinText != null) coinText.text = string.Format("{0:N0}", currentCoins);

            for (int i = 0; i < shopItems.Count; i++)
            {
                ShopItemUI item = shopItems[i];
                bool canAfford = currentCoins >= item.price;
                if (item.buyButton != null) item.buyButton.interactable = canAfford;
                if (item.buttonBackground != null) item.buttonBackground.color = canAfford ? affordableBtnColor : disabledBtnColor;
                if (item.buttonText != null)
                {
                    item.buttonText.color = canAfford ? affordableTxtColor : disabledTxtColor;
                    item.buttonText.fontSize = canAfford ? 42 : 28;
                    item.buttonText.text = canAfford ? string.Format("{0:N0}", item.price) : string.Format("동전 부족\n{0:N0}", item.price);
                }
            }
        }

        public void OnClickBack() => LoadSceneSafe("TitleScene");
        public void OnClickStartGame() => LoadSceneSafe("PlayScene");

        private void LoadSceneSafe(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) SceneManager.LoadScene(sceneName);
            else Debug.LogWarning("[ShopManager] '" + sceneName + "' 씬이 Build Settings에 등록되지 않았습니다.");
        }
    }
}
