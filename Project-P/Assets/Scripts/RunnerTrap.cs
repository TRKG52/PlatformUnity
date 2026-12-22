using UnityEngine;

namespace DoubleJumpV3
{
    // 진행 거리로 동작을 결정해 체크포인트에서 다시 시작해도 같은 궤적을 유지한다.
    public sealed class RunnerTrap : MonoBehaviour
    {
        public Transform runner;
        public GameObject marker;
        public bool drop;
        Vector3 impact;

        void Awake(){ impact=transform.position; }
        void OnEnable(){ PositionTrap(); }
        void FixedUpdate(){ PositionTrap(); }

        void PositionTrap()
        {
            float distance=impact.x-runner.position.x;
            float t=Mathf.InverseLerp(4.8f,1.45f,distance);
            if(drop)
                transform.position=impact+Vector3.up*(2.9f*(1-t*t));
            else
            {
                transform.position=impact+Vector3.right*(1.65f*(1-t));
                transform.rotation=Quaternion.Euler(0,0,180*t+45);
            }
            bool warn=distance>1.45f;
            if(marker.activeSelf!=warn) marker.SetActive(warn);
        }
    }
}
