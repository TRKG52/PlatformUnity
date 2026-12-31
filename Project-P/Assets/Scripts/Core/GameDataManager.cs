using System.Collections.Generic;
using UnityEngine;

namespace CloudPostOffice.Core
{
    public class GameDataManager : MonoBehaviour
    {
        private static GameDataManager instance;
        public static GameDataManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("GameDataManager");
                    instance = go.AddComponent<GameDataManager>();
                    DontDestroyOnLoad(go);
                    instance.LoadAllData();
                }
                return instance;
            }
        }

        private const string COIN_KEY = "CloudPost_Coins";
        private const string BEST_SCORE_KEY = "CloudPost_BestScore";
        private const string ITEM_PREFIX = "CloudPost_Item_";

        public int Coins { get; private set; }
        public int BestScore { get; private set; }
        public int LastScore { get; private set; }
        public int LastMaxCombo { get; private set; }
        public int LastEarnedCoins { get; private set; }
        public bool LastIsNewBest { get; private set; }

        private readonly Dictionary<string, int> ownedItems = new Dictionary<string, int>();
        private readonly string[] itemKeys = { "hourglass", "magnifier", "stamp", "wings" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureInitialized()
        {
            var _ = Instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllData();
        }

        public void LoadAllData()
        {
            Coins = PlayerPrefs.GetInt(COIN_KEY, 260);
            BestScore = PlayerPrefs.GetInt(BEST_SCORE_KEY, 4120);
            ownedItems.Clear();
            foreach (string key in itemKeys)
            {
                ownedItems[key] = PlayerPrefs.GetInt(ITEM_PREFIX + key, 0);
            }
        }

        public bool TrySpendCoins(int amount)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            PlayerPrefs.SetInt(COIN_KEY, Coins);
            PlayerPrefs.Save();
            return true;
        }

        public void AddItem(string itemId, int count = 1)
        {
            int current = GetItemCount(itemId) + count;
            ownedItems[itemId] = current;
            PlayerPrefs.SetInt(ITEM_PREFIX + itemId, current);
            PlayerPrefs.Save();
        }

        public int GetItemCount(string itemId)
        {
            return ownedItems.TryGetValue(itemId, out int val) ? val : 0;
        }

        public int ConsumeAllItems(string itemId)
        {
            int count = GetItemCount(itemId);
            if (count > 0)
            {
                ownedItems[itemId] = 0;
                PlayerPrefs.SetInt(ITEM_PREFIX + itemId, 0);
                PlayerPrefs.Save();
            }
            return count;
        }

        public void RecordGameResult(int score, int maxCombo)
        {
            LastScore = score;
            LastMaxCombo = maxCombo;
            LastIsNewBest = score > BestScore;
            if (LastIsNewBest)
            {
                BestScore = score;
                PlayerPrefs.SetInt(BEST_SCORE_KEY, BestScore);
            }
            LastEarnedCoins = Mathf.Max(10, score / 15);
            Coins += LastEarnedCoins;
            PlayerPrefs.SetInt(COIN_KEY, Coins);
            PlayerPrefs.Save();
        }
    }
}
