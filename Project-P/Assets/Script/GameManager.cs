using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI 연결 (선택 사항)")]
    public TextMeshProUGUI coinText;
    public GameObject clearPanel;

    private int remainingCoins;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (clearPanel != null) clearPanel.SetActive(false);

        remainingCoins = GameObject.FindGameObjectsWithTag("Coin").Length;
        UpdateCoinUI();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void CollectCoin()
    {
        remainingCoins--;
        UpdateCoinUI();

        if (remainingCoins <= 0)
        {
            if (clearPanel != null) clearPanel.SetActive(true);
            Debug.Log("모든 동전을 모았습니다! 클리어!");
        }
    }

    void UpdateCoinUI()
    {
        if (coinText != null)
        {
            coinText.text = $"남은 동전: {remainingCoins}";
        }
    }
}
