using UnityEngine;
using Screen = UnityEngine.Device.Screen;

// Canvas 바로 아래의 빈 패널에 붙입니다. 패널이 안전 영역만큼 줄어들어,
// 자식 UI가 카메라 구멍이나 노치에 가리지 않습니다. 배경은 이 패널 밖에 둡니다.
public class SafeAreaPanel : MonoBehaviour
{
    private Rect _last;

    private void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == _last) return;   // 바뀐 때만
        _last = safe;
        var size = new Vector2(Screen.width, Screen.height);
        var panel = (RectTransform)transform;
        panel.anchorMin = safe.min / size;
        panel.anchorMax = safe.max / size;
    }
}
