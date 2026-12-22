using UnityEngine;
namespace DoubleJumpV3
{
    public sealed class CameraFollow : MonoBehaviour
    {
        public Transform target;
        void LateUpdate()
        {
            var cam=GetComponent<Camera>();
            cam.orthographicSize=Mathf.Clamp(8f/cam.aspect,3.2f,9f);
            var p=target.position;
            transform.position=new Vector3(p.x+3,Mathf.Round(p.y/40)*40+1,-10);
        }
    }
}
