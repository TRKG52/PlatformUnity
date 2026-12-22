using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DoubleJumpV3
{
    public sealed class SharedInputController : MonoBehaviour
    {
        [System.Serializable]
        public struct Frame { public float axis; public bool down, up, reset; }
        Frame next;
#if ENABLE_INPUT_SYSTEM
        public InputActionAsset actions;
        InputAction move,jump,restart;
        void OnEnable()
        {
            move=actions.FindAction("Player/Move",false);
            jump=actions.FindAction("Player/Jump",true);
            restart=actions.FindAction("Player/Restart",true);
            actions.Enable();
        }
        void OnDisable(){ if(actions) actions.Disable(); next=default; }
        void Update()
        {
            next.axis=move==null ? 1f : move.ReadValue<float>();
            next.down|=jump.WasPressedThisFrame();
            next.up|=jump.WasReleasedThisFrame();
            next.reset|=restart.WasPressedThisFrame();
        }
#else
        void OnEnable(){ Debug.LogError("Input System 패키지 설치 후 New 또는 Both로 설정해 줘."); }
#endif
        public Frame Read()
        {
            var result=next;
            next.down=next.up=next.reset=false;
            return result;
        }
    }
}
