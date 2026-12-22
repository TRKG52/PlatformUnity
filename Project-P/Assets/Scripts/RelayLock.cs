using UnityEngine;

namespace DoubleJumpV3
{
    public sealed class RelayLock : MonoBehaviour
    {
        public PlayerController source;
        public GameObject key,gate;
        public Color tint;
        bool solved;

        void OnEnable()
        {
            solved=source.transform.position.x>transform.position.x+3;
            key.SetActive(!solved);
            gate.SetActive(!solved);
        }

        void FixedUpdate()
        {
            if(solved || !source.game.Running) return;
            Vector3 d=source.transform.position-transform.position;
            // 중심 기준으로 검사해 큰 캐릭터가 바닥과 중간 열쇠를 동시에 먹지 않게 한다.
            if(Mathf.Abs(d.x)>.37f || Mathf.Abs(d.y)>.39f) return;
            solved=true;
            key.SetActive(false);
            gate.SetActive(false);
            source.game.effects.Unlock(transform.position,gate.transform.position,tint);
        }
    }
}
