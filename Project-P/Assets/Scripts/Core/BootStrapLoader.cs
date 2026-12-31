using UnityEngine;
using UnityEngine.SceneManagement;

namespace CloudPostOffice.Core
{
    public class BootStrapLoader : MonoBehaviour
    {
        [SerializeField] private string firstSceneName = "TitleScene";

        private void Start()
        {
            var _ = GameDataManager.Instance;
            if (Application.CanStreamedLevelBeLoaded(firstSceneName))
            {
                SceneManager.LoadScene(firstSceneName);
            }
            else
            {
                Debug.LogWarning("[BootStrapLoader] '" + firstSceneName + "' 씬을 먼저 생성해 주세요.");
            }
        }
    }
}
