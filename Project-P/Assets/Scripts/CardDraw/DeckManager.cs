using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class DeckManager : MonoBehaviour
{
    [Header("참조 오브젝트")]
    public CardDrawBezier cardPrefab;
    public Transform deckTransform;
    public Transform handAreaTransform;

    [Header("손패 배치 설정")]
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
            Debug.Log("손패가 가득 찼습니다!");
            return;
        }

        CardDrawBezier newCard = Instantiate(cardPrefab, handAreaTransform);
        newCard.name = $"Card_{cardCounter}";
        newCard.transform.position = deckTransform.position;

        Text label = newCard.GetComponentInChildren<Text>();
        if (label != null) label.text = $"CARD\n#{cardCounter}";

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
}