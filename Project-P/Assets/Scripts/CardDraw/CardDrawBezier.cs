using System.Collections;
using UnityEngine;

public class CardDrawBezier : MonoBehaviour
{
    [Header("애니메이션 설정")]
    [SerializeField] private float drawDuration = 0.5f;
    [SerializeField] private float arcHeight = 260f;
    [SerializeField] private AnimationCurve speedCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    public void DrawTo(Vector3 startPos, Vector3 targetPos, Quaternion targetRot, bool isNewDraw)
    {
        StopAllCoroutines();
        StartCoroutine(DrawRoutine(startPos, targetPos, targetRot, isNewDraw));
    }

    private IEnumerator DrawRoutine(Vector3 p0, Vector3 p2, Quaternion targetRot, bool isNewDraw)
    {
        Vector3 midPoint = (p0 + p2) * 0.5f;
        float height = isNewDraw ? arcHeight : arcHeight * 0.15f;
        Vector3 p1 = midPoint + Vector3.up * height;

        Quaternion startRot = transform.rotation;
        Vector3 startScale = isNewDraw ? Vector3.one * 0.35f : transform.localScale;
        Vector3 targetScale = Vector3.one;

        float elapsed = 0f;
        float duration = isNewDraw ? drawDuration : drawDuration * 0.6f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / duration);
            float t = speedCurve.Evaluate(rawT);

            transform.position = CalculateQuadraticBezier(t, p0, p1, p2);
            transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            transform.localScale = Vector3.Lerp(startScale, targetScale, t);

            yield return null;
        }

        transform.position = p2;
        transform.rotation = targetRot;
        transform.localScale = targetScale;
    }

    private Vector3 CalculateQuadraticBezier(float t, Vector3 p0, Vector3 p1, Vector3 p2)
    {
        float u = 1f - t;
        return (u * u * p0) + (2f * u * t * p1) + (t * t * p2);
    }
}