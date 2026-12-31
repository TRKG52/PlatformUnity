using System.IO;
using UnityEditor;
using UnityEditor.DeviceSimulation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Screen = UnityEngine.Device.Screen;

// Simulator의 Control Panel에 「PNG 저장」 칸을 더합니다. (Editor 폴더에 두어야 합니다)
// 재생한 채 단추를 누르면 지금 화면을 docs/images 아래에 정해진 이름으로 저장합니다.
public class ShotPanel : DeviceSimulatorPlugin
{
    private TextField _tag;
    private Label _message;
    private string _temp, _target;
    private Vector2Int _size;
    private double _deadline;
    private bool _waiting;

    public override string title => "PNG 저장";

    public override VisualElement OnCreateUI()
    {
        var root = new VisualElement();
        _tag = new TextField("꼬리표");
        _message = new Label("재생한 뒤 단추를 누르세요.");
        _message.style.whiteSpace = WhiteSpace.Normal;
        root.Add(_tag);
        root.Add(new Button(Shoot) { text = "이 화면을 PNG로 저장" });
        root.Add(_message);
        return root;
    }

    public override void OnDestroy() => Stop();

    private void Shoot()
    {
        if (_waiting) return;
        if (!EditorApplication.isPlaying || EditorApplication.isPaused)
        {
            _message.text = "재생 중에만 저장할 수 있습니다. 일시 정지도 풀어 주세요.";
            return;
        }
        string project = Directory.GetParent(Application.dataPath).FullName;
        _size = new Vector2Int(Screen.width, Screen.height);
        _target = Path.Combine(project, "docs", "images", FileFor(_size));
        _temp = Path.Combine(project, "Temp", "shot.png");
        File.Delete(_temp);
        ScreenCapture.CaptureScreenshot(_temp);
        _deadline = EditorApplication.timeSinceStartup + 5;
        _waiting = true;
        EditorApplication.update += WaitForFile;
        _message.text = "저장하는 중…";
    }

    // 스토어 규격 화면은 google-play 폴더로, 나머지는 check 폴더로 보냅니다.
    private string FileFor(Vector2Int size)
    {
        string name = SceneManager.GetActiveScene().name.ToLowerInvariant();
        string tag = _tag.value.Trim();
        if (tag != "") name += "-" + tag;
        if (size == new Vector2Int(1080, 1920)) return $"google-play/phone-{name}.png";
        if (size == new Vector2Int(1440, 2560)) return $"google-play/tablet-{name}.png";
        return $"check/{name}-{size.x}x{size.y}.png";
    }

    // 유니티는 프레임이 끝난 뒤에 파일을 씁니다. 다 쓸 때까지 기다립니다.
    private void WaitForFile()
    {
        if (IsComplete(_temp))
        {
            Stop();
            SaveWithoutAlpha();
        }
        else if (EditorApplication.timeSinceStartup > _deadline)
        {
            Stop();
            _message.text = "저장하지 못했습니다. Simulator 창이 보이는지 확인하고 다시 누르세요.";
        }
    }

    private void Stop()
    {
        EditorApplication.update -= WaitForFile;
        _waiting = false;
    }

    // PNG 파일은 IEND라는 표시로 끝납니다. 이 표시가 있으면 끝까지 쓴 것입니다.
    private static bool IsComplete(string path)
    {
        if (!File.Exists(path)) return false;
        try
        {
            byte[] b = File.ReadAllBytes(path);
            int i = b.Length - 8;
            return i > 0 && b[i] == 'I' && b[i + 1] == 'E' && b[i + 2] == 'N' && b[i + 3] == 'D';
        }
        catch (IOException)
        {
            return false;   // 아직 쓰는 중
        }
    }

    // Google Play 스크린샷은 투명 없는 24비트 PNG여야 하므로 RGB만 담아 다시 저장합니다.
    private void SaveWithoutAlpha()
    {
        var shot = new Texture2D(2, 2);
        shot.LoadImage(File.ReadAllBytes(_temp));
        var rgb = new Texture2D(shot.width, shot.height, TextureFormat.RGB24, false);
        rgb.SetPixels32(shot.GetPixels32());
        Directory.CreateDirectory(Path.GetDirectoryName(_target));
        File.WriteAllBytes(_target, rgb.EncodeToPNG());

        bool same = rgb.width == _size.x && rgb.height == _size.y;
        _message.text = $"{Path.GetFileName(_target)}\n저장된 크기 {rgb.width} × {rgb.height}"
            + (same ? "" : $"\n주의: Simulator 화면은 {_size.x} × {_size.y}입니다.");
        Debug.Log($"[PNG 저장] {_target} ({rgb.width}x{rgb.height})");
        Object.DestroyImmediate(shot);
        Object.DestroyImmediate(rgb);
    }
}
