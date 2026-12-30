using UnityEngine;
using TMPro;

public class UIArcadeEnemy : MonoBehaviour
{
    public RectTransform rectTransform;
    public TextMeshProUGUI labelText;
    public float fallSpeed = 240f;
    public int hp = 1;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
    }

    public void Setup(float speed, int health, string symbol)
    {
        fallSpeed = speed;
        hp = health;
        if (labelText != null)
            labelText.text = symbol;
    }

    private void Update()
    {
        Vector2 pos = rectTransform.anchoredPosition;
        pos.y -= fallSpeed * Time.deltaTime;
        rectTransform.anchoredPosition = pos;
    }
}
