using UnityEngine;
namespace DoubleJumpV3
{
    public sealed class TriggeredSpike : MonoBehaviour
    {
        public Transform player;
        public GameObject teeth, warningMark;
        public LevelPairConfig config;
        float time;
        bool armed;
        void OnEnable()
        {
            armed=false;
            time=0;
            teeth.SetActive(false);
            warningMark.SetActive(false);
        }
        void FixedUpdate()
        {
            if(!armed && player.position.x<transform.position.x) return;
            armed=true;
            float phase=time-config.warning;
            bool danger=phase>=0 && phase%(config.active+config.idle)<config.active;
            teeth.SetActive(danger);
            warningMark.SetActive(!danger);
            time+=Time.fixedDeltaTime;
        }
    }
}
