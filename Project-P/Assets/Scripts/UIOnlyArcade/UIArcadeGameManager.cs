using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public class UIArcadeGameManager : MonoBehaviour
{
    [Header("UI References")]
    public RectTransform playArea;
    public RectTransform playerRect;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI hpText;
    public TextMeshProUGUI guideText;
    public GameObject gameOverPanel;
    public TextMeshProUGUI finalScoreText;
    public Button restartButton;
    public TMP_FontAsset uiFont;

    [Header("Gameplay Settings")]
    public float playerSpeed = 620f;
    public float fireCooldown = 0.16f;
    public float spawnInterval = 0.85f;

    private InputAction moveAction;
    private InputAction fireAction;
    private InputAction restartAction;

    private readonly List<UIArcadeBullet> bullets = new List<UIArcadeBullet>();
    private readonly List<UIArcadeEnemy> enemies = new List<UIArcadeEnemy>();

    private float fireTimer;
    private float spawnTimer;
    private int score;
    private int hp;
    private bool isGameOver;

    private void Awake()
    {
        SetupInputActions();
        if (restartButton != null)
            restartButton.onClick.AddListener(RestartGame);
    }

    private void SetupInputActions()
    {
        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/rightArrow");

        fireAction = new InputAction("Fire", InputActionType.Button);
        fireAction.AddBinding("<Keyboard>/space");
        fireAction.AddBinding("<Mouse>/leftButton");

        restartAction = new InputAction("Restart", InputActionType.Button);
        restartAction.AddBinding("<Keyboard>/r");
    }

    private void OnEnable()
    {
        moveAction?.Enable();
        fireAction?.Enable();
        restartAction?.Enable();
    }

    private void OnDisable()
    {
        moveAction?.Disable();
        fireAction?.Disable();
        restartAction?.Disable();
    }

    private void Start()
    {
        RestartGame();
    }

    public void RestartGame()
    {
        for (int i = bullets.Count - 1; i >= 0; i--)
            if (bullets[i] != null) Destroy(bullets[i].gameObject);
        bullets.Clear();

        for (int i = enemies.Count - 1; i >= 0; i--)
            if (enemies[i] != null) Destroy(enemies[i].gameObject);
        enemies.Clear();

        score = 0;
        hp = 5;
        isGameOver = false;
        fireTimer = 0f;
        spawnTimer = 0.2f;

        if (playerRect != null)
            playerRect.anchoredPosition = new Vector2(0f, -360f);
        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        RefreshHUD();
    }

    private void Update()
    {
        if (isGameOver)
        {
            if (restartAction != null && restartAction.WasPressedThisFrame())
                RestartGame();
            return;
        }

        HandlePlayerMovement();
        HandleFiring();
        HandleSpawning();
        CheckCollisions();
    }

    private void HandlePlayerMovement()
    {
        if (playerRect == null || playArea == null) return;
        Vector2 input = moveAction.ReadValue<Vector2>();
        Vector2 pos = playerRect.anchoredPosition + input * (playerSpeed * Time.deltaTime);

        float halfW = (playArea.rect.width * 0.5f) - (playerRect.rect.width * 0.5f) - 16f;
        float halfH = (playArea.rect.height * 0.5f) - (playerRect.rect.height * 0.5f) - 16f;
        pos.x = Mathf.Clamp(pos.x, -halfW, halfW);
        pos.y = Mathf.Clamp(pos.y, -halfH, halfH);
        playerRect.anchoredPosition = pos;
    }

    private void HandleFiring()
    {
        fireTimer -= Time.deltaTime;
        if (fireAction.IsPressed() && fireTimer <= 0f)
        {
            fireTimer = fireCooldown;
            SpawnBullet();
        }
    }

    private void SpawnBullet()
    {
        GameObject go = new GameObject("UI_Bullet", typeof(RectTransform), typeof(Image), typeof(UIArcadeBullet));
        go.transform.SetParent(playArea, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(14f, 34f);
        rt.anchoredPosition = playerRect.anchoredPosition + new Vector2(0f, 38f);

        Image img = go.GetComponent<Image>();
        img.color = new Color(0.25f, 0.95f, 1f, 1f);

        UIArcadeBullet bullet = go.GetComponent<UIArcadeBullet>();
        bullet.maxY = (playArea.rect.height * 0.5f) + 60f;
        bullets.Add(bullet);
    }

    private void HandleSpawning()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            float difficulty = Mathf.Clamp(1f - (score * 0.0005f), 0.32f, 1f);
            spawnTimer = spawnInterval * difficulty;
            SpawnEnemy();
        }
    }

    private void SpawnEnemy()
    {
        GameObject go = new GameObject("UI_Enemy", typeof(RectTransform), typeof(Image), typeof(UIArcadeEnemy));
        go.transform.SetParent(playArea, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(68f, 68f);

        float halfW = (playArea.rect.width * 0.5f) - 50f;
        float topY = (playArea.rect.height * 0.5f) + 40f;
        rt.anchoredPosition = new Vector2(Random.Range(-halfW, halfW), topY);

        Image img = go.GetComponent<Image>();
        bool isElite = Random.value < 0.25f;
        img.color = isElite ? new Color(1f, 0.35f, 0.25f, 1f) : new Color(0.95f, 0.65f, 0.15f, 1f);

        GameObject textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(go.transform, false);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        if (uiFont != null) tmp.font = uiFont;
        tmp.fontSize = 26f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        UIArcadeEnemy enemy = go.GetComponent<UIArcadeEnemy>();
        enemy.labelText = tmp;
        float speed = Random.Range(220f, 360f) + (score * 0.08f);
        enemy.Setup(speed, isElite ? 2 : 1, isElite ? "\uAC15\uC801" : "\uC801");
        enemies.Add(enemy);
    }

    private void CheckCollisions()
    {
        float bottomLimit = -(playArea.rect.height * 0.5f) - 40f;

        for (int i = bullets.Count - 1; i >= 0; i--)
        {
            if (bullets[i] == null)
                bullets.RemoveAt(i);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            UIArcadeEnemy enemy = enemies[i];
            if (enemy == null)
            {
                enemies.RemoveAt(i);
                continue;
            }

            bool enemyDestroyed = false;

            for (int b = bullets.Count - 1; b >= 0; b--)
            {
                UIArcadeBullet bullet = bullets[b];
                if (bullet == null) continue;

                if (IsRectOverlapping(enemy.rectTransform, bullet.rectTransform))
                {
                    Destroy(bullet.gameObject);
                    bullets.RemoveAt(b);

                    enemy.hp -= 1;
                    if (enemy.hp <= 0)
                    {
                        score += 100;
                        RefreshHUD();
                        Destroy(enemy.gameObject);
                        enemies.RemoveAt(i);
                        enemyDestroyed = true;
                    }
                    else if (enemy.labelText != null)
                    {
                        enemy.labelText.text = "1";
                    }
                    break;
                }
            }

            if (enemyDestroyed) continue;

            if (playerRect != null && IsRectOverlapping(enemy.rectTransform, playerRect))
            {
                Destroy(enemy.gameObject);
                enemies.RemoveAt(i);
                TakeDamage(1);
                continue;
            }

            if (enemy.rectTransform.anchoredPosition.y < bottomLimit)
            {
                Destroy(enemy.gameObject);
                enemies.RemoveAt(i);
                TakeDamage(1);
            }
        }
    }

    private bool IsRectOverlapping(RectTransform a, RectTransform b)
    {
        Vector2 posA = a.anchoredPosition;
        Vector2 posB = b.anchoredPosition;
        Vector2 halfA = a.rect.size * 0.5f;
        Vector2 halfB = b.rect.size * 0.5f;
        return Mathf.Abs(posA.x - posB.x) < (halfA.x + halfB.x) &&
               Mathf.Abs(posA.y - posB.y) < (halfA.y + halfB.y);
    }

    private void TakeDamage(int amount)
    {
        hp = Mathf.Max(0, hp - amount);
        RefreshHUD();
        if (hp <= 0)
            TriggerGameOver();
    }

    private void RefreshHUD()
    {
        if (scoreText != null)
            scoreText.text = "\uC810\uC218: " + score;
        if (hpText != null)
            hpText.text = "\uCCB4\uB825: " + hp;
    }

    private void TriggerGameOver()
    {
        isGameOver = true;
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
        if (finalScoreText != null)
            finalScoreText.text = "\uAC8C\uC784 \uC624\uBC84! \uCD5C\uC885 \uC810\uC218: " + score;
    }
}
