using UnityEngine;
using UnityEngine.UI;

public class UIArcadeBullet : MonoBehaviour
{
    public RectTransform rectTransform;
    public float speed = 950f;
    public float maxY = 580f;

    private void Awake()
    {
        if (rectTransform == null)
            rectTransform = GetComponent<RectTransform>();
    }

    private void Update()
    {
        Vector2 pos = rectTransform.anchoredPosition;
        pos.y += speed * Time.deltaTime;
        rectTransform.anchoredPosition = pos;
        if (pos.y > maxY)
            Destroy(gameObject);
    }
}
