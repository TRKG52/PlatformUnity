using UnityEngine;
using UnityEngine.SceneManagement;

// 단추에 붙이고, Button의 On Click에서 Go를 고릅니다.
// _sceneName에는 갈 씬 이름(Title · Play · Shop)을 적습니다.
public class SceneButton : MonoBehaviour
{
    [SerializeField] private string _sceneName = "Play";

    public void Go()
    {
        SceneManager.LoadScene(_sceneName);
    }
}
