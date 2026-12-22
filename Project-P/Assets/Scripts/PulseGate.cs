using UnityEngine;

namespace DoubleJumpV3
{
    // 흰 테두리 사이의 빨간 장벽이 꺼질 때 통과한다.
    public sealed class PulseGate : MonoBehaviour
    {
        public GameObject beam;
        public SpriteRenderer lamp;
        public float openTime, phase;
        float clock;
        void OnEnable(){clock=phase; Refresh();}
        void FixedUpdate(){clock+=Time.fixedDeltaTime; Refresh();}
        void Refresh()
        {
            float t=Mathf.Repeat(clock,openTime+1.15f);
            bool closed=t>=openTime;
            if(beam.activeSelf!=closed) beam.SetActive(closed);
            lamp.color=closed ? Color.red : t>openTime-.32f ? Color.yellow : Color.green;
        }
    }
}
